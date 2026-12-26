using System;
using System.Drawing;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;
using Accessibility;

namespace SilkWallpaper
{
    // Desktop gaze is a single replaceable position, separate from the
    // Ctrl gestures over the character. No keyboard hooks or event logs.
    internal sealed class DesktopPointerBridge : IDisposable
    {
        const int Unit=1000000, Slots=512, Header=64, Record=20;
        const int Move=1,Down=2,Up=3,Wheel=4,Cancel=5,Leave=6;
        const int VK_CONTROL=0x11;
        const int GazeOffset=36;
        readonly System.Windows.Forms.Timer gazeTimer=new System.Windows.Forms.Timer{Interval=33};
        readonly System.Windows.Forms.Timer controlWatch=new System.Windows.Forms.Timer{Interval=16};
        readonly MemoryMappedFile map;
        readonly MemoryMappedViewAccessor view;
        readonly HookProc callback;
        readonly Action<string> log;
        IntPtr hook;
        Rectangle area;
        IntPtr parent,player,list;
        bool active,disposed;
        int captured,sequence,lastMove;
        bool cancelled;
        int refreshing;
        int nextIconRefresh;
        IntPtr iconEventHook;
        readonly WinEventProc iconEventCallback;
        int iconGeneration;
        delegate void WinEventProc(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint thread,uint time);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr module,WinEventProc proc,uint pid,uint tid,uint flags);
        [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
        void WatchIcons()
        {
            if(iconEventHook!=IntPtr.Zero){UnhookWinEvent(iconEventHook);iconEventHook=IntPtr.Zero;}
            if(list==IntPtr.Zero)return;
            uint pid;Native.GetWindowThreadProcessId(list,out pid);
            iconEventHook=SetWinEventHook(0x8000,0x800b,IntPtr.Zero,iconEventCallback,pid,0,0);
        }
        void IconChanged(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint thread,uint time)
        {
            if(hwnd!=list)return;
            // Only structural or bounds changes invalidate the hit test cache.
            if(evt!=0x8000&&evt!=0x8001&&evt!=0x8002&&evt!=0x8003&&evt!=0x8004&&evt!=0x800b)return;
            Interlocked.Increment(ref iconGeneration);
            icons=null;nextIconRefresh=0;
        }
        volatile IconSnapshot icons;
        sealed class IconSnapshot
        {
            internal IntPtr List;
            internal Rectangle[] Rectangles;
            internal int At;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct POINT{public int X,Y;}
        [StructLayout(LayoutKind.Sequential)]
        struct MouseData{public POINT Point;public uint Data,Flags,Time;public UIntPtr Extra;}
        delegate IntPtr HookProc(int code,IntPtr w,IntPtr l);
        [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetWindowsHookEx(int id,HookProc callback,IntPtr module,uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr w,IntPtr l);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string module);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT point);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT point);
        [DllImport("user32.dll")] static extern bool IsChild(IntPtr parent,IntPtr child);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("oleacc.dll")] static extern int AccessibleObjectFromWindow(IntPtr hwnd,uint id,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IAccessible acc);
        [DllImport("oleacc.dll")] static extern int AccessibleChildren(IAccessible acc,int start,int count,[Out,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=2,ArraySubType=UnmanagedType.Struct)]object[] children,out int fetched);
        internal bool Ready{get{return active&&hook!=IntPtr.Zero&&IconCacheValid()&&RegionValid();}}
        internal int IconCount{get{var s=icons;return s==null?-1:s.Rectangles.Length;}}

        internal DesktopPointerBridge(string runtime,Action<string> log)
        {
            this.log=log;
            string name=@"Local\LcL.Silk.Pointer."+Guid.NewGuid().ToString("N");
            map=MemoryMappedFile.CreateNew(name,Header+Slots*Record,MemoryMappedFileAccess.ReadWrite);
            view=map.CreateViewAccessor();
            File.WriteAllText(Path.Combine(runtime,"pointer-map.txt"),name);
            callback=Hook;
            iconEventCallback=IconChanged;
            // The mouse hook cannot see Ctrl being released while the pointer is still.
            controlWatch.Tick+=(s,e)=>{if(!ControlHeld())CancelInteraction();};
            gazeTimer.Tick+=(s,e)=>SampleGaze();
        }
        internal void ResetPlayer()
        {
            Disable();
            // The old player is stopped before another opens the mapping.
            for(int i=8;i<=32;i+=4)view.Write(i,0);
        }
        void EnsureHook()
        {
            if(hook==IntPtr.Zero)hook=SetWindowsHookEx(14,callback,GetModuleHandle(null),0);
        }
        internal void UpdateContext(bool enable,Rectangle bounds,IntPtr desktopParent,IntPtr window)
        {
            if(disposed)return;
            if(!enable){Disable();return;}
            if(area!=bounds||parent!=desktopParent||player!=window)
            {
                Disable();icons=null;list=IntPtr.Zero;nextIconRefresh=0;Interlocked.Increment(ref iconGeneration);WatchIcons();
                area=bounds;parent=desktopParent;player=window;
            }
            active=true;
            gazeTimer.Start();
            EnsureHook();
            if(!Native.IsWindow(list))
            {
                list=FindIcons();
                icons=null;nextIconRefresh=0;Interlocked.Increment(ref iconGeneration);WatchIcons();
            }
            int now=Environment.TickCount;
            if(list!=IntPtr.Zero&&(nextIconRefresh==0||unchecked(now-nextIconRefresh)>=0)&&Interlocked.Exchange(ref refreshing,1)==0)
            {
                nextIconRefresh=unchecked(now+1100);
                IntPtr target=list;
                int generation=iconGeneration;
                ThreadPool.QueueUserWorkItem(_=>RefreshIcons(target,generation));
            }
        }
        static IntPtr FindIcons()
        {
            IntPtr result=IntPtr.Zero;
            Native.EnumWindows((h,l)=>{
                string c=Native.ClassName(h);
                if(c!="Progman"&&c!="WorkerW")return true;
                var def=Native.FindWindowEx(h,IntPtr.Zero,"SHELLDLL_DefView",null);
                if(def==IntPtr.Zero)return true;
                result=Native.FindWindowEx(def,IntPtr.Zero,"SysListView32",null);
                return result==IntPtr.Zero;
            },IntPtr.Zero);
            return result;
        }
        void RefreshIcons(IntPtr target,int generation)
        {
            IAccessible acc=null;
            try
            {
                if(!Native.IsWindow(target))return;
                if(!Native.IsWindowVisible(target))
                {
                    if(generation==iconGeneration)icons=new IconSnapshot{List=target,Rectangles=new Rectangle[0],At=Environment.TickCount};
                    return;
                }
                Guid iid=typeof(IAccessible).GUID;
                if(AccessibleObjectFromWindow(target,0xfffffffc,ref iid,out acc)!=0||acc==null)return;
                int count=acc.accChildCount;
                if(count<0||count>10000)return;
                var rects=new System.Collections.Generic.List<Rectangle>(count);
                if(count>0)
                {
                    // Explorer may return virtual COM children and noncontiguous
                    // child IDs. Enumerate actual variants rather than assuming
                    // that every integer from 1 to accChildCount is a list item.
                    object[] children=new object[count];
                    int fetched;
                    int hr=AccessibleChildren(acc,0,count,children,out fetched);
                    if(hr<0||fetched!=count)return;
                    try
                    {
                        for(int i=0;i<fetched;i++)
                        {
                            var child=children[i] as IAccessible;
                            object childId=child!=null?(object)0:children[i];
                            if(childId==null)return;
                            int x,y,w,h;
                            (child??acc).accLocation(out x,out y,out w,out h,childId);
                            if(w>0&&h>0){var r=new Rectangle(x,y,w,h);r.Inflate(5,5);rects.Add(r);}
                        }
                    }
                    finally
                    {
                        foreach(object child in children)
                            if(child!=null&&Marshal.IsComObject(child))try{Marshal.ReleaseComObject(child);}catch{}
                    }
                }
                if(generation==iconGeneration)icons=new IconSnapshot{List=target,Rectangles=rects.ToArray(),At=Environment.TickCount};
            }
            catch{ /* Fail closed if Explorer is unavailable. */ }
            finally{if(acc!=null)try{Marshal.FinalReleaseComObject(acc);}catch{}Interlocked.Exchange(ref refreshing,0);}
        }
        bool IconCacheValid()
        {
            var s=icons;
            return s!=null&&s.List==list&&Native.IsWindow(list)&&unchecked((uint)(Environment.TickCount-s.At))<2800;
        }
        bool RegionValid()
        {
            int a=view.ReadInt32(8);if(a==0||(a&1)!=0)return false;
            int valid=view.ReadInt32(12),time=view.ReadInt32(16);
            return valid==1&&a==view.ReadInt32(8)&&unchecked((uint)(Environment.TickCount-time))<1200;
        }
        bool InRegion(int x,int y)
        {
            int a=view.ReadInt32(8);if(a==0||(a&1)!=0)return false;
            int valid=view.ReadInt32(12),time=view.ReadInt32(16);
            int l=view.ReadInt32(20),t=view.ReadInt32(24),r=view.ReadInt32(28),b=view.ReadInt32(32);
            return valid==1&&a==view.ReadInt32(8)&&unchecked((uint)(Environment.TickCount-time))<1200&&x>=l&&x<=r&&y>=t&&y<=b;
        }
        bool DesktopPoint(POINT p)
        {
            if(!area.Contains(p.X,p.Y)||!IconCacheValid())return false;
            IntPtr hit=WindowFromPoint(p);
            if(hit!=list&&!IsChild(list,hit))
            {
                // When icons are explicitly hidden, the blank shell may be
                // the hit target. Never accept an unrelated app window.
                if(Native.IsWindowVisible(list))return false;
                string c=Native.ClassName(hit);
                if(hit!=parent&&hit!=player&&c!="SHELLDLL_DefView"&&c!="Progman"&&c!="WorkerW")return false;
                if(Native.GetAncestor(hit,2)!=Native.GetAncestor(parent,2)&&hit!=parent)return false;
            }
            var s=icons;
            if(s==null||s.List!=list)return false;
            foreach(var rect in s.Rectangles)if(rect.Contains(p.X,p.Y))return false;
            return true;
        }
        int X(POINT p){return (int)((p.X-area.Left)*(double)Unit/Math.Max(1,area.Width));}
        int Y(POINT p){return (int)((p.Y-area.Top)*(double)Unit/Math.Max(1,area.Height));}
        void SampleGaze()
        {
            // One aligned write keeps both coordinates from the same sample.
            // Zero means the pointer is outside the unobstructed desktop.
            POINT p;
            int packed=0;
            if(active&&RegionValid()&&GetCursorPos(out p)&&DesktopPoint(p))
            {
                int x=(int)((p.X-area.Left)*65535L/area.Width);
                int y=(int)((p.Y-area.Top)*65535L/area.Height);
                packed=(y<<16)|(x+1);
            }
            view.Write(GazeOffset,packed);
        }
        void Emit(int kind,int x,int y,int value)
        {
            int n=++sequence;
            int p=Header+((n-1)%Slots)*Record;
            view.Write(p+4,kind);view.Write(p+8,x);view.Write(p+12,y);view.Write(p+16,value);
            Thread.MemoryBarrier();view.Write(p,n);Thread.MemoryBarrier();view.Write(0,n);
        }
        static bool ControlHeld(){return (GetAsyncKeyState(VK_CONTROL)&0x8000)!=0;}
        void CancelInteraction()
        {
            if(!controlWatch.Enabled)return;
            controlWatch.Stop();
            // Keep only the matching button-up paired with our swallowed down.
            cancelled=captured!=0;
            try{Emit(Cancel,0,0,0);}
            catch(Exception ex){log("Cancel desktop interaction: "+ex.Message);}
        }
        internal void Disable()
        {
            if(disposed)return;
            if(active)
            {
                gazeTimer.Stop();
                view.Write(GazeOffset,0);
            }
            CancelInteraction();
            active=false;
            if(captured==0)RemoveHook();
        }
        void RemoveHook(){if(hook!=IntPtr.Zero){UnhookWindowsHookEx(hook);hook=IntPtr.Zero;}}
        IntPtr Hook(int code,IntPtr w,IntPtr l)
        {
            if(code<0||disposed)return CallNextHookEx(hook,code,w,l);
            int msg=w.ToInt32();
            try
            {
                int down=msg==0x201?1:msg==0x204?2:msg==0x207?4:0;
                int up=msg==0x202?1:msg==0x205?2:msg==0x208?4:0;
                if(captured==0&&down==0&&msg!=0x20a)return CallNextHookEx(hook,code,w,l);
                if(!active||cancelled||!ControlHeld())
                {
                    CancelInteraction();
                    if(captured!=0&&up==captured)
                    {
                        captured=0;cancelled=false;
                        if(!active)RemoveHook();
                        return new IntPtr(1);
                    }
                    return CallNextHookEx(hook,code,w,l);
                }
                var data=(MouseData)Marshal.PtrToStructure(l,typeof(MouseData));
                int x=X(data.Point),y=Y(data.Point);
                if(captured!=0)
                {
                    if(up==captured)
                    {
                        Emit(Up,x,y,captured);
                        Emit(Leave,0,0,0);
                        captured=0;
                        return new IntPtr(1);
                    }
                    if(msg==0x200&&unchecked((uint)(Environment.TickCount-lastMove))>=16)
                    {
                        lastMove=Environment.TickCount;
                        if(!DesktopPoint(data.Point))CancelInteraction();
                        else Emit(Move,x,y,0);
                    }
                    return CallNextHookEx(hook,code,w,l);
                }
                if(!InRegion(x,y)||!DesktopPoint(data.Point))
                    return CallNextHookEx(hook,code,w,l);
                // Never take over an existing Explorer drag, even if Ctrl was pressed later.
                if((down!=1&&(GetAsyncKeyState(1)&0x8000)!=0)||
                   (down!=2&&(GetAsyncKeyState(2)&0x8000)!=0)||
                   (down!=4&&(GetAsyncKeyState(4)&0x8000)!=0))
                    return CallNextHookEx(hook,code,w,l);
                controlWatch.Start();
                if(down!=0)
                {
                    Emit(Down,x,y,down);
                    captured=down;
                }
                else
                {
                    Emit(Wheel,x,y,unchecked((short)(data.Data>>16)));
                    Emit(Leave,0,0,0);
                }
                return new IntPtr(1);
            }
            catch(Exception ex)
            {
                log("Desktop interaction: "+ex.Message);
                CancelInteraction();
            }
            return CallNextHookEx(hook,code,w,l);
        }
        public void Dispose()
        {
            if(disposed)return;
            Disable();gazeTimer.Dispose();controlWatch.Dispose();RemoveHook();if(iconEventHook!=IntPtr.Zero)UnhookWinEvent(iconEventHook);disposed=true;view.Dispose();map.Dispose();
        }
    }
}
