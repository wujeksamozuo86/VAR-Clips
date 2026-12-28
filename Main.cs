using static Art;
using Registry=Microsoft.Win32.Registry;
partial class MainForm:PanelForm{
 Config c; int page;
 readonly Pad shell=new(),rail=new();
 readonly Pad[] pages=Enumerable.Range(0,labels.Length).Select(_=>new Pad()).ToArray();
 readonly Glow[] links=new Glow[labels.Length];
 readonly Panel root=new(){AutoScroll=true};
 readonly Label state=TextL("",670),msg=TextL("",920),det=TextL("",840);
 readonly Label live=TextL("",928),sourceInfo=TextL("",930);
 Task sessionCleanup=Task.CompletedTask;
 static void Trace(string message){try{Directory.CreateDirectory(Config.Root);File.AppendAllText(Path.Combine(Config.Root,"session.log"),DateTime.Now.ToString("s")+" "+message+Environment.NewLine);}catch{}}
 void EndWatch(){var old=Interlocked.Exchange(ref watcher,null);if(old==null)return;old.Cancel();old.Dispose();}
 readonly Glow start,save,full,apply;
 readonly CheckBox armed=Check("Czekaj na grę",true);
 readonly ComboBox type=Combo(new[]{"Gra","Konkretne okno","Pulpit • monitor"},202),windows=Combo(Array.Empty<object>(),456);
 readonly List<Action> collect=new();
 readonly System.Windows.Forms.Timer tick=new(){Interval=30};
 readonly NotifyIcon tray;
 Shortcut[] shortcuts;Capture cap;WindowItem target;Screen screen;CancellationTokenSource watcher;
 int counter,libraryId,saves;bool closing,stopRequested;string sourceName="";DateTime retry;
 
