partial class Studio{
 Run replayPlan;
 FrameworkElement BlockEditor(){
  var host=Col();var list=Col();var sc=Scroll(list);sc.MaxHeight=184;
  var blocks=new List<(string n,string t)>();bool writing=false;
  void Sync(){
   writing=true;mix.Text=string.Join(", ",blocks.Select(x=>x.n+"x"+x.t));writing=false;
  }
  void Draw(){
   list.Children.Clear();int j=0;
   var header=Row();foreach(var (name,width) in new[]{("Рисунков",94),("На рисунок",94),("Всего",75)}){var title=T(name,13,muted);title.Width=width;title.Margin=new Thickness(5,2,0,2);header.Children.Add(title);}list.Children.Add(header);
   foreach(var row in blocks){
    int i=j++;var n=Box(row.n,68);var t=Box(row.t,82);FormatDuration(t);var total=T("",13,muted);total.Width=76;
    void Calc(){try{total.Text=Clock((double)N(n.Text)*Duration(t.Text));}catch{total.Text="—";}}
    void Changed(){blocks[i]=(n.Text,t.Text);Sync();Calc();}
    n.TextChanged+=(_,_)=>Changed();t.TextChanged+=(_,_)=>Changed();Calc();
    void Move(int k){if(k<0||k>=blocks.Count)return;(blocks[i],blocks[k])=(blocks[k],blocks[i]);Draw();Sync();}
    list.Children.Add(Row(n,T("×"),t,total,Small("↑",()=>Move(i-1)),Small("↓",()=>Move(i+1)),Small("×",()=>{if(blocks.Count>1){blocks.RemoveAt(i);Draw();Sync();}})));
   }
  }
  void Parse(){if(writing)return;blocks.Clear();foreach(var pair in mix.Text.Split(',')){var parts=pair.Trim().ToLower().Split('x','х','×','*');blocks.Add((parts[0],parts.ElementAtOrDefault(1)??""));}Draw();}
  mix.TextChanged+=(_,_)=>Parse();Parse();
  return Col(sc,Small("＋  Добавить блок",()=>{blocks.Add(("5","60"));Draw();Sync();sc.ScrollToBottom();}));
 }
 FrameworkElement FilePanel(){
  cacheStatus=T("Миниатюры",14);CacheWork(0);
  var label=T(BackupFolder,12,muted);
  var limit=Box(cfg.CacheGB.ToString(),52);limit.TextChanged+=(_,_)=>{if(int.TryParse(limit.Text,out int n)&&n is >0 and <=100)cfg.CacheGB=n;};
  return Col(Card(C("Ежедневные копии · хранить 7 последних",cfg.AutoBackup,v=>cfg.AutoBackup=v),label,
   Row(Small("Папка…",()=>{var d=new Microsoft.Win32.OpenFolderDialog();if(d.ShowDialog()==true){cfg.BackupPath=label.Text=d.FolderName;Save();}}),Small("Создать копию",()=>{Save();Daily(true);}),Small("Восстановить…",RestoreZip))),
   Card(cacheStatus,Row(T("Лимит, ГБ"),limit,Small("Проверить и заполнить / Стоп",()=>CacheWork(1)),Small("Очистить",()=>CacheWork(2)))),
   Small("Открыть папку данных и журнал ошибок",()=>Process.Start(new ProcessStartInfo(Data.Home){UseShellExecute=true})));
 }
 FrameworkElement PracticeOptions(){
  var extra=Box(Clock(cfg.ExtraTime),100);extra.TextChanged+=(_,_)=>{try{cfg.ExtraTime=Duration(extra.Text);extra.Foreground=Surface("#FFFFFF");}catch{extra.Foreground=Brushes.Salmon;}};
  return Col(Card(T("Начало и завершение",17,mint),
   Row(T("Обратный отсчёт"),ChoiceSeconds(cfg.Countdown,0,10,n=>cfg.Countdown=n)),
   C("Открывать на весь экран",cfg.StartFull,v=>cfg.StartFull=v),
   C("Автопауза при сворачивании",cfg.AutoMinimizePause,v=>cfg.AutoMinimizePause=v),
   C("Пропускать сводку после занятия",cfg.SkipSummary,v=>cfg.SkipSummary=v)),
   Card(T("Во время практики",17,mint),Row(T("Добавлять кнопкой +"),extra),
   C("Скрыть таймер во время рисования",cfg.HideTimer,v=>cfg.HideTimer=v),
   C("Оставлять таймер в фокусировке",cfg.KeepTimer,v=>cfg.KeepTimer=v),
   Row(C("Автофокусировка через",cfg.AutoFocus,v=>cfg.AutoFocus=v),ChoiceSeconds(cfg.FocusSeconds,1,30,n=>cfg.FocusSeconds=n))),
   Card(T("Между занятиями",17,mint),C("Сохранять эффекты",cfg.KeepEffects,v=>cfg.KeepEffects=v),
   C("Запоминать режим «Поверх окон»",cfg.RememberPin,v=>cfg.RememberPin=v),
   C("Запоминать непрозрачность окна",cfg.RememberOpacity,v=>cfg.RememberOpacity=v)));
 }
 void SettingsPage(FrameworkElement appearance,FrameworkElement soundPage,FrameworkElement history,FrameworkElement files,DockPanel prior,Border oldCaption,bool resume){
  keyRows=Col();PaintKeys();
  var keys=Col(Card(T("Нажми на сочетание и введи новое. Esc отменяет ввод.",13,muted),keyRows),Card(T("Папки · цифры 1–9 назначают кисти, Ctrl+Z и Ctrl+Y отменяют и повторяют правки. В сессии Esc скрывает инструмент, Del удаляет линию.",14)));
  var pages=new FrameworkElement[]{appearance,PracticeOptions(),ToolOptions(),LibraryOptions(),soundPage,keys,TaxonomySettings(),Col(FilePanel(),files,history),Card(T("Gesture Studio  1.0",23,mint),T("Практика рисунка по фотографиям"),Small("GitHub",()=>Process.Start(new ProcessStartInfo("https://github.com/Aloija/GestureStudio"){UseShellExecute=true})))};
  var tabs=Col();tabs.Width=174;var area=new Border{Margin=new Thickness(18,0,0,0)};
  void Select(int selected){
   PaintKeys();area.Child=pages[selected];
   for(int i=0;i<tabs.Children.Count;i++){var b=(Button)tabs.Children[i];Mark(b,i==selected);}
  }
  foreach(var title in new[]{"Оформление","Практика","Инструменты","Библиотека","Звук","Клавиши","Теги","Данные","О программе"}){int idx=tabs.Children.Count;tabs.Children.Add(B(title,()=>Select(idx)));}
  Select(0);
  exitOptions=()=>{exitOptions=null;recording=null;Save();shell=prior;caption=oldCaption;Content=shell;ScaleInterface();
   if(run!=null){ApplyRails();PaintPractice();DrawGrid();DrawScale();SetBG();if(resume){paused=false;watch.Restart();Tick();}}
   else if(managing){if(collection==0)BuildTree();else ReloadGallery();}else if(folders!=null)Home();else Diary(diaryDate);};
  var root=new DockPanel();if(run==null)Put(root,Navigation(5),Dock.Top);
  var content=new DockPanel{MaxWidth=920,Margin=new Thickness(18,4,18,8)};
  Put(content,T("Настройки",25),Dock.Top);var done=B("Готово",()=>exitOptions(),true);done.HorizontalAlignment=HorizontalAlignment.Right;Put(content,done,Dock.Bottom);
  Put(content,Scroll(tabs),Dock.Left);content.Children.Add(Scroll(area));root.Children.Add(content);Page(root);
 }
 DateTime? diaryDate;
 void StartFiles(IEnumerable<string> photos){
  var files=photos.Distinct(CI).ToArray();if(files.Length==0)return;
  Home();Start(false,files);
 }
 void Repeat(Entry[] entries,bool same){
  if(entries.Length==0)return;
  if(cfg.Sessions.TryGetValue(entries[0].Session,out var saved))UsePractice(saved);else Home();
  if(!same){if(saved==null){mode.SelectedIndex=0;count.Text=entries.Length.ToString();seconds.Text=Math.Max(1,entries[0].Limit).ToString();}Start(false);return;}
  replayPlan=saved!=null?Plan():new Run();replayPlan.Replay=true;if(entries.Any(x=>x.Limit>0))replayPlan.Plan=entries.Select(x=>new Step(1,Math.Max(1,x.Limit))).ToList();
  Start(false,entries.Select(x=>x.File).ToArray());
 }
 void Toast(string text,Action undoAction=null){
  var note=Row(T(text,14));var pop=new System.Windows.Controls.Primitives.Popup{PlacementTarget=shell,Placement=System.Windows.Controls.Primitives.PlacementMode.Center,VerticalOffset=Math.Max(0,ActualHeight/2-100),AllowsTransparency=true,StaysOpen=true};
  if(undoAction!=null)note.Children.Add(Small("Отменить",()=>{pop.IsOpen=false;undoAction();}));
  pop.Child=Card(note);pop.IsOpen=true;
  var t=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};t.Tick+=(_,_)=>{t.Stop();pop.IsOpen=false;};t.Start();
 }
}
