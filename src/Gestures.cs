using System;
using System.Windows;

namespace Cement {
public partial class Prefs {
    public bool IdlePlay=true;
}
enum Manner { Still, Tilt, Listen, Look, Yawn }
partial class World {
    public Manner IdleMove;
    public double MoveAt=-30,GlassesAt=-30;
    public int Side=1;
    double lastRub=-30,rubbing,lastHeart=-30,nextIdle,previousActivity=-30;
    Manner previousMove;
    bool yawned;
    public static double Smooth(double value) {
        double f=Clamp(value,0,1);
        return f*f*(3-2*f);
    }
    public double PeekUp {get {
        return Smooth((PeekTime-.4)/.73)*(1-Smooth((PeekTime-5.97)/.68));
    }}
    public double Contentment {get {
        return Smooth((rubbing-.28)/.46)*(1-Smooth((Time-lastRub-.26)/.63));
    }}
    public bool GlassesMoving {get{return Time-GlassesAt<1.35 && !SnackBusy;}}
    public bool Expressive {get{return GlassesMoving || Contentment>0 || IdleMove!=Manner.Still;}}
    public double GlassesAngle {get {
        if(!GlassesMoving)return 0;
        double a=Time-GlassesAt;
        double flip=Smooth(a/.13)*(1-Smooth((a-.66)/.2));
        return Side*(17*flip-4*Math.Sin(Math.PI*Clamp((a-.86)/.24,0,1)));
    }}
    public void ResetGestures() {
        IdleMove=Manner.Still;GlassesAt=lastRub=lastHeart=-30;
        previousActivity=-30;rubbing=0;
    }
    public void TapFace(Point spot) {
        if(SnackBusy)return;
        double dx=Math.Abs(spot.X-148),dy=spot.Y-89.4;
        if(dx<=31 && dy*dy+Math.Pow(Math.Max(0,dx-15),2)<=15*15 && !Paused) {
            Side=spot.X<148?-1:1;
            Activity=GlassesAt=Time;Pat=PokeAt=lastRub=-30;rubbing=0;IdleMove=Manner.Still;
        } else if(dx<51 && spot.Y>80 && spot.Y<139)Poke(spot.X);
        else {
            Touch();
            if(Reading)TurnPage=Time;
        }
    }
    // Hovering without movement does not accumulate strokes.
    public void Rub(double x) {
        if(SnackBusy || Paused || Dragging)return;
        double gap=Time-lastRub;
        if(gap>.38){rubbing=0;Touch();}
        else rubbing+=Math.Min(gap,.14);
        Activity=lastRub=Time;
        if(GlassesMoving)return;
        Side=x<148?-1:1;
        if(rubbing>.7 && Time-lastHeart>.53) {
            lastHeart=Time;
            int sign=random.Next(2)==0?1:-1;
            AddSpeck(0,"💜",P.Tint,148+sign*46,89+SceneY-HeadRise,sign*23,-60,22,16,0,1.15);
        }
    }
    void UpdateGestures() {
        // Use the user's existing sleep interval. Never inject keys or reset the idle clock.
        double idle=Time-Activity;
        if(previousActivity!=Activity) {
            previousActivity=Activity;
            nextIdle=Activity+Rand(5,8);
            yawned=false;
            IdleMove=Manner.Still;
        }
        if(Paused || SnackBusy || !P.IdlePlay || Current!=Station.Typing || Party ||
           Over || Dragging || Time-Change<2.2 || idle>=P.Sleep || idle<1.7) {
            IdleMove=Manner.Still;return;
        }
        if(!yawned && idle>=P.Sleep-2.45) {
            yawned=true;BeginManner(Manner.Yawn);return;
        }
        if(IdleMove!=Manner.Still && Time-MoveAt>2.3)IdleMove=Manner.Still;
        if(Time<nextIdle || idle>P.Sleep-5.1 || IdleMove!=Manner.Still)return;
        Manner choice;
        do {choice=(Manner)random.Next(1,4);} while(choice==previousMove);
        BeginManner(choice);
        previousMove=choice;
    }
    public void BeginManner(Manner action) {
        IdleMove=action;MoveAt=Time;Side=random.Next(2)==0?-1:1;nextIdle=Time+Rand(8,14);
    }
}
}
