using static Art;
using System.Text.RegularExpressions;

static class FFmpegSetup {
 public const string Site="https://www.gyan.dev/ffmpeg/builds/#release-builds";
 const string InstallArgs="install --id Gyan.FFmpeg --exact --source winget --scope user --disable-interactivity";
 static string Local=>Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static string Manager=>Path.Combine(Local,"Microsoft","WindowsApps","winget.exe");
 public static bool Automatic=>File.Exists(Manager);
 static IEnumerable<string> Paths(){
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
 public static async Task Install(){
  using var p=Process.Start(Tool.Cmd(Manager,InstallArgs));
  p.StandardInput.Close();
  var output=p.StandardOutput.ReadToEndAsync();var errors=p.StandardError.ReadToEndAsync();
  await p.WaitForExitAsync().ConfigureAwait(false);
  await Task.WhenAll(output,errors).ConfigureAwait(false);
 }
 public static bool Ensure(){
  var status=Task.Run(()=>Find()).GetAwaiter().GetResult();
  if(status.path!=null){Tool.FFmpeg=status.path;return true;}
  using var gate=new FFmpegDialog(status.present,Automatic,()=>Task.Run(()=>Find()),Install,
   ()=>Process.Start(new ProcessStartInfo(Site){UseShellExecute=true}));
  if(gate.ShowDialog()!=DialogResult.OK||gate.Selected==null)return false;
  Tool.FFmpeg=gate.Selected;return true;
 }
}
sealed class FFmpegDialog:PanelForm{
 readonly Func<Task<(string path,bool present)>> check;
 readonly Func<Task> install;
 readonly Action open;
 readonly Label body,status;
 readonly Glow download,recheck;
 bool automatic,busy;
 public string Selected{get;private set;}
 public FFmpegDialog(bool present,bool manager,Func<Task<(string path,bool present)>> check,Func<Task> install,Action open){
  this.check=check;this.install=install;this.open=open;automatic=manager;
  Text="VAR Clips";FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
  ClientSize=new Size(542,302);
  void Place(Control c,int x,int y,int w,int h){c.AutoSize=false;c.SetBounds(x,y,w,h);Controls.Add(c);}
  Place(L("VAR Clips",12,true,Amber),24,14,470,30);
  Place(L("Do nagrywania potrzebny jest FFmpeg",17,true,Color.White),22,46,506,43);
  Place(body=L("",10,false,Soft),24,94,494,84);
  Place(status=L("",9,false,Amber),24,178,494,52);
  Place(download=B("Pobierz",()=>Run(true),"","main"),22,239,142,42);
  Place(recheck=B("Sprawdź ponownie",()=>Run(false)),174,239,192,42);
  var quit=B("Zakończ",()=>Close());Place(quit,376,239,142,42);
  CancelButton=quit;
  Describe(present);
 }
 void Describe(bool present){
  body.Text=(present?"Wykryta kopia FFmpeg nie działa lub nie obsługuje przechwytywania obrazu. ":"Nie znaleziono FFmpeg. ")+
   (automatic?"Kliknij „Pobierz”, aby pobrać i zainstalować pakiet Gyan.FFmpeg przez WinGet dla Twojego konta Windows.":
    "Kliknij „Pobierz”, aby otworzyć gyan.dev. Pobierz i rozpakuj wersję Release Full, a plik bin\\ffmpeg.exe skopiuj obok VAR-Clips.exe.");
  status.Text=automatic?"Po instalacji VAR Clips uruchomi się automatycznie.":"Po skopiowaniu pliku kliknij „Sprawdź ponownie”.";
 }
 async void Run(bool fetch){
  if(busy)return;
  busy=true;download.Enabled=recheck.Enabled=false;
  try{
   status.Text="Sprawdzam dostępność FFmpeg…";
   var found=await check();
   if(IsDisposed||Disposing)return;
   if(found.path==null&&fetch){
    if(!automatic){open();Describe(found.present);return;}
    status.Text="WinGet pobiera i instaluje FFmpeg. Zamknięcie okna nie przerwie instalacji.";
    try{await install();}catch(Exception){/* Verify the actual executable even if WinGet failed. */}
    if(IsDisposed||Disposing)return;
    found=await check();
    if(IsDisposed||Disposing)return;
    if(found.path==null)automatic=false;
   }
   if(found.path!=null){Selected=found.path;DialogResult=DialogResult.OK;return;}
   Describe(found.present);
   if(fetch)status.Text="WinGet nie ukończył instalacji. Wybierz „Pobierz”, aby otworzyć stronę pobierania.";
   else status.Text="Nadal brak działającego FFmpeg. Sprawdź lokalizację pliku i spróbuj ponownie.";
  }catch(Exception){if(!IsDisposed)status.Text="Sprawdź połączenie lub otwórz stronę www.gyan.dev/ffmpeg/builds/";}
  finally{busy=false;if(!IsDisposed)download.Enabled=recheck.Enabled=true;}
 }
}
