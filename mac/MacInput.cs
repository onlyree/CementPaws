using System;
using System.Runtime.InteropServices;

namespace Cement;
static class Mac {
    const string Lib="PawMac";
    [DllImport(Lib)] internal static extern int PawAccess(int request);
    [DllImport(Lib)] internal static extern void PawOpenPrivacy();
    [DllImport(Lib)] internal static extern void PawKeys([Out] byte[] keys);
    [DllImport(Lib)] internal static extern int PawMouse(out double x,out double y,out uint scroll);
    [DllImport(Lib)] internal static extern void PawOverlay(int through,int top);
    [DllImport(Lib)] internal static extern int PawFullscreen();
    [DllImport(Lib)] internal static extern void PawClick(int tone,int volume);
    [DllImport(Lib)] internal static extern int PawStartAudio();
    [DllImport(Lib)] internal static extern void PawStopAudio();
    [DllImport(Lib)] internal static extern float PawPeak();
}
sealed class MacInput {
    // Apple virtual key positions -> shared physical keyboard layout. No text conversion.
    internal static readonly int[] Scan = {
        30,31,32,33,35,34,44,45,46,47,86,48,16,17,18,19,
        21,20,2,3,4,5,7,6,13,10,8,12,9,11,27,24,
        22,26,23,25,28,38,36,40,37,39,43,51,53,49,50,52,
        15,57,41,14,0,1,0x15c,0x15b,42,58,56,29,54,0x138,0x11d,0,
        0,83,0,55,0,78,0,69,0,0,0,0x135,0x11c,0,74,0,
        0,13,82,79,80,81,75,76,77,71,0,72,73,0,0,0,
        63,64,65,61,66,67,0,87,0,0x137,0,70,0,68,0,88,
        0,0x145,0x152,0x147,0x149,0x153,62,0x14f,60,0x151,59,0x14b,0x14d,0x150,0x148,0
    };
    readonly byte[] before=new byte[128],down=new byte[128];
    bool keysInit,mouseInit;
    public bool Allowed;
    int buttons;
    uint scroll;
    double x,y;
    public void Reset(){keysInit=mouseInit=false;buttons=0;Array.Clear(before);}
    public void Poll(World state,out double lookX,out double lookY) {
        lookX=lookY=0;
        if(!OperatingSystem.IsMacOS() || !state.Listening){Reset();return;}
        if(state.P.Keyboard && Allowed) {
            Mac.PawKeys(down);
            if(keysInit) for(int i=0;i<Scan.Length;i++) {
                if(before[i]!=down[i] && Scan[i]!=0)state.Key(Scan[i],down[i]!=0);
            }
            state.Caps=down[57]!=0 && !state.P.Privacy;
            Array.Copy(down,before,128);keysInit=true;
        } else {keysInit=false;state.Caps=false;}
        if(!state.P.Mouse){mouseInit=false;return;}
        int next=Mac.PawMouse(out double nx,out double ny,out uint nscroll);
        if(mouseInit) {
            double dx=nx-x,dy=ny-y;
            state.Move(dx,dy,next&~buttons,buttons&~next,scroll==nscroll?0:1);
            if(!state.P.Privacy){
                lookX=World.Clamp(dx/24,-1,1);lookY=World.Clamp(dy/24,-1,1);
            }
        }
        x=nx;y=ny;buttons=next;scroll=nscroll;mouseInit=true;
    }
}
