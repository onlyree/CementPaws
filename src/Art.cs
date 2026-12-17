using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Cement {
partial class Art {
    public const double W=304,H=294;
    const string Ink="#100F11",White="#FFFEFF",FaceInk="#4C4C4A";
    static readonly string[] Fur={"#ABABA9","#49494C","#FFF9EA","#EEAC60","#E8D2AE","#FFFAEF","#939FAE","#FFFAF2","#AC9380","#8E9EAE","#F8EAD4","#DAA973"};
    static readonly string[] Shade={"#939391","#353538","#E6DAC5","#C47B44","#715954","#494548","#657586","#E99B54","#60524B","#667C8E","#A78C7B","#89532E"};
    static readonly string[] Accent={"#F4BF72","#8DDCC5","#FF94AD","#9675DA","#DB8AFF"};
    readonly Dictionary<string,Brush> brushes=new Dictionary<string,Brush>();
    readonly Dictionary<string,Pen> pens=new Dictionary<string,Pen>();
    readonly Dictionary<string,Geometry> shapes=new Dictionary<string,Geometry>();
    readonly Dictionary<string,FormattedText> labels=new Dictionary<string,FormattedText>();
    DrawingContext c;
    World s;
    Prefs p;
    int coat;
    string fur,shade,accent;
    double t;
    DrawingGroup keys;
    Layout oldLayout;
    bool oldLabels;
    int oldTheme;
    Brush B(string color) {
        if(color==null) return null;
        Brush b;
        if(!brushes.TryGetValue(color,out b)) {
            b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            b.Freeze(); brushes[color]=b;
        }
        return b;
    }
    Pen PenOf(string color,double width) {
        if(width<=0 || color==null) return null;
        string key=color+width;
        Pen pen;
        if(!pens.TryGetValue(key,out pen)) {
            pen=new Pen(B(color),width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
            pen.Freeze(); pens[key]=pen;
        }
        return pen;
    }
    Geometry Shape(string str) {
        Geometry g;
        if(!shapes.TryGetValue(str,out g)) {g=Geometry.Parse(str);g.Freeze();shapes[str]=g;}
        return g;
    }
    void Path(string data,string fill,double width=0,string stroke=Ink) {
        c.DrawGeometry(B(fill),PenOf(stroke,width),Shape(data));
    }
    void Ell(double x,double y,double w,double h,string color,double stroke=0,string outline=Ink) {
        c.DrawEllipse(B(color),PenOf(outline,stroke),new Point(x,y),w,h);
    }
    void Box(double x,double y,double w,double h,double rad,string fill,double stroke=0,string outline=Ink) {
        c.DrawRoundedRectangle(B(fill),PenOf(outline,stroke),new Rect(x,y,w,h),rad,rad);
    }
    void Line(double x,double y,double a,double b,string col,double w) {
        c.DrawLine(PenOf(col,w),new Point(x,y),new Point(a,b));
    }
    void Curve(Point a,Point b,Point d,Point e,string col,double w) {
        var g=new StreamGeometry();
        using(var k=g.Open()) {k.BeginFigure(a,false,false);k.BezierTo(b,d,e,true,true);}
        g.Freeze(); c.DrawGeometry(null,PenOf(col,w),g);
    }
    void Move(double x,double y) {c.PushTransform(new TranslateTransform(x,y));}
    void Scale(double f,double x=0,double y=0) {c.PushTransform(new ScaleTransform(f,f,x,y));}
    void Rotate(double f,double x=0,double y=0) {c.PushTransform(new RotateTransform(f,x,y));}
    void Pop(int n=1) {while(n-->0) c.Pop();}
    static readonly Typeface font=new Typeface(new FontFamily("Segoe UI, Microsoft YaHei UI, Segoe UI Symbol"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
    void Text(string text,double x,double y,double size,string col=Ink,double max=999) {
        string k=text+"|"+size+col;
        FormattedText ft;
        if(!labels.TryGetValue(k,out ft)) {
            ft=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,font,size,B(col),1.0);
            labels[k]=ft;
        }
        Scale(Math.Min(1,max/Math.Max(.01,ft.Width)),x,y);
        c.DrawText(ft,new Point(x-ft.Width/2,y-ft.Height/2));
        Pop();
    }
    void ColorSet(int index) {coat=index;fur=Fur[index];shade=Shade[index];}
    void Init(DrawingContext dc,World state) { c=dc; s=state; t=s.Time; p=s.P; accent=Accent[p.Theme]; ColorSet(p.Coat); }

    public void DrawIcon(DrawingContext dc,World state) {
        Init(dc,state);
        Move(640,640);Scale(s.Gaming?8.9:11.7);Move(-148,-87);Face(0,0,false,0,0);if(s.Gaming) Headset();Pop(3);
    }
    const string Head = "M 102.6 79.3 C 102 67 104.7 42.2 111.7 41.9 Q 117.3 41.3 131.6 58.6 Q 147.2 54.1 163.4 58.3 C 170.2 48.6 177.7 40.2 182.3 41.6 C 188 42.8 192.9 64.6 192.4 79.4 C 202.7 95.7 199.7 111.2 190.2 123.1 Q 150 154.5 105.7 123.3 Q 90.3 101.8 102.6 79.3 Z";
    void Face(double lookX,double lookY,bool happy,double closed,double ear) {
        c.PushTransform(new SkewTransform(ear,0,148,100));
        Geometry head=HeadShape();
        c.DrawGeometry(B(fur),null,head);
        if(coat>=3) {
            c.PushClip(head);
            if(coat==3 || coat==8 || coat==11) {
                Path("M135 53 Q137 72 141 63 L142 52 M146 54 Q149 75 152 55 M155 50 Q154 72 159 63 L164 49",shade);
                if(coat==11) {Ell(109,82,4,3,shade);Ell(181,68,4,3,shade);Ell(117,69,3,3,shade);}
            }
            if(coat==4 || coat==10) {
                Path("M95 35 L134 47 Q119 79 100 72Z M158 43 Q174 78 200 73 L191 33Z",shade);
                Ell(148,94,37,26,shade);
            }
            if(coat==9 || coat==10 || coat==3) Path("M108 119 Q141 94 148 77 Q161 110 190 118 L148 144Z","#FFF8EF");
            if(coat==5 || coat==7) {
                Ell(116,67,28,39,shade); Ell(187,53,22,21,"#494548");
            }
            Pop();
        }
        Pop();
        Move(lookX*3.4,lookY*2.3);
        double cozy=s.Contentment;
        if(happy || cozy>0) {
            Ell(115,102,5.3+cozy*2,2.6+cozy,"#F3A6A3");Ell(182,102,5.3+cozy*2,2.6+cozy,"#F3A6A3");
        }
        if(s.GlassesMoving) {
            closed=0;
            Move(0,Math.Abs(s.GlassesAngle)*.09);Rotate(s.GlassesAngle,148,89);
        } else closed=Math.Max(closed,cozy);
        if(closed<.84) {
            c.PushTransform(new ScaleTransform(1,1-.93*closed,148,89));
            Line(144.8,89.4,151.4,89.4,FaceInk,1.65);
            Ell(132.8,89.4,12.1,12.1,White,2.1,FaceInk);
            Ell(163.4,89.4,12.1,12.1,White,2.1,FaceInk);
            Pop();
            if(s.GlassesMoving) {
                Pop(2);
                double shine=Pulse(t-s.GlassesAt,.85,1.3,.17);
                if(shine>0){
                    Move(148+s.Side*28,77);Scale(shine*.56);
                    Path("M0 -16 Q2 -3 12 0 Q2 2 0 16 Q-2 2 -12 0 Q-2 -3 0 -16Z","#FFF2AE",1.8,"#BA8741");
                    Pop(2);
                }
            }
            if(closed<.6) Path("M124 72.9 Q129 68.9 134 69.4",null,1.4,FaceInk);
        } else if(cozy>.8)Path("M122 92 Q132 81 143 92 M153 92 Q164 81 174 92",null,2.9,FaceInk);
        else Path("M121 89 Q133 97 144 89 M152 89 Q163 97 175 89",null,2.8,FaceInk);
        if(s.Eating) SnackMouth();
        else if(Yawning>.04)YawnMouth();
        else if(s.Nap>.8 || (s.Paused && !s.Choosing)) Ell(148,110,3,2.8,"#786E65",1.6,FaceInk);
        else Path("M144 108 Q147 111.5 148.5 111.2 Q150.2 111.1 153 107.4",null,2.35,FaceInk);
        Pop();
        Path("M123 110.4 Q112 109.3 102 113.3 M123 115 Q111 117.2 104.7 123.1 M123 119.6 Q112 123.6 104.2 132 M172.6 110.4 Q183.5 109.5 193.5 113.4 M172.7 115 Q184.9 117.4 191 122.8 M172.7 119.7 Q185.7 125 191.9 132",null,1.04,coat==2?"#B2A68F":"#E4E3E1");
    }
    void Tail(double nap) {
        double u=Math.Sin(t*2.3),v=Math.Sin(t*1.8);
        Point root=new Point(s.Traveling?180:188,211);
        Point mid=new Point(229+u*3,198+4*v+nap*5);
        Point tip=new Point(257+v*4,176+8*u+nap*28);
        Point b=new Point(mid.X-5,mid.Y+12),d=new Point(mid.X+6,mid.Y-14+nap*11);
        Curve(root,new Point(218,213),b,mid,fur,15.1);
        Curve(mid,d,new Point(tip.X-13,tip.Y+1),tip,coat>2?shade:fur,15.1);
    }
    void Body() {
        bool tucked=s.Pad && !s.SnackBusy && t-s.Change>=2.2;
        var body=new StreamGeometry{FillRule=FillRule.Nonzero};
        using(var k=body.Open()) {
            for(int side=-1;side<=1;side+=2) {
                // Each half starts inside the face and flows out from the neck.
                k.BeginFigure(new Point(148,105),true,true);
                k.LineTo(new Point(148+side*30,105),true,true);
                k.BezierTo(new Point(148+side*29,139),new Point(148+side*51,161),new Point(148+side*49.5,204),true,true);
                if(tucked)k.QuadraticBezierTo(new Point(148+side*51,242),new Point(148,242),true,true);
                else {
                    k.BezierTo(new Point(148+side*48.5,224),new Point(148+side*44,232),new Point(148+side*41,241),true,true);
                    k.BezierTo(new Point(148+side*46,251),new Point(148+side*39,256.4),new Point(148+side*33,256.4),true,true);
                    k.QuadraticBezierTo(new Point(148+side*24,256.4),new Point(148+side*22,248),true,true);
                    k.QuadraticBezierTo(new Point(148+side*12,246),new Point(148,246),true,true);
                }
            }
        }
        body.Freeze();
        c.DrawGeometry(B(fur),null,body);
        if(!tucked)
            Path("M107 241 Q111 237 120 241 M189 241 Q185 237 176 241",null,1.05,shade);
        if(coat==3 || coat==9 || coat==10 || coat==7 || coat==4 || coat==5)
            Path("M117 129 Q147 144 179 129 Q139 222 117 129","#FFF9ED");
        if(coat==8 || coat==11) {
            c.PushClip(body);
            Path("M99 162 Q128 175 95 173 M93 181 Q128 191 91 192 M198 160 Q166 174 202 171 M203 181 Q166 190 205 191",shade);
            Pop();
        }
    }
    void Arm(Paw paw,bool left) {
        Point end=paw.Pos;
        double center=left?129.5:166;
        double dx=end.X-(left?131:165),dy=end.Y-250;
        double stretch=World.Clamp((Math.Abs(dx)+Math.Abs(dy))/55,0,1);
        double w=9.5+paw.Hit*1.1;
        Point a=new Point(center-13.5,191),b=new Point(center+13.5,191);
        double angle=Math.Atan2(dx,Math.Max(27,53+dy)) * 1.13;
        Vector across=new Vector(Math.Cos(angle),-Math.Sin(angle));
        Vector along=new Vector(Math.Sin(angle),Math.Cos(angle));
        end+=new Vector(0,-2*stretch);
        Point l=end-w*across,r=end+w*across;
        double reach=20+16*stretch;
        double bend=20;
        Point c1=new Point(a.X+2,191+bend),c2=l-along*reach;
        Point d1=new Point(b.X-2,191+bend),d2=r-along*reach;
        var g=new StreamGeometry();
        using(var k=g.Open()) {
            k.BeginFigure(a,true,false);k.BezierTo(c1,c2,l,true,true);
            k.BezierTo(l+along*5.5,r+along*5.5,r,true,true);
            k.BezierTo(d2,d1,b,true,true);
        }
        g.Freeze();
        if(stretch>.03) Ell(end.X,end.Y+3,10,3,"#2F2A2825");
        Move(end.X,end.Y);
        Rotate(-angle*180/Math.PI);
        Ell(0,4.2,9.35,6.8+paw.Hit*.9,fur,.55,shade);
        Pop(2);
        var tone=coat==2?"#BFB6A4":coat==1?"#888888":"#81817F";
        Curve(a,c1,c2,l,tone,2.3);Curve(b,d1,d2,r,tone,2.3);
        c.DrawGeometry(B(fur),null,g);
        if(p.Theme>=3 && !s.Pad && !s.DJ && !p.Privacy && paw.Hit>.05) {
            c.PushOpacity(paw.Hit);
            for(int i=-1;i<=1;i+=2) {
                Line(end.X+i*12,end.Y+2,end.X+i*17,end.Y+.5,"#FFF6FF",1.7);
                Line(end.X+i*11,end.Y+6,end.X+i*14,end.Y+8.5,"#FAD3FF",1.6);
            }
            Pop();
        }
    }
    void Star(double x,double y,double r) {
        Move(x,y);Scale(r/15);Path("M0 -17 Q2 -3 13 0 Q2 3 0 17 Q-2 3 -13 0 Q-2 -3 0 -17Z","#FFD659",2.7);Pop(2);
    }
    void Love(double x,double y,double r) {
        Move(x,y);Scale(r/15);Path("M0 13 C-27 -2 -12 -21 0 -10 C13 -21 26 -2 0 13Z","#FF8290",1.7);Pop(2);
    }
    void Expressions(double nap,double pat) {
        if(nap>.3) {
            for(int i=0;i<3;i++) {
                double u=(t*.38+i/3.0)%1;
                double x=203+u*39+4*Math.Sin(u*9),y=103-u*59;
                c.PushOpacity(Math.Min(1,nap*2)*Math.Sin(u*Math.PI));
                Rotate(-14+u*20,x,y);Text("Z",x,y,14+u*10,White);Text("Z",x,y,12+u*10);Pop(2);
            }
        } else if(pat<1.25 && pat>=0) {
            for(int i=0;i<4;i++) {
                double u=(pat-.105*i)/.85;
                if(u<0 || u>=1)continue;
                double x=(i%2==0?206+22*u:89-24*u),y=(i<2?86:73)-31*u;
                double r=10*Math.Sin(Math.PI*Math.Pow(u,.66));
                if(i<2) Love(x,y,r); else Star(x,y,r*.79);
            }
        } else if(s.Caps && !p.Privacy && s.Listening && p.Keyboard) {
            Box(138,s.Gaming?44:31,20,19,6,accent,1.2);Text("↑",148,s.Gaming?52:39,14);
        }
    }
    void Headset() {
        // Keep the same pose transform as the face, including during pats and naps.
        const string arch="M90 90 C90 48 116 35 147 35 C179 35 206 48 206 90";
        Path(arch,null,9,"#433564");
        Path(arch,null,5.7,"#947CD9");
        Path("M104 53 Q116 36 147 36 Q180 36 192 53",null,8.7,"#65539F");
        Path("M108 47 Q121 33 147 33 Q175 33 188 47",null,2.4,"#CDB9FA");
        for(int side=0;side<2;side++) {
            if(side==1)c.PushTransform(new ScaleTransform(-1,1,148,88));
            Rotate(-6,94,90);
            Box(87,65,7,21,3,"#4A3B72");
            Box(88.5,68,3.5,12,1,"#BEB2EE");
            Box(89,74,17,35,7.7,"#393052");
            Box(93,77,9,29,4,"#564C71");
            Box(80,75,17,32,7,"#7661BD",1.5,"#483774");
            Box(81.7,77,11,27.5,5,"#A792EC");
            Box(83.6,81,6.8,19,3.2,"#5D4997");
            Box(85.3,83,3.4,15,1.65,s.Paused?"#A787D1":t-Math.Max(s.LastKey,s.ClickAt)<.21?"#FFFFFF":"#EAC1FF");
            Pop();
            if(side==1)Pop();
        }
        Path("M91 101 C94 119 106 125 129 120",null,3.2,"#423555");
        Ell(91,101,3.6,3.6,"#403360");
        Rotate(-9,130,120);
        Box(123,115.8,15.2,8.5,4.2,"#3B3353");
        Box(132,117.6,3.2,4.9,1.55,"#F2BDFF");
        Pop();
    }
    void Controller() {
        const string shell="M99 224 Q74 224 69 249 L58 283 C52 309 72 314 87 302 L109 281 Q113 277 119 277 L177 277 Q184 277 188 282 L209 302 C225 315 244 307 238 283 L227 249 Q222 224 197 224 Z";
        Box(80,219,38,17,7,"#43366D");
        Box(178,219,38,17,7,"#43366D");
        Move(0,4);Path(shell,"#4E3F80",2,"#433966");Pop();
        Path(shell,"#9884E0",2.1,"#493D78");
        Path("M64 277 L72 250 Q76 227 99 227 H197 Q218 227 224 250 L232 277",null,3,"#CCBAFA");
        Path("M110 276 Q148 270 186 276 L200 290 L181 281 L115 281 L97 291 Z","#51427E");
        // A curved grip on each side, with paired thumbsticks.
        for(int i=0;i<2;i++) {
            if(i==1)c.PushTransform(new ScaleTransform(-1,1,148,240));
            Path("M64 284 Q69 269 85 279 L94 290 L83 300 Q59 313 64 284Z","#7A65BD");
            Path("M71 287 L75 291 M77 284 L81 288",null,2.25,"#BDA9F9");
            Ell(126,270,12.8,12.8,"#6853A2");
            Ell(126,269,10.2,10.2,"#3D355D");
            Ell(126+(i==0?s.StickX*3:0),267+(i==0?s.StickY*3:-s.Punch*2),7.6,7.6,"#564D7E",1.5,"#271F41");
            Ell(126,264,3.5,1.3,"#796DA7");
            if(i==1)Pop();
        }
        Box(129,231,38,18,7,"#6C58A9");
        Box(131,233,34,13,5,"#CEBFFD");
        Ell(148,241.3,3.8,2.5,"#7963B9");
        Ell(143,237.4,1.65,1.75,"#7963B9");Ell(148,236.4,1.6,1.7,"#7963B9");Ell(153,237.4,1.65,1.75,"#7963B9");
        Box(144,253,8,3,1.5,t-s.LastKey<.2?"#FFFFFF":"#66F1DF");
        Ell(100,252,20.5,20.5,"#7663BB");
        Box(94.5,235,11,34,3,"#40355E");
        Box(83,246.5,34,11,3,"#40355E");
        Box(96,236.5,8,7,1.5,s.StickY<-.2?"#FAEDFF":"#645483");
        Box(96,260.5,8,7,1.5,s.StickY>.2?"#FAEDFF":"#645483");
        Box(84.5,248,7,8,1.5,s.StickX<-.2?"#FAEDFF":"#645483");
        Box(108.5,248,7,8,1.5,s.StickX>.2?"#FAEDFF":"#645483");
        for(int j=1;j<=4;j++) {
            double x=196+(j==1?-12:j==3?12:0),y=252+(j==2?-12:j==4?12:0);
            bool lit=s.PadButton==j && !p.Privacy;
            string col=j==1?"#8AD1FF":j==2?"#FFE189":j==3?"#FF90B6":"#84EAD4";
            Ell(x,y+1.3,7.1,7.1,"#514079");
            if(lit)Ell(x,y,10,10,"#7BFFF9FF");
            Ell(x,y,5.9,5.9,lit?White:col);
            Ell(x-1.6,y-2.2,2.2,1.1,"#BDFFFFFF");
        }
    }
    void CrystalKey(Cap cap,bool light) {
        bool neon=p.Theme==4;
        int sc=cap.Scan;
        bool glass=(sc>=2 && sc<=14)||(sc>=16 && sc<=27)||(sc>=30 && sc<=41)||(sc>=44 && sc<=53)
            ||(sc>=71 && sc<=83 && sc!=74 && sc!=78);
        Rect b=cap.Box;
        double x=b.X,y=b.Y+(light?.95:0),w=b.Width,h=b.Height;
        string baseColor=glass?(neon?"#AD6BE0":"#9985B7"):(neon?"#47218C":"#544096");
        string top=light?"#FFEDFF":glass?(neon?"#EAA9FF":"#D7C9E3"):(neon?"#432484":"#806BC3");
        Box(x,y+.48,w,h,1.05,baseColor);
        Box(x+.18,y,w-.36,h-.8,1.03,top,.42,glass?"#E8DAFB":neon?"#A270F9":"#9881CF");
        if(glass) {
            Box(x+.95,y+.48,w-1.9,h-1.8,.85,neon?"#6CFADEFF":"#59FFF7FF",.32,neon?"#FCF6FF":"#A793C3");
            Line(x+1.2,y+.7,x+w-1.2,y+.7,"#FDF5FF",.6);
            if(!p.Labels) {
                Box(x+w*.5-1.6,y+1.3,3.2,h-3,1,neon?"#ADFFFFFF":"#7B9E8AAB");
                Line(x+1.15,y+1.3,x+1.15,y+h-2.1,"#DCFFFFFF",.55);
            }
        } else {
            Line(x+1,y+.42,x+w-1,y+.42,neon?"#AC75ED":"#AA94E6",.61);
            if(sc==57) Line(x+w*.38,y+h*.46,x+w*.62,y+h*.46,neon?"#D288FF":"#CEBFF8",.8);
        }
        if(p.Labels && cap.Legend!="")
            Text(cap.Legend,x+w*.5,y+h*.43,cap.Legend.Length==1?4.75:3.9,glass||light?"#442E59":"#F3E8FF",w-1.3);
    }
    void Key(Cap cap,bool light) {
        if(p.Theme>=3){CrystalKey(cap,light);return;}
        Rect b=cap.Box;
        double x=b.X,y=b.Y+(light?1:0),w=b.Width,h=b.Height;
        bool gold=cap.Scan==1 || cap.Scan==28;
        string fill=light?"#FF9953":gold?accent:(cap.Kind==1 || cap.Kind==2)?"#E7E2D5":"#FFFDF5";
        if(!p.Labels) {
            Box(x+.38,y+.8,w-.76,h+1.6,1.2,fill);
            Box(x-.31,y-.35,w+.62,h-1.48,.92,fill);
        } else {
            Box(x,y,w,h,1.1,fill);
            if(cap.Legend!="") Text(cap.Legend,x+w*.5,y+h*.48,cap.Legend.Length==1?4.85:4.0,"#292622",w-1.2);
        }
    }
    void Keyboard() {
        var board=s.Board;
        if(keys==null || oldLayout!=board || oldLabels!=p.Labels || oldTheme!=p.Theme) {
            keys=new DrawingGroup();
            DrawingContext canvas=c;
            using(c=keys.Open()) {
                Move(board.X,0);
                if(p.Theme>=3) {
                    bool neon=p.Theme==4;
                    const string chassis="M8 266 Q9 257 15 256 H214 Q221 256 222 265 L229 299 Q231 308 226 308 H5 Q-1 308 1 298Z";
                    if(neon) {
                        Path(chassis,null,10,"#22965DFF");Path(chassis,null,5,"#5BB673FF");
                    }
                    Path(chassis,neon?"#371768":"#594391",1.3,neon?"#8154EC":"#59448A");
                    Path("M9 265 Q10 257 15 257 H214 Q220 257 221 265 L228 297 Q229 302 224 302 H6 Q1 302 2 297Z",
                      neon?"#A046F3":"#66529D",1.3,neon?"#C187FA":"#9885D4");
                    Line(7,303,222,303,neon?"#CC8BFF":"#9D86D7",1.8);
                    Line(10,306,220,306,neon?"#7747EB":"#7966BC",1.3);
                } else Path("M8 269 Q9 262 16 262 L211 262 Q218 262 219 267 L229 298 Q231 309 226 309 L5 309 Q-1 309 .5 298Z","#242322");
                Pop();
                foreach(var k in board.Keys.Values) Key(k,false);
            }
            c=canvas;keys.Freeze();oldLayout=board;oldLabels=p.Labels;oldTheme=p.Theme;
        }
        c.DrawDrawing(keys);
        if(!p.Privacy) foreach(var item in s.Lights) {
            Cap k;
            if(board.Keys.TryGetValue(item.Key,out k)) {
                if(p.Theme>=3) {
                    Ell(k.Center.X,k.Center.Y,18,10,"#66E094FF");
                    Ell(k.Center.X,k.Center.Y,12,7,"#A8F4C6FF");
                }
                Key(k,true);
                Box(k.Box.Left-.4,k.Box.Top,k.Box.Width+.8,k.Box.Height+2,2,null,1.3,p.Theme>=3?"#FFF0FF":"#FFD762");
            }
        }
    }
    void Mouse() {
        int buttons=p.Privacy?0:s.Buttons|(t-s.ClickAt<.14?s.LastClick:0);
        Point at=s.MousePos;
        Move(at.X,at.Y); Rotate(p.Mirror?17:-17);
        Ell(0,0,16.3,14.8,"#FFFDF3",1.35,"#272522");
        if(buttons!=0) {
            c.PushClip(new EllipseGeometry(new Point(),15.9,14.4));
            Box((buttons&1)!=0?-16:0,-16,16,19,2,accent);
            Pop();
        }
        Box(-1.6,-5.6,3.2,10.2,1.5,"#EACD89");
        Box(-1.18,-3.8-(t-s.WheelAt<.14?2.6*s.Wheel:0),2.36,7.8,1,Ink);
        if(!p.Privacy && t-s.WheelAt<.25) Text(s.Wheel>0?"↑":"↓",0,-23,14);
        Pop(2);
    }
    void DJDeck() {
        Box(32,325,462,116,19,"#242327",7); Box(33,320,460,110,18,"#57535B",6);
        for(int i=0;i<2;i++) {
            Move(i==0?138:386,373);
            c.PushTransform(new ScaleTransform(1,.56));
            Ell(0,0,83,83,"#292831",5);
            for(int ring=0;ring<4;ring++) Ell(0,0,75-ring*10,75-ring*10,null,2,"#47424C");
            Rotate(s.Dial*(i==0?1:-1));
            Ell(0,0,30,30,i==0?accent:"#9DE3D4",4);
            Ell(0,0,6,6,Ink);
            Line(35,0,70,0,White,3); Pop(3);
        }
        for(int i=0;i<5;i++) {
            for(int j=0;j<6;j++) Box(232+i*13,383-j*8,10,5,1,j<s.Level*(10+3*Math.Sin(i+t*4))?(j<4?"#84EBBF":accent):"#2D2834");
            Box(232+13*i,400,10,14,3,i%2==0?accent:"#F388A4",1.2);
        }
        if(s.Level>.005) {
            for(int i=0;i<4;i++) {
                double u=(t*.74+i*.25)%1;
                c.PushOpacity(Math.Sin(Math.PI*u));
                Text(i%2==0?"♪":"♫",i%2==0?73-u*25:430+20*u,172-126*u,35,Ink);
                Pop();
            }
        }
    }
    void Pops() {
        foreach(var b in s.Pops) {
            double u=(t-b.Start)/.68;
            double w=11+b.Label.Sum(ch=>ch>127?12:8);
            double x=World.Clamp(b.At.X,w/2+4,W-w/2-4),y=b.At.Y-25-49*u;
            c.PushOpacity(World.Clamp((1-u)*3,0,1));
            Move(x,y); Scale(.8+.20*Math.Min(1,u*11));
            Box(-w*.5,-10,w,22,6,Ink,1.7); Box(-w*.5,-12,w,22,6,"#FFF9EC",1.7);
            Text(b.Label,0,-2,12);
            Pop(3);
        }
    }

    void Cat(double x,double zoom,double tilt,bool shift,bool happy) {
        double nap=shift?0:s.Nap;
        double breathe=Math.Sin(t*2.9);
        double blink=Math.Max(nap,Math.Pow(Math.Max(0,Math.Cos(t*1.65-3.02)),160));
        double y=nap*(18+2*breathe)+breathe*.58+s.Nod;
        double roll=tilt+s.LookX*2+nap*11+3*s.Lean+(happy?Math.Sin((t-s.Pat)*11)*5:0);
        if(!s.SnackBusy && s.Reading)roll+=Math.Sin(t*1.9)*2;
        if(s.Choosing) {
            double side=s.HoverFood==s.MenuLeft?-1:s.HoverFood==s.MenuRight?1:0;
            roll=side*6;
            y=1+Math.Sin(t*2.7)*.7;
        }
        if(s.Eating) {
            double age=s.FoodAge;
            y=s.Spicy?Math.Sin(age*17)*1.8:Math.Sin(age*9)*.9;
            roll=s.Spicy?Math.Sin(age*15)*4:Pantry.Beverage(s.Food)?-7*Pulse(age,.57,3.78,.43):0;
            happy=!Pantry.Beverage(s.Food) && s.Food!=Snack.Noodles && age>1.09;
            blink=s.Spicy?.93:blink;
        }
        if(s.Reacting && !s.SnackBusy){
            double b=Pulse(t-s.PokeAt,0,.78,.17);
            roll-=s.Cheek*9*b;y+=3*b;
        }
        if(s.Dragging)roll+=Math.Sin(t*11)*5;
        Move(x,shift?-Math.Abs(Math.Sin(t*12))*5:0);Scale(zoom,148,255);
        if(!s.Traveling){Tail(nap);Body();}
        else if(!s.Peeking)Sit(nap);
        double dx=s.LookX*2+nap*4+s.Lean*7;
        if(!shift && !s.SnackBusy)MannerPose(ref dx,ref y,ref roll,ref blink);
        PositionFace(dx,y-s.HeadRise,roll);
        Face(s.LookX,s.LookY,happy,happy?0:blink,Math.Pow(Math.Max(0,Math.Cos(t*1.32)),40)*1.15);
        if(s.Gaming && !s.Eating) Headset();
        if(s.Reacting && !s.SnackBusy) {
            double f=Pulse(t-s.PokeAt,0,.84,.2);
            Move(148+s.Cheek*32,106);Scale(f);
            Ell(0,0,9,4.2,"#F49B9C");
            for(int i=-1;i<=1;i++) Line(4*i-1,1,4*i+1,-1,"#DD727C",1.4);Pop(2);
        }
        Pop(2);
        if(shift) {
            Arm(new Paw(131,250+6*Math.Sin(t*12)),true);
            Arm(new Paw(165,250-6*Math.Sin(t*12)),false);
        }
        Pop(2);
    }
    public void Draw(DrawingContext dc,World state) {
        if(state.Traveling)dc.PushTransform(new TranslateTransform(0,state.SceneY));
        BaseDraw(dc,state);
        if(state.Traveling)dc.Pop();
        Move(0,-25);DrawFX();Pop();
    }
    void BaseDraw(DrawingContext canvas,World state) {
        Init(canvas,state);
        Move(0,-25);
        double change=t-s.Change,pat=t-s.Pat;
        bool swapping=change<2.2;
        if(swapping) {
            double q=World.Clamp(change/.67,0,1),r=World.Clamp((change-1.54)/.66,0,1);
            double z=(1-Math.Cos(q*Math.PI))*.5-(1-Math.Cos(r*Math.PI))*.5;
            ColorSet(s.OldCoat);
            Cat(z*54+r*230,1-.12*z,-9*z,true,false);
            ColorSet(p.Coat);
            Cat(-54*z-(1-q)*260,1-.12*z,9*z,true,true);
            if(change>.58 && change<1.6)Star(148,88,10+3*Math.Sin(t*19));
        } else {
            Cat(0,1,s.Dragging?-6:0,false,pat<.94 && !s.Dragging);
            if(!s.SnackBusy) Expressions(s.Nap,pat);
        }
        if(s.Choosing) {
            double f=Ramp(s.ChoiceAge,0,.29);
            Arm(new Paw(131-f*6,250-f*16),true);
            Arm(new Paw(165+f*6,250-f*16),false);
            Choices();Pop();return;
        }
        if(s.Eating) {
            if(Pantry.Beverage(s.Food)){Keyboard();Mouse();}
            else PlaceSetting();
            SnackScene();
            Pop();return;
        }
        if(s.Away && !swapping){Pastime();Pop();return;}
        double drop=World.Clamp((t-s.Switch)/.42,0,1);
        if(s.Pad) {
            GameGrip(drop,!swapping);
            Pop();return;
        }
        Move(0,72*(1-drop)*(1-drop));
        if(s.DJ) {Move(11,77); Scale(.55);DJDeck();Pop(2);}
        else {Keyboard();Mouse();}
        Pop();
        if(!swapping) {
            if(s.Dragging) {
                Arm(new Paw(119+8*Math.Sin(t*9),243+6*Math.Cos(t*9)),true);
                Arm(new Paw(179+8*Math.Sin(t*9),243-6*Math.Cos(t*9)),false);
            } else if(s.Left.Start>s.Right.Start){Arm(s.Right,false);Arm(s.Left,true);}
            else {Arm(s.Left,true);Arm(s.Right,false);}
        }
        if(!p.Privacy) Pops();
        Pop();
    }
}
}
