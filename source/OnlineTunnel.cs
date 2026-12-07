using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace FolderLink {
 // Owns one temporary Cloudflare tunnel. Closing the job kills the helper even
 // if FolderLink crashes or is terminated without running Dispose.
 public sealed class OnlineTunnel : IDisposable {
  readonly object gate = new object();
  readonly TaskCompletionSource<string> ready = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
  Process process;
  IntPtr job;
  bool disposed, registered;
  string address, lastError = "The tunnel did not connect.";
  public bool IsRunning { get { lock(gate) { return !disposed && process != null && !process.HasExited; } } }

  public async Task<string> StartAsync(int port) {
   string toolDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools");
   string helper = Path.Combine(toolDir, "cloudflared.exe");
   if(!File.Exists(helper)) throw new IOException("The online helper is missing. Extract the complete FolderLink ZIP, including the tools folder.");
   string hash;
   using(var sha = SHA256.Create()) using(var file = File.OpenRead(helper))
    hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant();
   if(hash != "d0e5ea55d46d0d28e5b55029f5a960b08751594634eb75e43652aeeb0082bcba")
    throw new IOException("The online helper failed its integrity check. Extract the original FolderLink ZIP again.");
   lock(gate) {
    if(disposed) throw new OperationCanceledException();
    if(process != null) throw new InvalidOperationException("The tunnel has already started.");
    job = CreateJobObject(IntPtr.Zero, null);
    if(job == IntPtr.Zero) throw new IOException("Could not create the online helper's process group.");
    var limits = new ExtendedLimits(); limits.BasicLimitInformation.LimitFlags = 0x2000; // KILL_ON_JOB_CLOSE
    if(!SetInformationJobObject(job, 9, ref limits, (uint)Marshal.SizeOf(limits))) {
     CloseHandle(job); job = IntPtr.Zero;
     throw new IOException("Could not configure automatic tunnel shutdown.");
    }
    var info = new ProcessStartInfo(helper,
     "tunnel --no-autoupdate --config \"" + Path.Combine(toolDir,"tunnel.yml") +
     "\" --protocol http2 --url http://127.0.0.1:" + port + " --metrics 127.0.0.1:0") {
      UseShellExecute=false, CreateNoWindow=true, RedirectStandardOutput=true,
      RedirectStandardError=true, WorkingDirectory=toolDir
     };
    process = new Process { StartInfo=info, EnableRaisingEvents=true };
    process.OutputDataReceived += OnLine; process.ErrorDataReceived += OnLine;
    process.Exited += delegate { lock(gate) { ready.TrySetException(new IOException(lastError)); } };
    try {
     process.Start();
     if(!AssignProcessToJobObject(job, process.Handle)) {
      process.Kill(); throw new IOException("Could not attach the online helper to FolderLink. No tunnel was left running.");
     }
     process.BeginOutputReadLine(); process.BeginErrorReadLine();
    } catch { Dispose(); throw; }
   }
   var completed = await Task.WhenAny(ready.Task, Task.Delay(90000)).ConfigureAwait(false);
   if(completed != ready.Task) { Dispose(); throw new TimeoutException("Online sharing could not connect within 90 seconds. Check your Internet connection and try Go online again."); }
   return await ready.Task.ConfigureAwait(false);
  }
  void OnLine(object sender, DataReceivedEventArgs e) {
   if(e.Data == null) return;
   lock(gate) {
    if(disposed) return;
    var match = Regex.Match(e.Data, @"https://[a-z0-9-]+\.trycloudflare\.com", RegexOptions.IgnoreCase);
    if(match.Success) address = match.Value.ToLowerInvariant();
    if(e.Data.IndexOf("Registered tunnel connection",StringComparison.OrdinalIgnoreCase)>=0) registered=true;
    if(e.Data.IndexOf(" ERR ",StringComparison.Ordinal)>=0) lastError="Cloudflare could not connect. Check your Internet connection or try again on a different network.";
    if(address != null && registered) ready.TrySetResult(address);
   }
  }
  public void Dispose() {
   lock(gate) {
    if(disposed) return;
    disposed=true; ready.TrySetCanceled();
    if(job != IntPtr.Zero) { CloseHandle(job); job=IntPtr.Zero; }
    if(process != null) {
     try { if(!process.HasExited) process.Kill(); } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
     process.Dispose(); process=null;
    }
   }
  }
  [StructLayout(LayoutKind.Sequential)] struct BasicLimits {
   public long PerProcessUserTimeLimit,PerJobUserTimeLimit;
   public uint LimitFlags;
   public UIntPtr MinimumWorkingSetSize,MaximumWorkingSetSize;
   public uint ActiveProcessLimit;
   public UIntPtr Affinity;
   public uint PriorityClass,SchedulingClass;
  }
  [StructLayout(LayoutKind.Sequential)] struct IoCounters {
   public ulong ReadOperationCount,WriteOperationCount,OtherOperationCount,ReadTransferCount,WriteTransferCount,OtherTransferCount;
  }
  [StructLayout(LayoutKind.Sequential)] struct ExtendedLimits {
   public BasicLimits BasicLimitInformation;
   public IoCounters IoInfo;
   public UIntPtr ProcessMemoryLimit,JobMemoryLimit,PeakProcessMemoryUsed,PeakJobMemoryUsed;
  }
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr CreateJobObject(IntPtr attributes,string name);
  [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr job,int infoClass,ref ExtendedLimits info,uint length);
  [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
 }
}
