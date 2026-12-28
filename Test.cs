static class Test{
 static async Task TestEncoders(string root){
  Directory.CreateDirectory(root);
  var all=VideoEncoders.Candidates;
  foreach(string family in new[]{"nvenc","amf","qsv"}){
   string[] set=all.Where(x=>x.EndsWith("_"+family)||x==VideoEncoders.Cpu).ToArray();
   if(VideoEncoders.Pick("",set)!="h264_"+family||VideoEncoders.Pick("unknown",set)!=VideoEncoders.Cpu||
      set.Any(x=>VideoEncoders.Pick(x,set)!=x))throw new Exception(family);
  }
  if(new Config{Detector=2}.Detector!=1||new Config().Detector!=0)throw new Exception("OCR");
  var ok=await VideoEncoders.Scan(1920,1080,60,25,CancellationToken.None);
  if(ok.Length==0)throw new Exception("Brak kodera");
  foreach(string id in ok){
   var cfg=new Config{Width=1920,Height=1080,FPS=60,Codec=id,Folder=root,Rate=25,Tracks=Enumerable.Range(1,3).Select(i=>new Track{Rec=true,Name="T"+i}).ToList()};
   using var cap=new Capture(cfg,false,(s,b)=>{});
   cap.Start("",true);await cap.Done.WaitAsync(TimeSpan.FromSeconds(60));await cap.Save(4,id);
   var file=Directory.GetFiles(root,id+" *.mp4").First();
   var info=await Info.Probe(file);
   if(info.Audio.Length!=4||Math.Abs(info.Seconds-4)>.12)throw new Exception(id+" "+info);
   await Tool.Run("-i "+Tool.Q(file)+" -map 0 -f null NUL");
   File.AppendAllText(Path.Combine(root,"passed.txt"),id+Environment.NewLine);
  }
 }
 public static async Task Run(string root){
  Directory.CreateDirectory(root);
  foreach(bool disk in new[]{true,false}){
   var c=new Config{Width=640,Height=360,FPS=30,Codec="libx264",Folder=root,Cache=root,Disk=disk,Length=3,Rate=2,Detector=1,Rules=Array.Empty<Rule>()};
   if(disk)c.Tracks=new() {new(){Name="Game",Rec=true},new(){Name="Discord",Rec=true},new(){Name="Mic",Rec=true}};
   using var cap=new Capture(c,disk,(s,b)=>{});
   if(disk){
    // Leave the analysis consumer deliberately stopped through seven GOPs.
    var graph=cap.BuildVideo("",true);
    if(cap.Analysis==null||graph.Contains("[scan]")||graph.Contains("ocr.jpg")||graph.Contains("fps=4,")||graph.Contains("asplit")||!cap.BuildMux(null,true).Contains("-c:v copy"))
     throw new Exception("Analiza HUD w procesie nagrywania");
   }
   cap.Start("",true);await cap.Done.WaitAsync(TimeSpan.FromSeconds(30));
   if(cap.Count!=5)throw new Exception("Ring count "+cap.Count);
   await Task.WhenAll(cap.Save(3,disk?"Disk":"RAM"),cap.Save(2,"Overlap"));
   string tag=disk?"AutoDisk":"AutoRam";
   await Task.WhenAll(cap.Save(2,tag,"BRAVO123"),cap.Save(2,tag,"BRAVO123"),cap.Save(2,tag,"BRAVO124"),cap.Save(2,tag),cap.Save(2,tag));
   if(Directory.GetFiles(root,tag+" *.mp4").Length!=4)throw new Exception("Powtórzony zapis");
   string f=Directory.GetFiles(root,(disk?"Disk":"RAM")+"*.mp4").First();var info=await Info.Probe(f);
   if(info.Audio.Length!=(disk?4:0)||Math.Abs(info.Seconds-3)>.12)throw new Exception(info.ToString());
   var spans=Render.Keep(3,new(){(0.5,1.0),(1.5,2.0)});
   string cut=Path.Combine(root,"Export"+disk+".mp4");
   await Render.Make(f,cut,spans,disk?new[]{0,100,0,85}:Array.Empty<int>(),disk?1:0);
   var edit=await Info.Probe(cut);if(Math.Abs(edit.Seconds-2)>.12||edit.Audio.Length!=(disk?1:0))throw new Exception(edit.ToString());
  }
 }
 static async Task Amd(string root){
  var cfg=new Config{Width=2560,Height=1440,FPS=60,Codec="av1_amf",Folder=root,Rate=30,Tracks=Enumerable.Range(1,3).Select(i=>new Track{Rec=true,Name="T"+i}).ToList()};
  using var cap=new Capture(cfg,false,(s,b)=>{});cap.Start("",true);await cap.Done.WaitAsync(TimeSpan.FromSeconds(60));await cap.Save(4,"AMD");
  var f=Directory.GetFiles(root,"AMD*.mp4").First();var info=await Info.Probe(f);
  if(info.Audio.Length!=4||Math.Abs(info.Seconds-4)>.12)throw new Exception("AMD "+info.ToString());
  await Tool.Run("-i "+Tool.Q(f)+" -map 0 -f null NUL");
 }
 static async Task Pipe(string root){
  string id="varTest"+Guid.NewGuid().ToString("N");using var pipe=new System.IO.Pipes.NamedPipeServerStream(id,System.IO.Pipes.PipeDirection.Out,1,System.IO.Pipes.PipeTransmissionMode.Byte,System.IO.Pipes.PipeOptions.Asynchronous);
  var cfg=new Config{Width=320,Height=240,FPS=30,Codec="libx264",Folder=root,Rate=1,Tracks=Enumerable.Range(1,5).Select(i=>new Track{Rec=true,Name="T"+i}).ToList()};
  using var cap=new Capture(cfg,false,(s,b)=>{});var clock=Stopwatch.StartNew();cap.Start("testpipe:",false,id);
  using var cancel=new CancellationTokenSource(15000);
  await pipe.WaitForConnectionAsync(cancel.Token);
  byte[] block=new byte[480*4*12];
  try{for(int j=0;j<800&&!cap.Done.IsCompleted;j++){
   int delay=160+10*j-(int)clock.ElapsedMilliseconds;
   if(delay>0)await Task.Delay(delay,cancel.Token);
   await pipe.WriteAsync(block,cancel.Token);
  }}catch(IOException){}
  pipe.Dispose();await cap.Done.WaitAsync(TimeSpan.FromSeconds(15));await cap.Save(4,"Pipe");
  if((await Info.Probe(Directory.GetFiles(root,"Pipe*.mp4").First())).Audio.Length!=6)throw new Exception("Pipe audio");
  File.WriteAllText(Path.Combine(root,"cadence.txt"),cap.VideoStats);
  if(cap.OutputFrames<190||cap.InputFrames<150||cap.RepeatedFrames>cap.OutputFrames*.35)
   throw new Exception("Nieregularny obraz przy aktywnym audio • "+cap.VideoStats);
 }
 static async Task Regression(string root){
  var history=new EventHistory();
  string kill="Gracz TY ZABIŁ gracza [TAG] Bravo123 przy użyciu: AUG";
  string second=kill.Replace("Bravo123","Bravo124");
  if(history.Frame(kill,0,false).Count()!=1||
     history.Frame(kill.Replace("Bravo123","Brav0123"),1000,false).Any()||
     history.Frame(kill.Replace("ZABIŁ","ZNEUTRALIZOWAŁ"),1200,false).Count()!=1||
     history.Frame(second,1250,false).Any()||
     history.Frame(second,1500,false).Count()!=1||
     history.Frame("GRACZ TY ZABIL GRACZA",1750,false).Any()||
     history.Frame(kill,8000,false).Any()||
     history.Frame(kill,18001,false).Count()!=1||
     history.Frame("GRACZ TY ZGINAL",18500,false).Any()||
     history.Frame("GRACZ TY ZGINAL",18750,true).Count()!=1)throw new Exception("Historia OCR");
  var format=NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(48000,2);
  var source=new NAudio.Wave.BufferedWaveProvider(format){BufferDuration=TimeSpan.FromSeconds(4)};
  var playout=new Playout(source,new NAudio.Wave.SampleProviders.WaveToSampleProvider(source));
  var frames=Enumerable.Repeat(.125f,960).ToArray();var bytes=new byte[3840];Buffer.BlockCopy(frames,0,bytes,0,bytes.Length);
  for(int j=0;j<1200;j++){
   if(j%10==0)for(int k=0;k<(j==0?25:10);k++)source.AddSamples(bytes,0,bytes.Length);
   playout.Pull(frames);if(frames.Any(x=>x!=.125f))throw new Exception("Przerwa audio "+j);
  }
  if(playout.Underflows+playout.Skipped!=0)throw new Exception("Kolejka");
    string[] pl={"Gracz TY ZABI\u0141 gracza A","Gracz TY ZNEUTRALIZOWA\u0141 gracza B","Gracz A ZABI\u0141 TY","Gracz X ZNEUTRALIZOWA\u0141 TY","MECZYK WYGRANY! KURCZAK PODANY!"};
  for(int i=0;i<5;i++)if(Detect.Match(pl[i])!=i)throw new Exception(pl[i]);
  if(Detect.Match("Gracz X ZABIL gracza TY")!=2||Detect.Match("Gracz X ZABIL gracza Y")!=-1||
     Detect.Match("Gracz X ZNEUTRALIZOWAL gracza Y")!=-1||Detect.Match("VAR_SPECTATOR")!=-1||
     Detect.Match("Gracz TY ZABIL gracza X 1 ASYST")!=-1)throw new Exception("HUD ownership");
  if(Detect.Match("Gracz TY wreszcie ZABIL gracza ABC")!=0||Detect.Match("MECZYK\nMECZYK\nKURCZAK\nOBIAD!")!=4||Detect.Match("Gracz TYSON ZABIL gracza ABC")!=-1||Detect.Match("Gracz X ZNEUTRALIZOWAL TYSON")!=-1)throw new Exception("PL HUD");
  string[] sample={"ZABIŁEŚ Test","POWALASZ Test","ZOSTAŁEŚ ZABITY","ZOSTAŁEŚ POWALONY","WINNER WINNER CHICKEN DINNER"};
  for(int i=0;i<5;i++)if(Detect.Match(sample[i])!=i)throw new Exception(sample[i]);
  if(Detect.Match("Gracz TY ZGINĄŁ poza strefą gry")!=2||Detect.Match("GRACZ TY ZGINAL")!=2||
     Detect.Match("Gracz Inny ZGINĄŁ poza strefą gry")!=-1||Detect.Match("Gracz TYSON ZGINĄŁ")!=-1)
    throw new Exception("Śmierć poza strefą");
  var vote=new Detect.DeathCheck();
  if(vote.Confirm(true,100)||vote.Confirm(false,500)||vote.Confirm(true,900)||vote.Confirm(true,900)||
     !vote.Confirm(true,1200)||vote.Confirm(true,3600))throw new Exception("Potwierdzenie śmierci na dwóch klatkach");
  if(Detect.Match("Gracz TY ZABIŁ gracza Test123")!=0||Detect.Match("Gracz TY ZABIŁ gracza TY")!=0||
     Detect.Match("Gracz Test123 ZABIŁ gracza TY")!=2)throw new Exception("Kierunek zdarzenia");
  var early=new NAudio.Wave.BufferedWaveProvider(format){BufferDuration=TimeSpan.FromSeconds(4)};
  var delayed=new Playout(early,new NAudio.Wave.SampleProviders.WaveToSampleProvider(early));
  for(int k=0;k<86;k++)early.AddSamples(bytes,0,bytes.Length);
  for(int k=0;k<70;k++)delayed.Pull(frames,860-k*10);
  if(delayed.Skipped!=0||delayed.Underflows!=0)throw new Exception("Kolejka rozruchowa");
  var frame=Path.Combine(root,"ocr.jpg");
  using(var b=new Bitmap(1920,1080))using(var g=Graphics.FromImage(b))using(var font=new Font("Arial",36)){
   g.Clear(Color.DarkSlateGray);g.DrawString("YOU KILLED Tester",font,Brushes.White,530,680);
   b.Save(frame,System.Drawing.Imaging.ImageFormat.Jpeg);
  }
  var result=new List<string>();
  foreach(int mode in new[]{1}){
   using var cts=new CancellationTokenSource(10000);var detected=new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
   var watch=Detect.Watch(root,(i,_)=>detected.TrySetResult(i),s=>result.Add(s),cts.Token);
   await Task.WhenAny(detected.Task,watch);cts.Cancel();await watch;
   if(!detected.Task.IsCompletedSuccessfully||detected.Task.Result!=mode-1)throw new Exception("Detector "+mode+" "+string.Join(" ",result));
  }
  // Exercise the real video decoder, JPEG stream and helper as one pipeline.
  string segment=Path.Combine(root,"stream.input");
  await Tool.Run("-loop 1 -framerate 30 -i "+Tool.Q(frame)+" -t 2 -c:v libx264 -preset ultrafast -g 30 -pix_fmt yuv420p -movflags +frag_keyframe+empty_moov+default_base_moof+skip_trailer -f mp4 "+Tool.Q(segment));
  var feed=new HudFeed(30);
  feed.Offer(Array.Empty<byte>(),File.ReadAllBytes(segment));feed.Complete();
  var events=new List<int>();
  using(var timeout=new CancellationTokenSource(15000)){
   await Detect.Watch(root,(i,_)=>events.Add(i),s=>result.Add(s),timeout.Token,feed);
   if(timeout.IsCancellationRequested||!events.SequenceEqual(new[]{0}))throw new Exception("Strumień OCR • "+string.Join(" ",result));
  }
  File.Delete(segment);
  File.WriteAllLines(Path.Combine(root,"regression.log"),result);
 }
 static void CheckHudReader(){
  var reader=new HudReader();var history=new EventHistory();
  long now=0;
  void Check(string input,params int[] expected){
   var actual=reader.Read(history,input,now+=250).Select(e=>e.kind).ToArray();
   if(!actual.SequenceEqual(expected))throw new Exception($"HUD {now}: {string.Join(",",actual)} / {string.Join(",",expected)}");
  }
  const string knock="VAR_HINT GRACZ TY ZNEUTRALIZOWAL GRACZA\n";
  const string death="VAR_HINT GRACZ X ZABIL GRACZA TY\n";
  const string kill="VAR_HINT GRACZ TY ZABIL GRACZA\n";
  const string banner="Gracz TY ZNEUTRALIZOWAŁ gracza [TAG] Bravo_333 przy użyciu: MG3";
  Check(knock+"ALI Ł gracza [TAG] Bravo_");
  Check(knock+"Gra AŁ gracza [TAG] Bravo-333 przy",1);
  Check(knock+banner);
  Check(knock+banner.Replace("Bravo_333","Brav0_333"));
  Check(knock+banner.Replace("333","334"));
  Check(knock+banner.Replace("333","334"),1);
  Check(death+"Gracz TY został ZNEUTRALIZOWANY poza strefą gry",3);
  Check(knock+"został ZNEUTRALIZOWANY poza strefą gry");
  Check(death+"został ZNEUTRALIZOWANY poza strefą gry");
  Check(death+"Lodge");Check(death+"Hydroelectric");
  Check("VAR_INACTIVE");Check("Gracz TY ZABIL gracza Alpha");Check(death+"Gracz X ZABIL gracza TY");
  now+=2000;
  Check(kill+"Gracz X ZABIL gracza TY przy użyciu: S12K");
  Check(kill+"Gracz X ZABIL gracza TY przy użyciu: S12K",2);
  Check("Gracz TY ZABIL gracza Alpha",0);
  Check("Gracz TY ZABIL gracza Delta");
  Check("Gracz TY ZABIL gracza Delta",0);
  Check("MECZYK WYGRANY! KURCZAK PODANY!",4);
  Check("MECZYK MECZYK KURCZAK OBIAD");
  now+=12000;
  Check(death+"[TAG] ZABIŁ T !");
  Check(death+"[TAG] ZABIŁ",2);
  Check(knock+"Gracz TY ZNEUTRALIZOWAŁ gracza Delta82 prz yciu: Vector",1);
  Check(knock+"Gracz TY ZNEUTRALIZOWAŁ gracza Delta82 przy użyciu: Vector");
  Check(knock+"Gracz TY ZNEUTRALIZOWAŁ gracza Delta82 przy użyciu: Vector");
 }
 static void CheckSetup(string dir,bool live){
  CheckHudReader();
  Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);Application.EnableVisualStyles();
  if(Shortcut.Format(Shortcut.Parse("CTRL + T"))!="Ctrl+T"||Shortcut.Format(Shortcut.Parse("Alt+Shift+F11"))!="Alt+Shift+F11")throw new Exception("Skróty");
  try{Shortcut.Parse("Ctrl");throw new InvalidOperationException("Sam Ctrl");}catch(Exception ex)when(ex.Message.Contains("Dodaj")){}
  var sample=new Config{Folder=Path.GetFullPath(dir),Key="CTRL + T",Modes=new[]{true,false,true,false},NvPreset=6};
  var imported=MainForm.ParseSettings(JsonSerializer.Serialize(sample));
  var modeFilter=new MatchFilter(imported);
  if(imported.Key!="Ctrl+T"||!imported.GroupGames||Games.Folder("tslgame.exe")!="PUBG"||
   !VideoEncoders.Args("hevc_nvenc",60,20,imported.NvPreset).Contains("-preset p6")||
   modeFilter.Accept("CUSTOM MATCH")||modeFilter.Accept("Gracz Ty")||!modeFilter.Accept("IBR")||
   !modeFilter.Accept("ARCADE")||!modeFilter.Accept("NORMAL MATCH")||modeFilter.Accept("ARCADE"))throw new Exception("Konfiguracja lub tryb");
  imported.PubgMode=2;
  if(new MatchFilter(imported).Accept("IBR"))throw new Exception("Ręczny tryb");
  if(FFmpegSetup.Compatible("gfxcapture AVOptions:\n monitor_idx <int>\n max_framerate <video_rate>\n resize_mode <int>\n scale_aspect 2")||Task.Run(()=>FFmpegSetup.Find(Array.Empty<string>())).GetAwaiter().GetResult().present)throw new Exception("Test FFmpeg");
  string folder=Path.Combine(dir,"isolated-"+Guid.NewGuid().ToString("N"));
  string path=Path.Combine(folder,"ffmpeg.exe");
  var progress=new Progress<string>();
  try{
   FFmpegInstaller.Unpack(new MemoryStream(new byte[]{1,2}),2,new string('0',64),folder,progress,CancellationToken.None).GetAwaiter().GetResult();
   throw new Exception("Checksum");
  }catch(InvalidDataException e)when(e.Message.Contains("SHA-256")){}
  if(Directory.EnumerateFileSystemEntries(folder).Any())throw new Exception("Cleanup");
  foreach(string mode in live?new[]{"live"}:new[]{"install","fail","exit","retry","cancel"}){
   bool installed=false;int installs=0;
   async Task Fetch(IProgress<string> notify,CancellationToken ct){
    installs++;
    if(mode=="live")await FFmpegInstaller.Install(folder,notify,ct);
    if(mode=="fail"&&installs==1)throw new InvalidDataException("Test");
    if(mode=="cancel")await Task.Delay(10000,ct);
    installed=true;
   }
   using var gate=new FFmpegDialog(mode=="fail",()=>live?FFmpegSetup.Find(new[]{path}):Task.FromResult((installed?path:null,false)),Fetch);
   gate.StartPosition=FormStartPosition.Manual;gate.Location=new Point(-20000,-20000);
   void Click(string name)=>gate.Controls.OfType<Button>().Single(b=>b.Text==name).PerformClick();
   Exception failure=null;
   gate.Shown+=(_,_)=>gate.BeginInvoke((Action)(()=>{
    try{
     if(mode=="install"){
      using var image=new Bitmap(gate.Width,gate.Height);
      gate.DrawToBitmap(image,new Rectangle(Point.Empty,gate.Size));
      image.Save(Path.Combine(dir,"install.png"),System.Drawing.Imaging.ImageFormat.Png);
     }
     if(mode=="exit"){Click("Zakończ");return;}
     if(mode=="retry"){installed=true;Click("Sprawdź ponownie");return;}
     Click("Pobierz");
     if(mode=="cancel"){Click("Zakończ");return;}
     if(mode=="fail")Click("Pobierz");
     if(live){
      var timer=new System.Windows.Forms.Timer{Interval=500};
      timer.Tick+=(_,_)=>{
       if(gate.IsDisposed||!gate.Visible){timer.Stop();return;}
       File.WriteAllText(Path.Combine(dir,"progress"),gate.Controls.OfType<Label>().Last().Text);
       if(gate.Controls.OfType<Button>().Single(b=>b.Text=="Pobierz").Enabled){timer.Stop();gate.Close();}
      };timer.Start();
     }
    }catch(Exception e){failure=e;gate.Close();}
   }));
   var result=gate.ShowDialog();
   if(failure!=null)throw failure;
   if((mode!="exit"&&mode!="cancel")!=(result==DialogResult.OK&&gate.Selected==path)||installs!=(mode=="fail"?2:mode=="exit"||mode=="retry"?0:1))throw new Exception("Dialog "+mode);
  }
  string entry=null;
  int changes=0;
  void CheckRun(bool enabled)=>MainForm.SyncStartup(@"C:\Nowy folder\VAR-Clips.exe",enabled,()=>entry,v=>{entry=v;changes++;},()=>{entry=null;changes++;});
  CheckRun(true);
  if(entry!="\"C:\\Nowy folder\\VAR-Clips.exe\" --tray")throw new Exception("Brak wpisu autostartu");
  var correct=entry;CheckRun(true);
  entry="old";CheckRun(true);
  if(entry!=correct||changes!=2)throw new Exception("Aktualizacja autostartu");
  CheckRun(false);CheckRun(false);
  if(entry!=null||changes!=3)throw new Exception("Wyłączenie autostartu");
  File.WriteAllText(Path.Combine(dir,"setup-ok"),live?path:"OK");
 }
 [STAThread]static void Main(string[] args){
  if(args.Length==2&&args[0]=="--test-loopback"){
   try{
    using var player=new NAudio.Wave.WasapiOut();
    var silence=new NAudio.Wave.BufferedWaveProvider(AppCapture.Format);
    player.Init(silence);player.Play();
    using var received=new ManualResetEventSlim();
    using var client=new AppCapture("app:"+Process.GetCurrentProcess().ProcessName+".exe",(_,data)=>{if(data.BytesRecorded>0)received.Set();},s=>File.WriteAllText(Path.Combine(args[1],"err"),s));
    if(!received.Wait(7000))File.AppendAllText(Path.Combine(args[1],"err")," no packets");
    else File.WriteAllText(Path.Combine(args[1],"received"),"OK");
   }catch(Exception e){File.WriteAllText(Path.Combine(args[1],"err"),e.ToString());}
   if(File.Exists(Path.Combine(args[1],"err")))Environment.ExitCode=1;
   return;
  }
  if(args.Length==2&&args[0]=="--test-history"){
   var result=new List<string>();
   foreach(string path in Directory.GetFiles(args[1],"*.frames")){
    var history=new EventHistory();var reader=new HudReader();long time=0;
    foreach(var data in File.ReadLines(path)){
     var text=System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(data));
     foreach(var item in reader.Read(history,text,time))result.Add(Path.GetFileName(path)+" "+time+" "+item.kind+" "+item.name);
     time+=250;
    }
   }
   File.WriteAllLines(Path.Combine(args[1],"history.txt"),result);return;
  }
  if(args.Length==2&&(args[0]=="--test-setup"||args[0]=="--test-setup-live")){
   Directory.CreateDirectory(args[1]);
   try{CheckSetup(args[1],args[0]=="--test-setup-live");}catch(Exception e){File.WriteAllText(Path.Combine(args[1],"err"),e.ToString());Environment.ExitCode=1;}
   return;
  }
  if(args.Length==2&&args[0]=="--test-encoders"){
   try{TestEncoders(args[1]).GetAwaiter().GetResult();}
   catch(Exception e){File.WriteAllText(Path.Combine(args[1],"err"),e.ToString());Environment.ExitCode=1;}
   return;
  }
    if(args.Length==2&&args[0]=="--check-hud"){
   var results=new List<string>();
   foreach(var jpg in Directory.GetFiles(args[1],"*.jpg").OrderBy(s=>s)){
    using var p=Process.Start(Tool.Cmd(Path.Combine(AppContext.BaseDirectory,"VAR-OCR.exe"),Tool.Q(jpg)+" --once"));
    string ready=p.StandardOutput.ReadLine(),line=p.StandardOutput.ReadLine();
    if(ready!="READY"||line==null){Environment.ExitCode=1;return;}
    var text=System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(line));
    results.Add(Path.GetFileName(jpg)+" "+Detect.Match(text));
   }
   File.WriteAllLines(Path.Combine(args[1],"hud-results.txt"),results);return;
  }
  if(args.Length==2&&args[0]=="--ui-suite"){
   var dir=Path.GetFullPath(args[1]);Directory.CreateDirectory(dir);
   Config.Root=dir;
   try{
    Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);Application.EnableVisualStyles();
    var cfg=new Config{Folder=dir,Cache=dir,Detector=1,Codec="h264_amf",Width=1920,Height=1080,Profile=1};
    cfg.Tracks=new[]{"Gra","Discord","Mikrofon"}.Select((name,i)=>new Track{Name=name,Rec=true,Post=i==2}).ToList();
    using var form=new MainForm(false,cfg){StartPosition=FormStartPosition.Manual,Location=new Point(-20000,-20000)};
    Exception failure=null;
    form.Shown+=(_,_)=>form.BeginInvoke((Action)(()=>{
     try{form.TestViews(dir);}catch(Exception ex){failure=ex;}finally{form.CloseTest();}
    }));
    Application.Run(form);if(failure!=null)throw failure;
   }catch(Exception e){File.WriteAllText(Path.Combine(dir,"views.err"),e.ToString());Environment.ExitCode=1;}
   return;
  }
  if(args.Length>1&&args[0]=="--ui-test"){
   try{Application.EnableVisualStyles();using var form=new MainForm(false,new Config());form.Snapshot(args[1]);}catch(Exception e){File.WriteAllText(args[1]+".err",e.ToString());}return;}
  if(args.Length>1&&args[0]=="--test"){try{Application.EnableVisualStyles();using(var form=new MainForm(false,new Config()))form.CheckClosed();SynchronizationContext.SetSynchronizationContext(null);Run(args[1]).GetAwaiter().GetResult();Pipe(args[1]).GetAwaiter().GetResult();Regression(args[1]).GetAwaiter().GetResult();if(args.Contains("--amd"))Amd(args[1]).GetAwaiter().GetResult();File.WriteAllText(Path.Combine(args[1],"ok"),"OK");}catch(Exception e){File.WriteAllText(Path.Combine(args[1],"err"),e.ToString());Environment.ExitCode=1;}return;}
  Gui(args);
 }
 static void Gui(string[] args){
  Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);Application.EnableVisualStyles();
  using var single=new Mutex(true,@"Local\VARClipsUserSession",out bool first);
  if(!first){PanelForm.Warn("VAR Clips działa w zasobniku.");return;}
  try{if(!FFmpegSetup.Ensure())return;var cfg=Config.Load();bool hidden=args.Contains("--tray");MainForm.CheckStartup(cfg,hidden);Application.Run(new MainForm(hidden,cfg));}catch(Exception e){PanelForm.Warn(e.Message);}
 }
}


