using System.Text;
using System.Text.RegularExpressions;
class Detect{
 internal static int Match(string input){
  string t=new string(input.ToUpperInvariant().Replace('Ł','L').Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray());
  t=Regex.Replace(t,@"\s+"," ").Replace("Y0U","YOU").Replace("K1LL","KILL").Replace("KlLL","KILL");
  if(Regex.IsMatch(t,@"\b(?:GRACZ\s+TY\s+)?ZOSTAL(?:ES)?\s*ZNEUTRALIZOWAN[YA]\b"))return 3;
  if(t=="VAR_SPECTATOR"||Regex.IsMatch(t,@"\b(?:ASYST\w*|ASSISTS?)\b"))return -1;
  if(Regex.IsMatch(t,@"MECZYK WYGRANY|KURCZAK PODANY|MECZYK MECZYK KURCZAK|KURCZAK OBIAD"))return 4;
  if(Regex.IsMatch(t,@"\bGRACZ\s+TY\s+ZG[I1]NA[LIT]\b"))return 2;
  if(Regex.IsMatch(t,@"\bGRACZ\s+TY\s+ZNEUTRALIZOWA[LIT]\b"))return 1;
  if(Regex.IsMatch(t,@"\bGRACZ\s+TY\s+(?:WRESZ\w{2,6}\s+)?ZAB[I1][LIT]\s+GRACZA\b"))return 0;
  if(Regex.IsMatch(t,@"\bZNEUTRALIZOWA[LIT]\s+(?:GRACZA\s+)?TY\b"))return 3;
  if(Regex.IsMatch(t,@"\bZAB[I1][LIT]\s+(?:GRACZA\s+)?TY\b"))return 2;
  if(Regex.IsMatch(t,@"CHICKEN DINNER|KURCZAK NA OBIAD|ZWYCIEZCA.*KURCZAK"))return 4;
  if(Regex.IsMatch(t,@"YOU (WERE|HAVE BEEN|ARE) (KNOCKED|DOWNED)|POWALONO CIE|POWALIL[A]? CIE|POWALA CIE|ZOSTAL[AES]+ POWALON|JESTES POWALON"))return 3;
  if(Regex.IsMatch(t,@"YOU (DIED|WERE KILLED|HAVE BEEN KILLED)|ZOSTAL[AES]+ ZABIT|ZABIL[A]? CIE|ZABITO CIE|ZABIJA CIE|NIE ZYJESZ|GINIESZ|ZG[I1]NAL[EAS]+"))return 2;
  if(Regex.IsMatch(t,@"\bYOU (HAVE )?(KNOCKED|DOWNED)|POWALIL[AE]S|POWALASZ"))return 1;
  if(Regex.IsMatch(t,@"\bYOU (HAVE |FINALLY )?(KILLED|ELIMINATED)|ZABIL[AE]S|ZABIJASZ|ELIMINUJESZ|WYELIMINOWAL[AE]S|DOBIL[AE]S"))return 0;
  return -1;
 }
 // Vote on consecutive, distinct OCR frames. Never time-block a genuine
 // death merely because the player just made a kill.
 internal sealed class DeathCheck{
  long? first;
  internal bool Confirm(bool victim,long now){
   if(!victim){first=null;return false;}
   bool ok=first.HasValue&&now-first.Value>0&&now-first.Value<=1800;
   first=now;return ok;
  }
 }
 public static async Task Watch(string folder,Action<int,string> hit,Action<string> state,CancellationToken cancel,HudFeed feed=null,MatchFilter filter=null){
  try{
    using var p=Process.Start(Tool.Cmd(Path.Combine(AppContext.BaseDirectory,"VAR-OCR.exe"),feed==null?Tool.Q(Path.Combine(folder,"ocr.jpg")):"--stream"));
    using var source=CancellationTokenSource.CreateLinkedTokenSource(cancel);
    var pump=feed?.Pump(p,state,source.Token)??Task.CompletedTask;
    try{
    using var reg=cancel.Register(()=>{try{p.Kill();}catch{}});
    var err=p.StandardError.ReadToEndAsync();var history=new EventHistory();int frames=0,events=0;string paused=null;
    var reader=new HudReader();
    state("OCR • oczekiwanie na obraz");
    while(await p.StandardOutput.ReadLineAsync(cancel) is string s){
     if(s=="READY"){state("OCR gotowy");continue;}
     string text=Encoding.UTF8.GetString(Convert.FromBase64String(s));frames++;
     if(filter!=null&&!filter.Accept(text)){
      if(frames%8==1)state("OCR • "+filter.Label+" • zapis wyłączony");
      continue;
     }
     // Avoid triggering on a single missing overlay during a spectator switch.
     long now=Environment.TickCount64;
     if(text is "VAR_SPECTATOR" or "VAR_INACTIVE"){
      reader.Pause(now);
      if(paused!=text)state(text=="VAR_SPECTATOR"?"OCR • obserwacja gracza":"OCR • mapa lub oczekiwanie");
      paused=text;continue;
     }
     paused=null;
     foreach(var item in reader.Read(history,text,now)){events++;hit(item.kind,item.name);}
     if(frames%8==1)state($"OCR • {(filter==null?"":filter.Label+" • ")}klatki {frames} • zdarzenia {events}");
    }
    if(!cancel.IsCancellationRequested){
     string detail=(await err).Trim();
     if(feed==null||!feed.Finished||detail.Length!=0)state("OCR niedostępny • "+detail);
    }
    }finally{source.Cancel();await pump;}
  }catch(OperationCanceledException){}catch(Exception e){if(!cancel.IsCancellationRequested)state(e.Message);}
 }
}
