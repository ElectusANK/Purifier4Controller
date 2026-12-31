using System;
using System.IO;
using System.Text;
using System.Net;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Reflection;
using Microsoft.Win32;
[assembly:AssemblyCompany("ElectusANK")]
[assembly:AssemblyCopyright("© ElectusANK")]
[assembly:AssemblyFileVersion("1.0.1.0")]
[assembly:AssemblyTitle("Purifier 4 Controller")]
[assembly:AssemblyProduct("Purifier 4 Controller")]
[assembly:AssemblyVersion("1.0.1.0")]
namespace Purifier4 {
    static class Store {
        public static readonly string Dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Purifier4Controller");
        static string file=Path.Combine(Dir,"baglanti.dat");
        public static string LogFile=Path.Combine(Dir,"son-oturum.log");
        public static bool Has { get {return File.Exists(file);} }
        static readonly object logLock=new object();
        public static void ExportLog(string path) {
            if(String.Equals(Path.GetFullPath(path),WidgetFile,StringComparison.OrdinalIgnoreCase) ||
               !String.Equals(Path.GetExtension(path),".txt",StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException();
            byte[] snapshot;
            lock(logLock) snapshot=File.ReadAllBytes(LogFile);
            File.WriteAllBytes(path,snapshot);
        }
        public static bool Removing;
        public static void Log(string text) {
            if(Removing)return;
            lock(logLock)
            try {Directory.CreateDirectory(Dir); File.AppendAllText(LogFile,DateTime.Now.ToString("[HH:mm:ss.fff] ",System.Globalization.CultureInfo.InvariantCulture)+text+Environment.NewLine,Encoding.UTF8);}catch{}
        }
        public static bool Local(IPAddress ip) {
            if(ip==null || ip.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork)return false;
            byte[] b=ip.GetAddressBytes();
            return b[0]==10 || (b[0]==192 && b[1]==168) || (b[0]==172 && b[1]>=16 && b[1]<=31);
        }
        public static void Save(IPAddress ip,byte[] token) {
            Directory.CreateDirectory(Dir);
            byte[] data=new byte[20];
            try {
                ip.GetAddressBytes().CopyTo(data,0);token.CopyTo(data,4);
                var blob=ProtectedData.Protect(data,null,DataProtectionScope.CurrentUser);
                File.WriteAllBytes(file,blob);
            }finally{Array.Clear(data,0,data.Length);}
        }
        public static byte[] Load(ref IPAddress ip) {
            byte[] buf=ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser);
            try {
                if(buf.Length!=20)throw new InvalidDataException();
                var addr=new IPAddress(new byte[]{buf[0],buf[1],buf[2],buf[3]});
                if(!Local(addr))throw new InvalidDataException();
                var secret=new byte[16];Array.Copy(buf,4,secret,0,16);ip=addr;return secret;
            }finally{Array.Clear(buf,0,buf.Length);}
        }
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string EntryName="Purifier4Controller";
        public static bool Startup {
            get {
                using(var key=Registry.CurrentUser.OpenSubKey(RunKey))
                    return key!=null && key.GetValue(EntryName)!=null;
            }
            set {
                using(var key=value ? Registry.CurrentUser.CreateSubKey(RunKey) : Registry.CurrentUser.OpenSubKey(RunKey,true)){
                    if(value) key.SetValue(EntryName,"\""+Application.ExecutablePath+"\" --tray",RegistryValueKind.String);
                    else if(key!=null)key.DeleteValue(EntryName,false);
                }
                if(Startup!=value)throw new IOException();
            }
        }
        public static void Forget(){if(Has)File.Delete(file);}
        static readonly string WidgetFile=Path.Combine(Dir,"sicaklik.txt");
        public static int WidgetOffset {
            get {
                int x;
                return File.Exists(WidgetFile) && int.TryParse(File.ReadAllText(WidgetFile),out x)
                    && x>=0 && x<=800 ? x : -1;
            }
            set {
                if(value==-1){if(File.Exists(WidgetFile))File.Delete(WidgetFile);return;}
                if(value<0 || value>800)throw new ArgumentOutOfRangeException();
                Directory.CreateDirectory(Dir);
                File.WriteAllText(WidgetFile,value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        static readonly string Prefs=Path.Combine(Dir,"appearance.ini");
        public static bool Modern=true,Fahrenheit;
        public static void ReadPrefs(){
            try{
                if(!File.Exists(Prefs))return;
                string[] data=File.ReadAllLines(Prefs);
                if(data.Length>=2){
                    Lang.Index=Math.Max(0,Array.IndexOf(Lang.Codes,data[0]));
                    Modern=data[1]!="Minimal";
                    Fahrenheit=data.Length>=3 && data[2]=="F";
                }
            }catch{}
        }
        public static void WritePrefs(){
            Directory.CreateDirectory(Dir);
            File.WriteAllLines(Prefs,new[]{Lang.Codes[Lang.Index],Modern?"Modern":"Minimal",Fahrenheit?"F":"C"});
        }
        public static void ClearAll() {
            WidgetOffset=-1;
            if(File.Exists(Prefs))File.Delete(Prefs);
            Startup=false;
            Forget();
            if(File.Exists(LogFile))File.Delete(LogFile);
            // Never recursively remove unknown files, even in the app's own folder.
            if(Directory.Exists(Dir) && Directory.GetFileSystemEntries(Dir).Length==0)Directory.Delete(Dir);
        }
    }
    static class Program {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        internal static string LicenseText() {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("LICENSE"))
            using(var reader=new StreamReader(stream,Encoding.UTF8))
                return reader.ReadToEnd();
        }
        [STAThread] static void Main(string[] args) {
            if(Environment.OSVersion.Platform==PlatformID.Win32NT) SetProcessDPIAware();
            if(Array.IndexOf(args,"--license")>=0) {
                MessageBox.Show(LicenseText(),"Purifier 4 Controller - MIT License");
                return;
            }
            bool quiet=Array.IndexOf(args,"--tray")>=0;
            Store.ReadPrefs();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using(var mutex=new Mutex(false,@"Local\XiaomiPurifierMb5Control")) {
                bool held;
                try {held=mutex.WaitOne(0);}catch(AbandonedMutexException){held=true;}
                if(!held) {
                    if(!quiet)MessageBox.Show(Lang.T("running"),"Purifier 4 Controller");
                    return;
                }
                try {
                    try {File.Delete(Store.LogFile);}catch{}
                    Store.Log("Purifier 4 Controller v1.0.1");
                    using(var app=new Window()) {
                        app.Begin(quiet);
                        Application.Run();
                    }
                }finally{mutex.ReleaseMutex();}
            }
        }
    }
}