 readonly Label heading=L("",20,true,Color.White);
 readonly ToolTip help=new(){AutoPopDelay=10000,InitialDelay=450,ReshowDelay=150};
 readonly CheckBox follow=Check("Miks B3 z VAR Mixera",false);
 readonly List<(TextBox name,CheckBox rec)> meters=new();
 NumericUpDown clipSeconds;
 ComboBox storeMode;
 readonly Pad buffer=new(true),soundCard=new(true),hero=new();
 readonly Glow changeSource;
 Image banner;
 const int InfoTab=6;
 static readonly string AppVersion=typeof(MainForm).Assembly.GetName().Version.ToString(3);
 static readonly string[] labels={"Nagrywanie","Dźwięk","Obraz","Zdarzenia","Biblioteka","Ustawienia","Info"};
 static readonly string[] symbols={"camera","audio","screen","bolt","film","settings","info"};
 static readonly int[] order={0,4,1,2,3,InfoTab,5};
 void ShowPage(int next){
  page=next;heading.Text=next switch{3=>"Zdarzenia w grach",InfoTab=>"O programie",_=>labels[next]};
  for(int i=0;i<pages.Length;i++){links[i].Selected=i==next;pages[i].Visible=i==next;}
  defaults.Visible=next!=InfoTab;if(next!=0)preview.Dispose();
  apply.Visible=next!=4&&next!=InfoTab; SwitchPage(); if(next==0){hero.Invalidate();buffer.Invalidate();soundCard.Invalidate();}
 }
 protected override void OnDpiChanged(DpiChangedEventArgs e){base.OnDpiChanged(e);FitShell();}
 void FitShell(){
  if(shell.Parent==null)return;
  var sz=new Size(Math.Max(shell.Px(990),root.ClientSize.Width),Math.Max(shell.Px(740),root.ClientSize.Height));
  if(shell.Size!=sz)shell.Size=sz;
  shell.Fit();
 }
 public MainForm(bool hidden,Config cfg){
  SuspendLayout();DoubleBuffered=true;c=cfg;Text="VAR Clips    /    "+AppVersion;ClientSize=new(1020,785);MinimumSize=new(740,500);
  AutoScroll=false;root.Dock=DockStyle.Fill;Controls.Add(root);root.Controls.Add(shell);shell.Size=ClientSize;
  using(var stream=typeof(MainForm).Assembly.GetManifestResourceStream("VAR.Banner"))
  using(var original=new Bitmap(stream))banner=new Bitmap(original);
  shell.At(rail,0,0,184,0);rail.BackColor=Color.FromArgb(21,22,26);
  rail.RenderArt=(g,z)=>{using var p=new Pen(Line);g.DrawLine(p,rail.Width-1,0,rail.Width-1,rail.Height);g.DrawLine(p,16*z,85*z,168*z,85*z);g.DrawLine(p,16*z,rail.Height-124*z,168*z,rail.Height-124*z);};
  using var iconStream=typeof(MainForm).Assembly.GetManifestResourceStream("VAR.Mark");
  using var iconImage=new Bitmap(iconStream);
  var mark=rail.At(new PictureBox{Image=new Bitmap(iconImage),SizeMode=PictureBoxSizeMode.Zoom},16,18,33,33);
  rail.At(L("VAR Clips",16,true,Color.White),56,11,122,44);
  rail.At(L("by OkiemTestera",9,false,Soft),16,51,108,25);
  var version=rail.At(L("v"+AppVersion,8.5f,true,Amber),124,51,47,25);
  version.TextAlign=ContentAlignment.MiddleRight;
  for(int slot=0;slot<order.Length;slot++){
   int i=order[slot];var b=B(labels[i],()=>ShowPage(i),symbols[i],"nav");b.Font=Face(11,true);
   links[i]=rail.At(b,9,i==5?-112:101+slot*61,166,53);
  }
  rail.At(B("Zakończ",Quit,"exit","nav"),9,-53,166,38);
  shell.At(heading,205,8,303,51);
  state.TextAlign=ContentAlignment.MiddleRight;state.Font=Face(10,true);shell.At(state,495,13,-21,42);
  foreach(var pg in pages){pg.Visible=false;shell.At(pg,204,70,-20,-107);}
  start=B("Uruchom bufor",Toggle,"play");save=B("Zapisz klip",()=>Clip(c.Length,"Klip"),"save","main");
  full=B("REC",Full,"rec","rec");apply=B("Zastosuj",()=>{Apply();Message("Ustawienia zapisane");RefreshUI();},"check");
  changeSource=B("Zmień źródło",()=>ShowPage(5),"screen");
  shell.RenderArt=(g,z)=>{using var p=new Pen(Line);g.DrawLine(p,184*z,shell.Height-98*z,shell.Width,shell.Height-98*z);};
  shell.At(start,204,-65,192,50);shell.At(save,-382,-65,235,50);shell.At(full,-137,-65,117,50);
  shell.At(apply,404,-65,142,50);
  defaults=B("Ustawienia domyślne",ResetTab,"reload");
  shell.At(defaults,505,14,195,39);
  shell.Arrange+=(w,h)=>shell.Place(state,705,13,w-726,42);
  state.TextChanged+=(_,_)=>help.SetToolTip(state,state.Text);
  save.Font=Face(11,true);full.Font=Face(11,true);
  shell.At(msg,208,-97,-20,30);msg.ForeColor=Muted;msg.Font=Face(9);
  msg.TextChanged+=(_,_)=>help.SetToolTip(msg,msg.Text);
  sourceInfo.TextChanged+=(_,_)=>help.SetToolTip(state,sourceInfo.Text);
  follow.Checked=c.Follow;
  Setup();Audio();Quality();EventPage();InfoPage();Files();Dashboard();UpdateKeys();
  root.ClientSizeChanged+=(_,_)=>FitShell();
  FormClosed+=(_,_)=>{help.Dispose();mark.Image.Dispose();banner.Dispose();};
  ShowPage(0);FitShell();ResumeLayout(true);
  tray=new NotifyIcon{Icon=Icon,Text="VAR Clips",Visible=true,ContextMenuStrip=new ContextMenuStrip()};
  tray.DoubleClick+=(_,_)=>ShowMain();tray.ContextMenuStrip.Items.Add("Otwórz VAR Clips",null,(_,_)=>ShowMain());tray.ContextMenuStrip.Items.Add("Zakończ",null,(_,_)=>Quit());
  Shown+=async (_,_)=>{if(hidden)Hide();tick.Start();await DetectVideo();};Resize+=(_,_)=>{if(WindowState==FormWindowState.Minimized)Hide();};
  FormClosing+=(_,e)=>{if(!closing&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Quit();}};
  FormClosed+=(_,_)=>{preview.Dispose();probing.Cancel();tick.Stop();tray.Dispose();EndWatch();cap?.Stop();};
  tick.Tick+=(_,_)=>Poll();RefreshUI();
 }
 public void Snapshot(string path){StartPosition=FormStartPosition.Manual;Location=new Point(-20000,-20000);Show();tick.Stop();Application.DoEvents();PerformLayout();using var bmp=new Bitmap(Width,Height);DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save(path);tray.Dispose();Hide();}
 internal void CheckClosed(){
  armed.Checked=false;StartPosition=FormStartPosition.Manual;Location=new Point(-20000,-20000);
  Show();tick.Stop();watcher=new();EndWatch();Quit();
  for(int n=0;n<100&&!IsDisposed;n++){Application.DoEvents();Thread.Sleep(10);}
  if(!IsDisposed||watcher!=null)throw new Exception("Zakończ");
 }
 void ShowMain(){Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;Activate();}
 async void Quit(){
  if(closing)return;
  if(editor?.Busy==true){Warn("Poczekaj na koniec eksportu.");return;}editor?.PauseVideo();closing=true;armed.Checked=false;tick.Stop();Enabled=false;
  try{if(cap!=null){Stop();try{await sessionCleanup;}catch{}}
   while(saves>0)await Task.Delay(150);
  }finally{await Task.Yield();if(!IsDisposed)Close();}
 }
 void Setup(){
  var pg=pages[5];var auto=Check("Uruchom przy logowaniu do Windows",c.Auto);
  armed.Checked=c.WaitForGame;
  var discover=Check("Rozpoznawaj gry",c.Discover);
  var group=Check("Foldery gier",c.GroupGames);
  var names=Box(c.Games,605);var folder=Box(c.Folder,582);var cache=Box(c.Cache,582);
  var length=clipSeconds=N(c.Length,1,3600);var storage=storeMode=Combo(new[]{"RAM","Dysk"},112,c.Disk?1:0);
  var key=Box(c.Key,115);var control=Box(c.StartKey,115);var rec=Box(c.FullKey,115);
  void Pick(TextBox b){using var d=new FolderBrowserDialog{InitialDirectory=b.Text};if(d.ShowDialog()==DialogResult.OK)b.Text=d.SelectedPath;}
  void Fill(){
   windows.Items.Clear();windows.Enabled=type.SelectedIndex!=0;
   if(type.SelectedIndex==1)windows.Items.AddRange(WindowItem.All().ToArray());
   if(type.SelectedIndex==2)windows.Items.AddRange(Screen.AllScreens.Select((s,i)=>(object)($"{i+1}     {s.DeviceName}     {s.Bounds.Width} × {s.Bounds.Height}")).ToArray());
   if(windows.Items.Count>0)windows.SelectedIndex=0;
  }
  type.SelectedIndexChanged+=(_,_)=>Fill();Fill();
  var inputs=pg.At(new Pad(true),0,0,0,236);
  inputs.At(L("Źródło i uruchamianie",12,true,Color.White),20,10,345,34);
  inputs.At(type,20,56,180,30);inputs.At(windows,212,56,-136,30);inputs.At(B("Odśwież",Fill,"reload"),-126,50,109,38);
  inputs.At(armed,20,98,172,34);inputs.At(discover,195,98,202,34);inputs.At(auto,401,98,-12,34);
  inputs.At(L("Gry • EXE"),20,145,98,27);inputs.At(names,120,146,-150,28);
  inputs.At(B("Dodaj grę",()=>{using var d=new OpenFileDialog{Filter="Aplikacja|*.exe"};if(d.ShowDialog()==DialogResult.OK)names.Text=(names.Text+"; "+Path.GetFileName(d.FileName)).Trim(' ',';');},"game"),-140,139,123,37);
  inputs.At(L("Lista EXE ma pierwszeństwo. Rozpoznawanie obejmuje też znane gry i wybrane gry ze sklepów.",9,false,Muted),20,183,-15,33);
  var files=pg.At(new Pad(true),0,250,0,183);
  files.At(group,20,10,180,35);
  files.At(L("Czas klipu (s)"),212,13,107,30);files.At(length,325,15,85,30);
  files.At(L("Pamięć"),-242,13,80,30);files.At(storage,-153,13,132,30);
  files.At(L("Folder klipów"),20,62,132,29);files.At(folder,161,65,-139,30);
  files.At(B("Wybierz",()=>Pick(folder),"folder"),-126,58,108,38);
  files.At(L("Folder bufora"),20,117,131,31);files.At(cache,161,120,-139,30);
  var cachePick=files.At(B("Wybierz",()=>Pick(cache),"folder"),-126,113,108,38);
  void AdjustCache(){cache.Enabled=cachePick.Enabled=storage.SelectedIndex==1;}
  storage.SelectedIndexChanged+=(_,_)=>AdjustCache();AdjustCache();
  var keys=pg.At(new Pad(true),0,447,0,0);
  keys.At(B("Eksportuj zapisane",ExportSettings),-347,3,179,34);
  keys.At(B("Importuj",ImportSettings),-160,3,140,34);
  keys.At(L("Skróty globalne",12,true,Color.White),20,5,275,32);
  string[] hints={"Zapis klipu","Start / stop bufora","Pełne nagranie"};
  for(int j=0;j<3;j++){
   var box=new[]{key,control,rec}[j];int x=20+j*244;Shortcut.Bind(box);
   keys.At(L(hints[j],9,false,Muted),x,38,235,24);keys.At(box,x,64,218,26);
  }
  keys.At(L("Kliknij pole i naciśnij kombinację, np. Ctrl+T. Zatwierdź przyciskiem Zastosuj.",9,false,Muted),20,96,-16,26);
  loadTab[5]=x=>{
   auto.Checked=x.Auto;armed.Checked=x.WaitForGame;discover.Checked=x.Discover;group.Checked=x.GroupGames;
   names.Text=x.Games;folder.Text=x.Folder;cache.Text=x.Cache;length.Value=x.Length;storage.SelectedIndex=x.Disk?1:0;
   key.Text=x.Key;control.Text=x.StartKey;rec.Text=x.FullKey;type.SelectedIndex=0;
  };
  loadTab[0]=x=>{length.Value=x.Length;storage.SelectedIndex=x.Disk?1:0;follow.Checked=x.Follow;type.SelectedIndex=0;armed.Checked=x.WaitForGame;};
  collect.Add(()=>{
   c.WaitForGame=armed.Checked;c.Discover=discover.Checked;c.GroupGames=group.Checked;
   c.Auto=auto.Checked;c.Games=names.Text;c.Folder=Path.GetFullPath(folder.Text);c.Cache=Path.GetFullPath(cache.Text);c.Length=(int)length.Value;c.Disk=storage.SelectedIndex==1;
   c.Key=key.Text.Trim();c.StartKey=control.Text.Trim();c.FullKey=rec.Text.Trim();
   if(c.Games.Split(';').Where(x=>x.Trim()!="").Any(x=>!x.Trim().EndsWith(".exe",StringComparison.OrdinalIgnoreCase)))throw new Exception("Wpisz nazwy plików EXE.");
   if(!Path.IsPathFullyQualified(folder.Text)||c.Disk&&!Path.IsPathFullyQualified(cache.Text))throw new Exception("Wybierz pełną ścieżkę folderu.");
  });
 }
 readonly LevelPreview preview=new();
 Func<Track[]> previewTracks;
 void Audio(){
  var pg=pages[1];Mixer mixer=new();List<Device> devices=new();
  try{mixer=Mixer.Read();devices=Device.List();}catch(Exception e){Message("Audio • "+e.Message);}
  var reload=new List<Action<Track>>();
  void RefreshSources(){
   devices=Device.List();devices.AddRange(AudioApps.List());
  }
  try{devices.AddRange(AudioApps.List());}catch(Exception e){Message(e.Message);}
  pg.At(B("Odśwież źródła",()=>{
   RefreshSources();foreach(var read in reload)read(null);
  },"reload"),-455,0,180,43);
  pg.At(follow,0,0,270,43);
  var tracks=pg.At(new Pad(true),0,56,0,385);
  tracks.At(L("Ścieżki nagrania",12,true,Color.White),18,10,350,34);
  string[] headers={"Zapis","Nazwa","Urządzenie","Sygnał","Poziom %","Miks"};
  int[] starts={18,84,210,-276,-180,-83};
  for(int j=0;j<6;j++)tracks.At(L(headers[j],9,true,Muted),starts[j],53,j==0?62:87,27);
  var all=new List<Func<Track>>();ComboBox gamePicker=null;
  string[] names={"Gra","Discord","Mikrofon","Muzyka","System"};
  for(int i=0;i<5;i++){
   var t=c.Tracks.ElementAtOrDefault(i)??new Track{Name=names[i]};
   var opts=devices.Prepend(new Device("","Wybierz urządzenie")).ToList();
   if(t.Id!=""&&!opts.Any(d=>d.Id==t.Id))opts.Add(new(t.Id,"Niedostępne • "+t.Name));
   int index=opts.FindIndex(d=>d.Id==t.Id);
   if(t.Id==""&&c.Tracks.Count==0){
    index=opts.FindIndex(d=>i switch{
     0=>d.Out&&d.Name.Contains("CABLE Input",StringComparison.OrdinalIgnoreCase),
     1=>d.Out&&d.Name.Contains("CABLE-D Input",StringComparison.OrdinalIgnoreCase),
     2=>mixer.Inputs.TryGetValue(d.Id,out var f)&&f.Name.Contains("Mikrofon",StringComparison.OrdinalIgnoreCase),
     _=>false});index=Math.Max(0,index);
   }
   var pick=Combo(opts.ToArray(),380,index);var rec=Check("REC",t.Rec);
   var name=Box(t.Name,115);var post=Combo(new[]{"PRE","POST"},112,t.Post?1:0);var mix=Check("B3",t.Mix);var level=N(t.Level,0,200);
   int y=93+i*56;rec.Text=mix.Text="";rec.AccessibleName="Zapis "+names[i];mix.AccessibleName="Miks "+names[i];
   tracks.At(rec,18,y-3,49,32);tracks.At(name,84,y,115,31);tracks.At(pick,210,y-2,-290,31);pick.DropDownWidth=480;
   tracks.At(post,-276,y-2,80,31);tracks.At(level,-180,y,76,31);tracks.At(mix,-83,y-3,46,32);
   void AdjustMix(object sender,EventArgs args)=>mix.Enabled=!follow.Checked&&rec.Checked;
   rec.CheckedChanged+=AdjustMix;
   follow.CheckedChanged+=AdjustMix;AdjustMix(null,null);
   string original=names[i];
   reload.Add(value=>{
    string id=value?.Id??((Device)pick.SelectedItem).Id;
    if(value!=null){
     if(value.Name==""&&id=="")value=new Track{Name=original};
     name.Text=value.Name;rec.Checked=value.Rec;post.SelectedIndex=value.Post?1:0;mix.Checked=value.Mix;level.Value=value.Level;
    }
    pick.Items.Clear();pick.Items.Add(new Device("","Wybierz urządzenie"));pick.Items.AddRange(devices.ToArray());
    if(!pick.Items.Cast<Device>().Any(d=>d.Id==id))pick.Items.Add(new Device(id,"Niedostępne • "+(AudioApps.IsApp(id)?id[4..]:name.Text)));
    pick.SelectedIndex=pick.Items.Cast<Device>().ToList().FindIndex(d=>d.Id==id);
   });
   meters.Add((name,rec));if(i==0)gamePicker=pick;
   all.Add(()=>new(){Name=name.Text,Id=((Device)pick.SelectedItem).Id,Rec=rec.Checked,Post=post.SelectedIndex==1,Mix=mix.Checked,Level=(int)level.Value});
  }
  pg.At(L("Włącz zapis dla każdej potrzebnej ścieżki. Pierwszą ścieżką pliku jest miks. Gdy wybierzesz B3, aplikacja pobierze przypisania z VAR Mixera. PRE pomija suwak głośności, POST uwzględnia jego położenie.",10,false,Muted),7,445,-9,66);
  var offset=N(Math.Clamp(c.AudioOffsetMs,-1000,1000),-1000,1000);
  previewTracks=()=>all.Select(read=>read()).Where(t=>t.Rec).ToArray();
  loadTab[1]=x=>{
   follow.Checked=x.Follow;offset.Value=x.AudioOffsetMs;
   for(int i=0;i<reload.Count;i++)reload[i](x.Tracks.ElementAtOrDefault(i)??new Track());
  };
  offset.Increment=10;
  pg.At(L("Korekta dźwięku (ms)",10,true),8,519,165,34);
  pg.At(offset,171,524,89,29);
  pg.At(L("0 = automatyczna synchronizacja. Minus przyspiesza dźwięk, plus go opóźnia.",9,false,Muted),276,512,-6,51);
  var detectAudio=B("Znajdź wyjście audio PUBG",()=>{
   string id=GameAudio.Find();
   if(id==null){Warn("Nie znaleziono aktywnej sesji audio TslGame. Uruchom PUBG i odtwórz dźwięk gry.");return;}
   int i=gamePicker.Items.Cast<Device>().ToList().FindIndex(d=>d.Id==id);
   if(i<0){Warn("Odśwież urządzenia przez ponowne uruchomienie VAR Clips.");return;}
   gamePicker.SelectedIndex=i;Message("Wskazano wyjście PUBG • sprawdź REC i zastosuj ustawienia.");
  },"head");pg.At(detectAudio,-262,0,262,43);
  collect.Add(()=>{
   c.AudioOffsetMs=(int)offset.Value;
   c.Follow=follow.Checked;c.Tracks=all.Select(f=>f()).ToList();
   var active=c.Tracks.Where(t=>t.Rec).ToArray();
   if(active.Any(t=>t.Id==""||!AudioApps.IsApp(t.Id)&&!devices.Any(d=>d.Id==t.Id)))throw new Exception("Wybierz dostępne urządzenie dla każdego REC.");
   if(active.Select(t=>t.Id).Distinct().Count()!=active.Length)throw new Exception("To samo Źródło ma dwa aktywne REC.");
   if(c.Follow&&active.Length>0&&!active.Any(t=>Mixer.Read().Inputs.GetValueOrDefault(t.Id)?.B3==true))throw new Exception("Brak trasy B3 w mikserze. Ustaw ją lub wybierz ręczny miks.");
  });
 }
 void Quality(){
  var pg=pages[2];var profiles=Combo(new[]{"Ekonomiczny","Standard","Wysoki","Bardzo wysoki","Płynny","Własny"},260,c.Profile);
  var w=N(c.Width,320,7680);var h=N(c.Height,240,4320);var fps=N(c.FPS,10,240);var rate=N(c.Rate,1,300);
  codec=Combo(new[]{"Sprawdzanie koderów…"},275);codec.Enabled=false;
  codec.SelectionChangeCommitted+=(_,_)=>codecChosen=true;
  bool setting=false;void Estimate(){estimate.Text=$"Sam obraz dla {clipSeconds.Value} s zajmie około {(double)rate.Value*(int)clipSeconds.Value/8:0} MB. Reguły zdarzeń mogą wydłużyć bufor.";}
  profiles.SelectedIndexChanged+=(_,_)=>{int i=profiles.SelectedIndex;if(i>=5)return;setting=true;w.Value=i<2?1920:2560;h.Value=i<2?1080:1440;fps.Value=i==4?120:60;rate.Value=new[]{12,25,30,50,70}[i];setting=false;Estimate();};
  foreach(var n in new[]{w,h,fps,rate})n.ValueChanged+=(_,_)=>{if(!setting)profiles.SelectedIndex=5;Estimate();};
  var profile=pg.At(new Pad(true),0,0,0,180);
  profile.At(L("Profil jakości",13,true,Color.White),24,14,280,43);
  profile.At(L("Ustawienie",10,false,Muted),24,65,215,30);
  profile.At(profiles,24,103,309,35);profile.At(L("Koder obrazu",10,false,Muted),365,65,245,30);profile.At(codec,365,103,-25,35);
  var video=pg.At(new Pad(true),0,196,0,301);
  var sizes=new[]{(1280,720),(1600,900),(1920,1080),(1920,1200),(2560,1440),(2560,1600),(2560,1080),(3440,1440),(3840,2160)};
  int Resolution()=>Array.FindIndex(sizes,s=>s.Item1==w.Value&&s.Item2==h.Value)+1;
  var size=Combo(sizes.Select(s=>$"{s.Item1} × {s.Item2}").Prepend("Własna").ToArray(),220,Resolution());
  size.SelectionChangeCommitted+=(_,_)=>{
   int slot=size.SelectedIndex;
   if(slot==0){w.Focus();return;}
   var (width,height)=sizes[slot-1];w.Value=width;h.Value=height;
  };
  w.ValueChanged+=(_,_)=>size.SelectedIndex=Resolution();h.ValueChanged+=(_,_)=>size.SelectedIndex=Resolution();
  var nv=Combo(new[]{"P1 • Najszybszy","P2","P3 • Szybki","P4 • Zrównoważony","P5","P6","P7 • Najwyższa jakość"},260,c.NvPreset-1);
  nv.Enabled=false;
  codec.SelectedIndexChanged+=(_,_)=>nv.Enabled=codec.SelectedIndex>=0&&codecs.ElementAtOrDefault(codec.SelectedIndex)?.EndsWith("_nvenc")==true;
  video.At(L("Rozdzielczość"),24,150,184,30);video.At(size,24,185,240,32);
  video.At(L("Preset NVIDIA NVENC"),365,150,285,30);video.At(nv,365,185,-25,32);
  loadTab[2]=x=>{
   profiles.SelectedIndex=x.Profile;setting=true;w.Value=x.Width;h.Value=x.Height;fps.Value=x.FPS;rate.Value=x.Rate;setting=false;
   nv.SelectedIndex=x.NvPreset-1;
   if(codecs.Length>0){codec.SelectedIndex=Array.IndexOf(codecs,VideoEncoders.Pick(x.Codec,codecs));codecChosen=true;}
  };
  video.At(L("Parametry wyjściowe",13,true,Color.White),24,14,390,40);
  string[] pars={"Szerokość","Wysokość","FPS","Bitrate (Mb/s)"};
  for(int i=0;i<4;i++){int x=24+i*180;video.At(L(pars[i],10,false,Muted),x,68,155,27);video.At(new[]{w,h,fps,rate}[i],x,105,144,31);}
  video.At(estimate,24,232,-20,51);estimate.ForeColor=Amber;
  pg.At(L("W grze wybierz okno bez ramek, aby ograniczyć ryzyko zatrzymania obrazu po Alt+Tab.",10,false,Muted),8,500,-5,50);
  clipSeconds.ValueChanged+=(_,_)=>Estimate();
  Estimate();collect.Add(()=>{c.NvPreset=nv.SelectedIndex+1;c.Width=(int)w.Value;c.Height=(int)h.Value;c.FPS=(int)fps.Value;c.Rate=(int)rate.Value;c.Profile=profiles.SelectedIndex;if(codecChosen||string.IsNullOrEmpty(c.Codec)||codecs.Contains(c.Codec))c.Codec=codecs[codec.SelectedIndex];if(c.Width%2+c.Height%2>0)throw new Exception("Wymiary muszą być parzyste.");Estimate();});
 }
 readonly Label estimate=TextL("",910,50);
 void EventPage(){
  var pg=pages[3];int detector=c.Detector;
  var strip=pg.At(new Pad(),0,0,0,95);
  strip.RenderArt=(g,z)=>{
   int w=strip.Width,h=strip.Height;
   if(w<strip.Px(400))return;
   var area=new Rectangle(w-strip.Px(401),0,strip.Px(401),h);
   var state=g.Save();
   using var clip=Curve(area,strip.Px(12));g.SetClip(clip);
   g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
   g.DrawImage(banner,new Rectangle(area.X,(h-area.Width/3)/2,area.Width,area.Width/3));
   using var fade=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(area.X,0,area.Width/2,h),Ink,Color.Transparent,0f);
   g.FillRectangle(fade,area.X,0,area.Width/2,h);g.Restore(state);
  };
  var buttons=new Glow[2];
  void PickMethod(int value){
   detector=value;
   for(int i=0;i<buttons.Length;i++)buttons[i].Selected=i==value;
   strip.Invalidate();
  }
  strip.At(L("PUBG  /  Wykrywanie zdarzeń",11,true,Color.White),16,5,320,34).BackColor=Ink;
  for(int j=0;j<buttons.Length;j++){
   int idx=j;
   buttons[j]=strip.At(B(new[]{"Wyłączone","OCR"}[j],()=>PickMethod(idx)),12+j*118,42,112,39);
  }
  PickMethod(c.Detector);

