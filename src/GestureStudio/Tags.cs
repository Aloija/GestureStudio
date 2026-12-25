partial class Studio{
 static readonly SolidColorBrush accent=new(),contrast=new(),accentText=new();
 void Accent(string hex){
 var c=(Color)ColorConverter.ConvertFromString(hex);cfg.Accent=hex;accent.Color=c;Application.Current.Resources["AccentBrush"]=new SolidColorBrush(c);
 double light=.299*c.R+.587*c.G+.114*c.B;
 contrast.Color=light<143?Colors.White:Color.FromRgb(25,27,30);
 accentText.Color=!string.IsNullOrEmpty(cfg.TextAccent)?Rgb(cfg.TextAccent):Light(baseTone)?Color.FromRgb((byte)(c.R*.44),(byte)(c.G*.44),(byte)(c.B*.44)):light<130?Color.FromRgb((byte)(135+c.R*.45),(byte)(135+c.G*.45),(byte)(135+c.B*.45)):c;
 }
 static Mask RemoveBits(Mask bits)=>(bits&AllTags)<<SlotCount;
 static Mask CycleTag(Mask rule,int i,bool assigned,bool excluded){
  var bit=Bit(i);
  rule&=~(bit|RemoveBits(bit));
  if(excluded)return rule;
  return assigned?rule|RemoveBits(bit):(rule&~conflicts[i])|bit;
 }
 static Mask RuleOff(Mask rule)=>(rule>>SlotCount)&AllTags;
 static Mask RuleOn(Mask rule)=>rule&AllTags&activeBits;
 void Migrate(){
 BuildTaxonomy();
 if(cfg.TagVersion<5){
 int version=cfg.TagVersion;
 if(cfg.Tags.Count>0&&File.Exists(Data.FileOf("settings"))&&!File.Exists(Data.FileOf("before-v7")))File.Copy(Data.FileOf("settings"),Data.FileOf("before-v7"));
 foreach(var key in cfg.Tags.Keys.ToArray())cfg.Tags[key]=MergeObsoleteRule(UpgradeRule(cfg.Tags[key],version));
 if(version<=2&&(cfg.Filter&8192)!=0)cfg.Filter&=~(Mask)96;
 cfg.Filter=MergeObsolete(cfg.Filter);cfg.Deny=MergeObsolete(cfg.Deny)&~cfg.Filter;foreach(var pair in cfg.Filters.Values){if(pair.Length>0)pair[0]=MergeObsolete(pair[0]);if(pair.Length>1)pair[1]=MergeObsolete(pair[1])&~pair[0];}if(File.Exists(Data.FileOf("run"))){try{var r=Data.Read<Run>("run");if(r.TagMask.HasValue)r.TagMask=MergeObsolete(r.TagMask.Value);if(r.Deny.HasValue)r.Deny=MergeObsolete(r.Deny.Value)&~(r.TagMask??0);Data.Write("run",r);}catch{}}cfg.TagVersion=5;}
 MigrateFilters();foreach(var f in cfg.Folders)f.Choices=new(f.Choices,StringComparer.OrdinalIgnoreCase);}
 static Mask Toggle(Mask mask,int i)=> (mask&Bit(i))!=0?mask&~Bit(i):(mask&~conflicts[i])|Bit(i);
 static Mask Apply(Mask inherited,Mask rule){
 if(rule==0)return inherited;
 Mask result=inherited&~RuleOff(rule);
 foreach(int i in SetBits(RuleOn(rule)))result=(result&~conflicts[i])|Bit(i);
 if((result&Bit(3))==0)result&=~costumeBits;
 return result;}
 Dictionary<string,Mask> resolved=new(StringComparer.OrdinalIgnoreCase);
 Mask FolderMask(string dir){
 if(string.IsNullOrEmpty(dir))return 0;
 if(resolved.TryGetValue(dir,out Mask value))return value;
 return resolved[dir]=Apply(FolderMask(Path.GetDirectoryName(dir)),cfg.Tags.GetValueOrDefault(dir));}
 Mask Effective(string file)=>Apply(FolderMask(Path.GetDirectoryName(file)),cfg.Tags.GetValueOrDefault(file));
 void FilterTags(HashSet<string> files,Mask mask,Mask deny=default,Dictionary<int,FilterClause> tabs=null){if((mask|deny)!=0)files.RemoveWhere(f=>!MatchesFilter(Effective(f),mask,deny,tabs));}
 string FilterName(){
 var selected=cfg.Filter&subjectBits;if(selected==0)return cfg.Deny==0?(cfg.Filter==0?"Фильтр по тегам":Summary(cfg.Filter)):(cfg.Filter==0?"":Summary(cfg.Filter)+"  ·  ")+"Исключить — "+Summary(cfg.Deny);
 var parts=new List<string>();foreach(int i in groups[0].Where(i=>(selected&Bit(i))!=0)){var c=MainClause(i);parts.Add(names[i]+(c.Include==0?"":": "+Summary(c.Include))+(c.Exclude==0?"":" − "+Summary(c.Exclude))+Conditions(c));}
 return string.Join("  |  ",parts)+(cfg.Deny==0?"":"  |  Исключить — "+Summary(cfg.Deny));}

 void TagTextFilter(){if(filterLabel==null)return;filterLabel.Text=FilterName();if((cfg.Filter&subjectBits)==0){if(cfg.Filter!=0)TagText(filterLabel,cfg.Filter);else if(cfg.Deny!=0)filterLabel.Text="";if(cfg.Deny!=0){if(cfg.Filter!=0)filterLabel.Inlines.Add(new System.Windows.Documents.Run("  |  "){Foreground=Surface(muted)});filterLabel.Inlines.Add(new System.Windows.Documents.Run(Summary(cfg.Deny)){Foreground=Surface(muted),TextDecorations=TextDecorations.Strikethrough});}}else{
 filterLabel.Inlines.Clear();bool first=true;foreach(int i in groups[0].Where(i=>(cfg.Filter&Bit(i))!=0)){if(!first)filterLabel.Inlines.Add(new System.Windows.Documents.Run("  |  "){Foreground=Surface(muted)});first=false;filterLabel.Inlines.Add(new System.Windows.Documents.Run(names[i]){Foreground=accentText,FontWeight=FontWeights.SemiBold});var c=MainClause(i);if(c.Include!=0)filterLabel.Inlines.Add(new System.Windows.Documents.Run(": "+Summary(c.Include)){Foreground=Surface(muted)});if(c.Exclude!=0)filterLabel.Inlines.Add(new System.Windows.Documents.Run(" · "+Summary(c.Exclude)){Foreground=Surface(muted),TextDecorations=TextDecorations.Strikethrough});if((c.Required|c.Missing)!=0)filterLabel.Inlines.Add(new System.Windows.Documents.Run(Conditions(c)));}
 if(cfg.Deny!=0)filterLabel.Inlines.Add(new System.Windows.Documents.Run("  |  "+Summary(cfg.Deny)){Foreground=Surface(muted),TextDecorations=TextDecorations.Strikethrough});}filterLabel.ToolTip=FilterName();}
 Grid sessionLayer; Action closeDraft;Border draftCard;
 static bool InsideTagPanel(UIElement panel,DependencyObject source){
  while(source is ContentElement content)
   source=ContentOperations.GetParent(content)??(content as FrameworkContentElement)?.Parent;
  return panel!=null&&source is Visual&&(panel==source||panel.IsAncestorOf(source));
 }
 void DismissTagsOutside(object sender,MouseButtonEventArgs e){
  if(e.ChangedButton!=MouseButton.Left||e.OriginalSource is not DependencyObject source)return;
  bool Inside(UIElement element)=>InsideTagPanel(element,source);
  if(closeDraft!=null&&draftCard!=null&&shell.IsAncestorOf(draftCard)){
   if(!Inside(draftCard)){e.Handled=true;closeDraft();}
   return;
  }
  if(collection==0||inspector?.Visibility!=Visibility.Visible||filtering||!shell.IsAncestorOf(inspector))return;
  if(Inside(inspector)||Inside(grip)||Inside(folderTag)||brushMode&&Inside(viewport))return;
  CloseInspector();
 }
 void TagCurrent(){
  if(closeDraft!=null)return;
  if(loading||current==null||run==null||run.Phase==3)return;
  bool resume=!paused;var session=run;paused=true;Tick();
  EditTags(current,false,null,()=>{if(resume&&run==session&&WindowState!=WindowState.Minimized){paused=false;watch.Restart();Tick();}});
 }
 void EditTags(string path,bool folder,Window owner=null,Action finished=null,PhotoContext menu=null){
  var host=owner??this;
  bool inline=menu==null&&owner==null&&run!=null&&sessionLayer!=null;
  var layer=sessionLayer;
  var blocker=new Grid{Background=Brushes.Transparent};
  var popup=new System.Windows.Controls.Primitives.Popup{StaysOpen=false,AllowsTransparency=true,PlacementTarget=(UIElement)host.Content,
   Placement=System.Windows.Controls.Primitives.PlacementMode.Relative,HorizontalOffset=Math.Max(0,host.ActualWidth-368),VerticalOffset=44};
  var body=new DockPanel{Focusable=true,Width=338,Height=Math.Max(220,Math.Min(710,host.ActualHeight-94))};
  var targets=menu?.Files??new[]{path};
  if(menu!=null){
   body.Width=Math.Min(386,SystemParameters.WorkArea.Width-26);
   body.Height=double.NaN;body.MaxHeight=Math.Min(Math.Clamp(host.ActualHeight-30,480,635),SystemParameters.WorkArea.Height*.72);
   popup.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;
   popup.HorizontalOffset=popup.VerticalOffset=0;
  }
  var pending=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};
  void Flush(){if(pending.IsEnabled){pending.Stop();Save();}}
  pending.Tick+=(_,_)=>Flush();
  void ClosePanel(){
   Flush();
   if(!inline){popup.IsOpen=false;return;}
   if(!layer.Children.Contains(blocker))return;
   layer.Children.Remove(blocker);closeDraft=null;draftCard=null;layer.Children[0].IsEnabled=true;
   Focus();finished?.Invoke();
  }
  var panel=new TagPanelState();var title=new DockPanel();
  Put(title,Small("×",ClosePanel),Dock.Right);if(menu==null)Put(title,T("Разметка",16),Dock.Left);
  title.Children.Add(Single(targets.Length>1?$"Выбрано фото: {targets.Length}":Path.GetFileName(path),13,muted));Put(body,title,Dock.Top);
  if(menu!=null)PhotoActions(body,path,menu,ClosePanel);
  void Change(Func<Mask,Mask> change){
   var prior=new Dictionary<string,Mask>(CI);
   foreach(var file in targets){
    var rule=cfg.Tags.GetValueOrDefault(file);var next=change(rule);
    if(next==rule)continue;
    prior[file]=rule;
    if(next==0)cfg.Tags.Remove(file);else cfg.Tags[file]=next;
   }
   if(prior.Count==0)return;
   undo=prior;resolved.Clear();pending.Stop();pending.Start();Paint();
  }
  void Paint(){
   Mask effective=0,common=AllTags,local=0,off=0,allLocal=AllTags,allOff=AllTags;
   foreach(var file in targets){
    var active=Effective(file);var rule=cfg.Tags.GetValueOrDefault(file);
    effective|=active;common&=active;local|=RuleOn(rule);off|=RuleOff(rule);
    allLocal&=RuleOn(rule);allOff&=RuleOff(rule);
   }
   TagGroups(panel,effective,local|off,common,i=>{
    var bit=Bit(i);bool on=(common&bit)!=0;
    var b=TagButton(i,()=>{
     Change(rule=>CycleTag(rule,i,(allLocal&bit)!=0,(allOff&bit)!=0));
    });
    bool inherited=on&&(local&bit)==0;
    Mark(b,on&&!inherited);
    if(inherited)b.ToolTip=targets.Length==1?OriginOf(path,i):"Унаследован";
    else if(!on&&(effective&bit)!=0){b.ToolTip="Есть у части выделенных";Mark(b,true);b.Opacity=.6;}
    else if((off&bit)!=0)b.ToolTip="Снят вручную · нажми, чтобы сбросить";
    else if(on)b.ToolTip="Назначен вручную · нажми, чтобы снять";
    if((effective&bit)==0&&(off&bit)!=0)((TextBlock)((WrapPanel)b.Content).Children[1]).TextDecorations=TextDecorations.Strikethrough;
    return new Border{Child=b,BorderThickness=new Thickness(1),BorderBrush=inherited?accent:Brushes.Transparent,CornerRadius=new CornerRadius(6)};
   },Paint);
  }
  panel.Favorites=SlimScroll(null);panel.Favorites.MaxHeight=menu!=null&&body.MaxHeight<525?54:96;Put(body,panel.Favorites,Dock.Top);
  Put(body,Row(Small("Наследовать",()=>Change(_=>0)),Small("Без тегов",()=>Change(_=>RemoveBits(AllTags)))),Dock.Bottom);
  body.Children.Add(SlimScroll(panel.Rows));Paint();
  if(inline){
   body.Height=double.NaN;
   var card=draftCard=MenuPanel(body);card.HorizontalAlignment=HorizontalAlignment.Right;card.Margin=new Thickness(6,2,6,6);
   blocker.Children.Add(card);layer.Children[0].IsEnabled=false;layer.Children.Add(blocker);
   closeDraft=ClosePanel;body.Focus();return;
  }
  popup.Child=MenuPanel(body);
  if(menu!=null)photoPopup=popup;
  popup.Closed+=(_,_)=>{
   if(photoPopup==popup)photoPopup=null;
   try{Flush();menu?.Selected?.Invoke();}finally{finished?.Invoke();}
  };
  body.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;popup.IsOpen=false;}};
  popup.IsOpen=true;body.Focus();
 }
}
