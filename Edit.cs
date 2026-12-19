using static Art;
using static PanelForm;
using System.Text.RegularExpressions;
using static Tool;
record Info(double Seconds,double Fps,string[] Audio){
 public static async Task<Info> Probe(string path){
  var command=Cmd("ffmpeg","-hide_banner -i "+Q(path));command.StandardErrorEncoding=System.Text.Encoding.UTF8;using var p=Process.Start(command);var raw=await p.StandardError.ReadToEndAsync();await p.WaitForExitAsync();
  var m=Regex.Match(raw,@"Duration: (\d+):(\d+):([\d.]+)");
  if(!m.Success)throw new Exception("Brak czasu nagrania");
  double D(string s)=>double.Parse(s,CultureInfo.InvariantCulture);
  var fps=Regex.Match(raw,@"([\d.]+) fps");
  var names=Regex.Split(raw,@"Stream #0:\d+").Where(s=>s.Contains("Audio:")).Select((s,i)=>Regex.Match(s,@"handler_name\s*:\s*([^\r\n]+)") is {Success:true} a?a.Groups[1].Value:"Audio "+(i+1)).ToArray();
  return new(3600*D(m.Groups[1].Value)+60*D(m.Groups[2].Value)+D(m.Groups[3].Value),fps.Success?D(fps.Groups[1].Value):60,names);
 }
}
static class Render{
 public static string Num(double s)=>s.ToString("0.######",CultureInfo.InvariantCulture);
 public static List<(double a,double b)> Keep(double duration,List<(double a,double b)> cuts){
  double cursor=0;var spans=new List<(double,double)>();
  foreach(var r in cuts.OrderBy(r=>r.a)){
   if(r.a>cursor)spans.Add((cursor,r.a));cursor=Math.Max(cursor,r.b);
  }
  if(cursor<duration)spans.Add((cursor,duration));return spans;
 }
 public static async Task Make(string path,string output,List<(double a,double b)> spans,int[] levels,int limit){
  double secs=spans.Sum(r=>r.b-r.a);if(secs<0.05)throw new Exception("Zaznacz dłuższy fragment");
  int count=levels.Length;
  string graph="",join="";
  for(int j=0;j<spans.Count;j++){
   var (a,b)=spans[j];string region="start="+Num(a)+":end="+Num(b);
   graph+=$"[0:v]trim={region},setpts=PTS-STARTPTS[v{j}];";join+=$"[v{j}]";
   for(int i=0;i<count;i++){
    graph+=$"[0:a:{i}]atrim={region},asetpts=PTS-STARTPTS,volume={Num(levels[i]/100d)}[a{j}_{i}];";join+=$"[a{j}_{i}]";
   }
  }
  graph+=join+$"concat=n={spans.Count}:v=1:a={count}[vo]"+string.Concat(Enumerable.Range(0,count).Select(i=>$"[t{i}]"));
  if(count>0)graph+=";"+string.Concat(Enumerable.Range(0,count).Select(i=>$"[t{i}]"))+$"amix=inputs={count}:normalize=0:duration=longest[ao]";
  int rate=(int)Math.Min(50000,limit*8000d*.90/secs-144);
  if(limit>0&&rate<120)throw new Exception("Zwiększ limit MB lub skróć klip.");
  if(limit>0)graph+=";[vo]scale=w='min(iw,"+(rate<1500?854:1280)+")':h=-2,fps=30[vout]";
  string args="-i "+Q(path)+" -filter_complex "+Q(graph)+" -map "+(limit>0?"[vout]":"[vo]")+(count>0?" -map [ao] -c:a aac -b:a 128k":"")+" -c:v libx264 -pix_fmt yuv420p -preset veryfast ";
  if(limit==0){await Export(args+"-crf 18",output);return;}
  for(int pass=0;pass<3;pass++){
   string candidate=output+Guid.NewGuid().ToString("N")+".mp4";
   await Export(args+$"-b:v {rate}k -maxrate {rate}k -bufsize {rate}k",candidate);
   long bytes=new FileInfo(candidate).Length;
   if(bytes<=limit*1000000L){File.Move(candidate,output);return;}
   File.Delete(candidate);rate=(int)(rate*.85*limit*1000000L/bytes);
  }
  throw new Exception("Przekroczono limit. Skróć klip.");
 }
}
record Draft(int Position,double A,double B,List<(double a,double b)> Cuts,int[] Mix,int Limit);
partial class Editor:UserControl{
 readonly string file;readonly Info info;readonly PictureBox frame=new(){SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.Black};
 readonly ClipTimeline slider=new();
 readonly List<(double a,double b)> cuts=new();
 readonly List<NumericUpDown> levels=new();readonly Label time=TextL("",670),result=TextL("",660);
 readonly ListBox list=new(){Width=282,Height=88,BackColor=Slate,ForeColor=Color.White,BorderStyle=BorderStyle.None};
 readonly NumericUpDown mb=N(10,1,4096);double start,end;
 double At=>slider.Value/info.Fps;
 readonly System.Windows.Forms.Timer wait=new(){Interval=140};int version;bool busy;
 public readonly Pad Tools=new(true){BackColor=Slate};
 public Action ToggleTools; public bool Busy=>busy;
 public string FilePath=>file;
 public Action Exported;
 public Draft Snapshot()=>new(slider.Value,start,end,new(cuts),levels.Select(x=>(int)x.Value).ToArray(),(int)mb.Value);
 public Editor(string f,Info o,Draft draft){
  file=f;info=o;BackColor=Ink;ForeColor=Color.WhiteSmoke;Dock=DockStyle.Fill;Size=new(1000,620);
  var left=new Pad{BackColor=Slate};BackColor=Slate;
  left.Dock=DockStyle.Fill;Controls.Add(left);
  slider.Maximum=Math.Max(0,(int)Math.Round(o.Seconds*o.Fps)-1);end=o.Seconds;
  void Jump(int v){PauseVideo();slider.Value=Math.Clamp(v,0,slider.Maximum);}
  string Stamp(double seconds)=>TimeSpan.FromSeconds(seconds).ToString(o.Seconds>=3600?@"hh\:mm\:ss\.fff":@"mm\:ss\.fff");
  var range=TextL("",640,24);range.ForeColor=Aqua;
  void RefreshTime(){
   time.Text=$"{Stamp(At)}  /  {Stamp(o.Seconds)}      Po cięciach   {Stamp(Spans().Sum(x=>x.b-x.a))}";
   range.Text=$"A   {Stamp(start)}      B   {Stamp(end)}      Zaznaczono   {Math.Max(0,end-start):0.000} s";
   slider.Mark(start,end,o.Seconds,cuts);
  }
  void SetMark(bool first,double at){
   PauseVideo();
   if(first){start=at;if(start>=end)end=o.Seconds;}
   else{end=at;if(end<=start)start=0;}
   RefreshTime();
  }
  double Snap(double s)=>s>=o.Seconds?o.Seconds:Math.Min(o.Seconds,Math.Round(s*info.Fps)/info.Fps);
  slider.SelectSpan=(anchor,cursor)=>{
   double x=Snap(anchor),y=Snap(cursor);
   if(x==y)return;
   start=Math.Min(x,y);end=Math.Max(x,y);
   Jump((int)Math.Round(y*info.Fps));RefreshTime();
  };
  slider.Adjust=(first,s)=>{
   var frameNo=(int)Math.Round(s*info.Fps);
   double t=Snap(s);
   if(first?t>=end:t<=start)return;
   Jump(frameNo);SetMark(first,t);
  };
  void Cut(params (double a,double b)[] ranges){
   if(start>=end){Warn("A musi poprzedzać B");return;}
   foreach(var r in ranges)if(r.b>r.a){cuts.Add(r);list.Items.Add($"{Stamp(r.a)}  —  {Stamp(r.b)}");}RefreshTime();
  }
  InitPlayer();
  var title=L(Path.GetFileNameWithoutExtension(f),11,true,Color.White);title.UseMnemonic=false;
  var first=B("A   Początek",()=>SetMark(true,At));var last=B("B   Koniec",()=>SetMark(false,At));
  first.ForeColor=last.ForeColor=Amber;((Glow)playback).Selected=true;
  var trim=B("Wytnij A–B",()=>Cut((start,end)),"cut");trim.ForeColor=Color.LightSalmon;
  var prev=B("◀ 1",()=>Jump(slider.Value-1));var next=B("1 ▶",()=>Jump(slider.Value+1));
  var keep=B("Zachowaj A–B",()=>Cut((0,start),(end,o.Seconds)));
  var reset=B("Pełny zakres",()=>{start=0;end=o.Seconds;RefreshTime();});
  var drawer=B("Cięcia i miks",()=>ToggleTools?.Invoke(),"audio");
  var removed=L("Wycięte fragmenty",11,true,Amber);
  var mix=L("Miks eksportu  /  %",11,true,Amber);
  var undo=B("Cofnij zaznaczone",()=>{int i=list.SelectedIndex;if(i>=0){cuts.RemoveAt(i);list.Items.RemoveAt(i);RefreshTime();}});
  var channels=Stack(210);channels.Padding=Padding.Empty;
  for(int i=0;i<o.Audio.Length;i++){
   var n=N(draft?.Mix.ElementAtOrDefault(i)??(i==0?100:0),0,200);
   n.Width=60;n.Margin=new Padding(2,2,2,1);levels.Add(n);
   var name=TextL(o.Audio[i],112,26);name.Margin=new Padding(0,1,1,1);
   channels.Controls.Add(Row(name,n));
  }
  var note=TextL("0% wycisza. Przy miksie osobnych ścieżek ustaw B3 na 0%.",400,24);
  note.ForeColor=Color.LightSteelBlue;note.Font=new Font("Segoe UI",9);
  var saveMp4=B("Zapisz kopię MP4",()=>SaveCopy(0));
  var discord=B("Eksportuj na Discord",()=>SaveCopy((int)mb.Value));mb.Width=64;
  var save=(Glow)saveMp4;save.Kind="main";save.IconName="save";
  discord.Text="Na Discord";list.BackColor=Coal;list.Font=Face(9);
  Tools.Card=false;Tools.At(removed,6,0,-6,32);Tools.At(list,6,38,-6,92);
  Tools.At(undo,5,131,-5,38);Tools.At(mix,6,180,-5,35);
  channels.BackColor=Slate;Tools.At(channels,5,221,-4,-74);
  Tools.At(note,6,-71,-4,69);note.ForeColor=Muted;
  Tools.Arrange+=(w,h)=>{
   foreach(Control line in channels.Controls)line.Controls[0].Width=Tools.Px(Math.Max(85,w-98));
  };
  title.AutoEllipsis=true;time.Font=range.Font=Face(9);result.Font=Face(9);result.ForeColor=Muted;
  left.At(title,4,0,-135,34);left.At(drawer,-132,0,131,36);
  left.At(viewport,2,43,-2,-296);left.At(slider,0,-289,0,88);
  left.At(time,4,-199,-4,22);left.At(range,4,-176,-4,22);
  left.At(prev,0,-150,48,38);left.At(playback,50,-150,103,38);left.At(next,155,-150,48,38);
  left.At(first,-229,-150,114,38);left.At(last,-113,-150,111,38);
  left.At(trim,0,-108,135,38);left.At(keep,137,-108,135,38);left.At(reset,-129,-108,128,38);
  left.At(save,0,-66,179,41);left.At(discord,-240,-66,121,41);left.At(mb,-112,-56,69,28);left.At(L("MB",9,false,Muted),-37,-61,36,32);
  result.Text="Przeciągnij na pasku klatek lub kliknij z Shift (A) / Ctrl (B).";
  left.At(result,4,-25,-4,25);
  void Fit(){left.Fit();Tools.Fit();}
  if(draft!=null){slider.Value=draft.Position;mb.Value=draft.Limit;Cut(draft.Cuts.ToArray());start=draft.A;end=draft.B;}
  Fit();
  slider.ValueChanged+=(_,_)=>{RefreshTime();if(updating)return;version++;PauseVideo();wait.Stop();wait.Start();};wait.Tick+=(_,_)=>{wait.Stop();Preview();};
  Load+=(_,_)=>{Fit();RefreshTime();Preview();slider.LoadStrip(file,info.Seconds);};
 }
 protected override void Dispose(bool disposing){
  if(disposing&&!released){
   released=true;Tools.Dispose();playing=false;version++;clock.Stop();clock.Dispose();wait.Dispose();
   media.Stop();media.Close();host.Child=null;frame.Image?.Dispose();
  }
  base.Dispose(disposing);
 }

