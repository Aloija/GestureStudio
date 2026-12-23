partial class Studio{
 DispatcherTimer tick=new(){Interval=TimeSpan.FromMilliseconds(100)};
 Stopwatch watch=new();List<string> pool;Dictionary<string,Task<BitmapSource>> ahead=new();
 Image photo;Grid stage,frame;TextBlock timer,progress,message;Button pauseBtn,heart,sound;WrapPanel controls;StackPanel tools;
 BitmapSource raw;bool paused,loading,gray,fx,fy,warning;int back,angle,levels,version,filterId,gridSize;double zoom=1;string current;WindowState state;
 static string Clock(double t){var n=(long)Math.Ceiling(Math.Max(0,t));return (n>=3600?$"{n/3600}:":"")+$"{n/60%60:00}:{n%60:00}";}
 double countdownLeft;
 void Start(bool resume,string[] direct=null){
 Capture();
 try{
 var r=resume?Data.Read<Run>("run"):replayPlan??Plan();replayPlan=null;
 if(direct!=null){r.Direct=direct;if(!r.Replay&&!r.Free&&r.Plan.Count==1)r.Plan[0]=new(direct.Length,r.Plan[0].Seconds);}
 var excluded=new HashSet<string>(cfg.Block,StringComparer.OrdinalIgnoreCase);
 if(cfg.Exclude)excluded.UnionWith(cfg.Completed.Concat(cfg.Log.Where(x=>x.Date>cfg.SkipBefore).Select(x=>x.File)));
 var all=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 if(r.Direct!=null)all.UnionWith(r.Direct);else{
 foreach(var f in cfg.Folders.Where(x=>x.Enabled&&!offline.Contains(x.Path)))if(cache.TryGetValue(f.Id,out var a))all.UnionWith(f.Selected(a));
 if(resume){
 bool Allowed(string file)=>cfg.Folders.Any(f=>Folder.Within(file,f.Path)&&f.IsOn(Path.GetDirectoryName(file)));
 r.Seen.RemoveAll(file=>!Allowed(file));
 r.Interrupted.RemoveAll(frame=>!Allowed(frame.File));
 if(r.AfterBreak!=null&&!Allowed(r.AfterBreak.File))r.AfterBreak=null;
 if(r.Current!=""&&!Allowed(r.Current)){r.Current="";r.Elapsed=r.Used=r.Phase=r.Extra=r.RestoredLimit=0;}}
 if(cfg.Favorites)all.IntersectWith(cfg.Star);
 r.TagMask??=cfg.Filter;r.Deny??=cfg.Deny;r.SubjectFilters??=CopyClauses(cfg.SubjectFilters);FilterTags(all,r.TagMask.Value,r.Deny.Value,r.SubjectFilters);all.ExceptWith(excluded);}all.ExceptWith(r.Seen);
 all.ExceptWith(r.Interrupted.Select(x=>x.File));
 if(all.Count==0&&r.Current==""&&r.Interrupted.Count==0){Info("Нет подходящих файлов. Проверь папки и фильтры или дождись индексации.");return;}
 if(!resume&&File.Exists(Data.FileOf("run"))&&Ask("Заменить незавершённую сессию? Готовые рисунки останутся в дневнике.",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 pool=all.ToList();if(r.Replay)pool=r.Direct.Where(all.Contains).Reverse().ToList();else Random.Shared.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(pool));
 if(r.Queued!=null)QueueNext(r.Queued,false);
 if(!resume){cfg.Sessions[r.Id]=SnapshotPractice();Save();}run=r;folders=null;back=angle=levels=gridSize=0;gray=fx=fy=false;paused=resume;loading=false;raw=null;
 countdownLeft=resume?0:cfg.Countdown;lastBlur=cfg.BlurAmount;View();if(cfg.StartFull&&!fullscreen)Full();if(run.Current=="")Next();else ShowFile(run.Current);tick.Start();
 }catch(Exception e){Info(e.Message);}
 }
 void View(){
 var root=new DockPanel();stage=new Grid{ClipToBounds=true,Background=Brushes.Transparent};photo=new Image{Stretch=Stretch.Uniform,RenderTransformOrigin=new Point(.5,.5)};RenderOptions.SetBitmapScalingMode(photo,BitmapScalingMode.HighQuality);frame=new Grid();frame.Children.Add(photo);InitWand();stage.Children.Add(frame);MakeStrip();mesh=new Canvas{IsHitTestVisible=false};frame.Children.Add(mesh);frame.SizeChanged+=(_,_)=>DrawGrid();
 message=T("",22);message.Foreground=Brushes.White;message.Background=Ink("#CC1A1D23");message.Padding=new Thickness(16);message.HorizontalAlignment=HorizontalAlignment.Center;stage.Children.Add(message);
 timer=T("",30);timer.FontFamily=new FontFamily("Consolas");timer.HorizontalAlignment=HorizontalAlignment.Center;
progress=T("",14);progress.Foreground=Brushes.White;pauseBtn=I("pause","Пауза · Пробел",Pause);sound=I("sound","Звук",Sound);heart=I("heart","Избранное",Star);
 opacityText=T("100%",13);opacityText.Foreground=Brushes.White;opacityText.Width=46;
 opacityBar=new Slider{Minimum=0,Maximum=1,IsMoveToPointEnabled=true,Value=1,Width=95,VerticalAlignment=VerticalAlignment.Center,ToolTip="Непрозрачность 0–100% · O вернёт окно"};
 opacityBar.ValueChanged+=(_,_)=>{Alpha(opacityBar.Value);if(opacityBar.Value<.999)cfg.Overlay=opacityBar.Value;opacityText.Text=$"{opacityBar.Value:P0}";};
pin=I("pin","Поверх окон · P",Pin);Mark(pin,Topmost);
var top=new DockPanel();
var nav=Row(I("focus","Фокусировка",()=>FocusMode(true)),SoundControl(),pin,I("gear","Настройки",Options),I("full","Полный экран · F11",Full));
progress.MaxWidth=162;Put(top,Tray(new StackPanel{Orientation=Orientation.Horizontal,Children={I("exit","Выйти",Exit),progress}}),Dock.Left);Put(top,Tray(nav),Dock.Right);
top.Children.Add(Tray(FitPage(Row(heart,I("exclude","Исключить",Block),I("tag","Теги",TagCurrent),I("folder","Папка · F",FolderHere)))));
 DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
 Rail();var sidebar=leftTools=Tray(FitPage(tools));sidebar.Width=63;

var extraBtn=I("plus","Добавить время · ПКМ интервал",AddTime);extraBtn.MouseRightButtonUp+=(_,_)=>ExtraMenu(extraBtn);
 extraBtn.Visibility=run.Free?Visibility.Collapsed:Visibility.Visible;
 // A timer transition between mouse down and release must not affect the next photo.
 Button NavigationButton(string icon,string title,Action action){
  int? pressedOn=null;
  var button=I(icon,title,()=>{
   var target=pressedOn;pressedOn=null;
   if(target==null||target==version)action();
  });
  button.PreviewMouseLeftButtonDown+=(_,_)=>pressedOn=version;
  return button;
 }
 completeButton=NavigationButton("check","Готово",()=>Advance(true));
 controls=Row(NavigationButton("prev","Назад",Back),pauseBtn,NavigationButton("next","Пропустить",()=>Advance(false)),completeButton,extraBtn);
 controls.HorizontalAlignment=HorizontalAlignment.Center;
var artistic=rightTools=ArtRail();var footer=new Grid();
var stripBtn=Tray(I("film","Следующий кадр · C",ToggleStrip));stripBtn.HorizontalAlignment=HorizontalAlignment.Left;footer.Children.Add(stripBtn);
footer.Children.Add(Tray(controls));var opacity=Tray(Row(I("overlay","Наложение · O",Overlay),opacityBar,opacityText));opacity.HorizontalAlignment=HorizontalAlignment.Right;footer.Children.Add(opacity);
footer.SizeChanged+=(_,_)=>{opacityBar.Width=footer.ActualWidth<690?48:95;opacityText.Visibility=footer.ActualWidth<600?Visibility.Collapsed:Visibility.Visible;};
var infoTray=Tray(Row(priorColor,swatch,artInfo));
 infoTray.SetBinding(VisibilityProperty,new System.Windows.Data.Binding("Visibility"){Source=swatch,Mode=System.Windows.Data.BindingMode.OneWay});
 sampleTray=infoTray;infoTray.HorizontalAlignment=HorizontalAlignment.Right;
 var band=new Grid{Height=45};toneBar.HorizontalAlignment=HorizontalAlignment.Left;toneBar.Margin=new Thickness(10,0,0,0);
 band.Children.Add(toneBar);band.Children.Add(infoTray);band.Children.Add(timer);
 band.SizeChanged+=(_,_)=>{var width=Math.Max(110,(band.ActualWidth-180)/2);toneBar.LayoutTransform=new ScaleTransform(Math.Min(1,width/270),1);artInfo.MaxWidth=Math.Max(85,width-83);};
 var bar=Col(band,footer);Put(root,bar,Dock.Bottom);var canvas=new DockPanel();Put(canvas,sidebar,Dock.Left);Put(canvas,artistic,Dock.Right);canvas.Children.Add(stage);root.Children.Add(canvas);sessionLayer=new Grid{Children={root}};Page(sessionLayer);
 focusNodes=new UIElement[]{top,sidebar,artistic,footer,toneBar};focused=false;lastInput=DateTime.UtcNow;
 root.PreviewMouseMove+=(_,_)=>Wake();root.PreviewMouseDown+=(_,_)=>Wake();
 if(cfg.KeepEffects){gridSize=cfg.LastGrid;levels=cfg.LastLevels;gray=cfg.LastGray;if(cfg.LastBlur>0)SetBlur(cfg.LastBlur);}
 else cfg.Brightness=cfg.Contrast=0;
 PaintTools();
 stage.MouseWheel+=(_,e)=>{double nextZoom=Math.Clamp(zoom*(e.Delta>0?1.2:1/1.2),.15,30);offset*=nextZoom/zoom;zoom=nextZoom;Transform();};



 ApplyRails();SetBG();SoundLabel();
 if(cfg.RememberPin&&cfg.LastPin&&!Topmost)Pin();
 if(cfg.RememberOpacity)opacityBar.Value=Math.Clamp(cfg.LastAlpha,.05,1);
 if(cfg.KeepScales){showTones=cfg.LastTones;showPalette=cfg.LastPalette;DrawScale();PaintTools();}
 }
 void SetBG(){var b=(SolidColorBrush)Ink(cfg.Color);sessionLayer.Background=b;var c=b.Color;timer.Foreground=(c.R*3+c.G*6+c.B>1450?Brushes.Black:Brushes.White);}
 void Transform(){var t=new TransformGroup();t.Children.Add(new ScaleTransform(zoom*(fx?-1:1),zoom*(fy?-1:1)));t.Children.Add(new TranslateTransform(offset.X,offset.Y));DrawGrid();photo.RenderTransform=t;photo.LayoutTransform=new RotateTransform(angle);if(sketch.Lines.Count>0||sketch.Crop!=null)PaintPractice();}
 void Rotate(){offset=default;angle=(angle+90)%360;Transform();}
 void Reset(){offset=default;cfg.Brightness=cfg.Contrast=0;ClearPractice();angle=levels=0;gray=fx=fy=false;zoom=1;photo.Effect=null;gridSize=0;DrawGrid();Transform();Filter();}




 void Gray(){gray=!gray;Filter();}
 
 async void Filter(){DrawScale();int light=cfg.Brightness,contrast=cfg.Contrast;int id=++filterId;var source=raw;if(source==null)return;var g=gray;var l=levels;BitmapSource result;try{result=await Task.Run(()=>Data.Filter(source,g,l,light,contrast));}catch(Exception e){ReportError(e);return;}if(id==filterId){processed=result;if(!original){photo.Source=result;}}}
 void SoundLabel(){sound.ToolTip="Звук · "+Pretty(BindingFor("Звук"));Mark(sound,cfg.Sound);}
 void Sound(){cfg.Sound=!cfg.Sound;SoundLabel();}
 void Beep(bool force=false){
 if(!force&&!cfg.Sound)return;
 var vol=cfg.Volume;
 if(!string.IsNullOrWhiteSpace(cfg.SoundFile)&&File.Exists(cfg.SoundFile)&&!(run?.Phase==3&&!cfg.BreakSound&&!force)){
  try{var player=new MediaPlayer{Volume=vol};player.MediaEnded+=(_,_)=>player.Close();player.MediaFailed+=(_,_)=>player.Close();player.Open(new Uri(cfg.SoundFile));player.Play();return;}catch{}
 }
 double pitch=cfg.Voice switch{1=>523.25,2=>1174.66,_=>880};if(run?.Phase==3&&!force){if(!cfg.BreakSound)return;pitch*=.75;}Task.Run(()=>{try{using var ms=new MemoryStream();using var w=new BinaryWriter(ms);
 w.Write("RIFF"u8);w.Write(36+8000);w.Write("WAVEfmt "u8);w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(22050);w.Write(44100);w.Write((short)2);w.Write((short)16);w.Write("data"u8);w.Write(8000);
 for(int i=0;i<4000;i++)w.Write((short)(22000*vol*Math.Sin(2*Math.PI*pitch*i/22050)*Math.Sin(Math.PI*i/4000)));ms.Position=0;using var player=new System.Media.SoundPlayer(ms);player.PlaySync();}catch{}});
 }
 void Full(){if(fullscreen){fullscreen=false;WindowState=state;caption.Visibility=Visibility.Visible;}else{state=WindowState;fullscreen=true;caption.Visibility=Visibility.Collapsed;WindowState=WindowState.Maximized;}}
 void Star(){if(current==null)return;if(!cfg.Star.Remove(current))cfg.Star.Add(current);Mark(heart,cfg.Star.Contains(current));Save();Toast(cfg.Star.Contains(current)?"В избранном":"Убрано из избранного");}
 void Block(){if(back!=0||loading||current==null||run.Phase==3)return;if(!cfg.Block.Contains(current))cfg.Block.Add(current);var file=current;Save();Advance(false);Toast("Исключено из практики",()=>{cfg.Block.Remove(file);Save();});}
 void FolderHere(){if(current!=null)Reveal(current);}
 static void Reveal(string file){try{Process.Start("explorer.exe","/select,\""+file+"\"");}catch(Exception e){Info(e.Message);}}
 bool HasNextPhoto=>pool.Count>0||run.Interrupted.Count>0;
 void Next(){
 if(run.Interrupted.Count>0){
  var frame=run.Interrupted[^1];run.Interrupted.RemoveAt(run.Interrupted.Count-1);
  if(run.Phase==3&&frame.Phase!=3){run.AfterBreak=frame;run.Current=frame.File;}
  else run.RestoreFrame(frame);
  run.Seen.Add(run.Current);HideStrip();ShowFile(run.Current);return;
 }
 if(pool.Count==0&&run.Direct!=null){End("Все выбранные фотографии показаны",false);return;}
 if(pool.Count==0){
 var extra=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 foreach(var f in cfg.Folders.Where(x=>x.Enabled&&!offline.Contains(x.Path)))if(cache.TryGetValue(f.Id,out var a))extra.UnionWith(f.Selected(a));
 FilterTags(extra,run.TagMask??cfg.Filter,run.Deny??cfg.Deny,run.SubjectFilters??cfg.SubjectFilters);extra.ExceptWith(run.Seen);extra.ExceptWith(cfg.Block);if(cfg.Exclude)extra.ExceptWith(cfg.Completed.Concat(cfg.Log.Where(x=>x.Date>cfg.SkipBefore).Select(x=>x.File)));if(cfg.Favorites)extra.IntersectWith(cfg.Star);
 pool=extra.ToList();Random.Shared.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(pool));
 if(pool.Count==0){End(busy.Count>0?"Список ещё загружается":"Подходящие фотографии закончились",busy.Count>0);return;}}
 run.Queued=null;HideStrip();run.Current=pool[^1];pool.RemoveAt(pool.Count-1);run.Seen.Add(run.Current);ShowFile(run.Current);}
 Task<BitmapSource> Fetch(string f)=>Task.Run(()=>Data.Decode(f));
 enum PhotoAction { Back,Forward,Complete,Pause }
 readonly Queue<(PhotoAction Action,int Seen)> pendingPhotos=new();
 Button completeButton;
 void DrainPhotoActions(){
  while(run!=null&&!loading&&pendingPhotos.TryDequeue(out var action)){
   if(action.Action==PhotoAction.Back)Back();
   else if(action.Action==PhotoAction.Pause)Pause();
   else if(action.Action==PhotoAction.Forward)Advance(false);
   else if(run.Seen.Count-back<=action.Seen)Advance(true);
  }
 }
 async void ShowFile(string f,bool reviewing=false){
 // History transitions can receive more commands. Never carry a completion onto an unseen photo.
 completeButton.IsEnabled=reviewing;
 var id=++version;filterId++;watch.Reset();loading=true;current=f;raw=null;SwitchSketch();RefreshPalette();DrawGrid();photo.Source=null;message.Text="Загрузка…";message.Visibility=Visibility.Visible;timer.Text="—";Mark(heart,cfg.Star.Contains(f));
 Checkpoint();var task=ahead.Remove(f,out var pre)?pre:Fetch(f);
 foreach(var path in pool.TakeLast(2))if(!ahead.ContainsKey(path))ahead[path]=Fetch(path);
 try{
 var b=await task.WaitAsync(TimeSpan.FromSeconds(25));if(id!=version)return;
 processed=raw=b;angle=0;PaintTools();zoom=1;Transform();frame.Visibility=run.Phase==3&&back==0?Visibility.Hidden:Visibility.Visible;photo.Source=b;RefreshWand();Filter();RefreshPalette();
 await Dispatcher.Yield(DispatcherPriority.Background);if(id!=version)return;loading=false;completeButton.IsEnabled=true;warning=false;watch.Restart();Tick();
 }catch(Exception e){if(id!=version)return;loading=false;pendingPhotos.Clear();completeButton.IsEnabled=false;
 if((e is NotSupportedException or FileFormatException)&&back==0&&run.Phase!=3){await Task.Delay(60);if(id==version)Advance(false);return;}
 paused=true;timer.Text="Пауза";message.Text="Файл недоступен. Пробел — повторить, → — пропустить.\n"+f;message.Visibility=Visibility.Visible;pauseBtn.Content=Glyph(pauseBtn,"play");return;}
 if(id==version)DrainPhotoActions();
 }
 void Back(){
 if(run==null)return;
 if(loading){pendingPhotos.Enqueue((PhotoAction.Back,run.Seen.Count));return;}
 if(back>=run.Seen.Count-1)return;
 paused=true;back++;ShowFile(run.Seen[^(back+1)],true);
 }
 void Pause(){
 if(loading){pendingPhotos.Enqueue((PhotoAction.Pause,run.Seen.Count));return;}
 if(raw==null){paused=back>0;ShowFile(current);return;}
 if(back>0){
  if(!run.Skipped.Remove(current,out var skipped)){Toast("Фото уже просмотрено. Перейди вперёд для продолжения.");return;}
  // Keep the interrupted photo out of history until it becomes current again.
  run.Interrupted.Add(run.SnapshotFrame());
  run.Seen.RemoveAt(run.Seen.Count-1);
  run.Seen.RemoveAt(run.Seen.Count-back);
  run.Seen.Add(current);back=0;
  run.RestoreFrame(skipped);warning=false;
 }
 paused=!paused;watch.Restart();Tick();Checkpoint();
 }
 void FinishBreak(){
  run.Phase=0;run.Elapsed=run.Extra=0;
  if(run.AfterBreak!=null&&run.AfterBreak.File==run.Current){
   run.RestoreFrame(run.AfterBreak);run.AfterBreak=null;
  }
 }
 bool RecordCompletion(Entry entry){
 cfg.Log.Add(entry);run.Done++;Save();
 if(run.Free||run.Done<run.Total)return false;
 End("Сессия завершена");return true;
 }
 void Advance(bool completed){
 if(run==null)return;
 if(loading){
  if(!completed)pendingPhotos.Enqueue((PhotoAction.Forward,run.Seen.Count));
  else if(completeButton.IsEnabled&&pendingPhotos.LastOrDefault().Action!=PhotoAction.Complete)pendingPhotos.Enqueue((PhotoAction.Complete,run.Seen.Count));
  return;
 }
 if(back>0){
 if(completed&&raw==null)return;
 if(completed&&run.Skipped.Remove(current,out var skipped)){
 if(RecordCompletion(new(current,DateTime.Now,skipped.Seconds,run.Id,skipped.Limit)))return;
 }
 back--;ShowFile(run.Seen[^(back+1)],true);return;}
 if(run.Phase==3){FinishBreak();watch.Restart();Tick();Checkpoint();return;}
 if(completed&&raw==null)return;
 var entry=new Entry(current,DateTime.Now,run.Used,run.Id,run.Free?0:run.Memory?run.Times.Sum():run.Limit);
 if(completed){if(RecordCompletion(entry))return;}
 else if(raw!=null)run.Skipped[current]=run.SnapshotFrame();

 run.Elapsed=run.Used=run.Phase=run.Extra=run.RestoredLimit=0;
 if(completed&&run.Every>0&&run.Done%run.Every==0&&HasNextPhoto){if(cfg.SoundAtStart)Beep();run.Phase=3;}
 Next();
 }
 int checkpoint;
 void Tick(){
 if(run==null||loading||raw==null)return;
 if(cfg.AutoFocus&&!focused&&!paused&&!dragging&&DateTime.UtcNow-lastInput>TimeSpan.FromSeconds(cfg.FocusSeconds))FocusMode(true,true);var r=run;double dt=watch.Elapsed.TotalSeconds;watch.Restart();
 if(countdownLeft>0&&back==0){
   if(!paused)countdownLeft=Math.Max(0,countdownLeft-dt);
   if(countdownLeft>0){frame.Visibility=Visibility.Hidden;message.Visibility=Visibility.Visible;message.Text=paused?"Пауза":Math.Ceiling(countdownLeft).ToString();timer.Text="";return;}dt=0;
  }
  if(!paused&&back==0){if(dt>3)paused=true;else{r.Elapsed+=dt;if(r.Phase!=3)r.Used+=dt;}}
 double left=r.Limit+r.Extra-r.Elapsed;
 if((!r.Free||r.Phase==3)&&!paused&&back==0&&left<=0){
 if(!(cfg.SoundAtStart&&r.Phase!=3&&(!r.Memory||r.Phase==2)&&r.Every>0&&(r.Done+1)%r.Every==0&&HasNextPhoto&&(r.Free||r.Done+1<r.Total)))Beep();if(r.Memory&&r.Phase<2||r.Phase==3){if(r.Phase==3)FinishBreak();else{r.Phase++;r.Elapsed=r.Extra=0;}warning=false;left=r.Limit;Checkpoint();}else{Advance(true);return;}}
 if((!r.Free||r.Phase==3)&&cfg.Warn&&!warning&&left<=cfg.WarnSeconds&&r.Limit>cfg.WarnSeconds&&!paused){warning=true;Beep();}
 var phase=back>0?"Просмотр":r.Phase==3?"Перерыв":r.Memory?new[]{"Изучение","По памяти","Проверка"}[r.Phase]:"";
 progress.Text=(r.Free?"":$"{r.Done+1} / {r.Total}")+"   "+phase+(levels>0?"   "+LevelLabel(levels):"");
 timer.FontFamily=new FontFamily(paused||r.Free?"Segoe UI":"Consolas");timer.Text=paused?"Пауза":cfg.HideTimer&&r.Phase!=3?"":r.Free&&r.Phase!=3?"Готово: "+r.Done:Clock(left);string icon=paused?"play":"pause";if(pauseBtn.Tag as string!=icon){pauseBtn.Content=Glyph(pauseBtn,icon);pauseBtn.Tag=icon;pauseBtn.ToolTip=paused?"Продолжить":"Пауза";}
 bool hide=back==0&&r.Phase is 1 or 3;frame.Visibility=hide?Visibility.Hidden:Visibility.Visible;message.Text=hide?phase:"";message.Visibility=message.Text==""?Visibility.Collapsed:Visibility.Visible;
 if(++checkpoint%100==0)Checkpoint();
 }
 void Checkpoint(){if(run!=null){RememberEffects();Data.Write("run",run);}}
 enum ExitChoice { Cancel,Reset,Save,Finish }
 ExitChoice ChooseSessionExit(){
  var dialog=new StudioDialog(this,"Выход из сессии",560,180,false){SizeToContent=SizeToContent.Height};
  var choice=ExitChoice.Cancel;
  Button Option(string label,ExitChoice value)=>B(label,()=>{choice=value;dialog.Close();},value==ExitChoice.Finish);
  var cancel=Option("Отмена",ExitChoice.Cancel);cancel.IsDefault=true;
  var actions=Row(cancel,Option("Сбросить",ExitChoice.Reset),Option("Сохранить",ExitChoice.Save),Option("Завершить",ExitChoice.Finish));
  actions.HorizontalAlignment=HorizontalAlignment.Center;
  dialog.Body=Col(T("Что сделать с текущей сессией?"),actions);
  dialog.ShowDialog();return choice;
 }
 void Exit(){
  var session=run;bool wasPaused=paused;paused=true;
  try{
   var choice=ChooseSessionExit();
   if(run!=session||choice==ExitChoice.Cancel)return;
   if(choice==ExitChoice.Reset){
    if(Ask(this,"Сбросить сессию? Её записи исчезнут из дневника, а фото снова будут доступны по текущим фильтрам. Предыдущие занятия сохранятся.",Title,MessageBoxButton.YesNo,yes:"Сбросить",no:"Отмена")==MessageBoxResult.Yes&&run==session)
     ResetSession(session);
    return;
   }
   bool keep=choice==ExitChoice.Save;
   End(keep?"Сессия сохранена":"Сессия завершена",keep);
  }catch(Exception ex){Info(ex.Message);}
  finally{if(run==session){paused=wasPaused;watch.Restart();}}
 }
 void ResetSession(Run session){
  if(run==null)Capture();
  var entries=cfg.Log.Where(e=>e.Session==session.Id).ToList();
  if(entries.Count>0)Data.Write("before-session-reset",new HistoryPack(1,entries,new(),new(),new()));
  var prior=cfg.Log;
  cfg.Log=prior.Where(e=>e.Session!=session.Id).ToList();
  bool hadPreset=cfg.Sessions.Remove(session.Id,out var preset);
  try{Save();File.Delete(Data.FileOf("run"));}
  catch{
   cfg.Log=prior;if(hadPreset)cfg.Sessions[session.Id]=preset;
   Save();throw;
  }
  if(run!=null)End("Сессия сброшена");else Home();
 }
 void End(string text,bool keep=false){
 pendingPhotos.Clear();tick.Stop();photo.LayoutUpdated-=UpdatePractice;RememberEffects();drawings.Clear();version++;filterId++;if(keep)Checkpoint();else File.Delete(Data.FileOf("run"));var log=cfg.Log.Where(e=>e.Session==run.Id).ToArray();
 if(focused)FocusMode(false);if(fullscreen)Full();Topmost=false;Alpha(1);run=null;sessionLayer=null;raw=null;photo.Source=null;ahead.Clear();pool=null;Save();Home();summary.Visibility=cfg.SkipSummary?Visibility.Collapsed:Visibility.Visible;summary.Text=$"{text}   ·   Рисунков: {log.Length}   ·   Время: {Clock(log.Sum(e=>e.Seconds))}";}
void Keys(object sender,KeyEventArgs e){HandleKeys(e);}

}



