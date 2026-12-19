using static PanelForm;
sealed class ClipTimeline:Control{
 public int Maximum{get;set;}
 int pos,anchor,offset;
 enum Gesture { None,Seek,Pending,Range,A,B }
 Gesture drag;
 public Action<double,double> SelectSpan;
 double a,b,total;
 List<(double a,double b)> cuts=new();
 public event EventHandler ValueChanged;
 public Action<bool,double> Adjust;
 public int Value{
  get=>pos;
  set{int next=Math.Clamp(value,0,Maximum);if(pos==next)return;pos=next;Invalidate();ValueChanged?.Invoke(this,EventArgs.Empty);}
 }
 public ClipTimeline(){
  DoubleBuffered=true;ResizeRedraw=true;TabStop=true;Height=88;Width=600;BackColor=Slate;
  AccessibleName="Oś czasu klipu";Cursor=Cursors.Hand;
 }
 public void Mark(double from,double to,double duration,List<(double a,double b)> removed){
  a=from;b=to;total=Math.Max(0.001,duration);cuts=removed;Invalidate();
 }
 int P(int n)=>(int)Math.Round(n*DeviceDpi/96d);
 int Span=>Math.Max(1,Width-P(32));
 int X(double seconds)=>P(16)+(int)Math.Round(Span*Math.Clamp(seconds/Math.Max(.001,total),0,1));
 Image strip;
 Process load;
 public async void LoadStrip(string path,double duration){
  // Read only keyframes from short clips. Never decode a long session to paint the timeline.
  if(duration<.4||duration>180||IsDisposed)return;
  try{
   string vf="fps="+Render.Num(10/duration)+":start_time=0:round=up:eof_action=pass,tpad=stop_mode=clone:stop=10,scale=96:54:force_original_aspect_ratio=decrease,pad=96:54:-1:-1,tile=10x1,format=bgr24";
   using var proc=Process.Start(Tool.Cmd("ffmpeg","-v error -threads 2 -skip_frame nokey -i "+Tool.Q(path)+" -an -filter_threads 1 -vf "+Tool.Q(vf)+" -frames:v 1 -f image2pipe -vcodec bmp pipe:1"));
   load=proc;
   using var ms=new MemoryStream();var err=proc.StandardError.ReadToEndAsync();
   await proc.StandardOutput.BaseStream.CopyToAsync(ms);await proc.WaitForExitAsync();await err;
   if(IsDisposed||ms.Length==0)return;
   ms.Position=0;using var b=new Bitmap(ms);strip?.Dispose();strip=new Bitmap(b);Invalidate();
  }catch(Exception){/* The timeline remains usable without the film strip. */}
  finally{load=null;}
 }
 protected override void Dispose(bool disposing){
  if(disposing){strip?.Dispose();strip=null;try{if(load!=null&&!load.HasExited)load.Kill();}catch{}}
  base.Dispose(disposing);
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;var red=Color.FromArgb(240,110,107);var amber=Art.Amber;
  void Box(Color c,int x,int y,int w,int h){using var brush=new SolidBrush(c);g.FillRectangle(brush,x,y,Math.Max(1,w),h);}
  void LabelAt(string s,int x,int y,Color color,int width){
   Art.Txt(g,s,Font,new Rectangle(Math.Clamp(x-width/2,0,Math.Max(0,Width-width)),y,width,P(20)),color,true);
  }
  int origin=P(16),top=P(23),height=P(38);
  Box(Art.Coal,origin,top,Span,height);
  if(strip!=null)g.DrawImage(strip,new Rectangle(origin,top,Span,height));
  int l=X(a),r=X(b);
  Box(Color.FromArgb(154,Art.Coal),origin,top,l-origin,height);
  Box(Color.FromArgb(154,Art.Coal),r,top,origin+Span-r,height);
  Box(Color.FromArgb(strip==null?108:53,amber),l,top,r-l,height);
  Box(amber,l,top,r-l,P(2));Box(amber,l,top+height-P(2),r-l,P(2));
  for(int j=0;j<=10;j++){int x=origin+j*Span/10;Box(Color.FromArgb(100,Art.Coal),x,top,P(1),height);}
  foreach(var c in cuts){Box(Color.FromArgb(175,Color.DarkRed),X(c.a),top,X(c.b)-X(c.a),height);Box(red,X(c.a),top+height-P(5),X(c.b)-X(c.a),P(5));}
  for(int j=0;j<=4;j++)LabelAt(TimeSpan.FromSeconds(total*j/4).ToString(total>=3600?@"hh\:mm\:ss":total<8?@"ss\.f":@"mm\:ss"),origin+j*Span/4,P(64),Art.Muted,P(75));
  void Flag(int x,int center,string label){
   var color=a<b?amber:red;
   Box(color,x-P(1),P(19),P(3),P(43));Box(color,center-P(11),0,P(22),P(20));LabelAt(label,center,0,Ink,P(22));
  }
  var flags=Flags();Flag(l,flags.left,"A");Flag(r,flags.right,"B");
  int p=origin+(int)Math.Round(pos*(double)Span/Math.Max(1,Maximum));
  Box(Color.White,p-P(1),top,P(2),height+P(2));Box(Color.White,p-P(4),top,P(9),P(4));
  if(Focused)ControlPaint.DrawFocusRectangle(g,ClientRectangle,ForeColor,BackColor);
 }
 (int left,int right) Flags(){
  int l=X(a),r=X(b),center=Math.Clamp((l+r)/2,P(24),Math.Max(P(24),Width-P(24)));
  return r-l<P(24)?(center-P(12),center+P(12)):(l,r);
 }
 double Fraction(int x)=>Math.Clamp((x-P(16))/(double)Span,0,1);
 Gesture HandleAt(Point pt){
  var flags=Flags();
  if(pt.Y<=P(22)){
   if(Math.Abs(pt.X-flags.left)<=P(11))return Gesture.A;
   if(Math.Abs(pt.X-flags.right)<=P(11))return Gesture.B;
  }
  return Gesture.None;
 }
 void MoveTo(int x){
  if(drag==Gesture.Pending&&Math.Abs(x-anchor)>=P(4))drag=Gesture.Range;
  switch(drag){
   case Gesture.Range:SelectSpan?.Invoke(Fraction(anchor)*total,Fraction(x)*total);break;
   case Gesture.A:case Gesture.B:Adjust?.Invoke(drag==Gesture.A,Fraction(x-offset)*total);break;
   case Gesture.Seek:Value=(int)Math.Round(Fraction(x)*Maximum);break;
  }
 }
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
  Focus();Capture=true;anchor=e.X;offset=0;
  drag=HandleAt(e.Location);
  if((ModifierKeys&Keys.Shift)!=0)drag=Gesture.A;
  else if((ModifierKeys&Keys.Control)!=0)drag=Gesture.B;
  else if(drag!=Gesture.None){offset=e.X-X(drag==Gesture.A?a:b);return;}
  else drag=e.Y>=P(23)&&e.Y<P(62)?Gesture.Pending:Gesture.Seek;
  MoveTo(e.X);
 }
 protected override void OnMouseMove(MouseEventArgs e){
  base.OnMouseMove(e);
  if(Capture&&drag!=Gesture.None)MoveTo(e.X);
  else Cursor=HandleAt(e.Location)!=Gesture.None?Cursors.SizeWE:Cursors.Hand;
 }
 protected override void OnMouseUp(MouseEventArgs e){
  if(e.Button==MouseButtons.Left&&drag!=Gesture.None){
   MoveTo(e.X);
   if(drag==Gesture.Pending){drag=Gesture.Seek;MoveTo(e.X);}
   drag=Gesture.None;Capture=false;
  }
  base.OnMouseUp(e);
 }
 protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)drag=Gesture.None;base.OnMouseCaptureChanged(e);}
 protected override bool IsInputKey(Keys k)=>k==Keys.Left||k==Keys.Right||k==Keys.Home||k==Keys.End||base.IsInputKey(k);
 protected override void OnKeyDown(KeyEventArgs e){
  base.OnKeyDown(e);
  switch(e.KeyCode){case Keys.Left:Value--;break;case Keys.Right:Value++;break;case Keys.Home:Value=0;break;case Keys.End:Value=Maximum;break;default:return;}
  e.Handled=true;
 }
}
