partial class Studio{
 StackPanel TagFilter(bool gallery=false,StackPanel sidebar=null){
  Panel rows=gallery?new TagColumns():Col();var tabs=Row();var root=Row();var body=Col();
  var summaryBar=Row();var favorites=FavoritesRow();
  var search=Box("");search.Width=double.NaN;search.ToolTip="Найти тег или группу";
  var opened=new Dictionary<(int,int),bool>();
  Mask Positive()=>gallery?wanted:cfg.Filter;
  Mask Negative()=>gallery?omit:cfg.Deny;
  int active=TabSubjects(Positive(),Negative()).FirstOrDefault(-1);
  
  var found=Single("",12,muted);
  void Chip(Button b,int i,Mask positive,Mask negative){
   Dense(b);b.ToolTip="ЛКМ — выбрать · ПКМ — исключить · Повтор — снять";Mark(b,(positive&Bit(i))!=0);
   if((negative&Bit(i))!=0){((TextBlock)((WrapPanel)b.Content).Children[1]).TextDecorations=TextDecorations.Strikethrough;b.Foreground=Ink("#FF998E");b.Background=Ink("#502E32");}
  }
  void Changed(){
   if(gallery){RefreshLabels();Refilter();}
   else{Save();TagTextFilter();CountMatches();}
   Paint();
  }
  void Root(int i,bool exclude=false){
   var bit=Bit(i);bool included=(Positive()&bit)!=0,denied=(Negative()&bit)!=0;
   if(gallery){
    untagged=false;omit&=~bit;
    if(included)GalleryRoot(3,i);
    else if(!exclude){
     var prior=GalleryClause(i);bool first=(wanted&subjectBits)==0;
     GalleryRoot(3,i);
     if(first){galleryTabs[i]=GalleryClause(i) with{Exclude=CompatibleMask(i,prior.Exclude),AnyGroups=prior.AnyGroups};omit&=subjectBits;anyGallery=0;}
    }
    if(exclude&&!denied)omit|=bit;
   }else{
    cfg.Deny&=~bit;
    if(included||!exclude)ChangeMainRoot(i);
    cfg.Deny&=~bit;if(exclude&&!denied)cfg.Deny|=bit;
   }
   if((Positive()&bit)!=0)active=i;Changed();
  }
  void Badge(string text,bool minus,Action remove){
   var b=Small((minus?"− ":"")+text+"  ×",remove,true);Dense(b);
   if(minus){b.Background=Ink("#FFABA3");b.Foreground=Ink("#29171A");}
   summaryBar.Children.Add(b);
  }
  void AddTag(Panel line,int i,Mask pos,Mask neg,Action<bool> select){
   Button Make(){
    var b=TagButton(i,()=>select(false));Chip(b,i,pos,neg);
    b.PreviewMouseRightButtonUp+=(_,e)=>{e.Handled=true;select(true);};return b;
   }
   line?.Children.Add(Make());
   if(cfg.FavoriteTags.Contains(TagKey(i)))favorites.Children.Add(Make());
  }
  void Set(FilterClause c){
   if(gallery){
    untagged=false;
    if((wanted&subjectBits)==0&&active>=0&&(c.Missing|c.Required|c.Include|c.Exclude)!=0){
     wanted=Bit(active);omit&=subjectBits;missing=required=anyGallery=0;galleryTabs[active]=c;
    }else if((wanted&subjectBits)==0){wanted=c.Include;omit=(omit&subjectBits)|c.Exclude;missing=c.Missing;required=c.Required;anyGallery=c.AnyGroups;}
    else galleryTabs[active]=c;
   }else{
    if((cfg.Filter&subjectBits)==0)ChangeMainRoot(active);
    cfg.SubjectFilters[active]=c;
   }
   Changed();
  }
  void Paint(){
   if(gallery){if(root.Parent is Panel oldRoot)oldRoot.Children.Remove(root);if(tabs.Parent is Panel oldTabs)oldTabs.Children.Remove(tabs);}
   root.Children.Clear();rows.Children.Clear();tabs.Children.Clear();
   var pos=Positive();var neg=Negative();string q=search.Text.Trim().Replace('ё','е');
   summaryBar.Children.Clear();favorites.Children.RemoveRange(1,favorites.Children.Count-1);
   foreach(int i in SetBits((pos|neg)&subjectBits)){
    bool minus=(neg&Bit(i))!=0;Badge(names[i],minus,()=>Root(i,minus));
   }
   if(gallery&&untagged)Badge("Без тегов",false,()=>{untagged=false;Changed();});
   if(gallery&&((missing|required)&1)!=0)Badge((missing&1)!=0?"Без категории":"Есть категория",false,()=>{missing&=~Bit(0);required&=~Bit(0);Changed();});
   favorites.Visibility=Visibility.Collapsed;
   bool Match(string s)=>q==""||Has(s.Replace('ё','е'),q)||s=="Ракурс"&&Has("положение камеры перспектива",q);
   foreach(int i in groups[0].Where(i=>ShowTag(i,pos|neg))){
    AddTag(root,i,pos,neg,minus=>Root(i,minus));
   }
   if(gallery){
    var conditions=Small(untagged?"Без тегов":(missing&1)!=0?"Без категории":(required&1)!=0?"Есть категория":"Разметка  ⋯",()=>{});
     conditions.Click+=(_,_)=>MenuAt(conditions,(MenuState("Без тегов",untagged),()=>{bool on=!untagged;ClearGalleryTags();untagged=on;Changed();}),(MenuState("Без категории",(missing&1)!=0),()=>{bool on=(missing&1)==0;ClearGalleryTags();if(on)missing=1;Changed();}),(MenuState("Есть категория",(required&1)!=0),()=>{bool on=(required&1)==0;ClearGalleryTags();if(on)required=1;Changed();}));
     Dense(conditions);root.Children.Add(conditions);
     found.Text=$"{results.Count:N0} фото";
   }
   if(gallery){
     var section=Col();section.Margin=new Thickness(4,1,6,2);
     section.Children.Add(CompactLine(0,true,null,root));section.Children.Add(tabs);section.Children.Add(new Border{Height=1,Background=Surface("#414347")});rows.Children.Add(section);
    }
    var choices=TabSubjects(pos,neg).Where(i=>ShowTag(i,pos|neg)).ToArray();
   if(!choices.Contains(active))active=choices.FirstOrDefault(-1);
   if(choices.Length>1&&((pos&subjectBits)!=0||!gallery))foreach(int s in choices)tabs.Children.Add(Small(names[s],()=>{active=s;Paint();},s==active));
   if(active<0){favorites.Visibility=favorites.Children.Count>1?Visibility.Visible:Visibility.Collapsed;return;}
   var c=gallery?GalleryClause(active):MainClause(active);
   foreach(int s in (pos&subjectBits)==0?new[]{active}:SetBits(pos&subjectBits).ToArray()){
    var clause=gallery?GalleryClause(s):MainClause(s);
    string prefix=choices.Length>1&&(pos&subjectBits)!=0?names[s]+" · ":"";
    foreach(int i in SetBits(clause.Include|clause.Exclude).Where(i=>i<names.Length&&names[i]!=null)){
     var bit=Bit(i);Badge(prefix+names[i],(clause.Exclude&bit)!=0,()=>{
      active=s;Set(CleanCostume(clause with{Include=clause.Include&~bit,Exclude=clause.Exclude&~bit}));});
    }
    foreach(int g in SetBits(clause.Required|clause.Missing).Where(g=>g>0&&g<category.Length)){
     var bit=Bit(g);Badge(prefix+((clause.Required&bit)!=0?"Есть · ":"Нет · ")+category[g],false,()=>{
      active=s;Set(clause with{Required=clause.Required&~bit,Missing=clause.Missing&~bit});});
    }
   }
   var order=GroupOrder(active).OrderBy(g=>cfg.PinnedGroups.Contains(definitions[g].Id)?0:1).ToList();
   int clothes=order.FindIndex(g=>definitions[g].Id=="clothes"),costume=order.FindIndex(g=>definitions[g].Id=="costume");
   if(clothes>=0&&costume>=0){var item=order[costume];order.RemoveAt(costume);order.Insert(order.FindIndex(g=>definitions[g].Id=="clothes")+1,item);}
   StackPanel clothing=null;
   foreach(int g in order){
    if(!GroupForTab(g,active,c.Include))continue;
    var bits=CategoryBits(g);var group=Bit(g);var chosen=c.Include&bits;var excluded=c.Exclude&bits;
    bool has=(c.Required&group)!=0,absent=(c.Missing&group)!=0,on=has||absent||(chosen|excluded)!=0;
    if(cfg.HiddenGroups.Contains(definitions[g].Id)&&!on)continue;
    var tags=groups[g].Where(i=>TagForSubject(i,active)&&ShowTag(i,chosen|excluded)&&(Match(category[g])||Match(names[i]))).ToArray();
    if(tags.Length==0)continue;
    var key=(active,g);bool open=q!=""||opened.GetValueOrDefault(key,DefaultOpen(g)||on||cfg.PinnedGroups.Contains(definitions[g].Id));
    var clean=c with{Include=c.Include&~bits,Exclude=c.Exclude&~bits,Missing=c.Missing&~group,Required=c.Required&~group,AnyGroups=c.AnyGroups&~group};
    if(definitions[g].Id=="clothes")clean=CleanCostume(clean);
    var section=Col();
    if(gallery){section.Margin=new Thickness(4,1,6,2);}
    if(definitions[g].Id=="clothes")clothing=section;
    if(definitions[g].Id=="costume"&&clothing!=null)clothing.Children.Add(section);else rows.Children.Add(section);
    var line=Row();
     var extra=Small("⋯",()=>{});extra.Padding=new Thickness(5,2,5,2);extra.Background=Brushes.Transparent;extra.ToolTip="Условия по всей группе";
     extra.Click+=(_,_)=>MenuAt(extra,(MenuState("Есть разметка в группе",has),()=>Set(has?clean:clean with{Required=clean.Required|group})),(MenuState("Нет разметки в группе",absent),()=>Set(absent?clean:clean with{Missing=clean.Missing|group})),("Сбросить группу",()=>Set(clean)));
     if(has||absent)line.Children.Add(Small((has?"Размечено":"Не размечено")+" ×",()=>Set(clean),true));
     if(!open&&!has&&!absent)line.Children.Add(Single(on?Summary(chosen|excluded):"—",12,on?mint:muted));
     if(open&&SetBits(chosen).Count()>1&&!definitions[g].Single){
      bool any=(c.AnyGroups&group)!=0;var mode=Small(any?"Любой":"Все",()=>Set(c with{AnyGroups=c.AnyGroups^group}));Dense(mode);line.Children.Add(mode);
     }
     foreach(int i in tags){
      AddTag(open?line:null,i,c.Include,c.Exclude,minus=>{
       var bit=Bit(i);
       var next=c with{Include=minus?c.Include&~bit:c.Include^bit,Exclude=minus?c.Exclude^bit:c.Exclude&~bit,
        Missing=c.Missing&~group,Required=c.Required&~group,AnyGroups=definitions[g].Single?c.AnyGroups|group:c.AnyGroups};
       Set(CleanCostume(next));
      });
     }
     section.Children.Add(CompactLine(g,open,()=>{opened[key]=!open;Paint();},line,extra));
     section.Children.Add(new Border{Height=1,Background=Surface("#414347")});
   }
   favorites.Visibility=favorites.Children.Count>1?Visibility.Visible:Visibility.Collapsed;
  }
  var clear=Small("Сбросить",()=>{if(gallery)ClearGalleryTags();else{cfg.Filter=cfg.Deny=0;cfg.SubjectFilters.Clear();}opened.Clear();Changed();});
  var tools=sidebar??body;tools.Children.Add(clear);if(gallery)tools.Children.Add(found);var tip=T("ЛКМ — выбрать · ПКМ — исключить · Повтор — снять",12,muted);tools.Children.Add(tip);
  var bar=new DockPanel();Put(bar,Small("×",()=>search.Clear()),Dock.Right);if(!gallery)Put(bar,Single("Поиск",12,muted),Dock.Left);else Put(bar,Single("⌕",14,muted),Dock.Left);bar.Children.Add(search);
  if(gallery)tools.Children.Insert(1,bar);else body.Children.Add(bar);body.Children.Add(summaryBar);body.Children.Add(favorites);
  search.TextChanged+=(_,_)=>Paint();
  if(!gallery){body.Children.Add(CompactLine(0,true,null,root));body.Children.Add(tabs);}body.Children.Add(rows);Paint();return body;
 }
 FilterClause CleanCostume(FilterClause c){
  if((c.Include&Bit(3))!=0)return c;
  var bit=Bit(Array.FindIndex(definitions,g=>g.Id=="costume"));
  return c with{Include=c.Include&~costumeBits,Exclude=c.Exclude&~costumeBits,Missing=c.Missing&~bit,Required=c.Required&~bit,AnyGroups=c.AnyGroups&~bit};
 }
 string Conditions(FilterClause c)=>string.Concat(SetBits(c.Required|c.Missing).Where(g=>g<category.Length).Select(g=>((c.Required&Bit(g))==0?" · Нет: ":" · Есть: ")+category[g]));
}
