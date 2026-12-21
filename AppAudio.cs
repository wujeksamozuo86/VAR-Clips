using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using NAudio.Wasapi.CoreAudioApi.Interfaces;
using NAudio.Wave;

// Persist an executable name, never a PID. Chromium can render through a child process.
static class AudioApps {
 public const string Prefix="app:";
 public static bool IsApp(string id)=>id.StartsWith(Prefix,StringComparison.OrdinalIgnoreCase);
 public static List<Device> List(){
  var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var w in WindowItem.All())names.Add(w.Exe);
  using var en=new MMDeviceEnumerator();
  foreach(var d in en.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active)){
   using(d)try{
    var sessions=d.AudioSessionManager.Sessions;
    for(int i=0;i<sessions.Count;i++){
     using var s=sessions[i];
     int id=(int)s.GetProcessID;
     if(id<=0||id==Environment.ProcessId)continue;
     try{using var p=Process.GetProcessById(id);names.Add(p.ProcessName+".exe");}catch(ArgumentException){}
    }
   }catch(COMException){}
  }
  return names.OrderBy(s=>s).Select(n=>new Device(Prefix+n,"Aplikacja • "+n)).ToList();
 }
 public static int Resolve(string id){
  string exe=id[Prefix.Length..];
  var win=WindowItem.All().FirstOrDefault(w=>w.Exe.Equals(exe,StringComparison.OrdinalIgnoreCase));
  if(win!=null){GetWindowThreadProcessId(win.Handle,out int pid);if(pid>0)return pid;}
  var matches=Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe));
  try{return matches.Length==1?matches[0].Id:0;}finally{foreach(var p in matches)p.Dispose();}
 }
 [DllImport("user32.dll")]static extern int GetWindowThreadProcessId(IntPtr h,out int pid);
}

