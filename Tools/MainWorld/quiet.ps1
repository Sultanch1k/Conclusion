# Runs a tour on a desktop of its own, so its window never comes over what the owner is doing.
# usage: quiet.ps1 -exe <path> -line "<arguments>" -seconds 560
param($exe,$line,$seconds=560)
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class Quiet
{
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct SI { public int cb; public string r,desktop,title; public int x,y,w,h,cx,cy,fill,flags; public short show,r2; public IntPtr p,i,o,e; }
    [StructLayout(LayoutKind.Sequential)] struct PI { public IntPtr p,t; public int pid,tid; }
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr CreateDesktop(string n,IntPtr d,IntPtr m,int f,uint access,IntPtr s);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr d);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool CreateProcess(string a,string c,IntPtr s,IntPtr t,bool inherit,int f,IntPtr env,string dir,ref SI si,out PI pi);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h,uint ms);
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr h,uint code);
    public static string Run(string exe,string line,int seconds)
    {
        var d=CreateDesktop("ConclusionTour",IntPtr.Zero,IntPtr.Zero,0,0x10000000,IntPtr.Zero);
        if(d==IntPtr.Zero) return "no desktop "+Marshal.GetLastWin32Error();
        var si=new SI(); si.cb=Marshal.SizeOf(si); si.desktop="ConclusionTour"; PI pi;
        if(!CreateProcess(exe,"\""+exe+"\" "+line,IntPtr.Zero,IntPtr.Zero,false,0,IntPtr.Zero,null,ref si,out pi)) return "no process "+Marshal.GetLastWin32Error();
        bool late=WaitForSingleObject(pi.p,(uint)seconds*1000)!=0;
        if(late) TerminateProcess(pi.p,1);
        CloseDesktop(d);
        return late?"stopped after "+seconds:"finished";
    }
}
'@
[Quiet]::Run($exe,$line,$seconds)
