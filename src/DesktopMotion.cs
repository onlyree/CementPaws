using System;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace Cement {
partial class PetWindow {
    Drawing.Point parked;
    Drawing.Rectangle travelArea;
    void StartTrip() {
        var b=Native.Bounds(Handle);
        if(!S.Away)parked=b.Location;
        travelArea=Forms.Screen.FromRectangle(b).WorkingArea;
    }
    void ReturnHome() {
        Native.Place(Handle,parked.X,parked.Y);ClampPosition();
    }
    void AlignToTaskbar() {
        if(!S.Away || S.Paused || S.SnackBusy || menu.Visible || moving || S.Dragging)return;
        var b=Native.Bounds(Handle);
        int x=Math.Max(travelArea.Left,Math.Min(b.Left,travelArea.Right-b.Width));
        int y=Math.Max(travelArea.Top,travelArea.Bottom-b.Height);
        if(x!=b.Left || y!=b.Top)Native.Place(Handle,x,y);
    }
}
}
