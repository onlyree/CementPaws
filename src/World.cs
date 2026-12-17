using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using System.Windows;

namespace Cement {
enum Station { Typing, Music, Gaming, Book, Peek }
public partial class Prefs {
    public int Size = 100, Sleep = 45, Volume = 35, Tone, Coat, ShiftMinutes = 30, Theme, PawStyle;
    public bool GamePad = true, AlwaysTop = true, HideFull = true, Labels, Bubbles, Sound, NumberPad,
        Mirror = true, Privacy, Through, Rotate, Handover = true, Mouse = true, Keyboard = true;
    public string[] Names = (string[])Coats.Clone();
    public static readonly string[] Coats = {"水泥灰", "煤球黑", "奶油白", "橘白", "暹罗", "奶牛", "蓝灰", "三花", "狸花", "蓝白", "布偶", "豹纹"};
    public List<Spot> Spots = new List<Spot>();
    public class Spot { public string Displays; public int X, Y; }
    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CementPaws");
    static readonly string FileName = Path.Combine(Folder,"prefs.xml");
    internal static Action<string,Exception> Report=delegate {};
    public static Prefs Load() {
        try {
            using (var stream = File.OpenRead(FileName)) {
                var p = (Prefs)new XmlSerializer(typeof(Prefs)).Deserialize(stream);
                if (p.Names == null || p.Names.Length != Coats.Length) p.Names = (string[])Coats.Clone();
                if (p.Size<40 || p.Size>180 || p.Coat<0 || p.Coat>=Coats.Length || p.Theme<0 || p.Theme>4 || p.PawStyle<0 || p.PawStyle>2
                    || p.Sleep<1 || p.ShiftMinutes<1 || p.Tone<0 || p.Tone>2 || p.Volume<0 || p.Volume>100) return new Prefs();
                if(p.Spots==null)p.Spots=new List<Spot>();
                p.Spots.RemoveAll(spot=>spot==null);
                p.NormalizeEffects();
                return p;
            }
        } catch (FileNotFoundException) { return new Prefs(); }
        catch (DirectoryNotFoundException) { return new Prefs(); }
        catch (Exception e) { Report("preferences-read",e);return new Prefs(); }
    }
    public bool Save() {
        try {
            Directory.CreateDirectory(Folder);
            using(var stream = File.Create(FileName+".tmp")) new XmlSerializer(typeof(Prefs)).Serialize(stream,this);
            if(File.Exists(FileName)) File.Replace(FileName+".tmp",FileName,null);
            else File.Move(FileName+".tmp",FileName);
            return true;
        } catch (Exception e) { Report("preferences-write",e);return false; }
    }
}

class Cap {
    public int Scan, Kind;
    public string Name, Legend;
    public Rect Box;
    public Point Center {get {return new Point(Box.Left+Box.Width/2,Box.Top+Box.Height/2);}}
}

class Layout {
    public readonly Dictionary<int,Cap> Keys = new Dictionary<int,Cap>();
    public double X, CX;
    public bool Flip;
    double unit, offset, y;
    void Row(int r, double start = 0) {
        offset=start; y = 259 + (Flip ? 5-r : r)*6.33;
        unit = (198 + (Flip ? 5-r : r)*2.9)/(pad ? 20.35 : 16.0);
    }
    bool pad;
    void K(int scan, string name, double width=1, int type=0, string cap=null, int height=1) {
        double a=CX + (offset - (pad ? 10.175 : 8))*unit;
        if(Flip) a = 2*CX - a - width*unit;
        Keys.Add(scan,new Cap{Scan=scan, Name=name,Legend=cap??name,Kind=type,
            Box=new Rect(a+.36,y-(Flip?(height-1)*6.33:0),width*unit-.72,6.33*height-.55)});
        offset+=width;
    }
    void Letters(int first,string str) { foreach(char ch in str) K(first++,ch.ToString()); }
    public Layout(Prefs p) {
        pad=p.NumberPad; Flip=p.Mirror; X=Flip?55:19; CX=X+115;
        Row(0); K(1,"Esc",1,2);
        for(int i=1;i<=12;i++) K(i<=10 ? i+58 : i+76,"F"+i,1,(i-1)/4==1 ? 0 : 1);
        K(0x153,"Del",1,1); K(0x147,"Home",1,1); K(0x14f,"End",1,1);
        Row(1); K(41,"~"); Letters(2,"1234567890-="); K(14,"Backspace",2,1,"←"); K(0x149,"PgUp",1,1);
        Row(2); K(15,"Tab",1.5,1); Letters(16,"QWERTYUIOP[]"); K(43,"\\",1.5); K(0x151,"PgDn",1,1);
        Row(3); K(58,"Caps",1.8,1); Letters(30,"ASDFGHJKL;'"); K(28,"Enter",2.2,2,"↵"); K(0x152,"Ins",1,1);
        Row(4); K(42,"Shift",2.3,1); Letters(44,"ZXCVBNM,./"); K(54,"Shift",1.7,1); K(0x148,"↑",1,2); K(0x15d,"菜单",1,1,"≡");
        Row(5); K(29,"Ctrl",1.3,1); K(0x15b,"Win",1.2,1); K(56,"Alt",1.2,1); K(57,"Space",5.6,0,"");
        K(0x138,"Alt",1.2,1); K(0x15c,"Win",1.2,1); K(0x11d,"Ctrl",1.3,1);
        K(0x14b,"←",1,2); K(0x150,"↓",1,2); K(0x14d,"→",1,2);
        if(pad) {
            Row(0,16.35); K(0x137,"PrtSc",1,1); K(70,"Scr",1,1); K(0x145,"Pause",1,1,"Ⅱ");
            Row(1,16.35); K(69,"Num",1,1); K(0x135,"/"); K(55,"*"); K(74,"-");
            Row(2,16.35); Letters(71,"789"); K(78,"+",1,1,null,2);
            Row(3,16.35); Letters(75,"456");
            Row(4,16.35); Letters(79,"123"); K(0x11c,"Enter",1,2,"↵",2);
            Row(5,16.35); K(82,"0",2); K(83,".");
        }
    }
}

class Paw {
    public Point Pos, From, Goal;
    public double Start=-10, Until=-10, Hit;
    public Paw(double x, double y) { Pos=From=Goal=new Point(x,y); }
    public void Tap(Point to, double now) {
        Start=now; Until=now+.138; From=Pos; Goal=to;
    }
    public void Advance(Point rest,double now,double dt,double lift=12) {
        if(now<Until) {
            double u=World.Clamp((now-Start)/.058,0,1);
            Pos=From+(Goal-From)*(1-Math.Pow(1-u,3));
            Pos=new Point(Pos.X,Pos.Y-lift*Math.Sin(Math.PI*u));
            Hit=Math.Sin(Math.PI*World.Clamp((now-Start-.028)/.11,0,1));
        } else {
            Hit=0;
            Pos+=(rest-Pos)*(1-Math.Exp(-20*dt));
        }
    }
}
class Bubble {
    public string Label;
    public Point At;
    public double Start;
}
partial class World {
    public Prefs P;
    public Layout Board;
    public Paw Left=new Paw(131,250), Right=new Paw(165,250);
    public double Time, Activity, LastMouse=-20, LastKey=-20, Pat=-20, Change=-20, NextChange, Beat=-20, Switch=-20;
    public double Lean, LookX, LookY, Nod, Nap, Groove, Level, Dial, Grip;
    public Point MousePos;
    public int Buttons, OldCoat;
    public double Wheel, WheelAt=-20, ClickAt=-20;
    public int LastClick;
    public Station Current { get; private set; }
    public bool DJ {get{return Current==Station.Music;}}
    public bool Gaming {get{return Current==Station.Gaming;}}
    public bool Pad {get{return Gaming && P.GamePad;}}
    public bool Paused, Caps, Over, Dragging;
    public double StickX, StickY, PadTilt, Punch;
    public int PadButton;
    double padUntil=-10;
    bool lastLeft;
    public bool Listening {get { return !DJ && !Away && !Paused; }}
    public bool Active { get { return Expressive || Party || Reacting || Sparks.Count>0 || Eating || Time-Activity<1.5 || Time-Change<2.5 || Time-Switch<1 || Time-Pat<1.6 || (DJ && Level>.005); } }
    public List<Bubble> Pops = new List<Bubble>();
    public Dictionary<int,double> Lights = new Dictionary<int,double>();
    bool alternate;
    double moveX, moveY, lastPop=-1, avg;
    public Action<int> Sound;
    public World(Prefs p) {
        P=p; Board=new Layout(p); MousePos=new Point(p.Mirror?36:268,271); Schedule();
    }
    public void Schedule() {NextChange=Time+P.ShiftMinutes*60.0;}
    public void Reset() {
        EndSnack();ClearEffects();
        ResetGestures();Pops.Clear(); Lights.Clear(); Buttons=0; LastClick=0; Grip=0;
        lastLeft=alternate=false; PadButton=0; StickX=StickY=PadTilt=Punch=0; padUntil=-10;
        LastKey=LastMouse=WheelAt=ClickAt=-20; Activity=Time;
        Left=Pad?new Paw(91,239):new Paw(131,250); Right=Pad?new Paw(205,239):new Paw(165,250); moveX=moveY=0;
    }
    public void Rebuild() {Board=new Layout(P); Reset();}
    public void ChangeCoat(int coat) {
        if(P.Coat!=coat) {
            EndSnack();
            OldCoat=P.Coat; P.Coat=coat; Change=P.Handover?Time:-20; Pat=Time; Activity=Time;
        }
        Schedule();
    }
    public void Mode(Station next) {
        if(next!=Current) {Current=next; PeekTime=0; TurnPage=-20;NextPage=Time+3.5;Switch=Time; Level=avg=Groove=0; Reset();}
    }
    // Paw names follow the screen. A mirrored keyboard puts QWERT on the right.
    bool ChoosePaw(int scan,Point aim,double gap) {
        if(Gaming && P.Mouse && (Time-LastMouse<.45 || Buttons!=0)) return !P.Mirror;
        if(P.PawStyle==1) return !lastLeft;
        if(P.PawStyle==2) return Math.Abs(aim.X-Board.CX)<13 ? !lastLeft : aim.X<Board.CX;
        if(scan==57) return !lastLeft;
        bool letter=(scan>=16 && scan<=25)||(scan>=30 && scan<=38)||(scan>=44 && scan<=50);
        bool reachLeft=aim.X<Board.CX;
        if(letter) {
            bool fingerLeft=scan<=20 || (scan>=30 && scan<=34) || (scan>=44 && scan<=48);
            reachLeft=fingerLeft!=P.Mirror;
        }
        if(gap<.55 && (letter || (scan>=2 && scan<=11))) return !lastLeft;
        return reachLeft;
    }
    void TypeAt(bool left,Point aim) {
        lastLeft=left;
        Paw hand=left?Left:Right,other=left?Right:Left;
        if(Time<other.Until && (left?aim.X>other.Goal.X-21:aim.X<other.Goal.X+21))
            other.Until=Time;
        hand.Tap(aim,Time);
    }
    static int Direction(int scan) {
        switch(scan) {
            case 17:case 0x148:return 1;
            case 30:case 0x14b:return 2;
            case 31:case 0x150:return 3;
            case 32:case 0x14d:return 4;
            default:return 0;
        }
    }
    void Fire(int button) {
        PadButton=button;padUntil=Time+.15;
        Right.Tap(new Point(196+(button==1?-12:button==3?12:0),252+(button==2?-12:button==4?12:0)),Time);
    }
    void PadKey(int scan) {
        if(P.Privacy) {
            alternate=!alternate;
            (alternate?Left:Right).Tap(new Point(alternate?98:198,244),Time);return;
        }
        int dir=Direction(scan);
        if(dir!=0) {
            Lights[scan]=Time+1.2;
            Left.Tap(new Point(100+(dir==2?-12:dir==4?12:0),252+(dir==1?-12:dir==3?12:0)),Time);
        } else Fire(scan==57 || scan==28 ? 4 : scan==18 || scan==37 ? 3 : scan==16 || scan==23 ? 2 : 1);
    }
    public void Touch() {Pat=Activity=Time;}
    void BubbleAt(string key,Point at) {
        if(!P.Bubbles || P.Privacy || Time-lastPop<.035) return;
        if(Pops.Count>=5) Pops.RemoveAt(0);
        Pops.Add(new Bubble{Label=key,At=at,Start=Time});
        lastPop=Time;
    }
    public void Key(int scan,bool down) {
        if(!Listening || !P.Keyboard || scan==0) return;
        if(!down) {
            if(Lights.ContainsKey(scan)) Lights[scan]=Math.Max(LastKey+.14,Time+.034);
            return;
        }
        if(Choosing)EndSnack();
        if(Eating) {if(!autoSip)return;EndSnack();}
        double gap=Time-LastKey;
        LastKey=Activity=Time;
        Cap cap;
        if(Pad) {PadKey(scan);}
        else if(!P.Privacy && Board.Keys.TryGetValue(scan,out cap)) {
            Point aim=cap.Center;
            Lights[scan]=Time+1.1;
            TypeAt(ChoosePaw(scan,aim,gap),aim);
            BubbleAt(cap.Name,aim);
        } else {
            alternate=!alternate;
            Point pos=new Point(Board.CX+(alternate?-31:31),283);
            TypeAt(alternate,pos);
        }
        Scatter(P.Privacy?Board.CX:(lastLeft?Left:Right).Goal.X);
        if(P.Sound && Sound!=null) Sound(P.Privacy?1:scan);
    }
    public void Move(double dx,double dy,int press=0,int release=0,int wheel=0) {
        Buttons &= ~release;
        if(!Listening || !P.Mouse || Over || Dragging) return;
        if(press==0 && release==0 && wheel==0 && Math.Abs(dx)+Math.Abs(dy)<.01) return;
        if(Eating) {
            if(!autoSip || (press==0 && wheel==0 && Math.Abs(dx)+Math.Abs(dy)<3))return;
            EndSnack();
        }
        LastMouse=Activity=Time;
        moveX=Clamp(moveX+dx*.32,-9,9); moveY=Clamp(moveY+dy*.28,-14,14);
        Buttons=(Buttons|press)&~release;
        if(press!=0 || wheel!=0) {
            ClickAt=Time; LastClick=press;
            if(wheel!=0) {Wheel=Math.Sign(wheel); WheelAt=Time;}
            string name=wheel!=0?(wheel>0?"向上滚动":"向下滚动"):
                (press&1)!=0?"左键":(press&2)!=0?"右键":(press&4)!=0?"中键":(press&8)!=0?"后退":"前进";
            if(Pad) {
                if(P.Privacy) Right.Tap(new Point(198,244),Time);
                else Fire(wheel!=0?2:(press&1)!=0?4:(press&2)!=0?3:1);
            } else BubbleAt(name,MousePos);
            if(P.Sound && Sound!=null) Sound(-1);
        }
    }
    public void Audio(double peak) {
        if(!DJ || Paused || Eating) return;
        Level=Math.Max(peak,Level*.82); avg=avg*.90+peak*.10;
        if(peak>.003) Activity=Time;
        if(peak>.005 && ((peak>avg*1.12 && Time-Beat>.20) || Time-Beat>.62)) {
            Beat=Time;
            alternate=!alternate;
            (alternate?Left:Right).Tap(alternate?new Point(84,278):new Point(210,284),Time);
        }
    }
    public static double Clamp(double x,double lo,double hi) {return Math.Max(lo,Math.Min(hi,x));}
    public void Step(double now,double gx,double gy) {
        double dt=Clamp(now-Time,0,.1); Time=now;
        StepExtras(dt);
        if(Over || Dragging || SnackBusy) Activity=now;
        if(Eating)gx=gy=0;
        Pops.RemoveAll(g=>now-g.Start>.68);
        if(Lights.Count>0) {
            var gone=new List<int>();
            foreach(var pair in Lights) if(now>=pair.Value) gone.Add(pair.Key);
            foreach(int scan in gone) Lights.Remove(scan);
        }
        double quick=1-Math.Exp(-14*dt);
        double idle=now-Activity;
        bool sleepy=!SnackBusy && (Paused || (!Away && idle>P.Sleep));
        Nap+=((sleepy?1:0)-Nap)*(1-Math.Exp(-(sleepy?3:12)*dt));
        LookX+=(gx-LookX)*quick; LookY+=(gy-LookY)*quick;
        moveX*=Math.Exp(-4*dt); moveY*=Math.Exp(-4*dt);
        MousePos=new Point((P.Mirror?36:268)+moveX,271+moveY);
        bool mouse=!Pad && (now-LastMouse<.8 || Buttons!=0);
        Grip+=((mouse?1:0)-Grip)*quick;
        Lean+=((P.Mirror?-1:1)*Grip-Lean)*quick;
        Groove=(DJ&&!Paused)?Math.Sin(Math.PI*Clamp((now-Beat)/.32,0,1)):0;
        Dial+=dt*(Level>.002?132:0);
        double tapping=Math.Max(0,Math.Sin(Clamp((now-LastKey)/.19,0,1)*Math.PI));
        Nod=1.9*tapping+6*Groove+1.7*Math.Sin(now*3.3)*Grip;
        Point a=new Point(131,250), b=new Point(165,250);
        if(DJ) {
            a=new Point(85+7*Math.Sin(Dial*.03),273+4*Math.Cos(Dial*.03));
            b=new Point(172,270+10*Math.Sin(Dial*.017));
        } else if(Pad) {
            double x=0,y=0;
            if(!P.Privacy) foreach(var key in Lights.Keys) {
                switch(Direction(key)) {
                    case 1:y--;break;case 2:x--;break;case 3:y++;break;case 4:x++;break;
                }
            }
            if(now>padUntil) PadButton=0;
            StickX+=(Clamp(x,-1,1)-StickX)*quick;
            StickY+=(Clamp(y,-1,1)-StickY)*quick;
            Punch=Math.Sin(Math.PI*Clamp((now-ClickAt)/.18,0,1));
            PadTilt+=(StickX*5+moveX*.32+Punch*3-PadTilt)*quick;
            Nod+=Punch*2.6+StickY*1.4;
            double held=Math.Max(Math.Abs(StickX),Math.Abs(StickY));
            a=new Point(91+9*held+StickX*12,239+13*held+StickY*12);
            b=new Point(205+moveX*.36,239+moveY*.24);
        } else if(mouse) {
            var pos = new Point(MousePos.X+(P.Mirror?4:-4),MousePos.Y+1+(Buttons!=0 || now-ClickAt<.115?2:0));
            if(P.Mirror) a=pos; else b=pos;
        }
        Left.Advance(a,now,dt,Pad?3:12); Right.Advance(b,now,dt,Pad?3:12);
    }
}
}
