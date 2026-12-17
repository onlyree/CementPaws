using System;
using System.Windows;
using System.Windows.Media;
namespace Cement {
partial class Art {
    void Sit(double nap) {
        Tail(nap);
        const string torso="M118 105 C118 157 95 171 98 220 C99 233 106 245 110 247 C110 255 118 257 125 256 Q131 256 133 252 Q148 254 163 252 Q165 256 171 256 C178 257 186 255 186 247 C190 245 197 233 198 220 C201 171 178 157 178 105Z";
        Path(torso,fur);
        c.PushClip(Shape(torso));
        if(coat==3 || coat==9 || coat==10 || coat==7 || coat==4 || coat==5)
            Path("M115 136 Q147 158 181 136 Q143 244 115 136","#FFF9ED");
        if(coat==8 || coat==11)
            Path("M95 170 Q124 180 97 181 M93 188 Q127 201 91 201 M201 170 Q172 180 199 181 M203 188 Q169 201 205 201",shade);
        Pop();
        Path("M110 247 Q118 237 132 245 M186 247 Q178 237 164 245 M118 255 Q117 253 119 251 M124 256 Q123 253 125 252 M178 255 Q179 253 177 251 M172 256 Q173 253 171 252",null,1.05,shade);
    }
    void Book() {
        double u=World.Clamp((t-s.TurnPage)/.96,0,1);
        Point l=new Point(92,198),r=new Point(204,198-13*Math.Sin(Math.PI*u));
        FoodArm(true,l,.77);FoodArm(false,r,.77);
        Move(148,195+1.15*Math.Sin(t*2));
        Rotate(1.5*Math.Sin(2*t));
        Path("M0 -29 Q-26 -37 -62 -42 L-62 28 Q-31 32 0 43 Q29 32 62 28 L62 -42 Q27 -37 0 -29Z","#635097",2.5,"#473865");
        Path("M-59 -42 L-59 -49 Q-21 -51 0 -32 Q14 -49 58 -49 L58 -42 L0 -26Z","#FFF8D5",1.6,"#776382");
        Path("M-55 -45 Q-23 -45 0 -31 Q23 -45 54 -45",null,1.3,"#D6B99B");
        if(u>0 && u<1) {
            double x=54*Math.Cos(Math.PI*u);
            var paper=new StreamGeometry();
            using(var k=paper.Open()) {
                k.BeginFigure(new Point(0,-31),true,true);
                k.QuadraticBezierTo(new Point(x*.55,-58),new Point(x,-48-36*Math.Sin(Math.PI*u)),true,true);
                k.LineTo(new Point(x,-30),true,true);
            }
            c.DrawGeometry(B("#FFF9DC"),PenOf("#BFAB93",1.1),paper);
        }
        Path("M0 -29 L60 -41 L60 26 Q21 33 0 41 L-60 27 L-60 -41Z","#8065BF",1.6,"#58427D");
        Path("M7 -24 L54 -34 L54 21 L7 33Z M-7 -24 L-54 -34 L-54 21 L-7 33Z",null,1.7,"#DFC8F2");
        Line(0,-25,0,40,"#523B83",6);
        Ell(31,-6,11,11,"#FFE098");Ell(35,-10,10,10,"#8065BF");
        Star(42,-12,4);Star(18,4,3.2);
        Path("M-39 -1 L-39 -9 L-34 -6 Q-29 -9 -25 -6 L-20 -9 V-1 Q-19 7 -30 7 Q-40 6 -39 -1Z","#F7DAA3");
        Line(-42,15,-19,18,"#E7D4F4",2.3);
        Path("M-32 34 L-32 50 L-26 46 L-20 51 L-20 36Z","#FB96A1");
        Pop(2);
        Mitt(l,true);Mitt(r,false);
    }
    void Pastime() {
        if(s.Reading){Book();return;}
        if(s.Peeking)PeekPaws();
    }
}
}
