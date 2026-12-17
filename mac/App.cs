using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Themes.Fluent;

namespace Cement;
sealed class PetApp:Application {
    static FileStream instance;
    internal static bool LaunchCheck;
    [STAThread] public static int Main(string[] args) {
        var builder=AppBuilder.Configure<PetApp>().UsePlatformDetect();
        if(args.Contains("--self-test")) {
            builder.SetupWithoutStarting();
            return Smoke.Run();
        }
        LaunchCheck=args.Contains("--launch-check");
        Directory.CreateDirectory(Prefs.Folder);
        try {instance=new FileStream(Path.Combine(Prefs.Folder,"desktop.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
        catch(IOException) {return 0;}
        using(instance)return builder.StartWithClassicDesktopLifetime(args);
    }
    public override void Initialize(){
        Styles.Add(new FluentTheme());
        RequestedThemeVariant=Avalonia.Styling.ThemeVariant.Light;
    }
    public override void OnFrameworkInitializationCompleted(){
        if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime life) {
            life.ShutdownMode=ShutdownMode.OnExplicitShutdown;
            var pet=new Pet(life);
            life.MainWindow=pet;
            using var file=typeof(PetApp).Assembly.GetManifestResourceStream("CementPaws.ico");
            var icon=new TrayIcon {Icon=new WindowIcon(file),ToolTipText="水泥猫打字",IsVisible=true,Menu=pet.Tray()};
            icon.Clicked+=(_,_)=>pet.Options();
            TrayIcon.SetIcons(this,new TrayIcons{icon});
            life.Exit+=(_,_)=>{pet.Stop();icon.Dispose();};
            pet.Show();
            if(LaunchCheck) {
                DispatcherTimer.RunOnce(()=>{pet.Mode(Station.Book);pet.Options();},TimeSpan.FromMilliseconds(600));
                DispatcherTimer.RunOnce(()=>{pet.Mode(Station.Peek);},TimeSpan.FromMilliseconds(1200));
                DispatcherTimer.RunOnce(()=>{pet.Mode(Station.Typing);life.Shutdown();},TimeSpan.FromSeconds(2));
            }
        }
        base.OnFrameworkInitializationCompleted();
    }
}
sealed class CanvasPet:Control {
    internal World State;
    internal readonly Art Art=new();
    public override void Render(DrawingContext dc) {
        if(Bounds.Width<=0 || Bounds.Height<=0)return;
        using var clip=dc.PushClip(new Rect(Bounds.Size));
        using var scale=dc.PushTransform(Avalonia.Matrix.CreateScale(Bounds.Width/Cement.Art.W,Bounds.Height/Cement.Art.H));
        Art.Draw(new System.Windows.Media.DrawingContext(dc),State);
    }
    public Point Logical(Point p)=>new(p.X*Cement.Art.W/Bounds.Width,p.Y*Cement.Art.H/Bounds.Height+25);
}
sealed class Pet:Window {
    public static readonly string[] Modes={"打字","跟音乐打碟","戴耳机打游戏","任务栏读书","任务栏探头"};
    public readonly Prefs P=PetApp.LaunchCheck?new Prefs():Prefs.Load();
    public readonly World S;
    public readonly MacInput Input=new();
    readonly CanvasPet scene=new();
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly DispatcherTimer timer=new();
    readonly IClassicDesktopStyleApplicationLifetime life;
    readonly bool mac=OperatingSystem.IsMacOS();
    Preferences settings;
    PixelPoint home,origin,down;
    bool pressed,offered,blocked,menuOpen,audio;
    Snack picked;
    double nextCheck,saveAt=double.PositiveInfinity;
    public bool AudioReady=>audio;
    public Pet(IClassicDesktopStyleApplicationLifetime desktop) {
        life=desktop;S=new World(P);
        Title="CementPaws • 水泥猫";ShowInTaskbar=false;ShowActivated=false;
        CanResize=false;SystemDecorations=SystemDecorations.None;
        TransparencyLevelHint=new[]{WindowTransparencyLevel.Transparent};
        Background=Brushes.Transparent;Topmost=P.AlwaysTop;
        scene.State=S;Content=scene;SetSize();
        S.SaveSchedule=SaveSoon;
        P.Names=P.Names.Select((name,i)=>string.IsNullOrWhiteSpace(name)?Prefs.Coats[i]:name).ToArray();
        S.Sound=_=>{if(mac)Mac.PawClick(P.Tone,P.Volume);};
        var menu=new ContextMenu();
        menu.Opening+=(_,_)=>{menuOpen=true;menu.ItemsSource=Items();};
        menu.Closed+=(_,_)=>menuOpen=false;
        scene.ContextMenu=menu;menu.ItemsSource=Items();
        scene.PointerEntered+=(_,_)=>S.Over=true;
        scene.PointerExited+=(_,_)=>{S.Over=false;S.HoverFood=Snack.None;};
        scene.PointerPressed+=Down;scene.PointerMoved+=MovePointer;scene.PointerReleased+=Up;
        scene.PointerCaptureLost+=(_,_)=>{pressed=S.Dragging=false;};
        scene.PointerWheelChanged+=(_,e)=>{
            if(S.Choosing)S.NextMenu(e.Delta.Y>0?-1:1);
            else if(e.KeyModifiers.HasFlag(KeyModifiers.Control)){P.Size=Math.Clamp(P.Size+Math.Sign(e.Delta.Y)*5,40,180);Resize();}
        };
        timer.Interval=TimeSpan.FromMilliseconds(16);timer.Tick+=Tick;
        Opened+=(_,_)=>{
            var work=Screens.Primary.WorkingArea;
            var slot=P.Spots.Find(x=>x.Displays=="desktop");
            home=slot==null?new PixelPoint(work.Right-(int)(Width*RenderScaling)-18,work.Bottom-(int)(Height*RenderScaling)-12):new PixelPoint(slot.X,slot.Y);
            Position=home;Clamp();home=Position;
            if(mac)Input.Allowed=Mac.PawAccess(0)!=0;
            ApplyWindow();timer.Start();
            if(mac && !PetApp.LaunchCheck && P.Keyboard && !Input.Allowed)Dispatcher.UIThread.Post(Options);
        };
        Closing+=(_,_)=>{timer.Stop();};
    }
    void SetSize(){Width=Math.Round(Art.W*P.Size/100);Height=Math.Round(Art.H*P.Size/100);}
    public void Resize(){SetSize();Dispatcher.UIThread.Post(()=>{Clamp();if(!S.Away)home=Position;SaveSoon();});}
    public void ApplyWindow() {
        Topmost=P.AlwaysTop;
        if(mac)Mac.PawOverlay(P.Through?1:0,P.AlwaysTop?1:0);
        SaveSoon();
    }
    void Clamp(){
        var a=(Screens.ScreenFromWindow(this)??Screens.Primary).WorkingArea;
        int w=(int)Math.Round(Width*RenderScaling),h=(int)Math.Round(Height*RenderScaling);
        Position=new PixelPoint(Math.Clamp(Position.X,a.X,Math.Max(a.X,a.Right-w)),
            Math.Clamp(Position.Y,a.Y,Math.Max(a.Y,a.Bottom-h)));
    }
    public void SaveSoon()=>saveAt=clock.Elapsed.TotalSeconds+.5;
    void SaveNow(){
        saveAt=double.PositiveInfinity;
        P.Spots.RemoveAll(x=>x.Displays=="desktop");
        P.Spots.Add(new Prefs.Spot{Displays="desktop",X=home.X,Y=home.Y});
        if(!PetApp.LaunchCheck)P.Save();
    }
    public void Stop(){timer.Stop();if(mac && audio)Mac.PawStopAudio();SaveNow();}
    void SetAudio(bool on){
        if(!mac)return;
        if(audio && !on){Mac.PawStopAudio();audio=false;}
        if(!audio && on)audio=Mac.PawStartAudio()!=0;
    }
    public void Mode(Station mode){
        if(!S.Away)home=Position;
        S.Mode(mode);S.Paused=false;Input.Reset();SetAudio(S.DJ && !blocked);
        if(!S.Away){Position=home;Clamp();}
        settings?.RefreshStatus();
    }
    public void Pause() {
        S.Paused=!S.Paused;S.Reset();Input.Reset();SetAudio(S.DJ && !S.Paused && !blocked);
        settings?.RefreshStatus();
    }
    public void ResetPosition(){
        Mode(Station.Typing);P.Through=false;ApplyWindow();
        var a=Screens.Primary.WorkingArea;
        home=Position=new PixelPoint(a.Right-(int)(Width*RenderScaling)-18,a.Bottom-(int)(Height*RenderScaling)-12);
        Clamp();SaveSoon();
    }
    void Tick(object sender,EventArgs args){
        double now=clock.Elapsed.TotalSeconds;
        if(now>=saveAt)SaveNow();
        if(now>=nextCheck){
            nextCheck=now+.65;
            if(mac){
                Input.Allowed=P.Keyboard && Mac.PawAccess(0)!=0;
                bool full=P.HideFull && Mac.PawFullscreen()!=0;
                if(blocked!=full) {
                    blocked=full;Opacity=full?0:1;
                    Mac.PawOverlay(full || P.Through?1:0,P.AlwaysTop?1:0);
                    Input.Reset();SetAudio(!full && S.DJ && !S.Paused);
                }
            }
            if(!blocked && !S.Paused) {
                S.CheckTime(DateTime.Now);
                if(!menuOpen && settings==null && !S.Party)S.CheckBreaks(DateTime.Now);
                if(P.Rotate && !S.SnackBusy && now>=S.NextChange){S.ChangeCoat((P.Coat+1)%Prefs.Coats.Length);SaveSoon();}
            }
            settings?.RefreshStatus();
        }
        if(blocked){timer.Interval=TimeSpan.FromMilliseconds(300);return;}
        if(S.Away && !S.Dragging && !pressed) {
            var a=(Screens.ScreenFromWindow(this)??Screens.Primary).WorkingArea;
            int y=a.Bottom-(int)Math.Round(Height*RenderScaling);
            if(Position.Y!=y)Position=new PixelPoint(Position.X,y);
        }
        Input.Poll(S,out double x,out double yLook);
        if(S.DJ && audio)S.Audio(Mac.PawPeak());
        S.Step(now,x,S.Reading?.65:yLook);S.AdvanceSnack(DateTime.Now);
        scene.InvalidateVisual();
        int delay=S.Active || (S.Listening && P.Keyboard && Input.Allowed)?16:S.Nap>.98?85:33;
        if(timer.Interval.TotalMilliseconds!=delay)timer.Interval=TimeSpan.FromMilliseconds(delay);
    }
    void Down(object sender,PointerPressedEventArgs e) {
        if(!e.GetCurrentPoint(scene).Properties.IsLeftButtonPressed)return;
        var pos=e.GetPosition(scene);var p=scene.Logical(pos);
        int arrow=S.Arrow(p);
        if(arrow!=0){S.NextMenu(arrow);return;}
        picked=S.Pick(p);offered=e.ClickCount==2 && picked==Snack.None && !S.Eating;
        if(offered)S.Offer();
        origin=Position;down=scene.PointToScreen(pos);pressed=true;e.Pointer.Capture(scene);
    }
    void MovePointer(object sender,PointerEventArgs e) {
        var pos=e.GetPosition(scene);
        if(!pressed){
            var p=scene.Logical(pos);S.HoverFood=S.Pick(p);
            var f=scene.Art.LocalFace(p);
            if(f.X>98 && f.X<198 && f.Y>37 && f.Y<80)S.Rub(f.X);
            return;
        }
        var current=scene.PointToScreen(pos);
        int dx=current.X-down.X,dy=current.Y-down.Y;
        if(!S.Dragging && Math.Abs(dx)+Math.Abs(dy)<5)return;
        S.Dragging=true;Position=new PixelPoint(origin.X+dx,origin.Y+dy);
    }
    void Up(object sender,PointerReleasedEventArgs e){
        if(!pressed)return;
        pressed=false;
        var p=scene.Logical(e.GetPosition(scene));
        if(S.Dragging){S.Dragging=false;Clamp();home=Position;SaveSoon();}
        else if(picked!=Snack.None && S.Pick(p)==picked)S.Feed(picked,DateTime.Now);
        else if(!offered && !S.Eating) {
            if(S.Choosing)S.EndSnack();else S.TapFace(scene.Art.LocalFace(p));
        }
        e.Pointer.Capture(null);
    }
    public void Options(){
        if(settings==null) {
            settings=new Preferences(this);
            settings.Closed+=(_,_)=>{settings=null;SaveSoon();};
            settings.Show();
        }
        settings.Activate();
    }
    MenuItem Entry(string label,Action action) {
        var item=new MenuItem{Header=label};item.Click+=(_,_)=>action();return item;
    }
    MenuItem[] Items(){
        return new[]{
            Entry("水泥猫设置…",Options),
            new MenuItem{Header="模式",ItemsSource=Modes.Select((name,i)=>Entry((S.Current==(Station)i?"✓  ":"")+name,()=>Mode((Station)i))).ToArray()},
            new MenuItem{Header="换一只猫",ItemsSource=P.Names.Select((name,i)=>Entry(name,()=>{S.ChangeCoat(i);SaveSoon();})).ToArray()},
            new MenuItem{Header="投喂",ItemsSource=Pantry.Choices.Select(f=>Entry(Pantry.Names[(int)f],()=>S.Feed(f,DateTime.Now))).ToArray()},
            Entry(S.Paused?"恢复同步":"暂停同步",Pause),
            Entry("回到主屏右下角",ResetPosition),Entry("退出水泥猫",()=>life.Shutdown())
        };
    }
    public NativeMenu Tray(){
        var menu=new NativeMenu();
        void Add(string label,Action act){var item=new NativeMenuItem(label);item.Click+=(_,_)=>act();menu.Items.Add(item);}
        Add("水泥猫设置…",Options);
        for(int i=0;i<Modes.Length;i++){int key=i;Add(Modes[i],()=>Mode((Station)key));}
        Add("暂停或恢复同步",Pause);Add("回到主屏右下角",ResetPosition);
        Add("退出水泥猫",()=>life.Shutdown());return menu;
    }
}
