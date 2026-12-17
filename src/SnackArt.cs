using System;
using System.Windows;
using System.Windows.Media;

namespace Cement {
#if !NET8_0_OR_GREATER
class SnackIcon:FrameworkElement {
    public Snack Food;
    readonly Art art=new Art();
    protected override void OnRender(DrawingContext dc) {art.DrawSnackIcon(dc,Food);}
}
#endif
partial class Art {
    public void DrawSnackIcon(DrawingContext dc,Snack food) {
        c=dc; Move(24.5,22);
        if(Pantry.Beverage(food)){Scale(.53);Rotate(10);Beverage(food);Pop(2);}
        else if(food==Snack.Fish || food==Snack.Sherbet){Scale(.57);Product(food);Pop();}
        else if(food==Snack.Berry){Scale(.58);Rotate(12);Berry(0);Pop(2);}
        else {
            Move(0,5);Scale(.53);
            Line(4,-16,33,-43,"#815338",3.6);Line(10,-15,43,-40,"#815338",3.6);
            Bowl();Pop(2);
        }
        Pop();
    }
    static double Ramp(double x,double a,double b) {
        double f=World.Clamp((x-a)/(b-a),0,1);
        return f*f*(3-2*f);
    }
    static double Pulse(double x,double a,double b,double width) {
        return Ramp(x,a,a+width)*(1-Ramp(x,b-width,b));
    }
    void Can() {
        // Coordinates centred on the can, with the lip at -37.
        Path("M-17 -36 L17 -36 Q17 -32 21 -28 L21 28 Q17 32 17 36 L-17 36 Q-17 32 -21 28 L-21 -28Z","#16181A",1.3,"#25262A");
        Path("M-17 -29 Q-12 -27 -9 -27 L-9 31 L-16 29Z","#303337");
        Path("M13 -29 L20 -28 L20 28 L13 30Z","#0B0E10");
        Box(-17,-26,1.5,51,.75,"#55575C");
        Line(-14,-31,14,-31,"#3C4246",1.5);
        Box(-18,33,36,4,2,"#85888E");
        Box(-16,33,32,1.7,.8,"#DBDDD9");
        Ell(0,-35,18.3,4.8,"#B9BCC2",1.35,"#595C65");
        Ell(0,-35.5,15.7,3.3,"#666D75",1.25,"#F4F7F6");
        Ell(-6,-35.3,5.2,2.5,"#1A1C23");
        Ell(4,-35.7,5.5,2.2,null,1.5,"#E0E4E5");
        Path("M-15 -18 L-11 -15 L-10 -18 L-6 -12 L-8 -10 L-5 2 L-6 5 L-4 18 L-10 7 L-12 -6 L-14 -8Z M-5 -20 L0 -16 L2 -18 L4 -12 L2 -8 L3 4 L1 8 L1 22 L-3 10 L-2 3 L-4 -5Z M6 -17 L10 -14 L15 -19 L13 -9 L11 -7 L10 5 L8 8 L6 18 L6 6 L5 3 L7 -8Z","#8BEC32");
        Path("M-11 -13 L-8 2 M-2 -13 L0 4 M10 -10 L8 1",null,1.25,"#C8FF6E");
        Line(-8,26,8,26,"#B9D9A0",1.1);
        Line(-5,28,5,28,"#6F934E",.9);
        Ell(16,-19,1.25,2,"#707B7F");
        Ell(-15,12,1.25,2.1,"#6B7376");
    }
    void Berry(int bites) {
        if(bites>0) {
            Geometry cut=new RectangleGeometry(new Rect(-50,-50,100,100));
            for(int i=0;i<3;i++)
                cut=new CombinedGeometry(GeometryCombineMode.Exclude,cut,new EllipseGeometry(new Point(23-i*5,-14-i*5),9,10));
            if(bites==2)cut=new CombinedGeometry(GeometryCombineMode.Exclude,cut,new EllipseGeometry(new Point(-9,-20),21,18));
            c.PushClip(cut);
        }
        Path("M0 -20 C-16 -29 -33 -15 -26 3 Q-21 21 -4 31 Q0 34 5 31 Q23 19 27 1 C32 -17 13 -28 0 -20Z","#EF4251",1.7,"#AC3241");
        Path("M-25 -6 C-22 -20 1 -20 14 -15 C29 -9 18 12 3 19 Q-8 25 -17 13 Q-24 6 -25 -6Z","#FF5960");
        Ell(-15,-9,4.5,3.1,"#FFADB0");
        for(int j=0;j<4;j++) {
            int n=4-j;
            for(int i=0;i<n;i++) {
                double u=(i-(n-1)*.5)*11.6;
                Ell(u,j*9-4,1.34,2.2,"#B5423A");
                Ell(u,j*9-4.9,1.23,1.9,"#FFE59B");
            }
        }
        if(bites<2)Path("M0 -20 Q-3 -25 4 -33",null,4.25,"#34753B");
        if(bites<2)Path("M0 -21 Q-11 -31 -23 -23 L-14 -18 Q-20 -16 -22 -10 Q-10 -10 -4 -15 Q-4 -8 0 -6 Q7 -9 8 -16 L21 -11 Q19 -19 13 -20 L22 -24 Q9 -29 0 -21Z","#69B740",1.5,"#367339");
        if(bites<2)Path("M-14 -22 L0 -19 L12 -23",null,2,"#ABE46A");
        if(bites>0)Pop();
    }
    void Flame(double x,double y,double scale) {
        Move(x,y);Scale(scale);
        Path("M-15 2 Q-15 -6 -7 -15 Q-6 -8 -4 -7 Q4 -14 2 -25 Q13 -17 10 -6 Q15 -9 15 -12 Q22 9 8 15 Q-10 22 -15 2Z","#FD552C",1.45,"#C33930");
        Path("M-8 6 Q-8 0 -2 -6 Q0 -1 1 0 L6 -9 Q17 9 4 13 Q-5 16 -8 6Z","#FFCF4B");
        Pop(2);
    }
    void Bowl() {
        Path("M-40 -14 L40 -14 Q37 10 25 23 Q0 34 -25 23 Q-37 10 -40 -14Z","#29232A",1.65,"#36252A");
        Path("M-38 -6 Q0 4 38 -6 Q36 11 26 20 Q0 28 -26 20 Q-36 11 -38 -6Z","#D83232");
        Path("M-35 0 Q-28 19 -18 16 L-22 7 L-14 10 L-8 21 Q-24 25 -35 10Z M29 4 L16 17 L19 7 L9 13 L7 22 L23 19Z","#FF7E23");
        Ell(0,-13,41.5,12.8,"#481F1F",2.2,"#FFE8BD");
        Ell(0,-13,38.4,10.3,"#B7311D");
        for(int i=0;i<4;i++) {
            Move((i%2==0?2:-2),-18+i*3.6);
            Path("M-29 0 Q-25 -4 -20 0 T-10 0 T0 0 T10 0 T20 0 T30 0",null,2.5,i%2==0?"#FF972E":"#FFBC46");
            Pop();
        }
        Box(19,-17,6,3,1,"#69AE4F");
        Box(-13,-10,6,2.2,1,"#538E48");
        Ell(-21,-18,2.7,1.4,"#FFE6AA");
        Ell(10,-13,2.3,1.5,"#FFE6AA");
        Ell(0,11,13,12,"#282630");
        Flame(0,12,.55);
    }
    void Tray() {
        Ell(149,300,103,9,"#24291918");
        Path("M46 277 L55 253 Q57 245 68 245 H229 Q239 245 242 253 L252 277 L252 291 Q252 305 237 305 H61 Q46 305 46 291Z","#B77949",1.4,"#8F5E3D");
        Path("M46 279 L55 253 Q57 245 68 245 H229 Q239 245 242 253 L252 279 Q257 296 238 297 H60 Q41 296 46 279Z","#E7AC6F",1.4,"#A67043");
        Path("M54 278 L62 257 Q63 251 72 251 H224 Q232 251 234 257 L244 278 Q248 290 233 290 H66 Q50 290 54 278Z","#FFDEA5",1.9,"#BF844C");
        Path("M56 277 L63 259 Q65 254 72 254 H225 Q231 254 233 258 L242 278 Q245 288 233 288 H67 Q53 288 56 277Z","#FFE8B8");
        Path("M64 293 Q148 295 236 293",null,1.25,"#FBE1A8");
        Ell(149,302,3.8,2.1,"#744727");
        Ell(144.4,299.6,1.2,1.1,"#744727"); Ell(148.9,298.6,1.25,1.15,"#744727"); Ell(153.5,299.6,1.2,1.1,"#744727");
    }
    void BerryPlate(int count=3) {
        Ell(0,11,35,9,"#27A7653E");
        Ell(0,8,34,10.6,"#D4CEDF",.9,"#9B8E9B");
        Ell(0,5,36.5,11.5,"#FFFEF8",1.1,"#B59280");
        Ell(0,5,31.4,8.5,"#F0EAF9",1.6,"#AA92CB");
        for(int i=0;i<count;i++) {
            Move(i==0?-14:i==1?13:0,i==2?0:-5);
            Scale(i==2?.48:.45);
            Rotate(i==0?-26:i==1?26:6);
            Berry(0);
            Pop(3);
        }
    }
    void Soup() {
        Ell(0,25,38,8,"#2A995430");
        Line(1,-12,32,-49,"#A66E39",3.5);
        Line(10,-11,44,-43,"#A66E39",3.5);
        Line(28,-44,32,-49,"#E34F3C",3.7);
        Line(39,-38,44,-43,"#E34F3C",3.7);
        Bowl();
        for(int i=0;i<2;i++) {
            double f=(t*.6+i*.4)%1;
            c.PushOpacity(.25+.68*Math.Sin(f*Math.PI));
            Move(-21+i*14,-30-f*14);
            Path("M0 0 Q-5 -4 0 -8 Q4 -12 0 -16",null,2.8,"#FFF7EB");
            Pop(2);
        }
    }
    void Choices() {
        double rise=Ramp(s.ChoiceAge,0,.29);
        Move(0,62*(1-rise));
        Tray();
        double bob=.75*Math.Sin(t*5);
        bool fruit=s.HoverFood==s.MenuLeft, soup=s.HoverFood==s.MenuRight;
        ServeChoice(s.MenuLeft,101,fruit,bob);
        ServeChoice(s.MenuRight,197,soup,bob);
        for(int i=-1;i<=1;i+=2){
            double x=i<0?27:271;
            Ell(x,274,16,16,"#FFF1CA",1.5,"#A66B35");
            Line(x-2*i,268,x+4*i,274,"#865130",3);
            Line(x-2*i,280,x+4*i,274,"#865130",3);
        }
        for(int j=0;j<4;j++)Ell(137+j*8,293,2.05,2.05,j==s.MenuPage?"#7D4427":"#FFEBC0");
        if(fruit || soup) Love(fruit?66:236,225+bob,8.5);
        Pop();
    }
    void PlaceSetting() {
        Tray();
        if(s.Food==Snack.Fish || s.Food==Snack.Sherbet) {
            double plate=s.Food==Snack.Fish?101:197;
            Ell(plate,275,34,9,"#FFFBF1",1.3,"#B29FCE");
            ServeChoice(s.Food==Snack.Fish?Snack.Sherbet:Snack.Fish,298-plate,false,0);return;
        }
        Move(101,266); BerryPlate(s.Food==Snack.Berry?2:3);Pop();
        Move(197,264);Scale(.82);
        if(s.Food==Snack.Berry) Soup();
        else {
            Ell(0,15,40,10,"#32A66D41");
            Ell(0,12,40,11,"#FFFDF5",1.4,"#C7A98A");
            Ell(0,12,34,8,"#ECE5FC",2,"#AD98CB");
            if(s.FoodAge>3.7) {
                c.PushOpacity(Ramp(s.FoodAge,3.7,4.13));
                Bowl();Ell(0,-13,39,11,"#713426",1.25,"#F9D391");
                Ell(0,-11,28,6,"#A93619");
                Line(-31,-11,33,-21,"#E9AA61",3.8);
                Line(-29,-6,36,-15,"#F5B867",3.8);
                Pop();
            }
        }
        Pop(2);
    }
    void FoodArm(bool left,Point hand,double lift) {
        int sign=left?-1:1;
        Point start=new Point(148+sign*29,174+14*(1-lift));
        Point elbow=new Point(148+sign*(35+11*lift),201+20*(1-lift));
        Point mid=new Point(hand.X+sign*(2+28*lift),hand.Y+19*lift-19*(1-lift));
        Curve(start,elbow,mid,hand,shade,26);
        Curve(start,elbow,mid,hand,fur,22.7);
        Ell(start.X,start.Y-4,13.4,13.2,fur);
    }
    void Mitt(Point at,bool left) {
        Move(at.X,at.Y);Rotate(left?13:-13);
        Ell(0,0,12.4,11,fur,1.4,shade);
        Path("M-4 9 Q-6 5 -4 3 M3 10 Q1 6 3 4",null,1.35,shade);
        Pop(2);
    }
    void Sprinkles(double age,bool hearts) {
        for(int i=0;i<7;i++) {
            double u=(age-i*.16)/1.16;
            if(u<=0 || u>=1)continue;
            double x=i%2==0?89-32*u:208+31*u;
            double y=118-67*u+Math.Sin(8*u+i)*5;
            double size=(i<4?12:8)*Math.Sin(u*Math.PI);
            if(hearts) Love(x,y,size);
            else if(i%3==1)Star(x,y,size);
            else Ell(x,y,size*.46,size*.46,"#C5F879",1.2,"#529542");
        }
    }
    void SnackMouth() {
        double age=s.FoodAge;
        if(s.Spicy) {
            Ell(120,106,8,4,"#F18475");Ell(176,106,8,4,"#F18475");
            Ell(148,111,7.1,5.8,"#70413F",1.5,FaceInk);
            Box(143.5,110,9,10+Math.Sin(age*17),4.5,"#FF8988",1.2,"#AD5159");
            Line(148,111,148,114,"#CE626B",1.2);
        } else if(s.Food==Snack.Noodles && age>.73 && age<3.43) {
            Ell(148,110,4.9,3.7+1.2*Math.Sin(age*12),"#643F3B",1.5,FaceInk);
        } else if(Pantry.Beverage(s.Food) && age>.84 && age<3.6) {
            Ell(148,110,3.65,3,"#604745",1.45,FaceInk);
        } else if(!Pantry.Beverage(s.Food) && s.Food!=Snack.Noodles && age>1.03 && age<3.3) {
            Ell(148,110,3.1,2.4+1.2*Math.Sin(age*16),"#F6969C",1.5,FaceInk);
        } else Path("M144 108 Q147 111.5 148.5 111.2 Q150.2 111.1 153 107.4",null,2.35,FaceInk);
    }
    void SnackScene() {
        double a=s.FoodAge;
        bool can=Pantry.Beverage(s.Food),berry=!can && s.Food!=Snack.Noodles;
        double lift=Pulse(a,0,can?4.47:berry?3.9:4.1,.65);
        double sip=Pulse(a,.58,3.78,.46);
        double bite=Pulse(a,.57,1.59,.36)+Pulse(a,1.70,2.76,.38)+Pulse(a,2.8,3.64,.33);
        double tilt=can?(25+5*Math.Sin(6*a))*sip:berry?(13-26*bite):0;
        double cx=148-(can?10*sip:0);
        double biteHeight=47+7*Ramp(a,1.32,1.63)+17*Ramp(a,2.44,2.78);
        double cy=247-lift*((can?63:65)+s.HeadRise)-(can?38*sip:berry?biteHeight*bite:3*Math.Sin(a*6)*lift);
        double span=can?21:berry?23-5*Ramp(a,1.2,1.5)-6*Ramp(a,2.3,2.7):39;
        Point left=new Point(cx-span,cy+6),right=new Point(cx+span,cy+6);
        var rot=new RotateTransform(tilt,cx,cy);
        left=rot.Transform(left);right=rot.Transform(right);
        if(!berry && !can)right=new Point(187+17*lift,cy+6-52*lift+Math.Sin(a*8)*4);
        left=new Point(131,250)+(left-new Point(131,250))*lift;
        right=new Point(165,250)+(right-new Point(165,250))*lift;
        FoodArm(true,left,lift);FoodArm(false,right,lift);
        if(lift>.005) {
            Move(cx,cy);Rotate(tilt);Scale(.38+.62*lift);c.PushOpacity(lift);
            if(can)Beverage(s.Food);
            else if(berry) {
                double shrink=1-.15*Ramp(a,1.11,1.35)-.19*Ramp(a,2.25,2.51)-.66*Ramp(a,3.21,3.54);
                if(shrink>.01){Scale(s.Food==Snack.Sherbet?1:shrink);Product(s.Food,a<1.16?0:a<2.32?1:2);Pop();}
            } else Bowl();
            Pop(4);
        }
        if(!can && !berry && lift>.05) {
            c.PushOpacity(lift);
            double pull=Pulse(a,.43,3.49,.48);
            double endY=(cy-15)*(1-pull)+(111-s.HeadRise)*pull;
            for(int i=-1;i<=1;i++) {
                double wave=i*4+Math.Sin(a*13+i)*2.3;
                var top=new Point(148+i*2,endY);
                var b=new Point(147+wave*2,endY+14*pull);
                var d=new Point(148-wave*2,cy-32);
                var bottom=new Point(148+wave,cy-13);
                Curve(top,b,d,bottom,"#CC581B",3.6);Curve(top,b,d,bottom,"#FFB43C",2.1);
            }
            double tipY=cy-16-(cy-143)*pull+Math.Sin(a*8)*3;
            Line(144,tipY,211,right.Y-4,"#804B31",3.5);
            Line(146,tipY+4,216,right.Y+6,"#A76536",3.4);
            for(int i=0;i<2;i++) {
                double u=(a*1.2+i*.5)%1;
                c.PushOpacity(Math.Sin(u*Math.PI)*.85);
                Move(122+i*9,cy-28-u*26);
                Path("M0 0 Q-5 -4 0 -9 T0 -19",null,2.4,"#FFF9E6");Pop(2);
            }
            Pop();
        }
        Mitt(left,true);Mitt(right,false);
        if(berry) Sprinkles(a-2.14,true);
        if(can) Sprinkles(a-2.05,false);
        if(s.Spicy) {
            for(int i=0;i<4;i++) {
                double u=(a-3.45-.24*i)/1.15;
                if(u<=0 || u>=1)continue;
                Flame(i%2==0?86-u*33:210+u*34,115-u*54,Math.Sin(u*Math.PI)*.82);
            }
            double y=82+((a-3.45)*31)%21;
            Move(187,y);Path("M0 -8 Q-10 5 0 6 Q10 5 0 -8Z","#95DCFF",1.2,"#5689AA");Pop();
        }
    }
}
}
