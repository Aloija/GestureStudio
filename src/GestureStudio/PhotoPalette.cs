// Weighted clustering over occupied RGB cells. Use original channel means for output.
static class PhotoPalette{
 // Keep the original evenly spaced levels. Require every band to contain visible pixels.
 // Both color and grayscale use the same alpha-weighted partition.
 public static void Tonal(byte[] pixels,int count,bool gray){
  int Luma(int i)=>(pixels[i]*19+pixels[i+1]*183+pixels[i+2]*54)>>8;
  var hist=new Cell[256];
  for(int i=0;i<pixels.Length;i+=4){
   int a=pixels[i+3];ref var cell=ref hist[Luma(i)];
   cell.N+=a;cell.B+=pixels[i]*a;cell.G+=pixels[i+1]*a;cell.R+=pixels[i+2]*a;
  }
  var values=Enumerable.Range(0,256).Where(v=>hist[v].N>0).ToArray();
  int length=values.Length;
  if(length==0)return;
  count=Math.Clamp(count,1,length);
  // Minimum squared error to fixed levels. A value can stay in the current
  // band or start the next one. This preserves nearest rounding when no band is empty.
  var cost=new double[count+1,length+1];
  var split=new int[count+1,length+1];
  for(int j=1;j<=length;j++)cost[0,j]=double.PositiveInfinity;
  for(int band=1;band<=count;band++){
   cost[band,band-1]=double.PositiveInfinity;
   for(int end=band;end<=length;end++){
    int v=values[end-1];
    double stay=cost[band,end-1],advance=cost[band-1,end-1];
    bool start=advance<stay||advance==stay&&band%2==0;
    split[band,end]=start?end-1:split[band,end-1];
    int delta=v*(count-1)-255*(band-1);
    cost[band,end]=Math.Min(stay,advance)+hist[v].N*(double)delta*delta;
   }
  }
  var palette=new (int b,int g,int r)[256];
  int right=length;
  for(int band=count;band>0;band--){
   int left=split[band,right];Cell total=default;
   for(int j=left;j<right;j++)total.Add(hist[values[j]]);
   int tone=count==1?values[0]:(band-1)*255/(count-1);
   var color=gray?(tone,tone,tone):total.Mean();
   for(int j=left;j<right;j++)palette[values[j]]=color;
   right=left;
  }
  for(int i=0;i<pixels.Length;i+=4){
   if(pixels[i+3]==0)continue;
   var c=palette[Luma(i)];
   pixels[i]=(byte)c.b;pixels[i+1]=(byte)c.g;pixels[i+2]=(byte)c.r;
  }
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
