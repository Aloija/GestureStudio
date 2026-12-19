partial class Studio{
 static TextBlock TitleText(string title){var t=T(title,25);t.FontWeight=FontWeights.SemiBold;t.HorizontalAlignment=HorizontalAlignment.Center;return t;}
 void Lists(bool hidden=false){
 folders=null;managing=true;collection=hidden?2:1;active=null;selection.Clear();anchor=-1;galleryEpoch++;
 var dock=new DockPanel{MaxWidth=1150,Margin=new Thickness(14,6,14,10)};
 var tabs=Row(B($"Избранное   {cfg.Star.Count}",()=>Lists(),!hidden),B($"Исключённые   {cfg.Block.Count}",()=>Lists(true),hidden));excludedTab=(Button)tabs.Children[1];tabs.HorizontalAlignment=HorizontalAlignment.Center;
 var bar=new DockPanel();Put(bar,B("‹  Практика",Home),Dock.Left);Put(bar,new Border{Width=106},Dock.Right);bar.Children.Add(TitleText("Коллекции"));
 Put(dock,Col(bar,tabs,Rule()),Dock.Top);dock.Children.Add(Gallery());Page(dock);ReloadGallery();}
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
 managing=false;folders=null;var day=date??cfg.Log.LastOrDefault()?.Date.Date??DateTime.Today;var month=new DateTime(day.Year,day.Month,1);
 var log=cfg.Log;var counts=log.GroupBy(x=>x.Date.Date).ToDictionary(x=>x.Key,x=>x.Count());
 var calendar=new System.Windows.Controls.Primitives.UniformGrid{Columns=7,MaxWidth=665,HorizontalAlignment=HorizontalAlignment.Center};
 foreach(var s in "Пн Вт Ср Чт Пт Сб Вс".Split())calendar.Children.Add(T(s,13,muted));
 for(int i=0;i<((int)month.DayOfWeek+6)%7;i++)calendar.Children.Add(new Border());
 for(int i=0;i<DateTime.DaysInMonth(day.Year,day.Month);i++){var d=month.AddDays(i);var n=counts.GetValueOrDefault(d);var b=B(d.Day+(n>0?$" · {n}":""),()=>Diary(d),d==day);b.Padding=new Thickness(2,8,2,8);b.FontSize=13;if(d!=day)b.Background=Heat(n);calendar.Children.Add(b);}
 var bar=new DockPanel();Put(bar,B("‹  Практика",Home),Dock.Left);Put(bar,new Border{Width=106},Dock.Right);bar.Children.Add(TitleText("Дневник"));
 var streaks=Streaks(counts.Keys,DateTime.Today);
 var body=Col(
 Card(T($"Рисунки  {log.Count}     ·     Дни  {counts.Count}     ·     Время  {Clock(log.Sum(x=>x.Seconds))}",19,mint),
 T($"Серия дней: {streaks.current}     ·     Рекорд: {streaks.longest}",17,mint),
 T($"Уникальных фото: {log.Select(x=>x.File).Distinct(StringComparer.OrdinalIgnoreCase).Count()}     Сессий: {log.Select(x=>x.Session).Distinct().Count()}     За 7 дней: {log.Count(x=>x.Date>=DateTime.Today.AddDays(-6))}     За месяц: {log.Count(x=>x.Date>=month&&x.Date<month.AddMonths(1))}",14)),
 Row(B("‹",()=>Diary(month.AddMonths(-1))),T(day.ToString("MMMM yyyy",new System.Globalization.CultureInfo("ru-RU")),19),B("›",()=>Diary(month.AddMonths(1))),B("Сегодня",()=>Diary(DateTime.Today))),calendar);
 var entries=log.Where(x=>x.Date.Date==day).ToList();
 body.Children.Add(T($"{day:dd.MM.yyyy}   ·   {entries.Count} рис.   ·   {Clock(entries.Sum(x=>x.Seconds))}",19,mint));
 foreach(var g in entries.GroupBy(x=>x.Session)){
 var session=T($"{g.First().Date:HH:mm}   ·   {g.Count()} рис.   ·   {Clock(g.Sum(x=>x.Seconds))}",13,muted);session.Margin=new Thickness(7,8,7,5);body.Children.Add(session);
 var list=Col();int n=0;
 foreach(var x in g){var img=new Image{Width=44,Height=44,Stretch=Stretch.Uniform,Margin=new Thickness(4,2,7,2)};
 img.Loaded+=async(_,_)=>{try{await thumbs.WaitAsync();try{if(img.IsLoaded)img.Source=await Task.Run(()=>Data.Decode(x.File,128));}finally{thumbs.Release();}}catch{}};
 var row=new Grid{Height=50};foreach(var w in new[]{new GridLength(58),new GridLength(62),new GridLength(1,GridUnitType.Star),new GridLength(108)})row.ColumnDefinitions.Add(new(){Width=w});
 var time=T(Clock(x.Seconds),13);time.Margin=new Thickness(4,0,4,0);Grid.SetColumn(time,1);var name=Single(Path.GetFileName(x.File),13);name.ToolTip=x.File+"\n"+string.Join("\n",log.Where(t=>t.File==x.File).Select(t=>t.Date.ToString("dd.MM.yyyy HH:mm")+"  "+Clock(t.Seconds)));Grid.SetColumn(name,2);
 var actions=Row(I("tag","Теги",()=>EditTags(x.File,false)),I("folder","Открыть папку",()=>Reveal(x.File)),I("reset","Отменить зачёт",()=>{if(MessageBox.Show("Убрать запись из дневника?",Title,MessageBoxButton.YesNo)==MessageBoxResult.Yes){log.Remove(x);Save();Diary(day);}}));
 foreach(Button b in actions.Children){b.Width=32;b.Height=32;b.Margin=new Thickness(2);b.Padding=new Thickness(3);}
 actions.VerticalAlignment=VerticalAlignment.Center;actions.HorizontalAlignment=HorizontalAlignment.Right;Grid.SetColumn(actions,3);
 row.Children.Add(img);row.Children.Add(time);row.Children.Add(name);row.Children.Add(actions);
 list.Children.Add(new Border{Child=row,Background=Ink(n++%2==0?"#2D2E31":"#303134"),BorderBrush=Ink("#393A3D"),BorderThickness=new Thickness(0,0,0,1)});}
 body.Children.Add(new Border{Child=list,Background=Ink(panel),CornerRadius=new CornerRadius(8),ClipToBounds=true,Margin=new Thickness(4,0,4,5)});}
 var seen=log.Select(x=>x.File).ToHashSet(StringComparer.OrdinalIgnoreCase);body.Children.Add(Rule());body.Children.Add(T("Прогресс по папкам",19,mint));
 foreach(var f in cfg.Folders)if(cache.TryGetValue(f.Id,out var files)){var a=files.Where(f.Contains).ToList();body.Children.Add(T($"{a.Count(seen.Contains)} / {a.Count}    {f.Path}",14));}
 body.Children.Add(T("Длительность заданий",19,mint));foreach(var g in log.GroupBy(x=>x.Limit).OrderBy(g=>g.Key))body.Children.Add(T((g.Key==0?"Свободные":Clock(g.Key))+$"   ·   {g.Count()} рис.   ·   {Clock(g.Sum(x=>x.Seconds))}"));
 body.Children.Add(T("Последние 8 недель",19,mint));var start=DateTime.Today.AddDays(-((int)DateTime.Today.DayOfWeek+6)%7);for(int i=0;i<8;i++){var monday=start.AddDays(-7*i);var week=log.Where(x=>x.Date>=monday&&x.Date<monday.AddDays(7)).ToList();body.Children.Add(T($"{monday:dd.MM} — {monday.AddDays(6):dd.MM}    {week.Count} рис.   ·   {Clock(week.Sum(x=>x.Seconds))}",14));}
 body.MaxWidth=860;body.Margin=new Thickness(14,4,14,18);var dock=new DockPanel{Margin=new Thickness(12,2,12,5)};bar.MaxWidth=890;Put(dock,bar,Dock.Top);dock.Children.Add(Scroll(body));Page(dock);}
 static System.Threading.SemaphoreSlim thumbs=new(3);
 static void Test(){
 string root=Path.Combine(Environment.CurrentDirectory,"trial-"+Guid.NewGuid().ToString("N"));Data.Home=root;
 try{
 var sub=Directory.CreateDirectory(Path.Combine(root,"A","B"));var path=Path.Combine(sub.FullName,"rot.jpg");
 var src=BitmapSource.Create(120,60,96,96,PixelFormats.Bgr24,null,new byte[120*60*3],360);var meta=new BitmapMetadata("jpg");meta.SetQuery("/app1/ifd/{ushort=274}",(ushort)6);var enc=new JpegBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(src,null,meta,null));using(var fs=File.Create(path))enc.Save(fs);
 var b=Data.Decode(path);if(b.PixelWidth!=60||b.PixelHeight!=120)throw new Exception("orientation "+b.PixelWidth);
 var folder=new Folder{Path=sub.Parent.FullName};Data.Scan(folder,_=>{});var list=Data.Load(folder);if(list.Single()!=path)throw new Exception("index");
 var app=new Application();System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());var s=new Studio();s.cfg.Folders.Add(folder);s.cache[folder.Id]=list;s.Refresh();s.Capture();
 void Render(string file){var el=(FrameworkElement)s.Content;el.Measure(new Size(1000,720));el.Arrange(new Rect(0,0,1000,720));el.UpdateLayout();var bmp=new RenderTargetBitmap(1000,720,96,96,PixelFormats.Pbgra32);bmp.Render(el);if(file=="overlay.png"){byte[] pixel=new byte[4];bmp.CopyPixels(new Int32Rect(20,15,1,1),pixel,4,0);if(Math.Abs(pixel[3]-140)>2)throw new Exception("alpha "+pixel[3]);}var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using var fs=File.Create(file);png.Save(fs);}
 Render("home.png");s.Manage();s.active=s.roots.Single().Children.Single();s.ReloadGallery();Render("library.png");var thumbDeadline=DateTime.UtcNow.AddSeconds(4);while(!s.small.ContainsKey(path)&&DateTime.UtcNow<thumbDeadline)Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);if(!s.small.ContainsKey(path))throw new Exception("thumbnail load");if(s.results.Count!=1)throw new Exception("gallery");s.SelectOne(0,false);s.ApplyBatch(128|256|512,0);if(s.Effective(path)!=896)throw new Exception("batch");s.UndoBatch();if(s.Effective(path)!=0)throw new Exception("undo");s.CheckLibrary(folder,path,Render);s.Home();s.Start(false);
 var until=DateTime.UtcNow.AddSeconds(5);while(s.loading&&DateTime.UtcNow<until)System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
 if(s.loading||s.raw==null||s.timer.Text=="—"||s.message.IsVisible)throw new Exception("load");s.gridSize=2;Render("session.png");s.DrawGrid();
 var hline=(System.Windows.Shapes.Line)s.mesh.Children[1];var vline=(System.Windows.Shapes.Line)s.mesh.Children[0];
 if(s.mesh.Children.Count!=2||Math.Abs(vline.X1-s.frame.ActualWidth/2)>.01||Math.Abs(hline.Y1-s.frame.ActualHeight/2)>.01)throw new Exception("cross");
 s.gridSize=3;s.DrawGrid();if(s.mesh.Children.Count!=4)throw new Exception("thirds");
 s.gridSize=5;s.zoom=1.5;s.Rotate();s.frame.UpdateLayout();s.DrawGrid();if(s.mesh.Children.Count!=6)throw new Exception("square5");
 s.lastGrid=10;s.gridSize=10;s.ToggleImageTool(true);if(s.gridSize!=0)throw new Exception("grid toggle off");s.ToggleImageTool(true);if(s.gridSize!=10)throw new Exception("grid toggle on");s.DrawGrid();if(s.mesh.Children.Count!=13)throw new Exception("square10");s.Reset();
 s.opacityBar.Value=0;if(s.shell.Opacity!=0)throw new Exception("zero");s.Overlay();if(s.shell.Opacity!=1)throw new Exception("recover");s.cfg.Overlay=.55;new System.Windows.Interop.WindowInteropHelper(s).EnsureHandle();s.Overlay();Render("overlay.png");
 var under=new Window{WindowStyle=WindowStyle.None,Background=Brushes.Red,Content=new Border{Background=Brushes.Red},Width=660,Height=820,Top=-26000,Left=-26000,ShowInTaskbar=false,ShowActivated=false};
 s.Width=660;s.Height=820;s.Left=-26000;s.Top=-26000;s.WindowStartupLocation=WindowStartupLocation.Manual;s.ShowInTaskbar=false;s.ShowActivated=false;
 s.Loaded-=s.StartIndexes;under.Show();s.Show();s.UpdateLayout();under.UpdateLayout();
 void CheckBlend(double v){
 s.opacityBar.Value=v;s.UpdateLayout();
 var buffer=new RenderTargetBitmap(660,820,96,96,PixelFormats.Pbgra32);
 buffer.Render(under);buffer.Render(s);
 var px=new byte[4];buffer.CopyPixels(new Int32Rect(330,350,1,1),px,4,0);
 if(Math.Abs(px[2]-255*(1-v))>4||px[1]>4||px[0]>4)throw new Exception("blend "+v+" "+string.Join(",",px));}
 s.Options();Render("options.png");s.exitOptions();s.UpdateLayout();
 CheckBlend(1);CheckBlend(0);CheckBlend(.55);s.SetBlur(22);if((s.photo.Effect as System.Windows.Media.Effects.BlurEffect)?.Radius!=22)throw new Exception("blur");s.SetBlur(0);under.Close();System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());if(!s.AllowsTransparency||s.shell.Opacity!=.55)throw new Exception("opacity");s.Overlay();if(s.shell.Opacity!=1)throw new Exception("reset opacity");s.Gray();s.Pause();if(s.timer.Text!="Пауза"||s.message.Text!="")throw new Exception("pause label");s.Pause();if(s.timer.Text=="Пауза")throw new Exception("resume label");s.Advance(true);if(Data.Read<Settings>("settings").Log.Count!=1)throw new Exception("log");var pack=JsonSerializer.Deserialize<HistoryPack>(JsonSerializer.Serialize(s.Pack()));s.MergePack(pack);if(s.cfg.Log.Count!=1)throw new Exception("duplicate import");s.Diary();Render("journal.png");s.cfg.Star.Add(path);s.Lists();Render("star.png");if(s.results.Count!=1)throw new Exception("star");s.cfg.Star.Clear();s.cfg.Block.Add(path);s.Lists(true);s.SelectOne(0,false);Render("excluded.png");s.restorePhoto.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));if(s.cfg.Block.Count!=0||s.results.Count!=0)throw new Exception("restore photo");s.Home();s.mode.SelectedIndex=3;if(s.Plan().Limit!=30)throw new Exception("memory");s.mode.SelectedIndex=2;if(s.Plan().Total!=17)throw new Exception("mix");s.mode.SelectedIndex=0;s.count.Text="1";s.cache[folder.Id]=new[]{path,path+"a.jpg"};File.Copy(path,path+"a.jpg");s.Start(false);
 void Wait(){var end=DateTime.UtcNow.AddSeconds(6);while(s.loading&&DateTime.UtcNow<end)Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);if(s.loading||s.raw==null)throw new Exception($"wait failed {s.loading} {s.run?.Seen.Count} {s.message.Text} {s.run?.Done}");}
 Wait();s.Advance(false);Wait();if(s.cfg.Log.Count!=1||s.run.Done!=0)throw new Exception("skip");s.Back();Wait();s.Advance(false);Wait();s.paused=false;s.run.Elapsed=61;s.Tick();if(s.cfg.Log.Count!=2||s.run!=null)throw new Exception("timeout");s.seconds.Text="3:20";s.count.Text="12";s.rests.Text="1,1:30";if(s.Plan().Limit!=200||s.Plan().Total!=12||s.Plan().Rest!=90)throw new Exception("custom");s.Start(false);Wait();s.Advance(true);Wait();if(s.run.Phase!=3||s.run.Limit!=90)throw new Exception("break");s.run.Elapsed=91;s.Tick();if(s.run.Phase!=0||s.run.Done!=1)throw new Exception("break end");s.Advance(true);s.ClearJournal();if(s.cfg.Log.Count!=0||s.cfg.Completed.Count!=2)throw new Exception("reset");s.cfg.Tags[folder.Path]=40;s.cfg.Tags[path]=64;var candidates=new HashSet<string>{path,path+"a.jpg"};s.resolved.Clear();s.FilterTags(candidates,40);if(candidates.Single()!=path+"a.jpg"||s.Effective(path)!=72||Apply(40,16)!=48||Apply(40,2)!=2||Apply(40,RemoveBits(2047))!=0)throw new Exception("tags");
 s.Accent("#332244");s.cfg.Filter=40;s.Save();var check=Data.Read<Settings>("settings");if(check.Accent!="#332244"||check.Tags[path]!=64||check.Filter!=40)throw new Exception("persistence");
 s.Home();Render("filter.png");s.Start(false);Wait();if(s.current!=path+"a.jpg")throw new Exception("filtered session");s.Advance(true);s.Home();s.mode.SelectedIndex=0;s.rests.Text="0,60";s.Receive(new[]{path,path+"a.jpg",path});Wait();if(s.pool.Count!=1||s.run.Total!=2)throw new Exception("direct");s.ToggleStrip();Render("strip.png");var next=s.pool.Single();s.QueueNext(next);s.Advance(true);Wait();if(s.current!=next)throw new Exception("queue");s.Advance(true);File.WriteAllText("result.txt","PASS "+root);
 }catch(Exception e){File.WriteAllText("result.txt",e.ToString());Environment.ExitCode=1;}}
}



