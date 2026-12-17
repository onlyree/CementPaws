using System;
using System.Windows;
using System.Windows.Media;
using System.Globalization;

namespace Cement {
partial class Art {
    void TinyIcon(string icon,string tint) {
        if(icon=="💜" || icon=="❤" || icon=="❤️") {
            Path("M0 11 C-23 -3 -9 -17 0 -8 C9 -17 23 -3 0 11Z",tint,1.8,"#FFFAFC");
            Path("M-8 -3 Q-8 -6 -5 -6",null,2,"#94FFFFFF");
        } else if(icon=="🐈‍⬛" || icon=="🐱") {
            Path("M-10 -3 L-10 -11 Q-8 -12 -4 -7 Q0 -8 4 -7 L10 -11 L10 -2 C17 13 -17 13 -10 -3Z","#30273E",1.35,White);
            Ell(-4,-.3,2.1,2.7,"#FFF3A9");Ell(4,-.3,2.1,2.7,"#FFF3A9");
            Ell(-4,-.3,.75,1.75,Ink);Ell(4,-.3,.75,1.75,Ink);
            Path("M-1 3 L0 4 L1 3",null,1.35,tint);
        } else if(icon=="🎮") {
            Path("M-12 4 L-10 -4 Q-9 -8 -5 -7 L5 -7 Q10 -8 11 -3 L13 6 Q12 12 5 5 L-4 5 Q-13 12 -12 4Z",tint,1.6,White);
            Line(-6,-3,-6,2,Ink,2);Line(-8.5,-.5,-3.5,-.5,Ink,2);
            Ell(7,-2,1.75,1.75,"#FFF3A5");Ell(4,1,1.75,1.75,"#FED3EC");
        } else if(icon=="👓") {
            Line(-4,0,4,0,"#39344F",2.4);
            for(int i=-1;i<=1;i+=2) {
                Ell(i*6.5,0,5.45,5.45,White,2.2,"#39344F");
                Line(i*6.5-2,0,i*6.5,-1.8,tint,1.6);
            }
        } else if(icon=="✦") Star(0,0,10);
        else {
            // The four built-in motifs are vector art. User strings are drawn with Windows font fallback.
            string key="fx|"+icon;
            FormattedText glyph;
            if(!labels.TryGetValue(key,out glyph)) {
                if(labels.Count>400)labels.Clear();
                glyph=new FormattedText(icon,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("Microsoft YaHei UI, Segoe UI Emoji, Segoe UI Symbol"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),22,Brushes.White,1);
                labels[key]=glyph;
            }
            Scale(Math.Min(1,103/Math.Max(1,glyph.Width)));
            var path=glyph.BuildGeometry(new Point(-glyph.Width*.5,-glyph.Height*.5));
            c.DrawGeometry(B(tint),PenOf("#FAFFFCFF",3),path);c.DrawGeometry(B(tint),null,path);
            Pop();
        }
    }
    void DrawFX() {
        foreach(var q in s.Sparks) {
            double age=t-q.Start,u=age/q.Life;
            if(u<0 || u>=1)continue;
            double fade=World.Clamp(Math.Min((1-u)*3.5,.4+u*9),0,1);
            double x=q.X+age*q.VX, y=q.Y+age*(q.VY+.5*q.G*age);
            if(q.Kind==0 && q.G<60) {
                x=World.Clamp(x+4*Math.Sin(age*6),12,W-12);
                if(q.Icon.Length>4)x=World.Clamp(x,54,W-54);
            }
            c.PushOpacity(fade);
            Move(x,y);
            if(q.Kind==1) {
                double d=.13*(1-u);
                Line(-d*q.VX,-d*(q.VY+age*q.G),0,0,q.Color,2.3);
                Ell(0,0,1.85,1.85,"#FFFFEC");
            } else if(q.Kind==2) {
                Rotate(q.Angle+age*284);
                Box(-q.Size*.5,-2,q.Size,1+3.2*Math.Abs(Math.Cos(8*age+q.Angle)),1,q.Color,.5,White);Pop();
            } else {
                Rotate(q.Angle+Math.Sin(u*5)*8);
                Scale(q.Size/24*Math.Min(1,.35+u*7));
                TinyIcon(q.Icon,q.Color);Pop(2);
            }
            Pop(2);
        }
        if(s.Party) {
            double a=t-s.EggStart;
            c.PushOpacity(Pulse(a,0,5.5,.32));
            Move(148,153+2*Math.Sin(a*4));
            Rotate(Math.Sin(a*3)*2);
            Box(-55,-14,110,28,14,"#53416C",2,"#FFF0FE");
            Text(s.EggHour==7?"07:17":"19:17",0,-1,19,White);
            for(int i=-1;i<=1;i+=2){Move(i*39,0);Scale(.62);TinyIcon("💜","#DE9BFC");Pop(2);}
            Pop(3);
        }
    }
}
}
