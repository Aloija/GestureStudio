partial class Studio {
 Image wandLayer;
 bool wandVisible;
 int wandMode,wandVersion;
 void InitWand(){
  wandVisible=false;wandVersion++;
  wandLayer=new Image{IsHitTestVisible=false,Stretch=Stretch.Uniform,RenderTransformOrigin=new Point(.5,.5)};
  foreach(var prop in new[]{RenderTransformProperty,LayoutTransformProperty})
   wandLayer.SetBinding(prop,new System.Windows.Data.Binding(prop.Name){Source=photo});
  frame.Children.Add(wandLayer);
 }
 void ClearWand(bool erase){
  wandVersion++;if(wandLayer!=null)wandLayer.Source=null;
  if(erase){sketch.Removed=null;sketch.Restored=false;wandVisible=false;sketch.Future.Clear();sketch.Seeds.Clear();}
 }
 record struct WandStep(Point pt,bool add,int variant);
 void DeleteSelection(){
  if(sketch.Seeds.Count==0)return;
  sketch.Removed=sketch.Seeds.ToArray();sketch.Restored=false;
  sketch.Future.Clear();sketch.Seeds.Clear();wandVisible=true;RefreshWand();
 }
 void WandHistory(bool redo){
  if(sketch.Removed!=null){
   if(!redo&&sketch.Seeds.Count==0&&!sketch.Restored){
    sketch.Seeds.AddRange(sketch.Removed);sketch.Restored=true;wandVisible=true;RefreshWand();return;
   }
   if(redo&&sketch.Restored&&sketch.Future.Count==0){DeleteSelection();return;}
  }
  var steps=sketch.Seeds;
  if(redo){if(!sketch.Future.TryPop(out var step))return;steps.Add(step);}
  else{if(steps.Count==0)return;sketch.Future.Push(steps[^1]);steps.RemoveAt(steps.Count-1);}
  wandVisible=true;RefreshWand();
 }
 void WandMenu(){
  int variant=sketch.Seeds.Count==0?-1:sketch.Seeds[^1].variant;
  void Choose(int v){
   if(sketch.Seeds.Count==0)return;
   sketch.Seeds[^1]=sketch.Seeds[^1] with {variant=v};wandVisible=true;RefreshWand();
  }
  void Mode(int m){wandMode=m;wandVisible=true;RefreshWand();}
  MenuAt(frame,(MenuState("Контур",wandMode==0),()=>Mode(0)),
   (MenuState("Сплошной силуэт на фото",wandMode==1),()=>Mode(1)),
   (MenuState("Чёрное на белом",wandMode==2),()=>Mode(2)),
   (MenuState("Белое на чёрном",wandMode==3),()=>Mode(3)),
   (MenuState("Последняя область · автоматически",variant==0),()=>Choose(0)),
   (MenuState("Последняя область · маленькая",variant==1),()=>Choose(1)),
   (MenuState("Последняя область · средняя",variant==2),()=>Choose(2)),
   (MenuState("Последняя область · большая",variant==3),()=>Choose(3)),
   (wandVisible?"Скрыть":"Показать",()=>{wandVisible=!wandVisible;RefreshWand();}),
   ("Очистить выделение · Del",DeleteSelection));
 }
 async void RefreshWand(){
  int id=++wandVersion;var src=raw;
  var seeds=sketch.Seeds.ToArray();int mode=wandMode;PaintTools();
  if(!wandVisible||src==null||!seeds.Any(s=>s.add)){wandLayer.Source=null;if(artInfo?.Text=="MobileSAM…")artInfo.Text="";return;}
  try{
   artInfo.Text="MobileSAM…";var result=await Task.Run(()=>{lock(samGate)return id==wandVersion?ComposeSelection(src,seeds,mode):null;});
   if(id==wandVersion&&src==raw){wandLayer.Source=result;if(artInfo.Text=="MobileSAM…")artInfo.Text="";}
  }catch(Exception e){if(id==wandVersion){artInfo.Text="Ошибка MobileSAM";ReportError(e);}}
 }
 static BitmapSource RenderMask(int w,int h,bool[] inside,int mode){int n=w*h; var output=new int[n];
  const int black=unchecked((int)0xff000000);
  for(int k=0;k<n;k++){
   bool on=inside[k];
   if(mode==0){
    if(k%w>0&&inside[k-1]!=on||k%w<w-1&&inside[k+1]!=on||k>=w&&inside[k-w]!=on||k<n-w&&inside[k+w]!=on)
     output[k]=on?black:-1;
   }else output[k]=mode==1?(on?black:0):on==(mode==2)?black:-1;
  }
  var result=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,output,w*4);
  result.Freeze();return result;
 }
}




