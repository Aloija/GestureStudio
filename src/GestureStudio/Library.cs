partial class Studio{
 sealed class Branch{
 public string Path; public Folder Root; public Branch Parent; public int Count;
 public List<Branch> Children=new(); public List<string> Files=new();
 public void Collect(List<string> output,bool direct=true){if(direct||Enabled)output.AddRange(Files);foreach(var child in Children)child.Collect(output,false);}
 public string Key=>Root.Id+"|"+Path;
 public string Title=>System.IO.Path.GetFileName(Path) is string s&&s!=""?s:Path;
 public bool Enabled=>Root.IsOn(Path);
 public int Included=>(Enabled?Files.Count:0)+Children.Sum(c=>c.Included);
 public bool Mixed=>Children.Any(c=>c.Enabled!=Enabled||c.Mixed);
 public void Select(bool on){
 if(Parent==null){Root.Enabled=on;Root.OnlyChildren=false;Root.Deep=true;Root.Choices.Clear();return;}
 if(!Root.Enabled){Root.Enabled=true;Root.Deep=false;Root.OnlyChildren=true;}
 foreach(var p in Root.Choices.Keys.Where(k=>k.StartsWith(Path+"\\",StringComparison.OrdinalIgnoreCase)).ToArray())Root.Choices.Remove(p);
 Root.Choices[Path]=on;
 }
 }
 static Branch Tree(Folder f,string[] files,IEnumerable<string> dirs){
 var root=new Branch{Path=f.Path,Root=f};
 var all=new Dictionary<string,Branch>(StringComparer.OrdinalIgnoreCase){{f.Path,root}};
 string prefix=f.Path.TrimEnd('\\')+"\\";
 Branch AddDir(string path){
 if(string.IsNullOrEmpty(path))return root;if(all.TryGetValue(path,out var existing))return existing;
 if(!path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return root;
 var parent=AddDir(Path.GetDirectoryName(path));var node=new Branch{Path=path,Root=f,Parent=parent};parent.Children.Add(node);all[path]=node;return node;}
 foreach(var d in dirs)if(!f.Removed(d))AddDir(d);
 string last=null;Branch bucket=null;
 foreach(var p in files){var dir=Path.GetDirectoryName(p);if(last!=dir){last=dir;bucket=f.Hidden.Count>0&&f.Removed(dir)?null:AddDir(dir);}bucket?.Files.Add(p);}
 int Total(Branch b)=>b.Count=b.Files.Count+b.Children.Sum(Total);Total(root);
 foreach(var b in all.Values)b.Children.Sort((x,y)=>StringComparer.CurrentCultureIgnoreCase.Compare(x.Title,y.Title));return root;}
 readonly Dictionary<string,List<string>> directories=new();
 List<Branch> roots=new();HashSet<string> expanded=>cfg.ExpandedFolders;string pendingFolder;
 Branch active;bool managing;StackPanel treePanel;ScrollViewer treeView;TextBox treeSearch;TextBlock treeInfo;
 static readonly StringComparer CI=StringComparer.OrdinalIgnoreCase;
 static bool Has(string s,string text)=>s.Contains(text,StringComparison.CurrentCultureIgnoreCase);
 static void Put(DockPanel parent,UIElement child,Dock side){DockPanel.SetDock(child,side);parent.Children.Add(child);}
 static TextBlock Single(string s,int size=14,string color="#F1F3F6"){var t=T(s,size,color);t.TextWrapping=TextWrapping.NoWrap;t.TextTrimming=TextTrimming.CharacterEllipsis;t.ToolTip=s;return t;}
 Button foldAll;Action switchTree;
 void UpdateFoldButton(){
  bool open=roots.SelectMany(Flatten).Any(n=>n.Children.Count>0&&!expanded.Contains(n.Key));
  foldAll.Content=Glyph(foldAll,open?"expandAll":"collapseAll",18);
  foldAll.ToolTip=open?"Развернуть всё":"Свернуть всё";
  foldAll.IsEnabled=roots.Any(x=>x.Children.Count>0);
 }
 void FoldTree(){
  var branches=roots.SelectMany(Flatten).Where(n=>n.Children.Count>0).Select(n=>n.Key).ToArray();
  bool open=branches.Any(k=>!expanded.Contains(k));expanded.Clear();if(open)expanded.UnionWith(branches);
  treeSearch.Clear();Rows();treeView.ScrollToTop();
 }
 void Manage(){
 Capture();collection=0;selectedDirs.Clear();dirAnchor=null;managing=true;galleryEpoch++;selection.Clear();active=null;pendingFolder=cfg.LastFolder;treePanel=Col();treeView=SlimScroll(treePanel);
 treeView.ScrollChanged+=(sender,e)=>{if(sender==treeView&&managing&&collection==0&&e.OriginalSource==treeView)PaintRows(false);};
 treeSearch=Box("",160);treeSearch.ToolTip="Поиск по названию или тегам папки";treeSearch.TextChanged+=(_,_)=>Rows();
 treeInfo=T("",12,muted);
 var left=new DockPanel{Margin=new Thickness(9)};
var treeHead=new DockPanel();Put(treeHead,I("plus","Добавить папку",Browse),Dock.Right);foldAll=I("expandAll","Развернуть всё",FoldTree);Put(treeHead,foldAll,Dock.Right);var auto=I("autoTag","Авторазметка по названиям",AutoTagLibrary);auto.Width=30;auto.Margin=new Thickness(1);Put(treeHead,auto,Dock.Right);treeHead.Children.Add(Single("Библиотека",14));Put(left,treeHead,Dock.Top);
 Put(left,Row(T("Поиск",13,muted),treeSearch),Dock.Top);Put(left,IndexMeter(),Dock.Top);Put(left,treeInfo,Dock.Bottom);left.Children.Add(treeView);
var header=Navigation(1);
 var columns=new Grid{Background=Brushes.Transparent};
 var body=new DockPanel{Background=Brushes.Transparent};
 body.MouseLeftButtonDown+=(_,e)=>{
  if(selection.Count==0||e.OriginalSource is not DependencyObject source||InsideTagPanel(inspector,source))return;
  if(source==viewport||source==surface||source==tiles||source==galleryScroll||source==treeView||
     source==body||source==columns||source is ScrollContentPresenter)ClearPhotoSelection();
 };
 columns.ColumnDefinitions.Add(new(){Width=new GridLength(cfg.PanelWidth),MinWidth=245});columns.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star),MinWidth=398});
 var side=new Border{Child=left,Background=Surface("#2D2E31"),CornerRadius=new CornerRadius(10),Margin=new Thickness(10,0,2,10)};
 columns.Children.Add(side);var splitter=new GridSplitter{Width=6,Background=Surface("#44464A"),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Stretch,ResizeDirection=GridResizeDirection.Columns,ResizeBehavior=GridResizeBehavior.CurrentAndNext,Cursor=Cursors.SizeWE};splitter.DragCompleted+=(_,_)=>{cfg.PanelWidth=columns.ColumnDefinitions[0].ActualWidth;Save();};columns.Children.Add(splitter);Grid slot=null;switchTree=()=>{
  var col=columns.ColumnDefinitions[0];col.MinWidth=cfg.HideTree?0:245;col.Width=new GridLength(cfg.HideTree?0:cfg.PanelWidth);
  side.Visibility=splitter.Visibility=cfg.HideTree?Visibility.Collapsed:Visibility.Visible;Fit();
 };
 var right=Gallery();Grid.SetColumn(right,1);columns.Children.Add(right);
 var adapt=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=columns};slot=new Grid{Children={adapt}};var shelf=Inspect(slot);
 void Fit(){columns.Width=Math.Max(cfg.HideTree?480:730,slot.ActualWidth-2);columns.ColumnDefinitions[0].MaxWidth=columns.Width-405;columns.Height=Math.Max(295,slot.ActualHeight-2);}
 switchTree();slot.SizeChanged+=(_,_)=>Fit();Fit();body.Children.Add(shelf);
