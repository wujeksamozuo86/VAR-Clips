using static Art;
class PanelForm:Form{
 public static Color Ink=Color.FromArgb(17,18,21),Slate=Color.FromArgb(29,30,35),Aqua=Color.FromArgb(255,165,36);
 public PanelForm(){
  BackColor=Ink;ForeColor=Color.WhiteSmoke;Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterScreen;
  var ico=Path.Combine(AppContext.BaseDirectory,"logo.ico");Icon=File.Exists(ico)?new Icon(ico):Icon.ExtractAssociatedIcon(Application.ExecutablePath);AutoScroll=true;AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
 }
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int value,int sz);
 protected override void OnHandleCreated(EventArgs e){
  base.OnHandleCreated(e);int dark=1;DwmSetWindowAttribute(Handle,20,ref dark,4);
 }
 public static void Warn(string message)=>MessageBox.Show(message.Length>1400?message[..1400]:message,"VAR Clips",MessageBoxButtons.OK,MessageBoxIcon.Information);
 public static Label TextL(string txt,int w=160,int h=32)=>new(){Text=txt,Width=w,Height=h,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,AutoEllipsis=true,ForeColor=Soft};
 public static Label Head(string txt){var l=TextL(txt,300,35);l.ForeColor=Aqua;l.Font=new Font("Segoe UI Semibold",12);return l;}
 public static NumericUpDown N(int v,int min,int max)=>new(){ForeColor=Color.White,BackColor=Coal,BorderStyle=BorderStyle.FixedSingle,Width=76,Minimum=min,Maximum=max,Value=v,Margin=new Padding(3,6,3,3)};
 public static Glow B(string txt,Action click,string icon="",string kind=""){
  var b=new Glow{Text=txt,AutoSize=true,IconName=icon,Kind=kind};
  b.Click+=(_,_)=>{try{click();}catch(Exception e){Warn(e.Message);}};return b;
 }
 public static CheckBox Check(string txt,bool state)=>new ToggleSwitch{Text=txt,Checked=state};
 public static Label L(string txt,float size=10,bool bold=false,Color color=default){
  var l=TextL(txt);l.Font=Face(size,bold);l.ForeColor=color.IsEmpty?Soft:color;return l;
 }
 public static TextBox Box(string s,int w)=>new(){ForeColor=Color.White,BackColor=Coal,BorderStyle=BorderStyle.FixedSingle,Text=s,Width=w,Margin=new Padding(3,6,3,3)};
 public static ComboBox Combo(object[] items,int w,int index=0){var b=new Choice{ForeColor=Color.White,BackColor=Coal,Width=w,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,Margin=new Padding(3,6,3,3),DropDownWidth=Math.Max(230,w)};b.DrawMode=DrawMode.OwnerDrawFixed;b.ItemHeight=22;
 b.DrawItem+=(_,e)=>{using var fill=new SolidBrush((e.State&DrawItemState.Selected)!=0?Color.FromArgb(86,55,24):Coal);e.Graphics.FillRectangle(fill,e.Bounds);int i=e.Index<0?b.SelectedIndex:e.Index;if(i>=0&&i<b.Items.Count)TextRenderer.DrawText(e.Graphics,b.Items[i].ToString(),e.Font,e.Bounds,(e.State&DrawItemState.Selected)!=0?Amber:Soft,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);e.DrawFocusRectangle();};
 b.Items.AddRange(items);if(items.Length>0)b.SelectedIndex=index;return b;}
 public static FlowLayoutPanel Row(params Control[] cs){var r=new FlowLayoutPanel{AutoSize=true,WrapContents=false,Margin=Padding.Empty};r.Controls.AddRange(cs);return r;}
 public static FlowLayoutPanel Stack(int w)=>new(){FlowDirection=FlowDirection.TopDown,Width=w,WrapContents=false,AutoScroll=true,Height=520,Padding=new Padding(5)};
}
class Toast:PanelForm{
 protected override bool ShowWithoutActivation=>true;
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x08000000|0x80|0x20;return cp;}}
 [DllImport("user32.dll")]static extern bool SetWindowDisplayAffinity(IntPtr h,uint a);
 public Toast(string text,Screen scr){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;
  Location=new Point(scr.Bounds.X+18,scr.Bounds.Y+18);ClientSize=new(380,74);
  var logo=new PictureBox{Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom,Bounds=new(10,12,48,48)};
  var brand=Head("VAR  CLIPS");brand.Location=new(70,2);var l=TextL(text,302);l.Location=new(70,34);Controls.AddRange(new Control[]{logo,brand,l});
  Shown+=async(_,_)=>{SetWindowDisplayAffinity(Handle,0x11);await Task.Delay(2400);Close();};
 }
}
record WindowItem(IntPtr Handle,string Exe,string Title){
 public override string ToString()=>Exe+"   •   "+Title;
 delegate bool Visit(IntPtr h,IntPtr ctx);
 [DllImport("user32.dll")]static extern bool EnumWindows(Visit cb,IntPtr p);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,System.Text.StringBuilder buf,int len);
 public static List<WindowItem> All(){
  var list=new List<WindowItem>();EnumWindows((h,_)=>{
   if(!IsWindowVisible(h))return true;var s=new System.Text.StringBuilder(512);if(GetWindowText(h,s,512)==0)return true;
   GetWindowThreadProcessId(h,out int pid);if(pid==Environment.ProcessId)return true;
   try{using var p=Process.GetProcessById(pid);list.Add(new(h,p.ProcessName+".exe",s.ToString()));}catch{}
   return true;
  },IntPtr.Zero);return list;
 }
 public bool Alive()=>All().Any(w=>w.Handle==Handle&&w.Exe==Exe);
}
class Shortcut{
 readonly Keys k;bool held;
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int vk);
 static bool Down(Keys key)=>GetAsyncKeyState((int)key)<0;
 public Shortcut(string s){k=Parse(s);}
 public static bool Modifier(Keys key)=>key is Keys.ControlKey or Keys.Menu or Keys.ShiftKey or Keys.LWin or Keys.RWin or Keys.LControlKey or Keys.RControlKey or Keys.LMenu or Keys.RMenu or Keys.LShiftKey or Keys.RShiftKey;
 public static Keys Parse(string text){
  Keys result=Keys.None;
  foreach(string part in (text??"").Split('+',StringSplitOptions.TrimEntries)){
   switch(part.ToUpperInvariant()){
    case "CTRL":case "CONTROL":result|=Keys.Control;break;
    case "SHIFT":result|=Keys.Shift;break;
    case "ALT":result|=Keys.Alt;break;
    default:
     var name=part.Length==1&&char.IsDigit(part[0])?"D"+part:part;
     if((result&Keys.KeyCode)!=0||!Enum.TryParse<Keys>(name,true,out var key)||!Enum.IsDefined(key)||(int)key is <8 or >254||Modifier(key))
      throw new Exception("Niepoprawny skrót. Naciśnij np. Ctrl+T lub F12.");
     result|=key;break;
   }
  }
  if((result&Keys.KeyCode)==0)throw new Exception("Dodaj klawisz do skrótu.");
  return result;
 }
 public static string Format(Keys data){
  var key=data&Keys.KeyCode;
  string name=(int)key is >=48 and <=57?((int)key-48).ToString():key.ToString();
  return (data.HasFlag(Keys.Control)?"Ctrl+":"")+(data.HasFlag(Keys.Alt)?"Alt+":"")+(data.HasFlag(Keys.Shift)?"Shift+":"")+name;
 }
 public static void Bind(TextBox box){
  box.ReadOnly=true;box.ShortcutsEnabled=false;
  box.PreviewKeyDown+=(_,e)=>{if(e.KeyCode!=Keys.Tab)e.IsInputKey=true;};
  box.KeyDown+=(_,e)=>{
   e.SuppressKeyPress=true;
   if(Modifier(e.KeyCode))return;
   try{box.Text=Format(Parse(Format(e.KeyData)));box.SelectAll();}
   catch(Exception ex){PanelForm.Warn(ex.Message);}
  };
 }
 public bool Hit(){
  bool b=Down(k&Keys.KeyCode)&&Down(Keys.ControlKey)==k.HasFlag(Keys.Control)&&Down(Keys.ShiftKey)==k.HasFlag(Keys.Shift)&&Down(Keys.Menu)==k.HasFlag(Keys.Alt);
  bool now=b&&!held;held=b;return now;
 }
}
