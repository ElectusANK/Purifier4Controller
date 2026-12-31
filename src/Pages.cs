using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace Purifier4 {
    sealed partial class Window {
        enum Page { Settings,Connection,Log,Remove }
        Page page;
        void Info(string text,bool warning){
            if(configInfo!=null && !configInfo.IsDisposed){
                configInfo.Text=text;configInfo.ForeColor=warning?warn:Muted;
                if(page==Page.Settings)Fit(configInfo,12,false,6);
            }
        }
        void Navigate(Page target,bool rebuild=false){
            if(quitting || removing)return;
            bool preserve=rebuild && page==Page.Connection && ipText!=null;
            string ip=preserve?ipText.Text:address==null?"":address.ToString();
            string token=preserve?tokenText.Text:"";
            bool save=preserve?remember.Selected:Store.Has;
            if(page==Page.Settings && target!=Page.Settings)RestoreOffset();
            config.SuspendLayout();
            AcceptButton=null;
            Clear(config);tokenText=ipText=null;configInfo=null;
            page=target;
            if(target==Page.Settings)SettingsPage();
            else if(target==Page.Connection)ConnectionPage(ip,token,save);
            else if(target==Page.Log)LogPage();
            else RemovePage();
            config.ResumeLayout(true);
            if(target==Page.Remove)ActiveControl=AcceptButton as Control;
        }
        void LanguageSelect(int y){
            Glyph(config,"language",21,y-10,21,fg);
            Lab(config,T("language"),54,y-18,132,36,15,fg);
            var list=Put(config,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,
                FlatStyle=FlatStyle.Flat,BackColor=Ui.Fill,ForeColor=fg,Font=Face(15),
                MaxDropDownItems=12,IntegralHeight=false,DropDownHeight=U(274),AccessibleName=T("language")},
                202,y-13,160,28);
            list.DrawMode=DrawMode.OwnerDrawFixed;list.ItemHeight=U(22);
            list.DrawItem+=delegate(object sender,DrawItemEventArgs e){
                if(e.Index<0 || e.Index>=Lang.Names.Length)return;
                bool hit=(e.State&DrawItemState.Selected)!=0 && (e.State&DrawItemState.ComboBoxEdit)==0;
                using(var fill=new SolidBrush(hit?Ui.Accent:Ui.Fill))e.Graphics.FillRectangle(fill,e.Bounds);
                var bounds=Rectangle.Inflate(e.Bounds,-U(5),0);
                TextRenderer.DrawText(e.Graphics,Lang.Names[e.Index],list.Font,bounds,hit?Ui.Ink:Ui.Text,
                    TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter);
            };
            list.Items.AddRange(Lang.Names);list.SelectedIndex=Lang.Index;
            list.SelectionChangeCommitted+=delegate{
                int index=list.SelectedIndex;
                BeginInvoke(new Action(delegate{
                    if(!quitting && !removing && index>=0 && index!=Lang.Index){
                        Lang.Index=index;
                        if(overlay!=null)overlay.DisplayFormatChanged();
                        SaveAppearance();
                    }
                }));
            };
        }
        void SaveAppearance(){
            Rebuild();
            try{Store.WritePrefs();}catch{Info(T("preferr"),true);}
        }
        Tile Row(string key,int y,string glyph,Action click){
            var row=Btn(config,T(key),9,y,364,42,click,glyph,false,true,15);
            Rule(config,y+42);return row;
        }
        void TemperatureUnit(bool fahrenheit){
            if(Store.Fahrenheit==fahrenheit)return;
            Store.Fahrenheit=fahrenheit;
            if(overlay!=null)overlay.DisplayFormatChanged();
            SaveAppearance();
        }
        void SettingsPage(){
            Header(config,T("settings"),delegate{if(ready || busy){
                Home();
                if(Warning && !busy && client!=null)Request(ActionId.Refresh,false,false,"Returned from settings");
            }else Navigate(Page.Connection);});
            Lab(config,"v1.0.2",269,14,58,34,12,Muted).TextAlign=ContentAlignment.MiddleRight;
            Lab(config,T("look"),19,67,150,29,15,fg,true);
            LanguageSelect(115);
            Lab(config,T("style"),20,137,123,36,15,fg);
            var min=Btn(config,"Minimal",146,137,106,36,delegate{if(Store.Modern){Store.Modern=false;SaveAppearance();}});
            var mod=Btn(config,"Modern",256,137,108,36,delegate{if(!Store.Modern){Store.Modern=true;SaveAppearance();}});
            mod.Selected=Store.Modern;min.Selected=!mod.Selected;
            Rule(config,179);
            Lab(config,T("temperature"),19,185,198,31,15,fg,true);
            var celsius=Btn(config,"°C",231,185,64,31,()=>TemperatureUnit(false));
            var fahrenheit=Btn(config,"°F",299,185,65,31,()=>TemperatureUnit(true));
            Tip(celsius,"Celsius");Tip(fahrenheit,"Fahrenheit");
            celsius.Selected=!Store.Fahrenheit;fahrenheit.Selected=Store.Fahrenheit;
            Glyph(config,"temp",20,222,22,fg);
            Lab(config,T("widget"),54,217,248,32,15,fg);
            var show=Toggle(config,"widget",233,ChangeTemperature);
            show.Selected=temperatureTimer!=null;
            int y=256;
            if(show.Selected){BuildTemperatureChoice();y=343;}
            Rule(config,y);
            Glyph(config,"windows",21,y+12,19,fg);
            Lab(config,T("startup"),54,y+4,250,36,15,fg);
            startup=Toggle(config,"startup",y+22,delegate{
                try{
                    Store.Startup=!startup.Selected;
                    startup.Selected=Store.Startup;startup.Invalidate();
                }catch{Info(T("preferr"),true);}
            });
            bool err=false;
            try{startup.Selected=Store.Startup;}catch{err=true;}
            Rule(config,y+43);
            Row("connectpage",y+44,"wifi",()=>Navigate(Page.Connection));
            Row("log",y+87,"log",()=>Navigate(Page.Log));
            Row("remove",y+130,"trash",()=>Navigate(Page.Remove)).ForeColor=Ui.Red;
            configInfo=Lab(config,"",171,67,191,29,12,Muted);
            configInfo.TextAlign=ContentAlignment.MiddleRight;
            if(err)Info(T("preferr"),true);
        }
        TextBox Field(int y,bool mask){
            var t=Put(config,new TextBox{BackColor=Ui.Fill,ForeColor=fg,BorderStyle=BorderStyle.FixedSingle,
                Font=Face(16),UseSystemPasswordChar=mask,MaxLength=mask?64:15},20,y,342,32);
            t.AccessibleName=T(mask?"token":"ip");return t;
        }
        void ConnectionPage(string ip,string token,bool save){
            Header(config,T("connectpage"),()=>Navigate(Page.Settings));
            LanguageSelect(91);Rule(config,121);
            Lab(config,"Xiaomi Smart Air Purifier 4",19,135,345,31,18,fg,true);
            Lab(config,"zhimi.airp.mb5",20,167,343,23,13,Muted);
            Lab(config,T("ip"),19,202,340,25,14,fg);
            ipText=Field(230,false);ipText.Text=ip;
            Lab(config,T("token"),19,268,343,27,14,fg);
            tokenText=Field(297,true);tokenText.Text=token;
            Lab(config,T("remember"),19,339,282,39,14,fg,false,true);
            remember=Toggle(config,"remember",358,delegate{remember.Selected=!remember.Selected;remember.Invalidate();});
            remember.Selected=save;
            configInfo=Lab(config,secret!=null?T("blank"):"",19,381,344,40,13,Muted,false,true);
            var connect=Btn(config,T("connect"),18,428,346,42,Connect,null,false,false,16,true);
            connect.Selected=true;AcceptButton=connect;
            if(Store.Has){
                var forget=Btn(config,T("forget"),20,474,342,35,delegate{
                    if(working){Info(T("wait"),true);return;}
                    try{Store.Forget();ClearClient();Navigate(Page.Connection);}
                    catch{Info(T("preferr"),true);}
                },null,true);
                forget.ForeColor=Ui.Red;
            }
        }
        void LogPage(){
            Header(config,T("log"),()=>Navigate(Page.Settings));
            Lab(config,T("loginfo"),20,86,342,84,15,Muted,false,true);
            Row("openlog",189,"log",OpenLog);
            Row("export",232,"log",ExportLog);
            configInfo=Lab(config,"",20,290,340,64,14,Muted,false,true);
        }
        void ExportLog(){
            try{
                using(var dialog=new SaveFileDialog{
                    Title=T("export"),Filter="TXT (*.txt)|*.txt",
                    FileName="Purifier4-v1.0.2-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt",
                    DefaultExt="txt",AddExtension=true,OverwritePrompt=true,RestoreDirectory=true
                }){
                    dialogOpen=true;
                    try{if(dialog.ShowDialog(this)!=DialogResult.OK)return;}
                    finally{dialogOpen=false;}
                    Store.ExportLog(dialog.FileName);
                    Info(T("saved"),false);
                }
            }catch{Info(T("logfail"),true);}
        }
        void OpenLog(){
            try{
                var editor=Path.Combine(Environment.SystemDirectory,"notepad.exe");
                Process.Start(new ProcessStartInfo(editor,"\""+Store.LogFile+"\""){UseShellExecute=false});
            }catch{Info(T("logfail"),true);}
        }
        void RemovePage(){
            Header(config,T("remove"),()=>Navigate(Page.Settings));
            Glyph(config,"trash",20,93,37,Ui.Red);
            Lab(config,T("ask"),19,145,344,42,21,fg,true);
            Lab(config,T("impact"),19,196,344,140,16,fg,false,true);
            configInfo=Lab(config,"",19,337,344,75,13,Ui.Red,false,true);
            var cancel=Btn(config,T("cancel"),18,442,168,49,()=>Navigate(Page.Settings));
            var confirm=Btn(config,T("confirm"),195,442,169,49,Erase,null,false,false,15,true);
            confirm.Selected=confirm.Danger=true;AcceptButton=cancel;ActiveControl=cancel;
        }
        async void Erase(){
            if(working || removing || quitting || page!=Page.Remove){Info(T("wait"),true);return;}
            removing=true;Info(T("wait"),false);
            try{
                await Removal.Start(T("failremove"));
                removing=false;Quit();
            }catch{
                removing=false;Info(T("failremove"),true);
            }
        }
    }
}
