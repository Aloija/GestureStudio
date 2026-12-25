partial class Studio{
 static TextBlock TitleText(string title){var t=T(title,25);t.FontWeight=FontWeights.SemiBold;t.HorizontalAlignment=HorizontalAlignment.Center;return t;}
 void Lists(bool hidden=false){
 RememberPosition();folders=null;managing=true;collection=hidden?2:1;active=null;selection.Clear();anchor=-1;galleryEpoch++;
 var dock=new DockPanel();
excludedTab=Small("",()=>{});
var bar=Navigation(hidden?4:3);
dock.Children.Add(Gallery());Page(dock,bar);ReloadGallery();}
 void Export(){
 var d=new Microsoft.Win32.SaveFileDialog{FileName="GestureStudio-"+DateTime.Now.ToString("yyyyMMdd")+".zip",Filter="ZIP|*.zip"};
 if(d.ShowDialog()!=true)return;try{Save();using var stream=File.Create(d.FileName);using var zip=new ZipArchive(stream,ZipArchiveMode.Create);
 foreach(var name in Directory.GetFiles(Data.Home).Where(x=>x.EndsWith(".gz")||x.EndsWith(".dirs.json")||Path.GetFileName(x)=="settings.json"||Path.GetFileName(x)=="run.json"||Path.GetFileName(x)=="identities.json"))zip.CreateEntryFromFile(name,Path.GetFileName(name),CompressionLevel.Fastest);
 var entry=zip.CreateEntry("practice.csv");using var wr=new StreamWriter(entry.Open(),new System.Text.UTF8Encoding(true));wr.WriteLine("Дата;Секунды;Файл;Сессия");foreach(var x in cfg.Log)wr.WriteLine($"{x.Date:s};{x.Seconds:F1};\"{x.File}\";{x.Session}");
 }catch(Exception e){Info(e.Message);}}
 static (int current,int longest) Streaks(IEnumerable<DateTime> dates,DateTime today){
 var days=dates.Select(d=>d.Date).Distinct().Where(d=>d<=today.Date).OrderBy(d=>d).ToArray();
 if(days.Length==0)return (0,0);int longest=0,length=0;DateTime previous=DateTime.MinValue;
 foreach(var d in days){length=previous!=DateTime.MinValue&&(d-previous).Days==1?length+1:1;longest=Math.Max(longest,length);previous=d;}
 return ((today.Date-days[^1]).Days<=1?length:0,longest);}
 void Diary(DateTime? date=null){
 RememberPosition();managing=false;folders=null;var today=DateTime.Today;var day=date??today;diaryDate=day;var month=new DateTime(day.Year,day.Month,1);
 var log=cfg.Log;var minutes=log.GroupBy(x=>x.Date.Date).ToDictionary(g=>g.Key,g=>Clock(g.Sum(x=>x.Seconds)));var counts=log.GroupBy(x=>x.Date.Date).ToDictionary(x=>x.Key,x=>x.Count());
var calendar=new System.Windows.Controls.Primitives.UniformGrid{Columns=7};
foreach(var s in "Пн Вт Ср Чт Пт Сб Вс".Split()){var weekday=T(s,13,muted);weekday.HorizontalAlignment=HorizontalAlignment.Center;calendar.Children.Add(weekday);}
 for(int i=0;i<((int)month.DayOfWeek+6)%7;i++)calendar.Children.Add(new Border());
for(int i=0;i<DateTime.DaysInMonth(day.Year,day.Month);i++){
 var d=month.AddDays(i);var n=counts.GetValueOrDefault(d);var b=B(d.Day.ToString(),()=>Diary(d),d==day);
 b.ToolTip=$"{d:dd.MM} · {n} рис. · {minutes.GetValueOrDefault(d,"00:00")}";b.Margin=new Thickness(2);b.Padding=new Thickness(1,8,1,8);b.FontSize=14;if(d!=day)b.Background=Heat(n);if(n>0&&(counts.ContainsKey(d.AddDays(-1))||counts.ContainsKey(d.AddDays(1)))){
  var mark=new Border{Child=b};var dash=new Border{Background=accent,Height=2,Margin=new Thickness(6,0,6,3),VerticalAlignment=VerticalAlignment.Bottom,IsHitTestVisible=false};calendar.Children.Add(new Grid{Children={mark,dash}});
 }else calendar.Children.Add(b);}
var bar=Navigation(2);
 var streaks=Streaks(counts.Keys,DateTime.Today);
var monthly=log.Where(x=>x.Date>=month&&x.Date<month.AddMonths(1)).ToList();
 var stats=new System.Windows.Controls.Primitives.UniformGrid{Rows=1};
 foreach(var pair in new[]{("Дней подряд",streaks.current.ToString()),("Рекорд",streaks.longest.ToString()),("Рисунков за месяц",monthly.Count.ToString()),("Время за месяц",Clock(monthly.Sum(x=>x.Seconds)))}){
 var value=T(pair.Item2,21);value.FontWeight=FontWeights.SemiBold;stats.Children.Add(Col(T(pair.Item1,13,muted),value));}
 var details=Col(
 Card(T($"Рисунки  {log.Count}     ·     Дни  {counts.Count}     ·     Время  {Clock(log.Sum(x=>x.Seconds))}",19,mint),
 T($"Серия дней: {streaks.current}     ·     Рекорд: {streaks.longest}",17,mint),
 T($"Уникальных фото: {log.Select(x=>x.File).Distinct(StringComparer.OrdinalIgnoreCase).Count()}     Сессий: {log.Select(x=>x.Session).Distinct().Count()}     За 7 дней: {log.Count(x=>x.Date>=DateTime.Today.AddDays(-6))}     За месяц: {log.Count(x=>x.Date>=month&&x.Date<month.AddMonths(1))}",14)),
new Border());
 var monthLabel=T(month.ToString("MMMM yyyy",new System.Globalization.CultureInfo("ru-RU")),16);monthLabel.HorizontalAlignment=HorizontalAlignment.Center;
 var monthBar=new DockPanel();Put(monthBar,I("prev","Предыдущий месяц",()=>Diary(month.AddMonths(-1))),Dock.Left);Put(monthBar,I("next","Следующий месяц",()=>Diary(month.AddMonths(1))),Dock.Right);monthBar.Children.Add(monthLabel);
 var dates=Card(monthBar,calendar,Small("Сегодня",()=>Diary(DateTime.Today)));dates.Width=342;dates.VerticalAlignment=VerticalAlignment.Top;
 var body=Col();
 var picks=new HashSet<string>(CI);
 var playPicks=Small("Рисовать",()=>StartFiles(picks),true);playPicks.Visibility=Visibility.Collapsed;
 Button CheckEntry(Entry entry){
 Button b=null;b=I("check","Выбрать для практики",()=>{if(!picks.Add(entry.File))picks.Remove(entry.File);Mark(b,picks.Contains(entry.File));playPicks.Visibility=picks.Count>0?Visibility.Visible:Visibility.Collapsed;playPicks.Content="Рисовать · "+picks.Count;});return b;}
 var entries=log.Where(x=>x.Date.Date==day).ToList();
var heading=new DockPanel();var galleryBtn=I("grid","Миниатюры",()=>{cfg.DiaryList=false;Save();Diary(day);});var listBtn=ToolButton("☰","Список",()=>{cfg.DiaryList=true;Save();Diary(day);});Mark(galleryBtn,!cfg.DiaryList);Mark(listBtn,cfg.DiaryList);
 Put(heading,Row(playPicks,galleryBtn,listBtn),Dock.Right);heading.Children.Add(T($"{day:dd.MM.yyyy}   ·   {entries.Count} рис.   ·   {Clock(entries.Sum(x=>x.Seconds))}",16));body.Children.Add(heading);
 if(entries.Count==0)body.Children.Add(T("В этот день нет записей",14,muted));
 foreach(var g in entries.GroupBy(x=>x.Session)){
 var session=T($"{g.First().Date:HH:mm}   ·   {g.Count()} рис.   ·   {Clock(g.Sum(x=>x.Seconds))}",13,muted);session.Margin=new Thickness(7,8,7,5);var set=g.ToArray();Button again=null;again=Small("Повторить  ⌄",()=>MenuAt(again,("Эти же фото",()=>Repeat(set,true)),("Новые фото",()=>Repeat(set,false))));body.Children.Add(Row(session,again));
Panel list=cfg.DiaryList?Col():new WrapPanel();int n=0;
 foreach(var x in g){var img=new Image{Width=44,Height=44,Stretch=Stretch.Uniform,Margin=new Thickness(4,2,7,2)};
 void UndoEntry(){
  if(Ask("Убрать запись из дневника?",Title,MessageBoxButton.YesNo)==MessageBoxResult.Yes){log.Remove(x);Save();Diary(day);}
 }
 async void ViewEntry(){
  var w=Dialog(Path.GetFileName(x.File),840,800);var full=new Image{Stretch=Stretch.Uniform,Source=img.Source};
  full.MouseRightButtonUp+=(_,e)=>{e.Handled=true;OpenPhotoMenu(x.File,w,null,("Закрыть просмотр",w.Close));};
  w.Body=full;w.Show();try{full.Source=await Task.Run(()=>Data.Decode(x.File,2000));}catch{w.Close();Info("Фото недоступно.");}
 }
 void DiaryMenu(object sender,MouseButtonEventArgs e){
  e.Handled=true;
  OpenPhotoMenu(x.File,this,null,("Просмотреть",ViewEntry),("Повторить",()=>Repeat(new[]{x},true)),("Отменить зачёт",UndoEntry));
 }
 img.Loaded+=async(_,_)=>{try{await thumbs.WaitAsync();try{if(img.IsLoaded)img.Source=await Task.Run(()=>CachedPhoto(x.File));}finally{thumbs.Release();}}catch{}};
if(!cfg.DiaryList){
 img.Width=img.Height=Math.Max(145,cfg.ThumbSize-8);img.Margin=new Thickness(3);
 var tile=new Grid{Width=img.Width+8,Height=img.Height+8,Background=Surface("#1C1D20"),Margin=new Thickness(4),Cursor=Cursors.Hand,ToolTip=HistoryTip(x.File)};
 tile.Children.Add(img);
 var pickDiary=CheckEntry(x);var actionRow=Row(pickDiary,I("tag","Теги",()=>EditTags(x.File,false)),I("folder","Открыть папку",()=>Reveal(x.File)),I("reset","Отменить зачёт",UndoEntry));foreach(Button btn in actionRow.Children){btn.Width=30;btn.Margin=new Thickness(1);btn.Padding=new Thickness(2);}var actionsBox=Tray(actionRow);
 actionsBox.VerticalAlignment=VerticalAlignment.Bottom;actionsBox.Visibility=Visibility.Hidden;tile.Children.Add(actionsBox);
 tile.MouseEnter+=(_,_)=>actionsBox.Visibility=Visibility.Visible;tile.MouseLeave+=(_,_)=>actionsBox.Visibility=picks.Contains(x.File)?Visibility.Visible:Visibility.Hidden;
 img.MouseLeftButtonUp+=(_,_)=>ViewEntry();tile.MouseRightButtonUp+=DiaryMenu;
 list.Children.Add(tile);continue;}
 img.MouseRightButtonUp+=DiaryMenu;
 var row=new Grid{Height=50};foreach(var w in new[]{new GridLength(58),new GridLength(62),new GridLength(1,GridUnitType.Star),new GridLength(144)})row.ColumnDefinitions.Add(new(){Width=w});
 var time=T(Clock(x.Seconds),13);time.Margin=new Thickness(4,0,4,0);Grid.SetColumn(time,1);var name=Single(Path.GetFileName(x.File),13);name.ToolTip=x.File+"\n"+string.Join("\n",log.Where(t=>t.File==x.File).Select(t=>t.Date.ToString("dd.MM.yyyy HH:mm")+"  "+Clock(t.Seconds)));Grid.SetColumn(name,2);
 var actions=Row(CheckEntry(x),I("tag","Теги",()=>EditTags(x.File,false)),I("folder","Открыть папку",()=>Reveal(x.File)),I("reset","Отменить зачёт",UndoEntry));
 foreach(Button b in actions.Children){b.Width=32;b.Height=32;b.Margin=new Thickness(2);b.Padding=new Thickness(3);}
 actions.VerticalAlignment=VerticalAlignment.Center;actions.HorizontalAlignment=HorizontalAlignment.Right;Grid.SetColumn(actions,3);
 row.Children.Add(img);row.Children.Add(time);row.Children.Add(name);row.Children.Add(actions);
 list.Children.Add(new Border{Child=row,Background=Surface(n++%2==0?"#2D2E31":"#303134"),BorderBrush=Surface("#393A3D"),BorderThickness=new Thickness(0,0,0,1)});}
 body.Children.Add(new Border{Child=list,Background=Surface(panel),CornerRadius=new CornerRadius(8),ClipToBounds=true,Margin=new Thickness(4,0,4,5)});}
 bool detailed=false;void PopulateStats(){if(detailed)return;detailed=true;details.Children.Add(T("По тегам за месяц",17,mint));foreach(var g in monthly.SelectMany(x=>SetBits(Effective(x.File)&activeBits).Select(i=>(i,x.Seconds))).GroupBy(x=>x.i).OrderByDescending(g=>g.Count()))details.Children.Add(T($"{names[g.Key]}   ·   {g.Count()} рис.   ·   {Clock(g.Sum(x=>x.Seconds))}",14));var seen=log.Select(x=>x.File).ToHashSet(StringComparer.OrdinalIgnoreCase);details.Children.Add(Rule());details.Children.Add(T("Прогресс по папкам",19,mint));
 foreach(var f in cfg.Folders)if(cache.TryGetValue(f.Id,out var files)){var a=files.Where(f.Contains).ToList();details.Children.Add(T($"{a.Count(seen.Contains)} / {a.Count}    {f.Path}",14));}
 details.Children.Add(T("Длительность заданий",19,mint));foreach(var g in log.GroupBy(x=>x.Limit).OrderBy(g=>g.Key))details.Children.Add(T((g.Key==0?"Свободные":Clock(g.Key))+$"   ·   {g.Count()} рис.   ·   {Clock(g.Sum(x=>x.Seconds))}"));
 details.Children.Add(T("Последние 8 недель",19,mint));var start=DateTime.Today.AddDays(-((int)DateTime.Today.DayOfWeek+6)%7);for(int i=0;i<8;i++){var monday=start.AddDays(-7*i);var week=log.Where(x=>x.Date>=monday&&x.Date<monday.AddDays(7)).ToList();details.Children.Add(T($"{monday:dd.MM} — {monday.AddDays(6):dd.MM}    {week.Count} рис.   ·   {Clock(week.Sum(x=>x.Seconds))}",14));}
}
var header=new DockPanel();var title=T("Дневник",26);title.FontWeight=FontWeights.SemiBold;details.Visibility=Visibility.Collapsed;
 var more=Small("Статистика  ⌄",()=>{PopulateStats();details.Visibility=details.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;});
 Put(header,more,Dock.Right);header.Children.Add(title);
 var layout=new DockPanel();Put(layout,dates,Dock.Left);layout.Children.Add(body);
 var content=Col(header,Card(stats),details,layout);content.MaxWidth=1040;content.Margin=new Thickness(14,4,14,18);
 var dock=new DockPanel();dock.Children.Add(Scroll(content));
 dock.SizeChanged+=(_,_)=>{bool narrow=dock.ActualWidth<805;DockPanel.SetDock(dates,narrow?Dock.Top:Dock.Left);dates.HorizontalAlignment=narrow?HorizontalAlignment.Center:HorizontalAlignment.Left;stats.Rows=narrow?2:1;};
 var calendarTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 calendarTimer.Tick+=(_,_)=>{
 if(DateTime.Today!=today&&dock.IsLoaded){calendarTimer.Stop();Diary();}
 };
 dock.Loaded+=(_,_)=>calendarTimer.Start();
 dock.Unloaded+=(_,_)=>calendarTimer.Stop();
 Page(dock,bar);}
 static System.Threading.SemaphoreSlim thumbs=new(3);
 static void Test(){
 string root=Path.Combine(Environment.CurrentDirectory,"trial-"+Guid.NewGuid().ToString("N"));Data.Home=root;
 try{
 CheckUpdatesOffline(root);var sub=Directory.CreateDirectory(Path.Combine(root,"A","B"));var path=Path.Combine(sub.FullName,"rot.jpg");
 var src=BitmapSource.Create(120,60,96,96,PixelFormats.Bgr24,null,new byte[120*60*3],360);var meta=new BitmapMetadata("jpg");meta.SetQuery("/app1/ifd/{ushort=274}",(ushort)6);var enc=new JpegBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(src,null,meta,null));using(var fs=File.Create(path))enc.Save(fs);
 var b=Data.Decode(path);if(b.PixelWidth!=60||b.PixelHeight!=120)throw new Exception("orientation "+b.PixelWidth);
 var folder=new Folder{Path=sub.Parent.FullName};Data.Scan(folder,_=>{});var list=Data.Load(folder);if(list.Single()!=path)throw new Exception("index");
 var app=new Application();
 var tagRun=new System.Windows.Documents.Run("Тег");
 var tagPanel=new Border{Child=new TextBlock(tagRun)};
 if(!InsideTagPanel(tagPanel,tagRun)||InsideTagPanel(new Border(),tagRun))throw new Exception("tag text click");
 System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());var s=new Studio();s.cfg.Folders.Add(folder);s.cache[folder.Id]=list;s.Refresh();s.Capture();
 void Render(string file){var el=(FrameworkElement)s.Content;el.Measure(new Size(1000,720));el.Arrange(new Rect(0,0,1000,720));el.UpdateLayout();var bmp=new RenderTargetBitmap(1000,720,96,96,PixelFormats.Pbgra32);bmp.Render(el);if(file=="overlay.png"){byte[] pixel=new byte[4];bmp.CopyPixels(new Int32Rect(20,15,1,1),pixel,4,0);if(Math.Abs(pixel[3]-140)>2)throw new Exception("alpha "+pixel[3]);}var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using var fs=File.Create(file);png.Save(fs);}
 void CheckDiaryMenu(){
  IEnumerable<DependencyObject> Descendants(DependencyObject root){
   foreach(var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>()){
    yield return child;
    foreach(var item in Descendants(child))yield return item;
   }
  }
  var image=Descendants(s.shell).OfType<Image>().First(i=>i.Width>=44);
  s.TestPhotoMenu(s.cfg.DiaryList?image:(UIElement)image.Parent,"diary-menu.png","Повторить");
 }
 Rect NavBounds(){
  var bar=(FrameworkElement)((DockPanel)s.caption.Child).Children[^1];
  return new Rect(bar.TranslatePoint(new Point(),s.shell),bar.RenderSize);
 }
 Render("home.png");var navBounds=NavBounds();s.CheckAppearance(Render);s.CheckLayout(Render);s.CheckNameTags();s.CheckNew(path,Render);s.Manage();s.active=s.roots.Single().Children.Single();s.ReloadGallery();Render("library.png");
 s.FoldTree();if(s.expanded.Count==0)throw new Exception("Expand all");s.FoldTree();if(s.expanded.Count!=0)throw new Exception("Collapse all");
 s.cfg.HideTree=true;s.switchTree();Render("hidden-tree.png");s.cfg.HideTree=false;s.switchTree();var thumbDeadline=DateTime.UtcNow.AddSeconds(4);while(!s.small.ContainsKey(path)&&DateTime.UtcNow<thumbDeadline)Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);if(!s.small.ContainsKey(path))throw new Exception("thumbnail load");if(s.results.Count!=1)throw new Exception("gallery");s.TestLiveFolder(path);s.active=s.roots.Single().Children.Single();s.ReloadGallery();s.CheckStrokes(path,Render);s.SelectOne(0,false);s.ApplyBatch(128|256|512,0);if(s.Effective(path)!=896)throw new Exception("batch");s.UndoBatch();if(s.Effective(path)!=0)throw new Exception("undo");s.CheckLibrary(folder,path,Render);s.Home();s.Start(false);
 var until=DateTime.UtcNow.AddSeconds(5);while(s.loading&&DateTime.UtcNow<until)System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
 if(s.loading||s.raw==null||s.timer.Text=="—"||s.message.IsVisible)throw new Exception("load");s.CheckPractice(Render);s.gridSize=2;Render("session.png");s.DrawGrid();
 var hline=(System.Windows.Shapes.Line)s.mesh.Children[1];var vline=(System.Windows.Shapes.Line)s.mesh.Children[0];
 if(s.mesh.Children.Count!=2||Math.Abs(vline.X1-s.frame.ActualWidth/2)>.01||Math.Abs(hline.Y1-s.frame.ActualHeight/2)>.01)throw new Exception("cross");
 s.gridSize=3;s.DrawGrid();if(s.mesh.Children.Count!=4)throw new Exception("thirds");
 s.gridSize=5;s.zoom=1.5;s.Rotate();s.frame.UpdateLayout();s.DrawGrid();if(s.mesh.Children.Count!=6)throw new Exception("square5");
  var scene=new int[400*600];var truth=new bool[scene.Length];
 for(int i=0;i<scene.Length;i++){
  int x=i%400,y=i/400;int v=154+y/8+x/32;
  bool body=y>=80&&y<300&&Math.Abs(x-200)<62||y>=300&&y<540&&Math.Abs(Math.Abs(x-200)-42)<20||y>=110&&y<135&&x>30&&x<370;
  truth[i]=body;
  scene[i]=unchecked((int)0xff000000)|(body?(y>=240&&y<310?0xeeeeef:0xbf8874):v*65793+8);
 }
 var study=BitmapSource.Create(400,600,96,96,PixelFormats.Bgra32,null,scene,1600);
 var segmented=Segment(study,new[]{(new Point(.5,.3),true)},1);
 segmented.CopyPixels(scene,1600,0);
 int missed=0,extra=0;
 for(int i=0;i<scene.Length;i++){if(truth[i]&&scene[i]==0)missed++;if(!truth[i]&&scene[i]!=0)extra++;}
 File.WriteAllText("mask-test.txt",$"missed {missed}, extra {extra}, target {truth.Count(x=>x)}");
 if(scene[120*400+200]==0||scene[0]!=0)throw new Exception("SAM point");
 var firstLogits=cachedLogits;
 for(int v=1;v<=2;v++)Segment(study,new[]{(new Point(.5,.3),true)},1,v);
 if(firstLogits!=cachedLogits||lastVariant!=2)throw new Exception("SAM variants");
 var saved=embedding;
 var clicks=new[]{(new Point(.5,.3),true),(new Point(.5,.7),false),(new Point(.4,.7),true)};
 for(int m=0;m<4;m++){
  Segment(study,clicks,m).CopyPixels(scene,1600,0);
  if(saved!=embedding||scene.Distinct().Count()<2||m>=2&&scene[420*400+200]==scene[420*400+160])throw new Exception("SAM correction "+m);
 }
 var first=new WandStep(new Point(.5,.3),true,0);
 var second=new WandStep(new Point(.4,.7),true,0);
 int[] ReadSelection(params WandStep[] steps){
  int[] a=new int[scene.Length];ComposeSelection(study,steps,1).CopyPixels(a,1600,0);return a;
 }
 var boxStep=new WandStep(default,true,0,new Point[]{new(.1,.1),new(.3,.1),new(.3,.3),new(.1,.3)});
 var triangle=new WandStep(default,false,0,new Point[]{new(.1,.1),new(.3,.1),new(.1,.3)});
 var boxPixels=ReadSelection(boxStep);var clipped=ReadSelection(boxStep,triangle);
 if(boxPixels.Count(p=>p!=0)!=80*120||clipped[75*400+50]!=0||clipped[150*400+100]==0||clipped[250*400+300]!=0)throw new Exception("lasso bounds");
 var islands=new bool[80];
 foreach(int pixel in new[]{0,11,22,23,9,10+9,29,79})islands[pixel]=true;
 var connected=ConnectedMask(islands,10,8,new Point(.25,.3125));
 if(connected.Count(v=>v)!=4||!connected[0]||!connected[23]||connected[9]||connected[79])throw new Exception("isolated pixels");
 if(ConnectedMask(islands,10,8,new Point(.55,.55)).Any(v=>v))throw new Exception("off-mask click");
 if(ConnectedMask(islands,10,8,new Point(1,1)).Count(v=>v)!=1)throw new Exception("edge click");
 var one=ReadSelection(first);var two=ReadSelection(first,second);
 if(one.Where((p,i)=>p!=0&&two[i]==0).Any()||two[420*400+160]==0)throw new Exception("add lost pixels");
 if(!one.SequenceEqual(ReadSelection(first)))throw new Exception("undo mask");
 if(!two.SequenceEqual(ReadSelection(first,second)))throw new Exception("redo mask");
 var cut=ReadSelection(first,second,second with {add=false,variant=3});
 if(cut.Where((p,i)=>p!=0&&two[i]==0).Any()||cut[420*400+160]!=0)throw new Exception("subtract");
 var sweepId=new object();
 s.sketch.Seeds.Add(first with {group=sweepId});s.sketch.Seeds.Add(second with {group=sweepId});
 s.WandHistory(false);
 if(s.sketch.Seeds.Count!=0||s.sketch.Future.Count!=2)throw new Exception("undo sweep");
 s.WandHistory(true);
 if(s.sketch.Seeds.Count!=2||s.sketch.Seeds[0].pt!=first.pt||s.sketch.Seeds[1].pt!=second.pt)throw new Exception("redo sweep");
 s.ClearWand(true);
 s.sketch.Seeds.Add(first);s.WandHistory(false);
 if(s.sketch.Seeds.Count!=0||s.sketch.Future.Count!=1)throw new Exception("undo click");
 s.WandHistory(true);if(s.sketch.Seeds.Single()!=first)throw new Exception("redo click");
 s.sketch.Seeds.Add(second);s.DeleteSelection();if(s.sketch.Seeds.Count!=0||s.wandLayer.Source!=null)throw new Exception("Delete selection");s.WandHistory(false);if(!s.sketch.Seeds.SequenceEqual(new[]{first,second}))throw new Exception("Restore selection");s.WandHistory(true);if(s.sketch.Seeds.Count!=0)throw new Exception("Redo delete");s.ClearWand(true);
 if(File.Exists("sam-sample.jpg")){
  var refPhoto=Data.Decode("sam-sample.jpg",900);
  var output=Segment(refPhoto,new[]{(new Point(.45,.44),true)},2);
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(output));using var fs=File.Create("sam-output.png");png.Save(fs);
 }
 s.showCrop=s.sketch.CropGrid=true;s.sketch.Crop=new Rect(.1,.2,.6,.5);s.gridSize=3;s.DrawGrid();
 var area=new Rect(s.ScreenPoint(s.sketch.Crop.Value.TopLeft),s.ScreenPoint(s.sketch.Crop.Value.BottomRight));area.Inflate(.01,.01);
 if(s.mesh.Children.Count!=4||s.mesh.Children.Cast<System.Windows.Shapes.Line>().Any(l=>!area.Contains(l.X1,l.Y1)||!area.Contains(l.X2,l.Y2)))throw new Exception("crop grid");
 s.showCrop=s.sketch.CropGrid=false;s.sketch.Crop=null;s.gridSize=5;s.DrawGrid();
