using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

class Rule{
 public bool On{get;set;}=true; public int Before{get;set;} public int After{get;set;}
 public Rule(){} public Rule(int pre,int post,bool on=true){Before=pre;After=post;On=on;}
}
class Config{
 public string Folder{get;set;}=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"VAR Clips");
 public string Cache{get;set;}=Path.GetTempPath();
 public bool Discover{get;set;}=true;
 public bool GroupGames{get;set;}=true;
 public bool WaitForGame{get;set;}=true;
 public int NvPreset{get;set;}=3;
 public int PubgMode{get;set;}
 public bool[] Modes{get;set;}={true,true,true,true};
 public string Games{get;set;}="TslGame.exe";
 public string Key{get;set;}="F12";public string StartKey{get;set;}="Ctrl+F10";public string FullKey{get;set;}="Ctrl+F11";
 public int Length{get;set;}=120; public bool Disk{get;set;} public bool Auto{get;set;}
 public int Profile{get;set;}=2;public int Width{get;set;}=2560;public int Height{get;set;}=1440;
 public int FPS{get;set;}=60;public int Rate{get;set;}=30;public string Codec{get;set;}="";
 public Config WithCodec(string id){var copy=(Config)MemberwiseClone();copy.Codec=id;return copy;}
 public int AudioOffsetMs{get;set;}
 public bool Follow{get;set;} public List<Track> Tracks{get;set;}=new();
 int detector;
 public int Detector{get=>detector;set=>detector=value is 1 or 2?1:0;}
 public Rule[] Rules{get;set;}={new(30,10),new(20,5),new(45,10),new(30,10,false),new(120,20)};
 public static string[] Names={"Kill","Knock","Śmierć","Moje powalenie","Chicken Dinner"};
 public static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VARClips");
 public static string PathName=>Path.Combine(Root,"config.json");
 public static Config Load()=>File.Exists(PathName)?JsonSerializer.Deserialize<Config>(File.ReadAllText(PathName)):new();
 public void Save(){Directory.CreateDirectory(Root);File.WriteAllText(PathName+".tmp",JsonSerializer.Serialize(this));File.Move(PathName+".tmp",PathName,true);}
}
static class Tool{
 public static string FFmpeg{get;set;}="ffmpeg";
 // FFmpeg 9.1 moved thread_queue_size to the output side. Probe once before capture.
 static readonly Lazy<bool> InputQueue=new(()=>{
  try{
   using var p=Process.Start(Cmd(FFmpeg,"-nostdin -loglevel error -thread_queue_size 8 -f lavfi -i color=s=16x16 -frames:v 1 -f null -"));
   if(p.WaitForExit(4000))return p.ExitCode==0;
   p.Kill();
  }catch{}
  return false;
 });
 public static string QueueArg(int count)=>InputQueue.Value?$"-thread_queue_size {count} ":"";
 public static string Q(string s)=>"\""+s.Replace("\"","")+"\"";
 public static ProcessStartInfo Cmd(string exe,string args)=>new(exe=="ffmpeg"?FFmpeg:exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,RedirectStandardInput=true};
 public static async Task<string> Run(string args,string exe="ffmpeg"){
  using var p=Process.Start(Cmd(exe,"-hide_banner -loglevel error "+args));p.StandardInput.Close();
  var err=p.StandardError.ReadToEndAsync();var output=p.StandardOutput.ReadToEndAsync();
  await p.WaitForExitAsync();if(p.ExitCode!=0)throw new Exception((await err).Trim());return await output;
 }
 public static string FileName(string dir,string title)=>Path.Combine(dir,$"{title} {DateTime.Now:yyyy-MM-dd HH-mm-ss-fff} {Guid.NewGuid().ToString("N")[..5]}.mp4");
 public static async Task Export(string args,string path){
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".part";
  try{await Run(args+" -movflags +faststart -f mp4 "+Q(tmp));File.Move(tmp,path);}
  finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}
class Capture:IDisposable{
 readonly Config c;readonly Action<string,bool> report;readonly CancellationTokenSource stop=new();
 readonly string dir;readonly int keep;
 public HudFeed Analysis{get;}
 Process p,mux;Sound sound;
 Task relay=Task.CompletedTask;
 readonly object diagnostics=new();
 public string VideoStats{get;private set;}="";
 public long InputFrames{get;private set;}
 public long OutputFrames{get;private set;}
 public long RepeatedFrames{get;private set;}
 readonly List<Track> tracks;readonly object gate=new();
 readonly Queue<(byte[] bytes,string path)> ring=new();
 byte[] header;FileStream full;string whole;int seq;string error="";
 readonly TaskCompletionSource finished=new(TaskCreationOptions.RunContinuationsAsynchronously);
 public Task Done=>finished.Task;public int Count{get{lock(gate)return ring.Count;}}
 public bool Recording=>full!=null;
 public string Work=>dir;
 public float[] Peaks=>sound?.Peaks??Array.Empty<float>();
 public string Levels=>sound?.Status??"Bez dźwięku";
 Task pump=Task.CompletedTask;
 public Capture(Config cfg,bool pubgMode,Action<string,bool> notify){
  c=cfg;report=notify;
  if(pubgMode&&c.Detector==1)Analysis=new HudFeed(c.FPS);
  tracks=c.Tracks.Where(t=>t.Rec).ToList();
  keep=Math.Max(c.Length,pubgMode&&c.Detector>0?c.Rules.Where(r=>r.On).Select(r=>r.Before+r.After).DefaultIfEmpty().Max():0)+2;
  dir=Path.Combine(c.Disk?c.Cache:Path.GetTempPath(),"VAR-"+Guid.NewGuid().ToString("N"));
 }
 // PTS-STARTPTS alone falsely treats the first graphics frame as if it
 // arrived at the same instant as the audio. Measure startup exactly once.
 internal static string VideoClock(int rate,long epochMs,int audioOffset){
  if(epochMs==0)return $",setpts=PTS-STARTPTS,fps@capture={rate}";
  string epoch=(epochMs/1000m).ToString("0.000",CultureInfo.InvariantCulture);
  string advance=(Math.Max(0,-audioOffset)/1000m).ToString("0.000",CultureInfo.InvariantCulture);
  return $",settb=AVTB,setpts='if(eq(N,0),st(0,clip(time(0)-{epoch},0,30)+{advance}),ld(0))/TB+PTS-STARTPTS',fps@capture=fps={rate}:start_time=0";
 }
 const string Output=" -movflags +frag_keyframe+empty_moov+default_base_moof+skip_trailer -flush_packets 1 -f mp4 pipe:1";
 // Keep the frame source and the video encoder on their own clock. Putting
 // WASAPI on the same FFmpeg scheduler can stall acquisition between packets.
 public string BuildVideo(string source,bool synth,long epochMs=0){
  int offset=Math.Clamp(c.AudioOffsetMs,-1000,1000);
  bool test=synth||source=="testpipe:";
  string video=test?$"testsrc2=duration=7:size={c.Width}x{c.Height}:rate={c.FPS}":
   $"gfxcapture={source}:width={c.Width}:height={c.Height}:resize_mode=scale_aspect:max_framerate={c.FPS},hwdownload,format=bgra";
  // A file or free-running testsrc keeps perfect PTS even if capture stalls.
  // For the live-pipe regression, timestamp each sample at actual delivery.
  if(source=="testpipe:")video+=",format=bgra,realtime,settb=AVTB,setpts='(time(0)-RTCSTART/1000000)/TB'";
  video+=VideoClock(c.FPS,epochMs,offset)+",format=yuv420p[v]";
  string codec=VideoEncoders.Args(c.Codec,c.FPS,c.Rate,c.NvPreset);
  string target=tracks.Count==0?Output:" -movflags +frag_every_frame+empty_moov+default_base_moof+skip_trailer -flush_packets 1 -f mp4 pipe:1";
  return "-hide_banner -nostats -loglevel level+verbose -y -filter_complex "+Tool.Q(video)+" -map [v] -an"+
   " "+codec+
   (test?" -t 7":"")+target;
 }
 internal string BuildMux(string pipe,bool synth){
  int n=tracks.Count+1,offset=Math.Clamp(c.AudioOffsetMs,-1000,1000);
  string input=synth?"-f lavfi -i "+Tool.Q("aevalsrc="+string.Join("|",Enumerable.Range(1,n*2).Select(i=>$"0.08*sin({i*220}*PI*t)"))+":s=48000"):
   Tool.QueueArg(512)+$"-probesize 32 -analyzeduration 0 -f f32le -ar 48000 -ac {n*2} -i "+Tool.Q(@"\\.\pipe\"+pipe);
  string delay=offset>0?$"adelay={offset}:all=1,":"";
  string filters="[1:a]"+delay+"asplit="+n+string.Concat(Enumerable.Range(0,n).Select(i=>$"[x{i}]"));
  string map="";
  for(int i=0;i<n;i++){
   filters+=$";[x{i}]pan=stereo|c0=c{i*2}|c1=c{i*2+1}[a{i}]";
   map+=$" -map [a{i}] -metadata:s:a:{i} handler_name="+Tool.Q(i==0?"B3 • Miks":tracks[i-1].Name);
  }
  return "-hide_banner -nostdin -loglevel level+error -y "+Tool.QueueArg(256)+"-probesize 32 -analyzeduration 0 -f mp4 -i pipe:0 "+
   input+" -filter_complex "+Tool.Q(filters)+" -map 0:v:0"+map+" -c:v copy -c:a aac -b:a 192k -shortest"+Output;
 }
 public bool EncoderFailure {get;private set;}
 void LogLine(object sender,DataReceivedEventArgs e){
  string line=e.Data;
  if(string.IsNullOrEmpty(line))return;
  if(line.Contains("frames duplicated")){
   var m=Regex.Match(line,@"(\d+) frames in, (\d+) frames out; (\d+) frames dropped, (\d+) frames duplicated");
   if(m.Success&&m.Groups[2].Value!="0"){
    InputFrames=long.Parse(m.Groups[1].Value);OutputFrames=long.Parse(m.Groups[2].Value);
    RepeatedFrames=long.Parse(m.Groups[4].Value);
    VideoStats=$"Obraz • wejście {InputFrames} • wyjście {OutputFrames} • pominięte {m.Groups[3].Value} • powtórzone {RepeatedFrames} • średnio {c.FPS*(1-RepeatedFrames/(double)OutputFrames):0.0} FPS bez powtórzeń filtra";
   }
  }
  if(!line.Contains("[error]")&&!line.Contains("[fatal]")&&!line.Contains("0x80070005"))return;
  if(sender!=mux&&(line.Contains("["+c.Codec+" @")||line.Contains("Error while opening encoder",StringComparison.OrdinalIgnoreCase)||line.Contains("Error submitting a frame to the encoder",StringComparison.OrdinalIgnoreCase)))EncoderFailure=true;
  lock(diagnostics){error+=line+"\n";if(error.Length>1800)error=error[^1800..];}
 }
 Process Launch(string args){
  var process=Process.Start(Tool.Cmd("ffmpeg",args));
  process.ErrorDataReceived+=LogLine;process.BeginErrorReadLine();
  return process;
 }
 static void Kill(Process process){try{if(process!=null&&!process.HasExited)process.Kill();}catch{}}
 public void Start(string source,bool synth=false,string fakePipe=null){
  Directory.CreateDirectory(dir);Directory.CreateDirectory(c.Folder);
  try{
   if(!synth&&fakePipe==null&&tracks.Count>0)sound=new(tracks,c.Follow);
   if(tracks.Count>0)mux=Launch(BuildMux(fakePipe??sound?.Name,synth));
   long epochMs=sound?.Arm()??(fakePipe!=null?DateTimeOffset.UtcNow.ToUnixTimeMilliseconds():0L);
   p=Launch(BuildVideo(source,synth,epochMs));
   if(mux!=null)relay=Task.Run(()=>VideoRelay.Copy(p.StandardOutput.BaseStream,mux.StandardInput.BaseStream,stop.Token));
   if(sound!=null)pump=Task.Run(async()=>{try{await sound.Pump(stop.Token);}catch(Exception ex){if(!stop.IsCancellationRequested&&!stopping&&!p.HasExited){report(ex.Message,false);Stop();}}});
   _=Task.Run(Read);
  }catch{Kill(p);Kill(mux);p?.Dispose();mux?.Dispose();sound?.Dispose();Directory.Delete(dir,true);throw;}
 }
 async Task Read(){
  Exception failure=null;
  try{
   var s=(mux??p).StandardOutput.BaseStream;using var buf=new MemoryStream();byte[] h=new byte[8];
   while(await s.ReadAsync(h.AsMemory(0,1))>0){
    await s.ReadExactlyAsync(h.AsMemory(1));int len=BinaryPrimitives.ReadInt32BigEndian(h);
    if(len<8||len>256*1024*1024)throw new Exception("Nieprawidłowy fragment MP4");
    string tag=Encoding.ASCII.GetString(h,4,4);
    if(tag=="moof"&&header==null){header=buf.ToArray();buf.SetLength(0);}
    buf.Write(h);int pos=(int)buf.Position;buf.SetLength(pos+len-8);await s.ReadExactlyAsync(buf.GetBuffer().AsMemory(pos,len-8));buf.Position=buf.Length;
    if(tag!="mdat")continue;
    var bytes=buf.ToArray();buf.SetLength(0);
    Analysis?.Offer(header,bytes);
    string file=null;if(c.Disk){file=Path.Combine(dir,(seq++)+".frag");File.WriteAllBytes(file,bytes);}
    lock(gate){
     lastFragment++;recentSaves.Clear();
     ring.Enqueue((c.Disk?null:bytes,file));full?.Write(bytes);
     while(ring.Count>keep){var old=ring.Dequeue();if(old.path!=null)File.Delete(old.path);}
    }
   }
   if(mux!=null){
    await mux.WaitForExitAsync();
    if(!p.HasExited)Kill(p);
   }
   await p.WaitForExitAsync();
   if(!stopping&&(p.ExitCode!=0||mux!=null&&mux.ExitCode!=0))
    throw new Exception(error.Contains("0x80070005")?"Windows odmówił dostępu do przechwytywania. 0x80070005":string.IsNullOrWhiteSpace(error)?$"FFmpeg zakończył pracę • obraz {p.ExitCode} • miks {mux?.ExitCode}":error);
  }catch(Exception e){if(!stopping)failure=e;}
  finally{
   Analysis?.Complete();
   bool interrupted=stopping;
   stopping=true;stop.Cancel();Kill(p);Kill(mux);
   try{await relay;}catch(Exception e){if(!interrupted)failure??=e;}
   try{await pump; sound?.Dispose();if(Recording)await ToggleFull();}catch(Exception e){failure??=e;}
   if(failure==null)finished.TrySetResult();else finished.TrySetException(failure);
  }
 }
 long lastFragment;
 readonly List<(int count,string title,string nick)> recentSaves=new();
 public async Task Save(int seconds,string title,string nick=null){
  long snapshot=-1;
  (int count,string title,string nick) key=default;
  string path=Tool.FileName(c.Folder,title);string tmp=path+".input";
  var parts=new List<Stream>();
  try{
   lock(gate){
    if(ring.Count==0)throw new Exception("Bufor jest jeszcze pusty");
    if(nick!=null){
     int count=Math.Min(seconds,ring.Count);
     if(recentSaves.Any(s=>s.count==count&&s.title==title&&(s.nick==""||nick==""||EventHistory.Same(s.nick,nick))))return;
     key=(count,title,nick);snapshot=lastFragment;recentSaves.Add(key);
    }
    foreach(var item in ring.TakeLast(seconds))parts.Add(item.path==null?new MemoryStream(item.bytes,false):new FileStream(item.path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete));
   }
   await using(var dst=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true)){
    await dst.WriteAsync(header);foreach(var part in parts)await part.CopyToAsync(dst);
   }
   await Tool.Export("-i "+Tool.Q(tmp)+" -map 0 -c copy",path);
   report(title=="Klip"?"Klip zapisany":title+" • klip zapisany",true);
  }catch{lock(gate){if(snapshot==lastFragment)recentSaves.Remove(key);}throw;}finally{foreach(var part in parts)part.Dispose();if(File.Exists(tmp))File.Delete(tmp);}
 }
 public async Task ToggleFull(){
  string path;
  lock(gate){
   if(full==null){
    if(stopping||header==null||Done.IsCompleted)throw new Exception("Poczekaj na pierwszą sekundę obrazu");
    whole=Tool.FileName(c.Folder,"Nagranie");full=File.Create(whole+".input");full.Write(header);return;
   }
   full.Dispose();full=null;path=whole;
  }
  try{await Tool.Export("-i "+Tool.Q(path+".input")+" -map 0 -c copy",path);File.Delete(path+".input");report("Nagranie zapisane",true);}
  catch(Exception e){report("Nie udało się zapisać nagrania • "+e.Message,false);}
 }
 volatile bool stopping;
 public void Stop(){
  stopping=true;
  if(Done.IsCompleted)return;
  _=Task.Run(async()=>{await Task.Delay(3000);if(!Done.IsCompleted){Kill(p);Kill(mux);}});
  try{if(p!=null&&!p.HasExited){p.StandardInput.WriteLine("q");p.StandardInput.Flush();}}catch{}
 }
 public void Dispose(){
  Stop();if(!Done.IsCompleted)return;
  lock(gate){try{if(Directory.Exists(dir))Directory.Delete(dir,true);}catch(IOException){}}
  p?.Dispose();mux?.Dispose();
 }
}
