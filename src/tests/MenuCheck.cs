using System;
using System.Reflection;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Interop;
using Forms=System.Windows.Forms;
namespace Cement {
static class MenuCheck {
    static void Verify(bool yes,string text) {if(!yes)throw new InvalidOperationException(text);}
    [STAThread] static void Main() {
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var w=new PetWindow(new Prefs());
        var h=new WindowInteropHelper(w).EnsureHandle();
        var flags=BindingFlags.NonPublic | BindingFlags.Instance;
        var menu=(Forms.ContextMenuStrip)typeof(PetWindow).GetField("menu",flags).GetValue(w);
        menu.Opening+=delegate(object sender,System.ComponentModel.CancelEventArgs e){e.Cancel=true;};
        var show=typeof(PetWindow).GetMethod("ShowMenu",flags);
        show.Invoke(w,null);
        Verify(menu.Items.Count==17,"right click menu");
        var coats=(Forms.ToolStripMenuItem)menu.Items[1];
        Verify(coats.DropDownItems.Count==Prefs.Coats.Length,"coats");
        coats.DropDownItems[4].PerformClick();
        Verify(w.P.Coat==4,"coat action");
        show.Invoke(w,null);
        Verify(menu.Items[0].Text.StartsWith(Prefs.Coats[4]),"caption");
        menu.Items.OfType<Forms.ToolStripMenuItem>().Single(v=>v.Text=="按键音效").PerformClick();
        w.Dispatcher.Invoke(DispatcherPriority.Background,new Action(delegate{}));
        Verify(w.P.Sound,"sound option");
        var food=menu.Items.OfType<Forms.ToolStripMenuItem>().Single(v=>v.Text=="投喂");
        food.DropDownItems[1].PerformClick();Verify(w.S.Food==Snack.Noodles,"noodle menu");
        food.DropDownItems[2].PerformClick();Verify(w.S.Food==Snack.Drink,"drink menu");
        var fun=menu.Items.OfType<Forms.ToolStripMenuItem>().Single(v=>v.Text=="桌面互动");
        Verify(fun.DropDownItems.Count==2 && fun.DropDownItems[0].Text=="任务栏读书" && fun.DropDownItems[1].Text=="任务栏探头","taskbar menu");
        var panel=new Settings(w);
        Verify(panel.Window.FindName("Avatar")!=null,"settings");
        Console.WriteLine("Context menu, refresh, coat switch and sounds toggle OK");
        app.Shutdown();
    }
}
}
