record PracticePreset(FolderChoice[] Folders,Mask Filter,Mask Deny,Dictionary<int,FilterClause> Subjects,int Mode,string Time,string Number,string Mix,string Memory,string Rest,bool Exclude,bool Favorites);
partial class Studio{
 FrameworkElement Navigation(int active){
  var bar=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};var captions=new List<TextBlock>();
  void Link(int id,string icon,string text,Action open){
   var b=B("",()=>{if(id==active)return;exitOptions?.Invoke();Capture();Save();open();});
   b.ToolTip=text;b.Padding=new Thickness(10,9,10,9);
   var label=new TextBlock{Text=text,Margin=new Thickness(7,0,0,0)};captions.Add(label);
   b.Content=new StackPanel{Orientation=Orientation.Horizontal,Children={Glyph(b,icon,18),label}};
   b.Background=id==active?Surface("#37393E"):Brushes.Transparent;b.Foreground=id==active?accentText:Surface("#EEEFF1");bar.Children.Add(b);
  }
  Link(0,"clock","Практика",Home);Link(1,"folder","Библиотека",Manage);Link(2,"book","Дневник",()=>Diary());
  Link(3,"heart","Избранное",()=>Lists());Link(4,"exclude","Исключённые",()=>Lists(true));Link(5,"gear","Настройки",Options);
  var host=new Border{Child=FitPage(bar),BorderBrush=Surface("#37383C"),BorderThickness=new Thickness(0,0,0,1),Margin=new Thickness(0,0,0,10)};
  bar.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));var needed=bar.DesiredSize.Width+12;
  host.SizeChanged+=(_,_)=>{foreach(var label in captions)label.Visibility=host.ActualWidth<needed?Visibility.Collapsed:Visibility.Visible;};
  return host;
 }
 PracticePreset SnapshotPractice()=>new(Snapshot(),cfg.Filter,cfg.Deny,CopyClauses(cfg.SubjectFilters),cfg.Mode,cfg.Time,cfg.Number,cfg.Mix,cfg.Memory,cfg.Rest,cfg.Exclude,cfg.Favorites);
 void UsePractice(PracticePreset p){
  RestoreSources(p.Folders);cfg.Filter=p.Filter;cfg.Deny=p.Deny;cfg.SubjectFilters=CopyClauses(p.Subjects);
  cfg.Mode=p.Mode;cfg.Time=p.Time;cfg.Number=p.Number;cfg.Mix=p.Mix;cfg.Memory=p.Memory;cfg.Rest=p.Rest;cfg.Exclude=p.Exclude;cfg.Favorites=p.Favorites;
  Save();Home();
 }
 Button PracticeMenu(){
  Button menu=null;
  void Open(){
   var popup=new System.Windows.Controls.Primitives.Popup{PlacementTarget=menu,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,AllowsTransparency=true,StaysOpen=false};
   var name=Box("",178);var rows=Col();var scroll=SlimScroll(rows);scroll.MaxHeight=260;
   void Paint(){
    rows.Children.Clear();
    foreach(var (key,p) in cfg.PracticePresets.OrderBy(x=>x.Key)){
     var choose=Small("",()=>{popup.IsOpen=false;UsePractice(p);});
     choose.Content=Single(key,14);choose.Width=240;
     choose.ToolTip=p.Mode switch{0=>p.Number+" × "+p.Time+" с",1=>"Свободно",2=>p.Mix,_=>"По памяти · "+p.Memory};
     rows.Children.Add(Row(choose,Small("×",()=>{if(MessageBox.Show(this,"Удалить пресет «"+key+"»?",Title,MessageBoxButton.YesNo)==MessageBoxResult.Yes){cfg.PracticePresets.Remove(key);Save();Paint();}})));
    }
   }
   var save=Small("Сохранить",()=>{
    var k=name.Text.Trim();if(k==""){name.Focus();return;}
    try{Plan();}catch(Exception e){Info(e.Message);return;}
    if(cfg.PracticePresets.ContainsKey(k)&&MessageBox.Show(this,"Заменить «"+k+"»?",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
    Capture();cfg.PracticePresets[k]=SnapshotPractice();Save();name.Clear();Paint();
   },true);
   Paint();popup.Child=Card(T("Библиотека, фильтры и параметры занятия",14,muted),Row(name,save),scroll);popup.IsOpen=true;
  }
  menu=B("Мои пресеты  ⌄",Open);return menu;
 }
}
partial class Studio{
 TextBlock matches;
 int countEpoch;
 // Home first runs before Application.Run installs the WPF synchronization context.
 // Debounce on the owning dispatcher so the first refresh also runs on the UI thread.
 DispatcherTimer countTimer;
 int completedCountEpoch;
 void CountMatches(){
  ++countEpoch;
  if(countTimer==null){
   countTimer=new DispatcherTimer(DispatcherPriority.Background,Dispatcher){Interval=TimeSpan.FromMilliseconds(180)};
   countTimer.Tick+=RunCount;
  }
  countTimer.Stop();
  if(!managing&&run==null&&folders!=null&&matches!=null)countTimer.Start();
 }
 Button startButton;
 async void RunCount(object sender,EventArgs args){
  countTimer.Stop();
  int ticket=countEpoch;
  bool Outdated()=>ticket!=countEpoch||managing||run!=null||folders==null||matches==null;
  if(Outdated())return;
  matches.Text="Подсчёт…";

  var allowed=cfg.Favorites?new HashSet<string>(cfg.Star,CI):null;
  var blocked=new HashSet<string>(cfg.Block,CI);
  
  var seen=new HashSet<string>(CI);
  var clock=Stopwatch.StartNew();
  int n=0,done=0;var already=cfg.Exclude?new HashSet<string>(cfg.Completed.Concat(cfg.Log.Where(x=>x.Date>cfg.SkipBefore).Select(x=>x.File)),CI):new HashSet<string>(CI);
  foreach(var f in cfg.Folders.Where(f=>f.Enabled&&!offline.Contains(f.Path)).ToArray()){
   if(!cache.TryGetValue(f.Id,out var paths))continue;
   var dirs=new Dictionary<string,bool>(CI);
   foreach(var file in paths){
    if(clock.ElapsedMilliseconds>=6){
     await Dispatcher.Yield(DispatcherPriority.Background);
     if(Outdated())return;
     clock.Restart();
    }
    if(blocked.Contains(file)||allowed!=null&&!allowed.Contains(file))continue;
    var dir=Path.GetDirectoryName(file);
    if(!dirs.TryGetValue(dir,out var on))dirs[dir]=on=f.IsOn(dir);
    if(!on||!seen.Add(file))continue;
    if((cfg.Filter|cfg.Deny)==0||MatchesFilter(Effective(file),cfg.Filter,cfg.Deny,cfg.SubjectFilters)){if(already.Contains(file))done++;else n++;}
   }
  }
  completedCountEpoch=ticket;if(startButton!=null)startButton.IsEnabled=n>0||busy.Count>0;
  if(!cfg.Folders.Any(f=>f.Enabled))matches.Text="Выбери папки или перетащи фото";
  else if(busy.Count==0&&n==0)matches.Text=done>0?$"Все {done:N0} фото нарисованы · сними «Без повторов»":cfg.Favorites?"Нет подходящих избранных":"Нет совпадений · проверь папки и теги";
  else matches.Text=busy.Count>0?$"Найдено {n:N0} фото…":$"Подходит {n:N0} фото";
  if(n>0&&busy.Count==0)try{if(Plan().Total>n)matches.Text=$"Доступно {n} из {Plan().Total} без повторов";}catch{}
  if(offline.Any(x=>cfg.Folders.Any(f=>f.Enabled&&f.Path==x)))matches.Text+=" · нет связи с папкой";
 }
}
