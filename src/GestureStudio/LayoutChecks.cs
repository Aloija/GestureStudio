partial class Studio{
 void CheckLayout(Action<string> render){
  if(!File.Exists("layout-samples/033.jpg"))return;
  var test=new Folder{Path=Path.Combine(Data.Home,"Рефпаки")};
  var path=Path.Combine(test.Path,"Позы","В одежде");
  var clips=new[]{49,33,44,41,51,43,34,45,50,53,48,54,47,52,55,14,30,46};
  var files=clips.Select(n=>Path.Combine(path,$"Pose_{n:000}.jpg")).ToArray();
  for(int j=0;j<files.Length;j++)small[files[j]]=Data.Decode($"layout-samples/{clips[j]:000}.jpg",320);
  cache[test.Id]=files;cfg.Folders.Add(test);cfg.Tags[test.Path]=Bit(11);cfg.Tags[path]=Bit(3);
  foreach(var f in files.Take(3))cfg.Tags[f]=Bit(7)|Bit(6)|Bit(41)|Bit(107);
  resolved.Clear();Manage();FoldTree();active=roots.SelectMany(Flatten).Single(n=>n.Path==path);Rows();ReloadGallery();
  cfg.OpenGroups.Remove("subject");cfg.OpenGroups.Add("crop");
  selection.UnionWith(files.Take(3));Highlights();
  var el=(FrameworkElement)Content;var size=new Size(1320,846);el.Measure(size);el.Arrange(new Rect(size));el.UpdateLayout();
  var bmp=new RenderTargetBitmap(1320,846,96,96,PixelFormats.Pbgra32);bmp.Render(el);
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
  using(var stream=File.Create("layout.png"))encoder.Save(stream);
  if(viewport.ActualWidth<900||viewport.ActualHeight<290)throw new Exception($"Gallery size {viewport.ActualWidth} x {viewport.ActualHeight}");
  if(tagPanel.Rows.Children.OfType<TagColumns>().Single().Children.Count<5)throw new Exception("Tag sections");
  CloseInspector();
  void ToggleTags()=>folderTag.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  ToggleTags();if(folderTargets!=null||inspector.Visibility!=Visibility.Visible)throw new Exception("Photo target");
  ToggleTags();selection.Clear();Highlights();ToggleTags();
  if(folderTargets?.Single()!=path)throw new Exception("Folder target");
  ToggleTags();selection.UnionWith(files.Take(3));Highlights();
  OtherFilters(otherFilter);render("bottom-filter.png");
  IEnumerable<Button> Buttons(DependencyObject node){
   if(node is Button b){yield return b;yield break;}
   foreach(var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
    foreach(var item in Buttons(child))yield return item;
  }
  void ClickTag(int i,bool right=false){
   var b=Buttons(inspector).First(x=>x.Content is WrapPanel p&&p.Children.Count>1&&p.Children[1] is TextBlock t&&t.Text.Trim()==names[i]);
   if(right)b.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Right){RoutedEvent=UIElement.PreviewMouseRightButtonUpEvent});
   else b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  }
  ClickTag(11);ClickTag(3);ClickTag(46);ClickTag(35,true);
  if(GalleryClause(11).Include!=(Bit(3)|Bit(46))||GalleryClause(11).Exclude!=Bit(35))throw new Exception("compact filter");
  render("compact-active.png");
  ClickTag(35,true);ClickTag(3);
  if((GalleryClause(11).Include|GalleryClause(11).Exclude)!=0)throw new Exception("nested cleanup");
  ClickTag(11);ClickTag(11,true);if(omit!=Bit(11))throw new Exception("negative root");
  ClickTag(11,true);if((wanted|omit)!=0)throw new Exception("clear root");
  selection.UnionWith(files.Take(3));CloseInspector();InspectTags();ClickTag(3,true);if(!cfg.FavoriteTags.Contains(TagKey(3)))throw new Exception("pin");render("bottom-tags.png");ClickTag(3,true);
  if(tagPanel.Rows.Children.OfType<TagColumns>().Single().Children.Count==0)throw new Exception("Tag sections");
  tagPanel.Query.Clear();cfg.OpenGroups.Remove("crop");cfg.OpenGroups.Add("subject");
  foreach(var f in files){small.Remove(f);cfg.Tags.Remove(f);}
  cfg.Tags.Remove(test.Path);cfg.Tags.Remove(path);cfg.Folders.Remove(test);cache.Remove(test.Id);selection.Clear();resolved.Clear();expanded.Clear();active=null;Home();
 }
}