 List<(double a,double b)> Spans()=>Render.Keep(info.Seconds,cuts);
 async void Preview(){
  int id=++version;
  try{
   using var p=Process.Start(Cmd("ffmpeg","-v error -ss "+Render.Num(At)+" -i "+Q(file)+" -frames:v 1 -vf scale=680:-2 -f image2pipe -vcodec bmp pipe:1"));
   using var ms=new MemoryStream();var err=p.StandardError.ReadToEndAsync();await p.StandardOutput.BaseStream.CopyToAsync(ms);await p.WaitForExitAsync();if(id!=version)return;
   ms.Position=0;using var b=Image.FromStream(ms);frame.Image?.Dispose();frame.Image=new Bitmap(b);frame.BringToFront();host.Visible=false;
  }catch{if(id==version&&!IsDisposed)result.Text="Brak podglądu klatki";}
 }
 async void SaveCopy(int limit){
  if(busy)return;if(Spans().Count==0){Warn("Wycięto cały klip. Cofnij cięcie przed eksportem.");return;}PauseVideo();using var dlg=new SaveFileDialog{Filter="Film MP4|*.mp4",FileName=Path.GetFileNameWithoutExtension(file)+(limit>0?" Discord":" montaż")+".mp4",InitialDirectory=Path.GetDirectoryName(file)};
  if(dlg.ShowDialog()!=DialogResult.OK)return;if(File.Exists(dlg.FileName)){Warn("Wybierz nową nazwę.");return;}
  busy=true;result.Text="Trwa eksport…";
  try{await Render.Make(file,dlg.FileName,Spans(),levels.Select(x=>(int)x.Value).ToArray(),limit);result.Text="Zapisano "+Path.GetFileName(dlg.FileName);Exported?.Invoke();}
  catch(Exception e){Warn(e.Message);result.Text="Eksport przerwany";}finally{busy=false;}
 }
}
