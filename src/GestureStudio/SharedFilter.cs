partial class Studio{
 StackPanel TagFilter(bool gallery=false,StackPanel sidebar=null){
  Panel rows=gallery?new TagColumns():Col();var tabs=Row();var root=Row();var body=Col();
  var opened=new Dictionary<(int,int),bool>();
  Mask Positive()=>gallery?wanted:cfg.Filter;
  Mask Negative()=>gallery?omit:cfg.Deny;
  int active=TabSubjects(Positive(),Negative()).FirstOrDefault(-1);
  
  var found=Single("",12,muted);
  void Chip(Button b,int i,Mask positive,Mask negative){
   Mark(b,(positive&Bit(i))!=0);
   if((negative&Bit(i))!=0){((TextBlock)((WrapPanel)b.Content).Children[1]).TextDecorations=TextDecorations.Strikethrough;b.Foreground=Surface(muted);}
  }
  void Changed(){
   if(gallery){RefreshLabels();Refilter();}
   else{Save();TagTextFilter();CountMatches();}
   Paint();
  }
  void Root(int i){
   if(gallery){
    untagged=false;var bit=Bit(i);
    if((omit&bit)!=0)omit&=~bit;
    else{
     bool was=(wanted&bit)!=0;var prior=GalleryClause(i);bool first=(wanted&subjectBits)==0;
     GalleryRoot(3,i);if(was)omit|=bit;
     else if(first){galleryTabs[i]=GalleryClause(i) with{Exclude=CompatibleMask(i,prior.Exclude),AnyGroups=prior.AnyGroups};omit&=subjectBits;anyGallery=0;}
    }
   }else Cycle(i);
   if((Positive()&Bit(i))!=0)active=i;Changed();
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
   var pos=Positive();var neg=Negative();string q="";
   bool Match(string s)=>q==""||Has(s.Replace('ё','е'),q)||s=="Ракурс"&&Has("положение камеры перспектива",q);
   foreach(int i in groups[0].Where(i=>ShowTag(i,pos|neg))){
    var b=TagButton(i,()=>Root(i));Chip(b,i,pos,neg);root.Children.Add(b);
   }
   if(gallery){
    var conditions=Small(untagged?"Без тегов":(missing&1)!=0?"Без категории":(required&1)!=0?"Есть категория":"Разметка  ⋯",()=>{});
     conditions.Click+=(_,_)=>MenuAt(conditions,(MenuState("Без тегов",untagged),()=>{bool on=!untagged;ClearGalleryTags();untagged=on;Changed();}),(MenuState("Без категории",(missing&1)!=0),()=>{bool on=(missing&1)==0;ClearGalleryTags();if(on)missing=1;Changed();}),(MenuState("Есть категория",(required&1)!=0),()=>{bool on=(required&1)==0;ClearGalleryTags();if(on)required=1;Changed();}));
     root.Children.Add(conditions);
     found.Text=$"{results.Count:N0} фото";
   }
   if(gallery){
     var section=Col();section.Margin=new Thickness(4,1,6,2);
     var heading=Single("Основная категория",13);heading.Margin=new Thickness(3,8,2,8);section.Children.Add(heading);section.Children.Add(root);section.Children.Add(tabs);section.Children.Add(Rule());rows.Children.Add(section);
    }
    var choices=TabSubjects(pos,neg).Where(i=>ShowTag(i,pos|neg)).ToArray();
   if(!choices.Contains(active))active=choices.FirstOrDefault(-1);
   if(choices.Length>1&&((pos&subjectBits)!=0||!gallery))foreach(int s in choices)tabs.Children.Add(Small(names[s],()=>{active=s;Paint();},s==active));
   if(active<0)return;
   var c=gallery?GalleryClause(active):MainClause(active);
   foreach(int legacy in SetBits(c.Required|c.Missing).Where(i=>i<groups.Length&&OldView(i))){
     var bit=Bit(legacy);
     rows.Children.Add(Small(((c.Required&bit)!=0?"Есть · ":"Нет · ")+category[legacy]+"  ×",()=>Set(c with{Required=c.Required&~bit,Missing=c.Missing&~bit}),true));
    }
    int priority=0;
   foreach(int g in GroupOrder(active).OrderBy(g=>cfg.PinnedGroups.Contains(definitions[g].Id)?0:1)){
    if(!GroupForTab(g,active,c.Include))continue;
    var bits=CategoryBits(g);var group=Bit(g);var chosen=c.Include&bits;var excluded=c.Exclude&bits;
    bool has=(c.Required&group)!=0,absent=(c.Missing&group)!=0,on=has||absent||(chosen|excluded)!=0;
    if(cfg.HiddenGroups.Contains(definitions[g].Id)&&!on)continue;
    var tags=groups[g].Where(i=>TagForSubject(i,active)&&ShowTag(i,chosen|excluded)&&(Match(category[g])||Match(names[i]))).ToArray();
    if(tags.Length==0)continue;
    var key=(active,g);bool open=q!=""||opened.GetValueOrDefault(key,priority++==0||on||cfg.PinnedGroups.Contains(definitions[g].Id));
    var clean=c with{Include=c.Include&~bits,Exclude=c.Exclude&~bits,Missing=c.Missing&~group,Required=c.Required&~group,AnyGroups=c.AnyGroups&~group};
    if(definitions[g].Id=="clothes")clean=CleanCostume(clean);
    var section=Col();
    if(gallery){section.Margin=new Thickness(4,1,6,2);}
    rows.Children.Add(section);
    var head=new DockPanel();
     var extra=Small("⋯",()=>{});extra.Padding=new Thickness(5,2,5,2);extra.Background=Brushes.Transparent;extra.ToolTip="Условия по всей группе";
     extra.Click+=(_,_)=>MenuAt(extra,(MenuState("Есть разметка в группе",has),()=>Set(has?clean:clean with{Required=clean.Required|group})),(MenuState("Нет разметки в группе",absent),()=>Set(absent?clean:clean with{Missing=clean.Missing|group})),("Сбросить группу",()=>Set(clean)));
     Put(head,extra,Dock.Right);
     if(on){var reset=Small("×",()=>Set(clean));reset.Padding=new Thickness(4,2,4,2);reset.Background=Brushes.Transparent;Put(head,reset,Dock.Right);}
     if(SetBits(chosen).Count()>1&&!definitions[g].Single){
     bool any=(c.AnyGroups&group)!=0;Put(head,Small(any?"Любой":"Все",()=>Set(c with{AnyGroups=c.AnyGroups^group})),Dock.Right);
    }
    var caption=Single((open?"⌄  ":"›  ")+category[g],13);caption.Margin=new Thickness(3,8,2,8);
     var hit=new DockPanel{Background=Brushes.Transparent,Cursor=Cursors.Hand};Put(hit,caption,Dock.Left);
     var summary=Single(absent?"Не размечено":has?"Размечено":open?"":(chosen|excluded)!=0?Summary(chosen|excluded):"—",12,on?mint:muted);summary.HorizontalAlignment=HorizontalAlignment.Right;summary.Margin=new Thickness(3,8,2,8);hit.Children.Add(summary);
     hit.MouseLeftButtonUp+=(_,e)=>{e.Handled=true;opened[key]=!open;Paint();};head.Children.Add(hit);section.Children.Add(head);
     if(!open){section.Children.Add(Rule());continue;}
     var line=Row();
    foreach(int i in tags){
     var b=TagButton(i,()=>{
      var a=c.Include;var d=c.Exclude;CycleBits(ref a,ref d,i,true);
      var next=c with{Include=a,Exclude=d,Missing=c.Missing&~group,Required=c.Required&~group,AnyGroups=definitions[g].Single?c.AnyGroups|group:c.AnyGroups};
      Set(CleanCostume(next));
     });
     Chip(b,i,c.Include,c.Exclude);b.Padding=new Thickness(5);b.Margin=new Thickness(2);line.Children.Add(b);
    }
    section.Children.Add(line);section.Children.Add(Rule());
   }
  }
  
  var clear=Small("Сбросить",()=>{if(gallery)ClearGalleryTags();else{cfg.Filter=cfg.Deny=0;cfg.SubjectFilters.Clear();}opened.Clear();Changed();});
  var tools=sidebar??body;tools.Children.Add(clear);if(gallery)tools.Children.Add(found);var tip=T("Клик — выбрать\nПовторный — исключить\nТретий — сброс",12,muted);tools.Children.Add(tip);
   if(!gallery){body.Children.Add(TagSection(0,root));body.Children.Add(tabs);}body.Children.Add(rows);Paint();return body;
 }
 FilterClause CleanCostume(FilterClause c){
  if((c.Include&Bit(3))!=0)return c;
  var bit=Bit(Array.FindIndex(definitions,g=>g.Id=="costume"));
  return c with{Include=c.Include&~costumeBits,Exclude=c.Exclude&~costumeBits,Missing=c.Missing&~bit,Required=c.Required&~bit,AnyGroups=c.AnyGroups&~bit};
 }
 string Conditions(FilterClause c)=>string.Concat(SetBits(c.Required|c.Missing).Where(g=>g<category.Length).Select(g=>((c.Required&Bit(g))==0?" · Нет: ":" · Есть: ")+category[g]));
}
