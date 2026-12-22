using System.Text.RegularExpressions;

// A template is a guess about the lowest notification. It is not OCR text.
// In particular, "Gracz TY" and "gracza TY" share the same anchor.
sealed class HudReader {
 readonly Detect.DeathCheck deaths=new();
 int prior=-1;
 long last;
 int votes;
 long inactiveUntil=long.MinValue;

 public void Pause(long now){
  inactiveUntil=now+1500;
  prior=-1;votes=0;deaths.Confirm(false,0);
 }

 public IEnumerable<(int kind,string name)> Read(EventHistory history,string text,long now){
  if(text is "VAR_INACTIVE" or "VAR_SPECTATOR"){
   Pause(now);
   return Array.Empty<(int,string)>();
  }
  if(now<inactiveUntil&&Detect.Match(text)!=4)return Array.Empty<(int,string)>();
  string[] lines=text.Split('\n',StringSplitOptions.RemoveEmptyEntries);
  int hint=-1;
  if(lines.Length>0&&lines[0].StartsWith("VAR_HINT ")){
   hint=Detect.Match(lines[0]);
   lines=lines.Skip(1).ToArray();
  }
  var rows=new List<string>();
  bool victim=false,zone=false,own=false,outgoing=false;
  foreach(string line in lines){
   string t=EventHistory.Clean(line);
   string compact=Regex.Replace(t,@"[^\p{L}\d]","");
   int kind=Detect.Match(line);
   // The passive voice is significant even if OCR lost the beginning.
   if(Regex.IsMatch(t,@"\bGRACZ\s+(?!TY\b)\S+\s+ZOSTAL\b"))continue;
   if((kind==3&&compact.Contains("ZOSTAL"))||
      Regex.IsMatch(compact,@"(?:STAL|OSTAL).{0,6}RALIZOWAN|RALIZOWAN[YA].{0,6}STREF")){
    zone=true;continue;
   }
   // A dimmed elimination screen may split "ZABIŁ" and "gracza TY".
   // A verb alone needs a matching victim template and a second frame.
   if(hint==2&&kind!=0&&Regex.IsMatch(t,@"\bZAB[I1][LIT]\b")&&!compact.Contains("GRACZTY"))victim=true;
   if(kind==2||Regex.IsMatch(compact,@"(?:ZAB[IL1]*|RACZA)TY(?:PRZY|STRZ|$)|GRACZATY\b"))victim=true;
   if(kind==3||Regex.IsMatch(compact,@"LIZOWA[LIT]TY"))own=true;
   if(kind is 0 or 1||Regex.IsMatch(compact,@"GRACZTY(?:WRES|ZNEU|ZAB)"))outgoing=true;
   if(kind>=0)rows.Add(line);
   else if(hint is 0 or 1&&Regex.IsMatch(t,@"\bGRACZA\s+[\[(]\w{2,5}[\])]\s+\S+\s+(PRZY|\(\d+)")&&
           (hint==1?compact.Contains("LIZOWA"):compact.Contains("ZABI"))){
    // Only attach a partially read row when both verb and name boundary survived.
    rows.Add((hint==1?"GRACZ TY ZNEUTRALIZOWAL GRACZA ":"GRACZ TY ZABIL GRACZA ")+Regex.Split(t,@"\bGRACZA\s+").Last());
   }
  }
  if(zone)hint=3;
  else if(hint is 0 or 1&&(own||victim)&&!outgoing)hint=-1;
  else if(hint==3&&outgoing&&!own)hint=-1;
  else if(hint==2&&!victim)hint=-1;

  votes=hint==prior&&now>last&&now-last<=1500?votes+1:1;
  prior=hint;last=now;
  if(zone||hint==3&&votes>=(own?2:5))rows.Add("GRACZ X ZNEUTRALIZOWAL TY");
  if(hint==2&&victim)rows.Add("GRACZ X ZABIL GRACZA TY");
  // Allow different, unambiguous simultaneous notifications, including
  // a final kill followed immediately by the player's own death.
  if(hint is 0 or 1&&votes>=2&&!rows.Any(l=>Detect.Match(l)==hint)){
   string marker=hint==0?"GRACZ TY ZABIL GRACZA":"GRACZ TY ZNEUTRALIZOWAL GRACZA";
   rows.Add(marker);
  }
  if(!zone&&Detect.Match(string.Join("\n",lines))==4)rows.Add("CHICKEN DINNER");
  bool confirmed=deaths.Confirm(rows.Any(l=>Detect.Match(l)==2),now);
  return history.Frame(string.Join("\n",rows),now,confirmed);
 }
}
