using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;
class Reader { static readonly int[] P0={124,12,125,14,11,8,9,7,37,8,36,5,144,2,146,0,57,10,59,10,153,14,155,11,92,9,93,5,86,14,84,12,71,5,69,5,103,2,101,3,85,8,84,6,23,4,20,3,81,4,82,3,61,1,61,3,149,14,151,11,128,4,129,4,132,10,132,14,24,7,27,9,49,10,51,10,142,5,140,7,175,4,172,2,163,6,160,7,111,14,110,11,139,4,136,0,130,13,128,14,71,3,69,2,72,1,75,4,93,14,93,10,143,10,141,12,116,3,118,4,156,14,159,11,171,14,168,10,133,1,134,3,41,4,43,1,53,14,53,10,155,4,153,3,131,9,130,7,6,2,6,4,41,11,42,14,44,7,45,5,76,12,77,10,19,14,16,13,179,4,179,1,172,10,175,12,156,4,157,0,106,5,104,5,163,10,163,14,138,8,136,7,19,4,17,4,108,8,110,5,116,11,117,13,64,6,65,7,51,1,51,3,34,4,35,4,37,14,36,12,62,8,61,6,111,1,111,3,75,10,73,12,34,7,35,8,47,12,44,14,112,1,112,3,28,1,31,2,122,10,120,14,152,6,152,8,104,14,106,14,14,6,13,9,30,14,28,12,116,9,118,9,100,8,103,6,63,12,60,10,68,14,71,12,115,9,112,5,87,4,87,0,169,1,168,3,127,3,124,4,91,4,90,2,64,13,65,11,3,7,3,9,136,14,138,13,99,9,97,6,91,14,88,13,104,1,105,3,34,12,35,11,122,9,123,7,91,8,89,6,156,5,158,9,53,1,55,0,4,5,4,9,81,9,83,5,46,1,44,0,81,14,83,12,97,14,99,12,149,4,151,2,49,8,51,6,2,14,2,12,23,8,20,8,25,1,26,2,114,14,112,10,144,9,144,7,4,14,4,10,177,11,179,10,76,9,77,9,125,9,126,9,54,6,55,5,149,8,151,8,11,13,8,10,170,7,168,9,101,14,100,11,12,13,13,13,132,6,133,9,74,5,72,7,1,1,1,3,162,1,163,3,41,7,43,7,121,4,122,3,166,8,164,8,166,14,164,14,164,1,164,3,23,11,20,13,24,14,25,12,11,4,9,4,144,11,145,10,58,8,59,5,59,1,59,3,99,1,97,3,175,5,173,7,64,3,66,4,12,3,15,4,37,4,38,0,178,8,179,9,142,4,143,4,29,7,28,9,92,1,94,2,19,9,17,8};
 static readonly int[] P1={187,4,184,3,210,13,211,14,160,4,162,2,70,12,68,10,34,6,35,8,141,8,141,5,206,2,206,4,12,4,14,3,5,8,5,9,30,4,28,3,159,4,156,0,103,12,100,13,195,2,192,2,196,5,197,9,166,14,167,14,66,14,67,10,29,6,30,7,189,1,190,3,82,14,81,12,19,5,16,5,103,7,101,5,228,3,230,1,205,5,206,7,127,1,124,3,219,10,218,12,229,7,230,8,113,2,115,4,144,4,144,0,42,14,42,10,90,5,89,9,91,3,91,4,121,11,122,14,149,10,150,14,32,14,35,14,159,9,156,5,183,14,180,10,138,8,139,5,172,14,172,10,2,0,2,2,201,8,203,9,55,2,52,2,211,4,208,2,187,5,184,6,103,1,101,3,160,7,162,9,212,5,213,6,79,12,76,14,196,10,197,11,3,9,1,5,143,11,140,13,80,0,80,2,129,9,131,6,44,14,45,14,187,10,185,14,179,14,179,11,98,9,96,7,85,14,87,14,95,8,92,8,227,8,225,9,171,14,168,14,59,14,57,10,188,7,189,6,203,13,203,10,69,3,71,2,137,14,139,10,47,5,44,7,132,1,135,0,37,9,36,7,178,0,178,2,170,4,169,2,118,14,119,11,39,14,36,13,12,9,14,6,224,12,225,11,6,13,7,14,86,8,85,5,57,0,57,2,212,1,214,2,43,5,43,8,51,0,51,2,220,1,220,4,59,9,57,8,12,10,14,10,144,14,146,12,114,13,113,14,44,4,45,4,200,1,202,3,109,14,111,14,22,4,20,3,104,1,105,4,196,4,197,4,182,3,183,4,113,5,115,7,105,7,105,9,155,10,152,12,218,7,219,8,195,12,195,14,208,9,209,7,7,3,4,2,90,12,89,14,66,8,66,5,219,2,216,4,179,8,178,7,151,3,148,1,149,9,148,6,223,9,220,5,180,6,182,6,95,10,92,11,78,1,79,2,1,13,1,10,224,4,227,3,98,1,96,0,24,12,26,14,153,4,154,1,231,14,230,10,92,2,94,3,85,2,86,3,121,9,123,5,162,14,162,11,33,4,33,3,129,12,131,10,23,13,22,10,104,14,105,10,73,3,72,1,108,7,110,8,215,14,212,10,83,6,83,9,204,10,205,11,121,2,123,4,64,4,65,3,129,1,131,3,156,14,156,10,21,9,21,6,29,12,30,11,97,12,96,14,154,7,152,8,63,1,60,2,24,6,26,9,175,9,172,5,68,6,68,9,8,0,8,4,144,5,145,7,173,0,172,2,143,2,142,4,221,10,222,12,10,11,8,14,191,14,189,10,109,1,111,1,137,2,139,4,11,6,9,9};
 static readonly int[] P4={50,9,49,5,126,4,126,2,43,4,41,2,79,0,76,1,84,11,85,14,69,11,71,13,55,1,52,0,142,7,140,5,31,13,29,14,21,13,23,11,115,4,113,2,128,4,130,3,260,6,262,8,95,4,95,0,57,10,59,14,117,13,119,14,103,1,100,1,223,14,221,10,247,13,245,14,132,5,134,7,108,13,110,14,135,4,133,2,102,9,100,6,58,4,58,0,22,9,23,7,8,2,11,4,14,9,12,5,83,11,80,11,52,9,52,6,260,14,260,11,131,11,128,10,9,9,11,6,26,9,24,6,149,4,151,1,242,7,240,6,259,8,256,7,267,4,267,2,108,8,111,9,58,9,56,5,248,13,249,11,26,13,24,11,35,13,33,10,1,4,3,4,124,10,127,10,123,5,123,7,224,14,227,14,237,5,239,6,142,10,140,12,1,11,3,10,23,4,20,0,103,13,100,14,249,4,249,2,107,8,105,7,247,5,244,8,15,4,14,1,31,5,28,5,255,4,253,3,235,12,232,14,146,8,144,5,67,5,64,5,266,5,267,7,230,5,228,9,4,1,4,4,19,12,16,10,81,5,80,9,72,3,75,1,69,8,71,9,136,14,139,14,95,5,93,9,113,8,115,7,44,14,46,10,232,5,232,9,81,4,80,3,271,13,268,12,14,13,12,10,113,13,115,12,136,4,139,4,224,5,227,7,221,4,223,2,151,9,149,7,48,14,48,10,33,4,35,1,117,5,119,8,142,0,143,3,95,13,93,11,44,5,46,9,147,4,146,2,32,5,33,7,132,13,134,11,251,5,249,7,252,13,254,12,146,10,144,14,108,1,111,2,239,4,236,3,75,14,72,11,60,1,60,3,72,5,73,7,31,4,28,1,242,13,240,11,42,10,40,10,8,13,11,10,259,4,259,2,36,13,39,10,71,4,69,3,131,8,128,9,230,13,228,14,1,9,3,6,105,4,107,2,127,5,127,9,51,3,48,4,269,4,268,2,252,6,253,9,89,13,91,14,86,4,87,0,7,8,4,6,152,4,155,3,266,13,264,14,36,6,39,7,260,4,263,4,66,3,64,4,152,8,154,9,52,14,53,12,24,4,25,1,96,5,99,6,86,6,84,7,247,4,245,4,256,13,259,12,232,4,235,3,44,4,47,2,237,13,239,11,148,14,149,11,7,13,4,10,43,9,41,7,60,9,60,5,16,4,16,0,123,4,120,0,96,13,98,10,240,4,240,0,224,4,224,2,91,7,89,5,123,13,120,10,152,13,154,10,96,4,99,1,220,5,221,8,91,4,90,0,116,4,116,2,230,4,230,2,36,4,37,2,104,14,107,11,136,5,136,9,271,8,268,7,16,5,17,7};
 static readonly int[] P5={24,4,25,0,199,0,198,4,195,3,192,1,60,1,61,4,34,5,33,8,26,14,24,12,175,7,172,9,58,2,56,4,177,4,179,3,58,10,56,14,180,6,183,8,48,5,48,7,179,14,177,12,45,6,47,9,148,14,149,12,70,9,70,5,189,6,190,9,165,14,167,12,26,9,24,7,0,5,2,6,72,5,74,7,13,13,15,14,72,10,73,12,45,4,45,2,160,5,160,9,68,4,70,4,168,4,170,3,43,5,40,9,58,9,56,5,7,9,4,5,41,14,40,10,167,4,164,0,174,10,173,14,44,10,45,12,23,4,20,2,180,14,183,10,36,14,39,10,30,12,28,12,167,5,167,7,8,12,10,14,194,9,192,6,158,14,159,10,8,9,11,9,153,4,153,2,191,12,189,13,7,2,4,3,35,14,33,10,67,5,64,9,183,4,180,3,185,14,184,10,43,4,43,2,19,13,18,14,13,4,15,0,185,4,184,0,193,12,195,13,31,7,28,9,7,14,4,12,161,4,160,0,148,5,149,8,199,9,196,8,3,1,3,4,158,4,159,3,153,12,155,14,21,14,23,12,163,13,160,11,21,6,23,7,152,6,155,7,34,4,33,2,187,9,184,8,36,4,36,2,14,6,15,9,67,4,64,4,16,4,16,0,170,6,168,7,16,5,18,7,8,3,11,3,149,4,151,3,36,6,39,9,73,2,75,4,55,1,55,4,199,10,197,12,170,14,168,12,158,6,159,9,0,11,3,11,191,4,190,1,176,6,177,9,70,10,68,11};

