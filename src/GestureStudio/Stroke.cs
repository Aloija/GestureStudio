partial class Studio{
 WrapPanel batchButtons;
 int brushAction=1;
 readonly List<Dictionary<string,Mask>> past=new(),future=new();
 Dictionary<string,Mask> undo{
  get=>past.LastOrDefault();
  set{if(value==null)past.Clear();else{past.Add(value);if(past.Count>50)past.RemoveAt(0);}future.Clear();}
 }
 void HistoryStep(bool redo){
  var src=redo?future:past;var dest=redo?past:future;if(src.Count==0)return;
  var snapshot=src[^1];src.RemoveAt(src.Count-1);var reverse=new Dictionary<string,Mask>(CI);
  foreach(var (f,v) in snapshot){reverse[f]=cfg.Tags.GetValueOrDefault(f);if(v==0)cfg.Tags.Remove(f);else cfg.Tags[f]=v;}
  dest.Add(reverse);resolved.Clear();stampStatus=stampedPath=null;Save();if(collection==0)Rows();ReloadGallery();
 }
 string HistoryTip(string file){
  var entries=cfg.Log.Where(x=>CI.Equals(file,x.File)).ToList();
  return entries.Count==0?"Пока не нарисовано":$"Рисунков · {entries.Count}   {Clock(entries.Sum(x=>x.Seconds))}   {entries.Max(x=>x.Date):dd.MM.yyyy}";
 }
 Dictionary<string,double> offsets=new(CI);
 double treePosition;
 void RememberPosition(){
  if(!managing||collection!=0||pendingFolder!=null||active==null||galleryScroll==null)return;
  cfg.LastFolder=active.Key;offsets[active.Key]=galleryScroll.VerticalOffset;treePosition=treeView.VerticalOffset;
 }
 void RestorePosition(){
  var path=active?.Key;if(path==null||!offsets.TryGetValue(path,out double pos))return;
  Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{if(managing&&collection==0&&path==active?.Key){galleryScroll.ScrollToVerticalOffset(pos);treeView.ScrollToVerticalOffset(treePosition);}}));
 }
 FrameworkElement BrushControls(){
  var modes=new System.Windows.Controls.Primitives.UniformGrid{Rows=1};int j=1;
  foreach(var text in new[]{"+ Добавить","− Снять"}){int idx=j++;var mode=Small(text,()=>{brushAction=idx;Highlights();},brushAction==idx);mode.Padding=new Thickness(2,7,2,7);mode.ToolTip=new[]{"Выделять","Добавлять","Снимать"}[idx];modes.Children.Add(mode);}
  var slots=Row();bool empty=false;
  for(int k=1;k<=9;k++){
   int slot=k;var mask=cfg.BrushesByNumber.GetValueOrDefault(slot)&activeBits;
   if(mask==0&&empty)continue;if(mask==0)empty=true;
   void Store(){if(paintMask==0)cfg.BrushesByNumber.Remove(slot);else cfg.BrushesByNumber[slot]=paintMask;Save();PaintInspector();}
   var b=Small(mask==0?"+":k+" "+cfg.BrushNames.GetValueOrDefault(k,""),()=>{if(mask==0)Store();else{paintMask=mask;Highlights();}},mask!=0&&mask==paintMask);
   b.Padding=new Thickness(7,5,7,5);b.Margin=new Thickness(1);b.ToolTip=mask==0?"Сохранить текущий набор":Summary(mask)+" · ПКМ заменить или очистить";
   b.MouseRightButtonUp+=(_,_)=>MenuAt(b,("Сохранить текущую кисть",Store),("Название…",()=>{var w=Dialog("Кисть "+slot,330,180);var field=Box(cfg.BrushNames.GetValueOrDefault(slot,""));field.MaxLength=18;w.Body=Card(field,Small("Сохранить",()=>{cfg.BrushNames[slot]=field.Text.Trim();w.Close();PaintInspector();},true));w.ShowDialog();}),("Освободить",()=>{cfg.BrushNames.Remove(slot);cfg.BrushesByNumber.Remove(slot);Save();PaintInspector();}));
   slots.Children.Add(b);
  }
  return Col(modes,Single(paintMask==0?"Выбери теги кисти":Summary(paintMask),12,muted),slots);
 }
 bool SlotKey(KeyEventArgs e,bool preview,string file=null){
  int k=(int)e.Key-(int)Key.D0;if(k<1||k>9||Keyboard.Modifiers!=ModifierKeys.None)return false;
  Mask bit=cfg.BrushesByNumber.GetValueOrDefault(k)&activeBits;if(bit==0)return false;
  e.Handled=true;if(e.IsRepeat)return true;
  if(preview){ApplyBatch(bit,0,new[]{file});return true;}
  InspectTags();paintMask=bit;brushMode=true;brushAction=1;Highlights();return true;
 }
 HashSet<string> stroke;
 DispatcherTimer scrollStroke;
 void HookStroke(){
  var host=viewport;
  scrollStroke?.Stop();
  scrollStroke=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(35)};
  scrollStroke.Tick+=(_,_)=>{
   if(stroke==null)return;
   var pos=Mouse.GetPosition(host);
   double delta=pos.Y<25?-18:pos.Y>host.ActualHeight-25?18:0;
   if(delta!=0){galleryScroll.ScrollToVerticalOffset(galleryScroll.VerticalOffset+delta);TrackStroke();}
  };
  host.MouseMove+=(_,_)=>{if(stroke!=null)TrackStroke();};
  host.MouseLeftButtonUp+=(_,_)=>{if(host.IsMouseCaptured)host.ReleaseMouseCapture();};
  host.LostMouseCapture+=(_,_)=>FinishStroke();
 }
 bool selectStroke;
 void BeginStroke(string f,bool select=false){
  selectStroke=select;
  if(!selectStroke&&brushAction!=0&&paintMask==0){Toast("Выбери теги кисти");return;}
  if(!viewport.CaptureMouse())return;stroke=new(CI);scrollStroke.Start();Visit(f);
 }
 void TrackStroke(){
  foreach(var pair in visible){
   var tile=pair.Value.tile;
   if(new Rect(tile.RenderSize).Contains(Mouse.GetPosition(tile))){Visit(pair.Key);break;}
  }
 }
 void Visit(string f){
  if(!stroke.Add(f))return;
  if(visible.TryGetValue(f,out var v)){v.tile.BorderBrush=accent;v.tick.Visibility=Visibility.Visible;((TextBlock)v.tick.Child).Text=!selectStroke&&brushAction==2?"−":"✓";}
 }
 void FinishStroke(){
  if(stroke==null)return;scrollStroke.Stop();var files=stroke.ToArray();stroke=null;
  if(selectStroke||brushAction==0){selection.UnionWith(files);Highlights();return;}
  stampStatus=(brushAction==2?"Снято · ":"Назначено · ")+files.Length;stampedPath=files.LastOrDefault();
  stampAdded=brushAction==1;ApplyBatch(stampAdded?paintMask:0,stampAdded?0:paintMask,files);
 }
}
