using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace Cement {
class Scene:FrameworkElement {
    public World World;
    public bool Portrait;
    readonly Art art=new Art();
    public Point LocalFace(Point spot) {return art.LocalFace(spot);}
    protected override void OnRender(DrawingContext dc) {
        if(World==null || ActualWidth==0)return;
        if(Portrait) {
            dc.PushTransform(new ScaleTransform(ActualWidth/1280,ActualHeight/1280));
            art.DrawIcon(dc,World);
        } else {
            dc.PushTransform(new ScaleTransform(ActualWidth/Art.W,ActualHeight/Art.H));
            art.Draw(dc,World);
        }
        dc.Pop();
    }
}
partial class PetWindow:Window {
    public readonly Prefs P;
    public readonly World S;
    public readonly KeySounds Sounds=new KeySounds();
    readonly Scene scene;
    readonly Meter meter=new Meter();
    readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Render);
    readonly Stopwatch watch=Stopwatch.StartNew();
    readonly Forms.NotifyIcon tray=new Forms.NotifyIcon();
    readonly Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
    public IntPtr Handle;
    HwndSource source;
    Settings panel;
    bool hidden,full,registered,moving,quitting,loaded,workAreaChanged;
    bool IsOff {get{return hidden || full;}}
    double checkAt,nextTimeCheck,nextMealCheck,saveAt=double.PositiveInfinity,meterAt;
    string screens;
    Drawing.Point down;
    Snack pressedFood;
    bool openedChoices;
    Drawing.Rectangle origin;
    public PetWindow(Prefs prefs) {
        P=prefs; S=new World(P);
        S.Sound=k=>Sounds.Play(P,k);
        S.SaveSchedule=SaveSoon;
        Title="水泥猫打字";
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=Brushes.Transparent;
        ShowInTaskbar=false; ShowActivated=false;Focusable=false;
        Topmost=P.AlwaysTop;
        WindowStartupLocation=WindowStartupLocation.Manual;
        scene=new Scene{World=S,ClipToBounds=true};
        Content=scene; Cursor=Cursors.Hand;
        MeasureSize();
        SourceInitialized+=delegate {
            Handle=new WindowInteropHelper(this).Handle;
            source=HwndSource.FromHwnd(Handle);
            source.AddHook(Messages);
            Native.Style(Handle,P.Through);
        };
        Loaded+=delegate {
            if(loaded)return;
            loaded=true;
            SetupTray();
            screens=Displays();
            RestorePosition();
            Sync();
            timer.Tick+=Tick;
            timer.Interval=TimeSpan.FromMilliseconds(18);timer.Start();
        };
        MouseEnter+=delegate {S.Over=true;};
        MouseLeave+=delegate {S.Over=false;S.HoverFood=Snack.None;};
        MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
            int arrow=S.Arrow(ScenePoint(e));
            if(arrow!=0){S.NextMenu(arrow);e.Handled=true;Wake();return;}
            pressedFood=S.Pick(ScenePoint(e));
            openedChoices=e.ClickCount==2 && pressedFood==Snack.None && !S.Eating;
            if(openedChoices){S.Offer();Wake();}
            moving=true;origin=Native.Bounds(Handle);down=Forms.Cursor.Position;
            CaptureMouse();e.Handled=true;
        };
        MouseMove+=OnMove;
        MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e) {
            if(!moving)return;
            moving=false;
            if(S.Dragging){
                S.Dragging=false;
                if(S.Away){parked=Native.Bounds(Handle).Location;StartTrip();}
                ClampPosition();SaveSoon();
            }
            else if(pressedFood!=Snack.None && pressedFood==S.Pick(ScenePoint(e))) S.Feed(pressedFood,DateTime.Now);
            else if(!openedChoices && !S.Eating) {
                var spot=scene.LocalFace(ScenePoint(e));
                if(S.Choosing)S.EndSnack();
                else S.TapFace(spot);
            }
            ReleaseMouseCapture();Wake();
        };
        LostMouseCapture+=delegate {moving=false;S.Dragging=false;};
        MouseRightButtonUp+=delegate {ShowMenu();};
        MouseWheel+=delegate(object sender,MouseWheelEventArgs e) {
            if(S.Choosing && (Keyboard.Modifiers&ModifierKeys.Control)==0){S.NextMenu(-Math.Sign(e.Delta));e.Handled=true;Wake();return;}
            if((Keyboard.Modifiers&ModifierKeys.Control)!=0) {
                P.Size=(int)World.Clamp(P.Size+Math.Sign(e.Delta)*10,40,180);ResizePet();Refresh();e.Handled=true;
            }
        };
        Closed+=delegate {
            quitting=true;timer.Stop();Save();
            Native.Listen(Handle,false,false);
            meter.Dispose();Sounds.Dispose();tray.Visible=false;tray.Dispose();menu.Dispose();
            Application.Current.Shutdown();
        };
    }
    void Wake() { if(timer.Interval.TotalMilliseconds>17) timer.Interval=TimeSpan.FromMilliseconds(16); }
    IntPtr Messages(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled) {
        if(msg==0x001E || msg==0x001A) {TimeZoneInfo.ClearCachedData();nextTimeCheck=0;}
        if(msg==0x001A || msg==0x007E || msg==0x02E0)workAreaChanged=true;
        if(msg==Native.Input && registered && !IsOff && S.Listening) {
            Native.Read(lp,S);
            Wake();
        }
        if(msg==0x21) {handled=true;return (IntPtr)3;}
        return IntPtr.Zero;
    }
    Point ScenePoint(MouseEventArgs e) {
        Point pos=e.GetPosition(scene);
        return new Point(pos.X*Art.W/scene.ActualWidth,pos.Y*Art.H/scene.ActualHeight+25);
    }
    void OnMove(object sender,MouseEventArgs e) {
        var cur=Forms.Cursor.Position;
        if(!moving) {
            Point pos=ScenePoint(e);
            S.HoverFood=S.Pick(pos);
            if(S.SnackBusy)return;
            var face=scene.LocalFace(pos);
            if(face.X>98 && face.X<198 && face.Y>37 && face.Y<80) {
                S.Rub(face.X);Wake();
            }
            return;
        }
        int xoff=cur.X-down.X,yoff=cur.Y-down.Y;
        if(!S.Dragging && Math.Abs(xoff)+Math.Abs(yoff)<5)return;
        S.Dragging=true;Wake();
        Native.Place(Handle,origin.Left+xoff,origin.Top+yoff);
    }
    static string Displays() {
        return string.Join("|",Forms.Screen.AllScreens.Select(scr=>scr.DeviceName+scr.Bounds.ToString()).OrderBy(n=>n));
    }
    void MeasureSize() {
        Width=Math.Round(Art.W*P.Size/100.0);Height=Math.Round(Art.H*P.Size/100.0);
    }
    // WPF sizes are DIPs, while the system-aware window and Screen API use
    // device coordinates. Cap only the displayed size, never the saved zoom.
    internal static Size FitSize(int zoom,Drawing.Rectangle area,double dpiX,double dpiY) {
        double w=Math.Round(Art.W*zoom/100.0),h=Math.Round(Art.H*zoom/100.0);
        double fit=Math.Min(1,Math.Min(area.Width/(w*dpiX),area.Height/(h*dpiY)));
        return new Size(Math.Max(1,Math.Floor(w*fit)),Math.Max(1,Math.Floor(h*fit)));
    }
    internal static Drawing.Point FitPoint(Drawing.Rectangle b,Drawing.Rectangle area) {
        return new Drawing.Point(Math.Max(area.Left,Math.Min(b.Left,area.Right-b.Width)),
            Math.Max(area.Top,Math.Min(b.Top,area.Bottom-b.Height)));
    }
    void FitArea(Drawing.Rectangle area) {
        var m=source.CompositionTarget.TransformToDevice;
        var size=FitSize(P.Size,area,m.M11,m.M22);
        if(Width==size.Width && Height==size.Height)return;
        Width=size.Width;Height=size.Height;UpdateLayout();
    }
    public void ResizePet() {
        var b=Native.Bounds(Handle);
        FitArea(Forms.Screen.FromRectangle(b).WorkingArea);
        var m=source.CompositionTarget.TransformToDevice;
        int x=(int)(b.Left+(b.Width-Width*m.M11)/2),y=(int)(b.Bottom-Height*m.M22);
        Native.Place(Handle,x,y);ClampPosition();SaveSoon();
    }
    void ClampPosition() {
        var b=Native.Bounds(Handle);var area=Forms.Screen.FromRectangle(b).WorkingArea;
        FitArea(area);
        var point=FitPoint(Native.Bounds(Handle),area);
        Native.Place(Handle,point.X,point.Y);
    }
    void RestorePosition() {
        var saved=P.Spots.Find(spot=>spot.Displays==screens);
        if(saved==null) Home();
        else {Native.Place(Handle,saved.X,saved.Y);ClampPosition();}
    }
    public void Home() {
        if(S.Away)Mode(Station.Typing);
        var a=Forms.Screen.PrimaryScreen.WorkingArea;
        FitArea(a);
        var b=Native.Bounds(Handle);
        Native.Place(Handle,a.Right-b.Width-16,a.Bottom-b.Height-10);ClampPosition();SaveSoon();
    }
    public void SaveSoon() {saveAt=watch.Elapsed.TotalSeconds+.45;}
    void Save() {
        if(Handle==IntPtr.Zero)return;
        var b=Native.Bounds(Handle);
        if(b.Width>0 && b.Height>0 && !S.Dragging) {
            P.Spots.RemoveAll(spot=>spot.Displays==screens);
            P.Spots.Add(new Prefs.Spot{Displays=screens,X=S.Away?parked.X:b.Left,Y=S.Away?parked.Y:b.Top});
        }
        if(!P.Save() && !quitting) Notice("无法保存设置，请确认本地用户目录可写。");
        saveAt=double.PositiveInfinity;
    }
    void Tick(object sender,EventArgs e) {
        double now=watch.Elapsed.TotalSeconds;
        if(now>saveAt) Save();
        if(now>=checkAt) {
            checkAt=now+.65;
            string display=Displays();
            if(screens!=display){if(S.Away)Mode(Station.Typing);screens=display;RestorePosition();}
            if(workAreaChanged && !moving) {
                workAreaChanged=false;
                ClampPosition();
                if(S.Away)StartTrip();
                SaveSoon();
            }
            bool f=P.HideFull && Native.Full(Forms.Screen.FromHandle(Handle).Bounds,Handle);
            if(f!=full) {full=f;Sync();}
            if(!IsOff && S.Listening && P.Keyboard && !P.Privacy) S.Caps=Forms.Control.IsKeyLocked(Forms.Keys.CapsLock);
            if(!IsOff && !S.Paused && !S.SnackBusy && P.Rotate && now>=S.NextChange) Coat((P.Coat+1)%Prefs.Coats.Length);
        }
        if(IsOff){timer.Interval=TimeSpan.FromMilliseconds(350);return;}
        double lx=0,ly=0;
        if(S.Listening && P.Mouse && !P.Privacy) {
            var b=Native.Bounds(Handle);var cur=Forms.Cursor.Position;
            lx=World.Clamp((cur.X-b.Left-b.Width*.49)/600,-1,1);
            ly=World.Clamp((cur.Y-b.Top-b.Height*.23)/500,-1,1);
        }
        AlignToTaskbar();
        if(S.Away){lx=0;ly=S.Reading?.65:0;}
        S.Step(now,lx,ly);
        if(now>=nextTimeCheck){nextTimeCheck=now+.5;S.CheckTime(DateTime.Now);}
        if(S.Eating)S.AdvanceSnack(DateTime.Now);
        if(!S.Party && !S.SnackBusy && !menu.Visible && (panel==null || !panel.Window.IsActive) && now>=nextMealCheck) {
            nextMealCheck=now+.5;
            S.CheckBreaks(DateTime.Now);
        }
        if(S.DJ && !S.Paused) {
            if(now>=meterAt){meter.Connect();meterAt=now+8;}
            S.Audio(meter.Peak());
        }
        scene.InvalidateVisual();
        int delay=S.Active?16:S.DJ || S.Peeking?32:S.Nap>.99?100:54;
        if(timer.Interval.TotalMilliseconds!=delay) timer.Interval=TimeSpan.FromMilliseconds(delay);
    }
    public void Sync() {
        Native.Style(Handle,P.Through);Topmost=P.AlwaysTop;
        if(IsOff) Hide();else if(!IsVisible) Show();
        S.Rebuild();
        bool enabled=!IsOff && S.Listening;
        bool ok=Native.Listen(Handle,enabled && P.Keyboard,enabled && P.Mouse);
        registered=enabled && ok;
        if(!ok && enabled) {
            ErrorLog.Write("input-registration",null);
            Notice("键鼠同步启动失败，请在托盘中暂停后再恢复。");
        }
        if(!S.DJ || IsOff || S.Paused) meter.Dispose();
        else {
            meterAt=watch.Elapsed.TotalSeconds+8;
            if(!meter.Connect())Notice("当前没有可用的音频输出设备，稍后会自动重试。");
        }
        Wake();Refresh();SaveSoon();
    }
    public void Restore() {
        hidden=false;P.Through=false;full=false;S.Paused=false;Sync();ClampPosition();S.Touch();
    }
    public void Serve(Snack food) {
        if(hidden){hidden=false;Sync();}
        if(full) {Notice("请先退出全屏，或在桌面设置里关闭全屏自动隐藏。");return;}
        if(food==Snack.None) S.Offer(); else S.Feed(food,DateTime.Now);
        Wake();
    }
    public void Coat(int n) {S.ChangeCoat(n);Refresh();SaveSoon();Wake();}
    public static readonly string[] Modes={"打字","跟音乐打碟","戴耳机打游戏","任务栏读书","任务栏探头"};
    public void Mode(Station next){
        if(next==Station.Book || next==Station.Peek)StartTrip();
        else if(S.Away)ReturnHome();
        S.Mode(next);S.Paused=false;Sync();
    }
    void Refresh() {
        if(panel!=null)panel.Refresh();
        tray.Text="水泥猫打字 · "+P.Names[P.Coat]+(hidden?" · 已隐藏":S.Paused?" · 已暂停":S.Current!=Station.Typing?" · "+Modes[(int)S.Current]:P.Privacy?" · 隐私模式":" · 右键设置");
    }
    public void OpenSettings() {
        if(panel==null) {
            panel=new Settings(this);
            panel.Window.Closed+=delegate {panel=null;};
        }
        panel.Window.Show();panel.Window.WindowState=WindowState.Normal;panel.Window.Activate();
    }
    void Notice(string msg) {tray.ShowBalloonTip(3000,"水泥猫打字",msg,Forms.ToolTipIcon.Info);}
    void SetupTray() {
        tray.Icon=Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
        tray.Visible=true;
        menu.Font=new Drawing.Font("Microsoft YaHei UI",10);
        menu.ShowImageMargin=false;menu.ShowCheckMargin=true;
        menu.Closed+=delegate {S.Over=false;};
        tray.MouseClick+=delegate(object sender,Forms.MouseEventArgs e) {
            if(e.Button==Forms.MouseButtons.Right) ShowMenu();
            else if(e.Button==Forms.MouseButtons.Left) {if(hidden || P.Through)Restore();else OpenSettings();}
        };
    }
    Forms.ToolStripMenuItem Item(string title,Action work,bool flag=false) {
        var mi=new Forms.ToolStripMenuItem(title){Checked=flag,Padding=new Forms.Padding(3,5,8,5)};
        mi.Click+=delegate {Dispatcher.BeginInvoke(work);};
        menu.Items.Add(mi);return mi;
    }
    void ShowMenu() {
        if(menu.Visible)return;
        while(menu.Items.Count>0) {var item=menu.Items[0];menu.Items.RemoveAt(0);item.Dispose();}
        Item(P.Names[P.Coat]+" 的设置…",OpenSettings);
        var switchCat=Item("换班",delegate{});
        for(int j=0;j<Prefs.Coats.Length;j++) {
            int k=j;
            var it=new Forms.ToolStripMenuItem(P.Names[k]){Checked=P.Coat==k};
            it.Click+=delegate {Coat(k);};
            switchCat.DropDownItems.Add(it);
        }
        menu.Items.Add(new Forms.ToolStripSeparator());
        Item("打字",()=>Mode(Station.Typing),S.Current==Station.Typing);
        Item("跟音乐打碟",()=>Mode(Station.Music),S.DJ);
        Item("戴耳机打游戏",()=>Mode(Station.Gaming),S.Gaming);
        var fun=Item("桌面互动",delegate{});
        for(int i=(int)Station.Book;i<Modes.Length;i++) {
            Station station=(Station)i;
            var mi=new Forms.ToolStripMenuItem(Modes[i]){Checked=S.Current==station};
            mi.Click+=delegate{Mode(station);};fun.DropDownItems.Add(mi);
        }
        Item("按键音效",()=>{P.Sound=!P.Sound;Refresh();SaveSoon();},P.Sound);
        Item("隐私模式",()=>{P.Privacy=!P.Privacy;Sync();},P.Privacy);
        Item(S.Paused?"恢复同步":"暂停同步",()=>{S.Paused=!S.Paused;Sync();});
        menu.Items.Add(new Forms.ToolStripSeparator());
        var feed=Item("投喂",delegate{});
        feed.DropDownItems.Add("草莓",null,delegate {Serve(Snack.Berry);});
        feed.DropDownItems.Add("火鸡面",null,delegate {Serve(Snack.Noodles);});
        feed.DropDownItems.Add("爪痕能量饮料",null,delegate {Serve(Snack.Drink);});
        foreach(Snack food in new[]{Snack.Fish,Snack.Sherbet,Snack.Apple,Snack.Milk,Snack.Tea}) {
            Snack choice=food;
            feed.DropDownItems.Add(Pantry.Names[(int)choice],null,delegate{Serve(choice);});
        }
        if(!P.Through)feed.DropDownItems.Add("摆出小餐盘",null,delegate {Serve(Snack.None);});
        if(S.SnackBusy)feed.DropDownItems.Add("收起",null,delegate {S.EndSnack();});
        Item("鼠标穿透",()=>{P.Through=!P.Through;Sync();if(P.Through)Notice("单击任务栏通知区域的猫头，就能取消穿透。");},P.Through);
        Item(hidden?"显示猫猫":"隐藏猫猫",()=>{hidden=!hidden;Sync();});
        Item("回到主屏右下角",()=>{Restore();Home();});
        menu.Items.Add(new Forms.ToolStripSeparator());
        Item("退出水泥猫",Close);
        menu.Show(Forms.Cursor.Position);
    }
}
static class Program {
    [STAThread]
    static int Main(string[] args) {
        try {
            // Match the original WPF margin rounding at fractional desktop scaling.
            AppContext.SetSwitch("Switch.MS.Internal.DoNotApplyLayoutRoundingToMarginsAndBorderThickness",true);
            ErrorLog.Install();
            if(args.Length>0) {
                if(args[0]=="--icon") {Preview.Icon();return 0;}
                if(args[0]=="--snacks" || args[0]=="--stills") {Preview.SnackSamples(args[0]=="--snacks");return 0;}
                if(args[0]=="--poses" || args[0]=="--gestures"){Preview.Poses(args[0]=="--gestures");return 0;}
                if(args[0]=="--preview") {Preview.Samples(true);return 0;}
                if(args[0]=="--features" || args[0]=="--demo"){Preview.NewFeatures(args[0]=="--demo");return 0;}
                if(args[0]=="--test") {Checks.Run();return 0;}
            }
            using(var single=new DesktopInstance("")) {
                if(!single.First)return 0;
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                app.DispatcherUnhandledException+=delegate(object sender,DispatcherUnhandledExceptionEventArgs e) {
                    e.Handled=true;
                    ErrorLog.Fatal(e.Exception);
                    app.Shutdown(1);
                };
                var pet=new PetWindow(Prefs.Load());
                var wait=single.OnRestore(delegate {
                    if(!pet.Dispatcher.HasShutdownStarted)
                        pet.Dispatcher.BeginInvoke(new Action(pet.Restore));
                });
                try {return app.Run(pet);} finally {wait.Unregister(null);}
            }
        } catch(Exception ex) {
            if(args.Length>0)ErrorLog.Write("command",ex);
            else ErrorLog.Fatal(ex);
            return 1;
        }
    }
}
}
