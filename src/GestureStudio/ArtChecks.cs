partial class Studio{
 void TestPhotoMenu(UIElement target,string imageName,string expected){
  target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Right){RoutedEvent=UIElement.MouseRightButtonUpEvent});
  if(photoPopup?.IsOpen!=true||run!=null&&!paused)throw new Exception("Photo menu not open: "+expected);
  var card=(Border)photoPopup.Child;
  var body=(DockPanel)card.Child;
  Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
  card.UpdateLayout();
  var actions=body.Children.OfType<WrapPanel>().SelectMany(row=>row.Children.OfType<Button>()).Concat(body.Children.OfType<Button>());
  var option=actions.FirstOrDefault(b=>Equals(b.Content,expected))??throw new Exception("Missing menu action: "+expected);
  if(imageName is "session-menu.png" or "group-menu.png"){
   var rows=(StackPanel)body.Children.OfType<ScrollViewer>().Last().Content;
   var people=rows.Children.OfType<StackPanel>().SelectMany(group=>group.Children.OfType<DockPanel>())
    .SelectMany(line=>line.Children.OfType<WrapPanel>()).SelectMany(row=>row.Children.OfType<Border>())
    .Select(border=>border.Child).OfType<Button>().First(b=>b.Content is WrapPanel p&&p.Children[1] is TextBlock t&&t.Text.Trim()==names[11]);
   people.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);card.UpdateLayout();
   if(photoPopup?.IsOpen!=true||(run!=null&&(Effective(current)&Bit(11))==0))throw new Exception("Menu tag click");
  }
  if(imageName!=null){
   var bmp=new RenderTargetBitmap((int)Math.Ceiling(card.ActualWidth),(int)Math.Ceiling(card.ActualHeight),96,96,PixelFormats.Pbgra32);
   bmp.Render(card);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
   using var output=File.Create(imageName);png.Save(output);
  }
  if(expected.EndsWith("⌄")){
   option.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(photoPopup?.IsOpen!=true)throw new Exception("Menu closed on expand");
  }
  if(imageName=="group-menu.png")option.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  else photoPopup.IsOpen=false;
  Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
 }
 void CheckExtras(){
 bool before=paused;paused=true;int old=run.Extra;cfg.ExtraTime=15;AddTime();if(run.Extra!=old+15||timer.Text!="Пауза")throw new Exception("Custom time");cfg.ExtraTime=30;run.Extra=old;paused=before;Tick();}
 void CheckPractice(Action<string> render){
  var old=photo.Source;
  var beforeRule=cfg.Tags.GetValueOrDefault(current);var wasPaused=paused;
  var parentPath=Path.GetDirectoryName(current);
  var parentRule=cfg.Tags.GetValueOrDefault(parentPath);
  cfg.Tags[parentPath]=Bit(11)|Bit(7);cfg.Tags.Remove(current);resolved.Clear();
  var priorFavorites=cfg.FavoriteTags;
  cfg.FavoriteTags=new(){TagKey(0),TagKey(5)};
  TagCurrent();
  if(closeDraft==null||!paused)throw new Exception("Session draft");
  var draft=(Grid)sessionLayer.Children[1];var body=(DockPanel)((Border)draft.Children[0]).Child;
  var buttons=((WrapPanel)body.Children[2]).Children.OfType<Button>().ToArray();
  void ClickPortrait(){
   var rows=(StackPanel)((ScrollViewer)body.Children[3]).Content;
   var tag=rows.Children.OfType<StackPanel>().SelectMany(group=>group.Children.OfType<DockPanel>())
    .SelectMany(line=>line.Children.OfType<WrapPanel>()).SelectMany(row=>row.Children.OfType<Border>())
    .Select(border=>border.Child).OfType<Button>().First(b=>b.Content is WrapPanel p&&p.Children[1] is TextBlock t&&t.Text.Trim()==names[0]);
   tag.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  }
  var types=Bit(0)|Bit(7);
  var pinned=(WrapPanel)((ScrollViewer)body.Children[1]).Content;
  var favorites=pinned.Children.OfType<Border>().Select(x=>(Button)x.Child).ToArray();
  var library=new TagPanelState{Wide=true};
  var mask=Effective(current);
  TagGroups(library,mask,0,mask,i=>new Border{Child=TagButton(i,()=>{})},()=>{});
  var wideRows=library.Rows.Children.OfType<TagColumns>().Single();
  var sessionRows=(StackPanel)((ScrollViewer)body.Children[3]).Content;
  string[] Labels(Panel rows)=>rows.Children.OfType<StackPanel>().SelectMany(g=>g.Children.OfType<DockPanel>())
   .SelectMany(d=>d.Children.OfType<TextBlock>()).Select(t=>t.Text).ToArray();
  if(Labels(wideRows).Length<2||!Labels(wideRows).SequenceEqual(Labels(sessionRows)))throw new Exception("Session category order");
  string[] PinnedNames(WrapPanel row)=>row.Children.OfType<Border>().Select(b=>((TextBlock)((WrapPanel)((Button)b.Child).Content).Children[1]).Text).ToArray();
  if(favorites.Length!=2||!PinnedNames(pinned).SequenceEqual(PinnedNames((WrapPanel)library.Rows.Children[0])))throw new Exception("Session favorites");
  favorites.First(b=>((TextBlock)((WrapPanel)b.Content).Children[1]).Text.Trim()==names[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  if((Effective(current)&types)!=Bit(0)||Apply(Bit(0),Bit(7))!=Bit(7))throw new Exception("Reference type conflict");
  render("portrait-tags.png");
  ClickPortrait();
  if((RuleOff(cfg.Tags[current])&Bit(0))==0)throw new Exception("Portrait exclusion");
  ClickPortrait();
  if(cfg.Tags.ContainsKey(current)||(Effective(current)&types)!=Bit(7))throw new Exception("Portrait reset");
  buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Keyboard.ClearFocus();render("draft.png");
  if(closeDraft==null||!paused||cfg.Tags.GetValueOrDefault(current)!=RemoveBits(AllTags))throw new Exception("Draft autosave");
  TestOutsideClick(body);
  if(closeDraft==null)throw new Exception("Tag panel closed on inside click");
  TestOutsideClick(draft);

  if(Data.Read<Settings>("settings").Tags.GetValueOrDefault(current)!=RemoveBits(AllTags))throw new Exception("Tag persistence");
  if(closeDraft!=null||paused!=wasPaused||cfg.Tags.GetValueOrDefault(current)!=RemoveBits(AllTags))throw new Exception("Draft commit");
  cfg.FavoriteTags=priorFavorites;
  if(parentRule==0)cfg.Tags.Remove(parentPath);else cfg.Tags[parentPath]=parentRule;
  if(beforeRule==0)cfg.Tags.Remove(current);else cfg.Tags[current]=beforeRule;
  resolved.Clear();
  var oldCountdown=countdownLeft;var beforeTime=run.Elapsed;countdownLeft=3;watch.Restart();Tick();
  if(run.Elapsed!=beforeTime||frame.Visibility!=Visibility.Hidden)throw new Exception("Countdown");
  countdownLeft=oldCountdown;Tick();
  if(!GridOptions().Skip(2).SequenceEqual(GridOptions().Skip(2).Distinct().OrderBy(x=>x)))throw new Exception("Grid order");
  if(AngleEnd(new(1,2),new(6,4))!=new Point(6,2)||AngleEnd(new(1,2),new(2,7))!=new Point(1,7))throw new Exception("Angle");
  int cropIndex=Array.FindIndex(definitions,g=>g.Id=="crop");
  if(InsertCropGroup(Bit(1)|Bit(cropIndex))!=(Bit(1)|Bit(cropIndex+1)))throw new Exception("Crop migration");
  if(names[107]!="В полный рост"||(conflicts[107]&Bit(108))==0||names[114]!="По бёдра"||(conflicts[114]&Bit(109))==0||!groups[cropIndex].Take(4).SequenceEqual(new[]{107,108,114,109})||GroupOrder(11).SkipWhile(i=>definitions[i].Id!="motion").Skip(1).First()!=cropIndex)throw new Exception("Crop");
  for(int n=2;n<=6;n++){
   var ramp=new byte[256*4];
   for(int v=0;v<256;v++){
    for(int c=0;c<3;c++)ramp[v*4+c]=(byte)v;
    ramp[v*4+3]=(byte)(v<150?255:1);
   }
   PhotoPalette.Tonal(ramp,n,true);
   for(int v=0;v<256;v++)if(ramp[v*4]!=(int)Math.Round(v*(n-1)/255d)*255/(n-1))throw new Exception("Original thresholds "+n+" at "+v);
  }
  var testPixels=new byte[500*4];
  for(int i=0;i<500;i++){int j=i*4;testPixels[j]=(byte)(12+i/80*18);testPixels[j+1]=(byte)(8+i/80*20);testPixels[j+2]=(byte)(16+i/80*19);testPixels[j+3]=255;}
  var testPhoto=BitmapSource.Create(500,1,96,96,PixelFormats.Bgra32,null,testPixels,2000);testPhoto.Freeze();
  for(int n=2;n<=6;n++){
   var result=new int[500];Data.Filter(testPhoto,false,n).CopyPixels(result,2000,0);
   if(result.Distinct().Count()!=n||result.Any(x=>(x&255)==0))throw new Exception("Palette size "+n);
   var chroma=result.ToArray();Data.Filter(testPhoto,true,n).CopyPixels(result,2000,0);
   if(Enumerable.Range(0,result.Length).GroupBy(k=>result[k]).Any(g=>g.Select(k=>chroma[k]).Distinct().Count()!=1))throw new Exception("Tone boundaries");
   if(result.Distinct().Count()!=n||!result.Contains(-1)||!result.Contains(unchecked((int)0xff000000)))throw new Exception("Dark photo tones "+n);
   if(result.Any(x=>(x&255)!=((x>>8)&255)||(x&255)!=((x>>16)&255)))throw new Exception("Gray levels");
  }
  if(File.Exists("practice-sample.jpg"))photo.Source=Data.Decode("practice-sample.jpg",1400);
  render("plain.png");if(sampleTray.Visibility!=Visibility.Collapsed)throw new Exception("Empty color tray");
  FocusMode(true);FocusMode(false);if(sampleTray.Visibility!=Visibility.Collapsed)throw new Exception("Empty color tray after focus");double h=stage.ActualHeight;
  CheckExtras();ToggleTones();SetArt("ruler");render("tones.png");
  if(Math.Abs(h-stage.ActualHeight)>.01||toneBar.TranslatePoint(new Point(),stage).Y<stage.ActualHeight-.1)throw new Exception("Tone bar overlaps photo");
  sketch.Lines.Add(new(new(.32,.08),new(.32,.19),Unit:true));
  sketch.Lines.Add(new(new(.26,.26),new(.71,.26)));
  chosen=1;PaintPractice();render("art-ruler.png");
  var originalGuide=Selected;var oldAngle=cfg.AngleGuide;
  cfg.AngleGuide=true;sketch.Lines[1]=Selected with{B=new(.71,.39)};PaintPractice();
  if(!guides.Children.OfType<System.Windows.Shapes.Line>().Any(x=>x.StrokeDashArray.Count>0))throw new Exception("Angle dash");
  var example=(BitmapSource)photo.Source;
  showPalette=true;DrawScale();var samples=PhotoPalette.Extract(example,6);
  foreach(var c in samples)colorsBar.Children.Add(ColorChip(c,samples.Length));
  if(scale.Children.OfType<Border>().Any(x=>x.Child!=null||x.Height!=20)||colorsBar.Children.Count==0)throw new Exception("Tone chips");
  toneValue=.5;DrawScale();
  if(scale.Children.OfType<Border>().Count(x=>x.BorderThickness.Left>0)!=1)throw new Exception("Tone highlight");
  toneValue=-1;DrawScale();
  var toggle=MenuChoice(MenuState("Закрепить длину",true),()=>{});
  if(toggle.Background!=accent||toggle.Content.ToString()!="Закрепить длину")throw new Exception("Active toggle");
  render("angle.png");
  photo.Source=Data.Filter(example,false,2);render("poster.png");photo.Source=example;
  if(Math.Abs(stage.ActualHeight-h)>.01)throw new Exception("Palette changed photo size");
  showPalette=false;DrawScale();colorsBar.Children.Clear();cfg.AngleGuide=oldAngle;sketch.Lines[1]=originalGuide;PaintPractice();
  if(!Divisions(2.3,1).SequenceEqual(new double[]{1,2})||Divisions(2,1).Count()!=1)throw new Exception("Reference ticks");
  var ratio=Length(Selected)/Length(sketch.Lines[0]);zoom=1.5;Transform();render("art-zoom.png");
  if(Math.Abs(Length(Selected)/Length(sketch.Lines[0])-ratio)>.001)throw new Exception("Ratio after zoom");
  Rotate();render("art-rotate.png");if(Math.Abs(Length(Selected)/Length(sketch.Lines[0])-ratio)>.001)throw new Exception("Rotate ratio");angle=0;Transform();render("art-reset.png");DeleteLine();UndoDrawing(false);if(sketch.Lines.Count!=2)throw new Exception("Undo ruler");
  SetArt("finder");sketch.Crop=new Rect(.2,.15,.6,.7);PaintPractice();render("art-finder.png");
  SetArt("drop");Sample(new(.5,.5));if(sampleTray.Visibility!=Visibility.Visible||!artInfo.Text.Contains("RGB"))throw new Exception("Sample");
  FocusMode(true);render("focus.png");if(FocusDrag(new Point(),new Point())||!FocusDrag(new Point(),new Point(500,500)))throw new Exception("Focus drag threshold");focusPress=new Point();var up=new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.PreviewMouseUpEvent};RaiseEvent(up);if(focused||!up.Handled)throw new Exception("Focus click");ShowOriginal(true);ShowOriginal(false);Reset();photo.Source=old;
  var sample=SnapshotPractice();
  var clone=JsonSerializer.Deserialize<PracticePreset>(JsonSerializer.Serialize(sample,Data.opt),Data.opt);
  if(clone.Folders.Length!=sample.Folders.Length||clone.Number!=sample.Number)throw new Exception("Practice preset");
 }
}

