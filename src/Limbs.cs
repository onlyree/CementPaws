using System;
using System.Windows;
using System.Windows.Media;

namespace Cement {
partial class Art {
    void Toes(double radius) {
        for(int j=-1;j<=1;j+=2) {
            double x=j*radius*.31;
            Curve(new Point(x,radius*.96),new Point(x*.85,radius*.83),
                  new Point(x*.79,radius*.66),new Point(x,radius*.55),shade,1.15);
        }
    }
    // Solve the shoulder in pad coordinates so it stays put while the pad tilts.
    void GameGrip(double drop,bool showPaws) {
        double y=-22-s.Punch*2.5+Math.Sin(t*3)*.9+14*(1-drop)*(1-drop);
        const double scale=.91;
        Move(0,y);Scale(scale,148,252);Rotate(s.PadTilt,148,252);
        Controller();
        if(showPaws) {
            var pad=new TransformGroup();
            pad.Children.Add(new RotateTransform(s.PadTilt,148,252));
            pad.Children.Add(new ScaleTransform(scale,scale,148,252));
            pad.Children.Add(new TranslateTransform(0,y));
            OnPad(s.Left,-1,pad.Inverse);
            OnPad(s.Right,1,pad.Inverse);
        }
        Pop(3);
    }
    void OnPad(Paw paw,int side,GeneralTransform inverse) {
        Point a=inverse.Transform(new Point(148+side*41,157));
        Point b=inverse.Transform(new Point(148+side*19,171));
        Move(148,0);c.PushTransform(new ScaleTransform(side,1));
        a=new Point(side*(a.X-148),a.Y);b=new Point(side*(b.X-148),b.Y);
        double depth=World.Clamp((paw.Pos.Y-239)/13,0,1);
        Point tip=new Point(side*(paw.Pos.X-148)+2,paw.Pos.Y-8-3.5*depth+.7*paw.Hit);
        double r=13+.6*paw.Hit;
        double angle=Math.Atan2(Math.Min(-4,tip.X-68),Math.Max(12,tip.Y-218));
        Vector down=new Vector(Math.Sin(angle),Math.Cos(angle));
        Vector across=new Vector(down.Y,-down.X);
        Point l=tip+r*across,h=tip-r*across;
        double reach=(tip.Y-236)*.19;
        // One continuous contour curves around the top corner and onto the buttons.
        var arm=new StreamGeometry();
        using(var k=arm.Open()) {
            k.BeginFigure(a,true,false);
            k.BezierTo(a+new Vector(6,14),new Point(74,198),new Point(73,216),true,true);
            k.BezierTo(new Point(73,222+reach),l-down*10-across*3,l,true,true);
            k.BezierTo(l+down*r*1.37,h+down*r*1.37,h,true,true);
            k.BezierTo(h-down*6+across*1.6,new Point(47,219+1.8*reach),new Point(46,216),true,true);
            k.BezierTo(new Point(43,207),b+new Vector(1,13),b,true,true);
        }
        arm.Freeze();
        Ell(tip.X,tip.Y+5,r+1.2,11,"#40322A5B");
        c.DrawGeometry(B(fur),PenOf(shade,1.26),arm);
        Move(tip.X,tip.Y);Rotate(-angle*180/Math.PI);
        Toes(r);
        Pop(4);
    }
}
}
