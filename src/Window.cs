using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net;
using System.Windows.Forms;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Purifier4 {
    sealed partial class Window:Form {
        const string AppName="Purifier 4 Controller";
        const int W=382,H=516;
        public static readonly Color Mint=Color.FromArgb(83,226,191);
        static Color fg {get{return Ui.Text;}}
        static Color Muted {get{return Ui.Dim;}}
        static Color warn {get{return Ui.Warn;}}
        static string T(string key){return Lang.T(key);}
        readonly NotifyIcon tray=new NotifyIcon();
        readonly ContextMenuStrip menu=new ContextMenuStrip();
        readonly Board home=new Board(),config=new Board();
        readonly ToolTip hint=new ToolTip();
        readonly Tile[] actions=new Tile[6];
        readonly Label[] measurements=new Label[3];
        readonly double?[] values=new double?[3];
        readonly Dictionary<string,Font> fonts=new Dictionary<string,Font>();
        Label state,feedback,ionState,configInfo;
        Hero hero;
        Signal dot;
        Tile ionSwitch,powerSwitch,remember,startup;
        TextBox ipText,tokenText;
        float scale;
        bool editing,quitting,ready,dialogOpen,removing,saveChecked,themeQueued;
        readonly Stopwatch deactivated=new Stopwatch();
        IPAddress address;
        byte[] secret;
        Purifier client;
        Snapshot lastMode;
        bool? lastIon;
        int U(int v){return (int)Math.Round(v*scale);}
        Font Face(float size,bool bold=false){
            string key=size.ToString(CultureInfo.InvariantCulture)+(bold?"b":"n");
            Font f;
            if(!fonts.TryGetValue(key,out f)){
                f=new Font("Segoe UI",size*scale,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
                fonts[key]=f;
            }
            return f;
        }
        TControl Put<TControl>(Control parent,TControl c,int x,int y,int w,int h) where TControl:Control {
            c.SetBounds(U(x),U(y),U(x+w)-U(x),U(y+h)-U(y));
            parent.Controls.Add(c);
            return c;
        }
        void Fit(Control control,int size,bool bold,int pad){
            var f=Face(size,bold);
            while(size>10 && TextRenderer.MeasureText(control.Text,f,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width>control.Width-U(pad))
                f=Face(--size,bold);
            control.Font=f;
        }
        Label Lab(Control host,string text,int x,int y,int w,int h,int size,Color color,bool bold=false,bool wrap=false){
            var l=Put(host,new Label{Text=text,TextAlign=ContentAlignment.MiddleLeft,ForeColor=color,
                BackColor=host.BackColor,UseMnemonic=false,AutoSize=false},x,y,w,h);
            if(wrap)l.Font=Face(size,bold);
            else Fit(l,size,bold,6);
            return l;
        }
        Tile Btn(Control host,string text,int x,int y,int w,int h,Action onClick,string glyph=null,bool plain=false,bool row=false,int size=14,bool bold=false){
            var b=Put(host,new Tile{Plain=plain,Text=text,ForeColor=fg,Glyph=glyph,Zoom=scale,Row=row},x,y,w,h);
            Fit(b,size,bold,row?80:glyph==null?10:37);
            b.Click+=delegate{if(!removing && !quitting)onClick();};return b;
        }
        void Tip(Control c,string text){hint.SetToolTip(c,text);c.AccessibleName=text;}
        Tile Toggle(Control host,string key,int y,Action click){
            var b=Btn(host,"",308,y-14,56,28,click);
            b.Switch=true;b.AccessibleName=T(key);b.AccessibleRole=AccessibleRole.CheckButton;
            return b;
        }
        void Rule(Control host,int y,int x=18){Put(host,new Panel{BackColor=Ui.Line},x,y,W-x*2,1);}
        void Glyph(Control host,string name,int x,int y,int size,Color color){
            var c=Put(host,new Board(),x,y,size,size);
            c.Paint+=delegate(object s,PaintEventArgs e){Ui.Glyph(e.Graphics,name,c.Width/2f,c.Height/2f,c.Height*.94f,color);};
        }
        static void Clear(Control c){
            while(c.Controls.Count!=0)c.Controls[0].Dispose();
        }
        static bool LightTheme(){
            try{return Convert.ToInt32(Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme",1))!=0;}catch{return true;}
        }
        [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr handle,int attr,ref int value,int size);
        protected override void OnHandleCreated(EventArgs e){
            base.OnHandleCreated(e);
            if(Environment.OSVersion.Platform==PlatformID.Win32NT){
                int corner=2;
                try{DwmSetWindowAttribute(Handle,33,ref corner,4);}catch{}
            }
        }
        protected override void WndProc(ref Message m){
            base.WndProc(ref m);
            if((m.Msg==0x1a || m.Msg==0x031a || m.Msg==0x7e) && IsHandleCreated && !themeQueued && !quitting){
                themeQueued=true;
                BeginInvoke(new Action(delegate{themeQueued=false;if(!quitting && Visible && !removing)CheckTheme();}));
            }
        }
        void CheckTheme(){
            bool light=LightTheme();
            float zoom=GetScale();
            if(light==Ui.Light && Math.Abs(zoom-scale)<.001f)return;
            if(dialogOpen)return;
            scale=zoom;Ui.Palette(light);Rebuild();
            if(Visible)Position();
        }
        float GetScale(){
            float zoom;
            using(var g=Graphics.FromHwnd(IntPtr.Zero))zoom=Math.Max(1f,g.DpiX/96f);
            var r=Screen.FromPoint(Cursor.Position).WorkingArea;
            return Math.Min(zoom,Math.Max(.65f,Math.Min((r.Height-22)/(float)H,(r.Width-22)/(float)W)));
        }
        public Window(){
            AutoScaleMode=AutoScaleMode.None;
            Ui.Palette(LightTheme());scale=GetScale();
            Text=AppName;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=true;
            FormBorderStyle=FormBorderStyle.None;KeyPreview=true;DoubleBuffered=true;
            using(var image=Assembly.GetExecutingAssembly().GetManifestResourceStream("Mark.ico"))Icon=new Icon(image,32,32);
            Controls.Add(home);Controls.Add(config);config.Hide();
            home.Dock=config.Dock=DockStyle.Fill;
            Rebuild();BuildTray();
            recoveryTimer.Tick+=RecoveryTick;
            panelTimer.Tick+=PanelTick;
            VisibleChanged+=delegate{RestartPanelTimer();PlanTemperature();};
            Deactivate+=delegate{
                if(!dialogOpen && Visible && !quitting && !removing){deactivated.Restart();Conceal();}
            };
            KeyDown+=delegate(object s,KeyEventArgs e){
                if(e.KeyCode!=Keys.Escape || removing || dialogOpen)return;
                if(editing && page==Page.Remove)Navigate(Page.Settings);
                else Conceal();
                e.SuppressKeyPress=true;
            };
            FormClosing+=delegate(object s,FormClosingEventArgs e){
                if(!quitting && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Conceal();}
            };
            FormClosed+=delegate{
                quitting=true;StopTemperature();panelTimer.Dispose();CancelRecovery();recoveryTimer.Dispose();StopSensors();
                if(!working)ClearClient();
                tray.Visible=false;tray.Dispose();menu.Dispose();hint.Dispose();
                Application.ExitThread();
            };
        }
        protected override void Dispose(bool disposing){
            base.Dispose(disposing);
            if(disposing){foreach(var f in fonts.Values)f.Dispose();fonts.Clear();}
        }
        void Rebuild(){
            SuspendLayout();home.SuspendLayout();
            ClientSize=new Size(U(W),U(H));
            Font=Face(14);ForeColor=fg;BackColor=home.BackColor=config.BackColor=Ui.Bg;
            Clear(home);
            BuildHome();
            RefreshMenu();
            if(editing)Navigate(page,true);
            home.ResumeLayout();ResumeLayout(true);
            PaintState(pending??active);RenderMeasurements();
        }
        public void Begin(bool quiet) {
            var handle=Handle;
            tray.Visible=true;
            string problem=null;
            try {if(Store.Has)secret=Store.Load(ref address);}
            catch{problem=T("tokerr");}
            LoadTemperature();
            if(secret==null)Config(problem);
            else {client=new Purifier(address,secret,Store.Log);ready=true;Home();}
            if(!quiet)BeginInvoke(new Action(OpenPanel));
        }
        void Header(Control host,string title,Action back){
            int x=18;
            if(back!=null){
                var go=Btn(host,"",8,12,36,38,back,"back",true);Tip(go,T("back"));x=51;
            }
            var mark=Put(host,new Board(),x,14,34,34);
            mark.Paint+=delegate(object sender,PaintEventArgs e){
                Ui.DrawMark(e.Graphics,mark.ClientSize);
            };
            Lab(host,title,x+44,10,host==home?225:page==Page.Settings?168:231,42,18,fg,true);
            if(host==home)Tip(Btn(host,"",291,11,39,40,()=>Config(null),"gear",true),T("settings"));
            Tip(Btn(host,"",335,11,36,40,Conceal,"close",true),T("hide"));
            Rule(host,62,0);
        }
        string ActionName(int i){
            if(i==0)return T("refresh");
            if(i==1)return T("auto");
            if(i==5)return "♡";
            if(i>=6)return T(i==6?"enable":"disable");
            return T("level")+" "+(i-1);
        }
        void BuildHome(){
            Header(home,AppName,null);
            bool modern=Store.Modern;
            hero=null;
            int statusY=modern?493:94;
            dot=Put(home,new Signal(),21,statusY-5,11,11);
            feedback=Lab(home,"",39,statusY-15,modern?325:200,30,13,Muted);
            int refreshY=modern?253:77;
            actions[0]=Btn(home,T("refresh"),modern?252:245,refreshY,modern?112:119,34,()=>UserAction(ActionId.Refresh,"Panel"),"refresh");
            if(modern){
                hero=Put(home,new Hero(),0,63,W,183);
                Glyph(home,"temp",17,258,24,fg);Glyph(home,"water",137,258,23,fg);
                Put(home,new Panel{BackColor=Ui.Line},124,257,1,26);
                // Keep the tray text in step with the hero without a second PM label.
                var dustText=new Label{Text="—"};measurements[0]=dustText;
                hero.Disposed+=delegate{dustText.Dispose();};
                measurements[1]=Lab(home,"—",45,250,78,39,17,fg,true);
                measurements[2]=Lab(home,"—",165,250,82,39,17,fg,true);
                Rule(home,293);
            }else{
                var card=Put(home,new Board(),18,127,346,85);
                card.Paint+=delegate(object sender,PaintEventArgs e){
                    var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                    Ui.Box(g,1,1,card.Width-2,card.Height-2,U(9),Ui.Fill,Ui.Edge);
                };
                string[] titles={"PM2.5",T("temperature"),T("humidity")};
                for(int i=0;i<3;i++){
                    if(i>0)Put(card,new Panel{BackColor=Ui.Edge},115*i,16,1,53);
                    var label=Lab(card,titles[i],3+i*115,9,109,26,14,Muted);
                    measurements[i]=Lab(card,"—",3+i*115,35,109,39,19,fg,true);
                    label.TextAlign=measurements[i].TextAlign=ContentAlignment.MiddleCenter;
                    label.BackColor=measurements[i].BackColor=Ui.Fill;
                }
                Lab(home,T("mode"),19,276,330,34,15,fg,true);
            }
            measurements[1].AccessibleName=T("temperature");measurements[2].AccessibleName=T("humidity");
            int powerY=modern?322:243;
            Glyph(home,"power",19,powerY-12,24,fg);
            Lab(home,T("device"),54,powerY-18,135,36,16,fg,true);
            state=Lab(home,"—",191,powerY-18,109,36,15,Muted);
            state.TextAlign=ContentAlignment.MiddleRight;
            powerSwitch=Toggle(home,"device",powerY,SwitchPower);
            for(int j=0;j<5;j++){
                int i=new[]{1,5,2,3,4}[j];
                string glyph=i==5?"heart":modern && i>1?"wind":null;
                string label=i==5?"":modern && i>1?(i-1).ToString():ActionName(i);
                int x=modern?17+j*70:j<2?17+177*j:17+(j-2)*118;
                int y=modern?350:j<2?314:374;
                int width=modern?68:j<2?171:112;
                var a=Btn(home,label,x,y,width,modern?51:50,()=>UserAction((ActionId)i,"Panel"),glyph,false,false,modern?16:17,!modern || i==1);
                Tip(a,i==5?T("fav"):ActionName(i));actions[i]=a;
            }
            int ionY=modern?442:476;
            Rule(home,modern?415:444);
            Glyph(home,"ion",19,ionY-12,23,fg);
            Lab(home,T("ion"),54,ionY-18,150,36,15,fg);
            ionState=Lab(home,"—",205,ionY-18,95,36,14,Muted);
            ionState.TextAlign=ContentAlignment.MiddleRight;
            ionSwitch=Toggle(home,"ion",ionY,SwitchIon);
            if(modern)Rule(home,469);
        }

        void RenderMeasurements(){
            for(int i=0;i<3;i++){
                var l=measurements[i];
                l.Text=values[i].HasValue?Lang.Number(values[i].Value,i):"—";
                if(l.Parent!=null)Fit(l,Store.Modern?17:19,true,6);
            }
            if(hero!=null)hero.UpdateValue(values[0],lastMode==null||lastMode.Power);
            UpdateTip();
        }
        void SwitchPower(){
            if(lastMode==null){UserAction(ActionId.Refresh,"Panel");return;}
            UserAction(lastMode.Power?ActionId.Off:ActionId.On,"Panel");
        }
        void Config(string trouble){
            if(quitting || removing || busy)return;
            panelTimer.Stop();CancelRecovery();
            if(nextSensor<order.Length && lastMode!=null)sensorStale=true;
            StopSensors();editing=true;
            home.Hide();config.Show();
            Navigate(!ready?Page.Connection:Page.Settings);
            if(trouble!=null)Info(trouble,true);
        }
        void Home(){
            RestoreOffset();
            editing=false;AcceptButton=null;
            if(tokenText!=null)tokenText.Clear();
            config.Hide();Clear(config);tokenText=ipText=null;
            home.Show();RestartPanelTimer();PlanTemperature();
        }
        void ClearClient(){
            if(client!=null)client.Dispose();client=null;
            if(secret!=null)Array.Clear(secret,0,secret.Length);secret=null;ready=false;
            if(!quitting)ClearDisplay();
            ForgetTemperature();
        }
        void Connect(){
            if(working || removing || quitting){Info(T("wait"),true);return;}
            IPAddress ip;
            string str=tokenText.Text.Trim();
            if(!IPAddress.TryParse(ipText.Text.Trim(),out ip)||!Store.Local(ip)||ip.ToString()!=ipText.Text.Trim()){
                Info(T("iperr"),true);return;
            }
            byte[] key;
            if(str.Length==0 && secret!=null)key=(byte[])secret.Clone();
            else {
                if(!System.Text.RegularExpressions.Regex.IsMatch(str,@"\A[0-9a-fA-F]{32}\z")){
                    Info(T("tokerr"),true);return;
                }
                key=new byte[16];for(int i=0;i<16;i++)key[i]=Convert.ToByte(str.Substring(i*2,2),16);
            }
            saveChecked=remember.Selected;
            CancelRecovery();StopSensors();
            ClearClient();address=ip;secret=key;client=new Purifier(address,secret,Store.Log);
            Store.Log("CLICK | Connect");
            Home();Request(ActionId.Refresh,true,false,"Connection check");
        }
        void Position(){
            var r=Screen.FromPoint(Cursor.Position).WorkingArea;
            Location=new Point(Math.Max(r.Left,r.Right-Width-U(12)),Math.Max(r.Top,r.Bottom-Height-U(12)));
        }
        void Conceal(){
            if(dialogOpen || removing)return;
            Hide();
            if(editing){
                RestoreOffset();
                if(ready && client!=null)Home();
                else if(page==Page.Remove)Navigate(Page.Settings);
            }
        }
        void OpenPanel(){ShowPanel(false);}
        void ShowPanel(bool manual){
            if(quitting || removing)return;
            deactivated.Reset();CheckTheme();
            if(!Visible){Position();Show();}
            Activate();
            if(editing){
                if(page==Page.Connection)(address==null?ipText:tokenText).Focus();
            }else if(manual)UserAction(ActionId.Refresh,"Tray");
            else Request(ActionId.Refresh,false,false,"Panel opened");
        }
        void Quit(){
            if(quitting || removing)return;
            quitting=true;StopTemperature();panelTimer.Stop();CancelRecovery();StopSensors();
            DiscardWaiting("Exit");
            if(!working)Close();
            else {feedback.Text=T("wait");tray.Text=T("wait");}
        }
        ToolStripItem cfgItem;
        void RefreshMenu(){
            menu.SuspendLayout();
            while(menu.Items.Count>0){var old=menu.Items[0];menu.Items.RemoveAt(0);old.Dispose();}
            menu.BackColor=Ui.Bg;menu.ForeColor=fg;
            menu.Renderer=new MenuColors();
            menu.Items.Add(T("panel"),null,delegate{OpenPanel();});
            menu.Items.Add(new ToolStripSeparator());
            for(int i=0;i<8;i++){
                if(i==6)menu.Items.Add(new ToolStripSeparator());
                var id=(ActionId)i;
                var item=menu.Items.Add(ActionName(i),null,delegate{
                    if(id==ActionId.Refresh)ShowPanel(true);
                    else if(!editing && client!=null)UserAction(id,"Tray");
                });
                item.Tag=id;
                if(i==5){
                    item.AccessibleName=T("fav");
                    item.Text=" ";
                    item.Paint+=delegate(object sender,PaintEventArgs e){
                        var target=(ToolStripItem)sender;
                        Ui.Glyph(e.Graphics,"heart",U(40),target.Height*.5f,Math.Min(U(18),target.Height-2),fg);
                    };
                }
            }
            menu.Items.Add(new ToolStripSeparator());
            cfgItem=menu.Items.Add(T("settings"),null,delegate{
                if(!busy && !removing){if(!editing)Config(null);if(page!=Page.Settings)Navigate(Page.Settings);OpenPanel();}
            });
            menu.Items.Add(T("quit"),null,delegate{Quit();});
            menu.ResumeLayout();
        }
        sealed class MenuColors:ToolStripProfessionalRenderer {
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Ui.Bg);}
            protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
                using(var p=new Pen(Ui.Line))e.Graphics.DrawLine(p,6,2,e.Item.Width-6,2);
            }
            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
                if(e.Item.Selected)using(var b=new SolidBrush(Ui.Hover))e.Graphics.FillRectangle(b,new Rectangle(Point.Empty,e.Item.Size));
            }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
                e.TextColor=e.Item.Enabled?Ui.Text:Ui.Dim;base.OnRenderItemText(e);
            }
        }
        void BuildTray(){
            tray.Icon=Icon;tray.Text=AppName;tray.ContextMenuStrip=menu;
            tray.MouseClick+=delegate(object s,MouseEventArgs e){
                if(e.Button!=MouseButtons.Left || removing)return;
                if(Visible){Conceal();return;}
                if(deactivated.IsRunning && deactivated.ElapsedMilliseconds<240){deactivated.Reset();return;}
                OpenPanel();
            };
            menu.Opening+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
                if(removing || quitting || dialogOpen){e.Cancel=true;return;}
                foreach(ToolStripItem item in menu.Items)
                    if(item.Tag is ActionId)item.Enabled=client!=null&&!editing&&!quitting;
                cfgItem.Enabled=!busy;
            };
        }
    }
}
