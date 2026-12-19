using static Art;
using System.Drawing.Drawing2D;

partial class MainForm{
 readonly Glow[] diskChoice=new Glow[2];
 readonly CheckBox quickMix=Check("Miks B3",false);
 readonly Label summary=L("",9,false,Muted);
 string DisplaySource(){
  if(cap==null)return type.SelectedIndex switch{1=>"Wybrane okno",2=>"Pulpit",_=>armed.Checked?"Oczekiwanie na grę":"Wybierz źródło"};
  return sourceName.ToLowerInvariant() switch{
   "tslgame.exe"=>"PUBG: BATTLEGROUNDS","farmingsimulator2025game.exe" or "farmingsimulator2025.exe"=>"Farming Simulator 25",
   "pioneergame.exe" or "arcraiders.exe"=>"ARC Raiders",_=>Path.GetFileNameWithoutExtension(sourceName)};
 }
 void Dashboard(){
  var pg=pages[0];hero.RenderArt=PaintHero;buffer.RenderArt=PaintBuffer;soundCard.RenderArt=PaintMeters;
  hero.At(changeSource,21,-62,158,40);
  var toAudio=soundCard.At(B("Dźwięk",()=>ShowPage(1),"audio","flat"),12,8,121,37);
  toAudio.Font=Face(12,true);
  quickMix.Checked=follow.Checked;quickMix.CheckedChanged+=(_,_)=>follow.Checked=quickMix.Checked;
  follow.CheckedChanged+=(_,_)=>quickMix.Checked=follow.Checked;
  soundCard.At(quickMix,-136,10,123,33);
  for(int j=0;j<2;j++){
   int i=j;diskChoice[i]=buffer.At(B(i==0?"RAM":"Dysk",()=>{storeMode.SelectedIndex=i;Message("Zastosuj ustawienia, aby zapamiętać wybór.");}),-114,80+44*i,90,39);
   diskChoice[i].Selected=storeMode.SelectedIndex==i;
  }
  buffer.At(B("Czas klipu",()=>ShowPage(5),"more","flat"),-129,167,119,38);
  buffer.Arrange+=(w,h)=>{
   int mid=25+h/2;
   for(int i=0;i<2;i++)diskChoice[i].Top=buffer.Px(mid-59+43*i);
   buffer.Controls[2].Top=buffer.Px(mid+28);
  };
  storeMode.SelectedIndexChanged+=(_,_)=>{for(int i=0;i<2;i++)diskChoice[i].Selected=storeMode.SelectedIndex==i;};
  clipSeconds.ValueChanged+=(_,_)=>buffer.Invalidate();
  armed.CheckedChanged+=(_,_)=>RefreshUI();type.SelectedIndexChanged+=(_,_)=>RefreshUI();
  var events=B("Zdarzenia",()=>ShowPage(3),"bolt","flat");
  pg.Arrange+=(w,h)=>{
   int top=Math.Min(w/3,h-304),cards=h-top-64,col=(w-14)*45/100;
   pg.Place(hero,0,0,w,top);pg.Place(buffer,0,top+15,col,cards);
   pg.Place(soundCard,col+14,top+15,w-col-14,cards);
   pg.Place(events,0,h-40,126,37);pg.Place(summary,135,h-40,w-136,37);
  };pg.Fit();
  summary.TextChanged+=(_,_)=>help.SetToolTip(summary,summary.Text);
  live.TextChanged+=(_,_)=>help.SetToolTip(soundCard,live.Text);
  sourceInfo.TextChanged+=(_,_)=>UpdateSummary();
 }
 void UpdateSummary(){
  summary.Text=cap!=null&&sourceInfo.Text!=""?sourceInfo.Text:c.Detector==0?"Wykrywanie zdarzeń wyłączone":$"PUBG    •    OCR    •    Włączone zdarzenia   {c.Rules.Count(i=>i.On)} / 5";
 }
 void DrawBanner(Graphics g,Pad panel){
  int w=panel.Width,h=panel.Height;int P(int i)=>panel.Px(i);
  if(w<80||h<60||banner==null)return;
  var bounds=new Rectangle(0,0,w-1,h-1);
  using var clip=Curve(bounds,P(14));var state=g.Save();g.SetClip(clip);
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  float width=Math.Min(w,h*3f);g.FillRectangle(Brushes.Black,bounds);
  g.DrawImage(banner,new RectangleF(w-width,0,width,width/3));
  var shade=Color.FromArgb(13,14,17);
  float from=Math.Max(.26f,1f-width/w);
  using var shadow=new LinearGradientBrush(bounds,shade,Color.Transparent,0f);
  shadow.InterpolationColors=new ColorBlend(4){Colors=new[]{shade,shade,Color.Transparent,Color.Transparent},Positions=new[]{0f,from,Math.Max(.58f,from+width/w*.27f),1f}};
  g.FillRectangle(shadow,bounds);g.Restore(state);using var border=new Pen(Line);g.DrawPath(border,clip);
 }
 void PaintHero(Graphics g,float z){
  int w=hero.Width,h=hero.Height;int P(int i)=>hero.Px(i);
  if(w<80||h<60||banner==null)return;
  DrawBanner(g,hero);
  using var tag=Face(9,true);using var font=Face(19,true);
  int y=h/2-P(88);string name=DisplaySource();
  string label=cap==null?"Ź R Ó D Ł O":target==null?"M O N I T O R":"P R Z E C H W Y T Y W A N I E";
  Txt(g,label,tag,new(P(25),y,w/2,P(22)),Amber);
  using var compact=Face(16,true);
  int room=w*41/100;
  Txt(g,name,TextRenderer.MeasureText(g,name,font).Width>room?compact:font,new(P(24),y+P(25),room,P(45)),Color.White);
  int x=P(25);
  foreach(string txt in new[]{c.Height+"p",c.FPS+" FPS",VideoEncoders.Format(activeCodec)}){
   int cw=TextRenderer.MeasureText(g,txt,tag).Width+P(17);
   Rectangle badge=new(x,y+P(80),cw,P(28));Round(g,badge,P(6),Color.FromArgb(220,28,30,35),Color.FromArgb(78,79,84));Txt(g,txt,tag,badge,Soft,true);x+=cw+P(9);
  }
 }
 void PaintBuffer(Graphics g,float z){
  int P(int n)=>buffer.Px(n);int w=buffer.Width,h=buffer.Height;
  if(h<P(155))return;
  using var head=Face(12,true);using var pen=new Pen(Line);
  Glyph(g,"clock",new(P(19),P(16),P(21),P(21)),Amber);
  Txt(g,"Bufor powtórki",head,new(P(51),0,w-P(65),P(54)),Color.White);
  g.DrawLine(pen,0,P(54),w,P(54));
  int length=cap==null?(int)clipSeconds.Value:c.Length;
  int loaded=cap==null?0:Math.Min(cap.Count,c.Length);
  int size=Math.Min(P(172),Math.Min(h-P(97),w-P(162)));
  if(size<50)return;
  int cx=(w-P(112))/2,cy=h/2+P(26);
  var circle=new Rectangle(cx-size/2,cy-size/2,size,size);
  using var track=new Pen(Color.FromArgb(59,60,66),P(9));g.DrawEllipse(track,circle);
  float sweep=cap==null?0:360f*loaded/c.Length;
  using var p=new Pen(Amber,P(9)){StartCap=LineCap.Round,EndCap=LineCap.Round};
  if(sweep>0){
   for(int i=4;i>=1;i--){using var glow=new Pen(Color.FromArgb(12,Amber),P(9+4*i));g.DrawArc(glow,circle,-90,sweep);}
   g.DrawArc(p,circle,-90,sweep);
  }else{
   using var idle=new Pen(Color.FromArgb(152,92,32),P(4));
   g.DrawEllipse(idle,circle);g.DrawArc(p,circle,-90,1);
  }
  using var num=Face(size<P(146)?18:22,true);using var note=Face(9);
  int seconds=cap==null?length:loaded;
  Txt(g,$"{seconds/60:D2}:{seconds%60:D2}",num,new(cx-size/2,cy-P(33),size,P(45)),Color.White,true);
  Txt(g,cap==null?"Czas klipu":$"z {c.Length} s",note,new(cx-size/2,cy+P(12),size,P(22)),Muted,true);
 }
 void PaintMeters(Graphics g,float z){
  int P(int n)=>soundCard.Px(n);int w=soundCard.Width,h=soundCard.Height;
  if(h<P(145))return;
  using var pen=new Pen(Line);g.DrawLine(pen,0,P(54),w,P(54));
  using var f=Face(9.5f,true);using var tag=Face(8,true);
  var levels=cap?.Peaks??Array.Empty<float>();int active=0;
  string[] glyph={"game","head","mic","audio","volume"};
  for(int i=0;i<meters.Count;i++){
   bool rec=cap==null?meters[i].rec.Checked:c.Tracks.ElementAtOrDefault(i)?.Rec==true;float peak=rec?levels.ElementAtOrDefault(active++):0;
   int y=P(55)+(h-P(60))*(i*2+1)/10;
   Glyph(g,glyph[i],new(P(19),y-P(9),P(18),P(18)),rec?Amber:Muted);
   Txt(g,cap==null?meters[i].name.Text:c.Tracks.ElementAtOrDefault(i)?.Name??meters[i].name.Text,f,new(P(47),y-P(12),P(91),P(24)),rec?Color.White:Muted);
   int begin=P(142),span=w-begin-P(75);
   float value=peak>0?Math.Clamp(1+20*MathF.Log10(peak)/55,0,1):0;
   for(int j=0;j<24;j++){
    var color=j>=24*value?Color.FromArgb(55,57,63):j<17?Green:j<22?Amber:Red;
    using var br=new SolidBrush(color);
    g.FillRectangle(br,begin+j*span/24,y-P(5),Math.Max(1,span/24-P(2)),P(11));
   }
   Txt(g,!rec?"WYŁ.":cap==null?"REC":peak<.0001?"–":$"{20*Math.Log10(peak):0} dB",tag,new(w-P(74),y-P(11),P(64),P(22)),rec?Amber:Muted,true);
  }
 }
}
