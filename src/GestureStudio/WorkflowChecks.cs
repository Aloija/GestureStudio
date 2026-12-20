partial class Studio{
 void TestLiveFolder(string path){
  var root=Directory.CreateDirectory(Path.Combine(Data.Home,"active-scenario")).FullName;
  var f=new Folder{Path=root,Id=KeyFor(root)};
  cfg.Folders.Add(f);cache[f.Id]=Array.Empty<string>();directories[f.Id]=new(){root};
  active=Tree(f,cache[f.Id],directories[f.Id]);BuildTree();
  using var state=new MonitorRoot();
  void Collect(){
   var task=AddChanges(f,state);var timeout=DateTime.UtcNow.AddSeconds(6);
   while(!task.IsCompleted&&DateTime.UtcNow<timeout)Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
   if(!task.IsCompletedSuccessfully)throw new Exception("Monitor task");
  }
  Collect();
  var a=Path.Combine(root,"one.jpg");File.Copy(path,a);
  if(!System.Threading.SpinWait.SpinUntil(()=>!state.Dirty.IsEmpty,2500))throw new Exception("Direct photo event");
  Collect();
  if(results.Count!=1||results[0]!=a)throw new Exception("Direct auto-add");
  selection.Add(a);
  var nested=Directory.CreateDirectory(Path.Combine(root,"Added","Inside")).FullName;
  File.Copy(path,Path.Combine(nested,"two.jpg"));
  System.Threading.SpinWait.SpinUntil(()=>state.Dirty.ContainsKey(root),2500);
  Collect();
  if(results.Count!=2||!selection.Contains(a)||Data.Load(f).Length!=2||Flatten(active).Count()!=3)throw new Exception("Nested auto-add");
  cfg.Folders.Remove(f);cache.Remove(f.Id);directories.Remove(f.Id);selection.Clear();active=null;BuildTree();
 }
 void CheckNew(string path,Action<string> render){
  var zip=Path.Combine(Data.Home,"snapshot.zip");
  SnapshotZip(zip);
  var monitorDir=Directory.CreateDirectory(Path.Combine(Data.Home,"watch-test")).FullName;
  using(var state=new MonitorRoot()){
   using var listener=Watch(monitorDir,state);
   string sub=Directory.CreateDirectory(Path.Combine(monitorDir,"test","sub")).FullName;
   File.Copy(path,Path.Combine(sub,"new.jpg"));
   Directory.CreateDirectory(Path.Combine(monitorDir,"empty"));
   if(!System.Threading.SpinWait.SpinUntil(()=>!state.Dirty.IsEmpty,3000))throw new Exception("No file events");
   var add=Discover(monitorDir,new[]{monitorDir},Array.Empty<string>(),new[]{monitorDir},state);
   if(add.files.Count!=1||add.dirs.Count!=3)throw new Exception("Subfolders");
   var second=Discover(monitorDir,new[]{sub},add.files.ToArray(),add.dirs.ToArray(),state);
   if(second.files.Count!=0||second.dirs.Count!=0)throw new Exception("Duplicate entries");
  }
  var dest=Path.Combine(Data.Home,"restore-test");
  Unpack(zip,dest);
  if(!File.ReadAllBytes(Path.Combine(dest,"settings.json")).SequenceEqual(File.ReadAllBytes(Data.FileOf("settings"))))throw new Exception("Settings restore");
  var testCopy=Path.Combine(Data.Home,"offline.jpg");
  File.Copy(path,testCopy);
  var thumb=CachedPhoto(testCopy);
  File.Delete(testCopy);
  var offlineThumb=CachedPhoto(testCopy);
  if(offlineThumb.PixelWidth!=thumb.PixelWidth)throw new Exception("Offline cache failed");
  var old=cfg.Mode;mode.SelectedIndex=2;render("blocks.png");mode.SelectedIndex=old;
  Options();render("settings.png");
  IEnumerable<Button> PageButtons(DependencyObject node){
   foreach(var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>()){
    if(child is Button b)yield return b;
    else foreach(var item in PageButtons(child))yield return item;
   }
  }
  PageButtons(shell).First(b=>Equals(b.Content,"О программе")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  var statusBefore=updateStatus;
  available=new(buildNumber+1,"",1,"");ShowUpdateStatus("Доступна новая сборка");
  render("updates.png");
  if(installButton.Visibility!=Visibility.Visible)throw new Exception("Update button");
  available=null;ShowUpdateStatus(statusBefore);
  if(installButton.Visibility!=Visibility.Collapsed)throw new Exception("No update");

  cfg.Keys["Линейка"]="Ctrl+L";Save();
  if(Data.Read<Settings>("settings").Keys["Линейка"]!="Ctrl+L")throw new Exception("Key persistence");
  cfg.Keys.Clear();exitOptions();
  int gender=Array.FindIndex(definitions,x=>x.Id=="gender");
  var condition=new FilterClause(Bit(5)|Bit(6),0,0,0,Bit(gender));
  if(!ClauseMatches(Bit(5),condition)||ClauseMatches(Bit(5),condition with{AnyGroups=0}))throw new Exception("Filter AND OR");
 }
 void CheckStrokes(string path,Action<string> render){
  InspectTags();paintMask=Bit(8);brushMode=true;brushAction=1;
  stroke=new(CI);Visit(path);Visit(path);if(stroke.Count!=1)throw new Exception("Brush repeat");FinishStroke();
  if((Effective(path)&Bit(8))==0)throw new Exception("Brush apply");
  brushAction=2;stroke=new(CI);Visit(path);FinishStroke();
  if((Effective(path)&Bit(8))!=0)throw new Exception("Brush erase");
  UndoBatch();UndoBatch();if(Effective(path)!=0)throw new Exception("Brush undo");
  HistoryStep(true);if((Effective(path)&Bit(8))==0)throw new Exception("Brush redo");
  render("brush.png");UndoBatch();brushMode=false;brushAction=1;paintMask=0;selection.Clear();Highlights();
 }
}
