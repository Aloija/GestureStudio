// Weighted clustering over occupied RGB cells. Use original channel means for output.
static class PhotoPalette{
 // Both modes use precisely the same luminance thresholds, including half-to-even rounding.
 public static void Tonal(byte[] pixels,int count,bool gray){
  int Index(int i)=>(int)Math.Round(((pixels[i]*19+pixels[i+1]*183+pixels[i+2]*54)>>8)*(count-1)/255d);
  var bins=new Cell[count];
  if(!gray)for(int i=0;i<pixels.Length;i+=4){
   int alpha=pixels[i+3];ref var cell=ref bins[Index(i)];
   cell.N+=alpha;cell.B+=pixels[i]*alpha;cell.G+=pixels[i+1]*alpha;cell.R+=pixels[i+2]*alpha;
  }
  var palette=new byte[count*3];
  for(int j=0;j<count;j++){
   var v=(byte)(j*255/(count-1));var (b,g,r)=gray||bins[j].N==0?((int)v,(int)v,(int)v):bins[j].Mean();
   palette[3*j]=(byte)b;palette[3*j+1]=(byte)g;palette[3*j+2]=(byte)r;
  }
  for(int i=0;i<pixels.Length;i+=4){int j=Index(i)*3;pixels[i]=palette[j];pixels[i+1]=palette[j+1];pixels[i+2]=palette[j+2];}
 }
 struct Cell{
  public long B,G,R,N;
  public void Add(Cell x){B+=x.B;G+=x.G;R+=x.R;N+=x.N;}
  public (int b,int g,int r) Mean()=>((int)((B+N/2)/N),(int)((G+N/2)/N),(int)((R+N/2)/N));
 }
 static int Distance((int b,int g,int r) x,(int b,int g,int r) y){
  int b=x.b-y.b,g=x.g-y.g,r=x.r-y.r;
  return 2*b*b+4*g*g+3*r*r;
 }
 public static Color[] Reduce(byte[] data,int count,bool apply=true){
  int Key(int i)=>(data[i]>>3)|((data[i+1]>>3)<<5)|((data[i+2]>>3)<<10);
  var bins=new Cell[32768];var keys=new List<int>();Cell total=default;
  for(int i=0;i<data.Length;i+=4){
   int w=data[i+3];if(w==0)continue;
   int key=Key(i);ref var bin=ref bins[key];
   if(bin.N==0)keys.Add(key);
   bin.B+=data[i]*w;bin.G+=data[i+1]*w;bin.R+=data[i+2]*w;bin.N+=w;
  }
  if(keys.Count==0)return Array.Empty<Color>();
  foreach(int key in keys)total.Add(bins[key]);
  var centers=new[]{total.Mean()}.ToList();var map=new int[bins.Length];
  // Split the cluster with the most residual error along its most variable channel.
  while(centers.Count<Math.Min(count,keys.Count)){
   var variance=new long[centers.Count*3];
   foreach(int k in keys){
    var a=bins[k].Mean();var c=centers[map[k]];int j=map[k]*3;long n=bins[k].N;
    variance[j]+=2*n*(a.b-c.b)*(a.b-c.b);
    variance[j+1]+=4*n*(a.g-c.g)*(a.g-c.g);
    variance[j+2]+=3*n*(a.r-c.r)*(a.r-c.r);
   }
   int axis=Array.IndexOf(variance,variance.Max());int split=axis/3;
   Cell low=default,high=default;Cell cluster=default;
   foreach(int k in keys)if(map[k]==split)cluster.Add(bins[k]);
   foreach(int k in keys)if(map[k]==split){
    var a=bins[k].Mean();
    long d=(axis%3) switch{0=>a.b*cluster.N-cluster.B,1=>a.g*cluster.N-cluster.G,_=>a.r*cluster.N-cluster.R};
    if(d<=0)low.Add(bins[k]);else high.Add(bins[k]);
   }
   if(high.N==0||low.N==0)break;
   centers[split]=low.Mean();centers.Add(high.Mean());
   for(int pass=0;pass<12;pass++){
    var sums=new Cell[centers.Count];bool changed=false;
    foreach(int k in keys){
     var color=bins[k].Mean();int best=0,min=int.MaxValue;
     for(int j=0;j<centers.Count;j++){
      int dist=Distance(color,centers[j]);if(dist<min){min=dist;best=j;}
     }
     changed|=map[k]!=best;map[k]=best;sums[best].Add(bins[k]);
    }
    for(int j=0;j<sums.Length;j++)if(sums[j].N>0)centers[j]=sums[j].Mean();
    if(!changed)break;
   }
  }
  if(apply)for(int i=0;i<data.Length;i+=4)if(data[i+3]!=0){
   var c=centers[map[Key(i)]];data[i]=(byte)c.b;data[i+1]=(byte)c.g;data[i+2]=(byte)c.r;
  }
  return centers.Select(c=>Color.FromRgb((byte)c.r,(byte)c.g,(byte)c.b)).Distinct().OrderBy(c=>54*c.R+183*c.G+19*c.B).ToArray();
 }
 public static Color[] Extract(BitmapSource image,int count){
  double factor=Math.Min(1,420d/Math.Max(image.PixelWidth,image.PixelHeight));
  if(factor<1)image=new TransformedBitmap(image,new ScaleTransform(factor,factor));
  var src=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
  var pixels=new byte[src.PixelWidth*src.PixelHeight*4];src.CopyPixels(pixels,src.PixelWidth*4,0);
  return Reduce(pixels,count,false);
 }
}