Page(body,header);BuildTree();if(!cfg.HideTags)Batch();
 foreach(var f in cfg.Folders.ToArray())if(!cache.ContainsKey(f.Id)&&File.Exists(Data.Index(f)))Index(f,false);
 }
 static IEnumerable<Branch> Flatten(Branch node){yield return node;foreach(var c in node.Children)foreach(var sub in Flatten(c))yield return sub;}
 void BuildTree(){
 if(collection>0)return;var previous=active?.Key;
 roots=cfg.Folders.Select(f=>Tree(f,cache.GetValueOrDefault(f.Id)??Array.Empty<string>(),directories.GetValueOrDefault(f.Id)??new())).ToList();
 var wanted=pendingFolder??previous;
 active=roots.SelectMany(Flatten).FirstOrDefault(n=>CI.Equals(n.Key,wanted));
 bool restored=pendingFolder!=null&&active!=null;
 if(restored||string.IsNullOrEmpty(wanted)||!roots.Any(r=>wanted.StartsWith(r.Root.Id+"|",StringComparison.OrdinalIgnoreCase)))pendingFolder=null;
 active??=roots.FirstOrDefault();
 if(restored){
  dirAnchor=active.Key;selectedDirs.Clear();selectedDirs.Add(active.Key);
  if(folderTargets!=null&&!brushMode&&selection.Count==0)folderTargets=new[]{active.Path};
 }
 if(active?.Key!=previous){selection.Clear();galleryScroll.ScrollToTop();anchor=-1;}
 Rows();ReloadGallery();
 if(restored){
  if(offsets.ContainsKey(active.Key))RestorePosition();
  else{
   var target=active;
   Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
    if(!managing||collection!=0||active!=target)return;
    int index=shownDirs.IndexOf(target);
    if(index>=0&&index*RowHeight>=treeView.ViewportHeight)treeView.ScrollToVerticalOffset(Math.Max(0,index*RowHeight-treeView.ViewportHeight/2));
   }));
  }
 }
 }
 int RowHeight=>cfg.FolderLabels?54:38;
 int rowStart,rowEnd;
 List<int> depths=new();
 readonly Dictionary<Branch,(Border box,TextBlock text)> drawn=new();
 void HighlightDirs(){
 foreach(var (n,item) in drawn){
 item.box.Background=n==active?Surface("#39434E"):selectedDirs.Contains(n.Key)?Surface("#414347"):Brushes.Transparent;
 item.text.Foreground=n==active?accentText:Surface("#FFFFFF");
 item.text.FontWeight=n==active?FontWeights.SemiBold:FontWeights.Normal;}
 treeInfo.Text=selectedDirs.Count>1?"Выбрано папок: "+selectedDirs.Count:$"Папок: {roots.SelectMany(Flatten).Count()}   ·   Галочка — в сессию";}
 void Rows(){
 if(!managing||collection>0)return;UpdateFoldButton();double off=treeView.VerticalOffset;depths.Clear();shownDirs.Clear();var search=treeSearch.Text.Trim();
 treeInfo.Text=$"Папок: {roots.SelectMany(Flatten).Count()}   ·   Галочка — в сессию";
 bool Hit(Branch n)=>Has(n.Title,search)||Has(Summary(FolderMask(n.Path)),search)||n.Children.Any(Hit);
 void AddRow(Branch n,int level){
 if(search!=""&&!Hit(n))return;
 shownDirs.Add(n);depths.Add(level);
 if(search!=""||expanded.Contains(n.Key))foreach(var c in n.Children)AddRow(c,level+1);}
 foreach(var root in roots)AddRow(root,0);
 PaintRows(true);treeView.ScrollToVerticalOffset(off);}
 void PaintRows(bool force){
 int size=Math.Max(12,(int)Math.Ceiling(treeView.ViewportHeight/RowHeight)+1);
 int first=Math.Clamp((int)(treeView.VerticalOffset/RowHeight),0,Math.Max(0,shownDirs.Count-size));
 if(!force&&first>=rowStart&&Math.Min(shownDirs.Count,first+size)<=rowEnd)return;
 rowStart=Math.Max(0,first-10);rowEnd=Math.Min(shownDirs.Count,first+size+10);
 treePanel.Children.Clear();drawn.Clear();
 treePanel.Children.Add(new Border{Height=rowStart*RowHeight});
 for(int i=rowStart;i<rowEnd;i++){
 var n=shownDirs[i];var level=depths[i];var row=new DockPanel{Margin=new Thickness(0,1,1,1)};
 var arrow=B(n.Children.Count==0?"":expanded.Contains(n.Key)||treeSearch.Text.Trim()!=""?"⌄":"›",()=>{if(!expanded.Add(n.Key))expanded.Remove(n.Key);Rows();});
 arrow.Width=18;arrow.Margin=new Thickness(Math.Min(62,level*13),0,0,0);arrow.Background=Brushes.Transparent;arrow.Padding=new Thickness(0);arrow.FontSize=17;arrow.IsEnabled=n.Children.Count!=0;row.Children.Add(arrow);
 bool mixed=n.Mixed;var mark=B("",()=>{n.Select(mixed||!n.Enabled);if(n.Root.Enabled&&!cache.ContainsKey(n.Root.Id))Index(n.Root,false);Save();UpdateCount();Rows();anchor=-1;ReloadGallery();});
 mark.Content=new Border{Width=17,Height=17,CornerRadius=new CornerRadius(4),BorderThickness=new Thickness(1),BorderBrush=n.Enabled||mixed?accent:Surface("#767980"),Background=n.Enabled||mixed?accent:Brushes.Transparent,Child=mixed||n.Enabled?Glyph(mark,mixed?"minus":"check",14):null};
 mark.ToolTip="Включить в практику вместе с подпапками";mark.Foreground=contrast;mark.Padding=new Thickness(0);mark.Margin=new Thickness(3);mark.Background=Brushes.Transparent;row.Children.Add(mark);
 var count=T(mixed?$"{n.Included:N0} / {n.Count:N0}":n.Count.ToString("N0"),12,muted);count.ToolTip="В сессии из этой папки: "+n.Included+" из "+n.Count;Put(row,count,Dock.Right);
 var title=Single((offline.Contains(n.Path)?"○  ":"")+n.Title,14,n==active?mint:"#F3F4F6");title.FontWeight=n==active?FontWeights.SemiBold:FontWeights.Normal;title.ToolTip=offline.Contains(n.Path)?"Нет связи · "+n.Path:n.Path;
 var label=Col(title);Mask mask=FolderMask(n.Path);if(cfg.FolderLabels&&mask!=0){var tags=Single("",11,muted);TagText(tags,mask);tags.Margin=new Thickness(7,0,4,5);label.Children.Add(tags);}
 var click=new Border{Child=label,Cursor=Cursors.Hand,Background=Brushes.Transparent};
 click.MouseLeftButtonUp+=(_,e)=>{e.Handled=true;ChooseDir(n,Keyboard.Modifiers);};
 row.MouseRightButtonUp+=(_,e)=>{e.Handled=true;DirMenu(n);};
 row.Children.Add(click);var box=new Border{Child=row,Height=RowHeight,Background=Brushes.Transparent,CornerRadius=new CornerRadius(6),ToolTip=n.Path};
 drawn[n]=(box,title);treePanel.Children.Add(box);}
 treePanel.Children.Add(new Border{Height=(shownDirs.Count-rowEnd)*RowHeight});HighlightDirs();
 if(roots.Count==0)treePanel.Children.Add(T("Добавь папку с референсами или перетащи её сюда.",14,muted));
 }
 void RootOptions(Folder f){
 var pop=new System.Windows.Controls.Primitives.Popup{Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint,StaysOpen=false,AllowsTransparency=true};
 Button ActionButton(string name,Action a)=>B(name,()=>{pop.IsOpen=false;a();});
 var body=Card(Single(f.Path,13,muted),ActionButton("Обновить индекс",()=>Index(f,true)),ActionButton("Сменить путь",()=>MoveRoot(f)),ActionButton("Только верхний уровень",()=>{f.Enabled=true;f.OnlyChildren=false;f.Deep=false;f.Choices.Clear();Save();Refresh();}),
 ActionButton("Убрать источник целиком",()=>RemoveBranches(new[]{roots.First(x=>x.Root==f)})));body.Width=274;pop.Child=body;pop.IsOpen=true;}
}
