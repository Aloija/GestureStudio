partial class Studio{
 sealed class TagColumns:Panel{
   Size Place(double width,bool arrange){
    if(double.IsInfinity(width))width=330;
    int count=Math.Clamp((int)(width/280),1,4);double w=width/count;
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
 void TagGroups(TagPanelState panel,Mask mask,Mask local,Mask shared,Func<int,FrameworkElement> make,Action repaint){
  var host=panel.Rows;host.Children.Clear();
  TagColumns columns=null;
  if(panel.Wide){
   columns=new TagColumns();host.Children.Add(columns);
  }
  string q=panel.Query.Text.Trim().Replace('ё','е');
  bool Match(string s)=>q==""||Has(s.Replace('ё','е'),q)||s=="Ракурс"&&Has("положение камеры перспектива",q);
  var subjects=groups[0].Where(i=>(mask&Bit(i))!=0).ToArray();
  if(!subjects.Contains(panel.Subject))panel.Subject=subjects.FirstOrDefault(-1);
  int subject=panel.Subject;
  foreach(int g in PanelOrder(subject<0?mask:Bit(subject))){
   var id=definitions[g].Id;var bits=CategoryBits(g);var chosen=bits&mask;
   if(g!=0){
    if(cfg.HiddenGroups.Contains(id)&&chosen==0)continue;
    if(subject<0&&q==""&&chosen==0&&(local&bits)==0)continue;
    if(subject>=0&&!GroupForSubject(g,subject)&&(chosen==0||subjects.Length>1))continue;
    if(!Relevant(g,mask,local))continue;
   }
   var choices=groups[g].Where(i=>ShowTag(i,mask|local)&&TagRelevant(i,mask,local)&&(subject<0||g==0||TagForSubject(i,subject))&&(Match(category[g])||Match(names[i]))).ToArray();
   if(choices.Length==0)continue;
   bool pinned=cfg.PinnedGroups.Contains(id);
   bool open=q!=""||cfg.OpenGroups.Contains(id)||g==0&&subject<0;
   var head=new DockPanel();
   if(g!=0){
    var pin=Small("",()=>{Flip(cfg.PinnedGroups,id);if(!pinned)cfg.OpenGroups.Add(id);repaint();});
    pin.Content=Glyph(pin,"pin",14);pin.ToolTip=pinned?"Открепить группу":"Закрепить группу";pin.Padding=new Thickness(4);pin.Margin=new Thickness(1);
    pin.Background=Brushes.Transparent;pin.Foreground=pinned?accentText:Ink("#92969E");Put(head,pin,Dock.Right);
   }
   var caption=Single((open?"⌄  ":"›  ")+category[g],13);caption.Margin=new Thickness(3,8,2,8);
   var hit=new DockPanel{Background=Brushes.Transparent,Cursor=Cursors.Hand};
   Put(hit,caption,Dock.Left);
   string text=chosen==0?"—":Summary(chosen)+((chosen&~shared)!=0?"  ◐":"");
   var summary=Single(open?"":text,12,chosen==0?muted:mint);summary.HorizontalAlignment=HorizontalAlignment.Right;summary.Margin=new Thickness(3,8,2,8);hit.Children.Add(summary);
   hit.MouseLeftButtonUp+=(_,e)=>{e.Handled=true;Flip(cfg.OpenGroups,id);repaint();};
   var groupBox=host;
   if(panel.Wide){groupBox=Col();groupBox.Margin=new Thickness(5,0,7,0);columns.Children.Add(groupBox);}
   head.Children.Add(hit);groupBox.Children.Add(head);
   if(open){var row=Row();foreach(int i in choices){
    var view=make(i);
    if(view is Border wrapper&&wrapper.Child is Button b){
     b.Padding=new Thickness(5,5,5,5);b.Margin=new Thickness(1);
     
    }
    row.Children.Add(view);
   }groupBox.Children.Add(row);}
   groupBox.Children.Add(new Border{Height=1,Background=Surface("#414347"),Margin=new Thickness(2,3,2,2)});
   if(g==0&&subjects.Length>1){
    var tabs=Row();foreach(int s in subjects)tabs.Children.Add(Small(names[s],()=>{panel.Subject=s;repaint();},s==subject));groupBox.Children.Add(tabs);
   }
  }
  if((columns?.Children.Count??host.Children.Count)==0)host.Children.Add(T("Нет подходящих тегов",13,muted));
 }
 string OriginOf(string path,int i){
  for(string p=Path.GetDirectoryName(path);!string.IsNullOrEmpty(p);p=Path.GetDirectoryName(p))
   if((RuleOn(cfg.Tags.GetValueOrDefault(p))&Bit(i))!=0)return "Унаследован от "+p;
  return "Унаследован";
 }
}
