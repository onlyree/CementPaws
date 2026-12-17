using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;

namespace Cement {
public partial class Prefs {
    public const string ThemeItems="🐈‍⬛ | 💜 | 🎮 | 👓";
    public bool KeyEffects=true, TimedSurprise=true;
    public int EffectSize=22, Chance=100, FastEffect=0;
    public string Items=ThemeItems, Tint="#9760DE";
    public int MorningDate,EveningDate;
    public void NormalizeEffects() {
        if(string.IsNullOrWhiteSpace(Items))Items=ThemeItems;
        if(Tint==null || Tint.Length!=7 || Tint[0]!='#' || !Tint.Skip(1).All(ch=>Uri.IsHexDigit(ch)))Tint="#9760DE";
        if(EffectSize<12 || EffectSize>40)EffectSize=22;
        if(Chance<0 || Chance>100)Chance=100;
        if(FastEffect<0 || FastEffect>4)FastEffect=0;
    }
}
class Speck {
    public double Start,Life,X,Y,VX,VY,G,Size,Angle;
    public string Icon,Color;
    public int Kind;
}
partial class World {
    public readonly List<Speck> Sparks=new List<Speck>();
    readonly Random random=new Random();
    int combo,series;
    double fastStart=-10,lastBurst=-10;
    string knownItems;
    string[] items;
    public double EggStart=-30,PokeAt=-20;
    public int EggHour,Cheek;
    public bool Party {get{return Time-EggStart<5.5;}}
    public bool Reacting {get{return Time-PokeAt<1.15;}}
    public bool Reading {get{return Current==Station.Book;}}
    public bool Peeking {get{return Current==Station.Peek;}}
    public bool Away {get{return Reading || Peeking;}}
    public double TurnPage=-20,PeekTime;
    double NextPage;
    public bool Traveling {get{return Away && !SnackBusy && Time-Change>=2.2;}}
    public double SceneY {get{return !Traveling?0:Reading?62:259-64*PeekUp;}}
    public double HeadRise {get{return Traveling && Reading?-7:Gaming && !SnackBusy?2:5;}}
    public void Poke(double x) {
        if(SnackBusy)return;
        Activity=PokeAt=Pat=Time;
        Cheek=x<148?-1:1;
        if(Reading) TurnPage=Time;
        for(int i=0;i<5;i++)AddSpeck(0,i%2==1?"💜":"✦",P.Tint,148+Cheek*40,103+SceneY-HeadRise,Cheek*(36+i*14),-45-i*26,55,11+i*1.7,i*.045,1);
    }
    public void ClearEffects() {
        Sparks.Clear();combo=0;PokeAt=-20;EggStart=-30;
    }
    public double Rand(double a,double b) {return a+(b-a)*random.NextDouble();}
    void AddSpeck(int kind,string icon,string color,double x,double y,double dx,double dy,double gravity,double size,double delay,double life) {
        if(Sparks.Count>=108)Sparks.RemoveAt(0);
        Sparks.Add(new Speck{Kind=kind,Icon=icon,Color=color,Start=Time+delay,Life=life,X=x,Y=y,VX=dx,VY=dy,G=gravity,Size=size,Angle=Rand(-20,20)});
    }
    public void Scatter(double x,bool demo=false) {
        if(!demo && (!P.KeyEffects || Pad || Away || DJ))return;
        if(knownItems!=P.Items || items==null) {
            knownItems=P.Items;
            items=(knownItems??"").Split('|',',','，','、','\n','\r').Select(v=>v.Trim()).Where(v=>v.Length>0).Take(36).ToArray();
            if(items.Length==0)items=Prefs.ThemeItems.Split('|').Select(v=>v.Trim()).ToArray();
        }
        if(demo || random.Next(100)<P.Chance) {
            double ox=Clamp(x+Rand(-14,14),33,271);
            AddSpeck(0,items[random.Next(items.Length)],P.Tint,ox,Rand(251,274),
                ox<75?Rand(-6,29):ox>224?Rand(-28,6):Rand(-34,34),Rand(-139,-99),36,P.EffectSize,0,1.13);
        }
        if(demo || P.FastEffect==4)return;
        if(Time-fastStart>1.1){fastStart=Time;combo=0;}
        if(++combo>=7 && Time-lastBurst>2.25){
            lastBurst=Time;combo=0;fastStart=Time;Burst(P.FastEffect);
        }
    }
    public void Burst(int mode) {
        if(mode==0)mode=(series++%3)+1;
        if(mode==4)return;
        var colors=new[]{P.Tint,"#EC91C1","#FFD268","#62DDCD","#AE99FF","#FFC2E4"};
        if(mode==1) {
            for(int i=0;i<23;i++) {
                int dir=i%2==0?-1:1;
                AddSpeck(0,"💜",i%3==1?"#F594C4":P.Tint,148+dir*Rand(15,50),264,dir*Rand(23,80),Rand(-339,-213),340,Rand(11,22),i*.027,1.47);
            }
        } else if(mode==2) {
            for(int k=0;k<3;k++) {
                double x=k==1?243:55+k*11,y=k==0?101:k==1?82:168;
                for(int j=0;j<17;j++) {
                    double a=j*Math.PI*2/17,r=Rand(53,85);
                    AddSpeck(1,"",colors[(j+k)%6],x,y,Math.Sin(a)*r,Math.Cos(a)*r,54,3.1,k*.26,.87);
                }
            }
        } else {
            for(int i=0;i<38;i++) {
                int dir=i%2==0?1:-1;
                AddSpeck(2,"",colors[i%6],148+dir*Rand(53,108),263,Rand(-87,87)-dir*15,Rand(-375,-248),376,Rand(5,9),i*.009,1.88);
            }
        }
    }
    public void Surprise(int hour) {
        EggHour=hour;Activity=EggStart=Time;Burst(2);Burst(1);
    }
    // Caller supplies the operating system's wall clock, so travelling does not require a fixed UTC offset.
    public void CheckTime(DateTime local) {
        if(!P.TimedSurprise || Paused || local.Minute!=17 || (local.Hour!=7 && local.Hour!=19))return;
        int day=local.Year*10000+local.Month*100+local.Day;
        if(local.Hour==7) {if(P.MorningDate==day)return;P.MorningDate=day;}
        else {if(P.EveningDate==day)return;P.EveningDate=day;}
        Surprise(local.Hour);
        if(SaveSchedule!=null)SaveSchedule();
    }
    public void StepExtras(double dt) {
        if(Sparks.Count>0)Sparks.RemoveAll(q=>Time-q.Start>=q.Life);
        UpdateGestures();
        if(Paused || SnackBusy)return;
        if(Away) {
            if(Peeking && !Dragging) {
                if(Over || Time-Pat<1.4 || GlassesMoving)PeekTime=Math.Min(2.2,PeekTime+dt*1.7);
                else PeekTime=(PeekTime+dt)%7.4;
            }
            if(Reading && Time>=NextPage) {TurnPage=Time;NextPage=Time+Rand(4,7);}
        }
    }
}
}
