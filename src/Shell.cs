using System;
using System.Runtime.InteropServices;
using System.Text;
namespace Roman {
    static class Shell {
        [StructLayout(LayoutKind.Sequential)]
        public struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        public struct Rect { public int Left,Top,Right,Bottom; }
        public static readonly IntPtr Zero=IntPtr.Zero;
        public delegate bool EnumProc(IntPtr h,IntPtr param);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb,IntPtr param);
        [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h,int flag);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h,int cmd);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out Rect rect);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h,int index);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll")] public static extern bool ScreenToClient(IntPtr h,ref Point point);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string cls,string title);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder name,int length);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h,int msg,IntPtr wp,IntPtr lp,int flags,int ms,out IntPtr result);
        [DllImport("user32.dll",SetLastError=true)] public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,int flags);
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll",SetLastError=true)] public static extern bool SetLayeredWindowAttributes(IntPtr h,uint key,byte alpha,uint flags);
        public sealed class Host {
            public IntPtr Parent, Icons;
            public bool Raised;
            public bool UnderMouse(Point pos) {
                IntPtr root=GetAncestor(WindowFromPoint(pos),2);
                return root!=Zero && (root==GetAncestor(Icons,2) || root==Parent);
            }
        }
        public static Host Locate() {
            IntPtr prog=FindWindow("Progman",null), result;
            if(prog==Zero) return null;
            IntPtr icons=FindWindowEx(prog,Zero,"SHELLDLL_DefView",null);
            bool raised=(GetWindowLong(prog,-20)&0x00200000)!=0;
            SendMessageTimeout(prog,0x052c,new IntPtr(13),new IntPtr(1),2,1000,out result);
            if(raised) {
                icons=FindWindowEx(prog,Zero,"SHELLDLL_DefView",null);
                if(icons==Zero) return null;
                return new Host { Parent=prog, Icons=icons, Raised=true };
            }
            Host found=null;
            EnumWindows(delegate(IntPtr h,IntPtr unused) {
                IntPtr view=FindWindowEx(h,Zero,"SHELLDLL_DefView",null);
                if(view==Zero) return true;
                IntPtr worker=FindWindowEx(Zero,h,"WorkerW",null);
                if(worker==Zero || !IsWindowVisible(worker)) return true;
                found=new Host { Parent=worker, Icons=view };
                return false;
            },Zero);
            return found;
        }
        public static string Class(IntPtr h) {
            var s=new StringBuilder(256); GetClassName(h,s,s.Capacity); return s.ToString();
        }
        public static string Describe() {
            var s=new StringBuilder();
            EnumWindows(delegate(IntPtr h,IntPtr unused) {
                if(Class(h)=="Progman" || Class(h)=="WorkerW") {
                    Rect r; GetWindowRect(h,out r);
                    s.AppendFormat("{0} {1} {2:X} {3}x{4} visible {5}\n",h,Class(h),GetWindowLong(h,-20),r.Right-r.Left,r.Bottom-r.Top,IsWindowVisible(h));
                    for(IntPtr c=GetWindow(h,5);c!=Zero;c=GetWindow(c,2))
                        s.AppendFormat("    {0} {1} {2:X}\n",c,Class(c),GetWindowLong(c,-20));
                }
                return true;
            },Zero);
            return s.ToString();
        }
    }
}