partial class MainForm{
 internal void CloseTest(){closing=true;Close();}
 internal void TestViews(string dir){
  void Pump(int ms){
   var watch=Stopwatch.StartNew();
   do{Application.DoEvents();Thread.Sleep(10);}while(watch.ElapsedMilliseconds<ms);
  }
  void Shot(string name){
   Pump(60);shell.Fit();
   using var b=new Bitmap(shell.Width,shell.Height);
   shell.DrawToBitmap(b,shell.ClientRectangle);
   b.Save(Path.Combine(dir,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
  }
  StartPosition=FormStartPosition.Manual;Location=new Point(-20000,-20000);tick.Stop();
  for(int k=0;k<1200&&codecs.Length==0;k++)Pump(50);
  if(codecs.Length==0||!codecs.Contains(activeCodec))throw new Exception("Kodery");
  File.WriteAllLines(Path.Combine(dir,"codecs.txt"),codecs);
  Pump(120);Size desired=ClientSize;var state=WindowState;
  foreach(int i in new[]{0,1,2,3,InfoTab,5,4}){
   links[i].PerformClick();Pump(80);
   if(page!=i||WindowState!=state||ClientSize!=desired)throw new Exception("Rozmiar lub nawigacja "+i);
   if(i==InfoTab){
    if(links[i].Top<=links[3].Bottom||links[i].Bottom>=links[5].Top||!links[i].Selected||apply.Visible)
     throw new Exception("Położenie lub stan zakładki Info");
    if(!pages[i].Visible||pages.Count(x=>x.Visible)!=1)throw new Exception("Widoczność Info");
    CheckInfoSize();
   }
   if(i==4&&Directory.EnumerateFiles(dir,"*.mp4").Any()){
    for(int k=0;k<100&&(editor==null||images.Count<1);k++)Pump(50);
    if(editor==null)throw new Exception("Brak edytora: "+hint.Text);
    Pump(850);
    editor.TestSelection();Pump(400);Shot("library");if(films.Items.Count>1){films.SelectedIndex=1;Pump(1100);}ToolView(true);Shot("mix");ToolView(false);
    Switch(false,false);
   }
   Shot("page"+i);
  }
  ShowPage(0);
  ShowPage(5);
  var fields=pages[5].Controls.OfType<Pad>().SelectMany(p=>p.Controls.OfType<TextBox>()).Where(b=>b.ReadOnly).ToArray();
  if(fields.Length!=3)throw new Exception("Pola skrótów");
  var down=typeof(Control).GetMethod("OnKeyDown",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
  down.Invoke(fields[0],new object[]{new KeyEventArgs(Keys.Control|Keys.T)});
  if(fields[0].Text!="Ctrl+T")throw new Exception("Przechwycenie Ctrl+T");
  ResetTab();
  if(fields[0].Text!="F12")throw new Exception("Reset skrótu");
  foreach(int tab in new[]{5,1,2,3})loadTab[tab](c);
  type.SelectedIndex=2;Pump(100);if(windows.Items.Count==0)throw new Exception("Monitor");type.SelectedIndex=0;
  ShowPage(0);
  var sample=new Config{Width=640,Height=360,FPS=30,Codec="libx264",Folder=dir,Cache=dir,Length=3,Rate=2,Detector=0};
  using(var simulated=new Capture(sample,false,(_,_)=>{})){
   var original=c;
   simulated.Start("",true);cap=simulated;c=sample;sourceName="Test";
   for(int k=0;k<200&&!simulated.Done.IsCompleted;k++)Pump(50);
   simulated.Done.GetAwaiter().GetResult();
   RefreshUI();Shot("active");
   if(!save.Enabled||!full.Enabled||!start.Enabled||apply.Enabled)throw new Exception("Stan bufora");
   links[InfoTab].PerformClick();Pump(80);
   if(page!=InfoTab||!pages[InfoTab].Enabled||apply.Visible||!save.Enabled||!full.Enabled||cap!=simulated)
    throw new Exception("Info przy aktywnym buforze");
   links[0].PerformClick();
   cap=null;c=original;sourceName="";RefreshUI();
  }
  ClientSize=new Size(990,740);Pump(100);Shot("compact");
  links[InfoTab].PerformClick();Pump(100);CheckInfoSize();Shot("info-compact");
  void CheckInfoSize(){
   var info=pages[InfoTab];
   foreach(Control block in info.Controls){
    if(!info.ClientRectangle.Contains(block.Bounds))throw new Exception("Sekcja poza Info");
    foreach(Control item in block.Controls)
     if(!block.ClientRectangle.Contains(item.Bounds))throw new Exception("Element poza sekcją Info");
   }
  }
  opening++;libraryId++;
 }
}

partial class Editor{
 internal void TestSelection(){
  void Mouse(string kind,double fraction,int y=40){
   int x=slider.LogicalToDeviceUnits(16)+(int)Math.Round(fraction*(slider.Width-slider.LogicalToDeviceUnits(32)));
   var method=typeof(ClipTimeline).GetMethod("OnMouse"+kind,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
   method.Invoke(slider,new object[]{new MouseEventArgs(MouseButtons.Left,1,x,slider.LogicalToDeviceUnits(y),0)});
  }
  void Check(double a,double b){
   double eps=1/info.Fps+info.Seconds*0.004;
   if(Math.Abs(start-a*info.Seconds)>eps||Math.Abs(end-b*info.Seconds)>eps||start>=end)
    throw new Exception($"Timeline {start}..{end} / {info.Seconds}");
  }
  Mouse("Down",.2);Mouse("Move",.7);Mouse("Up",.7);Check(.2,.7);
  Mouse("Down",.8);Mouse("Move",.3);Mouse("Up",.3);Check(.3,.8);
  Mouse("Down",.3,10);Mouse("Move",.25,10);Mouse("Up",.25,10);Check(.25,.8);
  Mouse("Down",.8,10);Mouse("Move",.75,10);Mouse("Up",.75,10);Check(.25,.75);
  Mouse("Down",.5);Mouse("Up",.5);Check(.25,.75);
  if(Math.Abs(slider.Value-slider.Maximum*.5)>1)throw new Exception("Seek");
 }
}
