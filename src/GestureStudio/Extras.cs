partial class Studio{
 void Receive(string[] paths){
 var pics=paths.Where(p=>Data.extensions.Contains(Path.GetExtension(p))&&File.Exists(p)).Distinct(CI).ToArray();
 if(folders!=null)foreach(var p in paths.Where(Directory.Exists))Add(p);
 if(pics.Length>0){if(managing)Home();Start(false,pics);}}
 FolderChoice[] Snapshot()=>cfg.Folders.Select(f=>new FolderChoice(f.Path,f.Enabled,f.Deep,f.OnlyChildren,new(f.Choices,CI))).ToArray();
 void RestoreSources(FolderChoice[] items){
 foreach(var f in cfg.Folders){var p=items.FirstOrDefault(x=>CI.Equals(x.Path,f.Path));f.Enabled=p?.Enabled??false;if(p==null)continue;
 f.Deep=p.Deep;f.OnlyChildren=p.Only;f.Choices=new(p.Choices,CI);if(f.Enabled&&!cache.ContainsKey(f.Id))Index(f,false);}
 if(items.Any(p=>p.Enabled&&!cfg.Folders.Any(f=>CI.Equals(f.Path,p.Path))))Info("Некоторые источники удалены. Добавь их снова, чтобы восстановить выбор полностью.");}
 FrameworkElement WithPresets(Button main,bool dirs){
 Button anchorBtn=null;
 void Open(){
 var popup=new System.Windows.Controls.Primitives.Popup{PlacementTarget=anchorBtn,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,AllowsTransparency=true,StaysOpen=false};
 var name=Box("",178);var rows=Col();var scroll=SlimScroll(rows);scroll.MaxHeight=250;
 void Paint(){rows.Children.Clear();foreach(var k in (dirs?cfg.Sources.Keys.ToArray():cfg.Filters.Keys.ToArray()).OrderBy(x=>x)){
 var choose=Small("",()=>{Capture();popup.IsOpen=false;if(dirs)RestoreSources(cfg.Sources[k]);else{var pair=cfg.Filters[k];cfg.Filter=pair[0];cfg.Deny=pair[1];cfg.SubjectFilters=CopyClauses(cfg.SubjectPresets.GetValueOrDefault(k));}Save();Home();});
 choose.Content=Single(k,14);choose.Width=218;
 rows.Children.Add(Row(choose,Small("×",()=>{if(Ask(this,"Удалить пресет «"+k+"»?",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;if(dirs)cfg.Sources.Remove(k);else{cfg.Filters.Remove(k);cfg.SubjectPresets.Remove(k);}Save();Paint();})));}}
 Paint();var save=Small("Сохранить",()=>{var k=name.Text.Trim();if(k==""){name.Focus();return;}
 if((dirs?cfg.Sources.ContainsKey(k):cfg.Filters.ContainsKey(k))&&Ask(this,"Заменить «"+k+"»?",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 if(dirs)cfg.Sources[k]=Snapshot();else{cfg.Filters[k]=new[]{cfg.Filter,cfg.Deny};cfg.SubjectPresets[k]=CopyClauses(cfg.SubjectFilters);}Save();name.Clear();Paint();},true);
 popup.Child=Card(T(dirs?"Пресеты папок":"Пресеты фильтра",16),Row(name,save),scroll);popup.IsOpen=true;name.Focus();}
 anchorBtn=Small("",Open);anchorBtn.Content=Glyph(anchorBtn,"bookmark",18);anchorBtn.Width=44;anchorBtn.Height=46;anchorBtn.ToolTip=dirs?"Пресеты папок":"Пресеты фильтра";
 var d=new DockPanel();Put(d,anchorBtn,Dock.Right);d.Children.Add(main);return d;}
 ScrollViewer stripView;Canvas stripCanvas;Border stripBox;int stripVersion;
 void MakeStrip(){
 var panel=new DockPanel();stripCanvas=new Canvas{Height=95,HorizontalAlignment=HorizontalAlignment.Left};stripView=new ScrollViewer{Content=stripCanvas,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden};
 stripBox=new Border{VerticalAlignment=VerticalAlignment.Bottom,Background=Ink("#F01B1C1F"),Child=panel,Padding=new Thickness(5),Visibility=Visibility.Collapsed};
 Put(panel,Small("‹",()=>Pan(-1)),Dock.Left);Put(panel,Small("›",()=>Pan(1)),Dock.Right);panel.Children.Add(stripView);stage.Children.Add(stripBox);
 stripBox.PreviewMouseWheel+=(_,e)=>{e.Handled=true;stripView.ScrollToHorizontalOffset(stripView.HorizontalOffset-e.Delta*2);};
 stripView.ScrollChanged+=(sender,e)=>{if(sender==stripView&&stripBox.IsVisible)DrawStrip();};}
 void Pan(int dir)=>stripView.ScrollToHorizontalOffset(stripView.HorizontalOffset+dir*Math.Max(102,stripView.ViewportWidth-90));
 void HideStrip(){stripVersion++;stripBox.Visibility=Visibility.Collapsed;stripCanvas.Children.Clear();}
 void ToggleStrip(){if(stripBox.Visibility==Visibility.Visible){HideStrip();return;}if(pool==null||pool.Count==0)return;
 stripCanvas.Width=pool.Count*102d;stripBox.Visibility=Visibility.Visible;stripView.ScrollToLeftEnd();DrawStrip();}
 void QueueNext(string file,bool remember=true){
 int i=pool.IndexOf(file);if(i<0)return;(pool[i],pool[^1])=(pool[^1],pool[i]);
 if(remember){run.Queued=file;Checkpoint();HideStrip();}}
 void DrawStrip(){
 if(pool==null)return;int token=++stripVersion;stripCanvas.Children.Clear();
 int start=(int)(stripView.HorizontalOffset/102);int end=Math.Min(pool.Count,start+2+(int)(stripView.ViewportWidth/102));
 for(int i=start;i<end;i++){string f=pool[pool.Count-1-i];var img=new Image{Stretch=Stretch.Uniform};
 var b=Small("",()=>QueueNext(f),i==0);b.Content=img;b.Width=96;b.Height=89;b.Padding=new Thickness(3);b.ToolTip=(i==0?"Следующая · ":"Выбрать следующей · ")+Path.GetFileName(f);
 b.MouseRightButtonUp+=(_,e)=>{e.Handled=true;SessionPhotoMenu(f,true);};
 Canvas.SetLeft(b,i*102);stripCanvas.Children.Add(b);Load(img,f,b);}
 async void Load(Image img,string f,Button b){
 if(small.TryGetValue(f,out var cached)){img.Source=cached;return;}
 await Task.Delay(80);if(token!=stripVersion)return;await thumbs.WaitAsync();
 try{if(token!=stripVersion)return;var bmp=await Task.Run(()=>CachedPhoto(f));if(token==stripVersion)img.Source=bmp;}
 catch{b.Content="×";b.IsEnabled=false;}finally{thumbs.Release();}}}
}
