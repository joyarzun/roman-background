using System;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace Roman {
    class Monitor : Form {
        [StructLayout(LayoutKind.Sequential)] struct Properties {
            public int Flags;
            public Shell.Rect Destination, Source;
            public byte Opacity;
            public int Show, Client;
        }
        [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr dst,IntPtr src,out IntPtr thumb);
        [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr thumb,ref Properties props);
        [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr thumb);
        IntPtr thumb,detail;
        public Monitor() {
            Text="Roman display check";
            StartPosition=FormStartPosition.CenterScreen;
            ClientSize=new System.Drawing.Size(960,800);
            BackColor=System.Drawing.Color.DimGray;
            ShowInTaskbar=true;
            var timer=new Timer {Interval=120000};
            timer.Tick+=delegate { Close(); }; timer.Start();
        }
        protected override void OnShown(EventArgs e) {
            base.OnShown(e);
            int hr=DwmRegisterThumbnail(Handle,Shell.FindWindow("Progman",null),out thumb);
            if(hr!=0) { Text+=" Error "+hr;return; }
            Properties props=new Properties { Flags=13,Destination=new Shell.Rect {Right=960,Bottom=540},Opacity=255,Show=1 };
            hr=DwmUpdateThumbnailProperties(thumb,ref props);
            if(hr!=0) Text+=" Error "+hr;
            // Inspect the scale bar at desktop resolution below the overview.
            int w=Shell.GetSystemMetrics(0),h=Shell.GetSystemMetrics(1);
            if(DwmRegisterThumbnail(Handle,Shell.FindWindow("Progman",null),out detail)==0) {
                props.Flags=15;
                props.Source=new Shell.Rect {Left=w-960,Top=h-258,Right=w,Bottom=h};
                props.Destination=new Shell.Rect {Top=542,Right=960,Bottom=800};
                DwmUpdateThumbnailProperties(detail,ref props);
            }
        }
        protected override void OnFormClosed(FormClosedEventArgs e) {
            if(thumb!=IntPtr.Zero) DwmUnregisterThumbnail(thumb);
            if(detail!=IntPtr.Zero) DwmUnregisterThumbnail(detail);
            base.OnFormClosed(e);
        }
        [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new Monitor()); }
    }
}
