using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Purifier4 {
    enum Sensor { Dust=4, Temperature=7, Humidity=1 }
    enum ActionId { Refresh, Auto, Level1, Level2, Level3, Favorite, On, Off, IonRead, IonOn, IonOff }
    sealed class Snapshot {
        internal bool Power;
        internal int Mode = -1, Level;
        internal bool? Ion;
        internal string Note;
        internal string Name {
            get {
                if (!Power) return "Off";
                switch (Mode) {
                    case 0: return "Auto";
                    case 1: return "Sleep";
                    case 2: return "♡";
                    case 3: return "Level " + Level;
                    default: return "On";
                }
            }
        }
    }
    sealed class DeviceError : Exception {
        internal readonly int Code;
        public DeviceError(string message, int code = 0) : base(message) { Code = code; }
    }
    // Keep the JSON property names used by the device.
    [DataContract] sealed class Reply {
        [DataMember] public int id { get; set; }
        [DataMember] public Entry[] result { get; set; }
        [DataMember] public Entry error { get; set; }
    }
    [DataContract] sealed class Entry {
        [DataMember] public string did { get; set; }
        [DataMember] public int? code { get; set; }
        [DataMember] public int? siid { get; set; }
        [DataMember] public int? piid { get; set; }
        [DataMember] public object value { get; set; }
    }
    // A single worker owns this session. No timers or background probes.
    sealed class Purifier : IDisposable {
        int device;
        string Did {get{return unchecked((uint)device).ToString(System.Globalization.CultureInfo.InvariantCulture);}}
        bool verified;
        [DataContract] internal sealed class ModelReply {
            [DataMember] public int id { get; set; }
            [DataMember] public ModelInfo result { get; set; }
            [DataMember] public Entry error { get; set; }
        }
        [DataContract] internal sealed class ModelInfo { [DataMember] public string model { get; set; } }
        readonly IPAddress address;
        readonly byte[] token;
        readonly Action<string> log;
        readonly Stopwatch timer = Stopwatch.StartNew();
        readonly MD5 md = MD5.Create();
        readonly Aes aes = Aes.Create();
        readonly DataContractJsonSerializer json = new DataContractJsonSerializer(typeof(Reply));
        UdpClient socket;
        long last = -100;
        int clock, serial = new Random().Next(1000,990000), step;
        bool wrote, recovered;
        const int Power=1, Mode=4, Level=5, Ion=6;
        public Purifier(IPAddress ip, byte[] secret, Action<string> logger) {
            address=ip; log=logger;
            if(secret==null || secret.Length!=16) throw new ArgumentException();
            token=(byte[])secret.Clone();
            byte[] key=md.ComputeHash(token), material=new byte[32];
            key.CopyTo(material,0); token.CopyTo(material,16);
            aes.Mode=CipherMode.CBC; aes.Padding=PaddingMode.PKCS7;
            aes.Key=key; aes.IV=md.ComputeHash(material);
            Array.Clear(key,0,key.Length); Array.Clear(material,0,material.Length);
        }
        public void Dispose() {
            Reset(); aes.Dispose(); md.Dispose(); Array.Clear(token,0,token.Length);
        }
        // Only confirmed state is reusable. A mode change never extends the
        // lifetime of the last real power reading.
        const int CacheMs=5000;
        long powerReadAt=-CacheMs;
        int knownMode=-1,knownLevel;
        void InvalidateMode(){
            powerReadAt=-CacheMs;knownMode=-1;knownLevel=0;
        }
        void Reset() { InvalidateMode();if(socket!=null) socket.Close(); socket=null; }
        bool UseModeCache(ActionId action){
            if(action<ActionId.Auto || action>ActionId.Favorite)return false;
            long age=timer.ElapsedMilliseconds-powerReadAt;
            if(age>=CacheMs || knownMode<0 || knownMode==1)return false;
            bool level=action>=ActionId.Level1 && action<=ActionId.Level3;
            bool same=level ? knownMode==3 && knownLevel==(int)action-1 :
                knownMode==(action==ActionId.Auto?0:2);
            if(same){
                log("CACHE | Same selection. Checking the device for changes made on the phone.");
                return false;
            }
            log("CACHE | "+age+" ms | Skipped initial reads for power, mode"+
                (level && knownMode==3?", level":""));
            return true;
        }
        static int ReadInt(byte[] b,int offset) { return IPAddress.NetworkToHostOrder(BitConverter.ToInt32(b,offset)); }
        static void WriteInt(byte[] b,int offset,int n) { BitConverter.GetBytes(IPAddress.HostToNetworkOrder(n)).CopyTo(b,offset); }
        byte[] Checksum(byte[] b) {
            byte[] buf=(byte[])b.Clone();
            try { token.CopyTo(buf,16); return md.ComputeHash(buf); }
            finally { Array.Clear(buf,0,buf.Length); }
        }
        void Space() {
            long ms=100-(timer.ElapsedMilliseconds-last);
            if(ms>0) Thread.Sleep((int)ms);
        }
        byte[] Exchange(byte[] packet,string message,bool writing) {
            log(message);
            var peer = new IPEndPoint(IPAddress.Any,0);
            long start=timer.ElapsedMilliseconds;
            if(writing) wrote=true;
            socket.Send(packet,packet.Length);
            var result=socket.Receive(ref peer);
            last=timer.ElapsedMilliseconds;
            log("Response in " + (last-start) + " ms");
            if(result.Length<32 || result[0]!=33 || result[1]!=49 || result.Length!=result[2]*256+result[3])
                throw new DeviceError("Invalid device response.");
            if(device!=0 && ReadInt(result,8)!=device) throw new DeviceError("Device ID mismatch. Check the IP address.");
            return result;
        }
        void Hello() {
            if(socket!=null)return;
            socket=new UdpClient();
            socket.Client.ReceiveTimeout=10000; socket.Client.SendTimeout=3000;
            socket.Connect(address,54321);
            byte[] hello=new byte[32];
            hello[0]=33; hello[1]=49; hello[3]=32;
            for(int k=4;k<32;k++)hello[k]=255;
            Space();
            var b=Exchange(hello,"Checking device ID",false);
            if(b.Length!=32)throw new DeviceError("Invalid handshake response.");
            int proposed=ReadInt(b,8);
            if(proposed==0 || proposed==-1)throw new DeviceError("Invalid device ID.");
            device=proposed;
            clock=ReadInt(b,12);
            // Bind the learned identity to an authenticated response before any property request.
            if(!verified){
                try {
                    Space();
                    int id=++serial;
                    var raw=SendPayload("{\"id\":"+id+",\"method\":\"miIO.info\",\"params\":[]}\0","READ Model",false);
                    ModelReply answer;
                    using(var stream=new MemoryStream(raw,false))
                        answer=(ModelReply)new DataContractJsonSerializer(typeof(ModelReply)).ReadObject(stream);
                    if(answer==null || answer.id!=id || answer.error!=null || answer.result==null ||
                       String.IsNullOrEmpty(answer.result.model))throw new DeviceError("Could not verify the model.");
                    if(answer.result.model!="zhimi.airp.mb5")throw new DeviceError("Unsupported model.");
                    verified=true;
                    log("Model verified · zhimi.airp.mb5");
                }catch{
                    device=0;
                    throw;
                }
            }
        }
        byte[] SendPayload(string q,string tag,bool write){
            byte[] raw=Encoding.UTF8.GetBytes(q), body;
            using(var enc=aes.CreateEncryptor())body=enc.TransformFinalBlock(raw,0,raw.Length);
            var p=new byte[32+body.Length];
            p[0]=33;p[1]=49;p[2]=(byte)(p.Length>>8);p[3]=(byte)p.Length;
            WriteInt(p,8,device);WriteInt(p,12,clock+(int)((timer.ElapsedMilliseconds-last)/1000));
            body.CopyTo(p,32); Checksum(p).CopyTo(p,16);
            var r=Exchange(p,tag,write);
            if(r.Length<48 || r.Length%16!=0)throw new DeviceError("Incomplete response.");
            var digest=Checksum(r);int diff=0;
            for(int j=0;j<16;j++)diff|=digest[j]^r[j+16];
            if(diff!=0)throw new DeviceError("Response authentication failed. Check the token.");
            using(var dec=aes.CreateDecryptor())raw=dec.TransformFinalBlock(r,32,r.Length-32);
            int len=raw.Length;
            while(len>0 && raw[len-1]==0)len--;
            clock=ReadInt(r,12);
            Array.Resize(ref raw,len);
            return raw;
        }
        // Service 3 is read-only here. Every packet contains exactly one property.
        double Request(int field,int? target,int service=2,CancellationToken stop=default(CancellationToken)) {
            bool write=target.HasValue;
            string label;
            if(service==3) {
                if(write)throw new ArgumentException();
                switch((Sensor)field) {
                    case Sensor.Dust:label="PM2.5";break;
                    case Sensor.Temperature:label="Temperature";break;
                    case Sensor.Humidity:label="Humidity";break;
                    default:throw new ArgumentException();
                }
            } else if(service!=2)throw new ArgumentException();
            else switch(field) {
                case Power: label="Power"; break;
                case Mode: label="Mode"; break;
                case Level: label="Level"; break;
                case Ion: label="Negative ions"; break;
                default: throw new ArgumentException();
            }
            bool flag=field==Power || field==Ion;
            if(write && (flag ? target<0 || target>1 : field==Mode ? target!=0 && target!=2 && target!=3 : target<1 || target>3))
                throw new ArgumentException();
            Space();
            stop.ThrowIfCancellationRequested();
            int id=++serial;
            string val=write ? ",\"value\":"+(flag ? (target==1?"true":"false"):target.Value.ToString()) : "";
            string q="{\"id\":"+id+",\"method\":\""+(write?"set":"get")+"_properties\",\"params\":[{\"did\":\""+Did+"\",\"siid\":"+service+",\"piid\":"+field+val+"}]}\0";
            string tag="#"+(++step)+" "+(write?"WRITE ":"READ ")+label;
            var raw=SendPayload(q,tag+(write?" = "+target:""),write);
            Reply answer;
            using(var stream=new MemoryStream(raw,false))answer=(Reply)json.ReadObject(stream);
            if(answer==null || answer.id!=id)throw new DeviceError("Response ID did not match the request.");
            if(answer.error!=null)throw Rejected(tag,"error.code",answer.error.code);
            if(answer.result==null || answer.result.Length!=1)throw new DeviceError("Incomplete result.");
            var item=answer.result[0];
            if(item==null || item.did!=Did || (item.siid.HasValue && item.siid!=service) || (item.piid.HasValue && item.piid!=field))
                throw new DeviceError("Unexpected property in the response.");
            if(item.code!=0)throw Rejected(tag,"result.code",item.code);
            if(write) {log(tag+" accepted");return 0;}
            if(service==3) {
                if(!(item.value is int || item.value is decimal || item.value is double || item.value is long))
                    throw new DeviceError("Invalid sensor data.");
                double v=Convert.ToDouble(item.value);
                if(double.IsNaN(v) || double.IsInfinity(v) ||
                   (field==1 && (v<0 || v>100)) || (field==4 && (v<0 || v>9999)) ||
                   (field==7 && (v < -100 || v>100)))throw new DeviceError("Sensor reading out of range.");
                string unit=field==(int)Sensor.Temperature?" °C":field==(int)Sensor.Dust?" µg/m³":"%";
                log(tag+" = "+v.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+unit);return v;
            }
            int n;
            if(flag && item.value is bool)n=(bool)item.value?1:0;
            else if(item.value is int)n=(int)item.value;
            else throw new DeviceError("Invalid property type.");
            if(flag ? n<0 || n>1 : field==Mode ? n<0 || n>3 : n<1 || n>3)throw new DeviceError("Unexpected property value.");
            log(tag+" = "+n);
            return n;
        }
        DeviceError Rejected(string tag,string source,int? code) {
            InvalidateMode();
            log(tag+" "+source+" "+code);
            return new DeviceError("Device reported an error ("+(code.HasValue?code.ToString():"?")+").",code??0);
        }
        bool singleAttempt;
        // Retry only the failed query, never the enclosing action or a write.
        void RestartRead(CancellationToken stop) {
            Reset();
            log("RETRY | Retrying one read in a new session in 2 seconds");
            if(stop.CanBeCanceled) {
                if(stop.WaitHandle.WaitOne(2000))throw new OperationCanceledException(stop);
            } else Thread.Sleep(2000);
            stop.ThrowIfCancellationRequested();
            Hello();
        }
        int Read(int field) {
            try {return (int)Request(field,null);}
            catch(DeviceError e) {
                if(singleAttempt || e.Code!=-9999)throw;
                RestartRead(CancellationToken.None);
                int value=(int)Request(field,null);
                recovered=true;log("RECOVERED");return value;
            }
        }
        public double Sample(Sensor sensor,CancellationToken stop,bool singleAttempt=false) {
            stop.ThrowIfCancellationRequested();
            try {
                Hello();
                try {return Request((int)sensor,null,3,stop);}
                catch(DeviceError e) {
                    if(singleAttempt || e.Code!=-9999)throw;
                    RestartRead(stop);
                    return Request((int)sensor,null,3,stop);
                }
            } catch(OperationCanceledException) { throw; }
            catch(Exception e) {
                // Drain stale packets on next user action after a transport error.
                var d=e as DeviceError;
                bool reset=d==null || d.Code==0;
                if(reset)Reset();
                log("SENSOR "+sensor+" | "+(d==null?e.GetType().Name:d.Message));
                throw new DeviceError("Sensor read failed.",reset?0:d.Code);
            }
        }
        void Write(int field,int target){ Request(field,target); }
        void ReadMode(Snapshot s) {
            s.Mode=Read(Mode);
            if(s.Mode==3)s.Level=Read(Level);
        }
        Snapshot Act(ActionId action) {
            var s=new Snapshot();
            bool cached=UseModeCache(action);
            s.Power=cached || Read(Power)==1;
            if(!s.Power)InvalidateMode();
            else if(!cached && (int)action<=(int)ActionId.Off)powerReadAt=last;
            if(action==ActionId.On || action==ActionId.Off) {
                bool wanted=action==ActionId.On;
                if(s.Power!=wanted) {
                    Write(Power,wanted?1:0);
                    s.Power=Read(Power)==1;
                    if(s.Power!=wanted)throw new DeviceError("Could not confirm the power change.");
                    if(s.Power)powerReadAt=last;else InvalidateMode();
                } else s.Note="Power already in the requested state.";
                if(s.Power)ReadMode(s);
                return s;
            }
            if(!s.Power) {
                if(action!=ActionId.Refresh)s.Note="Device is off. Turn it on first.";
                return s;
            }
            if(action==ActionId.IonRead || action==ActionId.IonOn || action==ActionId.IonOff) {
                s.Ion=Read(Ion)==1;
                if(action!=ActionId.IonRead) {
                    bool want=action==ActionId.IonOn;
                    if(s.Ion!=want) {
                        Write(Ion,want?1:0);
                        s.Ion=Read(Ion)==1;
                        if(s.Ion!=want)throw new DeviceError("Could not confirm the negative ion setting.");
                    } else s.Note="Negative ions already in the requested state.";
                }
                return s;
            }
            s.Mode=cached?knownMode:Read(Mode);
            if(action==ActionId.Refresh) {
                if(s.Mode==3)s.Level=Read(Level);
                return s;
            }
            if(action==ActionId.Auto || action==ActionId.Favorite) {
                int want=action==ActionId.Auto?0:2;
                if(s.Mode==want)s.Note="Mode already selected.";
                else {
                    Write(Mode,want);
                    s.Mode=Read(Mode);
                    if(s.Mode!=want)throw new DeviceError("Could not confirm the mode change.");
                }
                return s;
            }
            int level=(int)action-1;
            if(level<1 || level>3)throw new ArgumentException();
            if(s.Mode==1) {
                Write(Mode,3);
                s.Mode=Read(Mode);
                if(s.Mode!=3)throw new DeviceError("Could not confirm level mode.");
            }
            if(!cached && s.Mode==3 && Read(Level)==level) {
                s.Level=level;s.Note="Level already selected.";return s;
            }
            Write(Level,level);
            ReadMode(s);
            if(s.Mode!=3 || s.Level!=level)throw new DeviceError("Could not confirm the fan level.");
            return s;
        }
        public Snapshot Run(ActionId action,bool recovery=false) {
            // A delayed check always starts a fresh session and can only read.
            if(recovery) {
                if(action!=ActionId.Refresh)throw new ArgumentException();
                Reset();
            }
            singleAttempt=recovery;
            wrote=recovered=false;
            log("ACTION "+action);
            try {
                Hello();
                var result=Act(action);
                if(result.Power && result.Mode>=0){
                    knownMode=result.Mode;
                    knownLevel=result.Level;
                }
                if(result.Power && (action==ActionId.Refresh || action==ActionId.On)) {
                    try {result.Ion=Read(Ion)==1;}
                    catch(DeviceError e) {
                        if(e.Code==0)throw;
                        log("Failed to read negative ion status.");
                        result.Note="Negative ion status unavailable.";
                    }
                }
                if(recovered)result.Note="Read succeeded on retry. "+result.Note;
                log("DONE "+(result.Mode==2?"Favorite":result.Name)
                    +(result.Ion.HasValue?" | Negative ions "+(result.Ion.Value?"on":"off"):"")+" "+result.Note);
                return result;
            } catch(Exception e) {
                Reset();
                var se=e as SocketException;
                string msg=e is DeviceError ? e.Message : se!=null ?
                    (se.SocketErrorCode==SocketError.TimedOut?"No response. Check Wi-Fi and the IP address.":"Network error ("+se.SocketErrorCode+").") :
                    "Could not process the response. Check the connection.";
                if(wrote)msg+=" The device may have received the command. Refresh to check.";
                log("FAILED "+e.GetType().Name+" "+msg);
                throw new DeviceError(msg);
            }
        }
    }
}
