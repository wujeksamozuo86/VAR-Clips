using NAudio.CoreAudioApi;
using NAudio.Wave;
using System.IO.Pipes;
using System.Text.Json;
using System.Diagnostics;
using System.Runtime.InteropServices;

record Device(string Id,string Name,bool Out=false){
 public override string ToString()=>Name;
 public static List<Device> List(){
  using var en=new MMDeviceEnumerator();
  return en.EnumerateAudioEndPoints(DataFlow.All,DeviceState.Active).Select(d=>new Device(d.ID,(d.DataFlow==DataFlow.Render?"↗ ":"↙ ")+d.FriendlyName,d.DataFlow==DataFlow.Render)).ToList();
 }
}
class Track{
 public string Name{get;set;}="";public string Id{get;set;}="";
 public bool Rec{get;set;} public bool Post{get;set;} public bool Mix{get;set;}=true;
 public int Level{get;set;}=100;
}
record Fader(double Gain,bool Mute,bool B3,string Name);
class Mixer{
 public static string PathName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PulseRoute","settings.json");
 public Dictionary<string,Fader> Inputs=new(StringComparer.OrdinalIgnoreCase);
 public double Master=1;
 public static Mixer Read(){
  var m=new Mixer();if(!File.Exists(PathName))return m;
  using var doc=JsonDocument.Parse(File.ReadAllText(PathName));var r=doc.RootElement;
  bool Bus(JsonElement a)=>a.EnumerateArray().Any(b=>b.GetString()=="B3");
  double G(JsonElement e)=>Math.Pow(10,e.GetDouble()/20);
  foreach(var c in r.GetProperty("Channels").EnumerateArray())
   if(c.GetProperty("SourceId").GetString() is string id && id!="")
    m.Inputs[id]=new(G(c.GetProperty("Gain")),c.GetProperty("Muted").GetBoolean(),Bus(c.GetProperty("Routes")),c.GetProperty("Name").GetString());
  foreach(var a in r.GetProperty("VirtualRoutes").EnumerateObject())
   m.Inputs[a.Name]=new(r.GetProperty("VirtualGains").TryGetProperty(a.Name,out var g)?G(g):1,r.GetProperty("VirtualMuted").TryGetProperty(a.Name,out var u)&&u.GetBoolean(),Bus(a.Value),"");
  foreach(var b in r.GetProperty("Buses").EnumerateArray())if(b.GetProperty("Bus").GetString()=="B3")m.Master=G(b.GetProperty("Gain"));
  return m;
 }
}
// The audio clock must not depend on disk, encoder or pipe latency.
sealed class Playout {
 readonly BufferedWaveProvider source; readonly ISampleProvider provider;
 bool primed; public int Underflows,Skipped; public float Peak;
 public Playout(BufferedWaveProvider b,ISampleProvider s){source=b;provider=s;}
 public void Pull(float[] samples,double scheduledMs=160){
  var ms=source.BufferedDuration.TotalMilliseconds;
  if(!primed && ms>=100)primed=true;
  if(primed && ms<10){primed=false;Underflows++;}
  if(!primed){Array.Clear(samples);return;}
  // A stalled encoder or a late pipe connection is not clock drift.
  // Keep the queued samples that correspond to the producer's catch-up ticks.
  if(ms>scheduledMs+120){
   int excess=(int)((ms-scheduledMs)/10);
   while(excess-->0&&source.BufferedDuration.TotalMilliseconds>scheduledMs+5){
    provider.Read(samples,0,samples.Length);Skipped++;
   }
  }
  provider.Read(samples,0,samples.Length);
  foreach(var v in samples)Peak=Math.Max(Peak,Math.Abs(v));
 }
}
sealed class Tap:IDisposable{
 readonly AppCapture app;readonly WasapiCapture cap;readonly BufferedWaveProvider buffer;readonly Track track;readonly ISampleProvider provider;
 public readonly Playout play; public string Label=>track.Name; readonly MMDevice endpoint;readonly float[] temp=new float[960];public volatile string Fault;
 readonly object init=new();
 long origin; bool first=true;
 public void Arm(long start){
  lock(init){buffer.ClearBuffer();origin=start;first=true;}
 }
 void Packet(object sender,WaveInEventArgs e){
  long arrived=Stopwatch.GetTimestamp();
  lock(init){
   if(origin==0||e.BytesRecorded==0)return;
   int offset=0;
   if(first){
    // A WASAPI packet can straddle the common start of the session.
    var fmt=buffer.WaveFormat;
    long samples=(long)Math.Round(Stopwatch.GetElapsedTime(origin,arrived).TotalSeconds*fmt.SampleRate);
    int frames=e.BytesRecorded/fmt.BlockAlign;
    if(samples<=0)return;
    if(samples<frames)offset=(frames-(int)samples)*fmt.BlockAlign;
    else if(samples-frames<fmt.SampleRate/8){
     var pad=new byte[(int)(samples-frames)*fmt.BlockAlign];
     if(pad.Length>0)buffer.AddSamples(pad,0,pad.Length);
    }
    first=false;
   }
   buffer.AddSamples(e.Buffer,offset,e.BytesRecorded-offset);
  }
 }
 public Tap(Track t,MMDevice d){
  endpoint=d;track=t;cap=d==null?null:d.DataFlow==DataFlow.Render?new WasapiLoopbackCapture(d):new WasapiCapture(d);
  buffer=new(cap?.WaveFormat??AppCapture.Format){BufferDuration=TimeSpan.FromSeconds(4),DiscardOnBufferOverflow=true};
  var s=buffer.ToSampleProvider();
  if(s.WaveFormat.Channels==1)s=s.ToStereo();
  if(s.WaveFormat.Channels!=2)throw new Exception(t.Name+" • ustaw urządzenie mono/stereo");
  provider=s.WaveFormat.SampleRate==48000?s:new NAudio.Wave.SampleProviders.WdlResamplingSampleProvider(s,48000);
  play=new(buffer,provider);
  if(d==null){app=new(t.Id,Packet,s=>Fault=s);return;}
  cap.DataAvailable+=Packet;
  cap.RecordingStopped+=(_,e)=>Fault=e.Exception?.Message??"Utracono źródło "+t.Name;
  try{cap.StartRecording();}catch{cap.Dispose();throw;}
 }
 public void Read(float[] all,int n,int k,Mixer m,bool b3,double queuedMs){
  if(Fault!=null)throw new Exception(Fault);
  play.Pull(temp,queuedMs);
  m.Inputs.TryGetValue(track.Id,out var f);
  float scale=(float)(track.Level/100d*(f?.Mute==true?0:track.Post?f?.Gain??1:1));
  float mix=(float)(b3?(f?.B3==true?m.Master:0):track.Mix?1:0);
  for(int j=0;j<960;j++){int pos=j/2*n+j%2;float x=temp[j]*scale;all[pos+k*2]=x;all[pos]+=x*mix;}
 }
 public void Dispose(){app?.Dispose();cap?.Dispose();endpoint?.Dispose();}
}
class Sound:IDisposable{
 readonly List<Tap> taps=new();
 readonly NamedPipeServerStream pipe;
 public readonly string Name="varclips"+Guid.NewGuid().ToString("N");
 readonly bool follow;
 public Sound(List<Track> tracks,bool b3){
  follow=b3;pipe=new(Name,PipeDirection.Out,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
  using var e=new MMDeviceEnumerator();
  try{foreach(var t in tracks)taps.Add(new(t,AudioApps.IsApp(t.Id)?null:e.GetDevice(t.Id)));}catch{Dispose();throw;}
 }
 public volatile float[] Peaks=Array.Empty<float>();
 public volatile string Status="Audio • start";
 readonly System.Threading.Channels.Channel<byte[]> queue=System.Threading.Channels.Channel.CreateBounded<byte[]>(600);
 long origin;
 public long Arm(){
  long epoch=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
  origin=Stopwatch.GetTimestamp();
  foreach(var t in taps)t.Arm(origin);
  return epoch;
 }
 void Produce(CancellationToken token){
  int n=(taps.Count+1)*2;float[] data=new float[480*n];Mixer mixer=new();
  long tick=0;var recent=new float[taps.Count];
  try{
   while(!token.IsCancellationRequested){
    if(tick%500==0)try{mixer=Mixer.Read();}catch(IOException){}catch(JsonException){}
    // Hold 160 ms in RAM to smooth WASAPI bursts. The first PCM packet
    // still represents t=0, without any pre-roll of artificial silence.
    double Elapsed()=>Stopwatch.GetElapsedTime(origin).TotalMilliseconds;
    int delay=(int)Math.Ceiling(tick+160-Elapsed());
    if(delay>0&&token.WaitHandle.WaitOne(delay))break;
    double queuedMs=Math.Max(160,Elapsed()-tick);
    Array.Clear(data);for(int i=0;i<taps.Count;i++)taps[i].Read(data,n,i+1,mixer,follow,queuedMs);
    // Sample the post-fader PCM already submitted to the encoder.
    for(int k=0;k<recent.Length;k++){
     for(int j=2+k*2;j<data.Length;j+=n)recent[k]=Math.Max(recent[k],Math.Max(Math.Abs(data[j]),Math.Abs(data[j+1])));
    }
    if(tick%100==90){Peaks=recent;recent=new float[taps.Count];}
    if(tick%500==490){
     Status=string.Join("    |    ",taps.Select(t=>t.Label+"  "+(t.play.Peak<.00001f?"cisza":(20*Math.Log10(t.play.Peak)).ToString("0")+" dBFS")+"  ·  "+t.play.Underflows+"/"+t.play.Skipped));
     foreach(var t in taps)t.play.Peak=0;
    }
    var bytes=new byte[data.Length*4];Buffer.BlockCopy(data,0,bytes,0,bytes.Length);
    if(!queue.Writer.TryWrite(bytes))throw new IOException("Enkoder nie odbiera audio przez 6 s. Zmniejsz obciążenie.");
    tick+=10;
   }
   queue.Writer.TryComplete();
  }catch(Exception e){queue.Writer.TryComplete(e);}
 }
 public async Task Pump(CancellationToken token){
  using var local=CancellationTokenSource.CreateLinkedTokenSource(token);
  var producer=Task.Factory.StartNew(()=>Produce(local.Token),CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);
  try{await pipe.WaitForConnectionAsync(token);await foreach(var bytes in queue.Reader.ReadAllAsync(token))await pipe.WriteAsync(bytes,token);}
  finally{local.Cancel();await producer;}
 }
 public void Dispose(){pipe.Dispose();foreach(var t in taps)t.Dispose();}
}

static class GameAudio {
 public static string Find(){
  var ids=Process.GetProcessesByName("TslGame").Select(p=>p.Id).ToHashSet();
  using var en=new MMDeviceEnumerator();string choice=null;float best=-1;
  foreach(var device in en.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active)){
   using(device)try{
    var list=device.AudioSessionManager.Sessions;
    for(int i=0;i<list.Count;i++){
     using var session=list[i];
     if(!ids.Contains((int)session.GetProcessID)||session.State!=NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateActive)continue;
     var peak=session.AudioMeterInformation.MasterPeakValue;
     if(peak>best){best=peak;choice=device.ID;}
    }
   }catch(COMException){}
  }
  return choice;
 }
}
