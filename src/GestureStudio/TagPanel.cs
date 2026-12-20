partial class Studio{
 sealed class TagColumns:Panel{
   Size Place(double width,bool arrange){
    if(double.IsInfinity(width))width=330;
    int count=Math.Clamp((int)(width/380),1,4);double w=width/count;
    var heights=new double[count];int index=0;
    foreach(UIElement el in InternalChildren){
     int c=index++%count;
     if(!arrange)el.Measure(new Size(w,double.PositiveInfinity));
     else el.Arrange(new Rect(c*w,heights[c],w,el.DesiredSize.Height));
     heights[c]+=el.DesiredSize.Height;
    }
    return new Size(width,heights.Max());
   }
   protected override Size MeasureOverride(Size size)=>Place(size.Width,false);
   protected override Size ArrangeOverride(Size size){Place(size.Width,true);return size;}
  }
  sealed class TagPanelState{
  public int Subject=-1; public bool Wide;
  public TextBox Query;
  public StackPanel Rows=Col();
  public FrameworkElement Build(Action refresh){
   Query=Box("");Query.Width=double.NaN;Query.ToolTip="Найти тег или группу";
   var head=new DockPanel();var icon=Small("",()=>Query.Focus());icon.Content=Glyph(icon,"search",15);icon.Background=Brushes.Transparent;icon.ToolTip="Найти тег";Put(head,icon,Dock.Left);var reset=Small("×",()=>Query.Clear());Put(head,reset,Dock.Right);reset.Visibility=Visibility.Collapsed;
   Query.TextChanged+=(_,_)=>{reset.Visibility=Query.Text.Length==0?Visibility.Collapsed:Visibility.Visible;refresh();};
   head.Children.Add(Query);return head;
  }
 }
 TagPanelState tagPanel;
 bool ShowTag(int i,Mask selected)=>!cfg.HiddenTags.Contains(TagKey(i))||(selected&Bit(i))!=0;
 IEnumerable<int> PanelOrder(Mask mask){
  return EditorGroupOrder(mask).OrderBy(g=>g==0?-1:cfg.PinnedGroups.Contains(definitions[g].Id)?0:1);
 }
 static void Flip(HashSet<string> values,string key){if(!values.Add(key))values.Remove(key);}

 static void Dense(Button b){
  b.Height=double.NaN;b.MinHeight=25;b.Padding=new Thickness(5,1,5,1);b.Margin=new Thickness(1);
 }
 static void OnHover(FrameworkElement area,Button b){
  Dense(b);b.Opacity=0;
  void Show()=>b.Opacity=area.IsMouseOver||b.IsKeyboardFocused?1:0;
  area.MouseEnter+=(_,_)=>Show();area.MouseLeave+=(_,_)=>Show();
  b.GotKeyboardFocus+=(_,_)=>Show();b.LostKeyboardFocus+=(_,_)=>Show();
 }
 static DockPanel CompactLine(int g,bool open,Action toggle,UIElement content,Button tool=null){
  var line=new DockPanel{Background=Brushes.Transparent,Margin=new Thickness(1,1,3,1)};
  string label=definitions[g].Id switch{
   "subject"=>"Категория","reference"=>"Тип","gender"=>"Пол / группа","pose"=>"Поза",
   "motion"=>"Движение","body"=>"Части тела","costume"=>"↳ Тип","camera"=>"Камера",_=>category[g]};
  var title=Single(toggle==null?label:(open?"⌄ ":"› ")+label,12,muted);
  title.ToolTip=category[g];title.Width=98;title.Margin=new Thickness(2,0,2,0);title.Height=27;
  title.VerticalAlignment=VerticalAlignment.Top;title.Padding=new Thickness(0,5,0,0);
  title.Background=Brushes.Transparent;title.Cursor=toggle==null?Cursors.Arrow:Cursors.Hand;
  title.MouseLeftButtonUp+=(_,e)=>{e.Handled=true;toggle?.Invoke();};
  Put(line,title,Dock.Left);
  if(tool!=null){Put(line,tool,Dock.Right);tool.VerticalAlignment=VerticalAlignment.Top;OnHover(line,tool);}
  line.Children.Add(content);return line;
 }
 bool DefaultOpen(int g)=>cfg.OpenGroups.Contains(definitions[g].Id)||
  !cfg.ClosedCompact.Contains(definitions[g].Id)&&definitions[g].Id is "subject" or "reference" or "gender" or "clothes" or "pose" or "motion" or "view" or "costume";
 void ToggleOpen(int g,bool open){
  var id=definitions[g].Id;
  if(open){cfg.OpenGroups.Remove(id);cfg.ClosedCompact.Add(id);}
  else{cfg.OpenGroups.Add(id);cfg.ClosedCompact.Remove(id);}
  Save();
 }
 static WrapPanel FavoritesRow(){
  var row=Row();var title=Single("★  Избранное",12,mint);title.Width=96;title.Margin=new Thickness(4,4,2,4);row.Children.Add(title);return row;
 }
 void TagGroups(TagPanelState panel,Mask mask,Mask local,Mask shared,Func<int,FrameworkElement> make,Action repaint){
  var host=panel.Rows;host.Children.Clear();
  var favorites=FavoritesRow();
  FrameworkElement MakeTag(int i){
   var view=make(i);
   if(view is Border wrapper&&wrapper.Child is Button b){
    Dense(b);wrapper.Margin=new Thickness(0);
    string key=TagKey(i);
    b.ToolTip=(b.ToolTip==null?"":b.ToolTip+"\n")+(cfg.FavoriteTags.Contains(key)?"ПКМ — открепить тег":"ПКМ — закрепить тег");
    b.PreviewMouseRightButtonUp+=(_,e)=>{e.Handled=true;Flip(cfg.FavoriteTags,key);Save();repaint();};
   }
   return view;
  }
  TagColumns columns=null;
  if(panel.Wide){
   columns=new TagColumns();host.Children.Add(columns);
  }
  string q=panel.Query.Text.Trim().Replace('ё','е');
  bool Match(string s)=>q==""||Has(s.Replace('ё','е'),q)||s=="Ракурс"&&Has("положение камеры перспектива",q);
  var subjects=groups[0].Where(i=>(mask&Bit(i))!=0).ToArray();
  if(!subjects.Contains(panel.Subject))panel.Subject=subjects.FirstOrDefault(-1);
  int subject=panel.Subject;
  bool dressed=(mask&Bit(3))!=0;
  StackPanel clothing=null;
  var order=PanelOrder(subject<0?mask:Bit(subject)).ToList();
  int costume=order.FindIndex(i=>definitions[i].Id=="costume");
  if(dressed&&costume>=0&&order.Any(i=>definitions[i].Id=="clothes")){
   int item=order[costume];order.RemoveAt(costume);
   order.Insert(order.FindIndex(i=>definitions[i].Id=="clothes")+1,item);
  }
  foreach(int g in order){
   var id=definitions[g].Id;var bits=CategoryBits(g);var chosen=bits&mask;
   if(g!=0){
    if(cfg.HiddenGroups.Contains(id)&&chosen==0)continue;
    if(subject<0&&q==""&&chosen==0&&(local&bits)==0)continue;
    if(subject>=0&&!GroupForSubject(g,subject)&&(chosen==0||subjects.Length>1))continue;
    if(!Relevant(g,mask,local))continue;
   }
   var choices=groups[g].Where(i=>ShowTag(i,mask|local)&&TagRelevant(i,mask,local)&&(subject<0||g==0||TagForSubject(i,subject))&&(Match(category[g])||Match(names[i]))).ToArray();
   if(choices.Length==0)continue;
   foreach(int i in choices.Where(i=>cfg.FavoriteTags.Contains(TagKey(i))))favorites.Children.Add(MakeTag(i));
   bool nested=id=="costume"&&clothing!=null;
   bool open=q!=""||DefaultOpen(g)||g==0&&subject<0;
   var groupBox=Col();
   if(nested)clothing.Children.Add(groupBox);
   else if(columns!=null)columns.Children.Add(groupBox);else host.Children.Add(groupBox);
   if(id=="clothes")clothing=groupBox;
   Button pin=null;
   if(g!=0&&!nested){
    bool pinned=cfg.PinnedGroups.Contains(id);
    pin=Small("",()=>{Flip(cfg.PinnedGroups,id);if(!pinned)ToggleOpen(g,false);else Save();repaint();});
    pin.Content=Glyph(pin,"pin",14);pin.ToolTip=pinned?"Открепить группу":"Закрепить группу";
    pin.Background=Brushes.Transparent;pin.Foreground=pinned?accentText:Ink("#92969E");
   }
   var row=Row();
   if(open)foreach(int i in choices)row.Children.Add(MakeTag(i));
   else row.Children.Add(Single(chosen==0?"—":Summary(chosen)+((chosen&~shared)!=0?"  ◐":""),12,chosen==0?muted:mint));
   groupBox.Children.Add(CompactLine(g,open,()=>{ToggleOpen(g,open);repaint();},row,pin));
   groupBox.Children.Add(new Border{Height=1,Background=Surface("#414347"),Margin=new Thickness(2,1,2,1)});
   if(g==0&&subjects.Length>1){
    var tabs=Row();foreach(int s in subjects)tabs.Children.Add(Small(names[s],()=>{panel.Subject=s;repaint();},s==subject));groupBox.Children.Add(tabs);
   }
  }
  if(favorites.Children.Count>1)host.Children.Insert(0,favorites);
  if((columns?.Children.Count??host.Children.Count)==0)host.Children.Add(T("Нет подходящих тегов",13,muted));
 }
 string OriginOf(string path,int i){
  for(string p=Path.GetDirectoryName(path);!string.IsNullOrEmpty(p);p=Path.GetDirectoryName(p))
   if((RuleOn(cfg.Tags.GetValueOrDefault(p))&Bit(i))!=0)return "Унаследован от "+p;
  return "Унаследован";
 }
}
