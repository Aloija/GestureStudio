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
  if(erase){wandVisible=false;sketch.Variant=0;sketch.Seeds.Clear();}
 }
 void WandMenu(){
  void Mode(int m){wandMode=m;wandVisible=true;RefreshWand();}
  MenuAt(frame,(MenuState("Контур",wandMode==0),()=>Mode(0)),
   (MenuState("Сплошной силуэт на фото",wandMode==1),()=>Mode(1)),
   (MenuState("Чёрное на белом",wandMode==2),()=>Mode(2)),
   (MenuState("Белое на чёрном",wandMode==3),()=>Mode(3)),
   ("Другой вариант выделения  ·  "+(sketch.Variant+1)+"/3",()=>{if(sketch.Seeds.Count==0)return;sketch.Variant=(sketch.Variant+1)%3;wandVisible=true;RefreshWand();}),
   ("Отменить последний клик",()=>{sketch.Variant=0;var s=sketch.Seeds;if(s.Count>0)s.RemoveAt(s.Count-1);RefreshWand();}),
   (wandVisible?"Скрыть":"Показать",()=>{wandVisible=!wandVisible;RefreshWand();}),
   ("Очистить выделение",()=>{sketch.Variant=0;sketch.Seeds.Clear();RefreshWand();}));
 }
 async void RefreshWand(){
  int id=++wandVersion;var src=raw;
  var seeds=sketch.Seeds.ToArray();int mode=wandMode,variant=sketch.Variant;PaintTools();
  if(!wandVisible||src==null||!seeds.Any(s=>s.add)){wandLayer.Source=null;if(artInfo?.Text=="MobileSAM…")artInfo.Text="";return;}
  try{
   artInfo.Text="MobileSAM…";var result=await Task.Run(()=>{lock(samGate)return id==wandVersion?Segment(src,seeds,mode,variant):null;});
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



