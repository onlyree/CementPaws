using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Cement {
static class PoseCheck {
    const int w=(int)Art.W,h=(int)Art.H;
    static readonly Art art=new Art();
    static int frames;
    static int Index(int x,int y){return x+w*y;}
    static void Check(World s) {
        var v=new DrawingVisual();
        using(var dc=v.RenderOpen())art.Draw(dc,s);
        var image=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);image.Render(v);
        var pixels=new int[w*h];image.CopyPixels(pixels,4*w,0);
        // Isolate the grey fur, excluding background and purple plastic.
        var fur=new bool[w*h];
        for(int i=0;i<pixels.Length;i++){
            int color=pixels[i],r=(color>>16)&255,g=(color>>8)&255,b=color&255;
            fur[i]=((uint)color>>24)>240 && r>133 && r<185 && Math.Abs(r-g)<5 && Math.Abs(r-b)<7;
        }
        int offset=(int)Math.Round(s.SceneY)-25;
        var connected=new bool[fur.Length];
        var queue=new Queue<int>();
        queue.Enqueue(Index(148,offset+(s.Pad?149:236)));
        int[] neighbors={1,-1,w,-w};
        while(queue.Count!=0) {
            int i=queue.Dequeue();
            if(i<0 || i>=fur.Length || connected[i])continue;
            // The bookmark crosses the left ankle when the book tilts.
            if(!fur[i] && !(s.Reading && ((uint)pixels[i]>>24)>240))continue;
            connected[i]=true;
            foreach(int j in neighbors)queue.Enqueue(i+j);
        }
        string key=s.Current+" frame "+frames;
        int bottom=0;
        foreach(int side in new[]{-1,1}) {
            int count=0,lo=s.Pad?200:246,hi=s.Pad?265:259;
            for(int y=offset+lo;y<Math.Min(h,offset+hi);y++)
                for(int dx=s.Pad?16:4;dx<(s.Pad?81:48);dx++){
                    int i=Index(148+side*dx,y);
                    if(!fur[i])continue;
                    if(!connected[i]) {
                        var save=new PngBitmapEncoder();save.Frames.Add(BitmapFrame.Create(image));
                        using(var file=System.IO.File.Create("preview/failure.png"))save.Save(file);
                        throw new Exception(key+" detached fur at "+i%w+","+y+" "+pixels[i].ToString("X"));
                    }
                    count++;bottom=Math.Max(bottom,y);
                }
            if(count<(s.Pad?125:80))throw new Exception(key+" insufficient paw area "+count);
        }
        if(s.Reading && bottom<h-3)
            throw new Exception(key+" floating above floor "+bottom);
        frames++;
    }
    [STAThread] static int Main() {
        try {
            foreach(var mode in new[]{Station.Book,Station.Gaming}) {
                var s=new World(new Prefs{Theme=3});s.Mode(mode);
                for(int j=0;j<96;j++) {
                    if(s.Pad) {
                        int[] left={17,30,31,32},right={16,18,57,33};
                        int k=j/12%4;
                        if(j%12==0){s.Key(left[k],true);s.Key(right[k],true);}
                        if(j%12==8){s.Key(left[k],false);s.Key(right[k],false);}
                        s.Move(6*Math.Sin(j*.22),2,j%16==11?1:0,j%16==12?1:0);
                    }
                    s.Step(.04*(j+1),j<48?.65:-.65,.15);Check(s);
                }
            }
            Console.WriteLine(frames+" frames passed, left/right limb continuity and floor contact");return 0;
        } catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
}