s.lastGrid=10;s.gridSize=10;s.ToggleImageTool(true);if(s.gridSize!=0)throw new Exception("grid toggle off");s.ToggleImageTool(true);if(s.gridSize!=10)throw new Exception("grid toggle on");s.DrawGrid();if(s.mesh.Children.Count!=13)throw new Exception("square10");s.Reset();
 s.opacityBar.Value=0;if(s.shell.Opacity!=0)throw new Exception("zero");s.Overlay();if(s.shell.Opacity!=1)throw new Exception("recover");s.cfg.Overlay=.55;new System.Windows.Interop.WindowInteropHelper(s).EnsureHandle();s.Overlay();Render("overlay.png");
 var under=new Window{WindowStyle=WindowStyle.None,Background=Brushes.Red,Content=new Border{Background=Brushes.Red},Width=660,Height=820,Top=-26000,Left=-26000,ShowInTaskbar=false,ShowActivated=false};
 s.Width=660;s.Height=820;s.Left=-26000;s.Top=-26000;s.WindowStartupLocation=WindowStartupLocation.Manual;s.ShowInTaskbar=false;s.ShowActivated=false;
 s.Loaded-=s.StartIndexes;under.Show();s.Show();s.UpdateLayout();under.UpdateLayout();
 s.SetArt("");var menuPause=s.paused;var priorTag=s.cfg.Tags.GetValueOrDefault(s.current);
 s.TestPhotoMenu(s.frame,"session-menu.png","Отображение  ⌄");
 if(s.paused!=menuPause)throw new Exception("Photo menu resume");
 s.paused=true;s.TestPhotoMenu(s.frame,null,"Добавить время  ⌄");
 if(!s.paused)throw new Exception("Photo menu changed pause");
 s.paused=menuPause;if(priorTag==0)s.cfg.Tags.Remove(s.current);else s.cfg.Tags[s.current]=priorTag;s.resolved.Clear();s.Save();
 void CheckBlend(double v){
 s.opacityBar.Value=v;s.UpdateLayout();
 var buffer=new RenderTargetBitmap(660,820,96,96,PixelFormats.Pbgra32);
 buffer.Render(under);buffer.Render(s);
 var px=new byte[4];buffer.CopyPixels(new Int32Rect(330,350,1,1),px,4,0);
 if(Math.Abs(px[2]-255*(1-v))>4||px[1]>4||px[0]>4)throw new Exception("blend "+v+" "+string.Join(",",px));}
 s.Options();Render("options.png");s.exitOptions();s.UpdateLayout();
 CheckBlend(1);CheckBlend(0);CheckBlend(.55);s.SetBlur(22);if((s.photo.Effect as System.Windows.Media.Effects.BlurEffect)?.Radius!=22)throw new Exception("blur");s.SetBlur(0);under.Close();System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());if(!s.AllowsTransparency||s.shell.Opacity!=.55)throw new Exception("opacity");s.Overlay();if(s.shell.Opacity!=1)throw new Exception("reset opacity");s.Gray();s.Pause();if(s.timer.Text!="Пауза"||s.message.Text!="")throw new Exception("pause label");s.Pause();if(s.timer.Text=="Пауза")throw new Exception("resume label");s.Advance(true);if(Data.Read<Settings>("settings").Log.Count!=1)throw new Exception("log");var pack=JsonSerializer.Deserialize<HistoryPack>(JsonSerializer.Serialize(s.Pack()));s.MergePack(pack);if(s.cfg.Log.Count!=1)throw new Exception("duplicate import");s.Width=1000;s.Height=720;s.Diary(DateTime.Today.AddDays(-1));s.Diary();if(s.diaryDate!=DateTime.Today)throw new Exception("journal date");Render("journal.png");CheckDiaryMenu();s.cfg.DiaryList=true;s.Diary();Render("journal-list.png");CheckDiaryMenu();s.cfg.DiaryList=false;s.cfg.Star.Add(path);s.Lists();Render("star.png");if(NavBounds()!=navBounds)throw new Exception("Favorites navigation moved");if(s.results.Count!=1)throw new Exception("star");s.cfg.Star.Clear();s.cfg.Block.Add(path);s.Lists(true);s.SelectOne(0,false);Render("excluded.png");s.TestPhotoMenu(s.visible.Values.First().tile,"excluded-menu.png","Вернуть в практику");if(NavBounds()!=navBounds)throw new Exception("Excluded navigation moved");s.restorePhoto.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));if(s.cfg.Block.Count!=0||s.results.Count!=0)throw new Exception("restore photo");s.Home();s.mode.SelectedIndex=3;if(s.Plan().Limit!=30)throw new Exception("memory");s.mode.SelectedIndex=2;if(s.Plan().Total!=17)throw new Exception("mix");s.mode.SelectedIndex=0;s.count.Text="1";s.cache[folder.Id]=new[]{path,path+"a.jpg"};File.Copy(path,path+"a.jpg");s.Start(false);
 void Wait(){var end=DateTime.UtcNow.AddSeconds(6);while(s.loading&&DateTime.UtcNow<end)Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);if(s.loading||s.raw==null)throw new Exception($"wait failed {s.loading} {s.run?.Seen.Count} {s.message.Text} {s.run?.Done}");}
 Wait();s.paused=true;s.Advance(false);Wait();if(!s.paused)throw new Exception("pause on skip");s.run.Phase=3;s.Advance(false);if(!s.paused)throw new Exception("pause on break");if(s.cfg.Log.Count!=1||s.run.Done!=0)throw new Exception("skip");s.Back();Wait();s.Advance(false);Wait();s.paused=false;s.run.Elapsed=61;s.Tick();if(s.cfg.Log.Count!=2||s.run!=null)throw new Exception("timeout");s.seconds.Text="3:20";s.count.Text="12";s.rests.Text="1,1:30";if(s.Plan().Limit!=200||s.Plan().Total!=12||s.Plan().Rest!=90)throw new Exception("custom");s.Start(false);Wait();s.Advance(true);Wait();if(s.run.Phase!=3||s.run.Limit!=90)throw new Exception("break");s.run.Elapsed=91;s.Tick();if(s.run.Phase!=0||s.run.Done!=1)throw new Exception("break end");s.Advance(true);s.ClearJournal();if(s.cfg.Log.Count!=0||s.cfg.Completed.Count!=2)throw new Exception("reset");s.cfg.Tags[folder.Path]=40;s.cfg.Tags[path]=64;var candidates=new HashSet<string>{path,path+"a.jpg"};s.resolved.Clear();s.FilterTags(candidates,40);if(candidates.Single()!=path+"a.jpg"||s.Effective(path)!=72||Apply(40,16)!=48||Apply(40,2)!=2||Apply(40,RemoveBits(2047))!=0)throw new Exception("tags");
 s.Accent("#332244");s.cfg.Filter=40;s.Save();var check=Data.Read<Settings>("settings");if(check.Accent!="#332244"||check.Tags[path]!=64||check.Filter!=40)throw new Exception("persistence");
 s.Home();Render("filter.png");s.Start(false);Wait();if(s.current!=path+"a.jpg")throw new Exception("filtered session");s.Advance(true);s.Home();s.mode.SelectedIndex=0;s.rests.Text="0,60";s.Receive(new[]{path,path+"a.jpg",path});Wait();if(s.pool.Count!=1||s.run.Total!=2)throw new Exception("direct");s.ToggleStrip();Render("strip.png");s.TestPhotoMenu((Button)s.stripCanvas.Children[0],"strip-menu.png","Показать следующей");var next=s.pool.Single();s.QueueNext(next);var previous=s.current;var before=s.cfg.Log.Count;s.run.Used=12;s.Advance(false);Wait();
 void PressNav(string uid)=>s.controls.Children.OfType<Button>().Single(b=>b.Uid==uid).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 for(int j=0;j<15;j++){
  PressNav("prev");PressNav("next");Wait();
  if(s.back!=0||s.current!=next||s.run.Done!=0||s.run.Skipped.Count!=1)throw new Exception("Rapid back and forward");
 }
 PressNav("prev");PressNav("next");PressNav("prev");PressNav("check");PressNav("check");Wait();
 if(s.back!=0||s.current!=next||s.run.Done!=1||s.cfg.Log.Count!=before+1||s.cfg.Log.Last().File!=previous||s.cfg.Log.Last().Seconds!=12)throw new Exception("complete skipped");
 s.Back();Wait();s.Advance(true);Wait();
 if(s.run.Done!=1||s.cfg.Log.Count!=before+1)throw new Exception("duplicate completion");
 if(s.current!=next)throw new Exception("queue");s.Advance(true);
 // Resume a skipped picture even if the play click arrives during decoding.
 s.Receive(new[]{path,path+"a.jpg"});Wait();s.countdownLeft=0;
 var recovered=s.current;var priorCount=s.cfg.Log.Count;
 s.run.Plan=new(){new(1,60),new(1,5)};
 s.run.Elapsed=s.run.Used=11;s.run.Extra=5;PressNav("next");Wait();
 var interrupted=s.current;s.run.Elapsed=s.run.Used=7;
 PressNav("prev");PressNav("pause");Wait();
 if(s.paused||s.current!=recovered||s.run.Current!=recovered||s.back!=0||s.run.Extra!=5||s.run.Elapsed<11||s.run.Elapsed>12||s.run.Done!=0)throw new Exception("Resume skipped photo");
 s.Pause();s.End("Пауза",true);s.Start(true);Wait();
 if(s.current!=recovered||s.run.Interrupted.Single().File!=interrupted)throw new Exception("Resume saved photo");
 s.Pause();s.run.Every=1;s.run.Rest=30;PressNav("check");Wait();
 if(s.current!=interrupted||s.run.Phase!=3||s.run.Done!=1||s.cfg.Log.Last().File!=recovered||s.cfg.Log.Last().Seconds<11)throw new Exception("Return after skipped photo");
 s.run.Elapsed=31;s.Tick();
 if(s.run.Limit!=60||s.run.Phase!=0||s.run.Elapsed<7||s.run.Elapsed>8||s.run.Used<7||s.run.Used>8)throw new Exception("Interrupted timer");
 PressNav("check");
 if(s.run!=null||s.cfg.Log.Count!=priorCount+2||s.cfg.Log.Last().File!=interrupted)throw new Exception("Resumed photo count");
 var baseline=s.cfg.Log.ToArray();
 var fresh=new[]{path+"reset1.jpg",path+"reset2.jpg"};
 foreach(var file in fresh)File.Copy(path,file);
 s.cfg.Star.AddRange(fresh);s.Lists();Render("group.png");s.AllPhotos();
 s.TestPhotoMenu(s.visible[fresh[0]].tile,"group-menu.png","Снять");
 var groupSettings=Data.Read<Settings>("settings");
 if(s.selection.Count!=0||fresh.Any(f=>(groupSettings.Tags.GetValueOrDefault(f)&Bit(11))==0))throw new Exception("Group menu tags");
 foreach(var file in fresh){s.cfg.Star.Remove(file);s.cfg.Tags.Remove(file);}
 s.resolved.Clear();s.Home();
 s.cache[folder.Id]=fresh;s.cfg.Filter=s.cfg.Deny=0;s.cfg.SubjectFilters.Clear();s.cfg.Exclude=true;s.cfg.Favorites=false;
 s.count.Text="2";s.Start(false);Wait();s.Advance(true);Wait();
 var resetRun=s.run;s.ResetSession(resetRun);
 if(s.run!=null||File.Exists(Data.FileOf("run"))||s.cfg.Sessions.ContainsKey(resetRun.Id)||!s.cfg.Log.SequenceEqual(baseline)||!Data.Read<Settings>("settings").Log.SequenceEqual(baseline))throw new Exception("Session reset");
 void CheckPool(){
  s.Start(false);Wait();
  if(!s.pool.Append(s.current).ToHashSet(CI).SetEquals(fresh))throw new Exception("Reset pool");
 }
 CheckPool();s.Advance(true);Wait();s.End("Пауза",true);
 var savedRun=Data.Read<Run>("run");s.ResetSession(savedRun);
 if(File.Exists(Data.FileOf("run"))||!s.cfg.Log.SequenceEqual(baseline)||JsonSerializer.Deserialize<HistoryPack>(File.ReadAllText(Data.FileOf("before-session-reset"))).Diary.Single().Session!=savedRun.Id)throw new Exception("Saved session reset");
 CheckPool();
 var timedPhoto=s.current;
 s.completeButton.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=UIElement.PreviewMouseLeftButtonDownEvent});
 s.countdownLeft=0;s.paused=false;s.run.Elapsed=61;s.Tick();Wait();PressNav("check");
 if(s.run?.Done!=1||s.cfg.Log.Last().File!=timedPhoto)throw new Exception("Click crossed timeout");
 s.End("Завершено");
 File.WriteAllText("result.txt","PASS "+root);
 }catch(Exception e){File.WriteAllText("result.txt",e.ToString());Environment.ExitCode=1;}}
}











