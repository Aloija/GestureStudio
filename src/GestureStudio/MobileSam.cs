using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
partial class Studio {
 static readonly object samGate=new();
 static InferenceSession encoder,decoder;
 static WeakReference<BitmapSource> lastImage=new(null);
 static DenseTensor<float> embedding;
 static (Point pt,bool add)[] lastClicks;
 static bool[] lastMask; static int lastVariant; static float[] cachedLogits;
 static InferenceSession LoadSam(string part){
  using var stream=typeof(Studio).Assembly.GetManifestResourceStream("mobile-sam-"+part+".onnx");
  byte[] bytes=new byte[stream.Length];stream.ReadExactly(bytes);
  using var options=new SessionOptions{IntraOpNumThreads=Math.Clamp(Environment.ProcessorCount/2,1,6)};
  return new InferenceSession(bytes,options);
 }
 // Keep only recent cumulative masks for one image, packed to one bit per pixel.
 static readonly List<(int count,WandStep last,System.Collections.BitArray bits)> snapshots=new();
 static WandStep[] previousSteps=Array.Empty<WandStep>();
 static WeakReference<BitmapSource> composedImage=new(null);
 static BitmapSource ComposeSelection(BitmapSource src,WandStep[] steps,int mode){
  if(!composedImage.TryGetTarget(out var image)||image!=src){
   snapshots.Clear();previousSteps=Array.Empty<WandStep>();composedImage.SetTarget(src);
  }
  int common=0;
  while(common<Math.Min(previousSteps.Length,steps.Length)&&previousSteps[common]==steps[common])common++;
  snapshots.RemoveAll(s=>s.count>common);
  previousSteps=steps;
  double ratio=Math.Min(1,1024d/Math.Max(src.PixelWidth,src.PixelHeight));
  int w=Math.Max(1,(int)Math.Round(src.PixelWidth*ratio)),h=Math.Max(1,(int)Math.Round(src.PixelHeight*ratio));
  var merged=new bool[w*h];int begin=0;
  if(snapshots.Count>0){var prior=snapshots[^1];prior.bits.CopyTo(merged,0);begin=prior.count;}
  for(int j=begin;j<steps.Length;j++){
   var step=steps[j];
   if(step.path!=null)PaintStroke(merged,w,h,step);else{
   // Only run the decoder again when the sweep reaches an unprocessed region.
   if(j>0&&step.group!=null&&steps[j-1].group==step.group){
    int x=Math.Clamp((int)(step.pt.X*w),0,w-1),y=Math.Clamp((int)(step.pt.Y*h),0,h-1);
    if(merged[y*w+x]==step.add)continue;
   }
   Segment(src,new[]{(step.pt,true)},-1,!step.add&&step.variant==0?1:step.variant);
   for(int i=0;i<merged.Length;i++)if(lastMask[i])merged[i]=step.add;
   }
   snapshots.Add((j+1,step,new System.Collections.BitArray(merged)));
   if(snapshots.Count>24)snapshots.RemoveAt(0);
  }
  return RenderMask(w,h,merged,mode);
 }
 // Filter each prediction before merging, so earlier independent clicks survive.
 static bool[] ConnectedMask(bool[] mask,int width,int height,Point click){
  int x=Math.Clamp((int)(click.X*width),0,width-1);
  int y=Math.Clamp((int)(click.Y*height),0,height-1);
  int seed=y*width+x;
  var kept=new bool[mask.Length];
  if(!mask[seed])return kept;
  var pending=new Queue<int>();
  kept[seed]=true;pending.Enqueue(seed);
  // Eight neighbours preserve thin diagonal strands without crossing gaps.
  while(pending.TryDequeue(out int index)){
   int col=index%width,row=index/width;
   int left=Math.Max(0,col-1),right=Math.Min(width-1,col+1);
   for(int r=Math.Max(0,row-1);r<=Math.Min(height-1,row+1);r++)
    for(int c=left;c<=right;c++){
     int i=r*width+c;
     if(!mask[i]||kept[i])continue;
     kept[i]=true;pending.Enqueue(i);
    }
  }
  return kept;
 }
 static BitmapSource Segment(BitmapSource src,(Point pt,bool add)[] seeds,int mode,int variant=0){
  double scale=1024d/Math.Max(src.PixelWidth,src.PixelHeight);
  int sw=Math.Max(1,(int)Math.Round(src.PixelWidth*scale)),sh=Math.Max(1,(int)Math.Round(src.PixelHeight*scale));
  int w=scale>1?src.PixelWidth:sw,h=scale>1?src.PixelHeight:sh;
  if(!lastImage.TryGetTarget(out var old)||old!=src){
   encoder??=LoadSam("encoder");
   var scaled=new TransformedBitmap(src,new ScaleTransform((double)sw/src.PixelWidth,(double)sh/src.PixelHeight));
   var pixels=new byte[sw*sh*4];
   new FormatConvertedBitmap(scaled,PixelFormats.Bgra32,null,0).CopyPixels(pixels,sw*4,0);
   var image=new DenseTensor<float>(new[]{1,3,1024,1024});
   var data=image.Buffer.Span;
   for(int y=0;y<sh;y++)for(int x=0;x<sw;x++){
    int i=(y*sw+x)*4,j=y*1024+x;
    data[j]=(pixels[i+2]-123.675f)/58.395f;
    data[j+1048576]=(pixels[i+1]-116.28f)/57.12f;
    data[j+2097152]=(pixels[i]-103.53f)/57.375f;
   }
   using var result=encoder.Run(new[]{NamedOnnxValue.CreateFromTensor("image",image)});
   embedding=new DenseTensor<float>(result.Single().AsTensor<float>().ToArray(),new[]{1,256,64,64});
   lastImage.SetTarget(src);lastClicks=null;
  }
  bool same=lastClicks!=null&&lastClicks.SequenceEqual(seeds);
  if(same&&variant==lastVariant)return mode<0?null:RenderMask(w,h,lastMask,mode);
  decoder??=LoadSam("decoder");
  var points=new DenseTensor<float>(new[]{1,seeds.Length+1,3});
  for(int i=0;i<seeds.Length;i++){
   points[0,i,0]=(float)(seeds[i].pt.X*sw);points[0,i,1]=(float)(seeds[i].pt.Y*sh);
   points[0,i,2]=seeds[i].add?1:0;
  }
  points[0,seeds.Length,2]=-1;
  if(!same){
  using var masks=decoder.Run(new[]{NamedOnnxValue.CreateFromTensor("embedding",embedding),NamedOnnxValue.CreateFromTensor("points",points)});
  cachedLogits=masks.Single().AsTensor<float>().ToArray();
  }
  var logits=cachedLogits;
  // Rank masks by prompt agreement, then predicted IoU. Never reward extra area.
  double Score(int k){
   double score=logits[262144+k];
   if(seeds.Length>1&&k==0)score+=.15;
   for(int i=0;i<seeds.Length;i++){
    int x=Math.Clamp((int)(points[0,i,0]/4),0,255),y=Math.Clamp((int)(points[0,i,1]/4),0,255);
    if((logits[k*65536+y*256+x]>0)!=seeds[i].add)score-=2;
   }
   return score;
  }
  var ranked=Enumerable.Range(seeds.Length==1?1:0,seeds.Length==1?3:4).OrderByDescending(Score).ToArray();
  int Area(int k){
   int area=0;
   for(int y=0;y<sh/4;y++)for(int x=0;x<sw/4;x++)if(logits[k*65536+y*256+x]>0)area++;
   return area;
  }
  int start=65536*(variant==0?ranked[0]:ranked.OrderBy(Area).ElementAt(variant-1));
  var inside=new bool[w*h];
  for(int y=0;y<h;y++){
   double v=Math.Clamp((y+.5)*sh/(4*h)-.5,0,255);int row=(int)v;v-=row;
   for(int x=0;x<w;x++){
    double u=Math.Clamp((x+.5)*sw/(4*w)-.5,0,255);int col=(int)u;u-=col;
    int a=start+row*256+col,b=row==255?a:a+256,d=col==255?0:1;
    inside[y*w+x]=((1-u)*logits[a]+u*logits[a+d])*(1-v)+((1-u)*logits[b]+u*logits[b+d])*v>0;
   }
  }
  if(seeds.Length==1)inside=ConnectedMask(inside,w,h,seeds[0].pt);
  lastVariant=variant;lastMask=inside;lastClicks=seeds;
  return mode<0?null:RenderMask(w,h,inside,mode);
 }
}

