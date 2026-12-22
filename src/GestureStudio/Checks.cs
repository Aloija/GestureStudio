partial class Studio{
 static void TestOutsideClick(UIElement target){
  target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=Mouse.PreviewMouseDownEvent});
 }
 void CheckLibrary(Folder folder,string path,Action<string> render){
 CheckDialogs();
 Mask originalRule=Bit(8);var tagRule=originalRule;
 for(int k=0;k<3;k++){
  tagRule=CycleTag(tagRule,18,(RuleOn(tagRule)&Bit(18))!=0,(RuleOff(tagRule)&Bit(18))!=0);
  if(tagRule!=(originalRule|(k==0?Bit(18):k==1?RemoveBits(Bit(18)):0)))throw new Exception("Tag cycle");
 }
 if((Apply(Bit(18),tagRule)&Bit(18))==0)throw new Exception("Restore inherited angle");
 busy.Add("demo");scanState["demo"]=(1320,21,false);UpdateMeter();
 if(scanPanel.Visibility!=Visibility.Visible||!scanLabel.Text.Contains("21 папок"))throw new Exception("progress");
 busy.Remove("demo");scanState.Remove("demo");UpdateMeter();if(scanPanel.Visibility!=Visibility.Collapsed)throw new Exception("meter remains");
 if(Apply((1<<8)|(1<<9),1L<<19)!=((1<<8)|(1<<9)|(1<<19))||Apply(1<<14,RemoveBits(1<<14))!=0)throw new Exception("extended tags");
 if(Apply(32,8192)!=8192||Apply(8192,64)!=64||Apply(8192,RemoveBits(AllTags))!=0||!Summary(8192).Equals("Группа"))throw new Exception("group");
 var bitmap=BitmapSource.Create(9,9,96,96,PixelFormats.Bgra32,null,Enumerable.Repeat((byte)130,324).ToArray(),36);bitmap.Freeze();if(Data.Filter(bitmap,true,4).PixelWidth!=9)throw new Exception("poster");
 var snapshot=Snapshot();folder.Enabled=false;RestoreSources(snapshot);if(!folder.Enabled)throw new Exception("presets");
 CheckRelocation(path);CheckTaxonomy(path,render);CheckFilterTabs();
 var original=cache[folder.Id];
 cfg.TagVersion=0;cfg.Tags[path]=64|(8<<8);Migrate();
 if(Apply(40,cfg.Tags[path])!=64)throw new Exception("old exclusions");
 cfg.Tags.Clear();string group=Path.Combine(folder.Path,"Анатомия"),sub=Path.Combine(group,"Наброски"),nested=Path.Combine(sub,"Руки"),empty=Path.Combine(sub,"Пустая");
 var files=Enumerable.Range(0,10000).Select(i=>Path.Combine(i<500?nested:i<4000?sub:group,$"ref-{i:D5}.jpg")).ToArray();
 cache[folder.Id]=files;directories[folder.Id]=new(){empty};cfg.Tags[group]=40|128;cfg.Tags[sub]=64;cfg.Tags[nested]=512;resolved.Clear();
 BuildTree();var top=roots.Single();var all=Flatten(top).ToList();
 if(shownDirs.Count!=1)throw new Exception("collapsed");foreach(var node in all)expanded.Add(node.Key);Rows();
 missing=Bit(Array.FindIndex(definitions,g=>g.Id=="gender"));if(Accept(32)||Accept(8192)||!Accept(8))throw new Exception("missing");missing=0;
 Cycle(5);Cycle(5);if(cfg.Deny!=32||cfg.Filter!=0)throw new Exception("deny");Cycle(5);
 if(all.Count!=5||top.Count!=10000||Effective(files[0])!=(8|64|128|512))throw new Exception("nested inheritance");
 top.Select(false);all.Single(b=>b.Path==nested).Select(true);if(folder.Selected(files).Count()!=500)throw new Exception("subtree");
 top.Select(true);var branch=all.Single(b=>b.Path==sub);branch.Select(false);if(folder.Selected(files).Count()!=6000)throw new Exception("exclude nested");
 active=top;ReloadGallery();if(results.Count!=6000||top.Included!=6000)throw new Exception("parent gallery");
 active=branch;ReloadGallery();if(results.Count!=3500)throw new Exception("direct browse");
 top.Select(true);active=branch;Rows();ReloadGallery();DrawGallery();SelectOne(0,false);int n=capacity;galleryScroll.UpdateLayout();MovePage(1);galleryScroll.UpdateLayout();SelectOne(n+1,true);
 if(selection.Count!=n+2||galleryScroll.VerticalOffset<=0||visible.Count>capacity)throw new Exception("page range");
 var first=results[0];ApplyBatch(256,64);if((Effective(first)&256)==0||(Effective(first)&64)!=0)throw new Exception("multi tag");
 UndoBatch();if((Effective(first)&64)==0)throw new Exception("restore batch");
 ChooseDir(branch,ModifierKeys.None);ChooseDir(all.Last(),ModifierKeys.Shift);
 if(selectedDirs.Count!=3)throw new Exception("folder range "+selectedDirs.Count);
 ApplyBatch(4096,0,new[]{sub,nested});if((FolderMask(nested)&4096)==0)throw new Exception("batch folders");UndoBatch();
 if((FolderMask(nested)&4096)!=0)throw new Exception("undo folders");
 var savedKey=branch.Key;
 ChooseDir(branch,ModifierKeys.None);expanded.Remove(branch.Key);Save();
 var persisted=Data.Read<Settings>("settings");
 if(!persisted.ExpandedFolders.SetEquals(expanded)||persisted.LastFolder!=savedKey)throw new Exception("Saved library tree");
 cache.Remove(folder.Id);var savedDirs=directories[folder.Id];directories.Remove(folder.Id);
 cfg.LastFolder=persisted.LastFolder;cfg.ExpandedFolders=new(persisted.ExpandedFolders,CI);
 cfg.HideTags=false;Manage();RememberPosition();
 if(cfg.LastFolder!=savedKey)throw new Exception("Pending folder lost");
 cache[folder.Id]=files;directories[folder.Id]=savedDirs;Refresh();
 if(active?.Key!=savedKey||folderTargets?.Single()!=sub||expanded.Contains(savedKey)||shownDirs.Any(n=>n.Path==nested))throw new Exception("Restored library tree");
 branch=active;
 CloseInspector();render("tree-test.png");InspectTags(new[]{sub});render("inspector.png");
 TestOutsideClick(editor);
 if(inspector.Visibility!=Visibility.Visible)throw new Exception("Inside inspector");
 TestOutsideClick(treeView);
 if(inspector.Visibility!=Visibility.Visible)throw new Exception("Folder click closed inspector");
 TestOutsideClick(viewport);SelectOne(0,false);
 TestOutsideClick(clearBatch);clearBatch.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 if(selection.Count!=0||folderTargets?.Single()!=sub||inspector.Visibility!=Visibility.Visible)throw new Exception("Clear selection with tags");
 SelectOne(0,false);
 viewport.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=Mouse.MouseDownEvent});
 if(selection.Count!=0||anchor!=-1||inspector.Visibility!=Visibility.Visible)throw new Exception("Gallery background");
 InspectTags();brushMode=true;TestOutsideClick(viewport);
 if(!brushMode||inspector.Visibility!=Visibility.Visible)throw new Exception("Brush closed on gallery");
 folderTargets=null;paintMask=256;selectStroke=false;brushAction=1;stroke=new(CI){files[0]};FinishStroke();if((Effective(files[0])&256)==0)throw new Exception("stamp");brushAction=2;stroke=new(CI){files[0]};FinishStroke();brushAction=1;if((Effective(files[0])&256)!=0)throw new Exception("unstamp");CloseInspector();
 DropBranches(new[]{branch});BuildTree();roots.Single().Select(true);BuildTree();
 if(roots.Single().Count!=6000||folder.Selected(files).Count()!=6000||Flatten(roots.Single()).Any(n=>n.Path==sub))throw new Exception("hidden folder");
 Add(sub);if(roots.Single().Count!=10000||folder.Selected(files).Count()!=10000||FolderMask(sub)==0||cfg.Folders.Count!=1)throw new Exception("restore folder");
 folder.Choices.Clear();cfg.Tags.Clear();resolved.Clear();directories.Clear();
 cache[folder.Id]=Enumerable.Range(0,139539).Select(i=>Path.Combine(folder.Path,"Set"+(i*506/139539).ToString("D3"),i+".jpg")).ToArray();
 selectedDirs.Clear();active=null;BuildTree();treeView.UpdateLayout();
 if(shownDirs.Count!=507||results.Count!=139539||drawn.Count>100)throw new Exception("large tree "+shownDirs.Count+" "+results.Count+" "+drawn.Count);
 var tail=shownDirs.Last();var rootResults=results;var epoch=galleryEpoch;
 if(MenuTargets(tail).Single()!=tail||results!=rootResults||galleryEpoch!=epoch)throw new Exception("context");
 ChooseDir(shownDirs[1],ModifierKeys.None);treeView.ScrollToEnd();treeView.UpdateLayout();PaintRows(false);
 if(!drawn.ContainsKey(tail))throw new Exception("last row");
 ChooseDir(tail,ModifierKeys.Shift);
 if(MenuTargets(tail).Length!=506)throw new Exception("long shift");
 selectedDirs.Clear();cache[folder.Id]=original;BuildTree();
 }
}


