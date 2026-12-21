using static Art;
using System.Drawing.Drawing2D;
partial class MainForm{
 readonly Pad studio=new(true),tools=new(true),browser=new(true);
 readonly ListBox films=new(){DrawMode=DrawMode.OwnerDrawFixed,IntegralHeight=false,BorderStyle=BorderStyle.None,BackColor=Slate,ForeColor=Color.White};
 bool grid;
 readonly Label countLabel=L("",9,false,Muted);
 readonly Glow back=B("Wróć do klipów",()=>{},"film");
 readonly ImageList covers=new(){ImageSize=new Size(144,81),ColorDepth=ColorDepth.Depth32Bit};
 readonly Dictionary<string,Draft> drafts=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,Info> metadata=new();
 readonly Dictionary<string,int> images=new();
 readonly Label hint=TextL("Wybierz klip z biblioteki",460,48);
 Editor editor;Glow details,thumbs;
 int opening;bool refreshing;string selectedFile;
 string ViewFile=>Path.Combine(Config.Root,"library-view.txt");
 void Files(){
  var pg=pages[4];pg.At(browser,0,0,259,0);pg.At(tools,0,0,259,0);tools.Visible=false;
  pg.At(studio,271,0,0,0);
  pg.Arrange+=(w,h)=>{
   int left=Math.Clamp((int)(w*.325),247,360);
   pg.Place(browser,0,0,left,h);pg.Place(tools,0,0,left,h);pg.Place(studio,left+12,0,w-left-12,h);
  };
  tools.At(back,10,9,-10,38);
  back.Click+=(_,_)=>ToolView(false);
  studio.Padding=new Padding(studio.Px(11));
  studio.At(hint,18,24,-15,70);hint.ForeColor=Muted;hint.TextAlign=ContentAlignment.MiddleCenter;
  details=browser.At(B("Szczegóły",()=>Switch(false)),9,11,108,38);
  thumbs=browser.At(B("Miniatury",()=>Switch(true)),120,11,-10,38);
  browser.At(countLabel,15,51,-11,27);
  browser.At(B("Zmień nazwę",Rename),9,-51,-102,41);
  var reload=browser.At(B("",Library,"reload"),-97,-51,41,41);help.SetToolTip(reload,"Odśwież klipy");
  var folder=browser.At(B("",()=>{Directory.CreateDirectory(c.Folder);Process.Start(new ProcessStartInfo(c.Folder){UseShellExecute=true});},"folder"),-53,-51,41,41);
  help.SetToolTip(folder,"Otwórz folder klipów");
  browser.At(films,7,82,-7,-60);films.DrawItem+=PaintFilm;
  films.DisplayMember="Text";
  films.MouseMove+=(_,e)=>{int i=films.IndexFromPoint(e.Location);var t=i<0?"":((ListViewItem)films.Items[i]).ToolTipText;if(help.GetToolTip(films)!=t)help.SetToolTip(films,t);};
  films.SelectedIndexChanged+=(_,_)=>{if(!refreshing&&films.SelectedIndex>=0)SelectMovie(Selected());};
  films.DoubleClick+=(_,_)=>{if(editor!=null&&editor.FilePath==selectedFile)editor.PlayPause();};
  pg.DpiChangedAfterParent+=(_,_)=>{studio.Padding=new Padding(studio.Px(11));Switch(grid,false);};
  bool initial=true;try{initial=File.ReadAllText(ViewFile)=="grid";}catch{}
  Switch(initial,false);
  VisibleChanged+=(_,_)=>{if(!Visible)editor?.PauseVideo();};
  FormClosed+=(_,_)=>{opening++;libraryId++;covers.Dispose();};
 }
 void ToolView(bool show){
  tools.Visible=show;browser.Visible=!show;if(show)tools.BringToFront();
 }
 void PaintFilm(object sender,DrawItemEventArgs e){
  if(e.Index<0||e.Index>=films.Items.Count)return;
  var item=(ListViewItem)films.Items[e.Index];var g=e.Graphics;var rect=e.Bounds;
  g.SmoothingMode=SmoothingMode.AntiAlias;int P(int i)=>browser.Px(i);
  bool selected=(e.State&DrawItemState.Selected)!=0;
  using var baseFill=new SolidBrush(Slate);g.FillRectangle(baseFill,rect);rect.Inflate(-P(2),-P(3));
  if(selected)Round(g,rect,P(9),Color.FromArgb(65,46,30),Amber,Color.FromArgb(45,37,29));
  int x=rect.X+P(9),y=rect.Y+P(6),right=rect.Right-P(6);
  if(grid){
   var area=new Rectangle(x,rect.Y+(rect.Height-P(50))/2,P(88),P(50));
   if(item.ImageIndex>=0&&item.ImageIndex<covers.Images.Count)covers.Draw(g,x,area.Y,area.Width,area.Height,item.ImageIndex);
   else{Round(g,area,P(5),Coal);Glyph(g,"film",new(x+P(34),area.Y+P(15),P(20),P(20)),Muted);}
   x+=P(96);
  }
  using var title=Face(9.5f,true);using var note=Face(8.5f);
  Txt(g,item.Text,title,new(x,y,right-x,P(23)),selected?Amber:Color.White);
  Txt(g,item.SubItems[1].Text,note,new(x,y+P(22),right-x,P(19)),Muted);
  string duration=item.SubItems[2].Text;
  if(duration.StartsWith("00:"))duration=duration[3..];
  Txt(g,duration+"  ·  "+item.SubItems[3].Text,note,new(x,y+P(42),right-x,P(19)),Soft);
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys key){
  if(page==4&&editor!=null&&films.ContainsFocus&&key==Keys.Space){editor.PlayPause();return true;}
  return base.ProcessCmdKey(ref msg,key);
 }
 void SwitchPage(){if(page==4)Library();else editor?.PauseVideo();}
 void Switch(bool thumbsView,bool remember=true){
  grid=thumbsView;details.Selected=!grid;thumbs.Selected=grid;
  films.ItemHeight=browser.Px(grid?85:77);films.Invalidate();
  if(!remember)return;
  try{Directory.CreateDirectory(Config.Root);File.WriteAllText(ViewFile,grid?"grid":"details");}catch{}
  Library();
 }
 void UnloadClip(){
  opening++;ToolView(false);
  if(editor==null)return;
  drafts[editor.FilePath]=editor.Snapshot();
  studio.Controls.Remove(editor);tools.Controls.Remove(editor.Tools);editor.Dispose();editor=null;tools.Arrange=null;
  tools.Arrange+=(w,h)=>tools.Place(back,10,9,w-20,38);
 }
 async void SelectMovie(string path){
  if(path==selectedFile&&editor!=null)return;
  if(editor?.Busy==true){Message("Poczekaj na zakończenie eksportu.");RestoreSelection();return;}
  UnloadClip();selectedFile=path;int ticket=opening;
  hint.Visible=true;hint.Text=path==null?"Brak klipów w tym folderze":"Wczytywanie klipu…";
  if(path==null)return;
  try{
   var data=await ReadInfo(new FileInfo(path));
   if(ticket!=opening||IsDisposed||closing)return;
   drafts.TryGetValue(path,out var draft);
   editor=new Editor(path,data,draft);
   editor.Exported=Library;editor.ToggleTools=()=>ToolView(!tools.Visible);
   hint.Visible=false;studio.Controls.Add(editor);tools.At(editor.Tools,9,55,-9,-9);
  }catch(Exception e){if(ticket==opening&&!IsDisposed){hint.Visible=true;hint.Text=e.Message;}}
 }
 void RestoreSelection(){
  refreshing=true;
  try{foreach(ListViewItem item in films.Items)if((string)item.Tag==selectedFile){films.SelectedItem=item;break;}}
  finally{refreshing=false;}
 }
 static string CacheKey(FileInfo f)=>f.FullName+"|"+f.LastWriteTimeUtc.Ticks+"|"+f.Length;
 async Task<Info> ReadInfo(FileInfo file){
  var key=CacheKey(file);
  if(metadata.TryGetValue(key,out var data))return data;
  return metadata[key]=await Info.Probe(file.FullName);
 }
 async Task Cover(FileInfo f,ListViewItem item,Info info,int id){
  string key=CacheKey(f);
  if(!images.TryGetValue(key,out int index)){
   var at=Render.Num(Math.Min(5,info.Seconds*.25));
   using var p=Process.Start(Tool.Cmd("ffmpeg","-v error -ss "+at+" -i "+Tool.Q(f.FullName)+" -an -frames:v 1 -vf scale=144:81:force_original_aspect_ratio=decrease,pad=144:81:-1:-1,format=bgr24 -f image2pipe -vcodec bmp pipe:1"));
   using var ms=new MemoryStream();var err=p.StandardError.ReadToEndAsync();
   await p.StandardOutput.BaseStream.CopyToAsync(ms);await p.WaitForExitAsync();await err;
   if(id!=libraryId||IsDisposed||ms.Length==0)return;
   ms.Position=0;using var bitmap=new Bitmap(ms);
   _=covers.Handle;index=covers.Images.Count;covers.Images.Add(bitmap);images[key]=index;
  }
  item.ImageIndex=index;
 }
 async void Library(){
  int id=++libraryId;
  try{
   var rows=Directory.Exists(c.Folder)?Directory.EnumerateFiles(c.Folder,"*.mp4",new EnumerationOptions{RecurseSubdirectories=true,MaxRecursionDepth=1,IgnoreInaccessible=true,AttributesToSkip=FileAttributes.ReparsePoint}).Select(p=>new FileInfo(p)).OrderByDescending(f=>f.CreationTime).ToList():new List<FileInfo>();
   refreshing=true;films.BeginUpdate();
   try{
    films.Items.Clear();
    foreach(var f in rows){
     var name=Path.GetFileNameWithoutExtension(f.Name);
     var item=new ListViewItem(new[]{name,f.CreationTime.ToString("dd.MM.yy HH:mm:ss"),"…",$"{f.Length/1048576d:0.0} MB"}){Tag=f.FullName,ToolTipText=name};
     if(images.TryGetValue(CacheKey(f),out int thumb))item.ImageIndex=thumb;
     films.Items.Add(item);
    }
   }finally{films.EndUpdate();refreshing=false;}
   var select=rows.FirstOrDefault(f=>f.FullName==selectedFile)??rows.FirstOrDefault();
   SelectMovie(select?.FullName);countLabel.Text="Liczba klipów   "+rows.Count;RestoreSelection();
   for(int i=0;i<rows.Count;i++){
    if(id!=libraryId||IsDisposed||closing)return;
    var item=(ListViewItem)films.Items[i];
    try{
     var data=await ReadInfo(rows[i]);
     if(id!=libraryId||IsDisposed||closing)return;
     var duration=TimeSpan.FromSeconds(data.Seconds).ToString(@"hh\:mm\:ss");
     item.SubItems[2].Text=duration;item.ToolTipText=item.Text+"   •   "+duration+"   •   "+item.SubItems[3].Text;
     if(grid)await Cover(rows[i],item,data,id);if(!IsDisposed&&id==libraryId)films.Invalidate(films.GetItemRectangle(i));
    }catch{if(id==libraryId&&!IsDisposed&&item.SubItems[2].Text=="…")item.SubItems[2].Text="–";}
   }
  }catch(Exception e){if(!IsDisposed)Message(e.Message);}
 }
 string Selected()=>films.SelectedItems.Count==0?throw new Exception("Wybierz klip"):((ListViewItem)films.SelectedItem).Tag.ToString();
 void Rename(){
  if(editor?.Busy==true)throw new Exception("Poczekaj na zakończenie eksportu.");
  editor?.PauseVideo();
  var path=Selected();using var d=new PanelForm{Text="Zmień nazwę",ClientSize=new(550,82)};var box=Box(Path.GetFileNameWithoutExtension(path),398);
  var ok=B("Zapisz",()=>d.DialogResult=DialogResult.OK);d.AcceptButton=ok;d.Controls.Add(Row(box,ok));if(d.ShowDialog()!=DialogResult.OK)return;
  string name=box.Text.Trim();if(name==""||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw new Exception("Nieprawidłowa nazwa");
  var dest=Path.Combine(Path.GetDirectoryName(path),name+".mp4");if(dest==path)return;
  UnloadClip();try{
   File.Move(path,dest);selectedFile=dest;
   if(drafts.Remove(path,out var draft))drafts[dest]=draft;
  }finally{Library();}
 }
}
