using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

static class FFmpegInstaller {
 const string Archive="https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip";
 const long Limit=512L*1024*1024;
 public static string Folder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VARClips","Tools","FFmpeg");
 public static async Task Install(string folder,IProgress<string> progress,CancellationToken cancel){
  using var client=new HttpClient{Timeout=TimeSpan.FromMinutes(3),MaxResponseContentBufferSize=4096};
  client.DefaultRequestHeaders.UserAgent.ParseAdd("VAR-Clips/0.2.11");
  progress.Report("Sprawdzam najnowsze stabilne wydanie FFmpeg…");
  string sha=(await client.GetStringAsync(Archive+".sha256",cancel).ConfigureAwait(false)).Trim();
  if(!Regex.IsMatch(sha,@"\A[0-9a-fA-F]{64}\z"))throw new InvalidDataException("Brak prawidłowej sumy kontrolnej wydania.");
  using var response=await client.GetAsync(Archive,HttpCompletionOption.ResponseHeadersRead,cancel).ConfigureAwait(false);
  response.EnsureSuccessStatusCode();
  await using var stream=await response.Content.ReadAsStreamAsync(cancel).ConfigureAwait(false);
  await Unpack(stream,response.Content.Headers.ContentLength,sha,folder,progress,cancel).ConfigureAwait(false);
 }
 internal static async Task Unpack(Stream stream,long? length,string sha,string folder,IProgress<string> progress,CancellationToken cancel){
  if(length>Limit)throw new InvalidDataException("Archiwum FFmpeg jest zbyt duże.");
  Directory.CreateDirectory(folder);
  string stage=Path.Combine(folder,"setup-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(stage);
  string zip=Path.Combine(stage,"build.zip"),exe=Path.Combine(stage,"ffmpeg.exe");
  try{
   using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
   byte[] buffer=new byte[131072];long total=0,last=-1;
   await using(var dst=new FileStream(zip,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true)){
    using var idle=CancellationTokenSource.CreateLinkedTokenSource(cancel);
    while(true){
     idle.CancelAfter(TimeSpan.FromSeconds(60));
     int n=await stream.ReadAsync(buffer.AsMemory(),idle.Token).ConfigureAwait(false);
     if(n==0)break;
     total+=n;
     if(total>Limit)throw new InvalidDataException("Przekroczono limit rozmiaru pobieranego pliku.");
     hash.AppendData(buffer,0,n);
     await dst.WriteAsync(buffer.AsMemory(0,n),cancel).ConfigureAwait(false);
     if(total/1048576!=last){
      last=total/1048576;
      progress.Report(length>0?$"Pobieranie FFmpeg • {total*100/length.Value}% • {last} z {length.Value/1048576} MB":$"Pobieranie FFmpeg • {last} MB");
     }
    }
   }
   progress.Report("Sprawdzam sumę kontrolną SHA-256…");
   if(!string.Equals(Convert.ToHexString(hash.GetHashAndReset()),sha,StringComparison.OrdinalIgnoreCase))
    throw new InvalidDataException("Pobrany plik nie zgadza się z sumą SHA-256. Spróbuj ponownie.");
   progress.Report("Rozpakowuję FFmpeg…");
   using(var archive=ZipFile.OpenRead(zip)){
    var entry=archive.Entries.SingleOrDefault(e=>e.FullName.EndsWith("/bin/ffmpeg.exe",StringComparison.OrdinalIgnoreCase));
    if(entry==null||entry.Length<=0||entry.Length>Limit)throw new InvalidDataException("Brak poprawnego pliku ffmpeg.exe w archiwum.");
    using var input=entry.Open();
    await using var file=new FileStream(exe,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true);
    await input.CopyToAsync(file,cancel).ConfigureAwait(false);
   }
   cancel.ThrowIfCancellationRequested();
   progress.Report("Sprawdzam obsługę przechwytywania obrazu…");
   if((await FFmpegSetup.Find(new[]{exe}).ConfigureAwait(false)).path==null)
    throw new InvalidDataException("Pobrana wersja FFmpeg nie obsługuje przechwytywania lub nie uruchamia się.");
   cancel.ThrowIfCancellationRequested();
   File.Move(exe,Path.Combine(folder,"ffmpeg.exe"),true);
  }finally{
   try{File.Delete(exe);File.Delete(zip);Directory.Delete(stage);}catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }
}
