using static Art;
using System.Text.RegularExpressions;

static class FFmpegSetup {
 static string Local=>Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static IEnumerable<string> Paths(){
  yield return Path.Combine(FFmpegInstaller.Folder,"ffmpeg.exe");
  yield return Path.Combine(AppContext.BaseDirectory,"ffmpeg.exe");
  foreach(string root in new[]{Local,Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)})
   yield return Path.Combine(root,"Microsoft","WinGet","Links","ffmpeg.exe");
  foreach(var target in new[]{EnvironmentVariableTarget.Process,EnvironmentVariableTarget.User,EnvironmentVariableTarget.Machine}){
   var paths=Environment.GetEnvironmentVariable("PATH",target)??"";
   foreach(var entry in paths.Split(';')){
    string folder=Environment.ExpandEnvironmentVariables(entry.Trim().Trim('"'));
    if(Path.IsPathFullyQualified(folder)&&!folder.StartsWith(@"\\"))
     yield return Path.Combine(folder,"ffmpeg.exe");
   }
  }
 }
 public static async Task<(string path,bool present)> Find(IEnumerable<string> paths=null){
  bool present=false;
  foreach(string file in (paths??Paths()).Distinct(StringComparer.OrdinalIgnoreCase)){
   if(!File.Exists(file))continue;
   present=true;
   try{
    using var p=Process.Start(Tool.Cmd(file,"-nostdin -hide_banner -h filter=gfxcapture"));
    using var timeout=new CancellationTokenSource(6500);
    using var stop=timeout.Token.Register(()=>{try{p.Kill();}catch{}});
    var output=p.StandardOutput.ReadToEndAsync();var errors=p.StandardError.ReadToEndAsync();
    await p.WaitForExitAsync().ConfigureAwait(false);
    await errors.ConfigureAwait(false);
    if(p.ExitCode==0&&Compatible(await output.ConfigureAwait(false)))return(file,true);
   }catch(Exception){}
  }
  return(null,present);
 }
 public static bool Compatible(string filters)=>filters.Contains("gfxcapture AVOptions:")&&
  new[]{"hwnd","monitor_idx","max_framerate","resize_mode","scale_aspect"}.All(option=>Regex.IsMatch(filters,@"(?m)^[ \t]+"+option+@"\s"));
 public static bool Ensure(){
  var status=Task.Run(()=>Find()).GetAwaiter().GetResult();
  if(status.path!=null){Tool.FFmpeg=status.path;Tool.QueueArg(8);return true;}
  using var gate=new FFmpegDialog(status.present,()=>Task.Run(()=>Find()),
   (progress,cancel)=>FFmpegInstaller.Install(FFmpegInstaller.Folder,progress,cancel));
  if(gate.ShowDialog()!=DialogResult.OK||gate.Selected==null)return false;
  Tool.FFmpeg=gate.Selected;Tool.QueueArg(8);return true;
 }
}
sealed class FFmpegDialog:PanelForm{
 readonly Func<Task<(string path,bool present)>> check;
 readonly Func<IProgress<string>,CancellationToken,Task> install;
 readonly Label status;
 readonly Glow download,recheck;
 readonly CancellationTokenSource stop=new();
 bool busy;
 public string Selected{get;private set;}
 public FFmpegDialog(bool present,Func<Task<(string path,bool present)>> check,Func<IProgress<string>,CancellationToken,Task> install){
  this.check=check;this.install=install;
  Text="VAR Clips";FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
  ClientSize=new Size(542,302);
  void Place(Control c,int x,int y,int w,int h){c.AutoSize=false;c.SetBounds(x,y,w,h);Controls.Add(c);}
  Place(L("VAR Clips",12,true,Amber),24,14,470,30);
  Place(L("Do nagrywania potrzebny jest FFmpeg",17,true,Color.White),22,46,506,43);
  string reason=present?"Wykryta wersja FFmpeg nie obsługuje nagrywania lub nie działa.":"Nie znaleziono FFmpeg.";
  Place(L(reason+" Kliknij „Pobierz”, aby automatycznie zainstalować najnowszą stabilną wersję z gyan.dev dla swojego konta Windows.",10,false,Soft),24,94,494,84);
  Place(status=L("Po instalacji VAR Clips uruchomi się automatycznie.",9,false,Amber),24,178,494,52);
  Place(download=B("Pobierz",()=>Run(true),"","main"),22,239,142,42);
  Place(recheck=B("Sprawdź ponownie",()=>Run(false)),174,239,192,42);
  var quit=B("Zakończ",()=>Close());Place(quit,376,239,142,42);
  CancelButton=quit;
  FormClosing+=(_,e)=>{
   if(!busy||Selected!=null||e.CloseReason!=CloseReason.UserClosing)return;
   e.Cancel=true;stop.Cancel();status.Text="Anuluję instalację…";
  };
 }
 async void Run(bool fetch){
  if(busy)return;
  busy=true;download.Enabled=recheck.Enabled=false;
  try{
   status.Text="Sprawdzam dostępność FFmpeg…";
   var found=await check();
   stop.Token.ThrowIfCancellationRequested();
   if(found.path==null&&fetch){
    var progress=new Progress<string>(s=>{if(!IsDisposed&&busy&&!stop.IsCancellationRequested)status.Text=s;});
    await install(progress,stop.Token);
    stop.Token.ThrowIfCancellationRequested();
    found=await check();
   }
   stop.Token.ThrowIfCancellationRequested();
   if(found.path!=null){Selected=found.path;DialogResult=DialogResult.OK;return;}
   status.Text="Nie wykryto działającego FFmpeg. Kliknij „Pobierz”, aby ponowić instalację.";
  }catch(OperationCanceledException){status.Text="Upłynął czas pobierania. Sprawdź połączenie i spróbuj ponownie.";}
   catch(InvalidDataException e){status.Text=e.Message;}
   catch(System.Net.Http.HttpRequestException e){status.Text="Nie udało się pobrać FFmpeg z gyan.dev. Sprawdź połączenie i kliknij „Pobierz”."+(e.StatusCode.HasValue?" HTTP "+(int)e.StatusCode:"");}
   catch(UnauthorizedAccessException){status.Text="Brak dostępu do folderu VAR Clips w LocalAppData.";}
   catch(IOException){status.Text="Nie można zapisać FFmpeg. Sprawdź wolne miejsce, uprawnienia i połączenie.";}
   catch(Exception){status.Text="Instalacja nie powiodła się. Kliknij „Pobierz”, aby spróbować ponownie.";}
  finally{
   busy=false;
   if(!IsDisposed){download.Enabled=recheck.Enabled=true;if(stop.IsCancellationRequested)Close();}
  }
 }
}
