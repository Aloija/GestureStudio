partial class Studio{
 DispatcherTimer tick=new(){Interval=TimeSpan.FromMilliseconds(100)};
 Stopwatch watch=new();List<string> pool;Dictionary<string,Task<BitmapSource>> ahead=new();
 Image photo;Grid stage,frame;TextBlock timer,progress,message;Button pauseBtn,heart,sound;WrapPanel controls;StackPanel tools;
 BitmapSource raw;bool paused,loading,gray,fx,fy,warning;int back,angle,levels,version,filterId,gridSize;double zoom=1;string current;WindowState state;
 static string Clock(double t){var n=(long)Math.Ceiling(Math.Max(0,t));return (n>=3600?$"{n/3600}:":"")+$"{n/60%60:00}:{n%60:00}";}
 void Start(bool resume,string[] direct=null){
 Capture();
 try{
 var r=resume?Data.Read<Run>("run"):Plan();
 if(direct!=null){r.Direct=direct;if(!r.Free&&r.Plan.Count==1)r.Plan[0]=new(direct.Length,r.Plan[0].Seconds);}
 var excluded=new HashSet<string>(cfg.Block,StringComparer.OrdinalIgnoreCase);
 if(cfg.Exclude)excluded.UnionWith(cfg.Completed.Concat(cfg.Log.Where(x=>x.Date>cfg.SkipBefore).Select(x=>x.File)));
 var all=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 if(r.Direct!=null)all.UnionWith(r.Direct);else{
 foreach(var f in cfg.Folders.Where(x=>x.Enabled))if(cache.TryGetValue(f.Id,out var a))all.UnionWith(f.Selected(a));
 if(resume){
 bool Allowed(string file)=>cfg.Folders.Any(f=>Folder.Within(file,f.Path)&&f.IsOn(Path.GetDirectoryName(file)));
 r.Seen.RemoveAll(file=>!Allowed(file));
 if(r.Current!=""&&!Allowed(r.Current)){r.Current="";r.Elapsed=r.Used=r.Phase=r.Extra=0;}}
 if(cfg.Favorites)all.IntersectWith(cfg.Star);
 r.TagMask??=cfg.Filter;r.Deny??=cfg.Deny;r.SubjectFilters??=CopyClauses(cfg.SubjectFilters);FilterTags(all,r.TagMask.Value,r.Deny.Value,r.SubjectFilters);all.ExceptWith(excluded);}all.ExceptWith(r.Seen);
 if(all.Count==0&&r.Current==""){Info("Нет подходящих файлов. Проверь папки и фильтры или дождись индексации.");return;}
 if(!resume&&File.Exists(Data.FileOf("run"))&&MessageBox.Show("Заменить незавершённую сессию? Готовые рисунки останутся в дневнике.",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 pool=all.ToList();Random.Shared.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(pool));
 if(r.Queued!=null)QueueNext(r.Queued,false);
 run=r;folders=null;back=angle=levels=gridSize=0;gray=fx=fy=false;paused=resume;loading=false;raw=null;
 View();if(run.Current=="")Next();else ShowFile(run.Current);tick.Start();
 }catch(Exception e){Info(e.Message);}
 }
 void View(){
 var root=new DockPanel();stage=new Grid{ClipToBounds=true,Background=Brushes.Transparent};photo=new Image{Stretch=Stretch.Uniform,RenderTransformOrigin=new Point(.5,.5)};frame=new Grid();frame.Children.Add(photo);stage.Children.Add(frame);MakeStrip();mesh=new Canvas{IsHitTestVisible=false};frame.Children.Add(mesh);frame.SizeChanged+=(_,_)=>DrawGrid();
 message=T("",22);message.Background=Ink("#CC1A1D23");message.Padding=new Thickness(16);message.HorizontalAlignment=HorizontalAlignment.Center;stage.Children.Add(message);
 timer=T("",30);timer.FontFamily=new FontFamily("Consolas");timer.HorizontalAlignment=HorizontalAlignment.Center;
progress=T("",14);pauseBtn=I("pause","Пауза · Пробел",Pause);sound=I("sound","Звук",Sound);heart=I("heart","Избранное",Star);
 opacityText=T("100%",13);opacityText.Width=46;
 opacityBar=new Slider{Minimum=0,Maximum=1,IsMoveToPointEnabled=true,Value=1,Width=95,VerticalAlignment=VerticalAlignment.Center,ToolTip="Непрозрачность 0–100% · O вернёт окно"};
 opacityBar.ValueChanged+=(_,_)=>{Alpha(opacityBar.Value);if(opacityBar.Value<.999)cfg.Overlay=opacityBar.Value;opacityText.Text=$"{opacityBar.Value:P0}";};
pin=I("pin","Поверх окон · P",Pin);Mark(pin,Topmost);
var top=new Grid();var nav=Row(ToolButton("▤","Следующий кадр · C",ToggleStrip),I("full","Полный экран · F11",Full),I("exit","Выйти",Exit));var rightTray=Tray(nav);rightTray.HorizontalAlignment=HorizontalAlignment.Right;var leftTray=Tray(progress);leftTray.HorizontalAlignment=HorizontalAlignment.Left;top.Children.Add(rightTray);top.Children.Add(leftTray);
 DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
 Rail();var sidebar=Tray(FitPage(tools));sidebar.Width=63;

controls=Row(I("prev","Назад",Back),pauseBtn,I("next","Пропустить",()=>Advance(false)),I("check","Готово · Enter",()=>Advance(true)),I("plus","Добавить 30 секунд",()=>{if((!run.Free||run.Phase==3)&&back==0){run.Extra+=30;warning=false;}}));
 controls.HorizontalAlignment=HorizontalAlignment.Center;
var bottom=Row(heart,I("exclude","Исключить",Block),I("tag","Теги",TagCurrent),I("folder","Папка · F",FolderHere),sound,pin,I("gear","Настройки",Options),I("overlay","Наложение · O",Overlay),T("0%",12),opacityBar,opacityText);bottom.HorizontalAlignment=HorizontalAlignment.Center;
 var bar=Col(timer,Tray(controls),Tray(bottom));DockPanel.SetDock(bar,Dock.Bottom);root.Children.Add(bar);var canvas=new DockPanel();DockPanel.SetDock(sidebar,Dock.Right);canvas.Children.Add(sidebar);canvas.Children.Add(new Border{Width=71});canvas.Children.Add(stage);root.Children.Add(canvas);Page(root);
 stage.MouseWheel+=(_,e)=>{zoom=Math.Clamp(zoom*(e.Delta>0?1.2:1/1.2),.15,10);Transform();};



 SetBG();SoundLabel();
 }
 void SetBG(){var b=(SolidColorBrush)Ink(cfg.Color);((DockPanel)shell.Children[1]).Background=b;var c=b.Color;timer.Foreground=(c.R*3+c.G*6+c.B>1450?Brushes.Black:Brushes.White);}
 void Transform(){var t=new TransformGroup();t.Children.Add(new ScaleTransform(zoom*(fx?-1:1),zoom*(fy?-1:1)));DrawGrid();photo.RenderTransform=t;photo.LayoutTransform=new RotateTransform(angle);}
 void Rotate(){angle=(angle+90)%360;Transform();}
 void Reset(){angle=levels=0;gray=fx=fy=false;zoom=1;photo.Effect=null;gridSize=0;DrawGrid();Transform();Filter();}




 void Gray(){gray=!gray;Filter();}
 async void Filter(){int id=++filterId;var source=raw;if(source==null)return;var g=gray;var l=levels;var result=await Task.Run(()=>Data.Filter(source,g,l));if(id==filterId)photo.Source=result;}
 void SoundLabel(){sound.ToolTip="Звук · M";Mark(sound,cfg.Sound);}
 void Sound(){cfg.Sound=!cfg.Sound;SoundLabel();}
 void Beep(bool force=false){
 if(!force&&!cfg.Sound)return;
 var vol=cfg.Volume;Task.Run(()=>{try{using var ms=new MemoryStream();using var w=new BinaryWriter(ms);
 w.Write("RIFF"u8);w.Write(36+8000);w.Write("WAVEfmt "u8);w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(22050);w.Write(44100);w.Write((short)2);w.Write((short)16);w.Write("data"u8);w.Write(8000);
 for(int i=0;i<4000;i++)w.Write((short)(22000*vol*Math.Sin(2*Math.PI*880*i/22050)*Math.Sin(Math.PI*i/4000)));ms.Position=0;using var player=new System.Media.SoundPlayer(ms);player.PlaySync();}catch{}});
 }
 void Full(){if(fullscreen){fullscreen=false;WindowState=state;caption.Visibility=Visibility.Visible;}else{state=WindowState;fullscreen=true;caption.Visibility=Visibility.Collapsed;WindowState=WindowState.Maximized;}}
 void Star(){if(current==null)return;if(!cfg.Star.Remove(current))cfg.Star.Add(current);Mark(heart,cfg.Star.Contains(current));Save();}
 void Block(){if(back!=0||loading||current==null||run.Phase==3)return;if(!cfg.Block.Contains(current))cfg.Block.Add(current);Save();Advance(false);}
 void FolderHere(){if(current!=null)Reveal(current);}
 static void Reveal(string file){try{Process.Start("explorer.exe","/select,\""+file+"\"");}catch(Exception e){Info(e.Message);}}
 void Next(){
 if(pool.Count==0&&run.Direct!=null){End("Все выбранные фотографии показаны",false);return;}
 if(pool.Count==0){
 var extra=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 foreach(var f in cfg.Folders.Where(x=>x.Enabled))if(cache.TryGetValue(f.Id,out var a))extra.UnionWith(f.Selected(a));
 FilterTags(extra,run.TagMask??cfg.Filter,run.Deny??cfg.Deny,run.SubjectFilters??cfg.SubjectFilters);extra.ExceptWith(run.Seen);extra.ExceptWith(cfg.Block);if(cfg.Exclude)extra.ExceptWith(cfg.Completed.Concat(cfg.Log.Where(x=>x.Date>cfg.SkipBefore).Select(x=>x.File)));if(cfg.Favorites)extra.IntersectWith(cfg.Star);
 pool=extra.ToList();Random.Shared.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(pool));
 if(pool.Count==0){End(busy.Count>0?"Список ещё загружается":"Подходящие фотографии закончились",busy.Count>0);return;}}
 run.Queued=null;HideStrip();run.Current=pool[^1];pool.RemoveAt(pool.Count-1);run.Seen.Add(run.Current);ShowFile(run.Current);}
 Task<BitmapSource> Fetch(string f)=>Task.Run(()=>Data.Decode(f));
 async void ShowFile(string f){
 var id=++version;filterId++;watch.Reset();loading=true;current=f;raw=null;DrawGrid();photo.Source=null;message.Text="Загрузка…";message.Visibility=Visibility.Visible;timer.Text="—";Mark(heart,cfg.Star.Contains(f));
 Checkpoint();var task=ahead.Remove(f,out var pre)?pre:Fetch(f);
 foreach(var path in pool.TakeLast(2))if(!ahead.ContainsKey(path))ahead[path]=Fetch(path);
 try{
 var b=await task.WaitAsync(TimeSpan.FromSeconds(25));if(id!=version)return;
 raw=b;angle=0;PaintTools();zoom=1;Transform();frame.Visibility=run.Phase==3&&back==0?Visibility.Hidden:Visibility.Visible;photo.Source=b;Filter();
 await Dispatcher.Yield(DispatcherPriority.Background);if(id!=version)return;loading=false;warning=false;watch.Restart();Tick();
 }catch(Exception e){if(id!=version)return;loading=false;
 if((e is NotSupportedException or FileFormatException)&&back==0&&run.Phase!=3){await Task.Delay(60);if(id==version)Advance(false);return;}
 paused=true;timer.Text="Пауза";message.Text="Файл недоступен. Пробел — повторить, → — пропустить.\n"+f;message.Visibility=Visibility.Visible;pauseBtn.Content=Glyph(pauseBtn,"play");}
 }
 void Back(){if(loading||back>=run.Seen.Count-1)return;paused=true;back++;ShowFile(run.Seen[^(back+1)]);}
 void Pause(){if(loading)return;if(raw==null){paused=false;ShowFile(current);return;}if(back!=0){back=0;ShowFile(run.Current);return;}paused=!paused;watch.Restart();Tick();Checkpoint();}
 void Advance(bool completed){
 if(loading||run==null)return;if(back>0){back--;ShowFile(run.Seen[^(back+1)]);return;}
 if(run.Phase==3){run.Phase=0;run.Elapsed=run.Extra=0;paused=false;watch.Restart();Tick();return;}
 if(completed&&raw==null)return;
 if(completed){cfg.Log.Add(new(current,DateTime.Now,run.Used,run.Id,run.Free?0:run.Memory?run.Times.Sum():run.Limit));run.Done++;Save();}
 if(!run.Free&&run.Done>=run.Total){End("Сессия завершена");return;}
 run.Elapsed=run.Used=run.Phase=run.Extra=0;paused=false;
 if(completed&&run.Every>0&&run.Done%run.Every==0&&pool.Count>0)run.Phase=3;
 Next();
 }
 int checkpoint;
 void Tick(){
 if(run==null||loading||raw==null)return;
 var r=run;double dt=watch.Elapsed.TotalSeconds;watch.Restart();
 if(!paused&&back==0){if(dt>3)paused=true;else{r.Elapsed+=dt;if(r.Phase!=3)r.Used+=dt;}}
 double left=r.Limit+r.Extra-r.Elapsed;
 if((!r.Free||r.Phase==3)&&!paused&&back==0&&left<=0){
 Beep();if(r.Memory&&r.Phase<2||r.Phase==3){r.Phase=r.Phase==3?0:r.Phase+1;r.Elapsed=r.Extra=0;warning=false;left=r.Limit;Checkpoint();}else{Advance(true);return;}}
 if((!r.Free||r.Phase==3)&&cfg.Warn&&!warning&&left<=5&&r.Limit>5&&!paused){warning=true;Beep();}
 var phase=back>0?"Просмотр":r.Phase==3?"Перерыв":r.Memory?new[]{"Изучение","По памяти","Проверка"}[r.Phase]:"";
 progress.Text=(r.Free?$"Готово  {r.Done}":$"{r.Done+1} / {r.Total}")+"   "+phase+(levels>0?$"   Тонов: {levels}":"");
 timer.FontFamily=new FontFamily(paused||r.Free?"Segoe UI":"Consolas");timer.Text=paused?"Пауза":r.Free&&r.Phase!=3?"Готово: "+r.Done:Clock(left);string icon=paused?"play":"pause";if(pauseBtn.Tag as string!=icon){pauseBtn.Content=Glyph(pauseBtn,icon);pauseBtn.Tag=icon;pauseBtn.ToolTip=paused?"Продолжить":"Пауза";}
 bool hide=back==0&&r.Phase is 1 or 3;frame.Visibility=hide?Visibility.Hidden:Visibility.Visible;message.Text=hide?phase:"";message.Visibility=message.Text==""?Visibility.Collapsed:Visibility.Visible;
 if(++checkpoint%100==0)Checkpoint();
 }
 void Checkpoint(){if(run!=null)Data.Write("run",run);}
 void Exit(){bool was=paused;paused=true;var a=MessageBox.Show("Завершить занятие?\nДа — завершить. Нет — сохранить для продолжения.",Title,MessageBoxButton.YesNoCancel);if(a==MessageBoxResult.Cancel){paused=was;watch.Restart();return;}End(a==MessageBoxResult.Yes?"Сессия завершена":"Сессия сохранена",a==MessageBoxResult.No);}
 void End(string text,bool keep=false){
 tick.Stop();version++;filterId++;if(keep)Checkpoint();else File.Delete(Data.FileOf("run"));var log=cfg.Log.Where(e=>e.Session==run.Id).ToArray();
 if(fullscreen)Full();Topmost=false;Alpha(1);run=null;raw=null;photo.Source=null;ahead.Clear();pool=null;Save();Home();summary.Visibility=Visibility.Visible;summary.Text=$"{text}   ·   Рисунков: {log.Length}   ·   Время: {Clock(log.Sum(e=>e.Seconds))}";}
 void Keys(object sender,KeyEventArgs e){if(exitOptions!=null){if(e.Key==Key.Escape){e.Handled=true;exitOptions();}return;}if(managing){LibraryKeys(e);return;}if(run==null)return;e.Handled=true;switch(e.Key){
 case Key.C:ToggleStrip();break;case Key.T:TagCurrent();break;case Key.O:Overlay();break;case Key.P:Pin();break;case Key.Space:Pause();break;case Key.Enter:Advance(true);break;case Key.Right:Advance(false);break;case Key.Left:Back();break;case Key.B:Gray();break;case Key.H:fx=!fx;Transform();break;case Key.R:Rotate();break;case Key.M:Sound();break;case Key.F:FolderHere();break;case Key.F11:Full();break;case Key.Escape:if(fullscreen)Full();else Exit();break;default:e.Handled=false;break;}PaintTools();}
}



