using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Roman {
    class Tests {
        static void Check(bool b,string label) {
            if(!b) throw new Exception(label);
            Console.WriteLine("PASS "+label);
        }
        static void Near(double actual,double expected,string label) {
            Check(Math.Abs(actual-expected)<.000001,label);
        }
        static void TestRuler(Atlas a) {
            Check(Math.Round(a.Width*ScaleBar.LightYearsPerPixel)==41 &&
                Math.Round(a.Height*ScaleBar.LightYearsPerPixel)==38,"Orion crop calibration");
            foreach(bool fill in new [] {false,true}) {
                var c=new Camera(3840,2160,a.Width,a.Height,fill);
                Near(new ScaleBar(c,1.75).Opacity,0,"No ruler at rest");
                double prev=double.PositiveInfinity;
                for(int frame=1;frame<=300;frame++) {
                    c.Progress=Hover.Ease(frame/300.0);
                    var bar=new ScaleBar(c,1.75);
                    if(bar.LightYears>prev || bar.Pixels>365 || bar.Pixels<145 ||
                        Math.Abs(bar.Pixels/c.Scale*.0008-bar.LightYears)>.001)
                        throw new Exception("Ruler out of scale at frame "+frame);
                    prev=bar.LightYears;
                }
                var full=new ScaleBar(c,1.75);
                Check(full.LightYears==.2 && Math.Round(full.Pixels)==250 && full.Opacity>0,
                    "4K ruler follows zoom through 1:1 in "+(fill?"fill":"fit")+" mode");
            }
        }
        static void Render(Atlas a,TilePool p,Sky sky,Camera camera,string name) {
            for(int i=0;i<4;i++) {
                sky.Paint(camera,1);
                if(!p.Busy) break;
                int tries=0;
                while(p.Busy && ++tries<500 && p.Error==null) Thread.Sleep(10);
                Check(!p.Busy && p.Error==null,"Tile loading "+name);
            }
            var bmp=new RenderTargetBitmap((int)camera.Width,(int)camera.Height,96,96,PixelFormats.Pbgra32);
            bmp.Render(sky);
            var enc=new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using(var f=File.Create("checks/"+name+".png")) enc.Save(f);
            if(camera.Progress==1) {
                int x=(int)(camera.X-camera.Left),y=(int)(camera.Y-camera.Top);
                var b=p.Get(a.Key(0,x/512,y/512));
                byte[] data=new byte[4],sample=new byte[4];
                bmp.CopyPixels(new Int32Rect((int)camera.X,(int)camera.Y,1,1),data,4,0);
                b.CopyPixels(new Int32Rect(x%512,y%512,1,1),sample,4,0);
                Check(data[0]==sample[0] && data[1]==sample[1] && data[2]==sample[2] && data[3]==255,"Native pixel matches tile");
            }
        }
        [STAThread] static void Main() {
            using(var a=Atlas.Open("Orion.tiles")) {
                Check(a.Width==51651 && a.Height==47274 && a.Count==12624,"Atlas size");
                TestRuler(a);
                for(int level=0;level<=a.Last;level++) {
                    int x=a.Columns(level)-1,y=a.Rows(level)-1;
                    var b=a.Read(a.Key(level,x,y));
                    Check(b.PixelWidth+x*512==a.W(level) && b.PixelHeight+y*512==a.H(level),"Bottom right tile level "+level);
                }
                var c=new Camera(3840,2160,a.Width,a.Height,false);
                Near(c.Top,0,"Fit height");
                Check(!c.Contains(0,100) && c.Contains(1900,500),"Margins are inactive");
                double side=(870-c.Left)/c.Scale;
                c.Aim(870,540);
                c.Progress=.15;
                Near(c.Left+side*c.Scale,870,"Off-centre star stays under pointer as margins contract");
                c.Progress=0;
                c.Aim(c.Left,540);
                c.Progress=1;
                Near(c.Left,0,"Outermost pixel reaches edge of display");
                c.Progress=0;
                var hover=new Hover(c,1.75);
                double px=1670,py=1117,star=(px-c.Left)/c.Scale;
                hover.Tick(0,true,px,py);
                hover.Tick(.5,true,px,py);
                Check(c.Progress>0 && c.Progress<.05,"Gentle start");
                hover.Tick(2.5,true,px+1,py-2);
                Near(c.Progress,.5,"Half time, small movement");
                Near(c.Left+star*c.Scale,px,"Cursor lock");
                hover.Tick(4.99,true,px,py);
                Check(c.Scale<1,"Does not finish early");
                hover.Tick(5,true,px,py);
                Near(c.Scale,1,"Five seconds to 1:1");
                hover.Tick(6,true,px,py);
                Near(c.Scale,1,"Hold at full detail");
                hover.Tick(6.1,true,px+40,py);
                hover.Tick(7,true,px+40,py);
                Near(c.Scale,c.Fit,"Move to reset");
                hover.Tick(8,true,px+40,py);
                hover.Tick(8.1,false,0,0);
                hover.Tick(9,false,0,0);
                Near(c.Scale,c.Fit,"Leave to reset");
                var crop=new Camera(3840,2160,a.Width,a.Height,true);
                Near(crop.Left,0,"Fill width");
                Check(crop.Top<0 && crop.Contains(0,0),"Fill has no margins");
                using(var p=new TilePool(a)) {
                    var s=new Sky(a,p);
                    s.Overlay.BottomInset=48;
                    s.Overlay.RightInset=0;
                    c=new Camera(1280,720,a.Width,a.Height,false);
                    c.Aim(710,245);
                    Render(a,p,s,c,"Overview");
                    c.Progress=.5; Render(a,p,s,c,"Halfway");
                    c.Progress=1; Render(a,p,s,c,"Detail");
                }
            }
        }
    }
}
