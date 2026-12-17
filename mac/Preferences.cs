using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Cement;
sealed class Preferences:Window {
    readonly Pet pet;
    readonly TextBlock status=new(){FontSize=13,TextWrapping=TextWrapping.Wrap};
    readonly ComboBox modes=new(){ItemsSource=Pet.Modes,Width=205};
    readonly StackPanel setup=new(){Spacing=10},play=new(){Spacing=10},treats=new(){Spacing=10},fx=new(){Spacing=10};
    bool busy;
    public Preferences(Pet window) {
        pet=window;
        var p=pet.P;var s=pet.S;
        Title="水泥猫设置";Width=490;Height=590;MinWidth=430;MinHeight=420;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=Avalonia.Media.Brush.Parse("#FFFCF6");
        var border=new DockPanel();
        var head=new StackPanel{Background=Avalonia.Media.Brush.Parse("#F8DB83"),Spacing=6,Margin=new Thickness(0,0,0,6)};
        head.Children.Add(new TextBlock{Text="水泥猫打字",FontWeight=FontWeight.Bold,FontSize=24,Margin=new Thickness(24,16,0,0)});
        status.Margin=new Thickness(24,0,24,16);head.Children.Add(status);
        DockPanel.SetDock(head,Dock.Top);border.Children.Add(head);
        var tabs=new TabControl{Margin=new Thickness(18,0)};
        TabItem Page(string name,StackPanel panel)=>new(){Header=name,Content=new ScrollViewer{Content=panel,Padding=new Thickness(6,12,16,18)}};
        tabs.ItemsSource=new[]{Page("猫猫",setup),Page("模式",play),Page("投喂",treats),Page("特效",fx)};
        border.Children.Add(tabs);Content=border;
        void Row(StackPanel panel,string label,Control c){
            var row=new DockPanel{LastChildFill=true};c.HorizontalAlignment=HorizontalAlignment.Right;
            DockPanel.SetDock(c,Dock.Right);row.Children.Add(c);
            row.Children.Add(new TextBlock{Text=label,VerticalAlignment=VerticalAlignment.Center});panel.Children.Add(row);
        }
        void Check(StackPanel panel,string label,bool initial,Action<bool> set){
            var box=new CheckBox{Content=label,IsChecked=initial};
            box.IsCheckedChanged+=(_,_)=>{set(box.IsChecked==true);pet.SaveSoon();};
            panel.Children.Add(box);
        }
        void List(StackPanel panel,string label,string[] values,int value,Action<int> set){
            var box=new ComboBox{ItemsSource=values,SelectedIndex=value,Width=205};
            box.SelectionChanged+=(_,_)=>{if(box.SelectedIndex>=0){set(box.SelectedIndex);pet.SaveSoon();}};
            Row(panel,label,box);
        }
        void Slide(StackPanel panel,string label,int min,int max,int value,Action<int> set){
            var slide=new Slider{Minimum=min,Maximum=max,Value=value,TickFrequency=1,IsSnapToTickEnabled=true,Width=205};
            slide.ValueChanged+=(_,_)=>{set((int)slide.Value);pet.SaveSoon();};Row(panel,label,slide);
        }
        Button Btn(string text,Action act){
            var b=new Button{Content=text,CornerRadius=new CornerRadius(8),Padding=new Thickness(12,8)};
            b.Click+=(_,_)=>act();return b;
        }
        void Hint(StackPanel panel,string text)=>panel.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Foreground=Avalonia.Media.Brush.Parse("#706654"),FontSize=13});
        setup.Children.Add(Btn("允许键盘同步 · 打开输入监控",()=>{
            if(OperatingSystem.IsMacOS()){
                if(Mac.PawAccess(1)==0)Mac.PawOpenPrivacy();
                pet.Input.Allowed=Mac.PawAccess(0)!=0;RefreshStatus();
            }
        }));
        Hint(setup,"要跟随其他应用里的打字，请在 macOS「隐私与安全性 → 输入监控」中允许水泥猫，按系统提示重新打开。只使用按键位置，关闭键盘同步即可停用。");
        var name=new TextBox{Text=p.Names[p.Coat],MaxLength=12,Width=205};
        List(setup,"毛色",Prefs.Coats,p.Coat,i=>{s.ChangeCoat(i);name.Text=p.Names[i];});
        name.TextChanged+=(_,_)=>{if(!string.IsNullOrWhiteSpace(name.Text)){p.Names[p.Coat]=name.Text;pet.SaveSoon();}};
        Row(setup,"名字",name);
        Slide(setup,"猫咪大小",40,180,p.Size,v=>{p.Size=v;pet.Resize();});
        int[] nap={5,15,30,45,60,180,300,600},shift={1,5,10,15,30,60,120,240};
        List(setup,"空闲后打盹",nap.Select(v=>v+" 秒").ToArray(),Array.IndexOf(nap,p.Sleep),i=>p.Sleep=nap[i]);
        Check(setup,"空闲时歪头、抖耳朵和打哈欠",p.IdlePlay,v=>p.IdlePlay=v);
        Check(setup,"定时换班",p.Rotate,v=>{p.Rotate=v;s.Schedule();});
        Check(setup,"换班时两只猫碰头",p.Handover,v=>p.Handover=v);
        List(setup,"换班间隔",shift.Select(v=>v+" 分钟").ToArray(),Array.IndexOf(shift,p.ShiftMinutes),i=>{p.ShiftMinutes=shift[i];s.Schedule();});
        Check(setup,"保持置顶",p.AlwaysTop,v=>{p.AlwaysTop=v;pet.ApplyWindow();});
        Check(setup,"全屏时自动隐藏并暂停同步",p.HideFull,v=>p.HideFull=v);
        Check(setup,"鼠标穿透 · 可在菜单栏重新打开设置",p.Through,v=>{p.Through=v;pet.ApplyWindow();});
        setup.Children.Add(Btn("回到主屏右下角",pet.ResetPosition));
        modes.SelectedIndex=(int)s.Current;
        modes.SelectionChanged+=(_,_)=>{if(!busy && modes.SelectedIndex>=0)pet.Mode((Station)modes.SelectedIndex);};
        Row(play,"当前模式",modes);
        Hint(play,"打碟仅使用系统输出的实时音量，需 macOS 14.2 或更新版本和系统音频权限。切回打字即停止。");
        List(play,"游戏设备",new[]{"手柄","键盘和鼠标"},p.GamePad?0:1,v=>{p.GamePad=v==0;s.Reset();});
        List(play,"键盘配色",new[]{"奶油杏","薄荷绿","樱花粉","水晶紫","水晶紫 · 背光"},p.Theme,v=>p.Theme=v);
        List(play,"敲键方式",new[]{"智能换爪","左右交替","按键位分区"},p.PawStyle,v=>p.PawStyle=v);
        Check(play,"键盘同步",p.Keyboard,v=>{p.Keyboard=v;pet.Input.Reset();s.Reset();});
        Check(play,"鼠标同步",p.Mouse,v=>{p.Mouse=v;pet.Input.Reset();s.Reset();});
        Check(play,"隐私模式 · 隐藏键名与真实落点",p.Privacy,v=>{p.Privacy=v;s.Reset();});
        Check(play,"显示键名气泡",p.Bubbles,v=>p.Bubbles=v);
        Check(play,"显示键帽文字",p.Labels,v=>p.Labels=v);
        Check(play,"显示数字小键盘",p.NumberPad,v=>{p.NumberPad=v;s.Rebuild();});
        Check(play,"鼠标放左边",p.Mirror,v=>{p.Mirror=v;s.Rebuild();});
        Check(play,"敲键音效",p.Sound,v=>p.Sound=v);
        List(play,"音色",new[]{"清脆","轻弹","短音"},p.Tone,v=>p.Tone=v);
        Slide(play,"音量",0,100,p.Volume,v=>p.Volume=v);
        var food=new WrapPanel();
        foreach(var item in Pantry.Choices) {
            var b=Btn(Pantry.Names[(int)item],()=>s.Feed(item,DateTime.Now));b.Margin=new Thickness(3);food.Children.Add(b);
        }
        treats.Children.Add(food);treats.Children.Add(Btn("收起餐盘",s.EndSnack));
        Check(treats,"饭点提醒",p.MealPrompt,v=>p.MealPrompt=v);
        var times=Enumerable.Range(0,96).Select(i=>(i/4).ToString("00")+":"+((i%4)*15).ToString("00")).Append("关闭").ToArray();
        for(int j=0;j<3;j++) {
            int meal=j,time=p.MealTime(meal);
            List(treats,new[]{"早餐","午餐","晚餐"}[meal],times,time<0?96:time/15,i=>p.SetMeal(meal,i==96?-1:15*i));
        }
        List(treats,"自动喝饮料",new[]{"空闲时","每隔一小时","关闭"},p.DrinkRule,v=>{p.DrinkRule=v;s.RestartDrinkInterval();});
        List(treats,"饮料",Pantry.Drinks.Select(f=>Pantry.Names[(int)f]).Append("随机").ToArray(),p.FavoriteDrink,v=>p.FavoriteDrink=v);
        Check(treats,"吃完火鸡面喝一口解辣",p.CoolDown,v=>p.CoolDown=v);
        Check(fx,"敲键飘出小图案",p.KeyEffects,v=>p.KeyEffects=v);
        Hint(fx,"用竖线分隔文字和 emoji。点击下方按钮预览。");
        var items=new TextBox{Text=p.Items,MaxLength=300};
        items.TextChanged+=(_,_)=>{p.Items=items.Text;pet.SaveSoon();};fx.Children.Add(items);
        var tint=new TextBox{Text=p.Tint,MaxLength=7,Width=205};
        tint.TextChanged+=(_,_)=>{if(tint.Text?.Length==7 && tint.Text[0]=='#' && tint.Text.Skip(1).All(Uri.IsHexDigit)){p.Tint=tint.Text;pet.SaveSoon();}};
        Row(fx,"颜色 #RRGGBB",tint);
        Slide(fx,"图案大小",12,40,p.EffectSize,v=>p.EffectSize=v);
        Slide(fx,"出现频率",0,100,p.Chance,v=>p.Chance=v);
        List(fx,"快速连打",new[]{"三种轮换","爱心喷泉","烟花","彩带","关闭"},p.FastEffect,v=>p.FastEffect=v);
        fx.Children.Add(Btn("试试连打",()=>{s.Scatter(148,true);s.Burst(p.FastEffect);}));
        Check(fx,"当地时间 07:17 和 19:17 彩蛋",p.TimedSurprise,v=>p.TimedSurprise=v);
        RefreshStatus();
    }
    public void RefreshStatus(){
        busy=true;
        var s=pet.S;modes.SelectedIndex=(int)s.Current;
        string msg=s.Paused?"已暂停":s.DJ?(pet.AudioReady?"正在跟随系统音量":"系统音频不可用，请检查权限"):!pet.P.Keyboard?"键盘同步已关闭":pet.Input.Allowed?"键盘同步已授权":"尚未允许输入监控";
        status.Text=Pet.Modes[(int)s.Current]+"  ·  "+msg;
        busy=false;
    }
}
