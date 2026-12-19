using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Roman {
    // The camera works in physical screen pixels, independent of Windows text scaling.
    sealed class Camera {
        public readonly double Width, Height, Fit;
        readonly double iw, ih;
        public double X, Y, Progress;
        public double Scale { get { return Progress==1 ? 1 : Math.Pow(Fit,1-Progress); } }
        public double Left { get { return Origin(Width,iw,X); } }
        public double Top { get { return Origin(Height,ih,Y); } }
        double Origin(double screen,double length,double pointer) {
            double star=(pointer-(screen-length*Fit)*.5)/Fit;
            double offset=pointer-star*Scale;
            // Keep the star under the pointer while the side margins contract.
            // Only drift for targets so close to an edge that the final view
            // would leave part of the screen blank.
            double end=pointer-star;
            double bounded=Math.Max(screen-length,Math.Min(0,end));
            if(length>=screen) offset+=Progress*(bounded-end);
            return Progress==1 ? Math.Round(offset) : offset;
        }
        public Camera(int w,int h,int imageW,int imageH,bool fill) {
            Width=w; Height=h; iw=imageW; ih=imageH;
            Fit=Math.Min(1,fill ? Math.Max(w/iw,h/ih) : Math.Min(w/iw,h/ih));
            X=w*.5; Y=h*.5;
        }
        public bool Contains(double x,double y) {
            return x>=0 && y>=0 && x<Width && y<Height &&
                Math.Abs(x-Width*.5)<=iw*Fit*.5 && Math.Abs(y-Height*.5)<=ih*Fit*.5;
        }
        public void Aim(double x,double y) { X=x; Y=y; }
    }

    sealed class Hover {
        public const double Duration=5.0;
        readonly Camera camera;
        readonly double tolerance;
        enum Mode { Rest, Approach, Return }
        Mode mode;
        double start, from, returnTime;
        public bool Moving { get { return mode==Mode.Return || (mode==Mode.Approach && camera.Progress<1); } }
        public Hover(Camera c,double dpi) { camera=c; tolerance=9*dpi; }
        public static double Ease(double t) {
            t=Math.Max(0,Math.Min(1,t)); return t*t*(3-2*t);
        }
        public void Tick(double seconds,bool over,double x,double y) {
            over=over && camera.Contains(x,y);
            if(mode==Mode.Approach) {
                double dx=x-camera.X,dy=y-camera.Y;
                if(!over || dx*dx+dy*dy>tolerance*tolerance) {
                    from=camera.Progress; start=seconds;
                    returnTime=.85*Math.Sqrt(from);
                    mode=from<.002 ? Mode.Rest : Mode.Return;
                    if(mode==Mode.Rest) camera.Progress=0;
                } else camera.Progress=Ease((seconds-start)/Duration);
            }
            if(mode==Mode.Return) {
                camera.Progress=from*(1-Ease((seconds-start)/returnTime));
                if(camera.Progress<=0) mode=Mode.Rest;
            }
            if(mode==Mode.Rest && over) {
                camera.Aim(x,y); start=seconds; mode=Mode.Approach;
            }
        }
    }

    // One decoder consumes the newest viewport. Older requests are replaced as the
    // camera moves. Only frozen images cross from the decoder to the UI thread.
    sealed class TilePool : IDisposable {
        readonly Atlas atlas;
        readonly object gate=new object();
        readonly Dictionary<int,BitmapSource> loaded=new Dictionary<int,BitmapSource>();
        readonly HashSet<int> wanted=new HashSet<int>();
        readonly Queue<int> queue=new Queue<int>();
        readonly Queue<int> age=new Queue<int>();
        readonly Thread decoder;
        bool stopped;
        int loading=-1;
        public volatile Exception Error;
        public int Version;
        public TilePool(Atlas a) {
            atlas=a;
            for(int k=a.Key(a.Last,0,0);k<a.Count;k++) loaded.Add(k,a.Read(k));
            decoder=new Thread(Work) { IsBackground=true, Name="Roman tiles" };
            decoder.SetApartmentState(ApartmentState.STA);
            decoder.Start();
        }
        public BitmapSource Get(int key) {
            lock(gate) {
                BitmapSource image; loaded.TryGetValue(key,out image); return image;
            }
        }
        public void Request(List<int> keys) {
            lock(gate) {
                queue.Clear(); wanted.Clear();
                foreach(int k in keys)
                    if(wanted.Add(k) && k!=loading && !loaded.ContainsKey(k)) queue.Enqueue(k);
                if(queue.Count>0) Monitor.Pulse(gate);
            }
        }
        public bool Busy { get { lock(gate) return loading>=0 || queue.Count>0; } }
        public void Trim() {
            lock(gate) {
                int count=age.Count;
                for(int i=0;i<count;i++) {
                    int key=age.Dequeue();
                    if(wanted.Contains(key)) age.Enqueue(key); else loaded.Remove(key);
                }
            }
            // WIC holds the bulk of the decoded data in native allocations.
            GC.Collect(2,GCCollectionMode.Forced,false);
        }
        void Work() {
            try {
                while(true) {
                    lock(gate) {
                        while(!stopped && queue.Count==0) Monitor.Wait(gate);
                        if(stopped) return;
                        loading=queue.Dequeue();
                    }
                    var b=atlas.Read(loading);
                    lock(gate) {
                        loaded.Add(loading,b); age.Enqueue(loading); loading=-1;
                        while(age.Count>Math.Max(90,wanted.Count+8)) {
                            int old=age.Dequeue();
                            if(wanted.Contains(old)) age.Enqueue(old); else loaded.Remove(old);
                        }
                        Interlocked.Increment(ref Version);
                    }
                    if(Version%96==0) GC.Collect(2,GCCollectionMode.Forced,false);
                }
            } catch(Exception e) { Error=e; }
        }
        public void Dispose() {
            lock(gate) { stopped=true; Monitor.Pulse(gate); }
            decoder.Join();
        }
    }

    sealed class Sky : DrawingVisual {
        public readonly SkyOverlay Overlay=new SkyOverlay();
        readonly Atlas atlas;
        readonly TilePool pool;
        readonly BitmapSource ambient;
        readonly List<int> requests=new List<int>();
        public Sky(Atlas a,TilePool p) {
            atlas=a; pool=p;
            VisualEdgeMode=EdgeMode.Aliased;
            VisualBitmapScalingMode=BitmapScalingMode.Linear;
            // A dim, defocused wash of the same sky in the unused side margins.
            int z=a.Last;
            var visual=new DrawingVisual();
            using(var d=visual.RenderOpen()) {
                d.PushTransform(new ScaleTransform(20.0/a.W(z),20.0/a.H(z)));
                for(int y=0;y<a.Rows(z);y++) for(int x=0;x<a.Columns(z);x++) {
                    var b=p.Get(a.Key(z,x,y));
                    d.DrawImage(b,new Rect(Atlas.Side*x,Atlas.Side*y,b.PixelWidth,b.PixelHeight));
                }
                d.Pop();
            }
            RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
            var tiny=new RenderTargetBitmap(20,20,96,96,PixelFormats.Pbgra32);
            tiny.Render(visual); tiny.Freeze(); ambient=tiny;
        }
        public int Level(Camera c) {
            return Math.Max(0,Math.Min(atlas.Last,(int)Math.Floor(Math.Log(1.28/c.Scale,2))));
        }
        public void Paint(Camera c,double dpi) {
            requests.Clear();
            int z=Level(c);
            using(var d=RenderOpen()) {
                d.PushTransform(new ScaleTransform(1/dpi,1/dpi));
                var screen=new Rect(0,0,c.Width,c.Height);
                d.DrawRectangle(Brushes.Black,null,screen);
                double left=c.Left,top=c.Top,scale=c.Scale;
                double width=scale*atlas.Width,height=scale*atlas.Height;
                if(width<c.Width || height<c.Height) {
                    d.PushOpacity(.36);
                    d.DrawImage(ambient,screen);
                    d.Pop();
                }
                d.PushClip(new RectangleGeometry(new Rect(left,top,width,height)));
                // Paint a coarser level underneath whenever detailed tiles are pending.
                Draw(d,z,left,top,scale,c.Width,c.Height);
                d.Pop();
                Overlay.Draw(d,c,dpi);
                d.Pop();
                if(z>0 && c.Progress>0 && scale*(1<<z)>1.04)
                    Visit(null,z-1,left,top,scale,c.Width,c.Height,true);
            }
            pool.Request(requests);
        }
        void Draw(DrawingContext d,int z,double x,double y,double s,double w,double h) {
            if(!Visit(null,z,x,y,s,w,h,true) && z<atlas.Last)
                Draw(d,z+1,x,y,s,w,h);
            Visit(d,z,x,y,s,w,h,false);
        }
        bool Visit(DrawingContext d,int z,double x,double y,double s,double w,double h,bool enqueue) {
            double pixel=s*(1<<z), side=pixel*Atlas.Side;
            int x0=Math.Max(0,(int)Math.Floor(-x/side)), y0=Math.Max(0,(int)Math.Floor(-y/side));
            int x1=Math.Min(atlas.Columns(z),(int)Math.Ceiling((w-x)/side));
            int y1=Math.Min(atlas.Rows(z),(int)Math.Ceiling((h-y)/side));
            bool complete=true;
            for(int row=y0;row<y1;row++) for(int col=x0;col<x1;col++) {
                int k=atlas.Key(z,col,row);
                if(enqueue) requests.Add(k);
                BitmapSource tile=pool.Get(k);
                if(tile==null) { complete=false; continue; }
                if(d!=null) d.DrawImage(tile,new Rect(x+col*side,y+row*side,
                    tile.PixelWidth*pixel,tile.PixelHeight*pixel));
            }
            return complete;
        }
    }
}
