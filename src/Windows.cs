using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Media;
namespace Cement {
static class Native {

    const int EXSTYLE=-20, NOACTIVATE=0x8000000, TOOLWINDOW=0x80, TRANSPARENT=0x20;
    public const int Input=0x00FF;
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int field);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd,int field,int value);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder text,int len);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,int flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect rect);
    [StructLayout(LayoutKind.Sequential)] struct Rect {public int L,T,R,B;}
    public static void Style(IntPtr h,bool through) {
        int style=GetWindowLong(h,EXSTYLE)|NOACTIVATE|TOOLWINDOW;
        SetWindowLong(h,EXSTYLE,through?style|TRANSPARENT:style&~TRANSPARENT);
    }
    public static void Place(IntPtr h,int x,int y) {SetWindowPos(h,IntPtr.Zero,x,y,0,0,0x15);}
    public static Rectangle Bounds(IntPtr h) {
        Rect r; GetWindowRect(h,out r);
        return Rectangle.FromLTRB(r.L,r.T,r.R,r.B);
    }
    public static bool Full(Rectangle screen,IntPtr self) {
        IntPtr h=GetForegroundWindow();
        if(h==IntPtr.Zero || h==self || h==GetShellWindow() || h==GetDesktopWindow() || IsIconic(h)) return false;
        var rect=Bounds(h);
        if(!rect.Contains(screen))return false;
        var cls=new System.Text.StringBuilder(128);
        GetClassName(h,cls,128);
        return cls.ToString()!="WorkerW" && cls.ToString()!="Progman";
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Device {public ushort Page,Usage; public uint Flags; public IntPtr Target;}
    // 64 位 RAWINPUTHEADER 后只取硬件键位、按下/松开和鼠标相对位移。
    [StructLayout(LayoutKind.Explicit,Size=48)]
    internal struct Packet {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(24)] public ushort Code;
        [FieldOffset(26)] public ushort KeyFlags;
        [FieldOffset(28)] public ushort MouseFlags;
        [FieldOffset(30)] public short Data;
        [FieldOffset(36)] public int X;
        [FieldOffset(40)] public int Y;
    }
    [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices([In] Device[] devices,uint count,uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr data,uint cmd,out Packet raw,ref uint size,uint header);
    static Device MakeDevice(ushort usage,bool enable,IntPtr h) {
        return new Device{Page=1,Usage=usage,Flags=enable?0x100u:1u,Target=enable?h:IntPtr.Zero};
    }
    public static bool Listen(IntPtr hwnd,bool keyboard,bool mouse) {
        return RegisterRawInputDevices(new Device[]{MakeDevice(6,keyboard,hwnd),MakeDevice(2,mouse,hwnd)},2,(uint)Marshal.SizeOf(typeof(Device)));
    }
    public static void Read(IntPtr lparam,World s) {
        Packet r;
        uint size=48;
        if(GetRawInputData(lparam,0x10000003,out r,ref size,24)==0xffffffff)return;
        Dispatch(r,s);
    }
    internal static void Dispatch(Packet r,World s) {
        if(r.Type==1) {
            if(r.Code==0 || r.Code==255 || (r.KeyFlags&2)!=0 && (r.Code==42 || r.Code==54))return;
            int scan=r.Code|((r.KeyFlags&2)!=0?256:0);
            if(scan==0x145)scan=69;
            if((r.KeyFlags&4)!=0)scan=0x145;
            s.Key(scan,(r.KeyFlags&1)==0);
        } else if(r.Type==0) {
            int press=0,release=0;
            for(int i=0;i<5;i++) {
                if((r.MouseFlags&(1<<(2*i)))!=0) press|=1<<i;
                if((r.MouseFlags&(2<<(2*i)))!=0) release|=1<<i;
            }
            bool absolute=(r.Code&1)!=0;
            s.Move(absolute?0:r.X,absolute?0:r.Y,press,release,(r.MouseFlags&0xC00)!=0?r.Data:0);
        }
    }
}

// 读取默认输出设备的瞬时峰值，程序不申请麦克风，也不取得音频样本。
sealed class Meter : IDisposable {
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator {}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevices {
        void Skip();
        void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
    }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice {
        void Activate(ref Guid id,uint ctx,IntPtr props,[MarshalAs(UnmanagedType.IUnknown)]out object output);
    }
    [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPeak {void GetPeakValue(out float value);}
    IPeak peak;
    public bool Connect() {
        Dispose();
        IDevices devices=null; IDevice device=null;
        try {
            devices=(IDevices)new Enumerator();
            devices.GetDefaultAudioEndpoint(0,1,out device);
            Guid iid=typeof(IPeak).GUID;
            object o; device.Activate(ref iid,23,IntPtr.Zero,out o);
            peak=(IPeak)o;
            return true;
        } catch (Exception e) {ErrorLog.Write("audio-connect",e);return false;}
        finally {
            if(device!=null) Marshal.ReleaseComObject(device);
            if(devices!=null) Marshal.ReleaseComObject(devices);
        }
    }
    public double Peak() {
        if(peak==null) return 0;
        try {float val; peak.GetPeakValue(out val); return val;}
        catch (Exception e) {ErrorLog.Write("audio-peak",e);Dispose(); return 0;}
    }
    public void Dispose() { if(peak!=null) Marshal.ReleaseComObject(peak); peak=null; }
}
class KeySounds : IDisposable {
    readonly SoundPlayer[] clips=new SoundPlayer[5];
    int tone=-1,vol=-1;
    public void Dispose() {for(int i=0;i<clips.Length;i++) if(clips[i]!=null){clips[i].Dispose();clips[i]=null;}}
    static MemoryStream Synth(int index,int style,int volume) {
        const int hz=22050;
        int count=index==4?1150:1970;
        var ms=new MemoryStream();
        var w=new BinaryWriter(ms);
        w.Write(0x46464952); w.Write(36+count*2);w.Write(0x45564157);w.Write(0x20746D66);w.Write(16);
        w.Write((short)1);w.Write((short)1);w.Write(hz);w.Write(2*hz);w.Write((short)2);w.Write((short)16);
        w.Write(0x61746164);w.Write(count*2);
        var rng=new Random(42+index);
        double freq=(index==4?1270:style==0?580:style==1?320:860)*(1+.038*index);
        for(int i=0;i<count;i++) {
            double u=(double)i/hz, angle=2*Math.PI*freq*u;
            double noise=rng.NextDouble()*2-1;
            double a=(Math.Sin(angle)*.39+Math.Sin(angle*2.78)*.15)*Math.Exp(-u*(style==2?52:102));
            double snap=(noise*.5+Math.Sin(angle*4)*.24)*Math.Exp(-u*(style==1?500:285));
            if(u>.022) a+=.21*(noise+Math.Sin(angle*.78))*Math.Exp(-(u-.022)*180);
            w.Write((short)(World.Clamp(a+snap,-1,1)*volume*240));
        }
        ms.Position=0;return ms;
    }
    public void Play(Prefs p,int scan) {
        if(p.Volume<=0) return;
        try {
            if(tone!=p.Tone || vol!=p.Volume) {Dispose();tone=p.Tone;vol=p.Volume;}
            int index=scan<0?4:scan%4;
            if(clips[index]==null) {clips[index]=new SoundPlayer(Synth(index,tone,vol));clips[index].Load();}
            clips[index].Play();
        } catch (InvalidOperationException) {}
    }
}
}
