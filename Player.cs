using static PanelForm;
partial class Editor{
 readonly Panel viewport=new(){Width=680,Height=348,BackColor=Color.Black};
 readonly System.Windows.Forms.Integration.ElementHost host=new(){Dock=DockStyle.Fill,BackColor=Color.Black,TabStop=false};
 readonly System.Windows.Controls.MediaElement media=new(){
  LoadedBehavior=System.Windows.Controls.MediaState.Manual,UnloadedBehavior=System.Windows.Controls.MediaState.Close,
  Stretch=System.Windows.Media.Stretch.Uniform,Volume=1,IsHitTestVisible=false
 };
 readonly System.Windows.Forms.Timer clock=new(){Interval=33};
 Button playback;
 bool playing,opened,updating,released;
 void InitPlayer(){
  playback=B("\u25B6 Odtw\u00f3rz",TogglePlayback);
  frame.Dock=DockStyle.Fill;viewport.Controls.Add(frame);viewport.Controls.Add(host);host.Child=media;
  frame.BringToFront();
  media.MediaOpened+=(_,_)=>{if(released)return;opened=true;if(playing)PlayHere();};
  media.MediaEnded+=(_,_)=>{if(released||!playing)return;PauseVideo();slider.Value=slider.Maximum;};
  media.MediaFailed+=(_,e)=>{
   if(released)return;
   opened=false;PauseVideo();playback.Enabled=false;
   result.Text="Nie uda\u0142o si\u0119 odtworzy\u0107 klipu. "+e.ErrorException.Message;
  };
  clock.Tick+=(_,_)=>{
   if(!playing||!opened)return;
   updating=true;
   try{slider.Value=Math.Clamp((int)Math.Round(media.Position.TotalSeconds*info.Fps),0,slider.Maximum);}
   finally{updating=false;}
  };
  Load+=(_,_)=>{media.Source=new Uri(Path.GetFullPath(file));media.Pause();};
 } void PlayHere(){
  var seek=TimeSpan.FromSeconds(At);
  host.Visible=true;host.BringToFront();media.Play();media.Position=seek;clock.Start();
 }
 void TogglePlayback(){
  if(playing){
   PauseVideo();
   if(opened)slider.Value=Math.Clamp((int)Math.Round(media.Position.TotalSeconds*info.Fps),0,slider.Maximum);
   return;
  }
  if(slider.Value==slider.Maximum)slider.Value=0;
  version++;wait.Stop();playing=true;playback.Text="II  Pauza";
  if(opened)PlayHere();
 }
 public void PlayPause(){if(playback.Enabled)TogglePlayback();} public void PauseVideo(){
  if(!playing)return;
  playing=false;clock.Stop();if(opened)media.Pause();
  playback.Text="\u25B6 Odtw\u00f3rz";
  wait.Stop();wait.Start();
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys key){
  if(key==Keys.Space&&playback.Enabled&&!levels.Any(n=>n.ContainsFocus)&&!mb.ContainsFocus){
   TogglePlayback();return true;
  }
  return base.ProcessCmdKey(ref msg,key);
 }
}
