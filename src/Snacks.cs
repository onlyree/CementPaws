using System;
using System.Windows;

namespace Cement {
public partial class Prefs {
    // Local minutes since midnight. A value of -1 disables that meal.
    public int Breakfast=480, Lunch=720, Dinner=1080, DrinkRule;
    public int FavoriteDrink;
    public bool MealPrompt=true, CoolDown=true;
    public int BreakfastDay, LunchDay, DinnerDay;
    public long LastDrinkUtc;
    public int MealTime(int i) {return i==0?Breakfast:i==1?Lunch:Dinner;}
    public void SetMeal(int i,int minute) {
        if(i==0){Breakfast=minute;BreakfastDay=0;}
        else if(i==1){Lunch=minute;LunchDay=0;}
        else {Dinner=minute;DinnerDay=0;}
    }
    public int MealDay(int i) {return i==0?BreakfastDay:i==1?LunchDay:DinnerDay;}
    public void MarkMeal(int i,int day) {
        if(i==0) BreakfastDay=day;else if(i==1) LunchDay=day;else DinnerDay=day;
    }
}
enum Snack { None, Berry, Noodles, Drink, Fish, Sherbet, Apple, Milk, Tea }
static class Pantry {
    public static readonly Snack[] Choices={Snack.Berry,Snack.Noodles,Snack.Fish,Snack.Sherbet,Snack.Apple,Snack.Milk,Snack.Tea,Snack.Drink};
    public static readonly string[] Names={"菜单","草莓","火鸡面","能量饮料","鲫鱼饼","彩虹雪葩","苹果汁","草莓牛奶","大麦茶"};
    public static readonly Snack[] Drinks={Snack.Drink,Snack.Apple,Snack.Milk,Snack.Tea};
    public static bool Beverage(Snack f){return Array.IndexOf(Drinks,f)>=0;}
}
partial class World {
    public Snack Food {get; private set;}
    public bool Eating {get{return Food!=Snack.None;}}
    public bool Choosing {get{return Time<menuUntil;}}
    public double FoodAge {get{return Time-foodStart;}}
    public double ChoiceAge {get{return Time-menuStart;}}
    public double FoodLength {get{return Food==Snack.Noodles?5.7:Food==Snack.Berry?4.45:4.6;}}
    public bool Spicy {get{return Food==Snack.Noodles && FoodAge>3.45 && FoodAge<5.48;}}
    public bool SnackBusy {get{return Eating || Choosing;}}
    public Action SaveSchedule;
    public Snack HoverFood;
    public int MenuPage;
    public Snack MenuLeft {get{return Pantry.Choices[MenuPage*2];}}
    public Snack MenuRight {get{return Pantry.Choices[MenuPage*2+1];}}
    public void NextMenu(int n) {MenuPage=(MenuPage+n+4)%4;HoverFood=Snack.None;menuUntil=Time+60;}
    Snack AutoDrink() {return Pantry.Drinks[P.FavoriteDrink>=0 && P.FavoriteDrink<4?P.FavoriteDrink:random.Next(4)];}
    public int Arrow(Point pt) {
        if(!Choosing || pt.Y<246 || pt.Y>303)return 0;
        return pt.X<47?-1:pt.X>252?1:0;
    }
    double menuStart=-90,menuUntil=-90,foodStart=-90,drinkFrom;
    bool autoSip;
    public static readonly Rect BerryZone=new Rect(48,230,99,72);
    public static readonly Rect NoodleZone=new Rect(151,221,100,81);
    public Snack Pick(Point scene) {
        if(!Choosing || ChoiceAge<.2)return Snack.None;
        if(BerryZone.Contains(scene)) return MenuLeft;
        if(NoodleZone.Contains(scene)) return MenuRight;
        return Snack.None;
    }
    public void EndSnack() {
        if(SnackBusy) Activity=Time;
        HoverFood=Food=Snack.None;menuUntil=-90;autoSip=false;
    }
    public void Offer() {
        EndSnack();Change=Pat=-20;
        MenuPage=0;menuStart=Activity=Time;menuUntil=Time+60;
    }
    public void Feed(Snack food,DateTime clock,bool automatic=false) {
        EndSnack();
        if(food==Snack.None)return;
        Change=Pat=-20;
        Activity=foodStart=Time;Food=food;autoSip=automatic;
        Grip=Lean=0;LastMouse=LastKey=-20;Buttons=0;
        Lights.Clear(); Pops.Clear();PadButton=0;
        if(Pantry.Beverage(food)) {
            P.LastDrinkUtc=clock.ToUniversalTime().Ticks;drinkFrom=Time;
            if(SaveSchedule!=null) SaveSchedule();
        } else if(P.MealPrompt) {
            MarkCurrentMeal(clock);
        }
    }
    public void RestartDrinkInterval(){drinkFrom=Time;}
    public void AdvanceSnack(DateTime clock) {
        if(Eating && FoodAge>=FoodLength) {
            bool follow=Food==Snack.Noodles && P.CoolDown;
            EndSnack();
            if(follow)Feed(AutoDrink(),clock);
        }
    }
    bool MarkCurrentMeal(DateTime local) {
        int minute=local.Hour*60+local.Minute;
        bool due=false;
        for(int i=0;i<3;i++) {
            int m=P.MealTime(i);
            if(m<0 || m>=1440 || (minute-m+1440)%1440>=30)continue;
            var date=minute<m?local.Date.AddDays(-1):local.Date;
            int day=date.Year*10000+date.Month*100+date.Day;
            if(P.MealDay(i)==day)continue;
            P.MarkMeal(i,day);
            due=true;
        }
        if(due && SaveSchedule!=null)SaveSchedule();
        return due;
    }
    // Local calendar days drive meal times. Use elapsed time for ordinary idle animation.
    public void CheckBreaks(DateTime local) {
        if(Paused || SnackBusy || Dragging || Over || Buttons!=0 || Time-Change<2.25 || Time-Switch<1)return;
        double idle=Time-Activity;
        if(P.MealPrompt && !P.Through && idle>=3 && MarkCurrentMeal(local)) {
            Offer();
            return;
        }
        if(P.DrinkRule==2 || idle<3)return;
        long elapsed=local.ToUniversalTime().Ticks-P.LastDrinkUtc;
        if(elapsed>=0 && elapsed<TimeSpan.TicksPerHour)return;
        if(P.DrinkRule==0) {
            if(idle<Math.Min(30,Math.Max(3,P.Sleep*.65)))return;
        } else if(Time-drinkFrom<3600)return;
        Feed(AutoDrink(),local,true);
    }
}
}
