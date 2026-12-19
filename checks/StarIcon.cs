using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

class StarIcon {
    static void Star(Graphics g,Brush b,float x,float y,float radius) {
        using(var p=new GraphicsPath()) {
            for(int i=0;i<4;i++) {
                double a=i*Math.PI/2;
                float c=(float)Math.Cos(a)*radius,s=(float)Math.Sin(a)*radius;
                p.AddBezier(x+c,y+s,x+.20f*c-.12f*s,y+.20f*s+.12f*c,
                    x+.12f*c-.20f*s,y+.12f*s+.20f*c,x-s,y+c);
            }
            p.CloseFigure(); g.FillPath(b,p);
        }
    }
    static byte[] Draw(int size) {
        using(var bitmap=new Bitmap(size,size))
        using(var g=Graphics.FromImage(bitmap))
        using(var ms=new MemoryStream()) {
            g.ScaleTransform(size/128f,size/128f);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var bg=new LinearGradientBrush(new Point(0,128),new Point(100,5),
                Color.FromArgb(18,22,50),Color.FromArgb(80,69,135))) g.FillEllipse(bg,2,2,124,124);
            using(var edge=new Pen(Color.FromArgb(151,165,235),4f)) g.DrawEllipse(edge,4,4,120,120);
            using(var light=new LinearGradientBrush(new Point(15,20),new Point(92,100),Color.White,Color.FromArgb(255,193,106)))
                Star(g,light,55,69,50);
            Star(g,Brushes.White,90,35,18);
            if(size>=32) Star(g,Brushes.LightBlue,88,91,10);
            bitmap.Save(ms,ImageFormat.Png);
            return ms.ToArray();
        }
    }
    static void Main(){
        int[] sizes={16,20,24,32,40,48,64,128,256};
        using(var w=new BinaryWriter(File.Create("src/Roman.ico"))) {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset=6+16*sizes.Length;
            foreach(int size in sizes) {
                byte[] png=Draw(size);
                w.Write((byte)size); w.Write((byte)size); w.Write((short)0);
                w.Write((short)1); w.Write((short)32); w.Write(png.Length); w.Write(offset);
                long dir=w.BaseStream.Position;
                w.BaseStream.Position=offset; w.Write(png); offset+=png.Length;
                w.BaseStream.Position=dir;
            }
        }
    }
}
