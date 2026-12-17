using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Cement {
static class Preview {
    static byte[] Png(Art art,World world,double scale,bool icon,bool backdrop) {
        double width=icon?1280:Art.W, height=icon?1280:Art.H;
        int w=(int)(width*scale),h=(int)(height*scale);
        var v=new DrawingVisual();
        using(var c=v.RenderOpen()) {
            c.PushTransform(new ScaleTransform(scale,scale));
            if(backdrop) c.DrawRectangle(new SolidColorBrush(Color.FromRgb(248,218,126)),null,new Rect(0,0,width,height));
            if(icon) art.DrawIcon(c,world); else art.Draw(c,world);
            c.Pop();
        }
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bmp.Render(v);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using(var stream=new MemoryStream()) {png.Save(stream);return stream.ToArray();}
    }
    public static void Icon() {
        var art=new Art(); var s=new World(new Prefs());
        using(var file=new BinaryWriter(File.Create("cat.ico"))) {
            int[] sizes={16,32,48,64,128,256};
            file.Write((ushort)0); file.Write((ushort)1); file.Write((ushort)sizes.Length);
            var data=new byte[sizes.Length][];
            int offset=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++) {
                int size=sizes[i]; data[i]=Png(art,s,size/1280.0,true,false);
                file.Write((byte)size);file.Write((byte)size);file.Write((ushort)0);
                file.Write((ushort)1);file.Write((ushort)32);
                file.Write(data[i].Length);file.Write(offset);offset+=data[i].Length;
            }
            foreach(var item in data) file.Write(item);
        }
    }
    public static void Samples(bool animation) {
        Directory.CreateDirectory("preview");
        var art=new Art();var s=new World(new Prefs{Bubbles=true});
        s.Step(.001,0,0);
        File.WriteAllBytes("preview/sitting.png",Png(art,s,1.5,false,true));
        s.Key(16,true); s.Step(.09,0,0);
        File.WriteAllBytes("preview/typing.png",Png(art,s,1.4,false,true));
        s.Reset();s.P.NumberPad=true;s.Rebuild();
        for(int i=0;i<24;i++) {s.Move(3,-2);s.Step(.2+i*.016,.6,.2);}
        s.Move(0,0,1);
        File.WriteAllBytes("preview/mouse.png",Png(art,s,1.4,false,true));
        s.Reset();s.Paused=true;
        for(int i=0;i<30;i++) s.Step(.6+i*.055,0,0);
        File.WriteAllBytes("preview/nap.png",Png(art,s,1,false,true));
        s.Paused=false; s.Mode(Station.Music);
        for(int i=0;i<30;i++) {s.Audio(.54);s.Step(2.3+i*.05,.2,0);}
        File.WriteAllBytes("preview/dj.png",Png(art,s,1,false,true));
        s=new World(new Prefs{Theme=3});
        s.Step(.12,0,0);
        File.WriteAllBytes("preview/crystal.png",Png(art,s,2,false,true));
        s.P.Theme=4;
        File.WriteAllBytes("preview/backlit.png",Png(art,s,2,false,true));
        s.Mode(Station.Gaming);
        for(int i=0;i<15;i++) s.Step(.2+i*.04,.14,0);
        File.WriteAllBytes("preview/game.png",Png(art,s,2,false,true));
        s.Key(30,true);s.Move(-9,6,1);s.Step(.85,-.5,.1);
        File.WriteAllBytes("preview/gameMove.png",Png(art,s,2,false,true));
        s.P.GamePad=false;s.Reset();
        for(int i=0;i<15;i++){s.Move(2,-1);s.Step(1+i*.04,-.2,0);}
        s.Key(17,true);s.Step(1.64,-.2,.14);
        File.WriteAllBytes("preview/gamekeys.png",Png(art,s,2,false,true));
        SnackSamples(false);
        if(!animation) return;
        Animate(false);
        Animate(true);
    }
    public static void SnackSamples(bool motion) {
        Directory.CreateDirectory("preview");
        var art=new Art();
        var pet=new World(new Prefs{Theme=3});
        pet.Offer();pet.Step(.4,0,0);
        File.WriteAllBytes("preview/meal.png",Png(art,pet,2,false,true));
        foreach(Snack food in new[]{Snack.Berry,Snack.Noodles,Snack.Drink}) {
            pet.Feed(food,DateTime.Now);
            double start=pet.Time;
            foreach(double age in new[]{.64,1.22,1.7,2.6,3.84,4.3}) {
                pet.Step(start+age,0,0);
                File.WriteAllBytes("preview/"+food+(int)Math.Round(age*100)+".png",Png(art,pet,1.6,false,true));
            }
        }
        if(motion)Animate(false,true);
    }
    public static void NewFeatures(bool gif) {
        Directory.CreateDirectory("preview");
        var art=new Art();var s=new World(new Prefs{Theme=3});
        Action<string> snap=name=>File.WriteAllBytes("preview/"+name+".png",Png(art,s,1.5,false,true));
        s.Step(.8,0,0);s.Offer();s.Step(1.4,0,0);s.NextMenu(1);snap("treats");
        s.NextMenu(1);snap("juices");s.NextMenu(1);snap("tea");
        foreach(var food in Pantry.Choices){
            s.Feed(food,DateTime.Now);s.Step(s.Time+1.65,0,0);snap("taste"+food);
        }
        s.EndSnack();
        foreach(var mode in new[]{Station.Book,Station.Peek}) {
            s.Mode(mode);s.Step(s.Time+1,0,0);
            s.TurnPage=s.Time-.4;
            s.PeekTime=2.2;
            snap("mode"+mode);
        }
        s.Mode(Station.Typing);s.Step(s.Time+.6,0,0);
        for(int i=0;i<6;i++){s.Key(30+i,true);s.Step(s.Time+.15,0,0);s.Key(30+i,false);}
        snap("icons");File.WriteAllBytes("preview/small.png",Png(art,s,.9,false,true));
        s.Surprise(7);s.Step(s.Time+.65,0,0);snap("egg");
        s.Reset();s.Poke(181);s.Step(s.Time+.31,0,0);snap("poke");
        s.Reset();s.P.Items="圆佑 | 💎 | 💜 | 7.17";
        for(int i=0;i<6;i++){s.Key(30+i,true);s.Step(s.Time+.15,0,0);s.Key(30+i,false);}
        snap("custom");
        if(gif)Animate(false,false,true);
    }
    public static void Poses(bool animation) {
        Directory.CreateDirectory("preview");
        var art=new Art();
        var poses=new DrawingVisual();
        using(var dc=poses.RenderOpen()) {
            dc.DrawRectangle(Brushes.White,null,new Rect(0,0,1380,1080));
            int row=0;
            foreach(var mode in new[]{Station.Typing,Station.Peek,Station.Book,Station.Gaming}) {
                var s=new World(new Prefs{Theme=3});
                s.Mode(mode);
                int[] dirs={0,17,30,31,32};
                int[] hits={0,18,16,57,33};
                for(int j=0;j<5;j++){
                    s.Reset();
                    for(int k=0;k<16;k++)s.Step(s.Time+.04,.25,0);
                    if(s.Pad && j>0) {
                        s.Key(dirs[j],true);s.Key(hits[j],true);
                        s.Step(s.Time+.087,.3,0);
                    }
                    if(s.Current==Station.Typing){
                        if(j==0){s.TapFace(new Point(133,90));s.Step(s.Time+.3,0,0);}
                        if(j==1)for(int k=0;k<12;k++){s.Rub(140);s.Step(s.Time+.085,0,0);}
                        if(j>=2){
                            s.BeginManner(j==2?Manner.Tilt:j==3?Manner.Listen:Manner.Yawn);
                            s.MoveAt-=j==3?.24:1;
                        }
                    }
                    if(s.Peeking)s.PeekTime=new[]{0,.77,1.31,2.24,4.45}[j];
                    if(s.Reading)s.TurnPage=s.Time-j*.24;
                    dc.PushTransform(new TranslateTransform(j*276,row*270));
                    dc.PushTransform(new ScaleTransform(.9,.9));
                    dc.PushClip(new RectangleGeometry(new Rect(0,0,Art.W,Art.H)));
                    art.Draw(dc,s);dc.Pop();dc.Pop();dc.Pop();
                }
                row++;
            }
        }
        var bmp=new RenderTargetBitmap(1380,1080,96,96,PixelFormats.Pbgra32);bmp.Render(poses);
        using(var file=File.Create("preview/poses.png")){
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));png.Save(file);
        }
        if(animation)Animate(false,false,true,true);
    }
    static void Animate(bool games,bool foodDemo=false,bool showcase=false,bool gestures=false) {
        var art=new Art();
        var s=new World(games?new Prefs{Theme=3}:new Prefs{Bubbles=true,Sleep=2});
        if(foodDemo || showcase)s=new World(new Prefs{Theme=3});
        var local=new DateTime(2026,12,17,12,0,0,DateTimeKind.Local);
        int[] phrase={31,35,22,23,49,23,50,30,24,28};
        using(var writer=new BinaryWriter(File.Create(gestures?"preview/水泥猫小动作.gif":showcase?"preview/水泥猫的日常.gif":foodDemo?"preview/水泥猫开饭.gif":games?"preview/紫色键盘与游戏.gif":"preview/水泥猫打字.gif"))) {
        const int w=456,h=441;
        writer.Write(System.Text.Encoding.ASCII.GetBytes("GIF89a"));
        writer.Write((ushort)w);writer.Write((ushort)h);
        writer.Write(new byte[]{112,0,0,33,255,11,78,69,84,83,67,65,80,69,50,46,48,3,1,0,0,0});
        var palette=new List<Color>();
        var lut=new Dictionary<int,byte>();
        var last=new byte[w*h];
        for(int i=0;i<(gestures?360:showcase?525:foodDemo?460:240);i++) {
            s.Step(i*.04,Math.Sin(.07*i)*.65,Math.Sin(.027*i)*.45);
            if(gestures) {
                if(i==8)s.TapFace(new Point(132,90));
                if(i>=45 && i<89)s.Rub(146+20*Math.Sin(i*.6));
                if(i==108)s.Mode(Station.Peek);
                if(i==155)s.TapFace(new Point(165,90));
                if(i==194){s.Mode(Station.Typing);s.Activity=s.Time-2;}
                if(i==206)s.BeginManner(Manner.Listen);
                if(i==238)s.BeginManner(Manner.Yawn);
                if(i==297)s.Mode(Station.Book);
                if(i==314)s.TurnPage=s.Time;
            } else if(showcase) {
                if(i>=4 && i<172) {
                    if(i%3==1)s.Key(phrase[(i/3)%10],true);
                    if(i%3==0)s.Key(phrase[((i-1)/3)%10],false);
                }
                if(i==177)s.Poke(178);
                if(i==202)s.Offer();
                if(i==204 || i==225 || i==242)s.NextMenu(1);
                if(i==260){s.EndSnack();s.TapFace(new Point(133,89));}
                if(i>=292 && i<322)s.Rub(148+20*Math.Sin(i*.52));
                if(i==327){s.Mode(Station.Book);s.TurnPage=s.Time;}
                if(i==352)s.TurnPage=s.Time;
                if(i==381){s.Mode(Station.Peek);}
                if(i==411){s.Mode(Station.Typing);s.Surprise(19);}
                if(i>430 && i%7==0)s.Key(phrase[(i/7)%10],true);
            } else if(foodDemo) {
                if(i==0 || i==145)s.Offer();
                if(i==17)s.HoverFood=Snack.Berry;
                if(i==30)s.Feed(Snack.Berry,local);
                if(i==164)s.HoverFood=Snack.Noodles;
                if(i==182)s.Feed(Snack.Noodles,local);
                s.AdvanceSnack(local);
            } else if(games) {
                if(i==40)s.P.Theme=4;
                if(i==84)s.Mode(Station.Gaming);
                if(i==170){s.P.GamePad=false;s.Reset();}
                if(i>=7 && i<80){
                    int[] keys={30,31,32,33,36,37,38,57};
                    if(i%6==1)s.Key(keys[((i-7)/6)%keys.Length],true);
                    if(i%6==4)s.Key(keys[((i-7)/6)%keys.Length],false);
                }
                if(i>=98 && i<170){
                    int[] keys={17,30,31,32,30,17};
                    int scan=keys[(i-98)/12];
                    if((i-98)%12==0)s.Key(scan,true);
                    if((i-98)%12==8)s.Key(scan,false);
                    s.Move(7*Math.Sin(i*.32),6*Math.Cos(i*.27),i%14==0?1:0,i%14==3?1:0);
                    if(i%14==7)s.Key(18,true);
                    if(i%14==9)s.Key(18,false);
                }
                if(i>=172) {
                    s.Move(4*Math.Sin(i*.22),9*Math.Cos(i*.3),i%18==0?1:0,i%18==4?1:0);
                    int[] keys={17,30,32,31};
                    if(i%7==0)s.Key(keys[(i/7)%4],true);
                    if(i%7==3)s.Key(keys[(i/7)%4],false);
                }
            } else if(i>=12 && i<72) {
                int scan=phrase[(i-12)/6];
                if(i%6==0)s.Key(scan,true);
                if(i%6==3)s.Key(scan,false);
            }
            if(!showcase && !foodDemo && !games && i>=78 && i<112) s.Move(12*Math.Sin(i*.31),6*Math.Cos(i*.42),i==96?1:0,i==100?1:0);
            if(!showcase && !foodDemo && !games && (i==127 || i==228))s.Touch();
            using(var frame=new MemoryStream(Png(art,s,1.5,false,true))) {
                var src=BitmapFrame.Create(frame,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                int[] buf=new int[w*h];
                var bgra=new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0);
                bgra.CopyPixels(buf,w*4,0);
                bool refresh=i==0 || (showcase && (i%25==7 || i==265 || i==330 || i==416)) || (games && (i==40 || i==97 || i==171)) || (foodDemo && (i==6 || i==46 || i==148 || i==201 || i==275 || i==343)) || (gestures && (i==108 || i==194 || i==238 || i==297));
                if(refresh) {
                    palette.Clear();lut.Clear();
                    foreach(var v in buf.GroupBy(rgb=>rgb).OrderByDescending(set=>set.Count()).Take(225)) {
                        int rgb=v.Key;
                        palette.Add(Color.FromRgb((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb));
                    }
                    if(foodDemo) {
                        palette.Add(Color.FromRgb(143,235,50));palette.Add(Color.FromRgb(251,80,42));
                        palette.Add(Color.FromRgb(255,206,75));
                    }
                    palette.Add(Color.FromRgb(255,130,144));palette.Add(Color.FromRgb(255,153,83));
                    for(int g=0;g<26;g++)palette.Add(Color.FromRgb((byte)(g*10),(byte)(g*10),(byte)(g*10)));
                    while(palette.Count<256)palette.Add(Colors.White);
                }
                int x1=w-1,x2=0,y1=h-1,y2=0;
                for(int j=0;j<buf.Length;j++) {
                    int rgb=buf[j];byte idx;
                    if(!lut.TryGetValue(rgb,out idx)) {
                        int r=(rgb>>16)&255,g=(rgb>>8)&255,b=rgb&255,best=int.MaxValue;
                        for(int z=0;z<palette.Count;z++) {
                            Color k=palette[z];
                            int dist=(r-k.R)*(r-k.R)+(g-k.G)*(g-k.G)+(b-k.B)*(b-k.B);
                            if(dist<best) {best=dist;idx=(byte)z;}
                        }
                        lut.Add(rgb,idx);
                    }
                    if(refresh || last[j]!=idx) {
                        x1=Math.Min(x1,j%w);x2=Math.Max(x2,j%w);
                        y1=Math.Min(y1,j/w);y2=Math.Max(y2,j/w);
                        last[j]=idx;
                    }
                }
                if(x2<x1)x1=x2=y1=y2=0;
                int fw=x2-x1+1,fh=y2-y1+1;
                byte[] crop=new byte[fw*fh];
                for(int y=0;y<fh;y++)Array.Copy(last,(y1+y)*w+x1,crop,y*fw,fw);
                var frameData=BitmapSource.Create(fw,fh,96,96,PixelFormats.Indexed8,new BitmapPalette(palette),crop,fw);
                var gif=new GifBitmapEncoder();
                gif.Frames.Add(BitmapFrame.Create(frameData));
                using(var ms=new MemoryStream()) {
                    gif.Save(ms);byte[] data=ms.ToArray();
                    if(data[13]!=44 || data[22]!=135)throw new InvalidDataException("Unexpected GIF layout");
                    writer.Write(new byte[]{33,249,4,4,4,0,0,0,44});
                    writer.Write((ushort)x1);writer.Write((ushort)y1);
                    writer.Write(data,18,data.Length-19);
                }
            }
        }
        writer.Write((byte)59);
        }
    }
}
}
