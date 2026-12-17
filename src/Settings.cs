using System;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Input;

namespace Cement {
class Settings {
    public readonly Window Window;
    readonly PetWindow pet;
    readonly Prefs p;
    readonly World s;
    readonly Scene icon;
    bool busy;
    T Get<T>(string name) where T:class { return (T)Window.FindName(name); }
    void Check(string key,Func<bool> read,Action<bool> write) {
        var b=Get<CheckBox>(key);
        b.IsChecked=read();
        b.Click+=delegate {
            if(busy)return;
            write(b.IsChecked==true);
            pet.Sync();
        };
    }
    void List(string key,string[] names,int selected,Action<int> change) {
        var cb=Get<ComboBox>(key);
        cb.ItemsSource=names;
        cb.SelectedIndex=selected;
        cb.SelectionChanged+=delegate {
            if(busy || cb.SelectedIndex<0)return;
            change(cb.SelectedIndex);pet.SaveSoon();Refresh();
        };
    }
    void Slide(string key,int value,Action<int> change) {
        var slider=Get<Slider>(key);
        slider.Value=value;
        slider.ValueChanged+=delegate {
            if(busy)return;
            change((int)slider.Value);pet.SaveSoon();Refresh();
        };
    }
    public Settings(PetWindow window) {
        pet=window;p=pet.P;s=pet.S;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Settings.xaml"))
            Window=(Window)XamlReader.Load(stream);
        Window.Height=Math.Min(Window.Height,Math.Max(1,SystemParameters.WorkArea.Height-12));
        Window.Width=Math.Min(Window.Width,Math.Max(1,SystemParameters.WorkArea.Width-12));
        icon=new Scene{World=new World(p),Portrait=true};
        Get<Border>("Avatar").Child=icon;
        for(int i=0;i<5;i++) {
            int tab=i;
            Get<RadioButton>("Tab"+i).Checked+=delegate {
                for(int j=0;j<5;j++)Get<StackPanel>("Page"+j).Visibility=tab==j?Visibility.Visible:Visibility.Collapsed;
            };
        }
        foreach(Snack food in Pantry.Choices) {
            var choice=food;
            Get<Border>(food+"Icon").Child=new SnackIcon{Food=choice};
            Get<Button>("Feed"+food).Click+=delegate {pet.Serve(choice);};
        }
        List("FavoriteDrink",new[]{"能量饮料","苹果汁","草莓牛奶","大麦茶","随机挑选"},p.FavoriteDrink,i=>p.FavoriteDrink=i);
        List("DrinkRule",new[]{"空闲时","每隔一小时","关闭"},p.DrinkRule,i=>{p.DrinkRule=i;s.RestartDrinkInterval();});
        Check("Meals",()=>p.MealPrompt,v=>p.MealPrompt=v);
        Check("CoolDown",()=>p.CoolDown,v=>p.CoolDown=v);
        var slots=Enumerable.Range(0,96).Select(n=>string.Format("{0:00}:{1:00}",n/4,n%4*15)).ToList();
        slots.Add("不提醒");
        for(int k=0;k<3;k++) {
            int meal=k,time=p.MealTime(k);
            List("Meal"+meal,slots.ToArray(),time<0?96:time/15,i=>p.SetMeal(meal,i==96?-1:i*15));
        }
        int[] durations={5,15,30,45,60,180,300,600},shifts={1,5,10,15,30,60,120,240};
        List("Coat",Prefs.Coats,p.Coat,pet.Coat);
        List("Nap",durations.Select(v=>v<60?v+" 秒":v/60+" 分钟").ToArray(),Array.IndexOf(durations,p.Sleep),i=>p.Sleep=durations[i]);
        List("Shift",shifts.Select(v=>v+" 分钟").ToArray(),Array.IndexOf(shifts,p.ShiftMinutes),i=>{p.ShiftMinutes=shifts[i];s.Schedule();});
        List("Mode",PetWindow.Modes,(int)s.Current,i=>pet.Mode((Station)i));
        List("GameInput",new[]{"游戏手柄","键盘和鼠标"},p.GamePad?0:1,i=>{p.GamePad=i==0;pet.Sync();});
        List("Hands",new[]{"智能换爪","左右交替","按键位分区"},p.PawStyle,i=>{p.PawStyle=i; s.Reset();});
        List("Tone",new[]{"清脆","木质","玻璃"},p.Tone,i=>p.Tone=i);
        List("Theme",new[]{"奶油杏","薄荷绿","蜜桃粉","水晶紫","水晶紫 · 背光"},p.Theme,i=>p.Theme=i);
        Slide("Scale",p.Size,i=>{p.Size=i;pet.ResizePet();});
        Slide("Volume",p.Volume,i=>p.Volume=i);
        Check("IdlePlay",()=>p.IdlePlay,v=>p.IdlePlay=v);
        Check("Handover",()=>p.Handover,v=>p.Handover=v);
        Check("Rotate",()=>p.Rotate,v=>{p.Rotate=v;s.Schedule();});
        Check("Keys",()=>p.Keyboard,v=>p.Keyboard=v);
        Check("MouseSync",()=>p.Mouse,v=>p.Mouse=v);
        Check("Sound",()=>p.Sound,v=>p.Sound=v);
        Check("Bubbles",()=>p.Bubbles,v=>p.Bubbles=v);
        Check("Private",()=>p.Privacy,v=>p.Privacy=v);
        Check("Labels",()=>p.Labels,v=>p.Labels=v);
        Check("Pad",()=>p.NumberPad,v=>p.NumberPad=v);
        Check("Mirror",()=>p.Mirror,v=>p.Mirror=v);
        Check("Top",()=>p.AlwaysTop,v=>p.AlwaysTop=v);
        Check("HideFull",()=>p.HideFull,v=>p.HideFull=v);
        Check("Through",()=>p.Through,v=>p.Through=v);
        Check("Particles",()=>p.KeyEffects,v=>p.KeyEffects=v);
        Check("Anniversary",()=>p.TimedSurprise,v=>p.TimedSurprise=v);
        List("Burst",new[]{"三种轮换","爱心喷泉","烟花","彩带","关闭"},p.FastEffect,i=>p.FastEffect=i);
        Slide("Chance",p.Chance,i=>p.Chance=i);
        Slide("EffectSize",p.EffectSize,i=>p.EffectSize=i);
        var text=Get<TextBox>("Symbols");
        text.Text=p.Items;
        text.TextChanged+=delegate{
            p.Items=string.IsNullOrWhiteSpace(text.Text)?Prefs.ThemeItems:text.Text;
            pet.SaveSoon();
        };
        text.LostFocus+=delegate{if(string.IsNullOrWhiteSpace(text.Text))text.Text=p.Items;};
        Get<Button>("Defaults").Click+=delegate{
            text.Text=Prefs.ThemeItems;p.Tint="#9760DE";p.EffectSize=22;p.Chance=100;p.KeyEffects=true;p.FastEffect=0;
            Refresh();pet.SaveSoon();
        };
        Get<Button>("PickColor").Click+=delegate{
            using(var choice=new System.Windows.Forms.ColorDialog()) {
                choice.FullOpen=true;
                choice.Color=System.Drawing.ColorTranslator.FromHtml(p.Tint);
                if(choice.ShowDialog()==System.Windows.Forms.DialogResult.OK) {
                    p.Tint=string.Format("#{0:X2}{1:X2}{2:X2}",choice.Color.R,choice.Color.G,choice.Color.B);
                    Refresh();pet.SaveSoon();
                }
            }
        };
        Get<Button>("TryFx").Click+=delegate{
            for(int i=0;i<5;i++)s.Scatter(60+i*44,true);
            s.Burst(p.FastEffect);s.Activity=s.Time;
        };
        Get<Button>("TryTime").Click+=delegate{s.Surprise(DateTime.Now.Hour<12?7:19);};
        var name=Get<TextBox>("Nickname");
        name.LostKeyboardFocus+=delegate {
            string n=name.Text.Trim();
            p.Names[p.Coat]=n==""?Prefs.Coats[p.Coat]:n;
            pet.Sync();
        };
        name.KeyDown+=delegate(object o,KeyEventArgs e) {if(e.Key==Key.Enter)Get<Button>("Done").Focus();};
        Get<Button>("Listen").Click+=delegate {pet.Sounds.Play(p,31);};
        Get<Button>("Recenter").Click+=delegate {pet.Restore();pet.Home();};
        Get<Button>("Done").Click+=delegate {Window.Close();};
        Window.PreviewKeyDown+=delegate(object o,KeyEventArgs e) {if(e.Key==Key.Escape) Window.Close();};
        Refresh();
    }
    public void Refresh() {
        busy=true;
        Get<CheckBox>("Particles").IsChecked=p.KeyEffects;
        Get<ComboBox>("Burst").SelectedIndex=p.FastEffect;
        Get<Slider>("EffectSize").Value=p.EffectSize;
        Get<Slider>("Chance").Value=p.Chance;
        Get<TextBlock>("ChanceLabel").Text=p.Chance+"%";
        Get<TextBlock>("SizeLabel").Text=p.EffectSize.ToString();
        Get<TextBlock>("ColorName").Text=p.Tint;
        Get<System.Windows.Shapes.Ellipse>("Swatch").Fill=(System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(p.Tint);
        Get<TextBlock>("AwayHint").Visibility=s.Away?Visibility.Visible:Visibility.Collapsed;
        Get<TextBlock>("AwayHint").Text=(s.Reading?"猫猫坐在任务栏边读书。轻点书页可以翻页。":"猫猫会从屏幕下沿探头。鼠标放在它身上，它会留在上面。试试摸头或点眼镜。")+" 切回打字可回到原位。";
        Get<StackPanel>("MealTimes").IsEnabled=p.MealPrompt;
        Get<TextBlock>("MealHint").Text=p.Through?"鼠标穿透时不显示小餐盘，可在托盘右键投喂。":"双击点餐，滚轮或点箭头翻页，餐盘停留一分钟。";
        Get<TextBlock>("DrinkHint").Text=p.DrinkRule==0?"空闲约 "+Math.Ceiling(Math.Min(30,Math.Max(3,p.Sleep*.65)))+" 秒后喝一口，每小时最多一次。":p.DrinkRule==1?"每满一小时，等你停下键鼠后再喝。":"仍可以手动投喂，或单独开启吃辣后喝饮料。";
        Get<TextBlock>("Status").Text=p.Names[p.Coat]+"   /   "+(s.Paused?"暂停中":s.Current!=Station.Typing?PetWindow.Modes[(int)s.Current]:p.Privacy?"隐私模式":"陪你打字");
        Get<ComboBox>("Coat").SelectedIndex=p.Coat;
        Get<ComboBox>("Mode").SelectedIndex=(int)s.Current;
        Get<ComboBox>("GameInput").SelectedIndex=p.GamePad?0:1;
        Get<ComboBox>("Hands").SelectedIndex=p.PawStyle;
        Get<ComboBox>("Theme").SelectedIndex=p.Theme;
        Get<Grid>("GameRow").Visibility=s.Gaming?Visibility.Visible:Visibility.Collapsed;
        Get<TextBlock>("GameInfo").Visibility=s.Gaming?Visibility.Visible:Visibility.Collapsed;
        Get<TextBlock>("GameInfo").Text=s.Pad?"WASD 或方向键控制十字键，空格和鼠标点击控制彩键。":"边动鼠标边按键时，两只爪子各管一样。";
        Get<StackPanel>("PawPanel").Visibility=s.Pad?Visibility.Collapsed:Visibility.Visible;
        Get<TextBlock>("PawInfo").Text=p.Privacy?"隐私模式下，两只爪子轮流轻拍，不显示键位。":
            p.PawStyle==0?"首键按指法分区，连续敲字母和数字时轮流出爪。":
            p.PawStyle==1?"每按一次键就换一只爪子，包括重复按同一个键。":"各管半边键盘，靠近中线的按键由两只爪子轮流敲。";
        Get<Grid>("PawRow").IsEnabled=!p.Privacy && p.Keyboard;
        Get<CheckBox>("Bubbles").Visibility=s.Pad?Visibility.Collapsed:Visibility.Visible;
        icon.World.Mode(s.Current);
        Get<Slider>("Scale").Value=p.Size;
        Get<TextBlock>("ScaleValue").Text=p.Size+"%";
        Get<TextBlock>("VolumeValue").Text=p.Volume+"%";
        if(!Get<TextBox>("Nickname").IsKeyboardFocusWithin) Get<TextBox>("Nickname").Text=p.Names[p.Coat];
        Get<Grid>("ShiftRow").IsEnabled=p.Rotate;
        Get<CheckBox>("Through").IsChecked=p.Through;
        Get<CheckBox>("Private").IsChecked=p.Privacy;
        Get<CheckBox>("Sound").IsChecked=p.Sound;
        Get<CheckBox>("Bubbles").IsEnabled=!p.Privacy;
        Get<Grid>("VolumeRow").Visibility=p.Sound?Visibility.Visible:Visibility.Collapsed;
        Get<Grid>("Tones").Visibility=p.Sound?Visibility.Visible:Visibility.Collapsed;
        Get<StackPanel>("Typing").Visibility=s.DJ || s.Away?Visibility.Collapsed:Visibility.Visible;
        Get<TextBlock>("DJInfo").Visibility=s.DJ?Visibility.Visible:Visibility.Collapsed;
        icon.InvalidateVisual();
        busy=false;
    }
}
}
