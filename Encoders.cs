using static PanelForm;
static class VideoEncoders {
 public const string Cpu="libx264";
 static readonly string[] Families={"amf","nvenc","qsv"};
 static readonly string[] Formats={"h264","hevc","av1"};
 public static readonly string[] Candidates=Families.SelectMany(f=>Formats.Select(k=>k+"_"+f)).Append(Cpu).ToArray();
 public static string Format(string id)=>id?.Split('_')[0] switch{"hevc"=>"HEVC","av1"=>"AV1","h264" or Cpu=>"H.264",_=>"…"};
 public static string Label(string id)=>(id.Split('_').Last() switch{"amf"=>"AMD AMF","nvenc"=>"NVIDIA NVENC","qsv"=>"Intel Quick Sync",_=>"CPU"})+"   /   "+Format(id);
 public static string Args(string id,int fps,int rate,int preset=3){
  if(!Candidates.Contains(id))throw new Exception("Nieznany koder obrazu");
  string options=id.Split('_').Last() switch{
   "amf"=>"-quality speed","nvenc"=>$"-preset p{Math.Clamp(preset,1,7)} -tune ll -rc-lookahead 0",
   "qsv"=>"-preset veryfast -async_depth 1",_=>"-preset ultrafast -sc_threshold 0"};
  return $"-c:v {id} {options} -b:v {rate}M -g {fps} -bf 0 -force_key_frames "+Tool.Q("expr:gte(t,n_forced*1)");
 }
 public static string Pick(string saved,string[] ok){
  if(ok.Contains(saved))return saved;
  if(!string.IsNullOrEmpty(saved)&&ok.Contains(Cpu))return Cpu;
  return ok.FirstOrDefault(x=>x.StartsWith("h264_"))??ok.FirstOrDefault()??"";
 }
 public static async Task<string[]> Scan(int width,int height,int fps,int rate,CancellationToken cancel){
  var passed=new List<string>();
  foreach(var id in Candidates){
   cancel.ThrowIfCancellationRequested();
   try{
    string source=$"color=black:s={width}x{height}:r={fps},format=yuv420p";
    string args="-nostdin -hide_banner -loglevel error -xerror -f lavfi -i "+Tool.Q(source)+" -frames:v 4 "+Args(id,fps,rate)+" -movflags +frag_every_frame+empty_moov+default_base_moof -f mp4 pipe:1";
    using var p=Process.Start(Tool.Cmd("ffmpeg",args));
    p.StandardInput.Close();
    using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel);
    timeout.CancelAfter(5500);
    using var kill=timeout.Token.Register(()=>{try{p.Kill();}catch{}});
    var err=p.StandardError.ReadToEndAsync();
    using var data=new MemoryStream();
    await p.StandardOutput.BaseStream.CopyToAsync(data);
    await p.WaitForExitAsync();
    await err;
    if(!timeout.IsCancellationRequested&&p.ExitCode==0&&System.Text.Encoding.ASCII.GetString(data.ToArray()).Contains("mdat"))passed.Add(id);
   }catch(System.ComponentModel.Win32Exception e) when(e.NativeErrorCode==2){break;}
   catch(Exception) when(!cancel.IsCancellationRequested){}
  }
  return passed.ToArray();
 }
}
partial class MainForm {
 readonly CancellationTokenSource probing=new();
 ComboBox codec;
 string[] codecs=Array.Empty<string>();
 string activeCodec="";
 bool codecChosen;
 async Task DetectVideo(){
  Message("Sprawdzam dostępne kodery obrazu…");
  var token=probing.Token;
  try{
   var found=await Task.Run(()=>VideoEncoders.Scan(c.Width,c.Height,c.FPS,c.Rate,token),token);
   if(token.IsCancellationRequested||IsDisposed||closing)return;
   SetCodecs(found,VideoEncoders.Pick(c.Codec,found));
   string message=found.Length==0?"Brak działającego kodera. Sprawdź FFmpeg i ustawienia obrazu.":
    !string.IsNullOrEmpty(c.Codec)&&activeCodec!=c.Codec?"Zapisany koder jest niedostępny. Wybrano "+VideoEncoders.Label(activeCodec):
    "Koder obrazu • "+VideoEncoders.Label(activeCodec);
   Trace("Kodery • "+string.Join(", ",found)+" • wybrany "+activeCodec);
   Message(message);RefreshUI();
   if(found.Length>0&&!string.IsNullOrEmpty(c.Codec)&&activeCodec!=c.Codec)Report(message,true);
  }catch(OperationCanceledException){}
  catch(Exception e){if(!closing&&!IsDisposed)Message("Błąd wykrywania koderów • "+e.Message);}
 }
 void SetCodecs(string[] found,string selected){
  codecs=found;activeCodec=selected;codecChosen=false;
  codec.Items.Clear();
  codec.Items.AddRange(found.Length==0?new[]{"Brak dostępnych koderów"}:found.Select(VideoEncoders.Label).ToArray());
  codec.SelectedIndex=Math.Max(0,Array.IndexOf(found,selected));codec.Enabled=found.Length>0;
 }
}