// WASAPI process loopback. The activation blob contains type, PID and INCLUDE_TARGET_PROCESS_TREE.
[ComVisible(true),ClassInterface(ClassInterfaceType.None)]
public sealed class LoopActivation:IActivateAudioInterfaceCompletionHandler {
 [StructLayout(LayoutKind.Sequential)]
 struct Variant {public long Type;public int Size;public IntPtr Data;}
 [DllImport("Mmdevapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int ActivateAudioInterfaceAsync(string path,ref Guid iid,ref Variant args,
   IActivateAudioInterfaceCompletionHandler handler,out IActivateAudioInterfaceAsyncOperation op);
 readonly TaskCompletionSource<IAudioClient> ready=new(TaskCreationOptions.RunContinuationsAsynchronously);
 public void ActivateCompleted(IActivateAudioInterfaceAsyncOperation op){
  try{op.GetActivateResult(out var result,out var api);Marshal.ThrowExceptionForHR(result);ready.TrySetResult((IAudioClient)api);}
  catch(Exception e){ready.TrySetException(e);}
 }
 public IAudioClient Open(int pid){
  var iid=typeof(IAudioClient).GUID;
  var args=new Variant{Type=65,Size=12,Data=Marshal.AllocCoTaskMem(12)};
  try{
   Marshal.Copy(new[]{1,pid,0},0,args.Data,3);
   Marshal.ThrowExceptionForHR(ActivateAudioInterfaceAsync(@"VAD\Process_Loopback",ref iid,ref args,this,out var op));
   try{return ready.Task.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();}
   finally{GC.KeepAlive(op);}
  }finally{Marshal.FreeCoTaskMem(args.Data);}
 }
}

sealed class AppCapture:IDisposable {
 [ComImport,Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface CaptureClient {
  void GetBuffer(out IntPtr data,out int frames,out AudioClientBufferFlags flags,out long position,out long timestamp);
  void ReleaseBuffer(int frames);
  void GetNextPacketSize(out int frames);
 }
 public static readonly WaveFormat Format=new(48000,16,2);
 readonly CancellationTokenSource stop=new();
 readonly Task worker;
 public AppCapture(string id,EventHandler<WaveInEventArgs> packet,Action<string> failed){
  worker=Task.Factory.StartNew(()=>{
   var token=stop.Token;
   try{
    while(!token.IsCancellationRequested){
     int pid=AudioApps.Resolve(id);
     if(pid>0){
      Process p=null;
      try{p=Process.GetProcessById(pid);}catch(ArgumentException){}
      if(p!=null)using(p){
       if((p.ProcessName+".exe").Equals(id[AudioApps.Prefix.Length..],StringComparison.OrdinalIgnoreCase))Read(p,packet,token);
      }
     }
     token.WaitHandle.WaitOne(900);
    }
   }catch(Exception e){if(!token.IsCancellationRequested)failed(id+" • "+e.Message);}
  },CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);
 }
 void Read(Process process,EventHandler<WaveInEventArgs> packet,CancellationToken token){
  var client=new LoopActivation().Open(process.Id);
  object service=null;
  try{
   Guid session=Guid.Empty;
   Marshal.ThrowExceptionForHR(client.Initialize(AudioClientShareMode.Shared,AudioClientStreamFlags.Loopback|
    AudioClientStreamFlags.AutoConvertPcm|AudioClientStreamFlags.SrcDefaultQuality,200000,0,Format,ref session));
   Marshal.ThrowExceptionForHR(client.GetService(typeof(CaptureClient).GUID,out service));
   var capture=(CaptureClient)service;
   Marshal.ThrowExceptionForHR(client.Start());
   byte[] buffer=Array.Empty<byte>();
   while(!token.WaitHandle.WaitOne(5)&&!process.HasExited){
    capture.GetNextPacketSize(out int next);
    while(next>0&&!token.IsCancellationRequested){
     capture.GetBuffer(out var ptr,out var frames,out var flags,out _,out _);
     int size=frames*Format.BlockAlign;
     try{
      if(buffer.Length<size)buffer=new byte[size];
      if(flags.HasFlag(AudioClientBufferFlags.Silent))Array.Clear(buffer,0,size);
      else Marshal.Copy(ptr,buffer,0,size);
     }finally{capture.ReleaseBuffer(frames);}
     packet(this,new WaveInEventArgs(buffer,size));
     capture.GetNextPacketSize(out next);
    }
   }
   client.Stop();
  }finally{
   if(service!=null)Marshal.ReleaseComObject(service);
   Marshal.ReleaseComObject(client);
  }
 }
 public void Dispose(){stop.Cancel();_ = worker.ContinueWith(_=>stop.Dispose());}
}

// Preview uses the same gain and WASAPI sources as recording, without starting FFmpeg or writing files.
sealed class LevelPreview:IDisposable {
 CancellationTokenSource stop;
 public volatile float[] Peaks=Array.Empty<float>();
 public volatile string Error;
 public bool Running=>stop!=null;
 public void Start(Track[] tracks){
  if(stop!=null||tracks.Length==0)return;
  stop=new();var token=stop.Token;
  worker=Task.Run(()=>{
   var taps=new Tap[tracks.Length];
   try{
    using var en=new MMDeviceEnumerator();
    for(int i=0;i<tracks.Length&&!token.IsCancellationRequested;i++){
     var t=tracks[i];if(t.Id=="")continue;
     try{var tap=taps[i]=new Tap(t,AudioApps.IsApp(t.Id)?null:en.GetDevice(t.Id));tap.Arm(Stopwatch.GetTimestamp());}
     catch(Exception e){if(!token.IsCancellationRequested)Error=t.Name+" • "+e.Message;}
    }
    int channels=2*(tracks.Length+1);
    var data=new float[480*channels];var levels=new float[tracks.Length];var mixer=new Mixer();
    var clock=Stopwatch.StartNew();
    for(long tick=0;!token.IsCancellationRequested;tick+=10){
     if(tick%500==0)try{mixer=Mixer.Read();}catch{}
     int wait=(int)(tick+160-clock.ElapsedMilliseconds);
     if(wait>0&&token.WaitHandle.WaitOne(wait))break;
     Array.Clear(data);
     for(int i=0;i<taps.Length;i++){
      if(taps[i]==null)continue;
      try{taps[i].Read(data,channels,i+1,mixer,false,160);}
      catch(Exception e){taps[i].Dispose();taps[i]=null;if(!token.IsCancellationRequested)Error=e.Message;continue;}
      for(int j=2+2*i;j<data.Length;j+=channels)levels[i]=Math.Max(levels[i],Math.Max(Math.Abs(data[j]),Math.Abs(data[j+1])));
     }
     if(tick%100==90&&!token.IsCancellationRequested){Peaks=levels;levels=new float[tracks.Length];}
     if(clock.ElapsedMilliseconds>tick+500)tick=clock.ElapsedMilliseconds/10*10;
    }
   }catch(Exception e){if(!token.IsCancellationRequested)Error=e.Message;}
   finally{foreach(var tap in taps)tap?.Dispose();}
  });
 }
 Task worker;
 public void Dispose(){
  var old=stop;if(old==null)return;
  old.Cancel();stop=null;_ = worker.ContinueWith(_=>old.Dispose());Peaks=Array.Empty<float>();Error=null;
 }
}
