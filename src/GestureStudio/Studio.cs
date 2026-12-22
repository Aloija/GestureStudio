partial class Studio:Window{
 Settings cfg;Run run;StackPanel folders; TextBlock status,estimate,summary;ComboBox mode;TextBox seconds,count;TextBox mix,mem,rests; Dictionary<string,string[]> cache=new();HashSet<string> busy=new();
 static Brush Ink(string c)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(c));
 const string mint="#B1C1D0",muted="#AFB6C5",dark="#242527",panel="#323335";
 static Thickness pad=new(5);
 static TextBlock T(string s,int size=15,string color="#F1F3F6")=>new(){Text=s,FontSize=size,Foreground=color==mint?accentText:color==muted||color is "#F1F3F6" or "#F3F4F6" or "#FFFFFF" or "#EEEFF1"?Surface(color):Ink(color),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(7,5,7,5),TextWrapping=TextWrapping.Wrap};
 static Button B(string s,Action click,bool primary=false){
 var b=new Button{Content=s,HorizontalContentAlignment=HorizontalAlignment.Center,Padding=new Thickness(13,9,13,9),Margin=new Thickness(4),Foreground=primary?contrast:Surface("#FFFFFF"),Background=primary?accent:Surface("#444649"),BorderThickness=new Thickness(0),Cursor=Cursors.Hand};
 var shape=new FrameworkElementFactory(typeof(Border));shape.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));shape.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(BackgroundProperty));
 var cp=new FrameworkElementFactory(typeof(ContentPresenter));cp.SetValue(MarginProperty,new TemplateBindingExtension(Control.PaddingProperty));cp.SetValue(HorizontalAlignmentProperty,new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));cp.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);shape.AppendChild(cp);
 b.Template=new ControlTemplate(typeof(Button)){VisualTree=shape};b.MouseEnter+=(_,_)=>b.Opacity=.78;b.MouseLeave+=(_,_)=>b.Opacity=1;b.Click+=(_,_)=>click();return b;}
 static CheckBox C(string s,bool value,Action<bool> set){
 var c=new CheckBox{Content=s,Foreground=Surface("#FFFFFF"),IsChecked=value,Margin=new Thickness(9),VerticalContentAlignment=VerticalAlignment.Center};{
 var track=new Border{Width=34,Height=19,CornerRadius=new CornerRadius(10),Margin=new Thickness(0,0,7,0)};var knob=new Border{Width=15,Height=15,CornerRadius=new CornerRadius(8),Margin=new Thickness(2),Background=Brushes.White};track.Child=knob;
 void Repaint(){bool on=c.IsChecked==true;track.Background=on?accent:Surface("#55575B");knob.HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left;}
 var stack=new StackPanel{Orientation=Orientation.Horizontal};stack.Children.Add(track);stack.Children.Add(new TextBlock{Text=s,Foreground=Surface("#FFFFFF"),VerticalAlignment=VerticalAlignment.Center});c.Content=stack;c.Template=new ControlTemplate(typeof(CheckBox)){VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))};c.Checked+=(_,_)=>Repaint();c.Unchecked+=(_,_)=>Repaint();Repaint();}
 c.Click+=(_,_)=>set(c.IsChecked==true);return c;}
 static TextBox Box(string s,int width=230){var box=new TextBox{Text=s,Background=Surface("#222426"),Foreground=Surface("#FFFFFF"),CaretBrush=Surface("#FFFFFF"),BorderBrush=Surface("#696C70"),Width=width,Margin=pad,Padding=pad,VerticalContentAlignment=VerticalAlignment.Center};
  box.GotKeyboardFocus+=(_,_)=>box.BorderBrush=accentText;box.LostKeyboardFocus+=(_,_)=>box.BorderBrush=Surface("#696C70");return box;}
 static ComboBox Pick(string[] items,string s,bool edit=true){
 var p=new ComboBox{IsEditable=edit,Width=edit?110:222,Padding=pad,Margin=pad,ItemsSource=items};if(edit)p.Text=s;else p.SelectedIndex=0;return p;}
 static WrapPanel Row(params UIElement[] a){var p=new WrapPanel();foreach(var e in a)p.Children.Add(e);return p;}
 static StackPanel Col(params UIElement[] a){var p=new StackPanel();foreach(var e in a)p.Children.Add(e);return p;}
 static Border Card(params UIElement[] a)=>new(){Background=Surface(panel),CornerRadius=new CornerRadius(13),Margin=new Thickness(3,6,3,6),Padding=new Thickness(13),Child=Col(a)};
 static ScrollViewer Scroll(UIElement e)=>SlimScroll(e);
 static void Info(string s)=>Ask(s,"Gesture Studio");
 void Save(){Data.Write("settings",cfg);QueueIdentity();}
 [STAThread]public static void Main(string[] args){
 try{
 if(args.FirstOrDefault()=="--apply-update"){ApplyUpdate(args);return;}
 SetCurrentProcessExplicitAppUserModelID("GestureStudio.Desktop");if(args.Contains("--test")){Test();return;}
 using var mutex=new System.Threading.Mutex(true,args.Contains("--startup-test")?null:@"Local\GestureStudioWindow",out var first);if(!first){Info("Gesture Studio уже открыта.");return;}
 var app=new Application();
 AppDomain.CurrentDomain.UnhandledException+=(_,e)=>{if(e.ExceptionObject is Exception ex)ReportError(ex);};
 if(args.Contains("--startup-test")){
 Data.Home=Path.Combine(Environment.CurrentDirectory,"startup-fixture");
 var win=new Studio{ShowInTaskbar=false,ShowActivated=false,WindowStartupLocation=WindowStartupLocation.Manual,Left=-26000,Top=-26000};
 var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
 timer.Tick+=(_,_)=>{if(!win.managing){if(win.busy.Count>0||win.completedCountEpoch!=win.countEpoch)return;win.Manage();timer.Interval=TimeSpan.FromMilliseconds(400);return;}timer.Stop();var n=win.cache.Values.Sum(v=>v.Length);var nodes=win.roots.SelectMany(Flatten).Count();var shown=win.visible.Count;win.Home();File.WriteAllText("startup-result.txt",$"Visible={win.IsVisible} Loaded={win.IsLoaded} Busy={win.busy.Count} Files={n} Roots={win.cfg.Folders.Count} Nodes={nodes} Thumbs={shown} Build={buildNumber}");win.Close();};timer.Start();app.Run(win);return;}
 RecoverStartup();var main=new Studio();main.Loaded+=async (_,_)=>{
  main.Maintenance();main.CheckUpdates();
  if(args.FirstOrDefault() is "--updated" or "--update-failed"){
   try{await FinishUpdate(args);}catch(Exception e){ReportError(e);}
   Info(args[0]=="--updated"?"Обновление установлено. Сборка "+buildNumber:"Установить обновление не удалось. Проверь доступ к папке программы.");
  }
 };app.Run(main);}catch(Exception e){ReportError(e);Info(e.Message);}}
 [System.Runtime.InteropServices.DllImport("shell32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,ExactSpelling=true)] static extern int SetCurrentProcessExplicitAppUserModelID(string id);
 public Studio(){
 SourceInitialized+=(_,_)=>SetTaskbarName();
 Chrome();Theme();Directory.CreateDirectory(Data.Home);cfg=Data.Read<Settings>("settings");cfg.ExpandedFolders=new(cfg.ExpandedFolders??new(),CI);Migrate();ApplyTheme();cfg.Tags=new(cfg.Tags,StringComparer.OrdinalIgnoreCase);var ids=Data.Read<IdentityStore>("identities");cfg.Fingerprints=new(ids.Files,CI);cfg.Anchors=new(ids.Folders,CI);if(!cfg.BackgroundChosen&&cfg.Color=="#343434")cfg.Color="#000000";
 Title="Gesture Studio";FontFamily=new FontFamily("Segoe UI");FontSize=15;Background=Brushes.Transparent;Foreground=Surface("#FFFFFF");MinHeight=400;MinWidth=555;
 Width=cfg.W;Height=cfg.H;if(cfg.RememberPosition&&double.IsFinite(cfg.X)&&cfg.X+Width>SystemParameters.VirtualScreenLeft+60&&cfg.X<SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-60&&cfg.Y>=SystemParameters.VirtualScreenTop&&cfg.Y<SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-50){Left=cfg.X;Top=cfg.Y;}else WindowStartupLocation=WindowStartupLocation.CenterScreen;
 Closing+=(_,_)=>{RememberPosition();building?.Cancel();if(run!=null)Checkpoint();else Capture();if(!fullscreen){var r=RestoreBounds;cfg.X=r.X;cfg.Y=r.Y;cfg.W=r.Width;cfg.H=r.Height;}Save();};
 PreviewKeyUp+=ReleaseKey;Deactivated+=(_,_)=>{if(original)ShowOriginal(false);};PreviewKeyDown+=Keys;AllowDrop=true;Drop+=(_,e)=>{if(run==null&&exitOptions==null&&e.Data.GetData(DataFormats.FileDrop) is string[] paths)Receive(paths);};
 StateChanged+=(_,_)=>{if(WindowState==WindowState.Minimized&&run!=null&&cfg.AutoMinimizePause&&!paused){paused=true;watch.Restart();Tick();Checkpoint();}};
 AddHandler(ToolTipService.ToolTipOpeningEvent,new ToolTipEventHandler((_,e)=>{if(!cfg.ShowHints)e.Handled=true;}));
 ConfigureCache();tick.Tick+=(_,_)=>Tick();Home();
 Loaded+=StartIndexes;
 }
 void StartIndexes(object sender,RoutedEventArgs args){
 Loaded-=StartIndexes;
 foreach(var f in cfg.Folders.Where(x=>x.Enabled).ToArray())Index(f,false);
 }
 void Home(){RememberPosition();collection=0;managing=false;galleryEpoch++;
 folders=new();status=T("Перетащи папки сюда или выбери их в Проводнике.",13,muted);estimate=T("",15,mint);
 mode=Pick(new[]{"По таймеру","Свободная практика","Смешанная тренировка","По памяти"},"",false);mode.SelectedIndex=cfg.Mode;
 seconds=Box(cfg.Time,86);count=Box(cfg.Number,65);
 mix=Box(cfg.Mix,285);mem=Box(cfg.Memory,155);rests=Box(cfg.Rest,95);
 var regular=Choice("Время на рисунок",seconds,"30 45 60 120 300 600","30 с|45 с|1 мин|2 мин|5 мин|10 мин",true);var num=Choice("Количество",count,"1 5 10 15 20","1|5|10|15|20",false);
 var name=Box("",150);
 var presets=Row();void Presets(){presets.Children.Clear();foreach(var k in cfg.Presets.Keys){var b=Small(k,()=>{mix.Text=cfg.Presets[k];name.Text=k;});b.ToolTip=cfg.Presets[k];presets.Children.Add(b);}}Presets();
 var custom=Col(BlockEditor(),Row(T("Название"),name,B("Сохранить",()=>{if(name.Text.Trim()=="")return;cfg.Presets[name.Text.Trim()]=mix.Text;Presets();Save();})),presets);
 var memory=Row(T("Изучить, скрыть, проверить · секунды"),mem);
 var pairRest=cfg.Rest.Split(',');var every=Box(pairRest[0]=="0"?"5":pairRest[0],56);var duration=Box(pairRest.ElementAtOrDefault(1)??"60",78);
 FormatDuration(duration);var fields=Row(T("После",14,muted),every,T("рисунков на",14,muted),duration);
 void Sync(bool on){fields.Visibility=on?Visibility.Visible:Visibility.Collapsed;rests.Text=(on?every.Text:"0")+","+duration.Text;}
 var restSwitch=C("Перерывы",pairRest[0]!="0",Sync);Sync(restSwitch.IsChecked==true);
 every.TextChanged+=(_,_)=>Sync(restSwitch.IsChecked==true);duration.TextChanged+=(_,_)=>Sync(restSwitch.IsChecked==true);
 var pause=Row(restSwitch,fields);
 void Update(){
 if(matches!=null)CountMatches();int m=mode.SelectedIndex;regular.Visibility=m==0?Visibility.Visible:Visibility.Collapsed;num.Visibility=m is 0 or 3?Visibility.Visible:Visibility.Collapsed;custom.Visibility=m==2?Visibility.Visible:Visibility.Collapsed;memory.Visibility=m==3?Visibility.Visible:Visibility.Collapsed;
 try{var r=Plan();var total=r.Plan.Sum(x=>(long)x.Count*x.Seconds)+(long)Math.Max(0,r.Total-1)/Math.Max(1,r.Every)*(r.Every==0?0:r.Rest);estimate.Text=r.Free?"Без таймера и лимита":$"{r.Total} рис.   ·   {Clock(total)}";}catch{estimate.Text="Проверь параметры";}}
 mode.SelectionChanged+=(_,_)=>Update();foreach(var e in new Control[]{seconds,count,mix,mem,rests})e.AddHandler(TextBox.TextChangedEvent,new TextChangedEventHandler((_,_)=>Update()));Update();

 var start=startButton=B("Начать   ▷",()=>Start(false),true);
 var resume=B("Продолжить сохранённую",()=>Start(true));if(!File.Exists(Data.FileOf("run")))resume.Visibility=Visibility.Collapsed;else try{var saved=Data.Read<Run>("run");resume.Content=$"Продолжить · готово {saved.Done} · на паузе";}catch{resume.Visibility=Visibility.Collapsed;}
var nav=Navigation(0);
var headline=new DockPanel{Margin=new Thickness(0,0,0,8)};Put(headline,PracticeMenu(),Dock.Right);
 var tags=TagFilter();tags.Visibility=Visibility.Collapsed;
 Button Drop(string key,Func<string> label,StackPanel child){
 var b=B("",()=>{if(child==null){Manage();return;}child.Visibility=Visibility.Visible;var pop=new System.Windows.Controls.Primitives.Popup{PlacementTarget=(Button)child.Tag,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,StaysOpen=false,AllowsTransparency=true};var scroll=SlimScroll(child);scroll.Width=470;scroll.MaxHeight=Math.Max(230,Math.Min(530,ActualHeight-130));pop.Child=Card(scroll);pop.Closed+=(_,_)=>{scroll.Content=null;child.Visibility=Visibility.Collapsed;};pop.IsOpen=true;});
 var name=T(label(),14);var line=new DockPanel{Width=208};line.Children.Add(Glyph(b,key));var arrow=T("⌄",17);DockPanel.SetDock(arrow,Dock.Right);line.Children.Add(arrow);line.Children.Add(name);b.Content=line;
 name.TextTrimming=TextTrimming.CharacterEllipsis;name.TextWrapping=TextWrapping.NoWrap;name.ToolTip=label();if(key=="folder")sourceCount=name;else{filterLabel=name;child.Tag=b;TagTextFilter();}b.Height=46;return b;}
 var sources=Drop("folder",()=>"Библиотека   ·   "+ChosenCount()+" выбрано",null);
 var filter=Drop("tag",FilterName,tags);
 var tab=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Margin=new Thickness(1,10,1,0)};
 var keys=new[]{"clock","free","blocks","memory"};var labels=new[]{"Таймер","Свободно","Блоки","Память"};
 for(int j=0;j<4;j++){int i=j;var b=B("",()=>mode.SelectedIndex=i);b.Padding=new Thickness(5,9,5,9);b.Margin=new Thickness(1);b.Content=new StackPanel{Orientation=Orientation.Horizontal,Children={Glyph(b,keys[i],19),new TextBlock{Text=labels[i],Margin=new Thickness(7,0,0,0),VerticalAlignment=VerticalAlignment.Center}}};tab.Children.Add(b);}
 void Tabs(){for(int i=0;i<4;i++){var b=(Button)tab.Children[i];Mark(b,mode.SelectedIndex==i);if(mode.SelectedIndex!=i)b.Background=Surface("#303136");}}
 mode.SelectionChanged+=(_,_)=>Tabs();Tabs();
 start.Height=50;start.FontSize=17;start.FontWeight=FontWeights.SemiBold;estimate.HorizontalAlignment=HorizontalAlignment.Left;
 var opts=Row(pause,C("Без повторов",cfg.Exclude,v=>{cfg.Exclude=v;CountMatches();}),C("Избранное",cfg.Favorites,v=>{cfg.Favorites=v;CountMatches();}));opts.HorizontalAlignment=HorizontalAlignment.Center;
summary=T("",15,mint);summary.Visibility=Visibility.Collapsed;
var pair=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Children={WithPresets(sources,true),WithPresets(filter,false)}};
start.Width=240;start.HorizontalAlignment=HorizontalAlignment.Center;matches=T("",13,muted);estimate.HorizontalAlignment=matches.HorizontalAlignment=HorizontalAlignment.Center;var foot=Col(estimate,matches,start);foot.Margin=new Thickness(0,8,0,0);
var savedActions=Row(resume,Small("Сбросить сессию",ConfirmResetSession));savedActions.Visibility=resume.Visibility;
var main=Col(headline,summary,pair,IndexMeter(),tab,Rule(),regular,num,custom,memory,opts,Rule(),foot,savedActions);main.Width=614;main.Margin=new Thickness(12);
 var sc=FitPage(main);var dock=new DockPanel();dock.Children.Add(sc);Page(dock,nav);Refresh();


















 }
 void Capture(){if(managing||folders==null)return;cfg.Mode=mode.SelectedIndex;cfg.Time=seconds.Text;cfg.Number=count.Text;cfg.Mix=mix.Text;cfg.Memory=mem.Text;cfg.Rest=rests.Text;Save();}
 static int N(string s)=>int.TryParse(s,out int n)&&n>0&&n<=100000?n:throw new FormatException("Укажи целые числа от 1 до 100000.");
 Run Plan(){
 var r=new Run();int m=mode.SelectedIndex;var rest=rests.Text.Split(',');if(rest[0].Trim()!="0"){r.Every=N(rest[0]);r.Rest=Duration(rest[1]);}if(m==1)return r;
 if(m==2)foreach(var pair in mix.Text.Split(',')){var a=pair.Trim().ToLower().Split('x','х','×','*');if(a.Length!=2)throw new FormatException("Пример блоков: 10x30, 5x60");r.Plan.Add(new(N(a[0]),Duration(a[1])));}
 else if(m==3){r.Memory=true;r.Times=mem.Text.Split(',').Select(N).ToArray();if(r.Times.Length!=3)throw new FormatException("Нужно три интервала");r.Plan.Add(new(N(count.Text),r.Times.Sum()));}
 else r.Plan.Add(new(N(count.Text),Duration(seconds.Text)));
 return r;
 }
 void MoveRoot(Folder f)=>MoveLocation(f.Path,true);
 void MoveLocation(string path,bool source=false){
 if(busy.Count!=0||identityWorking){Info("Дождись завершения фоновой обработки.");return;}
 var d=new Microsoft.Win32.OpenFolderDialog{Title="Новое расположение папки"};if(d.ShowDialog()!=true)return;
 var dest=Path.TrimEndingDirectorySeparator(d.FolderName);if(CI.Equals(path,dest))return;
 
 if(Ask($"Перенести привязки?\n{path}\n→ {dest}\nПроверь, что структура папки совпадает. Файлы не изменятся.",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 Data.Write("before-move-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"),cfg);
 var mapping=new Dictionary<string,string>(CI){{path,dest}};Relocate(mapping);
 var refresh=cfg.Folders.Where(f=>Folder.Within(path,f.Path)||Folder.Within(dest,f.Path)||Folder.Within(f.Path,path)).ToArray();
 foreach(var f in refresh.Where(f=>Folder.Within(f.Path,path))){
 var oldId=f.Id;f.Path=MapPath(f.Path,mapping);f.Id=KeyFor(f.Path);f.Count=-1;cache.Remove(oldId);directories.Remove(oldId);}
 if(!cfg.Folders.Any(f=>Folder.Within(dest,f.Path)))Add(dest);
 foreach(var f in refresh)if(Directory.Exists(f.Path))Index(f,true);
 Save();Refresh();}
 void Browse(){var d=new Microsoft.Win32.OpenFolderDialog{Multiselect=true};if(d.ShowDialog()==true)foreach(var p in d.FolderNames)Add(p);}
 static string KeyFor(string p)=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(p.ToUpperInvariant())));
 void Add(string p){p=Path.TrimEndingDirectorySeparator(Path.GetFullPath(p));var restored=cfg.Folders.Where(x=>x.Restore(p)).ToList();
 if(restored.Count>0){foreach(var src in restored)if(!cache.ContainsKey(src.Id))Index(src,false);Save();Refresh();if(managing){var found=roots.SelectMany(Flatten).FirstOrDefault(n=>CI.Equals(n.Path,p));if(found!=null){for(var a=found.Parent;a!=null;a=a.Parent)expanded.Add(a.Key);Rows();ChooseDir(found,ModifierKeys.None);}}return;}
 var f=cfg.Folders.FirstOrDefault(x=>x.Path.Equals(p,StringComparison.OrdinalIgnoreCase));if(f==null){f=new(){Path=p,Id=KeyFor(p)};cfg.Folders.Add(f);}f.Enabled=true;if(!cache.ContainsKey(f.Id))Index(f,false);else f.Count=cache[f.Id].Length;Save();Refresh();if(managing){active=roots.FirstOrDefault(b=>b.Root==f);pendingFolder=null;cfg.LastFolder=active?.Key??"";selection.Clear();Rows();ReloadGallery();}}
 readonly Dictionary<string,(int files,int dirs,bool saving)> scanState=new();
 StackPanel scanPanel;TextBlock scanLabel;
 StackPanel IndexMeter(){
 scanLabel=T("",12,mint);
 var track=new Grid{Height=4,Background=Surface("#494B50"),ClipToBounds=true,Margin=new Thickness(7,0,7,7)};
 var shift=new TranslateTransform();
 var pulse=new Border{Width=72,Background=accent,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(2),RenderTransform=shift};
 track.Children.Add(pulse);
 void Animate(){shift.BeginAnimation(TranslateTransform.XProperty,track.IsVisible?new System.Windows.Media.Animation.DoubleAnimation(0,Math.Max(0,track.ActualWidth-72),TimeSpan.FromSeconds(1.15)){AutoReverse=true,RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever}:null);}
 track.IsVisibleChanged+=(_,_)=>Animate();track.SizeChanged+=(_,_)=>Animate();
 scanPanel=Col(scanLabel,track);UpdateMeter();return scanPanel;}
 void UpdateMeter(){
 if(scanPanel==null)return;
 scanPanel.Visibility=busy.Count==0?Visibility.Collapsed:Visibility.Visible;
 if(busy.Count==0)return;
 var stats=scanState.Values;
 scanLabel.Text=stats.Count==0?"Загрузка каталога…":(stats.All(s=>s.saving)?"Сохранение…":"Поиск…")+$"   {stats.Sum(s=>s.files):N0} фото  ·  {stats.Sum(s=>s.dirs):N0} папок";}
 async void Index(Folder f,bool force){
 if(!busy.Add(f.Id))return;UpdateMeter();if(force){small.Clear();order.Clear();verified.Clear();}Refresh();
 string id=f.Id;bool hadIndex=File.Exists(Data.Index(f));var previous=cache.GetValueOrDefault(id)??Array.Empty<string>();
 try{
 if(force&&previous.Length==0&&hadIndex)previous=await Task.Run(()=>Data.Load(f));
 void Report(int files,int dirs,bool saving)=>Dispatcher.BeginInvoke(new Action(()=>{if(busy.Contains(id)){scanState[id]=(files,dirs,saving);UpdateMeter();}}));
 var a=await Task.Run(()=>!force&&File.Exists(Data.Index(f))?Data.Load(f):Data.Scan(f,partial=>Dispatcher.BeginInvoke(new Action(()=>{if(f.Count<0&&busy.Contains(id)){cache[id]=partial;Refresh();}})),Report));
 if(f.Id!=id)return;if(force||!hadIndex){var oldSet=new HashSet<string>(previous,CI);await Recover(a.Where(p=>!oldSet.Contains(p)).ToArray(),a);}cache[id]=a;identityTried.Clear();f.Count=a.Length;directories[id]=await Task.Run(()=>Data.Read<List<string>>(id+".dirs"));Save();
 }catch(Exception e){Info(f.Path+"\n"+e.Message+"\nСтарый индекс сохранён. Нажми «Обновить», когда папка доступна.");}
 finally{busy.Remove(id);scanState.Remove(id);UpdateMeter();Refresh();}
 }
 void Refresh(){if(folders!=null){UpdateCount();CountMatches();}if(managing&&collection==0)BuildTree();}
}


