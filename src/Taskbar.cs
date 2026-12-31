using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Purifier4 {
    // A separate, non-activating layered window. Nothing is injected into Explorer.
    sealed class TaskbarTemperature : NativeWindow, IDisposable {
        const int IdleMs=1000, FrameMs=16, FocusMs=300, SlideMs=380;
        const uint Location=0x800B, Foreground=3;
        readonly Timer timer=new Timer();
        readonly WinEvent callback;
        readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
        long fastUntil,firstIdleAt;
        bool allowFast;
        IntPtr bar,positionHook,visibilityHook,foregroundHook;
        int offset,dpi,themeMessage;
        double? temperature;
        bool shown,disposed,dirty=true,updating,failed;
        readonly System.Diagnostics.Stopwatch lastRepair=new System.Diagnostics.Stopwatch();
        byte[] pixels;
        Rectangle last;
        public TaskbarTemperature(){
            callback=OnEvent;
            timer.Interval=IdleMs;
            timer.Tick+=delegate{
                // The first idle tick is aligned to the focus change.
                if(timer.Interval!=FrameMs && timer.Interval!=IdleMs)
                    timer.Interval=IdleMs;
                UpdatePosition();
            };
        }
        internal void DisplayFormatChanged(){dirty=true;if(temperature.HasValue)UpdatePosition();}
        public void Set(int x,double? value){
            if(disposed)return;
            if(temperature!=value)dirty=true;
            temperature=value;offset=x;
            if(!value.HasValue){
                timer.Stop();SuspendTracking();Detach();return;
            }
            UpdatePosition();
            if(!timer.Enabled)timer.Start();
        }
        void Detach(){
            ReleaseHook(ref positionHook);
            ReleaseHook(ref visibilityHook);
            ReleaseHook(ref foregroundHook);
            bar=IntPtr.Zero;
        }
        void ReleaseHook(ref IntPtr hook){
            if(hook!=IntPtr.Zero){UnhookWinEvent(hook);hook=IntPtr.Zero;}
        }
        public void Dispose(){
            if(disposed)return;
            disposed=true;timer.Dispose();Detach();
            if(Handle!=IntPtr.Zero)DestroyHandle();
        }
        void Attach(IntPtr next){
            Detach();bar=next;
            if(next==IntPtr.Zero)return;
            uint pid;
            uint thread=GetWindowThreadProcessId(next,out pid);
            if(thread==0 || pid==0){bar=IntPtr.Zero;return;}
            // Out-of-context callbacks are delivered to this UI thread.
            positionHook=SetWinEventHook(Location,Location,IntPtr.Zero,callback,pid,thread,2);
            visibilityHook=SetWinEventHook(0x8001,0x8003,IntPtr.Zero,callback,pid,thread,2);
            foregroundHook=SetWinEventHook(Foreground,Foreground,IntPtr.Zero,callback,0,0,2);
            dirty=true;
        }
        void OnEvent(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint tid,uint time){
            if(disposed || !temperature.HasValue)return;
            if(evt!=Foreground && (hwnd!=bar || obj!=0 || child!=0))return;
            if(evt==0x8001 || evt==0x8003){SuspendTracking();return;}
            // First evaluate fullscreen and taskbar visibility. Never arm a
            // burst over a fullscreen app, even if a slide was already running.
            UpdatePosition();
            Follow(evt==Foreground?FocusMs:SlideMs);
        }
        void Follow(int duration){
            if(disposed || !allowFast || !temperature.HasValue)return;
            // Overlapping events share one timer. A focus change must not cut
            // short the existing taskbar animation or queue a second burst.
            long now=clock.ElapsedMilliseconds;
            fastUntil=Math.Max(fastUntil,now+duration);
            if(duration==FocusMs)firstIdleAt=now+IdleMs;
            if(timer.Interval!=FrameMs)timer.Interval=FrameMs;
        }
        void SuspendTracking(){
            allowFast=false;
            fastUntil=firstIdleAt=0;
            if(timer.Interval!=IdleMs)timer.Interval=IdleMs;
            HideOverlay();
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==0x84){m.Result=new IntPtr(-1);return;} // HTTRANSPARENT
            if(!disposed && (m.Msg==0x1a || m.Msg==0x7e || m.Msg==0x31a ||
                              (themeMessage!=0 && m.Msg==themeMessage))){
                dirty=true;
                if(m.Msg==0x7e || m.Msg==themeMessage)HideOverlay();
            }
            if(!disposed && !updating && timer.Interval!=FrameMs && (m.Msg==0x47 || m.Msg==0x18 || m.Msg==0x05))
                Follow(FocusMs); // position, visibility or minimize changed externally
            base.WndProc(ref m);
        }
        void HideOverlay(){
            shown=false;
            if(Handle!=IntPtr.Zero && IsWindowVisible(Handle))ShowWindow(Handle,0);
        }
        static bool LightTheme(){
            try{return Convert.ToInt32(Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "SystemUsesLightTheme",0))!=0;}catch{return false;}
        }
        const int IndicatorWidth=128;
        // Store positions in 96-DPI units, independent of the panel's own zoom.
        // A smaller desktop temporarily limits the position without rewriting the saved value.
        internal static int MaxOffset(int width,int scale){
            if(scale<72 || scale>768 || width<=0)return 0;
            int free=Math.Max(0,width-IndicatorWidth*scale/96);
            return (int)Math.Min(int.MaxValue,(free*96L+95)/scale);
        }
        internal static int CurrentMaximum(){
            int scale=96;
            if(Environment.OSVersion.Platform==PlatformID.Win32NT){
                IntPtr task=FindWindow("Shell_TrayWnd",null);
                if(task!=IntPtr.Zero)scale=(int)GetDpiForWindow(task);
                if(scale<72 || scale>768)scale=96;
            }
            return MaxOffset(Screen.PrimaryScreen.Bounds.Width,scale);
        }
        // Reject detached/floating, missing or fully retracted bars. Clip the
        // moving bitmap at the monitor edge, including vertically stacked displays.
        internal static Rectangle Place(Rectangle screen,Rectangle task,int scale,int x){
            if(scale<72 || scale>768 || task.Height<24*scale/96 ||
               task.Height>112*scale/96 || Math.Abs(task.Left-screen.Left)>3 ||
               Math.Abs(task.Right-screen.Right)>3 || task.Bottom<screen.Bottom-3 ||
               task.Top>=screen.Bottom-2)return Rectangle.Empty;
            int w=IndicatorWidth*scale/96, h=Math.Min(task.Height,42*scale/96);
            if(x<0 || w>screen.Width)return Rectangle.Empty;
            int margin=Math.Min(x,MaxOffset(screen.Width,scale));
            int left=screen.Left+(int)(margin*(long)scale/96), top=task.Top+(task.Height-h)/2;
            int visible=Math.Min(h,screen.Bottom-top);
            if(visible<=2 || left<screen.Left || left+w>screen.Right)return Rectangle.Empty;
            return new Rectangle(left,top,w,visible);
        }
        bool fullscreen;
        bool FullScreen(Rectangle screen){
            IntPtr fg=GetForegroundWindow();
            if(fg==IntPtr.Zero || fg==bar || fg==GetShellWindow() || fg==Handle || IsIconic(fg))return false;
            Rect r;
            if(DwmGetWindowAttribute(fg,9,out r,16)!=0 && !GetWindowRect(fg,out r))return true;
            if(!r.Bounds.Contains(screen))return false;
            var name=new System.Text.StringBuilder(64);
            GetClassName(fg,name,name.Capacity);
            if(name.ToString()=="WorkerW" || name.ToString()=="Progman")return false;
            // A maximized window with a caption can cover the work area under auto-hide.
            return !(IsZoomed(fg) && (GetWindowStyle(fg,-16)&0x00C00000)==0x00C00000);
        }
        bool BarAboveOverlay(){
            // GW_HWNDPREV walks toward the top of the Z order. Only compare
            // these two windows, leaving other topmost tools alone. Bound the
            // walk in case Explorer rearranges windows during the check.
            IntPtr current=Handle;
            for(int i=0;i<256;i++){
                IntPtr previous=GetWindow(current,3);
                if(previous==IntPtr.Zero || previous==current)return false;
                if(previous==bar)return true;
                current=previous;
            }
            return false;
        }
        bool IsBarAt(int x,int y){
            return GetAncestor(WindowFromPoint(new Point(x,y)),2)==bar;
        }
        void UpdatePosition(){
            if(disposed || updating || !temperature.HasValue)return;
            updating=true;
            try{
                long now=clock.ElapsedMilliseconds;
                if(timer.Interval==FrameMs && now>=fastUntil){
                    // Avoid adding 300 ms to the first one-second safety check.
                    long remaining=firstIdleAt-now;
                    timer.Interval=remaining>FrameMs?(int)Math.Min(remaining,IdleMs):IdleMs;
                    firstIdleAt=0;
                }
                IntPtr current=FindWindow("Shell_TrayWnd",null);
                if(current!=bar){HideOverlay();Attach(current);}
                Rect r;
                int cloaked;
                if(bar==IntPtr.Zero || !IsWindowVisible(bar) || !GetWindowRect(bar,out r) ||
                   DwmGetWindowAttribute(bar,14,out cloaked,4)!=0 || cloaked!=0){
                    SuspendTracking();return;
                }
                Rectangle screen=Screen.PrimaryScreen.Bounds;
                bool full=FullScreen(screen);
                if(fullscreen!=full){
                    fullscreen=full;
                    Store.Log(full?"TASKBAR | Fullscreen · indicator hidden":"TASKBAR | Exited fullscreen");
                }
                if(full){SuspendTracking();return;}
                allowFast=true;
                int scale=(int)GetDpiForWindow(bar);
                Rectangle pos=Place(screen,r.Bounds,scale,offset);
                if(pos.IsEmpty){HideOverlay();return;}
                // Require Explorer to actually own the visible strip. This also
                // handles systems where composition hides the bar without moving it.
                int middle=pos.Top+pos.Height/2;
                if((pos.Left-3<screen.Left || !IsBarAt(pos.Left-3,middle)) &&
                   (pos.Right+2>=screen.Right || !IsBarAt(pos.Right+2,middle))){
                    HideOverlay();return;
                }
                if(shown && last.Y!=pos.Y)Follow(SlideMs);
                bool minimized=Handle!=IntPtr.Zero && IsIconic(Handle);
                string repair=null;
                if(shown && Handle!=IntPtr.Zero){
                    Rect actual;
                    if(minimized)repair="Restored from minimized state";
                    else if(!IsWindowVisible(Handle))repair="Visibility restored";
                    else if(!GetWindowRect(Handle,out actual) || actual.Bounds!=last)
                        repair="Position corrected";
                    else if((GetWindowStyle(Handle,-20)&8)==0 || BarAboveOverlay())
                        repair="Restored above the taskbar";
                    else if(!dirty && scale==dpi && pos==last)return;
                }
                if(Handle==IntPtr.Zero){
                    themeMessage=RegisterWindowMessage("TaskbarCreated");
                    CreateHandle(new CreateParams{Caption="Purifier 4 · "+Lang.T("temperature"),
                        Style=unchecked((int)0x80000000),ExStyle=0x080800A8,
                        X=pos.X,Y=pos.Y,Width=pos.Width,Height=pos.Height});
                }
                if(minimized)ShowWindow(Handle,4); // SW_SHOWNOACTIVATE
                if(dirty || dpi!=scale || pos.Size!=last.Size){
                    if(dirty || dpi!=scale || pixels==null){
                        using(var bitmap=Render(temperature.Value,scale,LightTheme()))
                            pixels=CopyPixels(bitmap);
                    }
                    Upload(pos);
                    dpi=scale;dirty=false;
                }
                if(!SetWindowPos(Handle,new IntPtr(-1),pos.X,pos.Y,pos.Width,pos.Height,
                    0x10|0x40|0x200))throw new InvalidOperationException();
                shown=true;last=pos;failed=false;
                if(repair!=null && (!lastRepair.IsRunning || lastRepair.ElapsedMilliseconds>=5000)){
                    Store.Log("TASKBAR | "+repair);
                    lastRepair.Restart();
                }
            }catch(Exception){
                SuspendTracking();dirty=true;
                if(!failed)Store.Log("TEMPERATURE | Could not verify indicator position or rendering");
                failed=true;
            }finally{updating=false;}
        }

        // Use named Windows faces so the value does not get a synthetic bold.
        // GDI+ can silently substitute another family for a missing variable face.
        static Font WidgetFont(int px,bool value){
            string[] names=value ?
                new[]{"Segoe UI Variable Text Semibold","Segoe UI Semibold","Segoe UI Variable Text","Segoe UI"} :
                new[]{"Segoe UI Variable Text","Segoe UI"};
            foreach(string name in names){
                try{
                    var f=new Font(name,px,FontStyle.Regular,GraphicsUnit.Pixel);
                    if(String.Equals(name,f.Name,StringComparison.OrdinalIgnoreCase))return f;
                    f.Dispose();
                }catch(ArgumentException){}
            }
            return new Font(FontFamily.GenericSansSerif,px,FontStyle.Regular,GraphicsUnit.Pixel);
        }
        static void DrawLineText(Graphics g,string text,Font font,int x,int baseline,
                                 SolidBrush ink,Brush shadow,bool caption){
            using(var family=font.FontFamily)
            using(var format=StringFormat.GenericTypographic){
                int y=baseline-(int)Math.Round(font.Size*family.GetCellAscent(font.Style)/
                                                  family.GetEmHeight(font.Style));
                format.FormatFlags|=StringFormatFlags.NoWrap;
                g.DrawString(text,font,shadow,x,y+1,format);
                // Increase coverage at exactly the same pixels on the smaller strokes.
                if(caption){
                    using(var boost=new SolidBrush(Color.FromArgb(108,ink.Color)))
                        g.DrawString(text,font,boost,x,y,format);
                }
                g.DrawString(text,font,ink,x,y,format);
            }
        }
        // Distance to a round-ended tube joined to a circular bulb. Sample at
        // pixel centres, so neither edge needs a join between stroked paths.
        static double Profile(double x,double y,double top,double stem,double bulb){
            double dy=y<top?top-y:Math.Max(0,y-5.5);
            double shaft=Math.Sqrt(x*x+dy*dy)-stem;
            double circle=Math.Sqrt(x*x+(y-5.5)*(y-5.5))-bulb;
            return Math.Min(shaft,circle);
        }
        static double Coverage(double d){return Math.Max(0,Math.Min(1,0.5-d));}
        static void DrawThermometer(Bitmap image,int dpi,Color ink,Color accent,Color shadow){
            double k=dpi/96.0;
            int center=(int)Math.Round(14*k);
            int width=center*2;
            byte[] buffer=new byte[width*image.Height*4];
            for(int j=0;j<image.Height;j++){
                double y=(j+0.5-image.Height/2.0)/k;
                if(Math.Abs(y)>14.5)continue;
                for(int i=0;i<center;i++){
                    double x=(i+0.5)/k;
                    if(x>9)break;
                    double edge=Math.Abs(Profile(x,y,-8,4,6.5));
                    double fill=Coverage(k*Profile(x,y,-5,1.1,3.5));
                    double line=Coverage(k*(edge-0.85))*(1-fill);
                    double shade=Coverage(k*(edge-1.55))*shadow.A/255.0*(1-fill-line);
                    int pos=4*(j*width+center+i);
                    buffer[pos]=(byte)Math.Round(fill*accent.B+line*ink.B+shade*shadow.B);
                    buffer[pos+1]=(byte)Math.Round(fill*accent.G+line*ink.G+shade*shadow.G);
                    buffer[pos+2]=(byte)Math.Round(fill*accent.R+line*ink.R+shade*shadow.R);
                    buffer[pos+3]=(byte)Math.Round((fill+line+shade)*255);
                    Buffer.BlockCopy(buffer,pos,buffer,pos-4*(2*i+1),4);
                }
            }
            var data=image.LockBits(new Rectangle(0,0,width,image.Height),
                ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            try{
                for(int j=0;j<image.Height;j++)
                    Marshal.Copy(buffer,j*width*4,IntPtr.Add(data.Scan0,j*data.Stride),width*4);
            }finally{image.UnlockBits(data);}
        }
        internal static Bitmap Render(double value,int dpi,bool light){
            int w=IndicatorWidth*dpi/96,h=42*dpi/96;
            int em=(int)Math.Round(12*dpi/96.0,MidpointRounding.AwayFromZero);
            int x=(int)Math.Round(32*dpi/96.0);
            var image=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            try{
                using(var main=WidgetFont(em,true))
                using(var sub=WidgetFont(em,false))
                using(var fg=new SolidBrush(light?Color.FromArgb(22,30,38):Color.White))
                using(var secondary=new SolidBrush(light?Color.FromArgb(52,60,68):Color.FromArgb(220,222,225)))
                using(var shadow=new SolidBrush(Color.FromArgb(118,light?Color.White:Color.Black))){
                    DrawThermometer(image,dpi,fg.Color,light?Color.FromArgb(0,113,98):Window.Mint,shadow.Color);
                    using(var g=Graphics.FromImage(image)){
                        // Rasterize at native pixel size and align baselines without scaling text.
                        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                        var s=Lang.Temperature(value);
                        DrawLineText(g,s,main,x,(int)Math.Round(17.5*dpi/96),fg,shadow,false);
                        DrawLineText(g,Lang.T("room"),sub,x,(int)Math.Round(34*dpi/96.0),secondary,shadow,true);
                    }
                }
                return image;
            }catch{image.Dispose();throw;}
        }
        // Keep premultiplied BGRA bytes across slide frames. Only the visible
        // top rows are copied. GetHbitmap may blend alpha with a solid color.
        internal static byte[] CopyPixels(Bitmap image){
            int row=image.Width*4;
            var result=new byte[row*image.Height];
            var data=image.LockBits(new Rectangle(Point.Empty,image.Size),ImageLockMode.ReadOnly,
                PixelFormat.Format32bppPArgb);
            try{
                for(int y=0;y<image.Height;y++)
                    Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),result,y*row,row);
            }finally{image.UnlockBits(data);}
            return result;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct BitmapHeader {
            public int Size,Width,Height;
            public ushort Planes,Bits;
            public int Compression,Bytes,XResolution,YResolution,Colors,Important;
        }
        void Upload(Rectangle bounds){
            IntPtr dc=CreateCompatibleDC(IntPtr.Zero),bitmap=IntPtr.Zero,old=IntPtr.Zero;
            if(dc==IntPtr.Zero)throw new InvalidOperationException();
            try{
                var header=new BitmapHeader{Size=40,Width=bounds.Width,Height=-bounds.Height,Planes=1,Bits=32};
                IntPtr target;
                bitmap=CreateDIBSection(dc,ref header,0,out target,IntPtr.Zero,0);
                if(bitmap==IntPtr.Zero || target==IntPtr.Zero)throw new InvalidOperationException();
                Marshal.Copy(pixels,0,target,bounds.Width*bounds.Height*4);
                old=SelectObject(dc,bitmap);
                if(old==IntPtr.Zero || old==new IntPtr(-1))throw new InvalidOperationException();
                var dst=bounds.Location;var size=bounds.Size;var src=Point.Empty;
                var blend=new Blend{Alpha=255,Format=1};
                if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref dst,ref size,dc,ref src,0,ref blend,2))
                    throw new InvalidOperationException();
            }finally{
                if(old!=IntPtr.Zero && old!=new IntPtr(-1))SelectObject(dc,old);
                if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);
                DeleteDC(dc);
            }
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Rect {
            public int Left,Top,Right,Bottom;
            public Rectangle Bounds{get{return Rectangle.FromLTRB(Left,Top,Right,Bottom);}}
        }
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        struct Blend {public byte Operation,Flags,Alpha,Format;}
        delegate void WinEvent(IntPtr hook,uint evt,IntPtr window,int obj,int child,uint tid,uint time);
        [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr module,WinEvent cb,uint pid,uint tid,uint flags);
        [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string name,string caption);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int RegisterWindowMessage(string message);
        [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out Rect r);
        [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder buffer,int max);
        [DllImport("user32.dll")]static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetWindowStyle(IntPtr hwnd,int index);
        [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr hwnd,uint command);
        [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr hwnd,uint flags);
        [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
        [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr hwnd,int cmd);
        [DllImport("user32.dll")]static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr screen,ref Point dst,ref Size size,IntPtr dc,ref Point src,int key,ref Blend blend,int flags);
        [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out Rect value,int bytes);
        [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out int value,int bytes);
        [DllImport("gdi32.dll")]static extern IntPtr CreateDIBSection(IntPtr dc,ref BitmapHeader header,uint usage,out IntPtr data,IntPtr section,uint offset);
        [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr bitmap);
        [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
    }
}
