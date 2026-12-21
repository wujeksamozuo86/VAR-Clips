static class Games {
 static readonly Dictionary<string,string> known=new(StringComparer.OrdinalIgnoreCase){
  ["TslGame.exe"]="PUBG",["FarmingSimulator2025Game.exe"]="Farming Simulator 25",
  ["FarmingSimulator2025.exe"]="Farming Simulator 25",["PioneerGame.exe"]="ARC Raiders",
  ["PioneerGame-Win64-Shipping.exe"]="ARC Raiders",["ArcRaiders.exe"]="ARC Raiders",
  ["bf6.exe"]="Battlefield 6",["BF2042.exe"]="Battlefield 2042",["FC27.exe"]="EA SPORTS FC 27",
  ["forzahorizon6.exe"]="Forza Horizon 6",["cs2.exe"]="Counter-Strike 2",
  ["FortniteClient-Win64-Shipping.exe"]="Fortnite",["GTA5.exe"]="GTA V",
  ["VALORANT-Win64-Shipping.exe"]="VALORANT",["Cyberpunk2077.exe"]="Cyberpunk 2077"
 };
 public static string Folder(string exe){
  if(known.TryGetValue(exe,out var title))return title;
  var name=Path.GetFileNameWithoutExtension(exe).Trim(' ','.');
  return name.Length==0?"Inne":name;
 }
 [DllImport("user32.dll")]static extern int GetWindowThreadProcessId(IntPtr handle,out int pid);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 public static WindowItem Find(string names,bool discover){
  var allow=names.Split(';',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
  var windows=WindowItem.All();
  var explicitGame=windows.FirstOrDefault(w=>allow.Contains(w.Exe,StringComparer.OrdinalIgnoreCase));
  if(explicitGame!=null||!discover)return explicitGame;
  var front=GetForegroundWindow();
  return windows.FirstOrDefault(w=>w.Handle==front&&Recognized(w));
 }
 static bool Recognized(WindowItem w){
  if(known.ContainsKey(w.Exe))return true;
  try{
   GetWindowThreadProcessId(w.Handle,out int pid);
   using var process=Process.GetProcessById(pid);
   string path=process.MainModule.FileName;
   if(!path.Contains(@"\steamapps\common\",StringComparison.OrdinalIgnoreCase)&&
      !path.Contains(@"\Epic Games\",StringComparison.OrdinalIgnoreCase)&&
      !path.Contains(@"\XboxGames\",StringComparison.OrdinalIgnoreCase))return false;
   if(w.Exe.Contains("launcher",StringComparison.OrdinalIgnoreCase)||w.Exe.Contains("crash",StringComparison.OrdinalIgnoreCase))return false;
   var dir=Path.GetDirectoryName(path);
   return w.Exe.EndsWith("-Shipping.exe",StringComparison.OrdinalIgnoreCase)||
    Directory.Exists(Path.Combine(dir,Path.GetFileNameWithoutExtension(path)+"_Data"))&&File.Exists(Path.Combine(dir,"UnityPlayer.dll"));
  }catch{return false;}
 }
}

class MatchFilter {
 readonly int selected;
 readonly bool[] enabled;
 int mode;
 public MatchFilter(Config c){selected=c.PubgMode;enabled=c.Modes;}
 public string Label=>new[]{"Standard / nierozpoznany","Custom","IBR","Arcade"}[mode];
 public bool Accept(string text){
  if(selected>0)mode=selected-1;
  else{
   var s=text.ToUpperInvariant().Replace('\n',' ');
   if(s.Contains("INTENSE BATTLE ROYALE")||s.Contains("INTENSYWNE BATTLE ROYALE")||s.Contains("INTENSYWNY BATTLE ROYALE")||System.Text.RegularExpressions.Regex.IsMatch(s,@"\bIBR\b"))mode=2;
   else if(s.Contains("CUSTOM MATCH")||s.Contains("MECZ NIESTANDARDOWY")||s.Contains("GRA NIESTANDARDOWA"))mode=1;
   else if(s.Contains("TEAM DEATHMATCH")||s.Contains("TRYB ZRĘCZNOŚCIOWY")||s.Contains("ARCADE")&&mode!=2||s.Contains("TRYB ARKADOWY")&&mode!=2)mode=3;
   else if(s.Contains("NORMAL MATCH")||s.Contains("MECZ NORMALNY")||s.Contains("MECZ RANKINGOWY")||s.Contains("RANKED MATCH"))mode=0;
  }
  return enabled[mode];
 }
}

partial class MainForm {
 readonly Action<Config>[] loadTab=new Action<Config>[7];
 readonly Glow defaults;
 void ResetTab(){
  if(page==4){Switch(true);Library();return;}
  if(cap!=null)return;
  preview.Dispose();
  loadTab[page]?.Invoke(new Config());
  Message("Przywrócono wartości domyślne tej zakładki • kliknij Zastosuj.");
 }
 void ExportSettings(){
  using var file=new SaveFileDialog{Filter="Konfiguracja VAR Clips|*.json",FileName="VAR-Clips.json"};
  if(file.ShowDialog(this)!=DialogResult.OK)return;
  File.WriteAllText(file.FileName,JsonSerializer.Serialize(c,new JsonSerializerOptions{WriteIndented=true}));
  Message("Wyeksportowano zapisane ustawienia.");
 }
 internal static Config ParseSettings(string json){
  using var doc=JsonDocument.Parse(json);
  var x=doc.RootElement.Deserialize<Config>();
  if(x==null||x.Games==null||x.Tracks==null||x.Tracks.Count>5||
    x.Tracks.Any(t=>t==null||t.Id==null||t.Name==null||t.Level is <0 or >200)||
    x.Rules?.Length!=5||x.Rules.Any(r=>r==null||r.Before is <1 or >1800||r.After is <0 or >300)||
    x.Modes?.Length!=4||x.PubgMode is <0 or >4||x.NvPreset is <1 or >7||
    x.Profile is <0 or >5||x.Length is <1 or >3600||x.AudioOffsetMs is <-1000 or >1000||
    x.Width is <320 or >7680||x.Height is <240 or >4320||x.Width%2+x.Height%2!=0||
    x.FPS is <10 or >240||x.Rate is <1 or >300||!Path.IsPathFullyQualified(x.Folder)||!Path.IsPathFullyQualified(x.Cache)||
    !doc.RootElement.TryGetProperty("Rules",out _)||!doc.RootElement.TryGetProperty("Tracks",out _))
    throw new Exception("Nieprawidłowa konfiguracja VAR Clips.");
  x.Key=Shortcut.Format(Shortcut.Parse(x.Key));x.StartKey=Shortcut.Format(Shortcut.Parse(x.StartKey));x.FullKey=Shortcut.Format(Shortcut.Parse(x.FullKey));
  if(new[]{x.Key,x.StartKey,x.FullKey}.Distinct().Count()!=3)throw new Exception("Skróty muszą się różnić.");
  return x;
 }
 void ImportSettings(){
  using var file=new OpenFileDialog{Filter="Konfiguracja VAR Clips|*.json"};
  if(file.ShowDialog(this)!=DialogResult.OK)return;
  if(new FileInfo(file.FileName).Length>1048576)throw new Exception("Plik ustawień jest zbyt duży.");
  var x=ParseSettings(File.ReadAllText(file.FileName));
  foreach(int i in new[]{5,1,2,3})loadTab[i](x);
  Message("Wczytano • sprawdź foldery, urządzenia, autostart i koder. Kliknij Zastosuj.");
 }
}
