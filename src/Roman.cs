using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Forms=System.Windows.Forms;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
namespace Roman {
    sealed class Wallpaper : IDisposable {
        readonly Atlas atlas;
        readonly TilePool pool;
        readonly Sky sky;
        readonly Stopwatch time=Stopwatch.StartNew();
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly Forms.NotifyIcon icon;
        readonly Forms.MenuItem pause,fill,ruler,caption,exit;
        readonly bool verify;
        HwndSource surface;
        Forms.NativeWindow layer;
        IntPtr Layer { get { return layer==null ? surface.Handle : layer.Handle; } }
        Shell.Host host;
        Camera camera;
        Hover hover;
        double dpi, nextCheck;
        double trimAt=double.PositiveInfinity;
        int version=-1;
        double rendered=-1;
        bool armed, disposed;
        Shell.Point previous;
        int frames;
        public Wallpaper(Atlas a,bool check) {
            atlas=a; verify=check;
            pool=new TilePool(a);
            sky=new Sky(a,pool);
            pause=new Forms.MenuItem("Pause zoom",delegate { Toggle(); });
            fill=new Forms.MenuItem("Fill screen (crop)",delegate { fill.Checked=!fill.Checked; ResetCamera(); });
            ruler=new Forms.MenuItem("Show distance ruler",delegate {
                ruler.Checked=sky.Overlay.ShowRuler=!sky.Overlay.ShowRuler;
                rendered=-1;
            }) { Checked=true };
            caption=new Forms.MenuItem("Show photo name",delegate {
                caption.Checked=sky.Overlay.ShowCaption=!sky.Overlay.ShowCaption;
                rendered=-1;
            }) { Checked=true };
            exit=new Forms.MenuItem("Exit Roman",delegate { Application.Current.Shutdown(); });
            var menu=new Forms.ContextMenu(new [] {
                new Forms.MenuItem("Roman  ·  Orion Nebula") { Enabled=false },
                new Forms.MenuItem("-"),pause,fill,caption,ruler,
                new Forms.MenuItem("-"),exit
            });
            icon=new Forms.NotifyIcon { Text="Roman  ·  Orion Nebula", ContextMenu=menu,
                Icon=System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath) };
            icon.MouseClick+=delegate(object s,Forms.MouseEventArgs e) { if(e.Button==Forms.MouseButtons.Left) Toggle(); };
            timer.Tick+=Update;
        }
        void Toggle() {
            pause.Checked=!pause.Checked;
            pause.Text=pause.Checked ? "Resume zoom" : "Pause zoom";
            icon.Text=pause.Checked ? "Roman  ·  Paused" : "Roman  ·  Orion Nebula";
            armed=false;
        }
        public void Start() {
            Attach();
            icon.Visible=true;
            if(verify) {
                pause.PerformClick();
                if(!pause.Checked) throw new InvalidOperationException("Pause failed");
                pause.PerformClick();
                fill.PerformClick();
                if(camera.Left!=0) throw new InvalidOperationException("Fill failed");
                fill.PerformClick();
                if(pause.Checked || fill.Checked) throw new InvalidOperationException("Restore failed");
                ruler.PerformClick();
                if(sky.Overlay.ShowRuler) throw new InvalidOperationException("Hide ruler failed");
                ruler.PerformClick();
                if(!sky.Overlay.ShowRuler) throw new InvalidOperationException("Show ruler failed");
                caption.PerformClick();
                if(sky.Overlay.ShowCaption || !sky.Overlay.ShowRuler) throw new InvalidOperationException("Hide caption failed");
                caption.PerformClick();
                if(!sky.Overlay.ShowCaption) throw new InvalidOperationException("Show caption failed");
                Log("Tray actions passed");
            }
            timer.Interval=TimeSpan.FromMilliseconds(40);
            timer.Start();
            time.Restart();
        }
        void ResetCamera() {
            camera=new Camera(Shell.GetSystemMetrics(0),Shell.GetSystemMetrics(1),atlas.Width,atlas.Height,fill.Checked);
            PositionOverlay();
            hover=new Hover(camera,dpi);
            Shell.GetCursorPos(out previous);
            armed=false;
            rendered=-1;
        }
        void PositionOverlay() {
            var work=Forms.Screen.PrimaryScreen.WorkingArea;
            double bottom=Math.Max(0,camera.Height-work.Bottom);
            double right=Math.Max(0,camera.Width-work.Right);
            if(sky.Overlay.BottomInset!=bottom || sky.Overlay.RightInset!=right) rendered=-1;
            sky.Overlay.BottomInset=bottom;
            sky.Overlay.RightInset=right;
        }
        void Attach() {
            Detach();
            host=Shell.Locate();
            if(host==null) throw new InvalidOperationException("Windows Explorer's wallpaper layer is unavailable. Restart Explorer and open Roman again.");
            var pt=new Shell.Point();
            Shell.ScreenToClient(host.Parent,ref pt);
            int width=Shell.GetSystemMetrics(0),height=Shell.GetSystemMetrics(1);
            if(host.Raised) {
                // DWM can omit per-pixel WPF surfaces below the icon view even
                // when IsWindowVisible reports true. Put the opaque renderer
                // inside a constant-alpha native layer instead.
                layer=new Forms.NativeWindow();
                layer.CreateHandle(new Forms.CreateParams {
                    Caption="Roman Wallpaper", Parent=host.Parent,
                    Style=0x40000000 | 0x02000000,
                    ExStyle=0x08080020, X=pt.X,Y=pt.Y, Width=width,Height=height
                });
                if(!Shell.SetLayeredWindowAttributes(layer.Handle,0,255,2))
                    throw new System.ComponentModel.Win32Exception();
            }
            var options=new HwndSourceParameters("Roman · Orion Nebula",width,height) {
                ParentWindow=layer==null ? host.Parent : layer.Handle, WindowStyle=0x50000000,
                ExtendedWindowStyle=0x08000000, PositionX=0,PositionY=0
            };
            surface=new HwndSource(options);
            var h=Layer;
            surface.CompositionTarget.BackgroundColor=Colors.Black;
            dpi=surface.CompositionTarget.TransformToDevice.M11;
            ResetCamera();
            sky.Paint(camera,dpi);
            surface.RootVisual=sky;
            surface.AddHook(Hook);
            if(!Shell.SetWindowPos(h,host.Raised ? host.Icons : IntPtr.Zero,
                pt.X,pt.Y,width,height,0x50))
                throw new InvalidOperationException("Position: "+new System.ComponentModel.Win32Exception().Message);
            if(verify) Log("Monitor "+width+" x "+height+"  DPI scale "+dpi+
                "  WPF tier "+(RenderCapability.Tier>>16)+"\n"+Shell.Describe());
        }
        static IntPtr Hook(IntPtr hwnd,int message,IntPtr wp,IntPtr lp,ref bool handled) {
            if(message==0x84) { handled=true; return new IntPtr(-1); } // HTTRANSPARENT
            return IntPtr.Zero;
        }
        void Detach() {
            if(surface!=null && !surface.IsDisposed) {
                surface.RootVisual=null;
                surface.Dispose();
            }
            surface=null;
            if(layer!=null) {
                if(layer.Handle!=IntPtr.Zero) layer.DestroyHandle();
                layer=null;
            }
        }
        void Update(object sender,EventArgs args) {
            if(disposed) return;
            if(pool.Error!=null) throw new IOException("Could not read Orion.tiles. "+pool.Error.Message,pool.Error);
            double now=time.Elapsed.TotalSeconds;
            if(now>=nextCheck) {
                nextCheck=now+1;
                PositionOverlay();
                if(surface.IsDisposed || !Shell.IsWindow(host.Parent) || !Shell.IsWindow(host.Icons)
                    || Shell.GetSystemMetrics(0)!=camera.Width || Shell.GetSystemMetrics(1)!=camera.Height
                    || Math.Abs(surface.CompositionTarget.TransformToDevice.M11-dpi)>.001) {
                    if(Shell.FindWindow("Progman",null)==IntPtr.Zero) return;
                    Attach();
                }
                if(host.Raised && Shell.GetWindow(Layer,3)!=host.Icons)
                    Shell.SetWindowPos(Layer,host.Icons,0,0,0,0,0x13);
            }
            Shell.Point pt;
            bool ok=Shell.GetCursorPos(out pt);
            if(pt.X!=previous.X || pt.Y!=previous.Y) armed=true;
            previous=pt;
            bool active=ok && armed && !pause.Checked && camera.Contains(pt.X,pt.Y)
                && Shell.GetAsyncKeyState(1)>=0 && Shell.GetAsyncKeyState(2)>=0 && host.UnderMouse(pt);
            // Do not start automatically when a window is minimized under a stationary pointer.
            if(!active) armed=false;
            if(verify) {
                hover.Tick(now,now<5.6,camera.Width*.51,camera.Height*.49);
            } else hover.Tick(now,active,pt.X,pt.Y);
            int v=Volatile.Read(ref pool.Version);
            if(rendered!=camera.Progress || version!=v) {
                rendered=camera.Progress; version=v;
                sky.Paint(camera,dpi);
                trimAt=now+.35;
                frames++;
                if(verify && (frames%30==1 || rendered==1 || rendered==0))
                    Log(String.Format("{0:F3}s  {1:F4}x  level {2}  decoded {3}  {4} MiB",
                        now,camera.Scale,sky.Level(camera),v,Environment.WorkingSet>>20));
            }
            if(!hover.Moving && now>=trimAt && !pool.Busy) {
                pool.Trim();
                trimAt=double.PositiveInfinity;
            }
            if(verify && now>7.4) {
                if(!Shell.IsWindowVisible(surface.Handle) || Shell.GetParent(Layer)!=host.Parent ||
                    (host.Raised && Shell.GetWindow(Layer,3)!=host.Icons))
                    throw new InvalidOperationException("Wallpaper is out of position");
                Log("Visible: "+Shell.IsWindowVisible(surface.Handle)+"   frames: "+frames+
                    "   idle MiB: "+(Environment.WorkingSet>>20)+"   complete");
                exit.PerformClick();
                return;
            }
            var step=TimeSpan.FromMilliseconds(hover.Moving || pool.Busy ? 14 : 65);
            if(timer.Interval!=step) timer.Interval=step;
        }
        public static void Log(string text) { File.AppendAllText("checks/desktop.log",text+Environment.NewLine); }
        public void Dispose() {
            if(disposed) return;
            disposed=true; timer.Stop();
            icon.Visible=false; icon.Dispose();
            Detach(); pool.Dispose();
        }
    }

    static class Program {
        [STAThread] public static int Main(string[] args) {
            Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
            bool verify=Array.IndexOf(args,"--verify")>=0;
            bool first;
            using(var single=new Mutex(true,@"Local\Roman.Orion.Wallpaper.193CC6",out first)) {
                if(!first) {
                    MessageBox.Show("Roman is already running. Right-click the star in the notification area to control it.","Roman");
                    return 0;
                }
                var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
                try {
                    if(verify) File.WriteAllText("checks/desktop.log","Starting Roman\n");
                    if(!File.Exists("Orion.tiles")) {
                        if(!File.Exists("Roman.jpg")) throw new FileNotFoundException("Place Roman.jpg or Orion.tiles next to Roman.exe.");
                        using(var status=new Forms.NotifyIcon { Icon=System.Drawing.SystemIcons.Information,Visible=true }) {
                            Atlas.Build("Roman.jpg","Orion.tiles",delegate(int p) {
                                status.Text="Preparing Orion  "+p+"%"; Forms.Application.DoEvents();
                            });
                        }
                    }
                    using(var a=Atlas.Open("Orion.tiles"))
                    using(var wallpaper=new Wallpaper(a,verify)) {
                        wallpaper.Start();
                        return app.Run();
                    }
                } catch(Exception ex) {
                    if(verify) Wallpaper.Log(ex.ToString());
                    else MessageBox.Show(ex.Message,"Roman",MessageBoxButton.OK,MessageBoxImage.Error);
                    return 1;
                }
            }
        }
    }
}
