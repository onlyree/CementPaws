using System;
using System.Windows;
using System.Windows.Media;

namespace Cement {
partial class Art {
    Matrix canvasToFace=Matrix.Identity;
    public Point LocalFace(Point spot) {return canvasToFace.Transform(spot);}
    void PositionFace(double x,double y,double angle) {
        // Invert the rendered pose, including the distance above the taskbar.
        canvasToFace=Matrix.Identity;
        canvasToFace.RotateAt(angle,148,115);
        canvasToFace.Translate(x,y+s.SceneY);
        canvasToFace.Invert();
        Move(x,y);Rotate(angle,148,115);
    }
    double Yawning {get{return s.IdleMove==Manner.Yawn?Pulse(t-s.MoveAt,.02,2.22,.58):0;}}
    Geometry HeadShape() {
        if(s.IdleMove!=Manner.Listen)return Shape(Head);
        double a=t-s.MoveAt;
        double flick=Pulse(a,.08,.54,.19)+.76*Pulse(a,.59,1.02,.18);
        if(flick==0)return Shape(Head);
        double l=s.Side<0?flick:0,r=s.Side>0?flick:0;
        var shape=new StreamGeometry();
        using(var k=shape.Open()) {
            k.BeginFigure(new Point(102.6,79.3),true,true);
            k.BezierTo(new Point(102-5*l,67),new Point(104.7-14*l,42.2+9*l),
                new Point(111.7-13*l,41.9+10*l),true,true);
            k.QuadraticBezierTo(new Point(117.3-5*l,41.3+11*l),new Point(131.6,58.6),true,true);
            k.QuadraticBezierTo(new Point(147.2,54.1),new Point(163.4,58.3),true,true);
            k.BezierTo(new Point(170.2,48.6+10*r),new Point(177.7+12*r,40.2+9*r),
                new Point(182.3+13*r,41.6+10*r),true,true);
            k.BezierTo(new Point(188+13*r,42.8+9*r),new Point(192.9+5*r,64.6),new Point(192.4,79.4),true,true);
            k.BezierTo(new Point(202.7,95.7),new Point(199.7,111.2),new Point(190.2,123.1),true,true);
            k.QuadraticBezierTo(new Point(150,154.5),new Point(105.7,123.3),true,true);
            k.QuadraticBezierTo(new Point(90.3,101.8),new Point(102.6,79.3),true,true);
        }
        shape.Freeze();return shape;
    }
    void YawnMouth() {
        Move(148,111);
        c.PushTransform(new ScaleTransform(.4+.6*Yawning,.23+.77*Yawning));
        Ell(0,0,6.3,7.5,"#694D55",1.5,FaceInk);
        Path("M-5 3 Q0 -1 5 3 C4 8 -4 8 -5 3Z","#FAA7B0");
        Pop(2);
    }
    void MannerPose(ref double x,ref double y,ref double roll,ref double blink) {
        double a=t-s.MoveAt,f=Pulse(a,0,2.3,.48);
        if(s.IdleMove==Manner.Tilt){
            roll+=s.Side*10*f;x+=s.Side*3*f;y+=2*f;
        } else if(s.IdleMove==Manner.Look) {
            double side=s.Side*(Pulse(a,0,1.14,.36)-Pulse(a,1.01,2.3,.42));
            x+=6*side;roll+=side*4;
        } else if(s.IdleMove==Manner.Listen)roll+=s.Side*3*f;
        else if(s.IdleMove==Manner.Yawn){
            blink=Math.Max(blink,Math.Min(1,Yawning*1.38));
            y+=4*f-10*Yawning;roll-=3*f;
        }
        if(s.GlassesMoving) {
            a=t-s.GlassesAt;
            roll+=s.Side*(3*Pulse(a,.14,.66,.17)-4*Pulse(a,.66,1,.12));
            y+=3*Pulse(a,.07,.76,.19)-2*Pulse(a,.76,1.09,.14);
        }
        if(s.Contentment>0){
            roll+=s.Contentment*Math.Sin(t*4.2)*4;
            y+=s.Contentment*(4+1.3*Math.Sin(t*5));
        }
        if(s.Peeking) {
            double look=Pulse(s.PeekTime,1.38,3.03,.56)-Pulse(s.PeekTime,3.2,5.59,.62);
            x+=look*4;roll+=look*6;
            y+=2*Math.Sin(s.PeekTime*4)*s.PeekUp;
        }
    }
    void PeekPaws() {
        for(int sign=-1;sign<=1;sign+=2) {
            double u=World.Smooth((s.PeekUp-(sign<0?.19:.36))/.57);
            if(u<=0)continue;
            Move(148+sign*36,335-29*u-s.SceneY);
            Rotate(6*sign);
            Path("M-14 1 C-14 -7 -9 -12 0 -12 C9 -12 14 -7 14 1 C14 9 8 11 0 11 C-8 11 -14 9 -14 1Z",fur,1.25,shade);
            Toes(11);
            Pop(2);
        }
    }
}
}
