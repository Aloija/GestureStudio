partial class Studio{
 ScrollViewer galleryScroll;Canvas surface;int lastRow=-1;double pitch;
 int anchor=-1,capacity=1,galleryEpoch;
 bool includeChildren=true,untagged;
 Mask wanted,missing,required,omit,anyGallery;int sorting;
 Dictionary<int,FilterClause> galleryTabs=new();int gallerySubject=-1;
 FilterClause GalleryClause(int subject)=>(wanted&subjectBits)==0?new(wanted&~subjectBits,omit&~subjectBits,missing,required,anyGallery):galleryTabs.GetValueOrDefault(subject)??EmptyClause;
 bool Accept(Mask mask){
 if((omit&mask)!=0||untagged&&mask!=0)return false;var roots=wanted&subjectBits;
 if(roots==0)return ClauseMatches(mask,new(wanted,omit,missing,required,anyGallery));
 foreach(int i in SetBits(roots&mask))if(ClauseMatches(mask,galleryTabs.GetValueOrDefault(i)??EmptyClause))return true;return false;}
 void ClearGalleryTags(){untagged=false;wanted=omit=anyGallery=missing=required=0;galleryTabs.Clear();gallerySubject=-1;}
 void GalleryRoot(int mode,int j){
 if(mode!=3){ClearGalleryTags();if(mode==1)required=1;if(mode==2)missing=1;return;}
 var b=Bit(j);bool already=(wanted&b)!=0,had=(wanted&subjectBits)!=0;
 if(already){wanted&=~b;galleryTabs.Remove(j);return;}
 var old=GalleryClause(j);if(!had){wanted=missing=required=0;galleryTabs.Clear();}
 wanted|=b;galleryTabs[j]=had?EmptyClause:new(CompatibleMask(j,old.Include),0,CompatibleGroupMask(j,old.Missing),CompatibleGroupMask(j,old.Required));gallerySubject=j;}
 void GalleryChange(int group,int subject,int mode,int j){
 if(group==0){GalleryRoot(mode,j);return;}
 var b=Bit(group);var bits=CategoryBits(group);var c=GalleryClause(subject);
 Mask a=c.Include,m=c.Missing&~b,r=c.Required&~b;
 if(mode==3)a^=Bit(j);else a&=~bits;
 if(mode==1)r|=b;if(mode==2)m|=b;
 if((a&Bit(3))==0){a&=~costumeBits;var cb=Bit(Array.FindIndex(definitions,g=>g.Id=="costume"));m&=~cb;r&=~cb;}
 if((wanted&subjectBits)==0){wanted=a;missing=m;required=r;}else galleryTabs[subject]=new(a,0,m,r,mode==3&&(conflicts[j]&a&~Bit(j))!=0?c.AnyGroups|b:c.AnyGroups);}
 Button restorePhoto,location,excludedTab;
 Button otherFilter,resetGallery;
 WrapPanel activeTags;
 void RefreshLabels(){
  if(otherFilter==null)return;
  activeTags.Children.Clear();
  void Chip(string text,Action remove){
   var b=Small(text+"  ×",()=>{remove();RefreshLabels();Refilter();});Dense(b);b.Foreground=text.Contains("Без ")?Ink("#FF998E"):accentText;b.ToolTip=text;activeTags.Children.Add(b);
  }
  if(untagged)Chip("Без тегов",()=>untagged=false);
  foreach(int i in SetBits(wanted|omit))Chip(((omit&Bit(i))!=0?"Без ":"")+names[i],()=>{wanted&=~Bit(i);omit&=~Bit(i);galleryTabs.Remove(i);});
  foreach(var (subject,c) in galleryTabs){
   foreach(int i in SetBits(c.Include|c.Exclude))Chip(names[subject]+" · "+((c.Exclude&Bit(i))!=0?"Без ":"")+names[i],()=>galleryTabs[subject]=CleanCostume(c with{Include=c.Include&~Bit(i),Exclude=c.Exclude&~Bit(i)}));
   foreach(int g in SetBits(c.Required|c.Missing))Chip(((c.Required&Bit(g))!=0?"Есть · ":"Нет · ")+category[g],()=>galleryTabs[subject]=c with{Required=c.Required&~Bit(g),Missing=c.Missing&~Bit(g)});
  }
  foreach(int g in SetBits(missing|required))Chip(((required&Bit(g))!=0?"Есть · ":"Нет · ")+category[g],()=>{missing&=~Bit(g);required&=~Bit(g);});
  int count=activeTags.Children.Count;otherFilter.ToolTip=count==0?"Фильтры":$"Фильтры · {count}";otherFilter.Background=Brushes.Transparent;otherFilter.Foreground=count>0?accentText:Brushes.White;
  resetGallery.Visibility=count>0?Visibility.Visible:Visibility.Collapsed;
  activeTags.Visibility=!filtering&&count is >0 and <=5?Visibility.Visible:Visibility.Collapsed;
 }
 void OtherFilters(Button owner){
  if(filtering){CloseInspector();return;}
  filtering=true;RefreshLabels();brushMode=false;folderTargets=null;Highlights(false);
  var content=new DockPanel();var side=Col();side.Width=160;side.Margin=new Thickness(0,0,10,0);
  var head=new DockPanel();var close=Small("×",CloseInspector);close.ToolTip="Закрыть фильтры";Put(head,close,Dock.Right);head.Children.Add(T("Фильтры",16,mint));side.Children.Add(head);
  var sideScroll=SlimScroll(side);sideScroll.Width=180;Put(content,sideScroll,Dock.Left);content.Children.Add(SlimScroll(TagFilter(true,side)));OpenShelf(content);
 }

 HashSet<string> selection=new(CI);List<string> results=new();
 Dictionary<string,BitmapSource> small=new(CI);Queue<string> order=new();
 Dictionary<string,(Border tile,Border tick)> visible=new(CI);
 System.Windows.Controls.Primitives.UniformGrid tiles;Grid viewport;TextBlock photoTitle,photoTags,selectedText,pageText;TextBox fileSearch;Button clearBatch,folderTag;
 DispatcherTimer resizeDelay;
 static Button Small(string s,Action click,bool primary=false){var b=B(s,click,primary);b.Padding=new Thickness(9,7,9,7);b.FontSize=13;b.Margin=new Thickness(3);return b;}
 FrameworkElement Gallery(){
 var panelRight=new DockPanel{Margin=new Thickness(10,0,10,8)};
 photoTitle=Single("",19);photoTitle.FontWeight=FontWeights.SemiBold;photoTags=T("",13,mint);
 Button LabelIcon(string tip,Action action,bool primary=false){
 var b=Small("",action,primary);b.Content=Glyph(b,"tag",18);b.ToolTip=tip;b.Padding=new Thickness(8,7,8,7);return b;}
 var heading=new DockPanel();
 if(collection==0)Put(heading,I("tree","Скрыть или показать дерево папок",()=>{cfg.HideTree=!cfg.HideTree;switchTree();}),Dock.Left);
 folderTag=I("tag","Разметка",()=>{
  if(inspector.Visibility==Visibility.Visible&&!filtering&&(brushMode||(folderTargets!=null)==(selection.Count==0&&collection==0&&active!=null)))CloseInspector();
  else Batch();
 });
 heading.Children.Add(photoTitle);
 if(collection==0)Put(panelRight,Col(heading,photoTags),Dock.Top);
 fileSearch=Box("",130);fileSearch.ToolTip="Часть имени файла или тега";var box=fileSearch;var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(220)};
 delay.Tick+=(_,_)=>{delay.Stop();if(managing&&box==fileSearch)Refilter();};
 box.TextChanged+=(_,_)=>{delay.Stop();if(box.Text.Length==0)Refilter();else delay.Start();};
 var size=new Slider{Minimum=92,Maximum=236,Value=cfg.ThumbSize,Width=90,VerticalAlignment=VerticalAlignment.Center,ToolTip="Размер миниатюр"};
 fileSearch.Visibility=Visibility.Collapsed;
 var icon=I("search","Поиск по фото",()=>{
  if(fileSearch.Visibility==Visibility.Visible){fileSearch.Clear();fileSearch.Visibility=Visibility.Collapsed;}
  else{fileSearch.Visibility=Visibility.Visible;fileSearch.Focus();}
 });
 otherFilter=I("filter","Фильтры",()=>OtherFilters(otherFilter));
 var strip=new StackPanel{Orientation=Orientation.Horizontal};strip.Children.Add(folderTag);strip.Children.Add(otherFilter);
 activeTags=Row();resetGallery=Small("×",()=>{ClearGalleryTags();RefreshLabels();Refilter();});strip.Children.Add(resetGallery);RefreshLabels();
 string SortTip()=>"Сортировка · "+new[]{"Исходный порядок","По тегам","Сначала без тегов"}[sorting];
 Button orderBtn=null;orderBtn=I("sort",SortTip(),()=>Context("Сортировка",(MenuState("Исходный порядок",sorting==0),()=>Sort(0)),(MenuState("По тегам",sorting==1),()=>Sort(1)),(MenuState("Сначала без тегов",sorting==2),()=>Sort(2))));
 void Sort(int n){sorting=n;orderBtn.ToolTip=SortTip();Refilter();}
 strip.Children.Add(orderBtn);strip.Children.Add(icon);fileSearch.Width=double.NaN;
 if(collection==0){var toggle=C("Подпапки",includeChildren,v=>{includeChildren=v;Refilter();});toggle.Margin=new Thickness(5,0,5,0);toggle.FontSize=13;strip.Children.Add(toggle);}
 pageText=T("",13,muted);selectedText=T("",13,mint);clearBatch=Small("Снять",ClearPhotoSelection);
 location=LabelIcon("Открыть расположение",()=>{if(selection.Count==1)Reveal(selection.First());else if(active!=null)Reveal(active.Path);});location.Content=Glyph(location,"folder",17);
 restorePhoto=Small("Вернуть в практику",()=>{cfg.Block.RemoveAll(selection.Contains);Save();selection.Clear();anchor=-1;excludedTab.Content=$"Исключённые   {cfg.Block.Count}";ReloadGallery();},true);
 restorePhoto.Visibility=collection==2?Visibility.Visible:Visibility.Collapsed;
 var pick=new WrapPanel{VerticalAlignment=VerticalAlignment.Center};batchButtons=pick;foreach(var el in new UIElement[]{selectedText,clearBatch,restorePhoto})pick.Children.Add(el);pick.Children.Add(I("play","Рисовать выбранные",()=>StartFiles(selection)));if(collection==1)pick.Children.Add(Small("Убрать из избранного",()=>{cfg.Star.RemoveAll(selection.Contains);selection.Clear();Save();ReloadGallery();}));
 var pages=new StackPanel{Orientation=Orientation.Horizontal};
var help=Small("?",()=>Info("Клик — выбор · Протянуть — выделить несколько · Shift — диапазон · Двойной клик — просмотр · ПКМ — меню"));help.ToolTip="Клик — выбор · Протянуть — выделить несколько · Shift — диапазон · Двойной клик — просмотр · ПКМ — меню";
 pages.Children.Add(I("grid","Подписи миниатюр",()=>MenuAt(pages,new[]{"Только фото","Имена","Имена и теги"}.Select((name,j)=>(MenuState(name,cfg.PreviewLabels==j),(Action)(()=>{cfg.PreviewLabels=j;DrawGallery();}))).ToArray())));
 pages.Children.Add(help);
 strip.Children.Add(location);
 strip.Children.Add(Small("Все",AllPhotos));strip.Children.Add(pageText);
 foreach(var b in strip.Children.OfType<Button>().Concat(pages.Children.OfType<Button>())){
  b.Width=b.Content is string title&&title=="Все"?42:30;b.Height=30;b.Margin=new Thickness(1);b.Padding=new Thickness(2);
 }
 pageText.Margin=new Thickness(5,0,5,0);pageText.TextWrapping=TextWrapping.NoWrap;
 size.Width=double.NaN;size.Margin=new Thickness(5,0,7,0);
 var bar=new DockPanel{Width=530};Put(bar,strip,Dock.Left);Put(bar,pages,Dock.Right);bar.Children.Add(size);
 var lower=new Viewbox{Child=bar,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly};
 panelRight.SizeChanged+=(_,e)=>bar.Width=Math.Max(530,e.NewSize.Width);
 Put(panelRight,Col(activeTags,fileSearch,pick,lower),Dock.Bottom);
 viewport=new Grid{Background=Surface("#1C1D1F"),ClipToBounds=true};tiles=new(){Margin=new Thickness(4,0,4,0)};surface=new Canvas{VerticalAlignment=VerticalAlignment.Top};surface.Children.Add(tiles);galleryScroll=SlimScroll(surface);viewport.Children.Add(galleryScroll);galleryScroll.ScrollChanged+=(_,e)=>{if(managing&&pitch>0&&((int)(galleryScroll.VerticalOffset/pitch)!=lastRow||e.ViewportWidthChange!=0))DrawGallery(false);};panelRight.Children.Add(viewport);
 resizeDelay?.Stop();resizeDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(110)};resizeDelay.Tick+=(_,_)=>{resizeDelay.Stop();if(managing)DrawGallery();};
 void Resize(){resizeDelay.Stop();resizeDelay.Start();}
 viewport.SizeChanged+=(_,e)=>{if(e.PreviousSize.Width==0&&managing)DrawGallery();else Resize();};size.ValueChanged+=(_,_)=>{cfg.ThumbSize=(int)size.Value;Resize();};
 HookStroke();return collection==0?panelRight:Inspect(panelRight);}
 int collection;void Refilter(){galleryScroll.ScrollToTop();anchor=-1;selection.Clear();ReloadGallery();}
 void ReloadGallery(){
 if(!managing)return;
 folderTag.IsEnabled=collection!=0||active!=null;
 photoTitle.Text=collection>0?(collection==1?"Избранное":"Исключённые"):active?.Title??"Референсы";photoTitle.ToolTip=active?.Path;
 if(active==null)photoTags.Text="";else TagText(photoTags,FolderMask(active.Path));
 string q=fileSearch.Text.Trim();
 List<string> all;
 if(collection>0)all=collection==1?cfg.Star:cfg.Block;
 else if(active==null||cfg.HideOffline&&offline.Contains(active.Root.Path))all=new();
 else if(!includeChildren||active.Children.Count==0)all=active.Files;
 else{all=new(active.Count);active.Collect(all);} if(collection==0&&cfg.Block.Count>0){var blocked=cfg.Block.ToHashSet(CI);all=all.Where(f=>!blocked.Contains(f)).ToList();}
 bool filtered=untagged||(wanted|omit|required|missing)!=0;if(q==""&&!filtered)results=all;
 else{
 var matches=new Dictionary<Mask,bool>();results=new();
 foreach(var f in all){
 bool name=q==""||Has(Path.GetFileName(f),q);
 if(name&&!filtered){results.Add(f);continue;}
 Mask mask=Effective(f);if(!Accept(mask))continue;if(name){results.Add(f);continue;}
 if(!matches.TryGetValue(mask,out var tagMatch))matches[mask]=tagMatch=Has(Summary(mask),q);
 if(name||tagMatch)results.Add(f);
 }}
 if(sorting!=0){var keys=new Dictionary<Mask,string>();string Key(string f){Mask m=Effective(f);if(!keys.TryGetValue(m,out var k))keys[m]=k=sorting==2?(m==0?"0":"1"):Summary(m);return k;}results=results.OrderBy(Key).ToList();}
 if(selection.Count>0)selection.IntersectWith(results);DrawGallery();}
 void LibraryKeys(KeyEventArgs e){
 if(e.Key==Key.Delete&&collection==0&&Keyboard.FocusedElement is not TextBox){
  var dir=drawn.FirstOrDefault(x=>x.Value.box.IsMouseOver).Key;
  if(dir!=null){RemoveBranches(MenuTargets(dir));e.Handled=true;return;}
  var hit=visible.FirstOrDefault(x=>x.Value.tile.IsMouseOver).Key;
  if(hit!=null){var files=selection.Contains(hit)?selection.ToArray():new[]{hit};ExcludeFromLibrary(files);e.Handled=true;return;}
 }
 if(e.Key==Key.Escape){if(inspector.Visibility==Visibility.Visible)CloseInspector();else{Save();Home();}e.Handled=true;return;}
 if(Keyboard.FocusedElement is TextBox)return;if(SlotKey(e,false))return;if(e.Key==Key.Y&&Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){HistoryStep(true);e.Handled=true;return;}
 if(e.Key==Key.Z&&Keyboard.Modifiers.HasFlag(ModifierKeys.Control))UndoBatch();
 else if(e.Key==Key.PageDown)MovePage(1);
 else if(e.Key==Key.PageUp)MovePage(-1);
 
 
 else return;e.Handled=true;}
 void MovePage(int delta){galleryScroll.ScrollToVerticalOffset(galleryScroll.VerticalOffset+delta*galleryScroll.ViewportHeight);}
 void ClearPhotoSelection(){
  if(selection.Count==0)return;
  selection.Clear();anchor=-1;Highlights();
 }
 void AllPhotos(){folderTargets=null;brushMode=false;selection.UnionWith(results);Highlights();}
 void SelectOne(int index,bool range){folderTargets=null;
 if(range&&anchor>=0&&anchor<results.Count){for(int i=Math.Min(anchor,index);i<=Math.Max(anchor,index);i++)selection.Add(results[i]);}
 else if(!selection.Add(results[index]))selection.Remove(results[index]);anchor=index;Highlights();}
 void Highlights(bool refreshPanel=true){folderTag.ToolTip=selection.Count>0?$"Разметка фото · {selection.Count}":collection==0?"Разметка папки":"Разметка";if(batchButtons!=null)batchButtons.Visibility=selection.Count>0?Visibility.Visible:Visibility.Collapsed;if(refreshPanel){
 if(!filtering&&!brushMode&&collection==0&&inspector?.Visibility==Visibility.Visible)
  folderTargets=selection.Count==0&&active!=null?MenuTargets(active).Select(n=>n.Path).ToArray():null;
 PaintInspector();
 }
 foreach(var item in visible){bool stamped=brushMode&&CI.Equals(item.Key,stampedPath);bool painted=brushMode&&paintMask!=0&&(Effective(item.Key)&paintMask)==paintMask;bool on=selection.Contains(item.Key);item.Value.tile.BorderBrush=stamped?accent:on?accent:Brushes.Transparent;
 item.Value.tick.Background=accent;((TextBlock)item.Value.tick.Child).Text=stamped?(stampAdded?"✓ +":"−"):"✓";item.Value.tick.Visibility=on||stamped||painted?Visibility.Visible:Visibility.Hidden;}
 location.IsEnabled=selection.Count==1||selection.Count==0&&active!=null;restorePhoto.IsEnabled=selection.Count>0;selectedText.Text=$"Выбрано: {selection.Count}";clearBatch.IsEnabled=selection.Count>0;clearBatch.Opacity=selection.Count>0?1:.45;}
 void DrawGallery(bool refreshPanel=true){
 int id=++galleryEpoch;visible.Clear();tiles.Children.Clear();
 while(viewport.Children.Count>1)viewport.Children.RemoveAt(1);
 double width=Math.Max(30,viewport.ActualWidth-22);
 int n=Math.Max(1,(int)(width/cfg.ThumbSize));pitch=Math.Ceiling(width/n)+new[]{0,22,40}[Math.Clamp(cfg.PreviewLabels,0,2)];
 int rows=(results.Count+n-1)/n;surface.Height=rows*pitch;
 lastRow=(int)(galleryScroll.VerticalOffset/pitch);
 int first=Math.Clamp(lastRow-1,0,Math.Max(0,rows-1));
 int m=Math.Max(1,Math.Min(rows-first,(int)Math.Ceiling(viewport.ActualHeight/pitch)+3));
 tiles.Columns=n;tiles.Rows=m;tiles.Width=width;tiles.Height=m*pitch;Canvas.SetTop(tiles,first*pitch);capacity=n*m;
 int start=first*n,end=Math.Min(start+capacity,results.Count);
 pageText.Text=$"{results.Count:N0} фото";
  if(end==0){var msg=T(collection>0?"Нет подходящих фотографий":active==null?"Добавь папку с фотографиями":offline.Contains(active.Root.Path)?"Нет связи с папкой":busy.Contains(active.Root.Id)?"Индексация…":"Нет подходящих фотографий",15,muted);msg.HorizontalAlignment=HorizontalAlignment.Center;viewport.Children.Add(msg);}
 for(int j=start;j<end;j++){
 int index=j;string f=results[j];var img=new Image{Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(2)};
 var cell=new DockPanel();var label=Single(Path.GetFileName(f),12);label.Margin=new Thickness(4,3,4,2);
 var tag=Single("",11,muted);TagText(tag,Effective(f));tag.Margin=new Thickness(4,0,4,4);
 if(cfg.PreviewLabels>0)Put(cell,cfg.PreviewLabels==1?Col(label):Col(label,tag),Dock.Bottom);
 var area=new Grid();var placeholder=T("…",15,muted);placeholder.HorizontalAlignment=HorizontalAlignment.Center;area.Children.Add(placeholder);area.Children.Add(img);
 var check=new Border{Child=T("✓",12,"#111214"),Background=accent,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,CornerRadius=new CornerRadius(4),Margin=new Thickness(4)};
 area.Children.Add(check);cell.Children.Add(area);
 var tile=new Border{Child=cell,BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(7),Margin=new Thickness(3),Background=Surface("#2B2C2F"),Cursor=Cursors.Hand,ToolTip=f+"\n"+Summary(Effective(f))};
tile.MouseLeftButtonDown+=(_,e)=>{if(brushMode){e.Handled=true;BeginStroke(f);return;}folderTargets=null;tile.Focusable=true;tile.Focus();if(e.ClickCount==2){SelectOne(index,false);PreviewPhoto(index);return;}bool add=!selection.Contains(f);SelectOne(index,Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));if(add&&Keyboard.Modifiers==ModifierKeys.None)BeginStroke(f,true);e.Handled=true;};
 tile.ToolTipOpening+=(_,_)=>tile.ToolTip=f+"\n"+Summary(Effective(f))+"\n"+HistoryTip(f);tile.MouseRightButtonUp+=(_,e)=>{e.Handled=true;PhotoMenu(index);};visible[f]=(tile,check);tiles.Children.Add(tile);LoadThumb(f,id,img,placeholder);}
 Highlights(refreshPanel);}
 async void LoadThumb(string f,int id,Image image,TextBlock placeholder){
 if(small.TryGetValue(f,out var cached)){image.Source=cached;placeholder.Text="";return;}
 await Task.Delay(65);if(id!=galleryEpoch||!managing)return;
 await thumbs.WaitAsync();try{if(id!=galleryEpoch||!managing)return;var bmp=await Task.Run(()=>CachedPhoto(f));
 if(!small.ContainsKey(f)){while(order.Count>=180)small.Remove(order.Dequeue());order.Enqueue(f);small[f]=bmp;}
 if(id==galleryEpoch){image.Source=bmp;placeholder.Text="";}
 if(verified.TryAdd(f,0)&&!offline.Any(dir=>Folder.Within(f,dir)))ValidateThumb(f,id,image);}
 catch{placeholder.Text="Недоступно";}finally{thumbs.Release();}}
 static readonly System.Threading.SemaphoreSlim verification=new(2);
 async void ValidateThumb(string path,int version,Image img){
  await verification.WaitAsync();
  try{
   if(version!=galleryEpoch){verified.TryRemove(path,out _);return;}
   var updated=await Task.Run(()=>{var dest=PreviewPath(path);if(!File.Exists(path)||File.GetLastWriteTimeUtc(path)==File.GetLastWriteTimeUtc(dest))return null;return CachedPhoto(path,true);});
   if(updated!=null&&small.ContainsKey(path)){small[path]=updated;if(version==galleryEpoch)img.Source=updated;}
  }catch{verified.TryRemove(path,out _);}finally{verification.Release();}
 }
 void PreviewPhoto(int i){var results=this.results.ToList();
 var w=Dialog("Просмотр",780,780);var img=new Image{Stretch=Stretch.Uniform};var title=Single("");var tags=T("",13,mint);Button pick=null;pick=Small("",()=>{if(!selection.Add(results[i]))selection.Remove(results[i]);ShowMark();},true);
 void ShowMark(){pick.Content=selection.Contains(results[i])?"Снять выбор":"Выбрать";}
 int token=0;async void Load(int change){i=Math.Clamp(i+change,0,results.Count-1);string path=results[i];int id=++token;title.Text=Path.GetFileName(path);title.ToolTip=HistoryTip(path);TagText(tags,Effective(path));ShowMark();img.Source=small.GetValueOrDefault(path);
 try{var b=await Task.Run(()=>{try{return Data.Decode(path,1400);}catch{return CachedPhoto(path);}});if(id==token)img.Source=b;}catch{if(id==token)tags.Text="Не удалось загрузить фото";}}
 img.MouseRightButtonUp+=(_,e)=>{
  e.Handled=true;
  OpenPhotoMenu(results[i],w,()=>{TagText(tags,Effective(results[i]));ShowMark();},
   (selection.Contains(results[i])?"Снять выбор":"Выбрать",()=>{if(!selection.Add(results[i]))selection.Remove(results[i]);ShowMark();}));
 };
 var dock=new DockPanel();Put(dock,Col(title,tags),Dock.Top);Put(dock,Row(Small("‹",()=>Load(-1)),pick,Small("›",()=>Load(1)),Small("Теги",()=>{EditTags(results[i],false,w,()=>Load(0));}),Small("Папка",()=>Reveal(results[i])),Small("Готово",w.Close)),Dock.Bottom);dock.Children.Add(img);w.Body=dock;
 w.PreviewKeyDown+=(_,e)=>{if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key is Key.Z or Key.Y){HistoryStep(e.Key==Key.Y);Load(0);e.Handled=true;return;}if(SlotKey(e,true,results[i])){Load(cfg.AutoNext?1:0);return;}switch(e.Key){case Key.Left:Load(-1);break;case Key.Right:Load(1);break;case Key.Space:if(!selection.Add(results[i]))selection.Remove(results[i]);ShowMark();break;case Key.Escape:w.Close();break;default:return;}e.Handled=true;};Load(0);w.ShowDialog();ReloadGallery();}
 void UndoBatch()=>HistoryStep(false);
 void ApplyBatch(Mask add,Mask remove,string[] targets=null)=>UpdateRules(targets,rule=>{
 rule=(rule&~remove)|RemoveBits(remove);
 foreach(int i in SetBits(add&activeBits)){Mask bit=Bit(i);rule=(rule&~conflicts[i]&~RemoveBits(bit))|bit;}
 return rule;
 });
 void UpdateRules(string[] targets,Func<Mask,Mask> change){
 undo=new(CI);
 foreach(var f in targets??selection.ToArray()){var rule=cfg.Tags.GetValueOrDefault(f);undo[f]=rule;
 rule=change(rule);
 if(rule==0)cfg.Tags.Remove(f);else cfg.Tags[f]=rule;}
 resolved.Clear();Save();if(targets==null){selection.Clear();anchor=-1;}if(collection==0&&folderTargets!=null)Rows();ReloadGallery();}
 void Batch()=>InspectTags(selection.Count==0&&collection==0&&active!=null?MenuTargets(active).Select(n=>n.Path).ToArray():null);

}
