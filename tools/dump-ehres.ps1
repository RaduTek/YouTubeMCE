# Dev helper: extracts the MCML/XML markup (RT_HTML resources) from a Media Center
# resource DLL so it can be read and searched. Usage:
#   dump-ehres.ps1 -Out <folder> [-Dll $env:windir\ehome\ehres.dll]
param([Parameter(Mandatory)][string]$Out, [string]$Dll = "$env:windir\ehome\ehres.dll")

Add-Type @'
using System; using System.Collections.Generic; using System.IO; using System.Runtime.InteropServices;
public static class ResDump {
  delegate bool EnumNames(IntPtr h, IntPtr type, IntPtr name, IntPtr p);
  [DllImport("kernel32", SetLastError=true, CharSet=CharSet.Unicode)] static extern IntPtr LoadLibraryEx(string f, IntPtr h, uint fl);
  [DllImport("kernel32", CharSet=CharSet.Unicode)] static extern bool EnumResourceNames(IntPtr h, IntPtr t, EnumNames cb, IntPtr p);
  [DllImport("kernel32", CharSet=CharSet.Unicode)] static extern IntPtr FindResource(IntPtr h, string name, IntPtr type);
  [DllImport("kernel32")] static extern IntPtr LoadResource(IntPtr h, IntPtr r);
  [DllImport("kernel32")] static extern IntPtr LockResource(IntPtr r);
  [DllImport("kernel32")] static extern uint SizeofResource(IntPtr h, IntPtr r);
  public static int Run(string file, string outDir) {
    IntPtr h = LoadLibraryEx(file, IntPtr.Zero, 0x2 | 0x20); // datafile + image resource
    if (h == IntPtr.Zero) throw new Exception("LoadLibraryEx failed: " + Marshal.GetLastWin32Error());
    var names = new List<string>();
    EnumResourceNames(h, (IntPtr)23, (a, b, n, c) => { if (((long)n >> 16) != 0) names.Add(Marshal.PtrToStringUni(n)); return true; }, IntPtr.Zero);
    Directory.CreateDirectory(outDir);
    foreach (var n in names) {
      IntPtr r = FindResource(h, n, (IntPtr)23);
      int size = (int)SizeofResource(h, r);
      var bytes = new byte[size];
      Marshal.Copy(LockResource(LoadResource(h, r)), bytes, 0, size);
      File.WriteAllBytes(Path.Combine(outDir, n), bytes);
    }
    return names.Count;
  }
}
'@
$count = [ResDump]::Run($Dll, $Out)
Write-Host "Extracted $count markup resources to $Out"
