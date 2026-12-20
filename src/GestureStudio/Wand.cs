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
 record struct WandStep(Point pt,bool add,int variant,Point[] path=null,object group=null);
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
  if(redo){if(!sketch.Future.TryPop(out var step))return;steps.Add(step);
   while(step.group!=null&&sketch.Future.TryPeek(out var next)&&next.group==step.group)steps.Add(sketch.Future.Pop());}
  else{if(steps.Count==0)return;var group=steps[^1].group;
   do{sketch.Future.Push(steps[^1]);steps.RemoveAt(steps.Count-1);}while(group!=null&&steps.Count>0&&steps[^1].group==group);}
  wandVisible=true;RefreshWand();
 }
 void WandMenu(){
  var header=Col();
  var area=new ComboBox{ItemsSource=new[]{"Автоматически","Маленькая","Средняя","Большая"},SelectedIndex=wandSize,MinWidth=170,Margin=new Thickness(3)};
  header.Children.Add(T("Область выделения",13));header.Children.Add(area);
  area.SelectionChanged+=(_,_)=>{
   wandSize=area.SelectedIndex;
   if(sketch.Seeds.Count==0||sketch.Seeds[^1].path!=null)return;
   sketch.Seeds[^1]=sketch.Seeds[^1] with {variant=wandSize};wandVisible=true;RefreshWand();
  };
  void Mode(int m){wandMode=m;wandVisible=true;RefreshWand();}
  MenuWithHeader(frame,header,(MenuState("Контур",wandMode==0),()=>Mode(0)),
   (MenuState("Сплошной силуэт на фото",wandMode==1),()=>Mode(1)),
   (MenuState("Чёрное на белом",wandMode==2),()=>Mode(2)),
   (MenuState("Белое на чёрном",wandMode==3),()=>Mode(3)),
   (wandVisible?"Скрыть":"Показать",()=>{wandVisible=!wandVisible;RefreshWand();}),
   ("Очистить выделение",DeleteSelection));
 }
 async void RefreshWand(bool preview=false){
  try{
  int id=++wandVersion;var src=raw;
  var seeds=sketch.Seeds.ToArray();int mode=wandMode;PaintTools();
  if(!wandVisible||src==null||!seeds.Any(s=>s.add)){wandLayer.Source=null;if(artInfo?.Text=="MobileSAM…")artInfo.Text="";return;}
  try{
   artInfo.Text="MobileSAM…";var result=await Task.Run(()=>{lock(samGate)return id==wandVersion?ComposeSelection(src,seeds,mode):null;});
   if(id==wandVersion&&src==raw){wandLayer.Source=result;if(artInfo.Text=="MobileSAM…")artInfo.Text="";}
  }catch(Exception e){if(id==wandVersion){artInfo.Text="Ошибка MobileSAM";ReportError(e);}}
  }finally{if(preview){previewBusy=false;if(previewPending){previewPending=false;PreviewSweep();}}}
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





