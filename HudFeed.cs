using System.Threading.Channels;

// The encoder publishes complete, independently decodable one-second GOPs.
// OCR can fall behind or exit without ever back-pressuring capture or REC.
sealed class HudFeed {
 readonly int fps;
 readonly Channel<(byte[] Init,byte[] Fragment)> queue=Channel.CreateBounded<(byte[],byte[])>(
  new BoundedChannelOptions(2){SingleReader=true,SingleWriter=true,FullMode=BoundedChannelFullMode.DropOldest});
 public HudFeed(int frameRate){fps=frameRate;}
 public void Offer(byte[] init,byte[] fragment)=>queue.Writer.TryWrite((init,fragment));
 public void Complete()=>queue.Writer.TryComplete();
 public bool Finished=>queue.Reader.Completion.IsCompleted;
 internal string Arguments(bool gpu){
  string decoder=gpu?"-hwaccel d3d11va -hwaccel_output_format d3d11 -threads:v 1":"-threads:v 2";
  string download=gpu?"hwdownload,format=nv12,":"";
  // Select before downloading to RAM. Passthrough never fills gaps with old frames.
  string sample=$"select='gt(floor(n*4/{fps}),floor((n-1)*4/{fps}))',"+download+"scale=1920:-2:flags=fast_bilinear";
  return "-hide_banner -loglevel error -probesize 32 -analyzeduration 0 -filter_threads 1 "+decoder+
   " -f mp4 -i pipe:0 -map 0:v:0 -an -vf "+Tool.Q(sample)+
   " -fps_mode passthrough -c:v mjpeg -threads:v 1 -q:v 3 -flush_packets 1 -f image2pipe pipe:1";
 }
 static void Stop(Process p){try{if(!p.HasExited)p.Kill();}catch{}}
 async Task WriteFragments(Stream input,CancellationToken cancel){
  bool first=true;
  await foreach(var item in queue.Reader.ReadAllAsync(cancel)){
   if(first){await input.WriteAsync(item.Init,cancel);first=false;}
   await input.WriteAsync(item.Fragment,cancel);
  }
  input.Close();
 }
 async Task Decode(bool gpu,Stream output,CancellationToken token){
  using var local=CancellationTokenSource.CreateLinkedTokenSource(token);
  using var decoder=Process.Start(Tool.Cmd("ffmpeg",Arguments(gpu)));
  using var reg=local.Token.Register(()=>Stop(decoder));
  var err=decoder.StandardError.ReadToEndAsync();
  var send=WriteFragments(decoder.StandardInput.BaseStream,local.Token);
  var read=decoder.StandardOutput.BaseStream.CopyToAsync(output,65536,local.Token);
  try{
   var first=await Task.WhenAny(send,read);
   await first;
   if(first==read&&!send.IsCompleted)throw new IOException("Dekoder zakończył pracę.");
   await Task.WhenAll(send,read);
   await decoder.WaitForExitAsync(token);
   if(decoder.ExitCode!=0)throw new IOException("Dekoder OCR • "+(await err).Trim());
  }finally{
   local.Cancel();
   try{await Task.WhenAll(send,read,err);}catch{}
  }
 }
 public async Task Pump(Process helper,Action<string> state,CancellationToken token){
  var input=helper.StandardInput.BaseStream;
  try{
   try{await Decode(true,input,token);}
   catch(Exception)when(!token.IsCancellationRequested&&!helper.HasExited){
    state("OCR • przełączam dekodowanie na CPU");
    await Decode(false,input,token);
   }
  }catch(Exception e){if(!token.IsCancellationRequested)state("OCR • "+e.Message);}
  finally{try{input.Close();}catch{}}
 }
}