  var rules=pg.At(new Pad(true),0,105,0,317);
  string[] cols={"Zdarzenie","Przed (s)","Po (s)","Długość klipu"};
  string[] titles={"Zabójstwo","Powalenie przeciwnika","Śmierć","Moje powalenie","Wygrany mecz"};
  int[] x={23,303,433,567};
  for(int j=0;j<4;j++)rules.At(L(cols[j],10,true,Muted),x[j],8,130,34);
  var mode=Combo(new[]{"Auto • OCR","Standard","Custom","IBR","Arcade"},182,c.PubgMode);
  pg.At(mode,6,439,166,32);
  var toggles=new CheckBox[4];
  for(int j=0;j<4;j++)toggles[j]=pg.At(Check(new[]{"Standard*","Custom","IBR","Arcade"}[j],c.Modes[j]),183+j*140,435,138,37);
  var restoreRules=new List<Action<Rule>>();
  loadTab[3]=x=>{
   PickMethod(x.Detector);mode.SelectedIndex=x.PubgMode;
   for(int j=0;j<4;j++)toggles[j].Checked=x.Modes[j];
   for(int j=0;j<5;j++)restoreRules[j](x.Rules[j]);
  };
  collect.Add(()=>{c.Detector=detector;c.PubgMode=mode.SelectedIndex;c.Modes=toggles.Select(t=>t.Checked).ToArray();});
  for(int i=0;i<5;i++){
   var rule=c.Rules[i];var on=Check("",rule.On);var pre=N(rule.Before,1,1800);var post=N(rule.After,0,300);
   int y=46+i*52;var title=rules.At(L(titles[i],11,true),23,y,263,34);
   rules.At(pre,303,y+4,93,30);rules.At(post,433,y+4,93,30);
   var sum=rules.At(L("",11,true),567,y,105,34);rules.At(on,-76,y,56,36);
   on.AccessibleName=titles[i];title.Click+=(_,_)=>on.Checked=!on.Checked;title.Cursor=Cursors.Hand;
   void Update(object sender,EventArgs e){
    sum.Text=(pre.Value+post.Value)+" s";pre.Enabled=post.Enabled=on.Checked;
    sum.ForeColor=on.Checked?Amber:Muted;title.ForeColor=on.Checked?Soft:Muted;
   }
   on.CheckedChanged+=Update;pre.ValueChanged+=Update;post.ValueChanged+=Update;Update(null,null);
   restoreRules.Add(x=>{on.Checked=x.On;pre.Value=x.Before;post.Value=x.After;});
   collect.Add(()=>{rule.On=on.Checked;rule.Before=(int)pre.Value;rule.After=(int)post.Value;});
  }
  pg.At(L("* Standard obejmuje nierozpoznane mecze. Jeśli OCR pomyli tryb, wybierz go ręcznie.",9,false,Muted),6,473,-8,32);
  pg.At(det,6,-52,-178,47);det.ForeColor=Amber;
  var test=B("Test zdarzenia",()=>{
   if(cap==null||watcher==null||cap.Count<1)throw new Exception("Uruchom bufor i poczekaj na obraz.");
   int idx=Array.FindIndex(c.Rules,r=>r.On);if(idx<0)throw new Exception("Zaznacz zdarzenie w PUBG.");
   Event(idx,cap,watcher.Token,true);
  },"bolt");
  pg.At(test,-172,-52,172,46);
 }
 void UpdateKeys(){
  c.Key=Shortcut.Format(Shortcut.Parse(c.Key));c.StartKey=Shortcut.Format(Shortcut.Parse(c.StartKey));c.FullKey=Shortcut.Format(Shortcut.Parse(c.FullKey));
  var keys=new[]{c.Key,c.StartKey,c.FullKey};if(keys.Distinct(StringComparer.OrdinalIgnoreCase).Count()<3)throw new Exception("Skróty muszą się różnić.");
  shortcuts=keys.Select(k=>new Shortcut(k)).ToArray();
 }
 internal static void SyncStartup(string exe,bool enabled,Func<string> read,Action<string> write,Action remove){
  string current=read();
  if(!enabled){if(current!=null)remove();return;}
  string command=Tool.Q(exe)+" --tray";
  if(!string.Equals(current,command,StringComparison.OrdinalIgnoreCase))write(command);
 }
 static void RegisterStartup(bool enabled){
  const string key=@"Software\Microsoft\Windows\CurrentVersion\Run",name="VAR Clips";
  string exe=Path.Combine(AppContext.BaseDirectory,"VAR-Clips.exe");
  if(enabled&&!File.Exists(exe))throw new FileNotFoundException("Brak VAR-Clips.exe. Rozpakuj całą paczkę.");
  SyncStartup(exe,enabled,
   ()=>{using var r=Registry.CurrentUser.OpenSubKey(key);return r?.GetValue(name) as string;},
   value=>{using var r=Registry.CurrentUser.CreateSubKey(key);r.SetValue(name,value);Trace("Autostart zaktualizowany");},
   ()=>{using var r=Registry.CurrentUser.OpenSubKey(key,true);r?.DeleteValue(name,false);});
 }
 internal static void CheckStartup(Config cfg,bool hidden){
  Trace("Uruchomienie "+AppVersion+(hidden?" (zasobnik)":" (okno)"));
  if(!cfg.Auto||hidden)return;
  try{RegisterStartup(true);}
  catch(Exception e){
   Trace("Błąd autostartu: "+e.Message);
   PanelForm.Warn("Nie udało się ustawić autostartu VAR Clips. "+e.Message);
  }
 }
 void Apply(){
  if(cap!=null)throw new Exception("Zatrzymaj bufor przed zmianą ustawień");
  var previous=JsonSerializer.Serialize(c);
  try{
  bool startup=c.Auto;
  foreach(var read in collect)read();UpdateKeys();
  if(c.Auto||startup)RegisterStartup(c.Auto);
  c.Save();preview.Dispose();activeCodec=codecs[codec.SelectedIndex];codecChosen=false;retry=DateTime.MinValue;
  }catch{var backup=JsonSerializer.Deserialize<Config>(previous);for(int i=0;i<5;i++){c.Rules[i].Before=backup.Rules[i].Before;c.Rules[i].After=backup.Rules[i].After;c.Rules[i].On=backup.Rules[i].On;}backup.Rules=c.Rules;c=backup;UpdateKeys();throw;}
 }
 WindowItem Game(){
  return Games.Find(c.Games,c.Discover);
 }
 string drawnBanner="";
 void RefreshUI(){
  bool active=cap!=null;start.Text=active?"Zatrzymaj bufor":"Uruchom bufor";start.Enabled=!stopRequested&&codecs.Length>0;
  defaults.Enabled=!active;
  apply.Enabled=!active&&codecs.Length>0;save.Enabled=full.Enabled=active&&!stopRequested;
  start.IconName=active?"stop":"play";
  if(save.KeyText!=c.Key){save.KeyText=c.Key;save.Invalidate();}
  full.Selected=cap?.Recording==true;
  full.Text=full.Selected?"STOP":"REC";full.IconName=full.Selected?"stop":"rec";
  state.Text=active?(stopRequested?"Kończenie sesji…":$"●   Bufor aktywny    ·    {sourceName}    ·    {Math.Min(c.Length,cap.Count)} / {c.Length} s"+(cap.Recording?"    ● REC":"")):armed.Checked?"○   Oczekiwanie na grę":"○   Tryb ręczny";
  state.ForeColor=full.Selected?Red:active?Green:Muted;
  pages[1].Enabled=pages[2].Enabled=pages[5].Enabled=!active;
  foreach(Control ctrl in pages[3].Controls)if(ctrl is Pad or ComboBox or CheckBox)ctrl.Enabled=!active;
  foreach(var i in diskChoice)i.Enabled=!active;
  quickMix.Enabled=!active;changeSource.Enabled=!active;
  UpdateSummary();
  if(page==0){
   string signature=DisplaySource()+activeCodec+c.Height+"/"+c.FPS;
   if(signature!=drawnBanner){drawnBanner=signature;hero.Invalidate();}
   buffer.Invalidate();soundCard.Invalidate();
  }
  if(msg.Text.Length==0)Message("Wybierz źródło w ustawieniach lub uruchom grę z listy.");
 }
 void Message(string s){msg.Text=s.Replace('\n',' ');}
 void Report(string s,bool success){
  if(!success)try{Directory.CreateDirectory(Config.Root);File.AppendAllText(Path.Combine(Config.Root,"errors.log"),DateTime.Now.ToString("s")+" "+s+Environment.NewLine);}catch{}
  if(IsDisposed||!IsHandleCreated)return;
  BeginInvoke((Action)(()=>{Message(s);if(!closing){new Toast(s,screen??Screen.PrimaryScreen).Show();if(success&&page==4)Library();}}));
 }
 void Poll(){
  try{
   if(!ContainsFocusedBox(this)){
    if(shortcuts[0].Hit())Clip(c.Length,"Klip");
    if(shortcuts[1].Hit())Toggle();
    if(shortcuts[2].Hit())Full();
   }
   if(counter%4==0){
    if(cap==null&&page==0&&Visible&&WindowState!=FormWindowState.Minimized){
     if(!preview.Running)preview.Start(previewTracks());
     if(preview.Error!=null){Message(preview.Error);preview.Error=null;}
    }else preview.Dispose();
    if(page==0)soundCard.Invalidate();
   }
   if(++counter%33!=0)return;
   RefreshUI();
   if(cap!=null){live.Text=cap.Levels;if(counter%330==0)Trace(live.Text);}
   if(codecs.Length>0&&cap==null&&!ContainsFocusedBox(this)&&type.SelectedIndex==0&&armed.Checked&&DateTime.Now>retry&&Game() is WindowItem game)Begin(game,false);
   else if(cap!=null&&target!=null&&!target.Alive())Stop();
  }catch(Exception e){Message(e.Message);retry=DateTime.Now.AddSeconds(15);}
 }
 static bool ContainsFocusedBox(Control c)=>c.ContainsFocus&&(c is TextBoxBase||c.Controls.Cast<Control>().Any(ContainsFocusedBox));
 void Toggle(){
  if(cap!=null){armed.Checked=false;Stop();return;}
  if(codecs.Length==0){Message("Brak gotowego kodera obrazu");return;}
  Apply();bool desktop=type.SelectedIndex==2;
  var w=type.SelectedIndex==0?Game():windows.SelectedItem as WindowItem;
  if(!desktop&&w==null){armed.Checked=true;Message("Czekam na okno gry. Wybierz okno lub monitor, jeśli chcesz rozpocząć ręcznie.");return;}
  Begin(w,desktop);
 }
 void Begin(WindowItem w,bool desktop){
  if(cap!=null||closing)return;
  if(!desktop&&(w==null||!w.Alive()))throw new Exception("Okno niedostępne • odśwież listę");
  if(desktop&&windows.SelectedIndex<0)throw new Exception("Wybierz monitor");
  bool pubg=!desktop&&w.Exe.Equals("TslGame.exe",StringComparison.OrdinalIgnoreCase);
  screen=desktop?Screen.AllScreens[windows.SelectedIndex]:Screen.FromHandle(w.Handle);
  string source=desktop?"monitor_idx="+windows.SelectedIndex:"hwnd="+w.Handle.ToInt64();
  preview.Dispose();
  var config=c.WithCodec(activeCodec);
  if(c.GroupGames)config.Folder=Path.Combine(c.Folder,desktop?"Pulpit":Games.Folder(w.Exe));
  var session=new Capture(config,pubg,Report);session.Start(source);
  target=w;cap=session;sourceName=desktop?"Pulpit":w.Exe;watcher=new();det.Text="";
  Message("Przechwytywanie • "+sourceName+"     |     Zatrzymaj bufor, aby zmienić ustawienia.");RefreshUI();
  if(pubg&&c.Detector>0){
   var token=watcher.Token;
   _=Task.Run(()=>Detect.Watch(session.Work,(i,nick)=>{
    if(!token.IsCancellationRequested&&!IsDisposed&&IsHandleCreated)BeginInvoke((Action)(()=>{if(!token.IsCancellationRequested)Event(i,session,token,false,nick);}));
   },s=>{if(!token.IsCancellationRequested&&!IsDisposed&&IsHandleCreated)BeginInvoke((Action)(()=>{if(token.IsCancellationRequested)return;det.Text=sourceInfo.Text=s;Trace(s);}));},token,session.Analysis,new MatchFilter(config)));
  }
  if(!pubg&&c.Detector>0)sourceInfo.Text="Zdarzenia PUBG nieaktywne • wybierz okno TslGame.exe, a nie monitor.";
  if(c.Detector==0)sourceInfo.Text="Wykrywanie zdarzeń wyłączone";
  Trace($"Start {sourceName} • v{AppVersion} • tryb {c.Detector} • {c.Width}x{c.Height} {c.FPS} FPS • {activeCodec} • {c.Rate} Mb/s • audio {c.Tracks.Count(t=>t.Rec)}");
  sessionCleanup=Finish(session,w,desktop);
 }
 readonly Dictionary<Guid,(int ev,DateTime time,string nick)> pending=new();
 void FlushEvents(Capture active){
  foreach(var item in pending.Values.ToArray()){
   int length=c.Rules[item.ev].Before+(int)Math.Max(0,(DateTime.UtcNow-item.time).TotalSeconds);
   if(active.Count>0)Clip(length,Config.Names[item.ev],item.nick);
  }
  pending.Clear();
 }
 async void Event(int i,Capture session,CancellationToken cancel,bool test=false,string nick=null){
  var rule=c.Rules[i];if(!rule.On||cap!=session)return;
  var id=Guid.NewGuid();pending[id]=(i,DateTime.UtcNow,nick);Message("Wykryto "+Config.Names[i]+" • zapis za "+rule.After+" s");Trace("Wykryto "+Config.Names[i]);
  try{await Task.Delay(rule.After*1000,cancel);if(cap==session&&pending.Remove(id))Clip(rule.Before+rule.After,(test?"Test ":"")+Config.Names[i],nick);}catch(OperationCanceledException){}
 }
 async Task Finish(Capture session,WindowItem window,bool desktop){
  bool fallback=false;
  int monitor=windows.SelectedIndex;
  try{await session.Done;if(!stopRequested)Message("Zakończono Źródło");}
  catch(Exception e){
   fallback=!closing&&!stopRequested&&session.EncoderFailure&&activeCodec!=VideoEncoders.Cpu&&codecs.Contains(VideoEncoders.Cpu);
   if(fallback)Trace("Błąd kodera "+activeCodec+" • "+e.Message);
   else{Report("Błąd przechwytywania • "+e.Message,false);retry=DateTime.Now.AddSeconds(20);armed.Checked=false;}
  }
  finally{
   if(session.VideoStats.Length>0)Trace(session.VideoStats);
   EndWatch();FlushEvents(session);session.Dispose();target=null;cap=null;stopRequested=false;live.Text="";Trace("Stop");
   if(!IsDisposed)RefreshUI();
  }
  if(fallback&&!closing&&!IsDisposed){
   SetCodecs(codecs.Where(x=>x!=activeCodec).ToArray(),VideoEncoders.Cpu);
   try{
    if(desktop&&windows.SelectedIndex!=monitor)throw new Exception("Zmieniono monitor");
    Begin(window,desktop);
    Report("Błąd kodera sprzętowego • nowy bufor na CPU H.264",false);
   }catch(Exception e){armed.Checked=false;Report("Błąd uruchomienia CPU • "+e.Message,false);}
  }
 }
 void Stop(){if(cap==null||stopRequested)return;stopRequested=true;watcher?.Cancel();cap.Stop();RefreshUI();}
 async void Clip(int seconds,string title,string nick=null){
  if(cap==null){Message("Brak bufora • uruchom przechwytywanie");return;}
  saves++;try{await cap.Save(seconds,title,nick);}catch(Exception e){Report("Nie zapisano • "+e.Message,false);}finally{saves--;}
 }
 async void Full(){
  if(cap==null){Message("Najpierw uruchom bufor");return;}
  saves++;try{await cap.ToggleFull();RefreshUI();}catch(Exception e){Message(e.Message);}finally{saves--;}
 }
}
