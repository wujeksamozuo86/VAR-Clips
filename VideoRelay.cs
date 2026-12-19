using System.Buffers;
using System.Threading.Channels;

// Only compressed video crosses this queue. Brief stalls while AAC is
// waiting for samples must not prevent WGC from acquiring the next frame.
static class VideoRelay{
 public static async Task Copy(Stream encoded,Stream muxInput,CancellationToken cancel){
  var pool=ArrayPool<byte>.Shared;
  var blocks=Channel.CreateBounded<(byte[] Bytes,int Count)>(new BoundedChannelOptions(128){
   SingleReader=true,SingleWriter=true,FullMode=BoundedChannelFullMode.Wait});
  using var local=CancellationTokenSource.CreateLinkedTokenSource(cancel);
  async Task Produce(){
   try{
    while(true){
     byte[] block=pool.Rent(32768);
     try{
      int count=await encoded.ReadAtLeastAsync(block.AsMemory(0,32768),8192,false,local.Token);
      if(count==0)break;
      await blocks.Writer.WriteAsync((block,count),local.Token);
      block=null;
     }finally{if(block!=null)pool.Return(block);}
    }
    blocks.Writer.TryComplete();
   }catch(Exception e){blocks.Writer.TryComplete(e);}
  }
  var producer=Produce();
  try{
   await foreach(var b in blocks.Reader.ReadAllAsync(cancel)){
    try{await muxInput.WriteAsync(b.Bytes.AsMemory(0,b.Count),cancel);}
    finally{pool.Return(b.Bytes);}
   }
  }finally{
   local.Cancel();
   try{muxInput.Close();}catch(IOException){}
   await producer;
   while(blocks.Reader.TryRead(out var b))pool.Return(b.Bytes);
  }
 }
}
