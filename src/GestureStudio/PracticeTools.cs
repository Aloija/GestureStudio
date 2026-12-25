using System.Windows.Shapes;
partial class Studio{
 record Guide(Point A,Point B,bool Infinite=false,int Parts=1,bool Locked=false,string Color="#FFDB91",bool Unit=false,double Step=0,Point? Pivot=null);
 class Sketch{
  public List<Guide> Lines=new();
  public Rect? Crop; public bool CropGrid; public List<WandStep> Seeds=new(); public Stack<WandStep> Future=new(); public WandStep[] Removed; public bool Restored;
  public Stack<(List<Guide>,Rect?)> Undo=new(),Redo=new();
  public void Remember(){Undo.Push((new(Lines),Crop));Redo.Clear();}
  public void Back(bool redo){
   var from=redo?Redo:Undo;if(from.Count==0)return;
   (redo?Undo:Redo).Push((new(Lines),Crop));(Lines,Crop)=from.Pop();
  }
 }
 Dictionary<string,Sketch> drawings=new(CI);
 Sketch sketch=new();
 int chosen=-1,handle;
 bool dragging,showLines,showCrop,original,clone;
 Point down;
 Guide initial;
 Rect oldCrop;
 string artMode="";
 Canvas guides;
 Border toneBar;
 StackPanel scale;
 TextBlock artInfo;
 Border swatch;
 Vector offset;
 void FitCrop(){
  if(sketch.Crop is not Rect crop)return;
  var box=new Rect(ScreenPoint(crop.TopLeft),ScreenPoint(crop.BottomRight));
  if(box.Width<.01||box.Height<.01)return;
  var center=new Point(frame.ActualWidth/2,frame.ActualHeight/2);
  var shift=center-(box.TopLeft+(box.BottomRight-box.TopLeft)*.5);
  double z=Math.Clamp(zoom*Math.Min(frame.ActualWidth/box.Width,frame.ActualHeight/box.Height),.15,30);
  offset=(offset+shift)*(z/zoom);zoom=z;Transform();
 }
 double cropAspect;
 double toneValue=-1;
 string sampleHex;Border priorColor;Ellipse probe;
 Point Relative(Point p)=>new(p.X/Math.Max(1,photo.ActualWidth),p.Y/Math.Max(1,photo.ActualHeight));
 Point ScreenPoint(Point p)=>photo.TranslatePoint(new Point(p.X*photo.ActualWidth,p.Y*photo.ActualHeight),frame);
 Point Norm(Point p)=>Relative(frame.TranslatePoint(p,photo));
 Rect Bounds()=>new(ScreenPoint(new(0,0)),ScreenPoint(new(1,1)));
 double Length(Guide l)=>(ScreenPoint(l.A)-ScreenPoint(l.B)).Length;
 Guide Selected=>chosen>=0&&chosen<sketch.Lines.Count?sketch.Lines[chosen]:null;
 void SwitchSketch(){ ClearWand(false);
  FinishDrag();offset=default;chosen=-1;sketch=new();
  if(current!=null&&!drawings.TryGetValue(current,out sketch))drawings[current]=sketch=new();
  guides.Children.Clear();artInfo.Text="";if(priorColor!=null)priorColor.Visibility=Visibility.Collapsed;toneValue=-1;swatch.Visibility=Visibility.Collapsed;DrawScale();
 }
 void UndoDrawing(bool redo){sketch.Back(redo);chosen=-1;PaintPractice();}
 void ClearPractice(){ClearWand(true);sketch.CropGrid=false;sketch.Remember();sketch.Lines.Clear();sketch.Crop=null;chosen=-1;showLines=showCrop=false;artMode="";frame.Cursor=null;showPalette=showTones=false;DrawScale();RefreshPalette();artInfo.Text="";swatch.Visibility=priorColor.Visibility=Visibility.Collapsed;PaintPractice();PaintTools();}
 void SetArt(string key){
  FinishDrag();
  if(key=="ruler")showLines=artMode!=key;
  if(key=="wand"){wandVisible=artMode!=key;RefreshWand();} if(key=="finder")showCrop=artMode!=key;
  artMode=key==artMode?"":key;
  priorColor.Visibility=Visibility.Collapsed;frame.Cursor=artMode==""?null:Cursors.Cross;chosen=-1;artInfo.Text="";swatch.Visibility=Visibility.Collapsed;toneValue=-1;DrawScale();
  PaintPractice();PaintTools();
 }
 void ToggleTones(){showTones=!showTones;DrawScale();PaintTools();}
 void DrawScale(){
  if(scale==null)return;scale.Children.Clear();toneBar.Visibility=showTones||showPalette?Visibility.Visible:Visibility.Collapsed;
  scale.Visibility=showTones?Visibility.Visible:Visibility.Collapsed;
  colorsBar.Visibility=showPalette?Visibility.Visible:Visibility.Collapsed;
  if(!showTones)return;int count=cfg.SyncTones&&levels>1?levels:Math.Clamp(cfg.ToneCount,2,16);
  for(int j=0;j<count;j++){
   var v=(byte)Math.Round(j*255d/(count-1));
   bool hit=toneValue>=0&&j==(int)Math.Round(toneValue*(count-1));
   var chip=ColorChip(Color.FromRgb(v,v,v),count,$"{v} / 255 · ");
   if(hit){chip.BorderThickness=new Thickness(2);chip.BorderBrush=Ink("#FFAE45");}
   scale.Children.Add(chip);
  }
 }
 static void RailStyle(Button b){b.Width=31;b.Margin=new Thickness(2);b.Padding=new Thickness(0);b.HorizontalAlignment=HorizontalAlignment.Left;}
 Border ArtRail(){
  drawings.Clear();sketch=new();showCrop=showLines=original=false;artMode="";chosen=-1;
  guides=new Canvas{IsHitTestVisible=false,ClipToBounds=true};frame.Children.Add(guides);
  photo.LayoutUpdated+=UpdatePractice;
  frame.MouseLeftButtonDown+=BeginMeasure;frame.MouseMove+=ContinueMeasure;frame.MouseLeftButtonUp+=(_,e)=>{if(wandPath!=null)EndStroke(e.GetPosition(frame));FinishDrag();};
  frame.LostMouseCapture+=(_,_)=>{CancelStroke();dragging=false;};
  frame.MouseRightButtonUp+=(_,e)=>{e.Handled=true;if(artMode=="")SessionPhotoMenu(current);else ArtMenu(e.GetPosition(frame));};
  frame.PreviewMouseWheel+=(_,e)=>{if(artMode!="ruler")return;int idx=Hit(e.GetPosition(frame),out int ignored);if(idx<0)return;
   chosen=idx;var l=Selected;if(l.Infinite&&!sketch.Lines.Any(x=>x.Unit))return;e.Handled=true;Replace(l with{Parts=Math.Clamp(l.Parts+Math.Sign(e.Delta),1,100),Step=0});};
  var rail=artButtons=Col();EffectRow(rail,true);
  foreach(var pair in new[]{("finder","Видоискатель · рамка, перемещение и размер · ПКМ пропорции"),("ruler","Линейка · клик отвес · Shift горизонталь · протяни отрезок · Alt копия · ПКМ меню"),("drop","Пипетка · клик взять цвет · ПКМ настройки")}){
   var b=I(pair.Item1,pair.Item2,()=>SetArt(pair.Item1));
   if(pair.Item1=="drop")rail.Children.Add(Rule());
   RailStyle(b);marks.Add((b,()=>artMode==pair.Item1));rail.Children.Add(b);
  }
  showPalette=showTones=false;
  ScaleButton(rail,false);ScaleButton(rail,true);
  colorsBar=new StackPanel{Orientation=Orientation.Horizontal,Visibility=Visibility.Collapsed};
  scale=new StackPanel{Orientation=Orientation.Horizontal};toneBar=new Border{Child=Col(scale,colorsBar),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Visibility=Visibility.Collapsed};
  artInfo=Single("",12);artInfo.Foreground=Brushes.White;artInfo.MaxWidth=242;artInfo.Cursor=Cursors.Hand;artInfo.MouseLeftButtonDown+=(_,_)=>{if(artMode=="drop"&&sampleHex!=null)try{Clipboard.SetText(sampleHex);}catch{}};
  priorColor=new Border{Width=21,Height=21,CornerRadius=new CornerRadius(4),Visibility=Visibility.Collapsed};swatch=new Border{Width=21,Height=21,CornerRadius=new CornerRadius(4),Visibility=Visibility.Collapsed};
  var box=Tray(FitPage(rail));box.Width=63;return box;
 }
 void MenuAt(UIElement anchor,params (string name,Action act)[] items)=>MenuWithHeader(anchor,null,items);
 void MenuWithHeader(UIElement anchor,FrameworkElement header,params (string name,Action act)[] items){
  var popup=new System.Windows.Controls.Primitives.Popup{StaysOpen=false,AllowsTransparency=true,PlacementTarget=anchor,Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint};
  var list=Col();
  list.MinWidth=162;if(header!=null)list.Children.Add(header);
  foreach(var item in items)list.Children.Add(MenuChoice(item.name,()=>{popup.IsOpen=false;item.act();}));
  var scroll=SlimScroll(list);scroll.MaxHeight=Math.Max(210,ActualHeight-80);popup.Child=MenuPanel(scroll);popup.IsOpen=true;
 }
 void Replace(Guide value){if(Selected==null)return;sketch.Remember();sketch.Lines[chosen]=value;PaintPractice();}
 void DeleteLine(){if(Selected==null)return;sketch.Remember();sketch.Lines.RemoveAt(chosen);chosen=-1;PaintPractice();}
 void ArtMenu(Point p){
  if(artMode=="wand"){WandMenu();return;} if(artMode=="drop"){MenuAt(frame,((cfg.SampleSize==1?"✓":"")+"1 пиксель",()=>cfg.SampleSize=1),((cfg.SampleSize==3?"✓":"")+"3 × 3",()=>cfg.SampleSize=3),((cfg.SampleSize==5?"✓":"")+"5 × 5",()=>cfg.SampleSize=5));return;}
  if(artMode=="finder"){
   void Ratio(double r){cropAspect=r;if(sketch.Crop is Rect c&&r>0){sketch.Remember();var box=new Rect(ScreenPoint(c.TopLeft),ScreenPoint(c.BottomRight));double w=Math.Min(box.Width,box.Height*r);sketch.Crop=new Rect(Norm(box.TopLeft),Norm(box.TopLeft+new Vector(w,w/r)));PaintPractice();}}
   MenuAt(frame,(MenuState("Сетка внутри рамки",sketch.CropGrid),()=>{sketch.CropGrid=!sketch.CropGrid;if(sketch.CropGrid&&gridSize==0)gridSize=lastGrid;DrawGrid();PaintTools();}),("Вписать рамку в окно",FitCrop),("Вернуть масштаб",()=>{offset=default;zoom=1;Transform();}),(MenuState("Свободно",cropAspect==0),()=>Ratio(0)),(MenuState("1 : 1",cropAspect==1),()=>Ratio(1)),(MenuState("3 : 4",cropAspect==.75),()=>Ratio(.75)),(MenuState("4 : 5",cropAspect==.8),()=>Ratio(.8)),(MenuState("2 : 3",cropAspect==2d/3),()=>Ratio(2d/3)),(MenuState("16 : 9",cropAspect==16d/9),()=>Ratio(16d/9)),("Затемнение · "+cfg.Shade+"%",()=>{cfg.Shade=cfg.Shade>=90?30:cfg.Shade+15;PaintPractice();}),("Сбросить рамку",()=>{sketch.Remember();sketch.Crop=null;PaintPractice();}));return;
  }
  chosen=Hit(p,out _);PaintPractice();var l=Selected;
  var items=new List<(string,Action)>();
  if(l!=null){
   items.Add((MenuState("Взять за единицу",l.Unit),()=>{sketch.Remember();for(int i=0;i<sketch.Lines.Count;i++)sketch.Lines[i]=sketch.Lines[i] with{Unit=i==chosen&&!l.Unit};PaintPractice();}));
   if(!l.Infinite||sketch.Lines.Any(x=>x.Unit)){
    items.Add(((l.Parts==1?"Разделить":"Разделить · "+l.Parts)+"  ›",()=>MenuAt(frame,new[]{1,2,3,4,5,6,7,8,10,12,16}.Select(n=>((n==l.Parts?"✓":"")+(n==1?"Без делений":n.ToString()),(Action)(()=>Replace(l with{Parts=n,Step=0})))).ToArray())));
   items.Add(("Своё число делений…",()=>{
    var window=Dialog("Равные части",360,208);var number=Box(l.Parts.ToString(),110);
    window.Body=Card(T("Число делений · 1–100"),number,B("Готово",()=>{if(int.TryParse(number.Text,out int n)&&n>=1&&n<=100){Replace(l with{Parts=n,Step=0});window.Close();}},true));window.ShowDialog();
   }));
   }
    items.Add((MenuState("Закрепить длину",l.Locked),()=>Replace(l with{Locked=!l.Locked})));
  }
  items.Add((MenuState("Угол",cfg.AngleGuide),()=>{cfg.AngleGuide=!cfg.AngleGuide;PaintPractice();}));
  items.Add((MenuState("Привязка",cfg.Snap),()=>cfg.Snap=!cfg.Snap));
  if(l!=null){
   items.Add(("Цвет  ›",()=>MenuAt(frame,new[]{"#FFFFFF","#111111","#FFDB91","#92C9FF","#FFABCA",cfg.Accent}.Select((color,j)=>(MenuState(new[]{"Белый","Чёрный","Жёлтый","Голубой","Розовый","Акцент"}[j],CI.Equals(color,l.Color)),(Action)(()=>Replace(l with{Color=color})))).Append(("Свой цвет…",()=>{var custom=CustomColor(l.Color);if(custom!=null)Replace(l with{Color=custom});})).ToArray())));
   items.Add((MenuState("Продлить до краёв",l.Infinite),()=>Replace(l with{Infinite=!l.Infinite})));
   items.Add(("Удалить",DeleteLine));
  }
  items.Add(("Очистить линии",()=>{sketch.Remember();sketch.Lines.Clear();chosen=-1;PaintPractice();}));MenuAt(frame,items.ToArray());
 }
 void Sample(Point p){
  var src=(BitmapSource)photo.Source;int r=cfg.SampleSize/2;
  int x=Math.Clamp((int)(p.X*src.PixelWidth),0,src.PixelWidth-1),y=Math.Clamp((int)(p.Y*src.PixelHeight),0,src.PixelHeight-1);
  int left=Math.Max(0,x-r),top=Math.Max(0,y-r);
  var area=new Int32Rect(left,top,Math.Min(src.PixelWidth,x+r+1)-left,Math.Min(src.PixelHeight,y+r+1)-top);
  var one=new FormatConvertedBitmap(new CroppedBitmap(src,area),PixelFormats.Bgra32,null,0);
  int count=area.Width*area.Height;var bytes=new byte[count*4];one.CopyPixels(bytes,area.Width*4,0);
  byte Channel(int k)=>(byte)(Enumerable.Range(0,count).Sum(j=>bytes[j*4+k])/count);
  var red=Channel(2);var g=Channel(1);var b=Channel(0);
  if(swatch.Visibility==Visibility.Visible){priorColor.Background=swatch.Background;priorColor.Visibility=Visibility.Visible;priorColor.ToolTip=sampleHex;}
  swatch.Background=new SolidColorBrush(Color.FromRgb(red,g,b));swatch.Visibility=Visibility.Visible;
  sampleHex=$"#{red:X2}{g:X2}{b:X2}";toneValue=(red*.299+g*.587+b*.114)/255;
  artInfo.Text=$"{sampleHex}  RGB {red} {g} {b}  ·  {toneValue*10:0.0}";artInfo.ToolTip="Скопировать HEX";DrawScale();
  if(probe!=null)guides.Children.Remove(probe);var at=ScreenPoint(p);
  var flash=probe=new Ellipse{Width=24,Height=24,Stroke=Brushes.White,StrokeThickness=2,Fill=swatch.Background};
  Canvas.SetLeft(flash,at.X+12);Canvas.SetTop(flash,at.Y-30);guides.Children.Add(flash);
  var animation=new System.Windows.Media.Animation.DoubleAnimation(1,0,TimeSpan.FromMilliseconds(850));
  animation.Completed+=(_,_)=>guides.Children.Remove(flash);flash.BeginAnimation(OpacityProperty,animation);
 }
 static Vector Axis(Vector v)=>v.Length<.001?new Vector(1,0):v/v.Length;
 int Hit(Point p,out int h){
  h=0;
  for(int i=sketch.Lines.Count-1;i>=0;i--){
   var l=sketch.Lines[i];var a=ScreenPoint(l.A);var b=ScreenPoint(l.B);var u=Axis(b-a);
   if(i==chosen&&(p-b-u*18).Length<=8){h=3;return i;}
   if((p-a).Length<8){h=1;return i;}if((p-b).Length<8){h=2;return i;}
   double t=(p-a)*u;if((l.Infinite||t>=0&&t<=(b-a).Length)&&(p-a-t*u).Length<=6)return i;
  }return -1;
 }
 void BeginMeasure(object sender,MouseButtonEventArgs e){
  if(artMode==""||loading||raw==null||photo.Source==null||original)return;
  var p=e.GetPosition(frame);var bounds=Bounds();if(!bounds.Contains(p))return;e.Handled=true;
  if(artMode=="wand"){StartStroke(p);return;} if(artMode=="drop"){Sample(Norm(p));return;}
  down=p;sketch.Remember();dragging=frame.CaptureMouse();handle=0;
  if(artMode=="finder"){
   if(e.ClickCount==2){sketch.Crop=null;offset=default;zoom=1;Transform();FinishDrag();return;}
   if(sketch.Crop is Rect c){
    oldCrop=new Rect(ScreenPoint(c.TopLeft),ScreenPoint(c.BottomRight));var hit=oldCrop;hit.Inflate(8,8);
    if(hit.Contains(p)){
     handle=(Math.Abs(p.X-oldCrop.Left)<8?1:Math.Abs(p.X-oldCrop.Right)<8?2:0)|(Math.Abs(p.Y-oldCrop.Top)<8?4:Math.Abs(p.Y-oldCrop.Bottom)<8?8:0);
     return;
    }
   }handle=16;return;
  }
  chosen=Hit(p,out handle);clone=Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)&&chosen>=0;
  if(clone){sketch.Lines.Add(Selected with{Unit=false});chosen=sketch.Lines.Count-1;handle=0;}
  if(chosen<0){
   var d=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?new Vector(bounds.Width*.22,0):new Vector(0,bounds.Height*.22);
   if(p.X-d.X<bounds.Left)p.X=bounds.Left+d.X;if(p.X+d.X>bounds.Right)p.X=bounds.Right-d.X;
   if(p.Y-d.Y<bounds.Top)p.Y=bounds.Top+d.Y;if(p.Y+d.Y>bounds.Bottom)p.Y=bounds.Bottom-d.Y;
   sketch.Lines.Add(new(Norm(p-d),Norm(p+d),true,Color:cfg.LineColor,Pivot:Norm(down)));chosen=sketch.Lines.Count-1;handle=4;
  }
  initial=Selected;PaintPractice();
 }
 void FinishDrag(){CancelStroke();dragging=false;if(frame?.IsMouseCaptured==true)frame.ReleaseMouseCapture();if(guides!=null)PaintPractice();}
 void ContinueMeasure(object sender,MouseEventArgs e){
  if(!dragging||photo.Source==null)return; if(wandPath!=null){MoveStroke(e.GetPosition(frame));return;}
  var p=e.GetPosition(frame);var bounds=Bounds();var shift=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
  var delta=p-down;if(delta.Length<2)return;
  if(artMode=="finder"){
   if(handle==0){var c=sketch.Crop.Value;var change=Norm(p)-Norm(down);
    var pos=Norm(oldCrop.TopLeft)+change;sketch.Crop=new Rect(new Point(Math.Clamp(pos.X,0,Math.Max(0,1-c.Width)),Math.Clamp(pos.Y,0,Math.Max(0,1-c.Height))),c.Size);}
   else{
    Point fixedEnd=handle==16?down:new Point((handle&1)>0?oldCrop.Right:oldCrop.Left,(handle&4)>0?oldCrop.Bottom:oldCrop.Top);
    if(handle!=16){if((handle&3)==0)p.X=oldCrop.Right;if((handle&12)==0)p.Y=oldCrop.Bottom;}
    p.X=Math.Clamp(p.X,bounds.Left,bounds.Right);p.Y=Math.Clamp(p.Y,bounds.Top,bounds.Bottom);
    var diff=p-fixedEnd;double ratio=shift?(handle==16?1:oldCrop.Width/oldCrop.Height):cropAspect;
    if(ratio>0){double w=Math.Min(Math.Abs(diff.X),Math.Abs(diff.Y)*ratio);p=fixedEnd+new Vector(Math.CopySign(w,diff.X),Math.CopySign(w/ratio,diff.Y));}
    if(Math.Abs(p.X-fixedEnd.X)>2&&Math.Abs(p.Y-fixedEnd.Y)>2)sketch.Crop=new Rect(Norm(fixedEnd),Norm(p));
   }
  }else if(Selected!=null){
   var a=ScreenPoint(initial.A);var b=ScreenPoint(initial.B);
   if(handle==0){
    if(shift){if(Math.Abs(delta.X)>Math.Abs(delta.Y))delta.Y=0;else delta.X=0;}
    sketch.Lines[chosen]=initial with{A=Norm(a+delta),B=Norm(b+delta),Pivot=initial.Pivot is Point center?Norm(ScreenPoint(center)+delta):null};
   }else{
    if(initial.Infinite&&handle!=4){
      var pivotPoint=ScreenPoint(initial.Pivot??(initial.A+(initial.B-initial.A)*.5));
      var oldDirection=Axis(down-pivotPoint);var direction=Axis(p-pivotPoint);
      double theta=Math.Atan2(Vector.CrossProduct(oldDirection,direction),oldDirection*direction);
      if(shift)theta=Math.Round((Math.Atan2(b.Y-a.Y,b.X-a.X)+theta)*12/Math.PI)*Math.PI/12-Math.Atan2(b.Y-a.Y,b.X-a.X);
      Point RotateAt(Point q){var t=q-pivotPoint;return pivotPoint+new Vector(t.X*Math.Cos(theta)-t.Y*Math.Sin(theta),t.X*Math.Sin(theta)+t.Y*Math.Cos(theta));}
      sketch.Lines[chosen]=initial with{A=Norm(RotateAt(a)),B=Norm(RotateAt(b)),Pivot=Norm(pivotPoint)};
      PaintPractice();return;
     }
     var pivot=handle==4?down:handle==1?b:a;var d=p-pivot;
    if(cfg.Snap&&!shift&&handle!=3)foreach(var other in sketch.Lines.Where((_,j)=>j!=chosen)){
     var start=ScreenPoint(other.A);var end=ScreenPoint(other.B);
     foreach(var q in new[]{start,end,start+(end-start)*.5})if((q-p).Length<cfg.SnapRadius)d=q-pivot;
     double length=(end-start).Length;
     double step=other.Unit?0:sketch.Lines.FirstOrDefault(l=>l.Unit) is Guide basis?Length(basis):other.Step*bounds.Width;
     var axis=Axis(end-start);
     foreach(double t in new[]{step,length/other.Parts}){
      if(t<.001)continue;double m=Math.Round(((p-start)*axis)/t)*t;
      if((other.Infinite||m>=0&&m<=length)&&(start+m*axis-p).Length<cfg.SnapRadius)d=start+m*axis-pivot;
     }
     foreach(var second in sketch.Lines.Where((_,i)=>i!=chosen)){
      var aa=ScreenPoint(second.A);var bb=ScreenPoint(second.B);var dir=Axis(bb-aa);
      double cross=Vector.CrossProduct(axis,dir);if(Math.Abs(cross)<.00001)continue;
      double s=Vector.CrossProduct(aa-start,dir)/cross;var hit=start+axis*s;
      if((hit-p).Length<cfg.SnapRadius&&(other.Infinite||s>=0&&s<=length)&&(second.Infinite||(hit-aa)*dir>=0&&(hit-bb)*dir<=0))d=hit-pivot;
     }
    }
    if(shift){double rad=Math.Round(Math.Atan2(d.Y,d.X)*12/Math.PI)*Math.PI/12;d=new Vector(Math.Cos(rad),Math.Sin(rad))*d.Length;}
    if(handle!=4&&(initial.Locked||Keyboard.Modifiers.HasFlag(ModifierKeys.Control)))d=Axis(d)*(b-a).Length;
    if(handle==3){var u=Axis(b-a);d=u*Math.Max(3,(p-pivot)*u-18);}
    if(d.Length>=2){
     double step=handle==3?(initial.Step>0?initial.Step:(b-a).Length/Math.Max(1,bounds.Width)):initial.Step;
     sketch.Lines[chosen]=initial with{A=Norm(handle==1?pivot+d:pivot),B=Norm(handle==1?pivot:pivot+d),Infinite=handle!=4&&initial.Infinite,Step=step};
    }
   }
  }
  PaintPractice();
 }
 Point lastOrigin,lastCorner;
 void UpdatePractice(object sender,EventArgs e){
  if(!photo.IsLoaded||photo.Source==null||sketch.Lines.Count==0&&sketch.Crop==null)return;
  var a=ScreenPoint(new(0,0));var b=ScreenPoint(new(1,1));if(a==lastOrigin&&b==lastCorner)return;lastOrigin=a;lastCorner=b;PaintPractice();
 }
 static IEnumerable<double> Divisions(double length,double step){
  if(step<.001)yield break;
  for(int k=1;k<=1500&&k*step<length-.001;k++)yield return k*step;
 }
 static Point AngleEnd(Point a,Point b)=>Math.Abs(b.X-a.X)>=Math.Abs(b.Y-a.Y)?new Point(b.X,a.Y):new Point(a.X,b.Y);
 void PaintPractice(){ if(sketch.CropGrid)DrawGrid();
  guides.Children.Clear();if(original||photo.Source==null||raw==null)return;
  var bounds=Bounds();guides.Clip=new RectangleGeometry(bounds);
  void Dot(Point p,double size,Brush ink){var shape=new Ellipse{Width=size,Height=size,Fill=ink,Stroke=Brushes.Black,StrokeThickness=1};Canvas.SetLeft(shape,p.X-size/2);Canvas.SetTop(shape,p.Y-size/2);guides.Children.Add(shape);}
  if(showCrop&&sketch.Crop is Rect crop){
   var rect=new Rect(ScreenPoint(crop.TopLeft),ScreenPoint(crop.BottomRight));
   guides.Children.Add(new System.Windows.Shapes.Path{Data=new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(bounds),new RectangleGeometry(rect)),Fill=new SolidColorBrush(Color.FromArgb((byte)(cfg.Shade*2.55),0,0,0))});
   var edge=new Rectangle{Width=rect.Width,Height=rect.Height,Stroke=Brushes.White,StrokeThickness=1};Canvas.SetLeft(edge,rect.X);Canvas.SetTop(edge,rect.Y);guides.Children.Add(edge);
   if(artMode=="finder")foreach(var p in new[]{rect.TopLeft,rect.TopRight,rect.BottomLeft,rect.BottomRight})Dot(p,8,Brushes.White);
  }
  if(!showLines)return;
  var unit=sketch.Lines.FirstOrDefault(l=>l.Unit);double size=unit==null?0:Length(unit);
  for(int j=0;j<sketch.Lines.Count;j++){
   var l=sketch.Lines[j];Point a=ScreenPoint(l.A),b=ScreenPoint(l.B);
   var u=Axis(b-a);var v=new Vector(-u.Y,u.X);double len=(b-a).Length;var ink=Ink(l.Color);
   if(cfg.AngleGuide&&Math.Min(Math.Abs(a.X-b.X),Math.Abs(a.Y-b.Y))>.5){
    var end=AngleEnd(a,b);
    foreach(bool shadow in new[]{true,false})guides.Children.Add(new Line{
     X1=a.X,Y1=a.Y,X2=end.X,Y2=end.Y,Stroke=shadow?Ink("#AD000000"):ink,
     StrokeThickness=shadow?3:1.5,StrokeDashArray=shadow?new DoubleCollection{2,1.5}:new DoubleCollection{4,3}});
   }
   var geom=new StreamGeometry();using(var pen=geom.Open()){
    void Segment(Point x,Point y){pen.BeginFigure(x,false,false);pen.LineTo(y,true,false);}
    void TickAt(Point x,double z)=>Segment(x-v*z*(cfg.TickLength/10d),x+v*z*(cfg.TickLength/10d));
    double extra=l.Infinite?bounds.Width+bounds.Height:0;
    Segment(a-extra*u,b+extra*u);TickAt(a,7);TickAt(b,7);
    double step=!l.Unit&&size>.001?size:l.Infinite?0:l.Step*bounds.Width;
    if(step>0){
     foreach(var t in Divisions(len,step))TickAt(a+t*u,10);
     if(l.Infinite){foreach(var t in Divisions(extra,step))TickAt(a-t*u,10);
      foreach(var t in Divisions(len+extra,step))if(t>len+.001)TickAt(a+t*u,10);}
    }
    if((!l.Infinite||size>.001)&&l.Parts>1)foreach(var t in Divisions(len,len/l.Parts))TickAt(a+t*u,step>0?4:7);
   }
   foreach(bool shadow in new[]{true,false})guides.Children.Add(new System.Windows.Shapes.Path{Data=geom,Stroke=shadow?Ink("#A0000000"):ink,StrokeThickness=(shadow?1.5:0)+cfg.LineWidth/10d+(l.Unit?.75:0)});
   if(j==chosen&&artMode=="ruler"){Dot(a,9,ink);Dot(b,9,ink);Dot(b+18*u,8,Brushes.White);if(l.Infinite&&l.Pivot is Point center)Dot(ScreenPoint(center),6,Brushes.White);}
   double basis=size>0?size:l.Infinite?0:l.Step*bounds.Width;
   if(basis>.001||(!l.Infinite&&l.Parts>1)){
    var label=T(basis>0?$" × {len/basis:0.##} ":$" ÷ {l.Parts} ",12);label.Margin=new Thickness(0);label.Foreground=Brushes.White;label.Background=Ink("#DB171719");
    var pos=a+(b-a)*.5+v*17;Canvas.SetLeft(label,Math.Clamp(pos.X,bounds.Left,Math.Max(bounds.Left,bounds.Right-56)));Canvas.SetTop(label,Math.Clamp(pos.Y,bounds.Top,Math.Max(bounds.Top,bounds.Bottom-20)));guides.Children.Add(label);
   }
  }
 }
}

