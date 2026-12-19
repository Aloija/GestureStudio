partial class Studio{
 ScrollViewer galleryScroll;Canvas surface;int lastRow=-1;double pitch;
 int anchor=-1,capacity=1,galleryEpoch;
 bool includeChildren=true,untagged;
 Mask wanted,missing,required;int sorting;
 Dictionary<int,FilterClause> galleryTabs=new();int gallerySubject=-1;
 FilterClause GalleryClause(int subject)=>(wanted&subjectBits)==0?new(wanted&~subjectBits,0,missing,required):galleryTabs.GetValueOrDefault(subject)??EmptyClause;
 bool Accept(Mask mask){
 if(untagged&&mask!=0)return false;var roots=wanted&subjectBits;
 if(roots==0)return ClauseMatches(mask,new(wanted,0,missing,required));
 foreach(int i in SetBits(roots&mask))if(ClauseMatches(mask,galleryTabs.GetValueOrDefault(i)??EmptyClause))return true;return false;}
 void ClearGalleryTags(){wanted=missing=required=0;galleryTabs.Clear();gallerySubject=-1;}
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
 if(mode==3)a=Toggle(a,j);else a&=~bits;
 if(mode==1)r|=b;if(mode==2)m|=b;
 if((a&Bit(3))==0){a&=~costumeBits;var cb=Bit(Array.FindIndex(definitions,g=>g.Id=="costume"));m&=~cb;r&=~cb;}
 if((wanted&subjectBits)==0){wanted=a;missing=m;required=r;}else galleryTabs[subject]=new(a,0,m,r);}
 Button restorePhoto,location,excludedTab;
 void FilterPopup(Button owner,int i,int subject=-1){
 var pop=new System.Windows.Controls.Primitives.Popup{PlacementTarget=owner,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,AllowsTransparency=true,StaysOpen=false};
 Mask bit=Bit(i),bits=CategoryBits(i);var c=i==0?new FilterClause(wanted,0,missing,required):GalleryClause(subject);
 void PickMode(int mode,int j=-1){GalleryChange(i,subject,mode,j);pop.IsOpen=false;RefreshLabels();Refilter();}
 var line=Row(Small("Все",()=>PickMode(0),((c.Missing|c.Required)&bit)==0&&(c.Include&bits)==0),Small("Есть тег",()=>PickMode(1),(c.Required&bit)!=0),Small("Нет тега",()=>PickMode(2),(c.Missing&bit)!=0));
 var list=Col(T(i==0?category[i]:(subject>=0?names[subject]+" · ":"")+category[i],15,mint),line,Rule());
 var chips=Row();foreach(int j in groups[i]){if(i!=0&&!TagForSubject(j,subject))continue;var b=TagButton(j,()=>PickMode(3,j));Mark(b,(c.Include&Bit(j))!=0);chips.Children.Add(b);}list.Children.Add(chips);
 if(i!=0)list.Children.Add(Small("‹ Все группы",()=>{pop.IsOpen=false;Dispatcher.BeginInvoke(()=>OtherFilters(owner));}));
 var sc=SlimScroll(list);sc.MaxWidth=365;sc.MaxHeight=430;pop.Child=Card(sc);pop.IsOpen=true;}
 Button mainFilter,otherFilter;
 void RefreshLabels(){
 if(mainFilter==null||otherFilter==null)return;
 var subject=wanted&subjectBits;var other=wanted&~subjectBits;bool first=subject!=0||((missing|required)&1)!=0;
 mainFilter.Content=(subject!=0?(SetBits(subject).Count()==1?Summary(subject):"Категории · "+SetBits(subject).Count()):"Категория"+(((missing&1)!=0)?" −":((required&1)!=0)?" +":""))+" ⌄";mainFilter.ToolTip=subject!=0?Summary(subject):"Основные категории";Mark(mainFilter,first);if(!first)mainFilter.Background=Ink("#41454A");
 var count=SetBits((missing|required)&~(Mask)1).Count()+SetBits(other).Count()+galleryTabs.Values.Sum(c=>SetBits(c.Include).Count()+SetBits(c.Missing|c.Required).Count());
 otherFilter.Content=(count==0?"Теги":$"Теги · {count}")+" ⌄";Mark(otherFilter,count>0);if(count==0)otherFilter.Background=Ink(panel);otherFilter.ToolTip="Фильтры по категориям";}
 void OtherFilters(Button owner){
 var pop=new System.Windows.Controls.Primitives.Popup{PlacementTarget=owner,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,AllowsTransparency=true,StaysOpen=false};
 var tabs=Row();var list=Col();var body=Col(T("Фильтры по тегам",15,mint),tabs,list);body.Width=355;
 void Paint(){tabs.Children.Clear();list.Children.Clear();var choices=TabSubjects(wanted);if(!choices.Contains(gallerySubject))gallerySubject=choices.FirstOrDefault(-1);
 foreach(int subject in choices){var b=Small(names[subject],()=>{gallerySubject=subject;Paint();},gallerySubject==subject);if(gallerySubject!=subject)b.Background=Ink(panel);tabs.Children.Add(b);}
 if(gallerySubject<0)return;var c=GalleryClause(gallerySubject);
 foreach(int i in GroupOrder(gallerySubject)){if(!GroupForTab(i,gallerySubject,c.Include))continue;var v=c.Include&CategoryBits(i);var b=Bit(i);bool on=v!=0||((c.Missing|c.Required)&b)!=0;int selected=gallerySubject;
 var item=Small(category[i]+(v!=0?" · "+Summary(v):(c.Missing&b)!=0?"  −":(c.Required&b)!=0?"  +":"")+"  ›",()=>{pop.IsOpen=false;Dispatcher.BeginInvoke(()=>FilterPopup(owner,i,selected));},on);item.ToolTip=category[i];list.Children.Add(item);}}
 Paint();var sc=SlimScroll(body);sc.MaxHeight=440;pop.Child=Card(sc);pop.IsOpen=true;}

 HashSet<string> selection=new(CI);List<string> results=new();
 Dictionary<string,BitmapSource> small=new(CI);Queue<string> order=new();
 Dictionary<string,(Border tile,Border tick)> visible=new(CI);
 System.Windows.Controls.Primitives.UniformGrid tiles;Grid viewport;TextBlock photoTitle,photoTags,selectedText,pageText;TextBox fileSearch;Button editBatch,clearBatch,folderTag;
 DispatcherTimer resizeDelay;Dictionary<string,Mask> undo;
 static Button Small(string s,Action click,bool primary=false){var b=B(s,click,primary);b.Padding=new Thickness(9,7,9,7);b.FontSize=13;b.Margin=new Thickness(3);return b;}
 FrameworkElement Gallery(){
 var panelRight=new DockPanel{Margin=new Thickness(10,0,10,8)};
 photoTitle=Single("",19);photoTitle.FontWeight=FontWeights.SemiBold;photoTags=T("",13,mint);
 Button LabelIcon(string tip,Action action,bool primary=false){
 var b=Small("",action,primary);b.Content=Glyph(b,"tag",18);b.ToolTip=tip;b.Padding=new Thickness(8,7,8,7);return b;}
 var heading=new DockPanel();folderTag=LabelIcon("Теги папки",()=>{if(active!=null)InspectTags(MenuTargets(active).Select(n=>n.Path).ToArray());});
 Put(heading,folderTag,Dock.Right);heading.Children.Add(photoTitle);
 if(collection==0)Put(panelRight,Col(heading,photoTags),Dock.Top);
 fileSearch=Box("",130);fileSearch.ToolTip="Часть имени файла или тега";var box=fileSearch;var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(220)};
 delay.Tick+=(_,_)=>{delay.Stop();if(managing&&box==fileSearch)Refilter();};
 box.TextChanged+=(_,_)=>{delay.Stop();if(box.Text.Length==0)Refilter();else delay.Start();};
 var size=new Slider{Minimum=92,Maximum=236,Value=cfg.ThumbSize,Width=90,VerticalAlignment=VerticalAlignment.Center,ToolTip="Размер миниатюр"};
 var filters=Row(T("Поиск",13,muted),fileSearch,C("Подпапки",includeChildren,v=>{includeChildren=v;Refilter();}),C("Без тегов",untagged,v=>{untagged=v;Refilter();}));
 if(collection>0)filters.Children[2].Visibility=Visibility.Collapsed;Put(panelRight,filters,Dock.Top);
 var strip=new WrapPanel();mainFilter=Small("",()=>FilterPopup(mainFilter,0));otherFilter=Small("",()=>OtherFilters(otherFilter));strip.Children.Add(mainFilter);strip.Children.Add(otherFilter);
 RefreshLabels();strip.Children.Add(Small("×",()=>{ClearGalleryTags();RefreshLabels();Refilter();}));
 var sort=sorting==0?"Порядок ⌄":sorting==1?"По тегам ⌄":"Без тегов сначала ⌄";
 Button orderBtn=null;orderBtn=Small(sort,()=>Context("Сортировка",("Исходный порядок",()=>Sort(0)),("По тегам",()=>Sort(1)),("Сначала без тегов",()=>Sort(2))));
 void Sort(int n){sorting=n;orderBtn.Content=new[]{"Порядок ⌄","По тегам ⌄","Без тегов сначала ⌄"}[n];Refilter();}
 strip.Children.Add(orderBtn);Put(panelRight,strip,Dock.Top);
 pageText=T("",13,muted);selectedText=T("",13,mint);editBatch=LabelIcon("Теги выбранных фото · T",Batch,true);clearBatch=Small("Снять",()=>{selection.Clear();anchor=-1;Highlights();});
 location=LabelIcon("Открыть расположение",()=>{if(selection.Count==1)Reveal(selection.First());else if(active!=null)Reveal(active.Path);});location.Content=Glyph(location,"folder",17);
 restorePhoto=Small("Вернуть в практику",()=>{cfg.Block.RemoveAll(selection.Contains);Save();selection.Clear();anchor=-1;excludedTab.Content=$"Исключённые   {cfg.Block.Count}";ReloadGallery();},true);
 restorePhoto.Visibility=collection==2?Visibility.Visible:Visibility.Collapsed;
 var pick=new WrapPanel();foreach(var el in new UIElement[]{selectedText,Small("Все",AllPhotos),clearBatch,editBatch,location,restorePhoto})pick.Children.Add(el);
 var pages=Row(pageText,T("Размер",13,muted),size);
 Put(panelRight,Col(pages,new Border{Background=Ink(panel),CornerRadius=new CornerRadius(8),Child=pick,Padding=pad},T("Клик — выбор  ·  Shift — диапазон  ·  Двойной клик — просмотр  ·  ПКМ — меню",12,muted)),Dock.Bottom);
 viewport=new Grid{Background=Ink("#1C1D1F"),ClipToBounds=true};tiles=new(){Margin=new Thickness(4,0,4,0)};surface=new Canvas{VerticalAlignment=VerticalAlignment.Top};surface.Children.Add(tiles);galleryScroll=SlimScroll(surface);viewport.Children.Add(galleryScroll);galleryScroll.ScrollChanged+=(_,e)=>{if(managing&&pitch>0&&((int)(galleryScroll.VerticalOffset/pitch)!=lastRow||e.ViewportWidthChange!=0))DrawGallery();};panelRight.Children.Add(viewport);
 resizeDelay?.Stop();resizeDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(110)};resizeDelay.Tick+=(_,_)=>{resizeDelay.Stop();if(managing)DrawGallery();};
 void Resize(){resizeDelay.Stop();resizeDelay.Start();}
 viewport.SizeChanged+=(_,e)=>{if(e.PreviousSize.Width==0&&managing)DrawGallery();else Resize();};size.ValueChanged+=(_,_)=>{cfg.ThumbSize=(int)size.Value;Resize();};
 return Inspect(panelRight);}
 int collection;void Refilter(){galleryScroll.ScrollToTop();anchor=-1;selection.Clear();ReloadGallery();}
 void ReloadGallery(){
 if(!managing)return;
 folderTag.IsEnabled=active!=null;
 photoTitle.Text=collection>0?(collection==1?"Избранное":"Исключённые"):active?.Title??"Референсы";photoTitle.ToolTip=active?.Path;
 if(active==null)photoTags.Text="";else TagText(photoTags,FolderMask(active.Path));
 string q=fileSearch.Text.Trim();
 List<string> all;
 if(collection>0)all=collection==1?cfg.Star:cfg.Block;
 else if(active==null)all=new();
 else if(!includeChildren||active.Children.Count==0)all=active.Files;
 else{all=new(active.Count);active.Collect(all);}
 bool filtered=untagged||(wanted|required|missing)!=0;if(q==""&&!filtered)results=all;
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
 if(e.Key==Key.Escape){Save();Home();e.Handled=true;return;}
 if(Keyboard.FocusedElement is TextBox)return;
 if(e.Key==Key.Z&&Keyboard.Modifiers.HasFlag(ModifierKeys.Control))UndoBatch();else if(e.Key==Key.A&&Keyboard.Modifiers.HasFlag(ModifierKeys.Control))AllPhotos();
 else if(e.Key==Key.PageDown)MovePage(1);
 else if(e.Key==Key.PageUp)MovePage(-1);
 else if(e.Key==Key.T)Batch();
 else if(e.Key==Key.Space&&anchor>=0&&anchor<results.Count)PreviewPhoto(anchor);
 else return;e.Handled=true;}
 void MovePage(int delta){galleryScroll.ScrollToVerticalOffset(galleryScroll.VerticalOffset+delta*galleryScroll.ViewportHeight);}
 void AllPhotos(){folderTargets=null;brushMode=false;selection.UnionWith(results);Highlights();}
 void SelectOne(int index,bool range){folderTargets=null;
 if(range&&anchor>=0&&anchor<results.Count){for(int i=Math.Min(anchor,index);i<=Math.Max(anchor,index);i++)selection.Add(results[i]);}
 else if(!selection.Add(results[index]))selection.Remove(results[index]);anchor=index;Highlights();}
 void Highlights(){PaintInspector();
 foreach(var item in visible){bool stamped=brushMode&&CI.Equals(item.Key,stampedPath);bool painted=brushMode&&paintMask!=0&&(Effective(item.Key)&paintMask)==paintMask;bool on=selection.Contains(item.Key);item.Value.tile.BorderBrush=stamped?accent:on?accent:Brushes.Transparent;
 item.Value.tick.Background=accent;((TextBlock)item.Value.tick.Child).Text=stamped?(stampAdded?"✓ +":"−"):"✓";item.Value.tick.Visibility=on||stamped||painted?Visibility.Visible:Visibility.Hidden;}
 location.IsEnabled=selection.Count==1||selection.Count==0&&active!=null;restorePhoto.IsEnabled=selection.Count>0;selectedText.Text=$"Выбрано: {selection.Count}";editBatch.IsEnabled=true;editBatch.Opacity=1;clearBatch.IsEnabled=selection.Count>0;clearBatch.Opacity=selection.Count>0?1:.45;}
 void DrawGallery(){
 int id=++galleryEpoch;visible.Clear();tiles.Children.Clear();
 while(viewport.Children.Count>1)viewport.Children.RemoveAt(1);
 double width=Math.Max(30,viewport.ActualWidth-22);
 int n=Math.Max(1,(int)(width/cfg.ThumbSize));pitch=Math.Ceiling(width/n)+35;
 int rows=(results.Count+n-1)/n;surface.Height=rows*pitch;
 lastRow=(int)(galleryScroll.VerticalOffset/pitch);
 int first=Math.Clamp(lastRow-1,0,Math.Max(0,rows-1));
 int m=Math.Max(1,Math.Min(rows-first,(int)Math.Ceiling(viewport.ActualHeight/pitch)+3));
 tiles.Columns=n;tiles.Rows=m;tiles.Width=width;tiles.Height=m*pitch;Canvas.SetTop(tiles,first*pitch);capacity=n*m;
 int start=first*n,end=Math.Min(start+capacity,results.Count);
 pageText.Text=$"{results.Count:N0} фото";
  if(end==0){var msg=T(collection>0?"Нет подходящих фотографий":active==null?"Добавь папку с фотографиями":busy.Contains(active.Root.Id)?"Индексация…":"Нет подходящих фотографий",15,muted);msg.HorizontalAlignment=HorizontalAlignment.Center;viewport.Children.Add(msg);}
 for(int j=start;j<end;j++){
 int index=j;string f=results[j];var img=new Image{Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(2)};
 var cell=new DockPanel();var label=Single(Path.GetFileName(f),12);label.Margin=new Thickness(4,3,4,2);
 var tag=Single("",11,muted);TagText(tag,Effective(f));tag.Margin=new Thickness(4,0,4,4);
 Put(cell,Col(label,tag),Dock.Bottom);
 var area=new Grid();var placeholder=T("…",15,muted);placeholder.HorizontalAlignment=HorizontalAlignment.Center;area.Children.Add(placeholder);area.Children.Add(img);
 var check=new Border{Child=T("✓",12,"#111214"),Background=accent,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,CornerRadius=new CornerRadius(4),Margin=new Thickness(4)};
 area.Children.Add(check);cell.Children.Add(area);
 var tile=new Border{Child=cell,BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(7),Margin=new Thickness(3),Background=Ink("#2B2C2F"),Cursor=Cursors.Hand,ToolTip=f+"\n"+Summary(Effective(f))};
 tile.MouseLeftButtonDown+=(_,e)=>{if(brushMode){e.Handled=true;if(paintMask!=0)Stamp(f);else Info("Выбери теги для кисти справа.");return;}folderTargets=null;tile.Focusable=true;tile.Focus();if(e.ClickCount==2){SelectOne(index,false);PreviewPhoto(index);return;}SelectOne(index,Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));e.Handled=true;};
 tile.MouseRightButtonUp+=(_,e)=>{e.Handled=true;PhotoMenu(index);};visible[f]=(tile,check);tiles.Children.Add(tile);LoadThumb(f,id,img,placeholder);}
 Highlights();}
 async void LoadThumb(string f,int id,Image image,TextBlock placeholder){
 if(small.TryGetValue(f,out var cached)){image.Source=cached;placeholder.Text="";return;}
 await Task.Delay(65);if(id!=galleryEpoch||!managing)return;
 await thumbs.WaitAsync();try{if(id!=galleryEpoch||!managing)return;var bmp=await Task.Run(()=>Data.Decode(f,288));
 if(!small.ContainsKey(f)){while(order.Count>=180)small.Remove(order.Dequeue());order.Enqueue(f);small[f]=bmp;}
 if(id==galleryEpoch){image.Source=bmp;placeholder.Text="";}}
 catch{placeholder.Text="Недоступно";}finally{thumbs.Release();}}
 void PreviewPhoto(int i){
 var w=Dialog("Просмотр",780,780);var img=new Image{Stretch=Stretch.Uniform};var title=Single("");var tags=T("",13,mint);Button pick=null;pick=Small("",()=>{SelectOne(i,false);ShowMark();},true);
 void ShowMark(){pick.Content=selection.Contains(results[i])?"Снять выбор":"Выбрать";}
 int token=0;async void Load(int change){i=Math.Clamp(i+change,0,results.Count-1);string path=results[i];int id=++token;title.Text=Path.GetFileName(path);TagText(tags,Effective(path));ShowMark();img.Source=small.GetValueOrDefault(path);
 try{var b=await Task.Run(()=>Data.Decode(path,1400));if(id==token)img.Source=b;}catch{if(id==token)tags.Text="Не удалось загрузить фото";}}
 var dock=new DockPanel();Put(dock,Col(title,tags),Dock.Top);Put(dock,Row(Small("‹",()=>Load(-1)),pick,Small("›",()=>Load(1)),Small("Теги",()=>{EditTags(results[i],false,w);Load(0);}),Small("Папка",()=>Reveal(results[i])),Small("Готово",w.Close)),Dock.Bottom);dock.Children.Add(img);w.Content=dock;
 w.PreviewKeyDown+=(_,e)=>{switch(e.Key){case Key.Left:Load(-1);break;case Key.Right:Load(1);break;case Key.Space:SelectOne(i,false);ShowMark();break;case Key.Escape:w.Close();break;default:return;}e.Handled=true;};Load(0);w.ShowDialog();ReloadGallery();}
 void UndoBatch(){stampStatus=stampedPath=null;if(undo==null){Info("Нет групповой правки для отмены.");return;}foreach(var p in undo){if(p.Value==0)cfg.Tags.Remove(p.Key);else cfg.Tags[p.Key]=p.Value;}undo=null;resolved.Clear();Save();if(collection==0)Rows();ReloadGallery();}
 void ApplyBatch(Mask add,Mask remove,string[] targets=null){
 undo=new(CI);
 foreach(var f in targets??selection.ToArray()){var rule=cfg.Tags.GetValueOrDefault(f);undo[f]=rule;
 rule=(rule&~remove)|RemoveBits(remove);
 foreach(int i in SetBits(add&activeBits)){Mask bit=Bit(i);rule=(rule&~conflicts[i]&~RemoveBits(bit))|bit;}
 if(rule==0)cfg.Tags.Remove(f);else cfg.Tags[f]=rule;}
 resolved.Clear();Save();if(targets==null){selection.Clear();anchor=-1;}if(collection==0&&folderTargets!=null)Rows();ReloadGallery();}
 void Batch()=>InspectTags();

}
