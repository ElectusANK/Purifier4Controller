using System;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;

namespace Purifier4 {
    sealed partial class Window {
        const int TemperaturePeriod=300000;
        readonly Stopwatch temperatureAge=new Stopwatch();
        System.Windows.Forms.Timer temperatureTimer;
        bool temperatureDue;
        double? temperature;
        int savedOffset=176,previewOffset=176;
        TextBox leftOffset;
        RangeBar slider;
        TaskbarTemperature overlay;

        void BuildTemperatureChoice(){
            int limit=TaskbarTemperature.CurrentMaximum();
            int current=Math.Min(previewOffset,limit);
            Lab(config,T("offset"),46,251,177,27,14,fg);
            var offsetBox=Put(config,new Board(),254,250,108,28);
            offsetBox.Paint+=delegate(object source,PaintEventArgs e){
                e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Ui.Box(e.Graphics,1,1,offsetBox.Width-2,offsetBox.Height-2,U(6),Ui.Fill,Ui.Edge);
            };
            leftOffset=Put(offsetBox,new TextBox{BackColor=Ui.Fill,ForeColor=fg,BorderStyle=BorderStyle.None,
                TextAlign=HorizontalAlignment.Center,Font=Face(15),MaxLength=Math.Max(5,limit.ToString().Length),Text=current.ToString(),
                AccessibleName=T("offset")+" (px)"},7,4,60,20);
            leftOffset.Top=(offsetBox.Height-leftOffset.Height)/2;
            Lab(offsetBox,"px",74,2,27,24,13,Muted).BackColor=Ui.Fill;
            slider=Put(config,new RangeBar{Maximum=limit,Value=current,AccessibleName=T("offset")},12,278,358,26);
            var reset=Btn(config,T("reset"),13,305,123,34,delegate{slider.Change(Math.Min(176,slider.Maximum));SaveOffset();},null,true);
            reset.ForeColor=Ui.Accent;
            var save=Btn(config,T("save"),229,305,135,34,SaveOffset,null,false,false,14,true);
            save.Selected=true;
            slider.Change=delegate(int n){leftOffset.Text=n.ToString();};
            leftOffset.TextChanged+=delegate{
                int x;
                if(!TryOffset(out x)){Info(string.Format(T("bounds"),slider.Maximum),true);return;}
                Info("",false);
                previewOffset=slider.Value=x;slider.Invalidate();RenderOverlay();
            };
            leftOffset.KeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;SaveOffset();}
            };
        }
        void RefreshPositionRange(){
            if(!editing || page!=Page.Settings || slider==null || slider.IsDisposed)return;
            int limit=TaskbarTemperature.CurrentMaximum();
            if(slider.Maximum==limit)return;
            slider.Maximum=limit;
            int current=Math.Min(limit,previewOffset);slider.Value=current;
            leftOffset.Text=current.ToString();slider.Invalidate();
        }
        bool TryOffset(out int x){
            return int.TryParse(leftOffset.Text,System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,out x) && x>=0 && x<=slider.Maximum;
        }
        void SaveOffset(){
            int x;
            if(!TryOffset(out x)){Info(string.Format(T("bounds"),slider.Maximum),true);return;}
            try{
                Store.WidgetOffset=x;savedOffset=previewOffset=x;
                leftOffset.Text=x.ToString();Info(T("saved"),false);
            }catch{Info(T("preferr"),true);}
        }
        void RestoreOffset(){
            if(previewOffset==savedOffset)return;
            previewOffset=savedOffset;RenderOverlay();
        }
        void RenderOverlay(){
            if(overlay!=null)overlay.Set(previewOffset,temperatureAge.ElapsedMilliseconds<TemperaturePeriod?temperature:null);
        }
        void LoadTemperature(){
            try{
                int saved=Store.WidgetOffset;
                if(saved<0)return;
                previewOffset=savedOffset=saved;
                EnableTemperature();
            }catch{
                StopTemperature();
                Store.Log("TEMPERATURE | Could not start the indicator");
            }
        }
        void ChangeTemperature(){
            if(quitting || removing)return;
            bool starting=temperatureTimer==null;
            try{
                if(starting){
                    EnableTemperature();
                    Store.WidgetOffset=savedOffset;
                }else{
                    Store.WidgetOffset=-1;RestoreOffset();StopTemperature();
                }
                Navigate(Page.Settings);
            }catch{
                if(starting)StopTemperature();
                Info(T("preferr"),true);
            }
        }
        void EnableTemperature(){
            if(temperatureTimer==null){
                temperatureTimer=new System.Windows.Forms.Timer();
                temperatureTimer.Tick+=TemperatureTick;
                if(Environment.OSVersion.Platform==PlatformID.Win32NT)
                    overlay=new TaskbarTemperature();
                Store.Log("TEMPERATURE | Indicator enabled");
            }
            if(overlay!=null)overlay.Set(previewOffset,temperatureAge.ElapsedMilliseconds<TemperaturePeriod?temperature:null);
            PlanTemperature();
        }
        void StopTemperature(){
            if(temperatureTimer!=null){temperatureTimer.Dispose();temperatureTimer=null;}
            if(overlay!=null){overlay.Dispose();overlay=null;}
        }
        void ForgetTemperature(){
            temperature=null;temperatureAge.Reset();
            if(overlay!=null)overlay.Set(previewOffset,null);
            PlanTemperature();
        }
        void AcceptTemperature(double? value){
            temperature=value;temperatureAge.Restart();
            if(overlay!=null)overlay.Set(previewOffset,value);
            PlanTemperature();
        }
        bool CanSampleTemperature{
            get{return !quitting && !Visible && !editing && ready && client!=null && temperatureTimer!=null;}
        }
        void PlanTemperature(){
            if(temperatureTimer==null)return;
            temperatureTimer.Stop();
            if(!CanSampleTemperature || working || busy || recoveryDue || recoveryTimer.Enabled)return;
            long remaining=temperatureAge.IsRunning?TemperaturePeriod-temperatureAge.ElapsedMilliseconds:0;
            temperatureTimer.Interval=(int)Math.Max(350,remaining);
            temperatureTimer.Start();
        }
        void TemperatureTick(object sender,EventArgs e){
            if(temperatureTimer==null)return;
            temperatureTimer.Stop();
            if(!CanSampleTemperature || working || busy || recoveryDue || recoveryTimer.Enabled ||
               (temperatureAge.IsRunning && temperatureAge.ElapsedMilliseconds<TemperaturePeriod)){
                PlanTemperature();return;
            }
            temperatureDue=true;
            Pump();
        }
        // Called only by the same serialized pump that owns the miIO socket.
        async Task ReadTemperatureOnly(){
            temperatureDue=false;
            if(!CanSampleTemperature)return;
            var watch=Stopwatch.StartNew();
            Store.Log("TEMPERATURE | Background · temperature only");
            try{
                double value=await Task.Run(()=>client.Sample(Sensor.Temperature,CancellationToken.None,true));
                if(!quitting && temperatureTimer!=null){
                    AcceptTemperature(value);
                    if(lastMode!=null && lastMode.Power){
                        values[1]=value;RenderMeasurements();
                        measurements[1].ForeColor=fg;UpdateTip();
                    }
                    Store.Log("TEMPERATURE | Completed · "+watch.ElapsedMilliseconds+" ms");
                }
            }catch(Exception){
                if(!quitting && temperatureTimer!=null){
                    AcceptTemperature(null);
                    Store.Log("TEMPERATURE | Read failed · indicator hidden · "+watch.ElapsedMilliseconds+" ms");
                }
            }
        }
    }
}
