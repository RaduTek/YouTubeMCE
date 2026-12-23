# Dev helper: a minimal DebugView. Captures OutputDebugString messages from processes
# in this session (e.g. ehshell's MCML errors) for N seconds and writes them to a file.
# Usage: dbgcapture.ps1 -Out log.txt [-Seconds 30] [-ProcessId 1234]
param([Parameter(Mandatory)][string]$Out, [int]$Seconds = 30, [int]$ProcessId = 0)

Add-Type @'
using System; using System.IO; using System.Text; using System.Threading;
using System.IO.MemoryMappedFiles;
public static class DbgCapture {
  public static void Run(string outFile, int seconds, int pidFilter) {
    using (var bufferReady = new EventWaitHandle(false, EventResetMode.AutoReset, "DBWIN_BUFFER_READY"))
    using (var dataReady = new EventWaitHandle(false, EventResetMode.AutoReset, "DBWIN_DATA_READY"))
    using (var mmf = MemoryMappedFile.CreateOrOpen("DBWIN_BUFFER", 4096))
    using (var view = mmf.CreateViewAccessor(0, 4096))
    using (var w = new StreamWriter(outFile, false, Encoding.UTF8)) {
      w.AutoFlush = true;
      var end = DateTime.UtcNow.AddSeconds(seconds);
      var bytes = new byte[4092];
      bufferReady.Set();
      while (DateTime.UtcNow < end) {
        if (!dataReady.WaitOne(500)) continue;
        int pid = view.ReadInt32(0);
        view.ReadArray(4, bytes, 0, bytes.Length);
        int len = Array.IndexOf(bytes, (byte)0); if (len < 0) len = bytes.Length;
        if (pidFilter == 0 || pid == pidFilter)
          w.WriteLine("[" + pid + "] " + Encoding.Default.GetString(bytes, 0, len).TrimEnd());
        bufferReady.Set();
      }
    }
  }
}
'@ -ReferencedAssemblies System.Core
[DbgCapture]::Run($Out, $Seconds, $ProcessId)
