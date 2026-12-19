partial class Studio{
 static readonly SolidColorBrush accent=new(),contrast=new(),accentText=new();
 void Accent(string hex){
 var c=(Color)ColorConverter.ConvertFromString(hex);cfg.Accent=hex;accent.Color=c;Application.Current.Resources["AccentBrush"]=new SolidColorBrush(c);
 double light=.299*c.R+.587*c.G+.114*c.B;
 contrast.Color=light<143?Colors.White:Color.FromRgb(25,27,30);
 accentText.Color=light<130?Color.FromRgb((byte)(135+c.R*.45),(byte)(135+c.G*.45),(byte)(135+c.B*.45)):c;
 }
 static Mask RemoveBits(Mask bits)=>(bits&AllTags)<<SlotCount;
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
 var parts=new List<string>();foreach(int i in groups[0].Where(i=>(selected&Bit(i))!=0)){var c=MainClause(i);parts.Add(names[i]+(c.Include==0?"":": "+Summary(c.Include))+(c.Exclude==0?"":" − "+Summary(c.Exclude)));}
 return string.Join("  |  ",parts)+(cfg.Deny==0?"":"  |  Исключить — "+Summary(cfg.Deny));}
 StackPanel TagFilter(){
 var body=Col();int active=TabSubjects(cfg.Filter,cfg.Deny).FirstOrDefault(-1);var opened=new Dictionary<(int,int),bool>();
 var rows=Col();var tabs=Row();var root=Row();
 void Chip(Button b,int i,Mask positive,Mask negative){Mark(b,(positive&Bit(i))!=0);var txt=(TextBlock)((WrapPanel)b.Content).Children[1];txt.TextDecorations=(negative&Bit(i))!=0?TextDecorations.Strikethrough:null;if((negative&Bit(i))!=0)b.Foreground=Ink(muted);}
 void Changed(){Save();TagTextFilter();Paint();}
 void Paint(){
 root.Children.Clear();foreach(int i in groups[0]){var b=TagButton(i,()=>{Cycle(i);if((cfg.Filter&Bit(i))!=0)active=i;Changed();});Chip(b,i,cfg.Filter,cfg.Deny);root.Children.Add(b);}
 tabs.Children.Clear();rows.Children.Clear();var choices=TabSubjects(cfg.Filter,cfg.Deny);if(!choices.Contains(active))active=choices.FirstOrDefault(-1);
 foreach(int i in choices){var c=MainClause(i);var n=SetBits(CompatibleMask(i,c.Include|c.Exclude)).Count();var b=Small(names[i]+(n>0?" · "+n:""),()=>{active=i;Paint();},active==i);if(active!=i)b.Background=Ink(panel);tabs.Children.Add(b);}
 if(active<0)return;var clause=MainClause(active);
 int priority=0;
 foreach(int g in GroupOrder(active)){if(!GroupForTab(g,active,clause.Include))continue;
 var tags=groups[g].Where(i=>TagForSubject(i,active)).ToArray();if(tags.Length==0)continue;
 var r=Row();var key=(active,g);bool defaultOpen=priority++==0||((clause.Include|clause.Exclude)&CategoryBits(g))!=0;bool open=opened.GetValueOrDefault(key,defaultOpen);
 Button header=null;header=Small(category[g]+(open?"  ▾":"  ›"),()=>{opened[key]=!open;Paint();});header.Background=Ink(panel);
 if(((clause.Include|clause.Exclude)&CategoryBits(g))!=0)Mark(header,true);rows.Children.Add(header);
 if(!open)continue;
 foreach(int i in tags){var b=TagButton(i,()=>{Cycle(i,active);Changed();});Chip(b,i,clause.Include,clause.Exclude);r.Children.Add(b);}rows.Children.Add(r);}
 }
 var clear=B("Сбросить",()=>{cfg.Filter=cfg.Deny=0;cfg.SubjectFilters.Clear();opened.Clear();Changed();});clear.Padding=pad;
 var title=T("Выбрать → Исключить → Снять",15);title.FontWeight=FontWeights.SemiBold;
 body.Children.Add(Row(title,clear));body.Children.Add(TagSection(0,root));body.Children.Add(tabs);body.Children.Add(rows);Paint();return body;}
 void TagTextFilter(){if(filterLabel==null)return;filterLabel.Text=FilterName();if((cfg.Filter&subjectBits)==0){if(cfg.Filter!=0)TagText(filterLabel,cfg.Filter);else if(cfg.Deny!=0)filterLabel.Text="";if(cfg.Deny!=0){if(cfg.Filter!=0)filterLabel.Inlines.Add(new System.Windows.Documents.Run("  |  "){Foreground=Ink(muted)});filterLabel.Inlines.Add(new System.Windows.Documents.Run(Summary(cfg.Deny)){Foreground=Ink(muted),TextDecorations=TextDecorations.Strikethrough});}}else{
 filterLabel.Inlines.Clear();bool first=true;foreach(int i in groups[0].Where(i=>(cfg.Filter&Bit(i))!=0)){if(!first)filterLabel.Inlines.Add(new System.Windows.Documents.Run("  |  "){Foreground=Ink(muted)});first=false;filterLabel.Inlines.Add(new System.Windows.Documents.Run(names[i]){Foreground=accentText,FontWeight=FontWeights.SemiBold});var c=MainClause(i);if(c.Include!=0)filterLabel.Inlines.Add(new System.Windows.Documents.Run(": "+Summary(c.Include)){Foreground=Ink(muted)});if(c.Exclude!=0)filterLabel.Inlines.Add(new System.Windows.Documents.Run(" · "+Summary(c.Exclude)){Foreground=Ink(muted),TextDecorations=TextDecorations.Strikethrough});}
 if(cfg.Deny!=0)filterLabel.Inlines.Add(new System.Windows.Documents.Run("  |  "+Summary(cfg.Deny)){Foreground=Ink(muted),TextDecorations=TextDecorations.Strikethrough});}filterLabel.ToolTip=FilterName();}
 void TagCurrent(){
 if(loading||current==null||run==null||run.Phase==3)return;
 bool resume=!paused;paused=true;Tick();try{EditTags(current,false);}finally{if(resume){paused=false;watch.Restart();Tick();}}}
 void EditTags(string path,bool folder,Window owner=null){
 var w=Dialog(folder?"Теги папки":"Теги фотографии",600,folder?660:820);if(owner!=null)w.Owner=owner;
 Mask parent=FolderMask(Path.GetDirectoryName(path)),rule=cfg.Tags.GetValueOrDefault(path);
 var result=T("",15,mint);var rows=Col();var buttons=new Dictionary<int,Button>();var blocks=new List<FrameworkElement>();
 void Paint(){Mask mask=Apply(parent,rule);foreach(var item in buttons){int i=item.Key;Mark(item.Value,(mask&Bit(i))!=0);item.Value.Visibility=TagRelevant(i,mask,RuleOn(rule)|RuleOff(rule))?Visibility.Visible:Visibility.Collapsed;}TagText(result,mask);rows.Children.Clear();foreach(int g in EditorGroupOrder(mask)){blocks[g].Visibility=Relevant(g,mask,RuleOn(rule))?Visibility.Visible:Visibility.Collapsed;rows.Children.Add(blocks[g]);}}
 for(int g=0;g<groups.Length;g++){var row=Row();foreach(int i in groups[g]){var b=TagButton(i,()=>{
 Mask bit=Bit(i);bool selected=(Apply(parent,rule)&bit)!=0;
 if(selected)rule=(rule&~bit)|RemoveBits(bit);else rule=(rule&~conflicts[i]&~RemoveBits(bit))|bit;
 Paint();});buttons[i]=b;row.Children.Add(b);}var section=TagSection(g,row);blocks.Add(section);rows.Children.Add(section);}
 var dock=new DockPanel{Margin=new Thickness(14)};
 var heading=Col(T(w.Title,22),T(path,12,muted));
 if(!folder){var img=new Image{Height=115,Stretch=Stretch.Uniform};heading.Children.Add(img);img.Loaded+=async(_,_)=>{try{img.Source=await Task.Run(()=>Data.Decode(path,350));}catch{}};}if(folder)heading.Children.Add(T("Подпапки и фото наследуют эти теги. Их собственные исключения сохраняются.",13,muted));
 heading.Children.Add(T("От родительской папки: "+Summary(parent),13,muted));Put(dock,heading,Dock.Top);
 var footer=Col(result,Row(B("Наследовать всё",()=>{rule=0;Paint();}),B("Без тегов",()=>{rule=RemoveBits(AllTags);Paint();})),
 Row(B("Сохранить",()=>{if(!folder&&undo?.ContainsKey(path)==true)undo=null;if(rule==0)cfg.Tags.Remove(path);else cfg.Tags[path]=rule;resolved.Clear();Save();w.Close();if(folder&&folders!=null&&managing){Rows();ReloadGallery();}},true),B("Отмена",w.Close)));
 Put(dock,footer,Dock.Bottom);dock.Children.Add(SlimScroll(rows));Paint();w.Content=dock;w.ShowDialog();}
}



