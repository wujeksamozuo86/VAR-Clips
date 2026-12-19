using System.Drawing.Drawing2D;
using static PanelForm;
using static Art;

static class Art{
 public static readonly Color Line=Color.FromArgb(52,54,60),Muted=Color.FromArgb(174,177,185),Soft=Color.FromArgb(218,220,224),Coal=Color.FromArgb(14,15,18),Amber=Color.FromArgb(255,168,41),Orange=Color.FromArgb(255,120,18),Green=Color.FromArgb(83,235,162),Red=Color.FromArgb(255,95,98);
 public static Font Face(float pt=10,bool bold=false)=>new(bold?"Segoe UI Semibold":"Segoe UI",pt,FontStyle.Regular);
 public static Color Mix(Color a,Color b,float t)=>Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
 public static GraphicsPath Curve(Rectangle r,int radius){
  var p=new GraphicsPath();int d=Math.Max(1,Math.Min(2*radius,Math.Min(r.Height,r.Width)));
  p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 public static void Round(Graphics g,Rectangle r,int radius,Color bg,Color edge=default,Color bottom=default){
  if(r.Width<2||r.Height<2)return;
  using var p=Curve(r,radius);using Brush br=bottom.IsEmpty?new SolidBrush(bg):new LinearGradientBrush(r,bg,bottom,90f);
  g.FillPath(br,p);if(!edge.IsEmpty){using var pen=new Pen(edge);g.DrawPath(pen,p);}
 }
 public static void Txt(Graphics g,string s,Font f,Rectangle r,Color color,bool center=false){
  if(r.Width<=0)return;
  TextRenderer.DrawText(g,s,f,r,color,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|(center?TextFormatFlags.HorizontalCenter:0));
 }
 public static void Glyph(Graphics g,string name,Rectangle rect,Color c){
  var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(rect.X,rect.Y);g.ScaleTransform(rect.Width/24f,rect.Height/24f);
  using var pen=new Pen(c,1.8f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
  void L(params int[] a){var pts=new Point[a.Length/2];for(int i=0;i<pts.Length;i++)pts[i]=new Point(a[2*i],a[2*i+1]);g.DrawLines(pen,pts);}
  void Circle(int x,int y,int r){g.DrawEllipse(pen,x-r,y-r,2*r,2*r);}
  switch(name){
   case "info":Circle(12,12,9);L(11,11,12,11,12,16,14,16);L(12,7,12,8);break;
   case "author":Circle(12,7,4);g.DrawArc(pen,4,14,16,13,180,180);break;
   case "mail":L(2,5,22,5,22,19,2,19,2,5,12,13,22,5);break;
   case "calendar":L(3,5,21,5,21,21,3,21,3,5);L(3,10,21,10);L(8,3,8,7);L(16,3,16,7);L(8,15,10,15);break;
   case "copy":L(7,7,20,7,20,21,7,21,7,7);L(4,17,3,17,3,3,16,3,16,4);break;
   case "heart":
    using(var heart=new GraphicsPath()){
     heart.AddBezier(12,21,8,17,2,13,2,8);
     heart.AddBezier(2,8,2,2,9,1,12,6);
     heart.AddBezier(12,6,15,1,22,2,22,8);
     heart.AddBezier(22,8,22,13,16,17,12,21);
     g.DrawPath(pen,heart);
    }
    break;
   case "camera":L(2,5,15,5,15,19,2,19,2,5);L(15,10,22,6,22,18,15,14);break;
   case "film":L(3,3,21,3,21,21,3,21,3,3);L(7,3,7,21);L(17,3,17,21);for(int i=8;i<19;i+=5){L(3,i,7,i);L(17,i,21,i);}L(11,10,14,12,11,14,11,10);break;
   case "audio":for(int i=0;i<5;i++){int v=new[]{4,7,10,6,3}[i];L(4+4*i,12-v,4+4*i,12+v);}break;
   case "screen":L(2,4,22,4,22,17,2,17,2,4);L(12,17,12,21);L(8,21,16,21);break;
   case "bolt":L(14,2,4,14,11,14,10,22,20,10,13,10,14,2);break;
   case "settings":Circle(12,12,4);Circle(12,12,8);for(int i=0;i<8;i++){var a=Math.PI*i/4;g.DrawLine(pen,12+8*(float)Math.Cos(a),12+8*(float)Math.Sin(a),12+10.5f*(float)Math.Cos(a),12+10.5f*(float)Math.Sin(a));}break;
   case "clock":Circle(12,12,9);L(12,6,12,12,16,14);break;
   case "save":L(4,3,17,3,21,7,21,21,4,21,4,3);L(8,4,8,9,16,9,16,4);L(8,21,8,14,17,14,17,21);break;
   case "check":L(4,12,10,18,21,6);break;
   case "play":L(7,4,20,12,7,20,7,4);break;
   case "stop":g.DrawRectangle(pen,5,5,14,14);break;
   case "rec":using(var b=new SolidBrush(c))g.FillEllipse(b,5,5,14,14);break;
   case "more":L(9,5,16,12,9,19);break;
   case "tray":L(3,15,3,21,21,21,21,15);L(12,2,12,16);L(7,11,12,16,17,11);break;
   case "exit":g.DrawArc(pen,3,3,18,18,-57,294);L(12,2,12,11);break;
   case "folder":L(2,5,9,5,12,8,21,8,21,20,2,20,2,5);L(2,11,21,11);break;
   case "reload":g.DrawArc(pen,3,3,18,18,-23,330);L(15,8,21,8,21,2);break;
   case "cut":Circle(6,6,3);Circle(6,18,3);L(8,8,21,20);L(8,16,21,4);break;
   case "game":L(7,6,17,6,20,8,22,18,20,20,15,16,9,16,4,20,2,18,4,8,7,6);L(6,11,10,11);L(8,9,8,13);Circle(16,12,1);Circle(18,9,1);break;
   case "volume":L(3,9,7,9,12,5,12,19,7,15,3,15,3,9);g.DrawArc(pen,10,7,8,10,-55,110);g.DrawArc(pen,9,4,13,16,-55,110);break;
   case "mic":using(var p=Curve(new Rectangle(9,2,6,12),3))g.DrawPath(pen,p);g.DrawArc(pen,5,4,14,14,0,180);L(12,18,12,22);L(9,22,15,22);break;
   case "head":g.DrawArc(pen,3,3,18,18,180,180);L(3,12,7,12,7,20,3,20,3,12);L(17,12,21,12,21,20,17,20,17,12);break;
  }
  g.Restore(state);
 }
}
class Pad:Panel{
 public bool Card; public Action<Graphics,float> RenderArt; public Action<int,int> Arrange;
 public Pad(bool card=false){Card=card;DoubleBuffered=true;ResizeRedraw=true;BackColor=card?Slate:Ink;}
 public int Px(int n)=>(int)Math.Round(n*DeviceDpi/96d);
 public void Place(Control c,int x,int y,int w,int h){
  if(c is Glow b)b.AutoSize=false;
  if(c.Parent!=this)Controls.Add(c);
  c.SetBounds(Px(x),Px(y),Px(Math.Max(w,1)),Px(Math.Max(h,1)));
 }
 public T At<T>(T c,int x,int y,int w,int h) where T:Control{
  void LayoutItem(int width,int height){
   int l=x<0?width+x:x,t=y<0?height+y:y;
   Place(c,l,t,w<=0?width+w-l:w,h<=0?height+h-t:h);
  }
  Arrange+=LayoutItem;LayoutItem(Math.Max(1,Width),Math.Max(1,Height));return c;
 }
 public void Fit(){if(Width>0&&Height>0)Arrange?.Invoke((int)Math.Round(ClientSize.Width*96d/DeviceDpi),(int)Math.Round(ClientSize.Height*96d/DeviceDpi));}
 protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Fit();}
 protected override void OnDpiChangedAfterParent(EventArgs e){base.OnDpiChangedAfterParent(e);Fit();Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  if(Card){g.Clear(Parent?.BackColor??Ink);Round(g,new(0,0,Width-1,Height-1),Px(13),BackColor,Line);}
  RenderArt?.Invoke(g,DeviceDpi/96f);base.OnPaint(e);
 }
}
class Glow:Button{
 public string IconName="",Kind="",KeyText="";
 bool hot,down,selected;
 public bool Selected{get=>selected;set{if(selected==value)return;selected=value;Invalidate();}}
 public Glow(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;BackColor=Slate;ForeColor=Color.White;Cursor=Cursors.Hand;DoubleBuffered=true;ResizeRedraw=true;Font=Face(10,true);Height=36;}
 public override Size GetPreferredSize(Size proposedSize)=>new(Math.Max(55,TextRenderer.MeasureText(Text,Font).Width+20),36);
 protected override void OnMouseEnter(EventArgs e){hot=true;base.OnMouseEnter(e);Invalidate();}
 protected override void OnMouseLeave(EventArgs e){down=hot=false;base.OnMouseLeave(e);Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){down=true;base.OnMouseDown(e);Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){down=false;base.OnMouseUp(e);Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent?.BackColor??Ink);
  int P(int n)=>(int)Math.Round(n*DeviceDpi/96f);
  bool nav=Kind=="nav",flat=Kind=="flat",primary=Kind=="main",rec=Kind=="rec";
  var accent=rec?Red:Amber;
  var bg=nav||flat?Parent?.BackColor??Ink:BackColor;var edge=nav||flat?bg:Color.FromArgb(65,67,74);
  var fg=nav||flat?Soft:ForeColor;
  if(rec){bg=Color.FromArgb(52,29,34);edge=Color.FromArgb(136,54,62);fg=Red;}
  if(Selected||hot&&Enabled){bg=Mix(bg,accent,Selected?.16f:.085f);edge=Mix(edge,accent,Selected?.8f:.48f);fg=accent;}
  Color end=bg;
  if(primary||rec&&Selected){bg=rec?Red:Color.FromArgb(255,189,62);end=rec?Color.FromArgb(203,41,52):Orange;fg=rec?Color.White:Coal;edge=accent;}
  if(nav&&Selected){end=Mix(Ink,Amber,.035f);edge=Mix(Ink,Amber,.18f);}
  if(nav&&!Selected&&!hot)fg=Color.FromArgb(210,211,217);
  if(!Enabled){fg=Selected?Amber:Mix(Soft,Slate,.48f);bg=end=Mix(bg,Slate,Selected?.28f:.78f);edge=Selected?Mix(Line,Amber,.50f):Line;}
  else if(down){bg=end=Mix(bg,Color.Black,.2f);}
  else if(hot&&primary)end=Amber;
  if(Focused&&ShowFocusCues)edge=Color.White;
  int p=P(2);
  if(Enabled&&(primary||Selected))Round(g,new(0,0,Width-1,Height-1),P(11),Color.FromArgb(25,accent));
  Round(g,new(p,p,Width-1-2*p,Height-1-2*p),P(9),bg,edge,end);
  if(nav&&Selected)Round(g,new(p,P(10),P(4),Height-P(20)),P(2),Amber);
  int icon=IconName==""?0:P(nav?21:18),space=icon>0?P(8):0;
  int key=KeyText.Length==0?0:Math.Min(Width/2,TextRenderer.MeasureText(KeyText,Font).Width+P(13));
  int tw=Text.Length==0?0:TextRenderer.MeasureText(Text,Font,Size.Empty,TextFormatFlags.NoPadding).Width;
  int x=nav?P(15):Math.Max(P(6),(Width-tw-icon-(tw==0?0:space)-key)/2);
  if(icon>0)Glyph(g,IconName,new(x,(Height-icon)/2,icon,icon),fg);
  x+=icon+space;
  if(tw>0)Txt(g,Text,Font,new(x,0,Math.Max(1,Width-x-P(5)-key),Height),fg);
  if(key>0){int k=Math.Min(x+tw+P(9),Width-key-P(2));Round(g,new(k,Height/2-P(12),key-P(5),P(24)),P(5),Color.FromArgb(18,fg),Color.FromArgb(130,fg));Txt(g,KeyText,Font,new(k,0,key-P(5),Height),fg,true);}
 }
}
class ToggleSwitch:CheckBox{
 public ToggleSwitch(){DoubleBuffered=true;AutoSize=false;Cursor=Cursors.Hand;ResizeRedraw=true;Font=Face();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent?.BackColor??Ink);
  int P(int x)=>(int)Math.Round(x*DeviceDpi/96f);
  var bg=Checked?Amber:Color.FromArgb(81,84,93);if(!Enabled)bg=Mix(bg,Slate,.48f);
  int y=(Height-P(21))/2;
  Round(g,new(P(1),y,P(38),P(21)),P(11),bg,Focused&&ShowFocusCues?Color.White:bg,Checked&&Enabled?Orange:bg);
  g.FillEllipse(Brushes.White,P(Checked?20:4),y+P(3),P(15),P(15));
  Txt(g,Text,Font,new(P(48),0,Width-P(48),Height),Enabled?Soft:Muted);
 }
 protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);Invalidate();}
}
class Choice:ComboBox{
 public Choice(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent?.BackColor??Slate);
  Round(g,new(0,0,Width-1,Height-1),6,Coal,Focused?Amber:Line);
  int x=Width-Height/2,y=Height/2;
  using var p=new Pen(Enabled?Amber:Muted,1.7f);
  g.DrawLines(p,new Point[]{new(x-4,y-2),new(x,y+2),new(x+4,y-2)});
  Txt(g,SelectedItem?.ToString()??"—",Font,new(8,0,Width-Height-6,Height),Enabled?Soft:Muted);
 }
 protected override void OnSelectedIndexChanged(EventArgs e){base.OnSelectedIndexChanged(e);Invalidate();}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
}
