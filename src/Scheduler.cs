using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Purifier4 {
    sealed partial class Window {
        // All scheduling and display state belongs to the UI thread. The worker
        // owns the socket until its one outstanding operation has returned.
        bool working,busy,measureRequested;
        ActionId? active;
        int nextSensor=3;
        CancellationTokenSource sampling;
        readonly Sensor[] order={Sensor.Dust,Sensor.Temperature,Sensor.Humidity};
        readonly System.Windows.Forms.Timer recoveryTimer=new System.Windows.Forms.Timer{Interval=7000};
        bool recoveryDue,sensorRecovery;
        bool stale,ionStale,sensorStale;

        readonly System.Windows.Forms.Timer panelTimer=new System.Windows.Forms.Timer{Interval=30000};
        bool PanelActive {get{return !quitting && !editing && Visible && client!=null;}}
        void RestartPanelTimer(){
            if(quitting)return;
            panelTimer.Stop();
            if(PanelActive)panelTimer.Start();
        }
        void PanelTick(object sender,EventArgs args){
            if(!PanelActive)return;
            if(busy || working || recoveryTimer.Enabled || recoveryDue){
                Store.Log("SKIPPED | Auto refresh (30 s) | An operation or recovery check is pending");return;
            }
            Request(ActionId.Refresh,false,false,"Auto refresh (30 s)");
        }

        static bool IsMode(ActionId? id) {
            return id.HasValue && (int)id.Value>=1 && (int)id.Value<=5;
        }
        void StopSensors(){
            FinishMeasurements("Sensor refresh interrupted");
            nextSensor=order.Length;
            if(sampling!=null)sampling.Cancel();
        }
        void CancelRecovery(){
            recoveryTimer.Stop();
            recoveryDue=false;
        }
        void ScheduleRecovery(bool automatic){
            if(automatic || quitting || editing || client==null || recoveryTimer.Enabled || recoveryDue)return;
            Store.Log("RECOVERY | One status check scheduled in 7 seconds");
            recoveryTimer.Start();
        }
        void RecoveryTick(object sender,EventArgs args){
            recoveryTimer.Stop();
            if(quitting || editing || client==null)return;
            if(working){recoveryDue=true;return;}
            Store.Log("RECOVERY | Read-only refresh in a new session");
            Request(ActionId.Refresh,false,true,"Error recovery");
        }
        // Each accepted selection keeps its own clock, including time spent waiting.
        sealed class Operation {
            internal readonly ActionId Id;
            internal readonly string Source;
            internal readonly bool Save,Recovery,Manual;
            internal readonly System.Diagnostics.Stopwatch Clock=System.Diagnostics.Stopwatch.StartNew();
            internal long WaitMs=-1;
            internal Operation(ActionId id,string source,bool save,bool recovery,bool manual){
                Id=id;Source=source;Save=save;Recovery=recovery;Manual=manual;
            }
            internal void Report(string outcome){
                long ms=Clock.ElapsedMilliseconds,wait=WaitMs<0?ms:WaitMs;
                Store.Log("TIMING | "+Id+" | "+Source+" | "+outcome+" | total "+ms+
                          " ms | queue "+wait+" ms | active "+(ms-wait)+" ms");
            }
        }
        Operation queued,waitingRefresh,measuring;
        ActionId? pending {get{return queued==null?(ActionId?)null:queued.Id;}}
        void DropPending(string why){
            if(queued!=null)queued.Report("Canceled · "+why);
            queued=null;
        }
        void DiscardWaiting(string why){
            DropPending(why);
            if(waitingRefresh!=null)waitingRefresh.Report("Canceled · "+why);
            waitingRefresh=null;
        }
        void FinishMeasurements(string outcome){
            if(measuring==null)return;
            measuring.Report(outcome);
            measuring=null;
        }
        void UserAction(ActionId id,string origin){
            string label=id==ActionId.Refresh?"Manual refresh":id.ToString();
            Request(id,false,false,label+" · "+origin,true);
        }
        void SwitchIon(){
            if(busy){Store.Log("CLICK | Negative ions · Panel");Store.Log("SKIPPED | Negative ions | Operation in progress");return;}
            if(lastMode!=null && !lastMode.Power){
                Store.Log("CLICK | Negative ions · Panel");Store.Log("SKIPPED | Negative ions | Device is off");
                feedback.Text=T("first");return;
            }
            if(!lastIon.HasValue){Request(ActionId.Refresh,false,false,"Read negative ion status · Panel",true);return;}
            UserAction(lastIon.Value?ActionId.IonOff:ActionId.IonOn,"Panel");
        }
        void Request(ActionId id,bool save,bool automatic,string source,bool manual=false){
            if(quitting || editing || client==null)return;
            var op=new Operation(id,source,save,automatic,manual);
            if(manual)Store.Log("CLICK | "+source);
            if(id==ActionId.Refresh){
                if(active==id || pending==id || (!busy && nextSensor<order.Length)){
                    Store.Log("SKIPPED | "+source+" | Refresh already in progress");
                    return;
                }
                if(busy && manual){
                    if(waitingRefresh==null){
                        waitingRefresh=op;
                        Store.Log("QUEUED | "+source+" | One refresh after pending commands");
                    }else Store.Log("SKIPPED | "+source+" | Refresh already queued");
                    return;
                }
            }
            if(busy){
                if(!IsMode(id) || !IsMode(active??pending)){
                    Store.Log("SKIPPED | "+source+" | Operation in progress");
                    return;
                }
                if(pending==id){Store.Log("SKIPPED | "+source+" | Same mode already queued");return;}
                DropPending("New mode selected");
                if(active!=id){
                    queued=op;
                    Store.Log("QUEUED | "+source);
                }else Store.Log("SKIPPED | "+source+" | Same mode in progress");
                PaintState(id);
                return;
            }
            StartOperation(op);
        }
        void StartOperation(Operation op){
            ActionId id=op.Id;
            if(!op.Recovery && (id==ActionId.Refresh || id==ActionId.On || id==ActionId.Off))
                CancelRecovery();
            if(id==ActionId.Refresh || id==ActionId.On)RestartPanelTimer();
            busy=true;queued=op;
            measureRequested=op.Recovery || (op.Manual && id==ActionId.Refresh) ||
                (Visible && (id==ActionId.Refresh || id==ActionId.On));
            if(id==ActionId.Refresh || id==ActionId.Off || id==ActionId.On)StopSensors();
            else if(sampling!=null)sampling.Cancel();
            PaintState(id);
            feedback.ForeColor=Muted;
            if(!working)Pump();
        }
        void StartWaitingRefresh(){
            if(busy || quitting || editing || waitingRefresh==null)return;
            var op=waitingRefresh;waitingRefresh=null;
            StartOperation(op);
        }
        void Failed(string reason,bool automatic){
            DropPending("Previous operation failed");
            StopSensors();
            stale=true;
            PaintState(null);
            feedback.ForeColor=warn;
            Store.Log("ERROR | "+reason);
            ScheduleRecovery(automatic);
        }
        async void Pump(){
            working=true;
            try {
                if(temperatureDue)await ReadTemperatureOnly();
                while(!quitting && !editing && (pending.HasValue || nextSensor<order.Length)){
                    if(pending.HasValue) {
                        var op=queued;queued=null;
                        var id=op.Id;active=id;
                        bool save=op.Save,automatic=op.Recovery;
                        op.WaitMs=op.Clock.ElapsedMilliseconds;
                        if(id==ActionId.Refresh)Store.Log("REFRESH | "+op.Source);
                        else Store.Log("COMMAND | "+op.Source);
                        try {
                            var result=await Task.Run(()=>client.Run(id,automatic));
                            if(IsDisposed || quitting)return;
                            ready=true;
                            bool saveFailed=false;
                            if(save){
                                try{if(saveChecked)Store.Save(address,secret);else Store.Forget();}
                                catch{result.Note="Failed to save connection settings.";Store.Log(result.Note);saveFailed=true;}
                            }
                            if(!result.Power)DropPending("Device is off");
                            UpdateStatus(result,id,automatic);
                            if(saveFailed){feedback.ForeColor=warn;feedback.Text=T("preferr");}
                            if((id==ActionId.Refresh || id==ActionId.On) && nextSensor<order.Length){
                                measuring=op;
                                op.Report(ionStale?"Basic status · negative ion status missing":"Basic status");
                            }else op.Report("Completed");
                        }catch(Exception e) {
                            if(IsDisposed || quitting)return;
                            op.Report("Failed");
                            string reason=e is DeviceError?e.Message:"Connection failed.";
                            Failed(reason,automatic || save);
                            if(save){busy=false;DiscardWaiting("Connection failed");Config(T(reason.ToLowerInvariant().Contains("model")?"modelerr":"network"));}
                        }finally{active=null;busy=pending.HasValue;StartWaitingRefresh();}
                        await Task.Yield();
                        continue;
                    }
                    int i=nextSensor;
                    sampling=new CancellationTokenSource();
                    CancellationToken token=sampling.Token;
                    try {
                        double value=await Task.Run(()=>client.Sample(order[i],token,sensorRecovery));
                        if(IsDisposed || quitting)return;
                        if(nextSensor==i) {
                            values[i]=value;RenderMeasurements();
                            if(order[i]==Sensor.Temperature)AcceptTemperature(value);
                            measurements[i].ForeColor=fg;
                            nextSensor++;UpdateTip();
                            if(!busy && nextSensor==order.Length)ShowFeedback(null);
                        }
                    } catch(OperationCanceledException){
                        // A new action took priority before the next sensor packet.
                    } catch(Exception e){
                        if(IsDisposed || quitting)return;
                        if(nextSensor==i) {
                            var d=e as DeviceError;
                            if(order[i]==Sensor.Temperature)AcceptTemperature(null);
                            sensorStale=true;
                            measurements[i].ForeColor=warn;
                            if(d!=null && d.Code!=0)nextSensor++;
                            else nextSensor=order.Length;
                            if(busy){
                                busy=false;
                                Failed("Sensor read failed. Pending command canceled.",sensorRecovery);
                            }else{
                                feedback.ForeColor=warn;
                                PaintState(null);
                                ScheduleRecovery(sensorRecovery);
                            }
                        }
                    } finally {
                        sampling.Dispose();sampling=null;
                        if(nextSensor==order.Length)FinishMeasurements(
                            sensorStale || ionStale?"Including sensors · incomplete":"Including sensors");
                        StartWaitingRefresh();
                    }
                    await Task.Yield();
                }
            }finally{
                working=false;
                if(!IsDisposed){
                    PlanTemperature();
                    if(quitting)Close();
                    else if(recoveryDue){
                        recoveryDue=false;
                        RecoveryTick(null,EventArgs.Empty);
                    }
                }
            }
        }
        void ClearDisplay(){
            lastMode=null;lastIon=null;
            stale=ionStale=sensorStale=false;
            Array.Clear(values,0,values.Length);RenderMeasurements();
            PaintState(null);
        }
        void UpdateStatus(Snapshot s,ActionId id,bool automatic){
            bool refresh=id==ActionId.Refresh || id==ActionId.On;
            if(!s.Power){
                StopSensors();CancelRecovery();
                sensorStale=ionStale=false;lastIon=null;
                Array.Clear(values,0,values.Length);RenderMeasurements();
                foreach(var m in measurements)m.ForeColor=fg;
            }else if(refresh){
                StopSensors();
                if(measureRequested && !editing && !quitting){
                    nextSensor=0;sensorRecovery=automatic;sensorStale=false;
                }
                if(!s.Ion.HasValue){ionStale=true;ScheduleRecovery(automatic);}
            }
            if(s.Ion.HasValue){lastIon=s.Ion;ionStale=false;}
            if(!s.Power || s.Mode>=0 || lastMode==null || !lastMode.Power){
                lastMode=s;
                stale=false;
            }
            // Confirm the previous mode internally without ever repainting it
            // over the user's newer choice.
            PaintState(pending);
            if(pending.HasValue)return;
            if(Warning)feedback.ForeColor=warn;
            if(!s.Power && (IsMode(id) || id==ActionId.IonOff || id==ActionId.IonOn))feedback.Text=T("first");
        }
        bool Warning {get{return stale || ionStale || sensorStale;}}
        // Only the controls are optimistic. The cache, tray tooltip
        // and measurements reflect confirmed results.
        void ShowFeedback(ActionId? preview){
            string key=preview.HasValue?(preview==ActionId.Refresh?"reading":"sending"):
                Warning?(lastMode==null?"retry":"stale"):
                nextSensor<order.Length?"sensors":lastMode==null?"wait":"updated";
            feedback.Text=T(key);feedback.ForeColor=Warning?warn:Muted;
            Fit(feedback,13,false,6);
        }
        void PaintState(ActionId? preview){
            bool known=lastMode!=null;
            bool power=known && lastMode.Power;
            int mode=power?lastMode.Mode:-1;
            int level=power?lastMode.Level:0;
            bool? ion=lastIon;
            if(preview==ActionId.Off){power=false;known=true;}
            if(preview==ActionId.On){power=true;known=true;}
            if(IsMode(preview) && (!known || power)){
                known=power=true;
                mode=preview==ActionId.Auto?0:preview==ActionId.Favorite?2:3;
                level=(int)preview.Value-1;
            }
            if(preview==ActionId.IonOn || preview==ActionId.IonOff)ion=preview==ActionId.IonOn;
            if(!power){mode=-1;ion=null;}
            foreach(var a in actions)a.Selected=false;
            powerSwitch.Selected=power;powerSwitch.Known=known;powerSwitch.Invalidate();
            if(mode==0)actions[1].Selected=true;
            if(mode==2)actions[5].Selected=true;
            if(mode==3)actions[level+1].Selected=true;
            foreach(var a in actions)a.Invalidate();
            state.Text=!known?"—":T(power?(mode==1?"sleep":"on"):"off");
            state.ForeColor=power?Ui.Accent:Muted;
            Fit(state,15,false,6);
            powerSwitch.AccessibleDescription=state.Text;
            dot.Dot=Warning?warn:lastMode==null?Muted:Ui.Light?Ui.C(0x10b862):Mint;dot.Invalidate();
            ShowFeedback(preview);
            if(hero!=null)hero.UpdateValue(values[0],!known || power);
            ionState.Text=!power || !ion.HasValue?"—":T(ion.Value?"on":"off");
            ionState.ForeColor=ion==true?Ui.Accent:Muted;Fit(ionState,14,false,6);
            ionSwitch.Known=ion.HasValue;ionSwitch.Selected=ion==true;ionSwitch.Invalidate();
            ionSwitch.AccessibleDescription=ionState.Text;
            UpdateTip();
        }
        void UpdateTip(){
            if(lastMode==null){tray.Text=Warning?"Purifier 4  ·  "+T("retry"):AppName;return;}
            string name=!lastMode.Power?T("off"):lastMode.Mode==0?T("auto"):lastMode.Mode==1?T("sleep"):
                lastMode.Mode==2?"♡":lastMode.Mode==3?ActionName(lastMode.Level+1):T("on");
            string text=(Warning?T("stale"):"Purifier 4")+"  ·  "+name;
            if(lastMode.Power){
                string pm=measurements[0].Text,t=measurements[1].Text;
                if(pm!="—")text+="\nPM2.5 "+pm;
                if(t!="—")text+=(pm=="—"?"\n":"  ·  ")+t;
                if(measurements[2].Text!="—")text+=(pm=="—" && t=="—"?"\n":"  ·  ")+measurements[2].Text;
            }
            tray.Text=text.Length>63?text.Substring(0,63):text;
        }
    }
}
