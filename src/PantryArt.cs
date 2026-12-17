using System;
using System.Windows;
using System.Windows.Media;
namespace Cement {
partial class Art {
    void FishCake(int bite) {
        Rotate(-26);
        if(bite>0) {
            Geometry clip=new RectangleGeometry(new Rect(-50,-52,108,106));
            for(int i=0;i<3;i++)clip=new CombinedGeometry(GeometryCombineMode.Exclude,clip,
                new EllipseGeometry(new Point(37-9*(bite-1),-14+i*10),9+4*bite,8.5));
            c.PushClip(clip);
        }
        Path("M-23 -9 Q-40 -24 -40 -11 L-37 0 Q-43 18 -38 17 Q-30 17 -22 9 Q-12 24 7 19 Q28 20 36 3 Q38 -10 15 -17 L2 -25 Q-5 -26 -9 -16 Q-20 -15 -23 -9Z","#E59033",2,"#9D5529");
        Path("M-23 -8 Q-35 -16 -37 -12 L-34 0 L-36 12 L-22 6 Q-15 16 1 15 C43 17 43 -13 4 -15 Q-14 -17 -23 -8Z","#FFCA6C");
        Path("M14 -12 Q4 2 15 14 M-32 -6 L-25 -3 M-32 6 L-25 3 M-19 -1 Q-9 -12 -4 -3 T9 -3 M-16 6 Q-10 -2 -6 5 T8 5",null,2.3,"#D18335");
        Ell(22,-4,3,3,"#754027");Ell(23,-5,1,1,"#FFF6C4");
        Path("M28 4 Q32 6 35 2",null,2,"#A85E30");
        if(bite>0)Pop();Pop();
    }
    void IceCream(int bites) {
        Box(-24,-5,48,34,8,"#F17DB0",1.6,"#AF4276");
        Path("M-20 -1 L12 28 L24 24 L24 8 L10 -5Z","#A7DFEC");
        Box(-24,22,48,7,3.5,"#B85084");Box(-26,-6,52,9,4,"#FFF0DA",1.3,"#B4517C");
        Ell(0,13,9,9,"#FFFCF2");
        Path("M-4 13 Q0 20 4 13",null,1.7,"#75476A");
        Ell(-4,10,1.3,1.3,"#75476A");Ell(4,10,1.3,1.3,"#75476A");
        Move(0,3+bites*4);Scale(1-bites*.18);
        Ell(0,-14,25,19,"#FCA756",1.7,"#C57B59");
        Path("M-24 -7 Q-28 -24 -13 -28 C-4 -32 -9 -18 7 -19 Q24 -21 25 -7 Q22 -9 12 -3 Q2 0 -3 -6 Q-13 -14 -24 -7Z","#E96D9A");
        Path("M-23 -10 Q-15 -15 -18 -20 Q-22 -28 -10 -32 Q0 -36 11 -31 Q-4 -26 13 -18 Q19 -11 8 -6 C18 -21 -10 -10 -9 -22 Q-14 -8 -23 -10Z","#F9E4A0");
        Path("M-24 -7 Q-15 -12 -9 -8 Q1 -3 9 -6 Q16 -16 23 -10 Q29 1 21 1 L-22 1 Q-29 -1 -24 -7Z","#C9F3AE");
        Path("M-16 -24 Q-10 -31 -2 -30",null,2.3,"#FFF7DE");
        Pop(2);
    }
    void Beverage(Snack food) {
        if(food==Snack.Drink){Can();return;}
        if(food==Snack.Tea) {
            Box(-8,-40,16,10,2,"#526638");
            Box(-10,-34,20,7,3,"#E6CF93",1,"#97613D");
            Path("M-9 -29 Q-9 -24 -18 -19 Q-22 -15 -20 -7 L-20 27 Q-20 36 -13 36 L13 36 Q20 36 20 27 L20 -7 Q22 -15 18 -19 Q9 -24 9 -29Z","#B95F21",1.6,"#84411B");
            Path("M-15 -16 Q0 -20 15 -16 L18 -4 H-18Z","#DA8835");Box(-19,-11,38,35,3,"#FFE9B5");
            for(int j=-1;j<=1;j++) {
                Move(j*9,7);Rotate(j*15);Line(0,-9,0,11,"#B57129",1.5);
                for(int i=0;i<3;i++){Ell(-2,i*5-8,2,2.5,"#D39838");Ell(2,i*5-6,2,2.5,"#956025");}
                Pop(2);
            }
            Line(-16,-13,-16,27,"#6BFFFFFF",2.5);Line(-13,30,13,30,"#EFAC54",1.5);return;
        }
        bool pink=food==Snack.Milk;
        string main=pink?"#FB87AC":"#B8DD67",dark=pink?"#BD537F":"#5F8C41";
        Box(-17,-38,34,8,1.6,dark);
        Path("M-17 -32 H16 L22 -20 V34 H-22 V-20Z","#FFF9DE",1.6,dark);
        Path("M16 -32 L22 -20 L22 34 L12 34 V-20Z",dark);
        Path("M-16 -32 H16 L12 -20 H-22Z",main);
        Path("M-22 -5 Q-12 -15 0 -5 Q7 1 12 -3 V34 H-22Z",main);
        if(pink) {Move(-5,10);Scale(.42);Berry(0);Pop(2);}
        else {
            Ell(-10,10,9,11,"#E84D41");Ell(0,10,8,10,"#EC5842");
            Path("M-5 2 Q-5 -4 -9 -7",null,2.4,"#714328");Ell(0,-4,5,2.6,"#46793B");Ell(-13,7,2,3,"#FFCBB0");
        }
        Line(-16,27,6,27,"#FFF9EC",2.2);
    }
    void Product(Snack f,int stage=0) {
        if(f==Snack.Berry)Berry(stage);
        else if(f==Snack.Fish)FishCake(stage);
        else if(f==Snack.Sherbet)IceCream(stage);
        else if(f==Snack.Noodles)Bowl();
        else Beverage(f);
    }
    void ServeChoice(Snack f,double x,bool active,double bob) {
        Move(x,266+(active?-5+bob:0));Scale(active?1.1:1);
        if(f==Snack.Berry)BerryPlate();
        else if(f==Snack.Noodles) {Scale(.82);Soup();Pop();}
        else {
            Ell(0,13,30,7,"#38965827");
            if(f==Snack.Fish) {
                Ell(0,9,35,9,"#FAF4FF",1.3,"#BC9B81");
                Move(0,-2);Scale(.69);FishCake(0);Pop(2);
            } else {Move(0,-9);Scale(f==Snack.Sherbet?.78:.65);Product(f);Pop(2);}
        }
        Pop(2);
    }
}
}