 // Sparse bright/dark comparisons on the fixed Polish HUD lettering.
 // Only sample stable words, skipping player names and variable backgrounds.
 static readonly int[] Eye={9,6,11,6,12,17,13,15,15,7,17,8,14,12,12,14,27,12,29,14,17,11,17,9,14,8,12,6,12,3,14,4,11,18,9,20,23,14,22,12,9,14,10,13,17,18,17,20,23,16,21,15,2,10,0,9,5,12,3,14,10,3,11,5,17,2,15,0,19,11,18,9,19,2,19,0,6,11,8,10,24,15,26,17,23,6,22,8,20,3,18,5,9,16,11,15,18,12,20,14,21,18,22,19,13,2,12,0,5,7,3,6,19,18,18,20,23,5,21,5,24,5,26,3,11,2,9,1,27,8,29,6,20,17,20,15,7,15,6,17,13,18,12,20,7,5,6,3};
 static readonly int[] Ty={20,2,20,0,15,5,16,3,5,5,3,3,5,15,4,17,18,9,20,9,21,3,21,5,6,14,7,12,18,7,20,7,5,12,3,13,13,2,14,0,14,6,12,8,5,6,3,6,6,2,6,0,6,15,6,17,17,9,15,11,6,11,8,9,20,3,18,3,5,2,3,0,17,14,15,12,6,3,8,5,14,4,12,5,15,6,17,6,9,2,11,0,6,7,8,8,2,2,2,0,21,2,23,2,5,11,3,9,17,15,15,17};
 static readonly int[] Victory={150,30,157,39,50,13,52,12,167,55,161,51,23,27,21,23,8,31,0,30,139,23,134,28,171,56,176,58,25,32,27,37,30,4,38,3,49,48,40,42,183,16,187,19,169,7,164,0,109,10,107,15,61,53,67,51,76,24,70,20,119,28,110,26,122,37,129,33,51,53,52,59,67,10,63,19,148,47,140,47,176,23,174,20,167,24,160,29,178,33,174,38,167,43,161,40,185,55,186,59,140,12,145,12,27,13,20,11,171,14,175,14,182,38,185,30,60,29,63,20,155,6,150,2,50,6,56,1,95,45,99,45,31,24,38,22,153,20,158,28,49,14,40,10,182,20,183,28,135,40,138,40,184,47,188,44,50,44,59,41,153,19,158,12,86,54,80,59,95,17,99,10,124,14,129,15,91,20,96,23,58,28,55,23,182,7,181,0,62,31,67,35,10,4,13,1,171,8,175,9,49,24,41,23,65,45,67,49,48,31,41,32,20,50,20,59,148,51,148,59,125,53,120,59,136,8,132,0,21,48,26,47,170,44,177,49,28,7,24,3,126,8,129,2,16,29,18,23,9,4,1,7,9,56,5,58,108,8,102,2,82,5,81,0,96,39,92,33,31,19,37,15,32,47,38,43,103,26,100,28,110,48,119,40,136,16,130,16,108,49,100,47,64,4,69,0,12,13,17,10,109,51,101,50,116,34,119,38,80,46,81,41,49,55,40,58,77,39,70,37,9,19,1,16,77,47,70,43,139,30,130,37,19,50,13,52,121,42,129,40,47,4,44,0,7,29,0,29,166,11,162,19,122,20,126,27,87,19,81,18,94,55,99,57,15,31,13,39,87,20,81,29,114,54,119,59,77,14,70,19,79,5,70,1,30,31,39,31,51,31,59,35,142,24,145,20,109,39,106,37,19,47,13,49,150,40,153,42,34,55,37,59,140,9,143,2,169,30,161,33,7,49,1,48,117,8,118,0,78,51,77,59,96,5,99,0,142,34,140,39,118,16,113,13};
 static readonly int[] Victim={7,13,4,10,15,4,15,1,33,14,35,10,19,13,16,10,7,5,4,7,31,4,31,1,34,6,32,7,19,6,16,7,52,4,55,0,16,4,16,2,79,3,76,4,73,2,75,0,22,4,23,0,3,4,0,3,48,10,51,11,44,5,46,9,62,1,63,3,8,4,10,4,68,1,68,3,61,14,60,11,43,5,40,7,3,14,3,11,41,4,40,2,24,4,27,2,76,9,79,8,12,13,15,12,29,13,30,11,20,14,22,11,65,8,67,5,20,5,22,6,50,4,48,0,65,1,67,3,41,14,43,10,47,12,45,11,24,13,27,14,76,13,78,13,75,10,73,14,56,11,56,14,65,13,67,10,24,9,27,5,53,13,55,13,39,5,36,8,29,6,31,7,2,6,0,5,56,5,58,9,39,14,37,10,8,10,10,12,4,4,5,2,39,4,39,2,32,4,32,2,48,6,48,8,75,7,72,6,12,8,15,7,53,9,55,8,8,9,9,5,44,4,45,1};
 // Verify the spectator eye and the word TY independently of the longer text.
 // All scan frames are normalized to 1920 pixels wide by the recorder.
 static bool Anchor(byte[] a,int[] pat,int x,int y,int rx,int ry,int contrast,int percent){
  int required=(pat.Length/4*percent+99)/100;
  for(int j=y-ry;j<=y+ry;j++)for(int i=x-rx;i<=x+rx;i++){
   int p=j*W+i,good=0;
   for(int k=0;k<pat.Length;k+=4){
    int hi=p+pat[k]+W*pat[k+1],lo=p+pat[k+2]+W*pat[k+3];
    if(a[4*hi+1]-a[4*lo+1]>contrast&&++good>=required)return true;
    if(good+(pat.Length-k-4)/4<required)break;
   }
  }
  return false;
 }
 const int W=1920;
 static double Gold(byte[] a,int h,int x,int y,int w,int height){
  int total=0,n=0;
  for(int j=y*h/270;j<(y+height)*h/270;j+=3)
   for(int i=x*4;i<(x+w)*4;i+=3){
    int p=(j*W+i)*4,b=a[p],g=a[p+1],r=a[p+2];total++;
    if(r>155&&g>118&&b<123&&r>b+72&&g>b+48)n++;
   }
  return (double)n/Math.Max(1,total);
 }
 // The white prefix "Gracz TY" is common to both ZABIL and ZGINAL.
 // Check the red letter shapes separately, including the last two letters.
 static readonly int[] PlayerPrefix={24,4,25,0,60,1,61,4,34,5,33,8,26,14,24,12,58,2,56,4,58,10,56,14,48,5,48,7,45,6,47,9,70,9,70,5,26,9,24,7,0,5,2,6,13,13,15,14,72,10,73,12,45,4,45,2,68,4,70,4,43,5,40,9,58,9,56,5,7,9,4,5,41,14,40,10,44,10,45,12,23,4,20,2,36,14,39,10,30,12,28,12,8,12,10,14,8,9,11,9,7,2,4,3,35,14,33,10,67,5,64,9,43,4,43,2,19,13,18,14,13,4,15,0,31,7,28,9,7,14,4,12,3,1,3,4,21,14,23,12,21,6,23,7,34,4,33,2,36,4,36,2,14,6,15,9,67,4,64,4,16,4,16,0,16,5,18,7,8,3,11,3,36,6,39,9,55,1,55,4,0,11,3,11,70,10,68,11};
 static readonly int[] DiedInk={3,1,6,3,3,7,1,11,4,13, 14,1,11,5,11,9,17,7,18,11,14,13,
  25,1,25,5,25,10,25,13, 31,2,31,9,31,12,35,7,39,2,39,10,
  48,1,46,6,51,7,48,9,44,13,52,13, 57,2,57,6,57,10,60,13};
 static readonly int[] DiedGaps={2,4,7,10,14,4,21,6,28,8,35,2,34,11,42,3,48,6,48,13,53,4,60,3,62,8,67,11};
 static bool RedAt(byte[] pixels,int x,int y){
  int i=4*(y*W+x),r=pixels[i+2];
  return r>90&&r-pixels[i+1]>40&&r-pixels[i]>34;
 }
 static bool DiedWord(byte[] pixels,int x,int y,double scale){
  for(int dx=-3;dx<=3;dx++)for(int dy=-2;dy<=2;dy++){
   int good=0,tail=0,gaps=0;
   for(int k=0;k<DiedInk.Length;k+=2){
    int u=x+dx+(int)Math.Round((77+DiedInk[k])*scale);
    if(RedAt(pixels,u,y+dy+DiedInk[k+1])){good++;if(DiedInk[k]>=44)tail++;}
   }
   if(good<26||tail<8)continue;
   for(int k=0;k<DiedGaps.Length;k+=2){
    int u=x+dx+(int)Math.Round((77+DiedGaps[k])*scale);
    if(!RedAt(pixels,u,y+dy+DiedGaps[k+1]))gaps++;
   }
   if(gaps>=10&&good+gaps>=38)return true;
  }
  return false;
 }
 // All Polish templates require the same TY anchor. Locate it once per
 // image, including the low-contrast variant for snow and bright sky.
 static int[] Candidates(byte[] pixels,int h){
  int lo=h*63/100,hi=h*76/100,n=Ty.Length/4;
  int need=(n*75+99)/100,faint=(n*68+99)/100;
  int[] offsets=new int[2*n];
  for(int k=0;k<2*n;k++)offsets[k]=4*(Ty[k*2]+W*Ty[k*2+1]);
  var hits=new System.Collections.Generic.HashSet<int>();
  for(int y=lo-3;y<=hi+1;y++)for(int x=320;x<1340;x++){
   int q=4*(y*W+x)+1,strong=0,weak=0;
   for(int k=0;k<n;k++){
    int d=pixels[q+offsets[k*2]]-pixels[q+offsets[k*2+1]];
    if(d>18)strong++;
    if(d>6)weak++;
    if(weak+n-1-k<faint)break;
   }
   if(weak<faint)continue;
   for(int j=Math.Max(lo,y-1);j<=Math.Min(hi,y+3);j++)for(int i=x-4;i<=x+4;i++){
    int p=j*W+i;
    if(strong>=need||pixels[4*p+1]>=190)hits.Add(p);
   }
  }
  return hits.OrderByDescending(p=>p/W).ThenBy(p=>p%W).ToArray();
 }
 static int Find(int[] candidates,byte[] pixels,int h,int[] pat,int red,int start,int end){
  int n=pat.Length/4;
  for(int percent=96;percent<=106;percent+=2){
   double scale=percent/100.0;
   int[] offsets=new int[2*n];
   for(int k=0;k<2*n;k++)offsets[k]=(int)Math.Round(pat[2*k]*scale)+W*(int)Math.Round(pat[2*k+1]*scale);
   int tx=(int)Math.Round((pat==P0?162:pat==Victim?59:52)*scale);
   foreach(int q in candidates){
     int x=q%W-tx,y=q/W;
     if(x<start||x>=end)continue;
     int p=y*W+x,good=0;
     for(int k=0;k<n;k++){
      if(pixels[(p+offsets[k*2])*4+1]-pixels[(p+offsets[k*2+1])*4+1]>8)good++;
      if((k==11&&good<8)||(k==31&&good<21))break;
     }
     if(good*100<72*n)continue;
     if(red!=0){
      int count=0,yellow=0;
      for(int j=0;j<16;j++)for(int i=0;i<50;i++){
       int z=(p+W*j+(int)(red*scale)+i)*4;
       if(pixels[z+1]-pixels[z]>52&&pixels[z+1]>120){yellow++;continue;}
       if(pixels[z+2]>110&&pixels[z+2]-pixels[z+1]>35&&pixels[z+2]-pixels[z]>30)count++;
      }
      if(count<42||yellow>count)continue;
     }
     if(pat==PlayerPrefix&&!DiedWord(pixels,x,y,scale))continue;
     return y;
    }
  }
  return -1;
 }
 static byte[] scratch;
 static string Hud(byte[] data){
  using(var ms=new MemoryStream(data))
  using(var bmp=new System.Drawing.Bitmap(ms)){
   int h=bmp.Height;if(bmp.Width!=W||h<600||h>1600)return "";
   if(scratch==null||scratch.Length!=W*h*4)scratch=new byte[W*h*4];
   byte[] a=scratch;
   var bits=bmp.LockBits(new System.Drawing.Rectangle(0,0,W,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
   try{System.Runtime.InteropServices.Marshal.Copy(bits.Scan0,a,0,a.Length);}finally{bmp.UnlockBits(bits);}
   if(Anchor(a,Eye,37,165,7,9,65,78))return "VAR_SPECTATOR";
   if((Anchor(a,Victory,60,144,6,6,32,70)&&Gold(a,h,15,36,233,15)>.18&&Gold(a,h,430,10,19,19)>.12&&Gold(a,h,14,32,232,3)<.1)||
      (Gold(a,h,150,18,180,44)>.22&&Gold(a,h,150,85,180,44)>.22&&Gold(a,h,140,151,200,42)>.2&&Gold(a,h,162,220,156,40)>.20&&Gold(a,h,10,10,110,220)<.04&&
       Gold(a,h,140,72,200,5)<.12&&Gold(a,h,140,139,200,5)<.12))
    return "MECZYK WYGRANY KURCZAK PODANY";
   int[] l=Candidates(a,h);
   if(l.Length==0)return "";
   int own=Find(l,a,h,P0,0,660,1130),knock=Find(l,a,h,P1,0,285,860);
   int finish=Find(l,a,h,P4,160,360,880),kill=Find(l,a,h,P5,83,320,880);
   int died=Find(l,a,h,PlayerPrefix,83,320,960);
   int death=Find(l,a,h,Victim,-60,700,1250);
   // "Gracz TY" at the START of a kill line resembles "gracza TY"
   // at the END of a death line. A complete actor+verb match on the
   // same baseline is more specific, even when the background is red.
   int outgoing=Math.Max(finish,kill);
   if(death>=0&&outgoing>=0&&Math.Abs(death-outgoing)<=5)death=-1;
   int bottom=Math.Max(death,Math.Max(Math.Max(own,knock),outgoing));
   if(died>=0&&died>=bottom-5)return "GRACZ TY ZGINAL";
   if(bottom<0)return "";
   if(bottom==death)return "GRACZ X ZABIL GRACZA TY";
   if(bottom==own)return "GRACZ X ZNEUTRALIZOWAL TY";
   if(bottom==knock)return "GRACZ TY ZNEUTRALIZOWAL GRACZA";
   return bottom==finish?"GRACZ TY WRESZCIE ZABIL GRACZA":"GRACZ TY ZABIL GRACZA";
  }
 }

 [System.Runtime.InteropServices.DllImport("kernel32.dll",SetLastError=true)]
 static extern bool GetFileTime(Microsoft.Win32.SafeHandles.SafeFileHandle handle,IntPtr created,IntPtr accessed,out long modified);
 static DateTime currentFrame;
 static async Task<string> Read(string path,OcrEngine engine,DateTime previous){
  byte[] image;
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   // Legacy file input for offline HUD tests. Check the same handle we read.
   long writeTime;
   if(!GetFileTime(f.SafeFileHandle,IntPtr.Zero,IntPtr.Zero,out writeTime))throw new IOException();
   currentFrame=DateTime.FromFileTimeUtc(writeTime);
   if(currentFrame==previous)return null;
   image=new byte[f.Length];int pos=0;while(pos<image.Length){int n=f.Read(image,pos,image.Length-pos);if(n==0)throw new IOException();pos+=n;}
  }
  return await Recognize(image,engine);
 }
 static async Task<string> Recognize(byte[] image,OcrEngine engine,bool compact=false){
  string hud=Hud(image);if(hud=="VAR_SPECTATOR"||hud.StartsWith("MECZYK"))return hud; using(var stream=new InMemoryRandomAccessStream()){
   using(var writer=new DataWriter(stream)){writer.WriteBytes(image);await writer.StoreAsync();writer.DetachStream();}
   stream.Seek(0);var decoder=await BitmapDecoder.CreateAsync(stream);
   // Most messages live in the centre. Retain one full-screen scan per
   // four frames for win banners and non-standard HUD configurations.
   var crop=new BitmapTransform{Bounds=new BitmapBounds{X=decoder.PixelWidth/10,Y=decoder.PixelHeight/2,
    Width=decoder.PixelWidth*8/10,Height=decoder.PixelHeight*34/100}};
   using(var bmp=compact?await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore,crop,
     ExifOrientationMode.IgnoreExifOrientation,ColorManagementMode.DoNotColorManage):await decoder.GetSoftwareBitmapAsync()){
    var result=await engine.RecognizeAsync(bmp);
    // Never let a visual template override map or pre-match text.
    if(!compact&&Regex.IsMatch(result.Text.ToUpperInvariant(),
      @"REJESTR\s+MECZU|MATCH\s+LOG|(?:ROZGRYWKA|MECZ|GRA)\s+(?:ROZPOCZNIE|ZACZYNA)|ZACZYNA\s+SI[ĘE]\s+ZA|OCZEKIWANIE\s+NA\s+GRACZY|MATCH\s+STARTS\s+IN|WAITING\s+FOR\s+PLAYERS"))
     return "VAR_INACTIVE";
    if(hud.Length>0){
     var words=result.Lines.SelectMany(l=>l.Words).Where(w=>w.BoundingRect.Height>=7&&w.BoundingRect.Height<=35)
      .OrderBy(w=>w.BoundingRect.Y+w.BoundingRect.Height/2).ToList();
     var rows=new StringBuilder("VAR_HINT "+hud);
     while(words.Count>0){
      double y=words[0].BoundingRect.Y+words[0].BoundingRect.Height/2;
      var row=words.TakeWhile(w=>w.BoundingRect.Y+w.BoundingRect.Height/2-y<13).OrderBy(w=>w.BoundingRect.X).ToList();
      words.RemoveRange(0,row.Count);
      double screenY=y+(compact?crop.Bounds.Y:0);
      if(screenY>decoder.PixelHeight*.53&&screenY<decoder.PixelHeight*.76)
       rows.Append("\n"+string.Join(" ",row.Select(w=>w.Text)));
     }
     return rows.ToString();
    }
    return string.Join("\n",result.Lines.Select(l=>l.Text));
   }
  }
 }
 // Consecutive MJPEG images come only from the local analysis decoder.
 // One output line per complete image, even if it contains no HUD text.
 static void ReadStream(OcrEngine engine){
  byte[] block=new byte[65536];
  using(var input=Console.OpenStandardInput())
  using(var frame=new MemoryStream()){
   bool ff=false,ready=false;int count=0;
   for(;;){
    int n=input.Read(block,0,block.Length),start=0;
    if(n==0)break;
    for(int i=0;i<n;i++){
     if(ff&&block[i]==0xd9){
      frame.Write(block,start,i-start+1);start=i+1;
      string text=Recognize(frame.ToArray(),engine,count++%4!=0).GetAwaiter().GetResult();
      frame.SetLength(0);
      if(!ready){Console.WriteLine("READY");ready=true;}
      Console.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(text)));
     }
     ff=block[i]==0xff;
    }
    if(start<n)frame.Write(block,start,n-start);
    if(frame.Length>16777216)throw new IOException("Niepoprawny strumien OCR");
   }
  }
 }
 static int Main(string[] args){
  try{
   if(args.Length==2&&args[1]=="--hud"){foreach(var file in Directory.GetFiles(args[0],"*.jpg"))Console.WriteLine(Path.GetFileName(file)+" "+Hud(File.ReadAllBytes(file)));return 0;}
   var engine=OcrEngine.TryCreateFromUserProfileLanguages();
   if(engine==null)throw new Exception("Brak zainstalowanego jezyka OCR.");
   if(args[0]=="--stream"){ReadStream(engine);return 0;}
   string path=args[0];int fails=0;bool ready=false;
   DateTime lastFrame=DateTime.MinValue;
   while(Directory.Exists(Path.GetDirectoryName(path))){
    if(File.Exists(path))try{
     string text=Read(path,engine,lastFrame).GetAwaiter().GetResult();
     if(text==null){Thread.Sleep(40);continue;}
     lastFrame=currentFrame;
     if(!ready){Console.WriteLine("READY");ready=true;}
     Console.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(text)));fails=0;
     if(args.Length>1)return 0;
    }catch(Exception){if(++fails>5)throw;}
    Thread.Sleep(205);
   }
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
 }
}
