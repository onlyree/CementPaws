using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName=".NET Framework 4.8")]
[assembly: AssemblyProduct("CementPaws")]
[assembly: AssemblyTitle("水泥猫打字")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace Cement {
// The original event also wakes a running v1.0 portable copy. The mutex lets
// the installer detect a live v1.1+ process without inspecting other apps.
sealed class DesktopInstance : IDisposable {
    readonly Mutex marker;
    readonly EventWaitHandle restore;
    public readonly bool First;
    public DesktopInstance(string suffix) {
        bool created;
        restore=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\CementPawsRestore-v1"+suffix,out created);
        First=created;
        if(First) marker=new Mutex(false,@"Local\CementPawsDesktop-v1"+suffix);
        else restore.Set();
    }
    public RegisteredWaitHandle OnRestore(Action action) {
        return ThreadPool.RegisterWaitForSingleObject(restore,(o,b)=>action(),null,-1,false);
    }
    public void Dispose() {
        restore.Dispose();
        if(marker!=null)marker.Dispose();
    }
}

static class ErrorLog {
    const int Limit=256*1024;
    static readonly object gate=new object();
    internal static readonly string DirectoryName=Path.Combine(Prefs.Folder,"logs");
    public static void Write(string area, Exception ex) {
        Append(DirectoryName,area,ex);
    }
    internal static void Append(string folder,string area, Exception ex) {
        // Never persist exception messages, arguments, paths or user input.
        // Only internal, constant event names are passed as "area".
        try {
            var assembly=typeof(ErrorLog).Assembly;
            string method="-";
            if(ex!=null) {
                var frames=new StackTrace(ex,false).GetFrames();
                if(frames!=null) foreach(var frame in frames) {
                    var m=frame.GetMethod();
                    if(m!=null && m.DeclaringType!=null && m.DeclaringType.Assembly==assembly) {
                        method=m.DeclaringType.Name+"."+m.Name;break;
                    }
                }
            }
            string line=DateTime.UtcNow.ToString("o")+" "+assembly.GetName().Version+" "+area+" "+
                (ex==null?"-":ex.GetType().Name+" 0x"+ex.HResult.ToString("X8"))+" "+method+Environment.NewLine;
            lock(gate) {
                Directory.CreateDirectory(folder);
                string path=Path.Combine(folder,"error.log");
                if(File.Exists(path) && new FileInfo(path).Length>=Limit) {
                    File.Delete(path+".1");File.Move(path,path+".1");
                }
                File.AppendAllText(path,line);
            }
        } catch { /* A full disk or a read-only profile must not recurse. */ }
    }
    public static void Install() {
        Prefs.Report=Write;
        AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e) {
            Write("process",e.ExceptionObject as Exception);
        };
        TaskScheduler.UnobservedTaskException+=delegate(object sender,UnobservedTaskExceptionEventArgs e) {
            Write("task",e.Exception);e.SetObserved();
        };
    }
    public static void Fatal(Exception ex) {
        Write("fatal",ex);
        MessageBox.Show("水泥猫遇到错误，请重新启动。可在 %LOCALAPPDATA%\\CementPaws\\logs 查看本地错误日志。",
            "水泥猫打字",MessageBoxButton.OK,MessageBoxImage.Error);
    }
}
}
