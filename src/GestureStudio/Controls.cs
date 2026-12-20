partial class Studio{
 static void FormatDuration(TextBox field){
  void Normalize(){try{int n=Duration(field.Text);field.Text=$"{n/60:00}:{n%60:00}";}catch(FormatException){}catch(OverflowException){}}
  Normalize();field.LostKeyboardFocus+=(_,_)=>Normalize();
 }
 static int Duration(string s){var a=s.Split(':');if(a.Length==1)return N(s);if(a.Length==2&&int.TryParse(a[0],out int m)&&m>=0&&m<=1666&&int.TryParse(a[1],out int sec)&&sec>=0&&sec<60)return N((m*60+sec).ToString());throw new FormatException("Введи секунды или минуты:секунды, например 3:20.");}
 StackPanel Choice(string title,TextBox input,string numbers,string labels,bool time){
 var opts=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Margin=new Thickness(4)};var buttons=new List<Button>();var values=numbers.Split();int i=0;
 var field=new Grid();var custom=B("Своё",()=>{input.Visibility=Visibility.Visible;input.Focus();input.SelectAll();});
 foreach(var name in labels.Split('|')){var key=values[i++];var b=B(name,()=>{input.Text=key;input.Visibility=Visibility.Collapsed;});b.Padding=new Thickness(1,9,1,9);b.Margin=new Thickness(1);b.FontSize=14;buttons.Add(b);opts.Children.Add(b);}
 input.Width=double.NaN;input.Margin=new Thickness(1);input.TextAlignment=TextAlignment.Center;input.VerticalContentAlignment=VerticalAlignment.Center;input.Padding=new Thickness(2);field.Children.Add(custom);field.Children.Add(input);custom.Margin=new Thickness(1);custom.Padding=pad;input.Visibility=values.Contains(input.Text)?Visibility.Collapsed:Visibility.Visible;input.ToolTip=time?"Секунды или минуты:секунды":"Количество рисунков";input.GotKeyboardFocus+=(_,_)=>input.SelectAll();opts.Children.Add(field);
 void Paint(){int j=0;foreach(var b in buttons){bool active=input.Text==values[j++];b.Background=active?accent:Surface("#303136");b.Foreground=active?contrast:Surface("#EEEEEE");}Mark(custom,!values.Contains(input.Text));if(values.Contains(input.Text))custom.Background=Surface("#303136");}
 if(time)input.LostKeyboardFocus+=(_,_)=>{try{int n=Duration(input.Text);if(!values.Contains(input.Text))input.Text=$"{n/60:00}:{n%60:00}";}catch{}};input.TextChanged+=(_,_)=>Paint();Paint();var head=T(title,14,muted);var group=Col(head,opts);group.Margin=new Thickness(0,9,0,9);return group;
 }
 void ClearJournal(){
 cfg.Completed=cfg.Completed.Concat(cfg.Log.Where(x=>x.Date>cfg.SkipBefore).Select(x=>x.File)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();cfg.Log.Clear();cfg.Sessions.Clear();Save();}
 Action exitOptions;void Options(){
 bool resume=run!=null&&!paused;if(run!=null){paused=true;Tick();}else Capture();
 var w=this;var prior=shell;var oldCaption=caption;
 var vol=new Slider{Minimum=0,Maximum=1,Value=cfg.Volume,Width=145,VerticalAlignment=VerticalAlignment.Center};vol.ValueChanged+=(_,_)=>cfg.Volume=vol.Value;
 var clear=B("Очистить дневник…",()=>{if(Ask(w,"Удалить все записи и статистику? Список уже нарисованных, избранное и фото сохранятся. Для копии сначала сделай экспорт.",Title,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes){ClearJournal();Ask(w,"Дневник очищен.");}});
 var reset=B("Сбросить список нарисованных…",()=>{if(Ask(w,"Разрешить повтор всех нарисованных фото? Дневник сохранится.",Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){cfg.Completed.Clear();cfg.SkipBefore=DateTime.Now;Save();}});

var general=Appearance();
 var audio=Col(Row(C("Звук",cfg.Sound,v=>{cfg.Sound=v;if(run!=null)SoundLabel();}),vol,B("Проверить",()=>Beep(true))),Row(C("Предупреждать заранее",cfg.Warn,v=>cfg.Warn=v),ChoiceSeconds(cfg.WarnSeconds,1,30,n=>cfg.WarnSeconds=n)),C("Звук начала перерыва",cfg.SoundAtStart,v=>cfg.SoundAtStart=v),C("Звук окончания перерыва",cfg.BreakSound,v=>cfg.BreakSound=v),Row(T("Сигнал"),Choose(new[]{"Обычный","Низкий","Высокий"},cfg.Voice,n=>cfg.Voice=n)));


var fileLabel=Single(Path.GetFileName(cfg.SoundFile),13,muted);
 audio.Children.Add(Row(Small("Свой звук…",()=>{var d=new Microsoft.Win32.OpenFileDialog{Filter="Аудио|*.wav;*.mp3;*.wma"};if(d.ShowDialog()==true){cfg.SoundFile=d.FileName;fileLabel.Text=Path.GetFileName(cfg.SoundFile);}}),fileLabel,Small("Встроенный",()=>cfg.SoundFile=fileLabel.Text="")));
 var diary= Card(T("Дневник и история",17,mint),clear,reset);
 var files=Col(Card(T("Разметка",17,mint),Row(B("Экспорт тегов",ExportTags),B("Импорт тегов",ImportTags)),Row(B("Восстановить привязки",RecoverAll),B("Отпечатки всех фото…",RememberAll)),T("Перенос на другой компьютер и восстановление после перемещения фото.",12,muted)),Card(T("История практики",17,mint),Row(B("Экспорт истории",()=>Transfer(false)),B("Импорт истории",()=>Transfer(true))),B("Полная копия ZIP",Export)));





SettingsPage(general,audio,diary,files,prior,oldCaption,resume);
 }
 Slider opacityBar;Button pin;TextBlock opacityText;
 bool fullscreen;
 void Chrome(){
 WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
 System.Windows.Shell.WindowChrome.SetWindowChrome(this,new System.Windows.Shell.WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false});
 }
 void Maximize()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
 DockPanel shell;Border caption;
 void Page(UIElement page,FrameworkElement navigation=null){
 shell=new DockPanel{Background=Surface(dark),LastChildFill=true};
 shell.PreviewMouseDown+=DismissTagsOutside;
 var actions=Row(ToolButton("−","Свернуть",()=>WindowState=WindowState.Minimized),ToolButton("□","Развернуть",Maximize),ToolButton("×","Закрыть",Close));
 var line=new DockPanel();DockPanel.SetDock(actions,Dock.Right);line.Children.Add(actions);line.Children.Add(new Image{Source=Icon,Width=22,Height=22,Margin=new Thickness(9,0,2,0)});var name=T("Gesture Studio",14,mint);line.Children.Add(name);
 if(navigation!=null){
  name.Visibility=Visibility.Collapsed;
  line.SizeChanged+=(_,e)=>name.Visibility=e.NewSize.Width>=955?Visibility.Visible:Visibility.Collapsed;
  line.Children.Add(navigation);
 }
 caption=new Border{Child=line,Background=Surface("#232426"),Padding=new Thickness(4,3,5,0),Visibility=fullscreen?Visibility.Collapsed:Visibility.Visible};
 if(navigation!=null)caption.Margin=new Thickness(0,0,0,5);
 caption.MouseLeftButtonDown+=(_,e)=>{if(e.Handled||e.LeftButton!=MouseButtonState.Pressed)return;if(e.ClickCount==2)Maximize();else DragMove();};
 DockPanel.SetDock(caption,Dock.Top);shell.Children.Add(caption);shell.Children.Add(page);Content=shell;ScaleInterface();
 }
 void Alpha(double value){shell.Opacity=value;}
 void Overlay(){opacityBar.Value=opacityBar.Value<.999?1:Math.Clamp(cfg.Overlay,0,1);}
 void Pin(){Topmost=!Topmost;Mark(pin,Topmost);}
 static void Mark(Button b,bool on){b.Background=on?accent:Brushes.Transparent;b.Foreground=on?contrast:b.Uid!=""?Brushes.White:Surface("#EEEEEE");}
 Button ToolButton(string glyph,string tip,Action action){var b=B(glyph,action);b.ToolTip=tip;if(run!=null)b.Foreground=Brushes.White;b.Padding=new Thickness(5);b.Margin=new Thickness(2);b.Width=36;b.Height=35;b.FontSize=19;b.FontFamily=new FontFamily("Segoe UI Symbol");b.Focusable=false;return b;}
 List<(Button b,Func<bool> active)> marks=new();
 void PaintTools(){foreach(var m in marks)Mark(m.b,m.active());}
}



