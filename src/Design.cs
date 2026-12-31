using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Purifier4 {
    static class Ui {
        internal static bool Light;
        internal static Color Bg,Text,Dim,Line,Fill,Edge,Accent,Ink,Warn,Red,Hover;
        internal static Color C(int rgb){return Color.FromArgb(255,rgb>>16,(rgb>>8)&255,rgb&255);}
        internal static Color Mix(Color a,Color b,double t){
            return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
        }
        internal static void Palette(bool light){
            Light=light;
            Bg=C(light?0xf3f6fb:0x1e2732);Text=C(light?0x17222b:0xf1f5fa);
            Dim=C(light?0x485864:0xbbc6d4);Line=C(light?0xd9dfe7:0x35404c);
            Fill=C(light?0xe8edf4:0x2b3643);Edge=C(light?0xd5dde6:0x414d59);
            Accent=light?C(0x006e60):Window.Mint;Ink=light?Color.White:C(0x072e29);
            Warn=C(light?0xa45300:0xffc36a);Red=C(light?0xb62530:0xff888d);
            Hover=Mix(Bg,Text,.08);
        }
        internal static GraphicsPath Round(float x,float y,float width,float height,float radius){
            var p=new GraphicsPath();
            float d=Math.Min(Math.Min(width,height),2*radius);
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+width-d,y,d,d,270,90);
            p.AddArc(x+width-d,y+height-d,d,d,0,90);p.AddArc(x,y+height-d,d,d,90,90);
            p.CloseFigure();return p;
        }
        internal static void Box(Graphics g,float x,float y,float width,float height,float r,Color fill,Color outline){
            using(var path=Round(x,y,width,height,r))
            using(var brush=new SolidBrush(fill)){
                g.FillPath(brush,path);
                if(outline.A>0)using(var pen=new Pen(outline))g.DrawPath(pen,path);
            }
        }
        // Draw the 64-unit logo directly at the header's actual DPI.
        internal static void DrawMark(Graphics g,Size bounds){
            var state=g.Save();
            float size=Math.Min(bounds.Width,bounds.Height);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.TranslateTransform((bounds.Width-size)*.5f,(bounds.Height-size)*.5f);
            g.ScaleTransform(size/64f,size/64f);
            Box(g,1,1,62,62,17,Window.Mint,Color.Transparent);
            using(var p=new Pen(C(0x083538),5.2f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
            using(var wind=new GraphicsPath()){
                wind.AddLine(13,24,29,24);wind.AddArc(22,10,14,14,90,-270);
                wind.StartFigure();
                wind.AddLine(10,34,46,34);wind.AddArc(39,20,14,14,90,-270);
                wind.StartFigure();
                wind.AddLine(16,44,35,44);wind.AddArc(29,44,12,12,270,270);
                g.DrawPath(p,wind);
            }
            g.Restore(state);
        }
        internal static void Glyph(Graphics g,string name,float x,float y,float s,Color color){
            if(String.IsNullOrEmpty(name))return;
            var st=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(x-s/2,y-s/2);g.ScaleTransform(s/24,s/24);
            using(var p=new Pen(color,1.7f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
            using(var b=new SolidBrush(color))
            using(var path=new GraphicsPath()){
                switch(name){
                    case "heart":
                        p.Width=1.6f;
                        path.AddBezier(12,21.2f,10,19.5f,1.8f,13.7f,1.8f,8.4f);
                        path.AddBezier(1.8f,8.4f,1.8f,2.8f,8.35f,1.2f,12,5.8f);
                        path.AddBezier(12,5.8f,15.65f,1.2f,22.2f,2.8f,22.2f,8.4f);
                        path.AddBezier(22.2f,8.4f,22.2f,13.7f,14,19.5f,12,21.2f);
                        path.CloseFigure();g.DrawPath(p,path);break;
                    case "back":g.DrawLine(p,3,12,21,12);g.DrawLines(p,new[]{new Point(11,4),new Point(3,12),new Point(11,20)});break;
                    case "close":g.DrawLine(p,5,5,19,19);g.DrawLine(p,19,5,5,19);break;
                    case "next":g.DrawLines(p,new[]{new Point(9,4),new Point(17,12),new Point(9,20)});break;
                    case "power":g.DrawArc(p,2.5f,2.5f,19,19,-55,290);g.DrawLine(p,12,1,12,12);break;
                    case "ion":
                        g.DrawEllipse(p,2,3.3f,18.7f,18.7f);
                        g.DrawLine(p,6.9f,12.65f,15.8f,12.65f);
                        g.DrawEllipse(p,17.9f,1.35f,4.5f,4.5f);break;
                    case "water":path.AddBezier(12,1.8f,10,5,4.7f,10.4f,4.7f,14.5f);
                        path.AddBezier(4.7f,14.5f,4.7f,24,19.3f,24,19.3f,14.5f);
                        path.AddBezier(19.3f,14.5f,19.3f,10,14,5,12,1.8f);g.DrawPath(p,path);break;
                    case "temp":
                        path.AddArc(9.3f,1,5.4f,5.4f,180,180);path.AddArc(7,12,10,10,-57,294);
                        path.CloseFigure();g.DrawPath(p,path);g.DrawLine(p,12,9,12,17);g.FillEllipse(b,10,15,4,4);break;
                    case "refresh":
                        // The upper end of the arc lands on the arrowhead at (20, 8).
                        p.Width=2.05f;
                        g.DrawArc(p,3.06f,3.06f,17.88f,17.88f,15,318.435f);
                        g.DrawLines(p,new[]{new PointF(20,2.35f),new PointF(20,8),new PointF(14.35f,8)});
                        break;
                    case "gear":
                        for(int i=0;i<8;i++){
                            double a=Math.PI*i/4;
                            for(int j=0;j<4;j++){
                                double angle=a+new[]{-.35,-.19,.19,.35}[j];
                                double r=j==1||j==2?10.7:8.7;
                                float px=(float)(12+r*Math.Cos(angle)),py=(float)(12+r*Math.Sin(angle));
                                if(i==0 && j==0)path.AddLine(px,py,px,py);else path.AddLine(path.GetLastPoint(),new PointF(px,py));
                            }
                        }
                        path.CloseFigure();g.DrawPath(p,path);g.DrawEllipse(p,8.5f,8.5f,7,7);break;
                    case "wind":
                        p.Width=1.84f;
                        path.AddLine(3,7.5f,10.5f,7.5f);path.AddArc(8,2.5f,5,5,90,-253);
                        path.StartFigure();
                        path.AddLine(1.6f,12,19,12);path.AddArc(16.5f,7,5,5,90,-253);
                        path.StartFigure();
                        path.AddLine(4.5f,16.5f,13.7f,16.5f);path.AddArc(11.2f,16.5f,5,5,270,253);
                        g.DrawPath(p,path);break;
                    case "windows":for(int j=0;j<4;j++)g.FillRectangle(b,2+(j%2)*11,2+(j/2)*11,9,9);break;
                    case "wifi":for(int j=0;j<3;j++)g.DrawArc(p,-3+j*4,5+j*4,30-j*8,30-j*8,-132,84);g.FillEllipse(b,10.5f,18,3,3);break;
                    case "log":g.DrawRectangle(p,5,2,14,20);for(int i=0;i<3;i++)g.DrawLine(p,8,8+i*4,16,8+i*4);break;
                    case "trash":
                        g.DrawLines(p,new[]{new Point(5,6),new Point(6,21),new Point(18,21),new Point(19,6)});
                        g.DrawLine(p,3,6,21,6);g.DrawArc(p,9,2,6,6,180,180);
                        g.DrawLine(p,10,10,10,17);g.DrawLine(p,14,10,14,17);break;
                    case "language":
                        g.DrawLine(p,2,6,14,6);g.DrawLine(p,8,3,8,6);
                        g.DrawBezier(p,12,6,11,11,8,15,3,17);g.DrawLine(p,5,9,10,15);
                        g.DrawLines(p,new[]{new Point(12,21),new Point(17,10),new Point(22,21)});g.DrawLine(p,14,17,20,17);break;
                }
            }
            g.Restore(st);
        }
    }
    sealed class Board:Panel {
        internal Board(){DoubleBuffered=true;}
    }
    sealed class Signal:Control {
        public Color Dot;
        protected override void OnPaint(PaintEventArgs e){
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using(var b=new SolidBrush(Dot))e.Graphics.FillEllipse(b,1,1,Width-2,Height-2);
        }
    }
    sealed class Tile:Button {
        internal bool Plain,Selected,Switch,Row,Danger,Known=true;
        internal string Glyph;
        internal float Zoom=1;
        bool over,pressed;
        internal Tile(){
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
            Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
        }
        protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){over=pressed=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}
        protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(Parent.BackColor);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            Color bg=Selected?(Danger?Ui.Red:Ui.Accent):Plain||Row?Ui.Bg:Ui.Fill;
            Color ink=Selected?Ui.Ink:ForeColor;
            if(over)bg=Ui.Mix(bg,ink,pressed?.15:.075);
            if(Switch){
                float h=Height-4*Zoom,w=Width-4*Zoom;
                Ui.Box(g,2*Zoom,2*Zoom,w,h,h/2,Selected?bg:Ui.Mix(Ui.Bg,Ui.Text,over?.50:.36),Color.Transparent);
                float d=h*.70f;
                using(var knob=new SolidBrush(!Known?Ui.Dim:Selected?Ui.Ink:Color.White))
                    g.FillEllipse(knob,(Width-d)/2+(Known?(Selected?1:-1)*(w-h)/2:0),(Height-d)/2,d,d);
            }else{
                if(Selected || over || !(Plain||Row))
                    Ui.Box(g,1,1,Width-2,Height-2,7*Zoom,bg,Selected||Plain||Row?Color.Transparent:Ui.Edge);
                int tw=TextRenderer.MeasureText(Text,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width;
                float size=(Glyph=="heart"?24:Row?18:Glyph=="refresh"?18:21)*Zoom;
                float pad=(!String.IsNullOrEmpty(Glyph) && Text.Length>0)?size+7*Zoom:0;
                float left=Row?11*Zoom:(Width-tw-pad)/2;
                Ui.Glyph(g,Glyph,Text.Length==0?Width/2f:left+size/2,Height/2f,size,ink);
                if(Row)Ui.Glyph(g,"next",Width-19*Zoom,Height/2f,14*Zoom,ink);
                if(Text.Length>0){
                    int a=(int)Math.Round(Row?44*Zoom:Math.Max(pad,left+pad));
                    var rect=new Rectangle(a,0,Width-a-(Row?(int)(32*Zoom):0),Height);
                    TextRenderer.DrawText(g,Text,Font,rect,ink,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
                }
            }
            if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-3,-3),ForeColor,BackColor);
        }
    }
    sealed class RangeBar:Control {
        internal int Value,Maximum;
        internal Action<int> Change;
        internal RangeBar(){
            Cursor=Cursors.Hand;DoubleBuffered=true;TabStop=true;
            AccessibleRole=AccessibleRole.Slider;
        }
        void Apply(int n){Change(Math.Max(0,Math.Min(Maximum,n)));}
        protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Focus();Capture=true;MoveTo(e.X);}}
        protected override void OnMouseMove(MouseEventArgs e){if(Capture && e.Button==MouseButtons.Left)MoveTo(e.X);}
        protected override void OnMouseUp(MouseEventArgs e){Capture=false;}
        void MoveTo(int x){Apply((int)Math.Round((x-Height*.34)*Maximum/(Width-Height*.68)));}
        protected override bool IsInputKey(Keys key){
            return key==Keys.Left||key==Keys.Right||key==Keys.Home||key==Keys.End||base.IsInputKey(key);
        }
        protected override void OnKeyDown(KeyEventArgs e){
            if(e.KeyCode==Keys.Left)Apply(Value-1);
            if(e.KeyCode==Keys.Right)Apply(Value+1);
            if(e.KeyCode==Keys.Home)Apply(0);
            if(e.KeyCode==Keys.End)Apply(Maximum);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            float r=Height*.31f,y=Height*.50f,x=Height*.34f;
            float thumb=x+(Width-2*x)*Math.Min(Maximum,Value)/(float)Math.Max(1,Maximum);
            using(var line=new Pen(Ui.Mix(Ui.Bg,Ui.Text,.24),Height*.095f))g.DrawLine(line,x,y,Width-x,y);
            using(var bar=new Pen(Ui.Accent,Height*.12f))g.DrawLine(bar,x,y,thumb,y);
            using(var edge=new SolidBrush(Ui.Edge))g.FillEllipse(edge,thumb-r,y-r,2*r,2*r);
            r*=.92f;using(var circle=new SolidBrush(Ui.Bg))g.FillEllipse(circle,thumb-r,y-r,2*r,2*r);
            r*=.69f;using(var accent=new SolidBrush(Ui.Accent))g.FillEllipse(accent,thumb-r,y-r,2*r,2*r);
            if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
        }
    }
    // The hero is static. Rebuild its cached bitmap only for a changed
    // measurement, layout, language or theme, never on a timer.
    sealed class Hero:Control {
        Bitmap picture;
        double? dust;
        bool powered;
        internal Hero(){DoubleBuffered=true;}
        internal void UpdateValue(double? value,bool power){
            if(powered==power && dust==value)return;
            powered=power;dust=value;
            if(picture!=null)picture.Dispose();
            picture=null;Invalidate();
        }
        protected override void Dispose(bool disposing){
            if(disposing && picture!=null)picture.Dispose();
            base.Dispose(disposing);
        }
        protected override void OnPaint(PaintEventArgs e){
            if(picture==null){
                picture=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
                using(var g=Graphics.FromImage(picture)){
                    g.ScaleTransform(Width/382f,Height/183f);
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                    Draw(g);
                }
            }
            e.Graphics.DrawImageUnscaled(picture,0,0);
        }
        void Draw(Graphics g){
            int quality=!powered||!dust.HasValue?4:dust<=20?0:dust<=35?1:dust<=55?2:3;
            var color=Ui.C(new[]{0x39e2b2,0xf5c847,0xff9155,0xff5b64,0x8fa2b8}[quality]);
            var tint=Ui.C((Ui.Light?new[]{0x007f51,0x825b00,0x994008,0xb21b30,0x435161}:
                new[]{0x59f9ba,0xffdb6b,0xffa264,0xff8389,0xc3d2df})[quality]);
            string air=quality==4?(powered?"—":Lang.T("off")):Lang.T(new[]{"good","fair","poor","bad"}[quality]);
            var baseC=Ui.Light?Ui.C(0xeff7fa):Ui.C(0x16222d);
            using(var layer=new LinearGradientBrush(new Rectangle(0,0,383,184),Ui.Mix(baseC,color,.045),Ui.Mix(baseC,color,.18),-12f))
                g.FillRectangle(layer,0,0,383,184);
            // Three overlapping translucent bands sweep behind the purifier.
            for(int i=0;i<3;i++){
                for(int j=-38;j<=38;j++){
                    float v=j/38f,fade=(float)Math.Pow(1-Math.Abs(v),2);
                    var bright=Ui.Mix(color,Color.White,Ui.Light?.38:.20);
                    using(var p=new Pen(Color.FromArgb((int)((i==0?23:14)*fade),bright),1.7f)){
                        float cy=67+i*19+v*46;
                        g.DrawBezier(p,7,153+i*17+v*30,122,196+i*12+v*23,142,14+i*21+v*63,243,cy);
                        g.DrawBezier(p,243,cy,317,cy+39,342,24+i*24+v*30,395,11+i*22+v*23);
                    }
                }
            }
            using(var wash=new LinearGradientBrush(new Rectangle(0,0,181,183),baseC,Color.FromArgb(0,baseC),0f))
                g.FillRectangle(wash,0,0,180,183);
            string value=quality==4?"—":dust.Value.ToString("0",Lang.Culture);
            using(var title=new Font("Segoe UI",19,GraphicsUnit.Pixel))
            using(var number=new Font("Segoe UI",value.Length>3?49:64,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var unit=new Font("Segoe UI",16,GraphicsUnit.Pixel))
            using(var label=new Font("Segoe UI",18,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var ink=new SolidBrush(Ui.Text))
            using(var status=new SolidBrush(tint))
            using(var fmt=StringFormat.GenericTypographic){
                g.DrawString("PM2.5",title,ink,28,24,fmt);
                g.DrawString(value,number,ink,25,value.Length>3?60:46,fmt);
                float w=g.MeasureString(value,number,300,fmt).Width;
                g.DrawString("µg/m³",unit,ink,34+w,82,fmt);
                g.FillEllipse(status,29,139,12,12);
                g.DrawString(air,label,status,50,132,fmt);
            }
            // Render the metal shell at higher resolution for antialiased perforations.
            using(var shell=new Bitmap(462,516,PixelFormat.Format32bppPArgb)){
                using(var sg=Graphics.FromImage(shell)){
                    sg.SmoothingMode=SmoothingMode.AntiAlias;sg.ScaleTransform(3,3);
                    Device(sg,value,powered);
                }
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(shell,new Rectangle(196,7,154,172),0,0,462,516,GraphicsUnit.Pixel);
            }
            AccessibleName="PM2.5 "+value+" µg/m³ · "+air;
        }
        static void Device(Graphics g,string pm,bool power){
            // The front and narrow side share a rounded edge.
            for(int i=0;i<22;i++){
                float t=i/22f;
                using(var b=new SolidBrush(Color.FromArgb(3+i/4,1,19,31)))
                    g.FillEllipse(b,13+31*t,143+8*t,135-62*t,29-16*t);
            }
            using(var outline=new GraphicsPath()){
                outline.AddLine(38,13,115.5f,11);
                outline.AddLine(115.5f,11,115.5f,149);
                outline.AddBezier(115.5f,149,115.5f,151,115,152,113,153);
                outline.AddLine(113,153,101,160.5f);
                outline.AddBezier(101,160.5f,99,161.9f,97,162.4f,93,162);
                outline.AddLine(93,162,42,157.4f);
                outline.AddBezier(42,157.4f,39,157,38,155.8f,38,153);
                outline.CloseFigure();
                using(var shell=new LinearGradientBrush(new RectangleF(37,0,80,162),Color.White,Color.Gray,0f)){
                    shell.InterpolationColors=new ColorBlend{
                        Colors=new[]{Ui.C(0xb2c1c7),Ui.C(0xf5f8f8),Ui.C(0xffffff),Ui.C(0xf0f3f3),Ui.C(0xe4e9eb),Ui.C(0xb8c3c9),Ui.C(0x96a6af),Ui.C(0x82929c)},
                        Positions=new[]{0f,.044f,.09f,.682f,.729f,.79f,.947f,1f}};
                    g.FillPath(shell,outline);
                }
                var saved=g.Save();g.SetClip(outline);
                using(var shade=new LinearGradientBrush(new Rectangle(37,11,80,153),Color.Transparent,Color.FromArgb(29,48,63,71),90f))
                    g.FillRectangle(shade,37,12,80,152);
                using(var dot=new SolidBrush(Color.FromArgb(137,69,82,89)))
                using(var high=new SolidBrush(Color.FromArgb(182,255,255,255))){
                    for(int row=0;row<36;row++){
                        for(int c=0;c<37;c++){
                            bool side=c>=26;
                            float x=side?99.3f+(c-26)*1.37f:40.2f+c*2.24f;
                            float y=73+row*2.24f+(side?4.5f-(c-26)*.75f:(x-40)*.075f);
                            float w=side?.81f:1.21f;
                            g.FillEllipse(high,x,y+.46f,w,1.22f);
                            g.FillEllipse(dot,x,y,w,1.16f);
                        }
                    }
                }
                g.Restore(saved);
            }
            using(var cap=new GraphicsPath()){
                cap.AddBezier(38,13,38,11,39,10,42,9);
                cap.AddLine(42,9,54,4);
                cap.AddBezier(54,4,57,2.8f,59,2.5f,62,2.8f);
                cap.AddLine(62,2.8f,110,5.8f);
                cap.AddBezier(110,5.8f,116,6.2f,117,9.4f,114,11);
                cap.AddLine(114,11,101,18);
                cap.AddBezier(101,18,98,19.7f,96,19.7f,92,19.4f);
                cap.AddLine(92,19.4f,43,16);
                cap.AddBezier(43,16,40,15.8f,38,15,38,13);
                cap.CloseFigure();
                // The outlet spans the entire rounded square. Project its radial
                // slats onto the top plane, then clip them to the curved rim.
                using(var top=new LinearGradientBrush(new Rectangle(37,2,80,19),Ui.C(0x65747e),Ui.C(0x33414d),90f))
                    g.FillPath(top,cap);
                var clip=g.Save();
                g.SetClip(cap,CombineMode.Intersect);
                const float cx=76.9f,cy=11.05f;
                using(var slat=new Pen(Ui.C(0xe5edf1),.78f)){
                    for(int k=0;k<72;k++){
                        double a=k*Math.PI/36;
                        float u=(float)Math.Cos(a),v=(float)Math.Sin(a);
                        float r=1.06f/Math.Max(Math.Abs(u),Math.Abs(v));
                        float dx=29.7f*u-9.9f*v,dy=1.92f*u+5.36f*v;
                        // Foreshorten the ribs that run along the long axis.
                        slat.Width=Math.Max(.22f,5.9f/(float)Math.Sqrt(dx*dx+dy*dy));
                        g.DrawLine(slat,cx,cy,cx+r*dx,cy+r*dy);
                    }
                }
                using(var ring=new Pen(Ui.C(0xf3f6f7),.58f))
                    g.DrawEllipse(ring,cx-18,cy-3.25f,36,6.5f);
                using(var disk=new SolidBrush(Ui.C(0xe3e9ed)))
                    g.FillEllipse(disk,cx-6.9f,cy-1.35f,13.8f,2.7f);
                g.Restore(clip);
                using(var rim=new Pen(Ui.C(0xf5f8f9),1.15f))g.DrawPath(rim,cap);
            }
            using(var black=new SolidBrush(Ui.C(0x10191d)))g.FillEllipse(black,59.4f,36.8f,17.6f,17.6f);
            using(var rim=new Pen(Ui.C(0x859399),.68f))g.DrawEllipse(rim,59.4f,36.8f,17.6f,17.6f);
            if(power){
                using(var f=new Font("Arial",pm.Length>3?4.4f:5.8f,GraphicsUnit.Pixel))
                using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
                    g.DrawString(pm,f,Brushes.White,new RectangleF(58.2f,37.5f,20,14),sf);
                using(var p=new Pen(Window.Mint,.68f))g.DrawArc(p,61.8f,39.2f,12.8f,12.8f,62,56);
            }
        }
    }
}
