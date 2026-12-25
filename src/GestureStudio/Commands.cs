partial class Studio{
 UIElement[] focusNodes;
 BitmapSource processed;
 System.Windows.Media.Effects.Effect heldBlur;
 bool focused,automatic;
 FrameworkElement sampleTray;
 DateTime lastInput;
 void Wake(){lastInput=DateTime.UtcNow;if(automatic&&focused)FocusMode(false);}
 Point? focusPress;
 void FocusDown(object sender,MouseButtonEventArgs e){
  if(!focused||sessionLayer?.Children.Count!=1||e.ChangedButton!=MouseButton.Left)return;
  e.Handled=true;
  if(CaptureMouse())focusPress=e.GetPosition(this);
  else FocusMode(false);
 }
 static bool FocusDrag(Point from,Point to)=>
  Math.Abs(to.X-from.X)>=SystemParameters.MinimumHorizontalDragDistance||
  Math.Abs(to.Y-from.Y)>=SystemParameters.MinimumVerticalDragDistance;
 void FocusMove(object sender,MouseEventArgs e){
  if(focusPress is not Point start)return;
  e.Handled=true;
  if(e.LeftButton!=MouseButtonState.Pressed){EndFocusPress();return;}
  if(!FocusDrag(start,e.GetPosition(this)))return;
  EndFocusPress();
  automatic=false;
  if(!fullscreen&&WindowState==WindowState.Normal&&Mouse.LeftButton==MouseButtonState.Pressed)DragMove();
 }
 void EndFocusPress(){
  focusPress=null;if(IsMouseCaptured)ReleaseMouseCapture();
 }
 void FocusUp(object sender,MouseButtonEventArgs e){
  if(focusPress==null||e.ChangedButton!=MouseButton.Left)return;
  e.Handled=true;EndFocusPress();FocusMode(false);
 }
 void FocusMode(bool on,bool auto=false){
  PreviewMouseDown-=FocusDown;PreviewMouseMove-=FocusMove;PreviewMouseUp-=FocusUp;
  if(focusPress!=null)EndFocusPress();
  if(on){PreviewMouseDown+=FocusDown;PreviewMouseMove+=FocusMove;PreviewMouseUp+=FocusUp;}
  if(sampleTray!=null){sampleTray.Opacity=on?0:1;sampleTray.IsHitTestVisible=!on;}focused=on;automatic=auto;lastInput=DateTime.UtcNow;
  foreach(var node in focusNodes)if(node!=toneBar)node.Visibility=on?Visibility.Hidden:Visibility.Visible;
  if(on){HideStrip();toneBar.IsHitTestVisible=false;toneBar.Opacity=0;}else {toneBar.IsHitTestVisible=true;toneBar.Opacity=1;}
  caption.Visibility=fullscreen?Visibility.Collapsed:on?Visibility.Hidden:Visibility.Visible;
  timer.Visibility=on&&!cfg.KeepTimer?Visibility.Hidden:Visibility.Visible;
 }
 void ShowOriginal(bool show){
  if(original==show||run==null)return;original=show;
  if(show){heldBlur=photo.Effect;photo.Effect=null;}else photo.Effect=heldBlur;
  guides.Visibility=mesh.Visibility=show?Visibility.Hidden:Visibility.Visible;
  wandLayer.Visibility=show?Visibility.Hidden:Visibility.Visible;photo.Source=show?raw:processed??raw;if(!show)PaintPractice();
 }
 void RememberEffects(){cfg.LastAlpha=opacityBar.Value;cfg.LastPin=Topmost;cfg.LastPalette=showPalette;cfg.LastTones=showTones;if(!cfg.KeepEffects)return;cfg.LastGrid=gridSize;cfg.LastLevels=levels;cfg.LastGray=gray;cfg.LastBlur=((original?heldBlur:photo.Effect) as System.Windows.Media.Effects.BlurEffect)?.Radius??0;}
 void AddTime(){if(!loading&&(!run.Free||run.Phase==3)&&back==0){run.Extra+=cfg.ExtraTime;warning=false;Tick();Checkpoint();}}
 void ExtraMenu(Button b){
  MenuAt(b,new[]{5,10,15,30,45,60,120,300}.Select(n=>((n==cfg.ExtraTime?"✓  ":"")+Clock(n),(Action)(()=>{cfg.ExtraTime=n;Save();}))).Append(("Своё…",()=>{var w=Dialog("Добавочное время",420,220);var box=Box(Clock(cfg.ExtraTime));w.Body=Card(T("Секунды или мин:сек"),box,B("Готово",()=>{try{cfg.ExtraTime=Duration(box.Text);Save();w.Close();}catch(Exception ex){Info(ex.Message);}},true));w.ShowDialog();})).ToArray());
 }
 Slider Adjust(int value,int min,int max,Action<int> change){
  var s=new Slider{Minimum=min,Maximum=max,Value=value,Width=172,IsSnapToTickEnabled=true,TickFrequency=1,Margin=pad};
  s.ValueChanged+=(_,_)=>change((int)s.Value);s.MouseDoubleClick+=(_,_)=>s.Value=value;return s;
 }
 void Effects(){
  var popup=new System.Windows.Controls.Primitives.Popup{StaysOpen=false,AllowsTransparency=true,PlacementTarget=tools,Placement=System.Windows.Controls.Primitives.PlacementMode.Right};
  var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(90)};delay.Tick+=(_,_)=>{delay.Stop();if(run!=null)Filter();};
  void Update(){delay.Stop();delay.Start();}
  var a=Adjust(cfg.Brightness,-100,100,v=>{cfg.Brightness=v;Update();});var b=Adjust(cfg.Contrast,-100,100,v=>{cfg.Contrast=v;Update();});
  popup.Child=Card(T("Яркость"),a,T("Контраст"),b,Small("Сбросить",()=>a.Value=b.Value=0));popup.IsOpen=true;
 }
 static readonly (string label,string key)[] defaults={
 ("Пауза","Space"),("Готово","Enter"),("Пропустить","Right"),("Назад","Left"),("Добавить время","OemPlus"),("Фокусировка","Tab"),("Оригинал · удерживать","Oem5"),("Чёрно-белый","B"),("Зеркало","H"),("Повернуть","R"),("Звук","M"),("Теги","T"),("Расположение","F"),("Наложение","O"),("Поверх окон","P"),("Карусель","C"),("Полный экран","F11"),("Линейка","L"),("Видоискатель","V"),("Пипетка","I"),("Шкала тонов","Y"),("Палитра","K"),("Сетка","G"),("Постеризация","J"),("Размытие","U"),("Избранное","Ctrl+D"),("Сброс","Ctrl+R"),("Запуск практики","Enter"),("Папки · выбрать всё","Ctrl+A"),("Папки · теги","T"),("Папки · просмотр","Space"),("Папки · рисовать","Ctrl+P")};
 string BindingFor(string label)=>cfg.Keys.GetValueOrDefault(label,defaults.First(x=>x.label==label).key);
 static int Scope(string name)=>name.StartsWith("Папки ·")?2:name=="Запуск практики"?1:0;
 static string Combo(KeyEventArgs e){
  var key=e.Key==Key.System?e.SystemKey:e.Key;var m=Keyboard.Modifiers;
  return (m.HasFlag(ModifierKeys.Control)?"Ctrl+":"")+(m.HasFlag(ModifierKeys.Alt)?"Alt+":"")+(m.HasFlag(ModifierKeys.Shift)?"Shift+":"")+(key==Key.Enter?"Enter":key==Key.Oem5?"Oem5":key==Key.OemPlus?"OemPlus":key.ToString());
 }
 static string Pretty(string key)=>key.Replace("OemPlus","+").Replace("Oem5","\\").Replace("Space","Пробел");
 string recording;
 Button keyButton;
 StackPanel keyRows;
 void PaintKeys(){
  recording=null;keyRows.Children.Clear();
  foreach(var x in defaults){
   Button b=null;b=Small(Pretty(BindingFor(x.label)),()=>{if(recording!=null)keyButton.Content=Pretty(BindingFor(recording));keyButton=b;recording=x.label;b.Content="Нажми клавиши";b.Focus();});b.Width=160;
   var d=new DockPanel();Put(d,b,Dock.Right);d.Children.Add(T(x.label,14));keyRows.Children.Add(d);
  }
  keyRows.Children.Add(Small("Вернуть стандартные сочетания",()=>{cfg.Keys.Clear();PaintKeys();}));
 }
 void ReleaseKey(object sender,KeyEventArgs e){if(original&&(e.Key==heldKey||e.SystemKey==heldKey))ShowOriginal(false);}
 Key heldKey;
 void HandleKeys(KeyEventArgs e){
  if(photoPopup?.IsOpen==true){if(e.Key==Key.Escape)photoPopup.IsOpen=false;e.Handled=true;return;}
  if(closeDraft!=null){if(e.Key==Key.Escape){e.Handled=true;closeDraft();}return;}
  if(exitOptions!=null){
   if(recording!=null){
    e.Handled=true;
    if(e.Key==Key.Escape){PaintKeys();return;}
    if(e.Key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin||e.SystemKey is Key.LeftAlt or Key.RightAlt)return;
    var chord=Combo(e);var clash=defaults.FirstOrDefault(x=>Scope(x.label)==Scope(recording)&&x.label!=recording&&BindingFor(x.label)==chord);
    if(clash.label!=null||chord is "Delete" or "Ctrl+Z" or "Ctrl+Y" or "Alt+F4" or "Add"||e.Key>=Key.D1&&e.Key<=Key.D9&&Keyboard.Modifiers==ModifierKeys.None){Info("Занято · "+(clash.label??"Системная команда"));return;}
    cfg.Keys[recording]=chord;PaintKeys();Save();return;
   }
   if(e.Key==Key.Escape){e.Handled=true;exitOptions();}return;
  }
  if(managing){
   if(Keyboard.FocusedElement is not TextBox){
    var commandKey=Combo(e);
    if(commandKey==BindingFor("Папки · выбрать всё")){AllPhotos();e.Handled=true;return;}
    if(commandKey==BindingFor("Папки · теги")){Batch();e.Handled=true;return;}
    if(commandKey==BindingFor("Папки · просмотр")&&anchor>=0&&anchor<results.Count){PreviewPhoto(anchor);e.Handled=true;return;}
    if(commandKey==BindingFor("Папки · рисовать")){StartFiles(selection);e.Handled=true;return;}
   }
   LibraryKeys(e);return;
  }
  if(run==null){if(folders!=null&&(Combo(e)==BindingFor("Запуск практики"))&&Keyboard.FocusedElement is not Button&&e.OriginalSource is DependencyObject o&&PresentationSource.FromDependencyObject(o)==PresentationSource.FromVisual(this)){e.Handled=true;Start(false);}return;}
  Wake();e.Handled=true;
  if(e.Key==Key.Escape){
   if(original)ShowOriginal(false);else if(stripBox.Visibility==Visibility.Visible)HideStrip();else if(focused)FocusMode(false);else if(artMode!="")SetArt(artMode);else if(showPalette)TogglePalette();else if(showTones)ToggleTones();else if(fullscreen)Full();else Exit();return;
  }
  if(e.IsRepeat||original)return;
  var key=Combo(e);
  if(key is "Ctrl+Z" or "Ctrl+Y"){if(artMode=="wand"||artMode==""&&wandVisible&&(sketch.Seeds.Count>0||sketch.Removed!=null||sketch.Future.Count>0))WandHistory(key=="Ctrl+Y");else UndoDrawing(key=="Ctrl+Y");return;}
  if(key=="Delete"){if(artMode=="wand"||artMode==""&&wandVisible&&sketch.Seeds.Count>0)DeleteSelection();else DeleteLine();return;}
  var command=key=="Add"?"Добавить время":defaults.FirstOrDefault(x=>Scope(x.label)==0&&BindingFor(x.label)==key).label;
  switch(command){
   case "Пауза":Pause();break;case "Готово":Advance(true);break;case "Пропустить":Advance(false);break;case "Назад":Back();break;case "Добавить время":AddTime();break;
   case "Фокусировка":FocusMode(!focused);break;case "Оригинал · удерживать":heldKey=e.Key==Key.System?e.SystemKey:e.Key;ShowOriginal(true);break;
   case "Чёрно-белый":Gray();break;case "Зеркало":fx=!fx;Transform();break;case "Повернуть":Rotate();break;case "Звук":Sound();break;case "Теги":TagCurrent();break;
   case "Расположение":FolderHere();break;case "Наложение":Overlay();break;case "Поверх окон":Pin();break;case "Карусель":ToggleStrip();break;case "Полный экран":Full();break;
   case "Линейка":SetArt("ruler");break;case "Видоискатель":SetArt("finder");break;case "Пипетка":SetArt("drop");break;case "Палитра":TogglePalette();break;case "Шкала тонов":ToggleTones();break;
   case "Сетка":ToggleImageTool(true);break;case "Постеризация":ToggleImageTool(false);break;case "Размытие":SetBlur(photo.Effect==null?lastBlur:0);break;case "Избранное":Star();break;case "Сброс":Reset();break;
   default:e.Handled=false;return;
  }
  PaintTools();
 }
}


