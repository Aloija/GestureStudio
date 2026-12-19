partial class Studio{
 static int Duration(string s){var a=s.Split(':');if(a.Length==1)return N(s);if(a.Length==2&&int.TryParse(a[0],out int m)&&m>=0&&m<=1666&&int.TryParse(a[1],out int sec)&&sec>=0&&sec<60)return N((m*60+sec).ToString());throw new FormatException("Введи секунды или минуты:секунды, например 3:20.");}
 StackPanel Choice(string title,TextBox input,string numbers,string labels,bool time){
 var opts=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Margin=new Thickness(4)};var buttons=new List<Button>();var values=numbers.Split();int i=0;
 foreach(var name in labels.Split('|')){var key=values[i++];var b=B(name,()=>{input.Text=key;input.Parent.SetValue(VisibilityProperty,Visibility.Collapsed);});b.Padding=new Thickness(1,9,1,9);b.Margin=new Thickness(1);b.FontSize=14;buttons.Add(b);opts.Children.Add(b);}
 var field=Row(T(time?"Секунды или м:с":"Рисунков",14),input);var custom=B("Своё",()=>{field.Visibility=Visibility.Visible;input.Focus();input.SelectAll();});custom.Margin=new Thickness(1);custom.Padding=pad;field.Visibility=values.Contains(input.Text)?Visibility.Collapsed:Visibility.Visible;input.ToolTip=time?"Секунды или минуты:секунды":"Количество рисунков";input.GotKeyboardFocus+=(_,_)=>input.SelectAll();opts.Children.Add(custom);
 void Paint(){int j=0;foreach(var b in buttons){bool active=input.Text==values[j++];b.Background=active?accent:Ink("#444649");b.Foreground=active?contrast:Ink("#EEEEEE");}Mark(custom,!values.Contains(input.Text));if(values.Contains(input.Text))custom.Background=Ink("#444649");}
 input.TextChanged+=(_,_)=>Paint();Paint();var head=T(title,16);head.FontWeight=FontWeights.SemiBold;var group=Col(head,opts,field);group.Margin=new Thickness(0,9,0,9);return group;
 }
 void ClearJournal(){
 cfg.Completed=cfg.Completed.Concat(cfg.Log.Where(x=>x.Date>cfg.SkipBefore).Select(x=>x.File)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();cfg.Log.Clear();Save();}
 Action exitOptions;void Options(){
 bool resume=run!=null&&!paused;if(run!=null){paused=true;Tick();}else Capture();
 var w=this;var prior=shell;var oldCaption=caption;
 var vol=new Slider{Minimum=0,Maximum=1,Value=cfg.Volume,Width=145,VerticalAlignment=VerticalAlignment.Center};vol.ValueChanged+=(_,_)=>cfg.Volume=vol.Value;
 var clear=B("Очистить дневник…",()=>{if(MessageBox.Show(w,"Удалить все записи и статистику? Список уже нарисованных, избранное и фото сохранятся. Для копии сначала сделай экспорт.",Title,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes){ClearJournal();MessageBox.Show(w,"Дневник очищен.");}});
 var reset=B("Сбросить список нарисованных…",()=>{if(MessageBox.Show(w,"Разрешить повтор всех нарисованных фото? Дневник сохранится.",Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){cfg.Completed.Clear();cfg.SkipBefore=DateTime.Now;Save();}});
 var heading=T("Настройки",26);heading.FontWeight=FontWeights.SemiBold;heading.HorizontalAlignment=HorizontalAlignment.Center;heading.Margin=new Thickness(10,12,10,20);
 var general=Col(T("Акцент интерфейса",16),Swatches(true),Rule(),T("Фон сессии",16),Swatches(false),Rule(),Row(C("Звук",cfg.Sound,v=>{cfg.Sound=v;if(run!=null)SoundLabel();}),vol,B("Проверить",()=>Beep(true))),C("Предупреждать за 5 секунд",cfg.Warn,v=>cfg.Warn=v));
 var keys=
 Card(T("Горячие клавиши",17,mint),T("Enter    Готово          →    Пропуск          ←    Назад\nПробел    Пауза / продолжить          M    Звук\nB    Ч/Б          H    Отразить          R    Поворот          F    Папка\nT    Теги фото          O    Наложение / 100%          P    Поверх окон\nКолесо    Масштаб по центру\nC    Карусель следующего кадра\nF11    Полный экран          Esc    Выход\n\nРазметка папок\nCtrl+A    Все фото         Shift+клик    Диапазон\nPage Up / Down    Прокрутка        T    Разметить\nПробел    Просмотр / выбор в просмотре",14));
var diary= Card(T("Дневник и история",17,mint),clear,reset);
 var files=Col(Card(T("Разметка",17,mint),Row(B("Экспорт тегов",ExportTags),B("Импорт тегов",ImportTags)),Row(B("Восстановить привязки",RecoverAll),B("Отпечатки всех фото…",RememberAll)),T("Перенос на другой компьютер и восстановление после перемещения фото.",12,muted)),Card(T("История практики",17,mint),Row(B("Экспорт истории",()=>Transfer(false)),B("Импорт истории",()=>Transfer(true))),B("Полная копия ZIP",Export)));
var taxonomy=TaxonomySettings();var pages=new FrameworkElement[]{general,keys,diary,taxonomy,files};var tabs=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Margin=new Thickness(4,4,4,14)};
 void Select(int selected){for(int i=0;i<pages.Length;i++){pages[i].Visibility=i==selected?Visibility.Visible:Visibility.Collapsed;var b=(Button)tabs.Children[i];Mark(b,i==selected);if(i!=selected)b.Background=Ink(panel);}}
 foreach(var title in new[]{"Основные","Клавиши","Дневник","Теги","Данные"}){int idx=tabs.Children.Count;var tab=B(title,()=>Select(idx));tab.Padding=new Thickness(4,9,4,9);tab.Margin=new Thickness(1);tab.FontSize=13;tabs.Children.Add(tab);}Select(0);
 exitOptions=()=>{exitOptions=null;Save();if(run==null)Home();else{shell=prior;caption=oldCaption;Content=shell;if(resume){paused=false;watch.Restart();Tick();}}};
 var close=B("Готово",()=>exitOptions(),true);close.Margin=new Thickness(6,20,6,6);close.Height=44;
 var body=Col(heading,tabs,general,keys,diary,taxonomy,files,close);body.Width=464;body.Margin=new Thickness(16);Page(FitPage(body));
 }
 Slider opacityBar;Button pin;TextBlock opacityText;
 bool fullscreen;
 void Chrome(){
 WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
 System.Windows.Shell.WindowChrome.SetWindowChrome(this,new System.Windows.Shell.WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false});
 }
 void Maximize()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
 DockPanel shell;Border caption;
 void Page(UIElement page){
 shell=new DockPanel{Background=Ink(dark),LastChildFill=true};
 var actions=Row(ToolButton("−","Свернуть",()=>WindowState=WindowState.Minimized),ToolButton("□","Развернуть",Maximize),ToolButton("×","Закрыть",Close));
 var line=new DockPanel();DockPanel.SetDock(actions,Dock.Right);line.Children.Add(actions);line.Children.Add(new Image{Source=Icon,Width=22,Height=22,Margin=new Thickness(9,0,2,0)});var name=T("Gesture Studio",14,mint);line.Children.Add(name);
 caption=new Border{Child=line,Background=Ink("#232426"),Padding=new Thickness(4,3,5,0),Visibility=fullscreen?Visibility.Collapsed:Visibility.Visible};
 caption.MouseLeftButtonDown+=(_,e)=>{if(e.Handled||e.LeftButton!=MouseButtonState.Pressed)return;if(e.ClickCount==2)Maximize();else DragMove();};
 DockPanel.SetDock(caption,Dock.Top);shell.Children.Add(caption);shell.Children.Add(page);Content=shell;
 }
 void Alpha(double value){shell.Opacity=value;}
 void Overlay(){opacityBar.Value=opacityBar.Value<.999?1:Math.Clamp(cfg.Overlay,0,1);}
 void Pin(){Topmost=!Topmost;Mark(pin,Topmost);}
 static void Mark(Button b,bool on){b.Background=on?accent:Brushes.Transparent;b.Foreground=on?contrast:Ink("#EFEFEF");}
 Button ToolButton(string glyph,string tip,Action action){var b=B(glyph,action);b.ToolTip=tip;b.Padding=new Thickness(5);b.Margin=new Thickness(2);b.Width=36;b.Height=35;b.FontSize=19;b.FontFamily=new FontFamily("Segoe UI Symbol");b.Focusable=false;return b;}
 List<(Button b,Func<bool> active)> marks=new();
 void PaintTools(){foreach(var m in marks)Mark(m.b,m.active());}
}



