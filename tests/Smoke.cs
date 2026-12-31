using System;
using System.Drawing;
using System.Net;
using System.IO;
using System.Text;
using System.Runtime.Serialization.Json;
using System.Reflection;

namespace Purifier4 {
    // Uses only a temporary test folder. No access to real device or user settings.
    static class Smoke {
        static void Check(bool ok, string name) {
            if (!ok) throw new Exception(name);
        }
        static T Parse<T>(string json) {
            using (var input = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(input);
        }
        static void CheckResponses() {
            var model = Parse<Purifier.ModelReply>(
                @"{""id"":1,""result"":{""model"":""zhimi.airp.mb5""}}");
            Check(model.id == 1 && model.result.model == "zhimi.airp.mb5" && model.error == null, "model");
            var reply = Parse<Reply>(
                @"{""id"":2,""result"":[{""did"":""sample"",""code"":0,""siid"":3,""piid"":7,""value"":22.5}]}");
            var item = reply.result[0];
            Check(reply.id == 2 && reply.error == null && item.did == "sample" && item.code == 0 &&
                  item.siid == 3 && item.piid == 7 && Convert.ToDouble(item.value) == 22.5, "reading");
            var failed = Parse<Reply>(@"{""id"":3,""error"":{""code"":-1}}");
            Check(failed.error.code == -1 && failed.result == null && failed.error.value == null, "error reply");
            var flag = Parse<Entry>(@"{""value"":false}");
            Check(flag.value is bool && !(bool)flag.value && flag.code == null, "switch");
        }
        static void CheckProfile() {
            string folder=Path.Combine(Path.GetTempPath(),"Purifier4-tests-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try {
                var files=new ProfileFiles(folder);
                files.BeginSession();
                Check(Directory.GetFiles(folder).Length==0,"clean start");
                string previous=Path.Combine(folder,"baglanti.dat");
                string position=Path.Combine(folder,"sicaklik.txt");
                string log=Path.Combine(folder,"son-oturum.log");
                string other=Path.Combine(folder,"keep.txt");
                File.WriteAllBytes(previous,new byte[]{0,1,128,255});
                File.WriteAllText(position,"0");
                File.WriteAllText(log,"previous session");
                File.WriteAllText(other,"keep");
                File.WriteAllText(files.Appearance,"preferences");
                Check(files.SavedConnection==previous && files.SavedTaskbar==position,"legacy fallback");
                files.BeginSession();
                Check(!File.Exists(previous) && !File.Exists(position) && !File.Exists(log),"migration");
                Check(Path.GetFileName(files.Connection)=="connection.dat" &&
                      Path.GetFileName(files.Taskbar)=="taskbar.ini" &&
                      Path.GetFileName(files.Session)=="session.log","profile names");
                Check(BitConverter.ToString(File.ReadAllBytes(files.SavedConnection))=="00-01-80-FF" &&
                      File.ReadAllText(files.SavedTaskbar)=="0","preserve previous data");
                File.WriteAllText(previous,"older");
                File.WriteAllText(position,"800");
                File.WriteAllText(files.Session,"old session");
                files.BeginSession();
                Check(!File.Exists(files.Session) && File.ReadAllText(files.Appearance)=="preferences" &&
                      File.ReadAllText(files.SavedTaskbar)=="0" &&
                      BitConverter.ToString(File.ReadAllBytes(files.SavedConnection))=="00-01-80-FF","current wins");
                files.ForgetConnection();
                files.DisableTaskbar();
                files.BeginSession();
                Check(!File.Exists(files.SavedConnection) && !File.Exists(files.SavedTaskbar),"no stale restore");
                File.WriteAllText(log,"legacy");
                File.WriteAllText(files.Session,"test");
                files.Clear();
                Check(Directory.GetFiles(folder).Length==1 && File.ReadAllText(other)=="keep","safe cleanup");
            } finally {
                Directory.Delete(folder,true);
            }
        }
        static int Main() {
            CheckProfile();
            CheckResponses();
            string license = Program.LicenseText().Replace("\r", "").Replace("\n", " ");
            Check(license.Contains("MIT License") && license.Contains("ElectusANK") &&
                  license.Contains("OTHER DEALINGS IN THE SOFTWARE."), "embedded license");
            Check(Lang.Names.Length == 12 && Lang.Codes.Length == 12, "languages");
            for (int i = 0; i < Lang.Names.Length; i++) {
                Lang.Index = i;
                Check(!String.IsNullOrEmpty(Lang.T("settings")), "settings");
                Check(string.Format(Lang.T("bounds"),1792).Contains("1792"), "dynamic margin message");
                Check(Lang.Temperature(20).EndsWith(" °C"), "unit");
            }
            Lang.Index = 1;
            Check(Lang.T("settings") == "Ayarlar" && Lang.Temperature(22.5) == "22,5 °C", "TR");
            Lang.Index = 0;
            Store.Fahrenheit = true;
            Check(Lang.Temperature(0) == "32.0 °F" && Lang.Temperature(25) == "77.0 °F", "conversion");
            using (var icon = Assembly.GetExecutingAssembly().GetManifestResourceStream("Mark.ico"))
                Check(icon != null && icon.Length > 0, "icon");
            Check(!Store.Local(IPAddress.Loopback) && !Store.Local(IPAddress.IPv6Loopback), "loopback");
            foreach (int octet in new int[]{15,16,31,32}) {
                var sample = new IPAddress(new byte[]{172,(byte)octet,0,1});
                Check(Store.Local(sample) == (octet == 16 || octet == 31), "private range");
            }
            Check(TaskbarTemperature.MaxOffset(1920,96)==1792,"1080p");
            Check(TaskbarTemperature.MaxOffset(3840,144)==2432,"4K at 150%");
            foreach (int width in new[]{1280,1920,2560,3440,3840,5120,7680,15360})
            foreach (int dpi in new[]{96,101,110,120,132,144,168,192,240,288}) {
                var desk = new Rectangle(-100,0,width,1080);
                int height = 48*dpi/96;
                var task = new Rectangle(desk.X,desk.Bottom-height,width,height);
                int max = TaskbarTemperature.MaxOffset(width,dpi);
                var end = TaskbarTemperature.Place(desk,task,dpi,max);
                Check(end.Width==128*dpi/96 && task.Contains(end),"manual right edge");
                Check((max+1)*dpi/96+end.Width>width,"full available range");
                Check(TaskbarTemperature.Place(desk,task,dpi,int.MaxValue)==end,"clamp after resize");
                Check(TaskbarTemperature.Place(desk,task,dpi,-1).IsEmpty,"negative position");
                int margin = Math.Min(1573,max);
                Check(TaskbarTemperature.Place(desk,task,dpi,margin).Left==desk.Left+margin*dpi/96,"custom position");
            }
            var screen = new Rectangle(0, 0, 1920, 1080);
            foreach (int dpi in new int[]{96,120,144,168,192}) {
                int h = 48 * dpi / 96;
                var bar = new Rectangle(0, screen.Bottom - h, screen.Width, h);
                foreach (int x in new int[]{0,176,800}) {
                    Rectangle pos = TaskbarTemperature.Place(screen,bar,dpi,x);
                    Check(!pos.IsEmpty && bar.Contains(pos) && pos.Left == x*dpi/96, "placement");
                }
                bar.Y = screen.Bottom - 1;
                Check(TaskbarTemperature.Place(screen,bar,dpi,0).IsEmpty, "hidden bar");
            }
            Console.WriteLine("PASS - profile migration, device JSON, MIT license, language resources, units, icon, IPv4 boundaries and taskbar geometry.");
            return 0;
        }
    }
}
