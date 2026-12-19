using System;
using System.Runtime.InteropServices;
namespace Roman {
    class Status {
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);
        static void Report(IntPtr h,int level) {
            if(h==IntPtr.Zero || level>=4)return;
            Shell.Rect r;Shell.GetWindowRect(h,out r);
            uint pid; GetWindowThreadProcessId(h,out pid);
            int cloaked; DwmGetWindowAttribute(h,14,out cloaked,4);
            string cls=Shell.Class(h);
            Console.WriteLine("{0}{1} ({2}) {3} PID={4} {5:X} ext={6:X} rect={7},{8} {9}x{10} shown={11} cloak={12}",new string(' ',level*2),h,cls,System.Diagnostics.Process.GetProcessById((int)pid).ProcessName,pid,Shell.GetWindowLong(h,-16),Shell.GetWindowLong(h,-20),r.Left,r.Top,r.Right-r.Left,r.Bottom-r.Top,Shell.IsWindowVisible(h),cloaked);
            for(IntPtr c=Shell.GetWindow(h,5);c!=IntPtr.Zero;c=Shell.GetWindow(c,2))
                Report(c,level+1);
        }
        [STAThread] static void Main(){
            Shell.EnumWindows(delegate(IntPtr h,IntPtr unused) {
                if(Shell.IsWindowVisible(h) && (Shell.Class(h)=="WorkerW" || Shell.Class(h)=="Progman")) Report(h,0);
                return true;
            },IntPtr.Zero);
            int hits=0;
            for(int i=1;i<16;i++)for(int j=1;j<10;j++) {
                Shell.Point pt=new Shell.Point {X=Shell.GetSystemMetrics(0)*i/16,Y=Shell.GetSystemMetrics(1)*j/10};
                if(Shell.GetAncestor(Shell.WindowFromPoint(pt),2)==Shell.FindWindow("Progman",null)) hits++;
            }
            Console.WriteLine("{0} / 135 desktop points unobstructed",hits);
        }
    }
}
