partial class Studio{
 void ScaleInterface(){
  if(shell==null)return;
  var scale=Math.Min(Math.Max(1,Width/575),Math.Clamp(cfg.UiScale,85,150)/100d);
  if(run!=null&&exitOptions==null)scale=Math.Min(scale,Math.Max(1,ActualWidth/700));
  if(cfg.CompactUI)scale*=.92;
  shell.LayoutTransform=scale==1?System.Windows.Media.Transform.Identity:new ScaleTransform(scale,scale);
 }
 FrameworkElement Appearance(){
  var layout=Col();
  void Paint(){
   layout.Children.Clear();
   var app=Samples(new[]{"#242527","#1B1C1F","#252931","#2B2831","#302A28","#252E2D","#38393B","#E3E4E6"},()=>cfg.BaseColor,s=>{cfg.BaseColor=s;ApplyTheme();Paint();});
   var text=Samples(new[]{"#B1C1D0","#D6C1AE","#DAB3BC","#BCCCB2","#BFBADE","#D0D0D0","#ECECEC","#464750"},()=>HexCode(accentText.Color),s=>{cfg.TextAccent=s;Accent(cfg.Accent);Paint();});
   var colors=Col(T("Цвет приложения",16),app,Rule(),T("Акцент кнопок",16),Swatches(true,Paint),Rule(),Row(T("Акцент текста",16),Small("Авто",()=>{cfg.TextAccent="";Accent(cfg.Accent);Paint();},cfg.TextAccent=="")),text,Rule(),T("Фон сессии",16),Swatches(false));
   layout.Children.Add(colors);
   var scales=new[]{85,90,100,110,125,150};
   layout.Children.Add(Row(T("Масштаб интерфейса"),Choose(scales.Select(x=>x+"%").ToArray(),Array.IndexOf(scales,cfg.UiScale),i=>cfg.UiScale=scales[i])));
   layout.Children.Add(C("Компактный интерфейс",cfg.CompactUI,v=>cfg.CompactUI=v));
   layout.Children.Add(C("Подсказки при наведении",cfg.ShowHints,v=>cfg.ShowHints=v));
   layout.Children.Add(C("Запоминать положение окна",cfg.RememberPosition,v=>cfg.RememberPosition=v));
   layout.Children.Add(Small("Стандартные цвета",()=>{cfg.BaseColor=dark;cfg.TextAccent="";cfg.Accent=mint;cfg.IsCustomAccent=cfg.IsCustomBackground=false;cfg.Color="#000000";ApplyTheme();Paint();}));
  }
  Paint();return layout;
 }
 FrameworkElement LibraryOptions(){
  var path=T(CacheDir,12,muted);
  void Change(string folder){cfg.PreviewFolder=folder;ConfigureCache();path.Text=CacheDir;small.Clear();order.Clear();verified.Clear();CacheWork(0);}
  return Col(Card(C("Подхватывать новые фото и подпапки",cfg.MonitorFolders,v=>cfg.MonitorFolders=v),
   C("Скрывать миниатюры недоступных папок",cfg.HideOffline,v=>cfg.HideOffline=v),
   C("Показывать теги под папками",cfg.FolderLabels,v=>cfg.FolderLabels=v),
   Row(T("Подписи фото"),Choose(new[]{"Только фото","Имена","Имена и теги"},cfg.PreviewLabels,i=>cfg.PreviewLabels=i)),
   C("После кисти в просмотре открывать следующее фото",cfg.AutoNext,v=>cfg.AutoNext=v)),
   Card(T("Миниатюры",17,mint),path,Row(Small("Выбрать папку…",()=>{var d=new Microsoft.Win32.OpenFolderDialog();if(d.ShowDialog()==true)Change(d.FolderName);}),Small("По умолчанию",()=>Change(""))),
   T("Существующий кеш останется в старой папке. Новые миниатюры сохраняются в выбранной.",13,muted),
   Row(T("Качество новых миниатюр"),Choose(new[]{"Экономное","Обычное","Высокое"},cfg.ThumbQuality==65?0:cfg.ThumbQuality==95?2:1,i=>previewQuality=cfg.ThumbQuality=new[]{65,84,95}[i]))));
 }
 static readonly (string key,string name)[] toolNames={("flip","Зеркало"),("vertical","По вертикали"),("rotate","Поворот"),("plus","Приблизить"),("minus","Отдалить"),("sun","Свет"),("gray","ЧБ"),("levels","Постеризация"),("blur","Размытие"),("reset","Сброс"),("grid","Сетка"),("finder","Видоискатель"),("ruler","Линейка"),("drop","Пипетка"),("tones","Шкала тонов"),("palette","Палитра")};
 StackPanel artButtons;Border leftTools,rightTools;
 void ApplyRails(){
  if(leftTools==null||rightTools==null)return;
  DockPanel.SetDock(leftTools,cfg.MirrorRails?Dock.Right:Dock.Left);DockPanel.SetDock(rightTools,cfg.MirrorRails?Dock.Left:Dock.Right);
  foreach(var rail in new[]{tools,artButtons}){
   Border rule=null;bool any=false;
   foreach(FrameworkElement el in rail.Children){
    if(el is Border separator){separator.Visibility=Visibility.Collapsed;if(any)rule=separator;continue;}
    var b=el as Button??(el as StackPanel)?.Children.OfType<Button>().FirstOrDefault();if(b==null)continue;
    bool visible=!cfg.HiddenTools.Contains(b.Uid);
    el.Visibility=visible?Visibility.Visible:Visibility.Collapsed;
    if(visible){if(rule!=null)rule.Visibility=Visibility.Visible;rule=null;any=true;}
   }
  }
 }
 FrameworkElement ToolOptions(){
  var grid=Box(cfg.GridCustom.ToString(),55);grid.TextChanged+=(_,_)=>{if(int.TryParse(grid.Text,out int n)&&n is >=4 and <=100)cfg.GridCustom=n;};
  var colors=new[]{"#FFFFFF","#111111","#FFDB91","#92C9FF","#FFABCA",cfg.Accent}.Distinct().ToArray();
  var show=Row();foreach(var (key,name) in toolNames)show.Children.Add(C(name,!cfg.HiddenTools.Contains(key),on=>{if(on)cfg.HiddenTools.Remove(key);else cfg.HiddenTools.Add(key);}));
  return Col(Card(T("Панели сессии",17,mint),C("Поменять панели местами",cfg.MirrorRails,v=>cfg.MirrorRails=v),C("Запоминать видимость шкалы и палитры",cfg.KeepScales,v=>cfg.KeepScales=v),show),
   Card(T("Сетка",17,mint),Samples(colors,()=>cfg.GridColor,c=>cfg.GridColor=c),Row(T("Непрозрачность"),Adjust(cfg.GridAlpha,5,100,v=>cfg.GridAlpha=v)),Row(T("Толщина"),Adjust(cfg.GridWeight,5,50,v=>cfg.GridWeight=v)),Row(T("Квадратов по длинной стороне"),grid)),
   Card(T("Новые линии",17,mint),Samples(colors,()=>cfg.LineColor,c=>cfg.LineColor=c),Row(T("Толщина"),Adjust(cfg.LineWidth,8,45,v=>cfg.LineWidth=v)),Row(T("Длина засечек"),Adjust(cfg.TickLength,5,20,v=>cfg.TickLength=v)),Row(T("Радиус привязки"),Adjust(cfg.SnapRadius,2,20,v=>cfg.SnapRadius=v))),
   Card(T("Размытие по умолчанию",17,mint),Adjust(cfg.BlurAmount,1,50,v=>lastBlur=cfg.BlurAmount=v)));
 }
}
