using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Xml.Serialization;
using Drawing=System.Drawing;
using Forms=System.Windows.Forms;

namespace Cement {
static class ReleaseCheck {
    static void Expect(bool ok,string issue) {
        if(!ok)throw new InvalidOperationException(issue);
    }
    static void Instance() {
        string id="-test-"+Guid.NewGuid().ToString("N");
        using(var signal=new ManualResetEvent(false))
        using(var instance=new DesktopInstance(id)) {
            Expect(instance.First,"first process");
            var wait=instance.OnRestore(()=>signal.Set());
            try {
                using(var child=Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,id) {
                    UseShellExecute=false,CreateNoWindow=true
                })) {
                    Expect(child.WaitForExit(10000) && child.ExitCode==0 && signal.WaitOne(3000),"process handoff");
                }
            } finally {wait.Unregister(null);}
        }
        using(var reopened=new DesktopInstance(id))Expect(reopened.First,"reopen");
    }
    static string Serialize(Prefs p) {
        using(var w=new StringWriter()) {new XmlSerializer(typeof(Prefs)).Serialize(w,p);return w.ToString();}
    }
    static void Privacy() {
        var p=new Prefs{Bubbles=true};
        var world=new World(p);
        var before=Serialize(p);
        world.Step(.1,0,0);
        Native.Dispatch(new Native.Packet{Type=1,Code=30},world);
        Native.Dispatch(new Native.Packet{Type=0,X=31,Y=2,MouseFlags=1},world);
        Expect(world.Pops.Count==1 && Serialize(p)==before,"transient input");
        var dir=Path.Combine(Environment.CurrentDirectory,"test-log");
        Directory.CreateDirectory(dir);
        string file=Path.Combine(dir,"error.log");
        File.WriteAllText(file,new string('0',256*1024));
        try {throw new IOException("DoNotPersistTestInput");}
        catch(Exception ex) {ErrorLog.Append(dir,"test-failure",ex);}
        var line=File.ReadAllText(file);
        Expect(File.Exists(file+".1") && line.Contains("IOException") && line.Contains("ReleaseCheck.Privacy")
            && !line.Contains("DoNotPersistTestInput") && !line.Contains(Environment.CurrentDirectory),"redacted rotation");
        ErrorLog.Append(file,"unwritable",null);
    }
    static void Geometry() {
        int n=0;
        foreach(var a in new[]{new Drawing.Rectangle(0,0,1024,728),new Drawing.Rectangle(-1920,-140,1920,1040),
            new Drawing.Rectangle(2560,0,3840,2080),new Drawing.Rectangle(0,-640,800,600)})
        foreach(var scale in new[]{1.0,1.25,1.5,2.0,2.5,3.0})
        foreach(int zoom in new[]{40,100,180}) {
            var size=PetWindow.FitSize(zoom,a,scale,scale);
            var b=new Drawing.Rectangle(-18000,18000,(int)Math.Ceiling(size.Width*scale),(int)Math.Ceiling(size.Height*scale));
            b.Location=PetWindow.FitPoint(b,a);
            Expect(a.Contains(b) && b.Left==a.Left && b.Bottom==a.Bottom,"clamp");
            n++;
        }
        Console.WriteLine(n+" simulated work area, scale and zoom cases passed");
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var pet=new PetWindow(new Prefs());
        var h=new WindowInteropHelper(pet).EnsureHandle();
        var matrix=HwndSource.FromHwnd(h).CompositionTarget.TransformToDevice;
        Console.WriteLine("WPF system scale "+matrix.M11+" x "+matrix.M22);
        foreach(var screen in Forms.Screen.AllScreens) {
            var a=screen.WorkingArea;
            Native.Place(h,a.Left+10,a.Top+10);
            foreach(int zoom in new[]{40,100,180,100}) {
                pet.P.Size=zoom; pet.ResizePet();
                Expect(a.Contains(Native.Bounds(h)),"range on "+a);
            }
            pet.CheckMotion();
            Console.WriteLine("Hidden HWND: "+screen.Bounds+" work area "+a+", resizing and taskbar modes OK");
        }
        app.Shutdown();
    }
    [STAThread] static int Main(string[] args) {
        try {
            if(args.Length>0) {
                if(!args[0].StartsWith("-test-"))return 2;
                using(var second=new DesktopInstance(args[0]))return second.First?1:0;
            }
            var exe=Assembly.ReflectionOnlyLoadFrom(Path.GetFullPath("水泥猫打字.exe"));
            Expect(exe.GetName().ProcessorArchitecture==ProcessorArchitecture.Amd64 && Marshal.SizeOf(typeof(Native.Packet))==48,"architecture");
            bool target=false;
            foreach(var attr in CustomAttributeData.GetCustomAttributes(exe))
                if(attr.AttributeType==typeof(TargetFrameworkAttribute) && (string)attr.ConstructorArguments[0].Value==".NETFramework,Version=v4.8")target=true;
            Expect(target,"target framework");
            Expect(Array.IndexOf(exe.GetManifestResourceNames(),"Settings.xaml")>=0,"settings");
            using(var icon=Drawing.Icon.ExtractAssociatedIcon(exe.Location))Expect(icon!=null,"icon");
            foreach(var r in exe.GetReferencedAssemblies())Console.WriteLine("Reference: "+r.Name+" "+r.Version);
            Instance();Privacy();Geometry();
            Console.WriteLine("x64 net48, resources, single instance, input isolation and log rotation passed");
            return 0;
        } catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
}
