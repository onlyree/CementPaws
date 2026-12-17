using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Linq;

namespace Cement {
partial class PetWindow {
    public void CheckMotion() {
        var b=Native.Bounds(Handle);
        if(b.Width<1 || b.Height<1)throw new Exception("No test surface");
        var area=System.Windows.Forms.Screen.FromRectangle(b).WorkingArea;
        Native.Place(Handle,area.Left+50,area.Top+50);
        var home=Native.Bounds(Handle);
        double t=0;
        foreach(var mode in new[]{Station.Book,Station.Peek}) {
            StartTrip();S.Mode(mode);
            int moved=0;
            for(int j=0;j<250;j++){
                t+=.07;AlignToTaskbar();S.Step(t,0,0);
                var at=Native.Bounds(Handle);
                if(at.Location!=home.Location)moved++;
                if(!area.Contains(at))throw new Exception("Outside work area "+mode+" "+at);
            }
            if(moved==0 || Native.Bounds(Handle).Bottom!=area.Bottom)
                throw new Exception("Motion "+mode);
            ReturnHome();S.Mode(Station.Typing);
            if(Native.Bounds(Handle).Location!=home.Location)throw new Exception("Home "+mode);
        }
        File.AppendAllText("preview/test.txt","; 2 desktop modes returned to their starting position");
    }
}
static class Checks {
    static void Expect(bool ok,string error){if(!ok)throw new Exception(error);}
    static void DrawWindow(Window window,string path) {
        window.Measure(new Size(508,742));window.Arrange(new Rect(0,0,508,742));window.UpdateLayout();
        var bitmap=new RenderTargetBitmap(508,742,96,96,PixelFormats.Pbgra32);
        bitmap.Render(window);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bitmap));
        using(var f=File.Create(path))enc.Save(f);
    }
    static void GameAndPawChecks() {
        foreach(bool mirror in new[]{true,false}) {
            var prefs=new Prefs{Mirror=mirror,Theme=4};
            var scene=new World(prefs);
            int[] row={30,31,32,33,30,30};
            for(int i=0;i<row.Length;i++) {
                double tm=1+i*.16;
                scene.Step(tm,0,0);scene.Key(row[i],true);
                Paw expected=((i%2==0)!=mirror)?scene.Left:scene.Right;
                scene.Step(tm+.08,0,0);
                Expect((expected.Pos-scene.Board.Keys[row[i]].Center).Length<.01,"smart ASDF repeat "+i);
                scene.Key(row[i],false);
            }
            scene.Step(3,0,0);scene.Key(36,true);
            Expect((mirror?scene.Left:scene.Right).Start==3,"J follows finger zone after pause");
            prefs.PawStyle=2;scene.Reset();
            for(int n=0;n<4;n++){
                scene.Step(3.5+n*.13,0,0);scene.Key(row[n],true);
                Expect((mirror?scene.Right:scene.Left).Start==scene.Time,"legacy zone");
            }
            prefs.PawStyle=1;scene.Reset();
            scene.Step(5,0,0);scene.Key(28,true);scene.Step(6,0,0);scene.Key(28,true);
            Expect(scene.Left.Start==5 && scene.Right.Start==6,"alternating return");
            scene.Mode(Station.Gaming);
            Expect(scene.Gaming && scene.Pad && !scene.DJ && scene.Listening,"game mode");
            scene.Step(6.2,0,0);scene.Key(17,true);scene.Move(3,4,1);scene.Step(6.28,0,0);
            Expect(scene.Left.Start==6.2 && scene.Right.Start==6.2 && scene.PadButton==4 && scene.StickY<-.4,"game directional and mouse");
            scene.Key(17,false);scene.Move(1,1,0,1);scene.Step(6.6,0,0);
            Expect(scene.Lights.Count==0 && scene.PadButton==0,"controller release");
            prefs.Privacy=true;scene.Reset();scene.Key(17,true);scene.Move(1,1,1);scene.Step(7,0,0);
            Expect(scene.StickY==0 && scene.PadButton==0 && scene.Lights.Count==0 && scene.Pops.Count==0,"game privacy");
            prefs.Privacy=false;prefs.GamePad=false;scene.Reset();
            scene.Step(7.5,0,0);scene.Move(7,2);scene.Key(17,true);scene.Step(7.6,0,0);
            Paw mouse=mirror?scene.Left:scene.Right; Paw typing=mirror?scene.Right:scene.Left;
            Expect((typing.Pos-scene.Board.Keys[17].Center).Length<.01 && Math.Abs(mouse.Pos.X-scene.MousePos.X)<22,"headset keyboard mouse");
            scene.Mode(Station.Music);
            Expect(!scene.Listening && !scene.Gaming && scene.DJ,"switch DJ");
            scene.Mode(Station.Typing);
            Expect(scene.Listening && !scene.Gaming && !scene.DJ && !scene.Pad,"switch typing");
        }
    }
    static void SnackChecks() {
        DateTime noon=new DateTime(2026,12,17,12,0,0,DateTimeKind.Local);
        var p=new Prefs{DrinkRule=2};
        var w=new World(p);
        w.Step(10,0,0);w.CheckBreaks(noon.AddMinutes(-1));
        Expect(!w.SnackBusy,"early lunch");
        w.Paused=true;w.CheckBreaks(noon);Expect(!w.SnackBusy,"pause");
        w.Paused=false;w.CheckBreaks(noon);
        Expect(w.Choosing && p.LunchDay==20261217,"lunch");
        w.Step(10.36,0,0);
        Expect(w.Pick(new Point(101,260))==Snack.Berry && w.Pick(new Point(197,267))==Snack.Noodles && w.Pick(new Point(147,91))==Snack.None,"food hit targets");
        w.Step(71,0,0);w.CheckBreaks(noon.AddMinutes(1));
        Expect(!w.SnackBusy,"menu timeout");
        var xml=new System.Xml.Serialization.XmlSerializer(typeof(Prefs));
        using(var stream=new MemoryStream()) {
            xml.Serialize(stream,p);stream.Position=0;
            w=new World((Prefs)xml.Deserialize(stream));
        }
        w.Step(8,0,0);w.CheckBreaks(noon.AddMinutes(12));
        Expect(!w.SnackBusy,"no second lunch after relaunch");
        w.CheckBreaks(noon.AddDays(1));Expect(w.Choosing,"new day");
        w.Feed(Snack.Berry,noon.AddDays(1));w.Step(13,0,0);w.AdvanceSnack(noon);
        Expect(!w.Eating,"berry done");
        w.Feed(Snack.Noodles,noon);w.Step(17,0,0);Expect(w.Spicy,"spicy reaction");
        w.Step(19,0,0);w.AdvanceSnack(noon);Expect(w.Food==Snack.Drink,"follow up drink");
        w.Step(24,0,0);w.AdvanceSnack(noon);Expect(!w.SnackBusy,"drink done");
        w.P.CoolDown=false;w.Feed(Snack.Noodles,noon);w.Step(31,0,0);w.AdvanceSnack(noon);
        Expect(!w.SnackBusy,"optional drink");
        w=new World(new Prefs{MealPrompt=false});
        w.Step(25,0,0);w.CheckBreaks(noon);Expect(!w.Eating,"idle threshold");
        w.Step(30,0,0);w.CheckBreaks(noon);Expect(w.Food==Snack.Drink,"idle sip");
        w.Key(17,true);Expect(!w.Eating && w.Lights.ContainsKey(17),"type interrupts auto drink");
        w.Step(92,0,0);w.CheckBreaks(noon.AddMinutes(1));Expect(!w.Eating,"hour limit");
        w.Step(3640,0,0);w.CheckBreaks(noon.AddHours(1));Expect(w.Eating,"hour limit reset");
        w=new World(new Prefs{DrinkRule=1,MealPrompt=false});
        w.Step(3599,0,0);w.CheckBreaks(noon);Expect(!w.Eating,"hourly early");
        w.Step(3600,0,0);w.CheckBreaks(noon);Expect(w.Eating,"hourly trigger");
        w=new World(new Prefs{DrinkRule=2,Dinner=23*60+45});
        w.Step(10,0,0);w.CheckBreaks(noon.AddHours(12).AddMinutes(3));
        Expect(w.Choosing && w.P.DinnerDay==20261217,"midnight rollover");
    }
    static void Additions() {
        var p=new Prefs{Theme=3};
        var w=new World(p);
        for(int j=0;j<7;j++) {w.Step(.14*j,0,0);w.Key(30+j,true);w.Key(30+j,false);}
        Expect(w.Sparks.Count>=30 && w.Right.Start>=0 && w.Left.Start>=0,"fast hearts");
        w.Step(4,0,0);Expect(w.Sparks.Count==0,"particle expiry");
        w.Burst(2);Expect(w.Sparks.Any(q=>q.Kind==1),"fireworks");
        w.Burst(3);Expect(w.Sparks.Any(q=>q.Kind==2),"confetti");
        w.ClearEffects();p.Items="水泥猫";p.Tint="#FF8899";p.EffectSize=35;
        w.Key(17,true);Expect(w.Sparks[0].Icon=="水泥猫" && w.Sparks[0].Size==35 && w.Sparks[0].Color==p.Tint,"custom glyph");
        p.Chance=0;w.Key(18,true);Expect(w.Sparks.Count==1,"chance");
        w.ClearEffects();w.Poke(113);Expect(w.Cheek==-1 && w.Sparks.Count==5,"cheek");
        DateTime local=new DateTime(2026,12,16,7,17,2);
        w.CheckTime(local.AddSeconds(-5));Expect(!w.Party,"before");
        w.CheckTime(local);Expect(w.Party && w.EggHour==7,"morning");
        w=new World(p);w.CheckTime(local.AddSeconds(12));Expect(!w.Party,"restart");
        w.CheckTime(local.AddHours(12));Expect(w.Party && w.EggHour==19,"evening");
        w.ClearEffects();w.CheckTime(local.AddDays(1));Expect(w.Party && w.EggHour==7,"next day");
        w.ClearEffects();p.TimedSurprise=false;w.CheckTime(local.AddDays(2));Expect(!w.Party,"disabled clock");
        p.TimedSurprise=true;
        var utc=new DateTime(2026,12,18,22,17,0,DateTimeKind.Utc);
        w.CheckTime(TimeZoneInfo.ConvertTimeFromUtc(utc,TimeZoneInfo.CreateCustomTimeZone("UTC+8",TimeSpan.FromHours(8),"east8","east8")));
        Expect(!w.Party,"06:17 local time");
        w.CheckTime(TimeZoneInfo.ConvertTimeFromUtc(utc,TimeZoneInfo.CreateCustomTimeZone("UTC+9",TimeSpan.FromHours(9),"east9","east9")));
        Expect(w.Party && w.EggHour==7,"07:17 local time");
        w.Offer();w.Step(1,0,0);
        for(int i=0;i<4;i++) {
            Expect(w.Pick(new Point(95,270))==Pantry.Choices[2*i] && w.Pick(new Point(200,267))==Pantry.Choices[2*i+1],"tray page");
            w.NextMenu(1);
        }
        Expect(w.MenuPage==0,"page wrap");
        foreach(var snack in Pantry.Choices){
            w.Feed(snack,local);Expect(w.Eating && w.Food==snack,"feed");w.EndSnack();
        }
        foreach(var mode in new[]{Station.Book,Station.Peek}) {
            w.Mode(mode);Expect(!w.Listening && w.Away,"outing");
            w.Mode(Station.Typing);Expect(w.Listening && !w.Away,"back");
        }
    }
    static void GestureChecks() {
        var w=new World(new Prefs{Sleep=15});
        w.Step(.1,0,0);
        w.TapFace(new Point(133,89));w.Step(.31,0,0);
        Expect(w.GlassesAngle<-10 && !w.Reacting,"left lens");
        w.Step(1.7,0,0);Expect(w.GlassesAngle==0,"glasses reset");
        w.TapFace(new Point(164,89));w.Step(1.96,0,0);
        Expect(w.GlassesAngle>10,"right lens");
        w.Step(3.4,0,0);w.TapFace(new Point(112,106));
        Expect(w.Reacting && w.Cheek<0,"cheek independent of lens");
        w.Step(5,0,0);
        for(int i=0;i<14;i++) {w.Rub(136+i%4*7);w.Step(w.Time+.075,0,0);}
        Expect(w.Contentment>.98 && w.Sparks.Count>0,"rub and hearts");
        w.Step(7.2,0,0);Expect(w.Contentment==0,"release");
        w.Reset();w.Step(7.3,0,0);w.Step(15.5,0,0);
        Expect(w.IdleMove!=Manner.Still && w.Lights.Count==0 && w.Sparks.Count==0,"idle gesture only");
        w.Key(30,true);w.Step(15.54,0,0);
        Expect(w.IdleMove==Manner.Still && w.Lights.ContainsKey(30),"interrupt by typing");
        w.Key(30,false);w.Step(28.1,0,0);
        Expect(w.IdleMove==Manner.Yawn,"yawn before sleeping");
        w.Move(5,3);w.Step(28.14,0,0);Expect(w.IdleMove==Manner.Still,"interrupt by mouse");
        w.P.IdlePlay=false;w.Step(41,0,0);Expect(w.IdleMove==Manner.Still,"idle switch");
        w.Mode(Station.Peek);
        Expect(w.PeekUp==0 && w.SceneY>250,"ear reveal");
        for(int i=0;i<40;i++)w.Step(w.Time+.04,0,0);
        Expect(w.PeekUp>.99 && w.SceneY<205,"peek at taskbar");
        w.Over=true;
        for(int i=0;i<100;i++)w.Step(w.Time+.09,0,0);
        Expect(w.PeekUp>.99,"stay up for a pat");
        var art=new Art();var visual=new DrawingVisual();
        foreach(var mode in new[]{Station.Peek,Station.Typing,Station.Book,Station.Gaming}) {
            w.Mode(mode);w.Step(w.Time+.08,0,0);
            using(var dc=visual.RenderOpen())art.Draw(dc,w);
            var spot=art.LocalFace(new Point(133,89+w.SceneY-w.HeadRise));
            w.TapFace(spot);
            Expect(w.GlassesMoving && w.Side<0,"face target "+mode);
        }
    }
    public static void Run() {
        GestureChecks();
        Additions();
        SnackChecks();
        GameAndPawChecks();
        Directory.CreateDirectory("preview");
        var p=new Prefs{Bubbles=true,NumberPad=true};
        var s=new World(p);
        Expect(s.Board.Keys.Count>=100,"Keyboard");
        foreach(var key in s.Board.Keys.Values) Expect(key.Box.Left>50 && key.Box.Right<285 && key.Box.Top>=258 && key.Box.Bottom<305,key.Name);
        s.Step(.1,0,0);
        Native.Dispatch(new Native.Packet{Type=1,Code=30},s);
        Expect(s.Pops.Count==1 && s.Pops[0].Label=="A","Input");
        s.Step(.17,0,0);
        Expect((s.Right.Pos-s.Board.Keys[30].Center).Length<.1,"Right paw");
        Native.Dispatch(new Native.Packet{Type=1,Code=30,KeyFlags=1},s);
        s.Step(.40,0,0);
        Expect(!s.Lights.ContainsKey(30),"Release");
        Native.Dispatch(new Native.Packet{Type=1,Code=75,KeyFlags=2},s);
        Expect(s.Lights.ContainsKey(0x14b),"Arrow");
        Native.Dispatch(new Native.Packet{Type=0,X=40,Y=-10,MouseFlags=1},s);
        s.Step(.51,0,0);s.Step(.61,0,0);
        Expect(s.Buttons==1 && s.MousePos.X>36 && s.Left.Pos.X<80,"Mouse");
        Native.Dispatch(new Native.Packet{Type=0,MouseFlags=2},s);
        Expect(s.Buttons==0,"Release mouse");
        p.Privacy=true;s.Reset();s.Key(30,true);
        Expect(s.Pops.Count==0 && s.Lights.Count==0,"Privacy");
        s.Paused=true;s.Reset();s.Key(30,true);s.Move(9,10,1);Expect(s.Left.Until<0 && s.Right.Until<0 && s.Buttons==0,"Pause");
        s.Paused=false;s.Mode(Station.Music);s.Audio(.75);Expect(s.Level>.7 && !s.Listening,"Music");
        s.Mode(Station.Typing);s.Step(49,0,0);s.Step(50,0,0);s.Step(51,0,0);Expect(s.Nap>.5,"Nap");
        s.Key(57,true);s.Step(51.1,0,0);Expect(s.Nap<.3,"Wake");
        using(var meter=new Meter()) {
            bool connected=meter.Connect();
            File.WriteAllText("preview/test.txt",s.Board.Keys.Count+" physical keys, glasses/petting/idle/taskbar tests OK, audio output available = "+connected+", level query = "+(meter.Peak()>=0));
        }
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var pet=new PetWindow(new Prefs());
        var handle=new System.Windows.Interop.WindowInteropHelper(pet).EnsureHandle();
        pet.CheckMotion();
        Expect(Native.Listen(handle,true,true),"Registration failed");
        Expect(Native.Listen(handle,false,false),"Unregister failed");
        var opt=new Settings(pet);
        opt.Window.ShowInTaskbar=false;opt.Window.ShowActivated=false;
        opt.Window.WindowStartupLocation=WindowStartupLocation.Manual;opt.Window.Left=-15000;
        opt.Window.Show();
        for(int i=0;i<5;i++) {
            ((RadioButton)opt.Window.FindName("Tab"+i)).IsChecked=true;
            DrawWindow(opt.Window,"preview/page"+i+".png");
        }
        ((RadioButton)opt.Window.FindName("Tab1")).IsChecked=true;
        pet.S.Mode(Station.Gaming);opt.Refresh();
        Expect(((ComboBox)opt.Window.FindName("Mode")).Items.Cast<string>().SequenceEqual(new[]{"打字","跟音乐打碟","戴耳机打游戏","任务栏读书","任务栏探头"}),"available modes");
        Expect(opt.Window.FindName("Meal2")!=null,"Meal times");
        DrawWindow(opt.Window,"preview/game-settings.png");
        Expect(((ComboBox)opt.Window.FindName("Mode")).SelectedIndex==2 && ((ComboBox)opt.Window.FindName("Theme")).Items.Count==5,"new options");
        pet.P.GamePad=false;opt.Refresh();
        DrawWindow(opt.Window,"preview/game-key-settings.png");
        opt.Window.Close();
        app.Shutdown();
    }
}
}
