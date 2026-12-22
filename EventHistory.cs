using System.Text;
using System.Text.RegularExpressions;

// State belongs to one game capture. Names are used only in memory.
sealed class EventHistory {
 sealed class Entry {
  public string Name;
  public long Last;
  public int Kind;
 }
 readonly List<Entry> seen=new();
 readonly List<Entry> uncertain=new();
 internal static string Clean(string s)=>new string(s.ToUpperInvariant().Replace('Ł','L').Normalize(NormalizationForm.FormD)
  .Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray());
 static string Name(string line){
  string t=Clean(line);
  var marker=Regex.Match(t,@"(?:GRACZA|RACZA|KILLED|ELIMINATED|DOWNED|KNOCKED(?: OUT)?|ZABIL[AE]S|POWALIL[AE]S|ZABIJASZ|ELIMINUJESZ|DOBIL[AE]S)\b");
  if(!marker.Success)return "";
  string tail=Regex.Split(t[(marker.Index+marker.Length)..].Trim(),@"\s+PRZ(?:\s|[YV])|PRZY\s+UZ|\b(?:PRZY|UZYCI\w*|WITH|BY|USING)\b")[0].Trim();
  tail=Regex.Replace(tail,@"^.{0,6}[\]\)]\s*","");
  tail=Regex.Replace(tail,@"^[^\w]*[\[(][A-Z0-9]{2,5}\s+","");
  tail=Regex.Replace(tail,@"^[\[(][^\s]{2,6}\s+","");
  tail=Regex.Split(tail,@"(?:PRZY\s*UZ|STRZALEM|STRZAL W|\(\d+\s*M\))")[0].Trim();
  string name=Regex.Replace(tail,@"[^\p{L}\d]","");
  if(Regex.IsMatch(name,@"^(?:KAR[9B]8K|AKM|M416|S12K|SCARL|AUG|MG3|ACE32|MP5K|VECTOR|MINI14)$")&&!tail.Contains(" "))return "";
  return name.Length is >=3 and <=24?name:"";
 }
 internal static bool Same(string a,string b){
  if(a==b)return true;
  if(a.Length>b.Length)(a,b)=(b,a);
  if(a.Length<5)return false;
  if(char.IsDigit(a[^1])&&char.IsDigit(b[^1])&&a[^1]!=b[^1])return false;
  // A damaged clan tag sometimes sticks to the nick.
  if(b.Length-a.Length is >=3 and <=6&&b.EndsWith(a,StringComparison.Ordinal))return true;
  if(a.Length>=10&&b.Length-a.Length is >=3 and <=6&&b.Contains(a[..8],StringComparison.Ordinal)&&b.IndexOf(a[..8],StringComparison.Ordinal)<=5)return true;
  int tolerance=a.Length>=8?2:1;
  if(b.Length-a.Length>tolerance)return false;
  int[] row=Enumerable.Range(0,b.Length+1).ToArray();
  for(int i=1;i<=a.Length;i++){
   int diag=row[0];row[0]=i;
   for(int j=1;j<=b.Length;j++){
    int old=row[j];row[j]=Math.Min(Math.Min(row[j-1],old)+1,diag+(a[i-1]==b[j-1]?0:1));diag=old;
   }
  }
  return row[^1]<=tolerance;
 }
 public IEnumerable<(int kind,string name)> Frame(string text,long now,bool deathConfirmed){
  seen.RemoveAll(e=>now-e.Last>=(e.Kind==4?45000:10000));
  uncertain.RemoveAll(e=>now-e.Last>1500);
  var lines=text.Split('\n',StringSplitOptions.RemoveEmptyEntries);
  var items=new List<(int kind,string name)>();
  foreach(string line in lines){
   int kind=Detect.Match(line);
   if(kind<0||kind==2&&!deathConfirmed)continue;
   items.Add((kind,kind<=1?Name(line):""));
  }
  foreach(var item in items.OrderBy(x=>x.name.Length==0)){
   var prior=seen.Where(e=>e.Kind==item.kind).ToList();
   var match=prior.FirstOrDefault(e=>Same(e.Name,item.name));
   if(item.name=="")match??=prior.LastOrDefault();
   else match??=prior.FirstOrDefault(e=>e.Name=="");
   if(match!=null){
    if(match.Name=="")match.Name=item.name;
    match.Last=now;continue;
   }
   // If a banner is still on screen a new name needs a second reading.
   // Repeated rows in the same frame are never a second observation.
   if(prior.Count>0&&item.name.Length>0){
    var candidate=uncertain.FirstOrDefault(e=>e.Kind==item.kind&&Same(e.Name,item.name));
    if(candidate==null){
     uncertain.Add(new Entry{Kind=item.kind,Name=item.name,Last=now});continue;
    }
    if(candidate.Last==now)continue;
    uncertain.Remove(candidate);
   }
   seen.Add(new Entry{Kind=item.kind,Name=item.name,Last=now});
   yield return item;
  }
 }
}
