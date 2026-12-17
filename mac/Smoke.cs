using System;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Media.Imaging;

namespace Cement;
static class Smoke {
    public static int Run(){
        if(OperatingSystem.IsMacOS()) {
            _=Mac.PawAccess(0);
            Mac.PawStopAudio();
        }
        if(MacInput.Scan.Length!=128 || MacInput.Scan[0]!=30 || MacInput.Scan[49]!=57 ||
            MacInput.Scan[13]!=17 || MacInput.Scan[123]!=0x14b)throw new Exception("Mac key map");
        var art=new Art();
        var w=new World(new Prefs{Theme=3,Labels=true});
        int n=0;
        void Draw(string name) {
            using var image=new RenderTargetBitmap(new PixelSize(456,441),new Avalonia.Vector(96,96));
            using(var dc=image.CreateDrawingContext()) {
                using var size=dc.PushTransform(Avalonia.Matrix.CreateScale(1.5,1.5));
                art.Draw(new System.Windows.Media.DrawingContext(dc),w);
            }
            image.Save(Path.Combine("smoke",name+".png"));n++;
        }
        Directory.CreateDirectory("smoke");
        w.Step(1,0,0);Draw("typing");
        for(int i=0;i<10;i++){w.Key(30+i,true);w.Step(w.Time+.08,0,0);w.Key(30+i,false);}
        if(w.Sparks.Count==0)throw new Exception("Typing effects");
        Draw("effects");
        w.Reset();w.P.Items="圆佑 | 💎";w.Scatter(148,true);w.Step(w.Time+.4,0,0);Draw("custom");
        foreach(var mode in Enum.GetValues<Station>()){
            w.Mode(mode);
            for(int i=0;i<45;i++)w.Step(w.Time+.04,0,.1);
            if(w.DJ)w.Audio(.5);
            Draw("mode"+mode);
        }
        w.Mode(Station.Typing);w.Offer();w.Step(w.Time+1,0,0);Draw("food");
        foreach(var f in Pantry.Choices){
            w.Feed(f,DateTime.Now);w.Step(w.Time+1.4,0,0);Draw("food"+f);
        }
        // The macOS menu must be usable without granting input or audio permission.
        var pet=new Pet(null);
        var options=new Preferences(pet);
        _=pet.Tray();
        options.Close();pet.Close();
        File.WriteAllText("smoke/passed.txt",n+" rendered scenes, key mapping and controls passed");
        Console.WriteLine(File.ReadAllText("smoke/passed.txt"));
        return 0;
    }
}
