partial class Studio{
 static Dictionary<string,string> paths=new(){
 ["topic107"]="M3,7 V2 H8 M16,2 H21 V7 M3,17 V22 H8 M16,22 H21 V17 M10,6 A2,2 0 1 1 14,6 A2,2 0 1 1 10,6 M7,14 L9,10 H15 L17,14 M12,10 V14 L9,20 M12,14 L15,20",
 ["topic108"]="M3,7 V2 H8 M16,2 H21 V7 M3,17 V22 H21 V17 M9.5,6 A2.5,2.5 0 1 1 14.5,6 A2.5,2.5 0 1 1 9.5,6 M6,16 L8,11 H16 L18,16 M9,12 V17 L8,22 M15,12 V17 L16,22",
 ["topic114"]="M3,7 V2 H8 M16,2 H21 V7 M3,17 V22 H21 V17 M9,6 A3,3 0 1 1 15,6 A3,3 0 1 1 9,6 M6,18 L7,11 H17 L18,18 M9,14 V18 L8,22 M15,14 V18 L16,22 M12,20 V22",
 ["topic109"]="M3,7 V2 H8 M16,2 H21 V7 M3,17 V22 H21 V17 M8.5,7 A3.5,3.5 0 1 1 15.5,7 A3.5,3.5 0 1 1 8.5,7 M5,19 L6,14 Q12,11 18,14 L19,19 M8,16 L9,22 M16,16 L15,22",
 ["topic110"]="M3,7 V2 H8 M16,2 H21 V7 M3,17 V22 H21 V17 M8,8 A4,5 0 1 1 16,8 A4,5 0 1 1 8,8 M5,22 V18 Q12,12 19,18 V22",
 ["topic111"]="M3,7 V2 H8 M16,2 H21 V7 M3,17 V22 H21 V17 M7,9 A5,6 0 1 1 17,9 A5,6 0 1 1 7,9 M5,22 Q12,14 19,22",
 ["topic112"]="M2,7 V2 H7 M17,2 H22 V7 M2,17 V22 H7 M17,22 H22 V17 M5,10 A7,9 0 1 1 19,10 A7,9 0 1 1 5,10 M9,9 V10 M15,9 V10 M10,15 H14",
 ["topic113"]="M2,7 V2 H7 M17,2 H22 V7 M2,17 V22 H7 M17,22 H22 V17 M2,12 Q12,1 22,12 Q12,23 2,12 Z M9,12 A3,3 0 1 1 15,12 A3,3 0 1 1 9,12",
 ["bookmark"]="M6,3 H18 V21 L12,16 6,21 Z",
 ["expandAll"]="M6,9 L12,3 18,9 M6,15 L12,21 18,15",
 ["collapseAll"]="M6,3 L12,9 18,3 M6,21 L12,15 18,21",
 ["tree"]="M3,4 H21 V20 H3 Z M9,4 V20",
 ["filter"]="M3,4 H21 L14,12 V19 L10,21 V12 Z",
 ["sort"]="M3,5 H15 M3,10 H12 M3,15 H9 M18,4 V20 M14,16 L18,20 22,16",
 ["search"]="M3,10 A7,7 0 1 1 17,10 A7,7 0 1 1 3,10 M15,15 L21,21",
 ["focus"]="M2,8 V3 H7 M17,3 H22 V8 M22,16 V21 H17 M7,21 H2 V16 M9,12 A3,3 0 1 0 15,12 A3,3 0 1 0 9,12",["sun"]="M7,12 A5,5 0 1 1 17,12 A5,5 0 1 1 7,12 M12,1 V4 M12,20 V23 M1,12 H4 M20,12 H23 M4,4 L6,6 M18,18 L20,20 M4,20 L6,18 M18,6 L20,4",
 ["ruler"]="M2,16 L16,2 22,8 8,22 Z M7,11 L10,14 M11,7 L14,10 M15,3 L18,6",
 ["slope"]="M3,19 H22 M3,19 L19,4 M10,19 Q10,16 8,14",
 ["plumb"]="M4,3 H20 M12,3 V16 M9,16 H15 L12,21 Z",
 ["finder"]="M3,9 V4 H9 M15,4 H21 V9 M3,15 V20 H9 M15,20 H21 V15",
 ["point"]="M12,2 V7 M12,17 V22 M2,12 H7 M17,12 H22 M5,12 A7,7 0 1 1 19,12 A7,7 0 1 1 5,12",
 ["drop"]="M4,16 L14,6 18,10 8,20 3,21 Z M12,5 L19,12 M16,7 L20,3 22,5 18,9",
 ["palette"]="M12,2 C25,2 25,16 17,15 C10,14 19,22 12,22 A10,10 0 0 1 12,2 Z M6,11 a1,1 0 1 0 2,0 a1,1 0 1 0 -2,0 M10,7 a1,1 0 1 0 2,0 a1,1 0 1 0 -2,0 M15,8 a1,1 0 1 0 2,0 a1,1 0 1 0 -2,0",
 ["tones"]="M2,6 H22 V18 H2 Z M7,6 V18 M12,6 V18 M17,6 V18 M3,7 V17 M5,7 V17",
 ["film"]="M2,5 H22 V19 H2 Z M8,5 V19 M16,5 V19",
 ["topic48"]="M2,18 H22 M6,5 L12,12 18,5 M12,2 V12",
 ["topic49"]="M2,6 H22 M6,19 L12,12 18,19 M12,22 V12",
 ["topic50"]="M2,12 Q12,1 22,12 Q12,23 2,12 Z M9,12 A3,3 0 1 1 15,12 A3,3 0 1 1 9,12",
 ["topic14"]="M7,4 H17 V20 H7 Z M9,8 L12,5 15,8 M12,5 V15",
 ["topic15"]="M7,4 H17 V20 H7 Z M9,12 L12,15 15,12 M12,6 V15",
 ["topic16"]="M7,4 H17 V20 H7 Z M10,7 L15,12 10,17 M15,12 H5",
 ["topic17"]="M5,7 L13,3 20,7 V19 L13,23 5,19 Z M13,3 V23",
 ["topic18"]="M3,3 L21,3 16,18 8,18 Z M3,3 L10,13 14,13 21,3 M8,18 L12,22 16,18",
 ["topic19"]="M8,3 Q10,8 12,8 Q14,8 16,3 L21,6 17,13 16,21 H8 L7,13 3,6 Z",
 ["topic20"]="M10,4 A2,2 0 1 1 14,4 A2,2 0 1 1 10,4 M12,7 V14 M5,12 L12,8 19,12 M8,22 L12,14 16,22",
 ["topic21"]="M12,3 A7,7 0 0 1 19,10 Q19,18 14,20 H10 Q5,18 5,10 A7,7 0 0 1 12,3",
 ["topic22"]="M2,17 L7,4 12,17 M7,17 V22 M11,17 L16,2 22,17 M16,17 V22",
 ["topic23"]="M2,21 L10,5 15,13 18,9 23,21 Z M7,11 L10,5 13,11",
 ["topic24"]="M2,7 Q7,3 12,7 Q17,11 22,7 M2,13 Q7,9 12,13 Q17,17 22,13 M2,19 Q7,15 12,19 Q17,23 22,19",
 ["topic25"]="M3,21 V10 H9 V21 M9,21 V3 H16 V21 M16,21 V7 H21 V21 M11,7 H14 M11,11 H14 M11,15 H14",
 ["topic26"]="M8,18 H18 Q24,18 22,12 Q20,8 16,10 Q14,2 8,6 Q4,8 5,12 Q0,13 3,17 Z",
 ["topic27"]="M2,8 Q8,6 12,14 Q16,6 22,8 M12,14 L12,19",
 ["topic28"]="M4,9 L8,4 11,8 H13 L16,4 20,9 V15 Q12,24 4,15 Z",
 ["topic29"]="M3,8 Q9,3 14,9 T20,15 Q23,20 17,21 Q11,21 9,17 M3,8 L1,5 M4,8 L2,11",
 ["topic0"]="M4,2 H20 V22 H4Z M8,10 A4,4 0 1 1 16,10 A4,4 0 1 1 8,10 M6,21 Q12,9 18,21",
 ["topic1"]="M6,17 Q12,4 18,17 Q20,23 12,20 Q4,23 6,17Z M3,10 v2 M9,5 v2 M15,5 v2 M21,10 v2",
 ["topic2"]="M2,7 L12,2 22,7 12,12 Z M2,7 V17 L12,22 22,17 V7 M12,12 V22",
 ["topic3"]="M8,3 Q12,10 16,3 L22,7 19,11 17,10 V21 H7 V10 L5,11 2,7Z",
 ["topic4"]="M9,2 H15 M9,2 Q9,6 5,7 L4,12 M15,2 Q15,6 19,7 L20,12 M8,8 L7,14 Q5,18 6,22 M16,8 L17,14 Q19,18 18,22 M10,15 Q12,17 14,15 M12,11 V12",
 ["topic5"]="M2,15 A7,7 0 1 1 16,15 A7,7 0 1 1 2,15 M14,10 L21,3 H14 M21,3 V10",
 ["topic6"]="M5,9 A7,7 0 1 1 19,9 A7,7 0 1 1 5,9 M12,16 V23 M8,20 H16",
 ["topic7"]="M11,4 A2,2 0 1 1 15,4 A2,2 0 1 1 11,4 M3,12 L13,8 21,3 M13,8 L10,15 3,22 M10,15 L17,16 21,22",
 ["topic8"]="M10,2 C10,7 8,12 6,16 C4,20 4,22 8,22 H18 Q22,22 21,19 Q20,17 17,17 H14 L15,2 Z M18,17 V20 M15,17 V20",
 ["cropTag"]="M6,2 V18 H22 M2,6 H18 V22",
 ["topic9"]="M8,21 L2,12 Q2,9 7,13 V5 Q9,2 10,5 V11 V3 Q12,1 13,3 V11 V5 Q16,2 16,5 V12 L18,7 Q21,5 20,10 L18,19 16,22 Z",
 ["topic10"]="M2,20 L9,8 16,20 Z M13,15 L17,10 23,20 H16 M14,5 A2,2 0 1 1 18,5 A2,2 0 1 1 14,5",
 ["topic11"]="M5,7 A4,4 0 1 1 13,7 A4,4 0 1 1 5,7 M2,21 Q2,14 9,14 Q16,14 16,21 M17,4 Q23,7 17,11 M18,15 Q22,15 22,21",
 ["topic13"]="M9,8 A3,3 0 1 1 15,8 A3,3 0 1 1 9,8 M6,21 V19 C6,12 18,12 18,19 V21 M6,7 A2.5,2.5 0 1 0 6,12 M18,7 A2.5,2.5 0 1 1 18,12 M1,19 Q1,15 5,15 M19,15 Q23,15 23,19",
 ["topic12"]="M2,16 V10 L6,9 9,4 H16 L19,10 22,11 V17 H19 M6,17 H14 M2,18 A2,2 0 1 1 6,18 A2,2 0 1 1 2,18 M15,18 A2,2 0 1 1 19,18 A2,2 0 1 1 15,18 M6,10 H19",

 ["autoTag"]="M3,3 H11 L18,10 10,18 3,11 Z M6,7 H7 M19,2 V8 M16,5 H22 M19,14 V22 M15,18 H23",
 ["tag"]="M3,3 H12 L22,13 13,22 3,12 Z M7,8 A1,1 0 1 1 9,8 A1,1 0 1 1 7,8",
 ["heart"]="M12,21 C9,18 2,14 2,8 C2,2 9,1 12,6 C15,1 22,2 22,8 C22,14 15,18 12,21Z",
 ["exclude"]="M2,12 A10,10 0 1 1 22,12 A10,10 0 1 1 2,12 M5,19 L19,5",
 ["flip"]="M12,2 V22 M8,5 L2,12 8,19 Z M16,5 L22,12 16,19 Z",
 ["vertical"]="M2,12 H22 M5,8 L12,2 19,8 Z M5,16 L12,22 19,16 Z",
 ["gray"]="M2,12 A10,10 0 1 1 22,12 A10,10 0 1 1 2,12 M12,2 V22 M15,4 V20 M18,6 V18 M20,8 V16",
 ["blur"]="M12,2 C10,6 5,11 5,15 A7,7 0 0 0 19,15 C19,11 14,6 12,2Z",
 ["wand"]="M2,19 L15,6 L18,9 L5,22 Z M12,9 L15,12 M6,2 V8 M3,5 H9 M20,1 V5 M18,3 H22 M19,14 V20 M16,17 H22",
 ["grid"]="M2,2 H22 V22 H2 Z M12,2 V22 M2,12 H22",
 ["levels"]="M2,21 V15 H8 V10 H14 V4 H21 V21Z",
 ["rotate"]="M21,9 A9,9 0 1 0 20,17 M21,3 V9 H15",
 ["reset"]="M3,10 A9,9 0 1 1 4,17 M3,4 V10 H9",
 ["folder"]="M2,5 H10 L13,8 H22 V20 H2 Z",
 ["prev"]="M5,5 V19 M19,5 L8,12 19,19 Z",["next"]="M19,5 V19 M5,5 L16,12 5,19 Z",
 ["pause"]="M8,5 V19 M16,5 V19",["play"]="M6,4 L20,12 6,20Z",
 ["full"]="M3,9 V3 H9 M15,3 H21 V9 M21,15 V21 H15 M9,21 H3 V15",
 ["pin"]="M9,3 H18 L16,6 V12 L20,15 H6 L10,12 V6 Z M13,15 V22",
 ["check"]="M3,13 L9,19 21,5",["book"]="M4,2 H20 V22 H4Z M8,2 V22 M11,8 H17 M11,12 H16",
 ["clock"]="M3,13 A9,9 0 1 1 21,13 A9,9 0 1 1 3,13 M12,13 L16,8 M10,1 H14 M12,1 V4",
 ["free"]="M12,12 C20,0 27,16 18,17 C12,18 10,7 6,7 C-1,7 0,17 6,17 Q9,17 12,12",
 ["blocks"]="M2,7 L12,2 22,7 12,12Z M2,12 L12,17 22,12 M2,17 L12,22 22,17",
 ["memory"]="M12,5 C10,0 5,3 5,7 C0,8 2,16 5,16 C4,22 11,23 12,19 C13,23 20,22 19,16 C23,15 23,9 19,7 C19,2 14,0 12,5 V19 M5,7 L8,9 M19,7 L16,9 M5,16 L8,14 M19,16 L16,14",
 ["gear"]="M10,2 H14 L15,5 18,6 21,6 23,10 20,12 21,16 19,19 16,18 14,22 10,22 8,18 5,19 2,16 4,12 1,10 3,6 6,6 9,5Z M8,12 A4,4 0 1 1 16,12 A4,4 0 1 1 8,12",
 ["sound"]="M2,9 H6 L12,4 V20 L6,15 H2 Z M16,8 Q20,12 16,16 M19,5 Q26,12 19,19",
 ["overlay"]="M2,2 H16 V16 H2 Z M8,8 H22 V22 H8Z",
 ["brush"]="M9,14 L18,3 Q21,0 22,4 L12,17 M9,14 Q5,13 5,17 Q5,20 2,21 Q13,23 12,17 Z",["exit"]="M5,5 L19,19 M19,5 L5,19",["plus"]="M3,12 H21 M12,3 V21",["minus"]="M3,12 H21"};
 static FrameworkElement Glyph(Button b,string key,double size=21){
 var p=new System.Windows.Shapes.Path{Data=Geometry.Parse(paths[key]),StrokeThickness=key=="pause"?3:1.55,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
 p.SetBinding(System.Windows.Shapes.Shape.StrokeProperty,new System.Windows.Data.Binding("Foreground"){Source=b});
 var c=new Canvas{Width=24,Height=24};c.Children.Add(p);return new Viewbox{Width=size,Height=size,Child=c,HorizontalAlignment=HorizontalAlignment.Center};}
 Button I(string key,string tip,Action a){var b=ToolButton("",tip,a);b.Uid=key;if(run!=null)b.Foreground=Brushes.White;else b.Foreground=Surface("#FFFFFF");
 if(run!=null)b.ToolTipOpening+=(_,_)=>{
 var label=key switch{"play" or "pause"=>"Пауза","check"=>"Готово","prev"=>"Назад","next"=>"Пропустить","flip"=>"Зеркало","rotate"=>"Повернуть","sound"=>"Звук","full"=>"Полный экран","film"=>"Карусель","overlay"=>"Наложение","folder"=>"Расположение","tag"=>"Теги","heart"=>"Избранное","blur"=>"Размытие","grid"=>"Сетка","levels"=>"Постеризация","ruler"=>"Линейка","drop"=>"Пипетка","palette"=>"Палитра","tones"=>"Шкала тонов","gray"=>"Чёрно-белый","focus"=>"Фокусировка","finder"=>tip.StartsWith("Фокус")?"Фокусировка":"Видоискатель","plus" when tip.StartsWith("Добавить")=>"Добавить время",_=>null};
 if(label!=null)b.ToolTip=(label=="Добавить время"?$"+{Clock(cfg.ExtraTime)} · ПКМ интервал":key is "ruler" or "drop" or "tones" or "palette" or "finder"?tip:label)+" · "+Pretty(BindingFor(label));};b.Background=Brushes.Transparent;b.Content=Glyph(b,key);return b;}
 static Border Rule()=>new(){Background=Surface("#505154"),Height=1,Margin=new Thickness(5,12,5,12)};
 int lastGrid=3,lastLevels=3;
 void ToggleImageTool(bool grid){
 if(grid){gridSize=gridSize==0?lastGrid:0;DrawGrid();}else{levels=levels==0?lastLevels:0;Filter();}PaintTools();}
 string LevelLabel(int n)=>n+(gray?(n>=5?" тонов":" тона"):(n>=5?" цветов":" цвета"));
 int[] GridOptions()=>new[]{3,2}.Concat(new[]{5,10,cfg.GridCustom}.Distinct().OrderBy(x=>x)).ToArray();
 static string MenuState(string name,bool active)=>active?"✓"+name:name;
 static Button MenuChoice(string label,Action action){
  bool on=label.StartsWith("✓")||label.EndsWith("✓");
  var b=Small(label.Trim('✓',' '),action,on);
  b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Margin=new Thickness(1);b.Padding=new Thickness(11,7,11,7);
  if(!on){b.Background=Brushes.Transparent;b.MouseEnter+=(_,_)=>b.Background=Surface("#505257");b.MouseLeave+=(_,_)=>b.Background=Brushes.Transparent;}
  return b;
 }
 static Border MenuPanel(UIElement content)=>new(){Child=content,Padding=new Thickness(6),Background=Surface(panel),BorderBrush=Surface("#61646A"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(9)};
 void Menu(Button b,bool grid){
  var menu=new System.Windows.Controls.Primitives.Popup{PlacementTarget=b,Placement=grid!=cfg.MirrorRails?System.Windows.Controls.Primitives.PlacementMode.Left:System.Windows.Controls.Primitives.PlacementMode.Right,StaysOpen=false,AllowsTransparency=true};
  var items=Col(Single(grid?"Сетка":"Постеризация",13,mint));items.MinWidth=148;
  foreach(int v in grid?GridOptions():new[]{2,3,4,5,6}){
   string label=grid?v switch{3=>"Трети",2=>"Пополам",_=>v+((v%100 is >=11 and <=14)?" квадратов":(v%10) switch{1=>" квадрат",2 or 3 or 4=>" квадрата",_=>" квадратов"})}:LevelLabel(v);
   bool on=v==(grid?lastGrid:lastLevels);
   items.Children.Add(MenuChoice((on?"✓":"")+label,()=>{menu.IsOpen=false;if(grid){lastGrid=gridSize=v;DrawGrid();}else{lastLevels=levels=v;Filter();}PaintTools();}));
  }
  menu.Child=MenuPanel(items);menu.IsOpen=true;
 }
 void EffectRow(StackPanel rail,bool grid){
 var b=I(grid?"grid":"levels",grid?"Сетка":"Постеризация",()=>ToggleImageTool(grid));RailStyle(b);
 var arrow=ToolButton("⌄",grid?"Вид сетки":"Уровни постеризации",()=>Menu(b,grid));arrow.Width=14;arrow.Margin=new Thickness(0);arrow.Padding=new Thickness(0);arrow.Background=Brushes.Transparent;
 rail.Children.Add(new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Left,Children={b,arrow}});
 marks.Add((b,()=>grid?gridSize!=0:levels!=0));}
 void Rail(){
 tools=Col();marks.Clear();
 void Tool(string key,string name,Action action,Func<bool> active=null){
 var b=I(key,name,()=>{action();PaintTools();});if(active!=null)marks.Add((b,active));RailStyle(b);tools.Children.Add(b);}
 Tool("flip","Зеркало · H",()=>{fx=!fx;Transform();},()=>fx);Tool("vertical","По вертикали",()=>{fy=!fy;Transform();},()=>fy);Tool("rotate","Повернуть · R",Rotate,()=>angle!=0);
 Tool("plus","Приблизить",()=>{zoom=Math.Min(10,zoom*1.2);Transform();});Tool("minus","Отдалить",()=>{zoom=Math.Max(.15,zoom/1.2);Transform();});
 tools.Children.Add(Rule());
  Tool("sun","Яркость и контраст",Effects);Tool("gray","Чёрно-белый · B",Gray,()=>gray);
 var blur=I("blur","Размытие",()=>SetBlur(photo.Effect==null?lastBlur:0));RailStyle(blur);var more=ToolButton("⌄","Сила размытия",()=>BlurPopup(blur));more.Width=14;more.Margin=new Thickness(0);more.Padding=new Thickness(0);more.Background=Brushes.Transparent;tools.Children.Add(new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Left,Children={blur,more}});marks.Add((blur,()=>photo.Effect!=null));
 EffectRow(tools,false);
 Tool("wand","Силуэт · веди с зажатой ЛКМ · Shift + ЛКМ — лассо · Alt вычитает",()=>SetArt("wand"),()=>artMode=="wand"||wandVisible&&sketch.Seeds.Count>0);
 tools.Children.Add(Rule());Tool("reset","Сброс",Reset);PaintTools();}
 Canvas mesh;
 void DrawGrid(){
 mesh.Children.Clear();if(raw==null||gridSize==0)return;
 double w=frame.ActualWidth,h=frame.ActualHeight;double a=angle%180==0?raw.PixelWidth:raw.PixelHeight,b=angle%180==0?raw.PixelHeight:raw.PixelWidth;
 double k=Math.Min(w/a,h/b)*zoom;if(k<=0)return;a*=k;b*=k;
 double x=(w-a)/2+offset.X,y=(h-b)/2+offset.Y,s=Math.Max(a,b)/gridSize;
 if(sketch?.CropGrid==true&&showCrop&&sketch.Crop is Rect crop){
 var box=new Rect(ScreenPoint(crop.TopLeft),ScreenPoint(crop.BottomRight));
 x=box.X;y=box.Y;a=box.Width;b=box.Height;s=Math.Max(a,b)/gridSize;
 }
 if(a<=0||b<=0)return;
 double sx=gridSize<4?a/gridSize:s,sy=gridSize<4?b/gridSize:s;
 void Line(double x1,double y1,double x2,double y2){mesh.Children.Add(new System.Windows.Shapes.Line{X1=x1,Y1=y1,X2=x2,Y2=y2,Stroke=Ink(cfg.GridColor),Opacity=cfg.GridAlpha/100d,StrokeThickness=cfg.GridWeight/10d,Effect=new System.Windows.Media.Effects.DropShadowEffect{ShadowDepth=0,BlurRadius=2,Opacity=.9}});}
 for(int i=1;i*sx<a-.001;i++)Line(x+i*sx,y,x+i*sx,y+b);
 for(int i=1;i*sy<b-.001;i++)Line(x,y+i*sy,x+a,y+i*sy);}
}




