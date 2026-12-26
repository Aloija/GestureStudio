partial class Studio{
 sealed class MonitorRoot:IDisposable{
  public FileSystemWatcher Watcher;
  public readonly System.Collections.Concurrent.ConcurrentDictionary<string,byte> Dirty=new(CI);
  public readonly System.Collections.Concurrent.ConcurrentQueue<(string from,string to)> Renames=new();
  public readonly HashSet<string> Deferred=new(CI);
  public bool Initial=true;
  public int Cursor; public string[] Latest;public HashSet<string> Lookup;
  public DateTime CheckAt,Retry,ActiveAt;
  public volatile bool Failed;
  public void Queue(string dir){if(!string.IsNullOrEmpty(dir))Dirty[dir]=0;}
  public void Dispose()=>Watcher?.Dispose();
 }
 readonly Dictionary<string,MonitorRoot> monitors=new();
 readonly HashSet<string> incorporating=new();
 DispatcherTimer monitorPulse;
 bool stopping;
 void StartMonitoring(){
  monitorPulse=new DispatcherTimer(DispatcherPriority.Background,Dispatcher){Interval=TimeSpan.FromSeconds(2)};
  monitorPulse.Tick+=(_,_)=>PollLibrary();
  Closed+=(_,_)=>{stopping=true;monitorPulse.Stop();foreach(var m in monitors.Values)m.Dispose();monitors.Clear();};
  monitorPulse.Start();PollLibrary();
 }
 static FileSystemWatcher Watch(string path,MonitorRoot state){
  var w=new FileSystemWatcher(path){IncludeSubdirectories=true,NotifyFilter=NotifyFilters.FileName|NotifyFilters.DirectoryName|NotifyFilters.Size,InternalBufferSize=32768};
  void Change(string target){
   state.Queue(Path.GetDirectoryName(target));
  }
  w.Created+=(_,e)=>Change(e.FullPath);
  w.Deleted+=(_,e)=>Change(e.FullPath);
  w.Changed+=(_,e)=>{if(Data.extensions.Contains(Path.GetExtension(e.FullPath)))Change(e.FullPath);};
  w.Renamed+=(_,e)=>{
   state.Renames.Enqueue((e.OldFullPath,e.FullPath));
   Change(e.OldFullPath);Change(e.FullPath);
  };
  w.Error+=(_,_)=>state.Failed=true;
  try{w.EnableRaisingEvents=true;return w;}catch{w.Dispose();throw;}
 }
 void PollLibrary(){
  if(stopping||cfg==null)return;
  if(!cfg.MonitorFolders){foreach(var state in monitors.Values)state.Dispose();monitors.Clear();return;}
  foreach(var stale in monitors.Keys.Where(id=>!cfg.Folders.Any(f=>f.Id==id)).ToArray()){monitors[stale].Dispose();monitors.Remove(stale);}
  foreach(var f in cfg.Folders.ToArray()){
   if(!cache.ContainsKey(f.Id)||busy.Contains(f.Id)||incorporating.Contains(f.Id))continue;
   if(!monitors.TryGetValue(f.Id,out var m)){m=new();monitors[f.Id]=m;m.Queue(f.Path);}
   if(offline.Contains(f.Path)){
    if(m.Watcher!=null){m.Dispose();m.Watcher=null;m.Retry=DateTime.MinValue;}
    m.Initial=true;m.Queue(f.Path);m.Cursor=0;m.CheckAt=DateTime.MinValue;continue;
   }
   if(m.Failed){m.Dispose();m.Watcher=null;m.Failed=false;m.Initial=true;m.Queue(f.Path);m.Cursor=0;m.CheckAt=DateTime.MinValue;}
   if(managing&&collection==0&&active?.Root==f&&DateTime.UtcNow>=m.ActiveAt){
    m.Queue(active.Path);m.ActiveAt=DateTime.UtcNow.AddSeconds(15);
   }
   // Bound fallback work even on shares that do not implement change notifications.
   if(!m.Initial&&DateTime.UtcNow>=m.CheckAt){
    var dirs=directories.GetValueOrDefault(f.Id);
    if(dirs!=null&&dirs.Count>0){
     int stop=Math.Min(m.Cursor+6,dirs.Count);
     for(;m.Cursor<stop;m.Cursor++)m.Queue(dirs[m.Cursor]);
     if(m.Cursor>=dirs.Count){m.Cursor=0;m.CheckAt=DateTime.UtcNow.AddMinutes(m.Watcher==null?1:10);}
    }
   }
   if((run!=null||m.Deferred.Count==0)&&m.Dirty.IsEmpty&&(m.Watcher!=null||DateTime.UtcNow<m.Retry))continue;
   _=AddChanges(f,m);
  }
 }
 static (List<string> files,List<string> dirs,HashSet<string> removed) Discover(string root,string[] scan,string[] existing,string[] known,MonitorRoot state){
  var newFiles=new List<string>();var newDirs=new List<string>();
  var knownDirs=new HashSet<string>(known,CI);
  // Only a complete listing of the parent can confirm a missing subtree.
  var childrenByParent=known.Where(d=>!CI.Equals(d,root)).ToLookup(d=>Path.GetDirectoryName(d),CI);
  var removed=new HashSet<string>(CI);
  var checkedDirs=new HashSet<string>(CI);
  var stack=new Stack<string>(scan);
  if(state.Latest!=existing){state.Lookup=new HashSet<string>(existing,CI);state.Latest=existing;}var indexed=state.Lookup;
  while(stack.TryPop(out var dir)){
   if(!Folder.Within(dir,root)||!checkedDirs.Add(dir))continue;
   try{
    if(!CI.Equals(dir,root)&&(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)continue;
    var seen=new HashSet<string>(CI);
    var children=new DirectoryInfo(dir).EnumerateFileSystemInfos();
    foreach(var item in children){
     if((item.Attributes&FileAttributes.ReparsePoint)!=0)continue;
     if(item is DirectoryInfo){seen.Add(item.FullName);if(!knownDirs.Contains(item.FullName))stack.Push(item.FullName);}
     else if(Data.extensions.Contains(item.Extension)&&item is FileInfo fi&&fi.Length>0){
      
      if(!indexed.Contains(item.FullName))newFiles.Add(item.FullName);
     }
    }
    foreach(var child in childrenByParent[dir])if(!seen.Contains(child))removed.Add(child);
    if(knownDirs.Add(dir))newDirs.Add(dir);
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  return(newFiles,newDirs,removed);
 }
 async Task AddChanges(Folder f,MonitorRoot m){
  string id=f.Id,root=f.Path;
  if(!incorporating.Add(id))return;
  bool Gone()=>stopping||f.Id!=id||!cfg.Folders.Contains(f)||!CI.Equals(f.Path,root);
  try{
   if(m.Watcher==null&&DateTime.UtcNow>=m.Retry){
    m.Retry=DateTime.UtcNow.AddMinutes(1);
    try{var watcher=await Task.Run(()=>Watch(root,m));if(Gone()){watcher.Dispose();return;}m.Watcher=watcher;}catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
   }
   if(Gone()||busy.Contains(id)||!cache.TryGetValue(id,out var before))return;
   var dirs=directories.GetValueOrDefault(id)?.ToArray()??Array.Empty<string>();
   if(run==null&&m.Deferred.Count>0){
    var deferred=m.Deferred.ToArray();m.Deferred.Clear();
    await Recover(deferred,before);
    if(Gone()||busy.Contains(id)||cache.GetValueOrDefault(id)!=before)return;
    if(managing&&collection==0)BuildTree();
   }
   var renames=new List<(string from,string to)>();
   while(m.Renames.TryDequeue(out var pair))renames.Add(pair);
   var pending=m.Dirty.Keys.Take(24).Concat(renames.SelectMany(x=>new[]{Path.GetDirectoryName(x.from),Path.GetDirectoryName(x.to)})).Distinct(CI).ToArray();
   if(m.Initial){
    // Reconcile changes made while closed in one background pass and one index write.
    pending=pending.Concat(dirs).Distinct(CI).ToArray();
    m.Initial=false;m.CheckAt=DateTime.UtcNow.AddMinutes(m.Watcher==null?1:10);
   }
   if(pending.Length==0)return;
   foreach(var dir in pending)m.Dirty.TryRemove(dir,out _);
   var additions=await Task.Run(()=>Discover(root,pending,before,dirs,m));
   if(Gone()||additions.files.Count==0&&additions.dirs.Count==0&&additions.removed.Count==0)return;
   if(busy.Contains(id)||cache.GetValueOrDefault(id)!=before){foreach(var path in pending)m.Queue(path);return;}
   if(!busy.Add(id))return;
   try{
    var (merged,folderList,moves)=await Task.Run(()=>{
     var removed=additions.removed;
     // Expand once per directory, not once per photo per missing folder.
     if(removed.Count>0){
      foreach(var d in dirs.OrderBy(d=>d.Length))
       if(removed.Contains(Path.GetDirectoryName(d)))removed.Add(d);
     }
     var files=before.Where(p=>removed.Count==0||!removed.Contains(Path.GetDirectoryName(p))).Concat(additions.files).ToArray();
     var folders=dirs.Where(d=>!removed.Contains(d)).Concat(additions.dirs).ToList();
     var renamed=new Dictionary<string,string>(CI);
     var added=additions.dirs.ToHashSet(CI);
     foreach(var pair in renames){
      if(removed.Contains(pair.from)&&added.Contains(pair.to)&&!Directory.Exists(pair.from))
       renamed[pair.from]=pair.to;
     }
     return(files,folders,renamed);
    });
    if(Gone())return;
    if(run!=null)m.Deferred.UnionWith(additions.files);
    else{
     if(moves.Count>0){
      Data.Write("before-relocate-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"),cfg);
      Relocate(moves);
      if(managing&&collection==0&&active?.Root==f)
       pendingFolder=id+"|"+MapPath(active.Path,moves);
     }
     await Recover(additions.files.ToArray(),merged);
    }
    if(Gone())return;
    await Task.Run(()=>{
     var target=Path.Combine(Data.Home,id+".gz");
     using(var z=new GZipStream(File.Create(target+".watch"),CompressionLevel.Fastest))JsonSerializer.Serialize(z,merged);
     File.Move(target+".watch",target,true);Data.Write(id+".dirs",folderList);
    });
    if(Gone())return;
    cache[id]=merged;directories[id]=folderList;f.Count=merged.Length;Save();
    if(managing&&collection==0){RememberPosition();BuildTree();RestorePosition();}
    else if(run==null&&folders!=null)Refresh();
    if(run!=null&&run.Direct==null&&additions.removed.Count>0)
     pool.RemoveAll(p=>additions.removed.Contains(Path.GetDirectoryName(p)));
    if(run!=null&&run.Direct==null&&f.Enabled){
     var extra=new HashSet<string>(f.Selected(additions.files.ToArray()),CI);
     if(cfg.Favorites)extra.IntersectWith(cfg.Star);extra.ExceptWith(cfg.Block);extra.ExceptWith(pool);extra.ExceptWith(run.Seen);extra.ExceptWith(run.Interrupted.Select(x=>x.File));
     if(cfg.Exclude)extra.ExceptWith(cfg.Completed.Concat(cfg.Log.Where(x=>x.Date>cfg.SkipBefore).Select(x=>x.File)));
     FilterTags(extra,run.TagMask??cfg.Filter,run.Deny??cfg.Deny,run.SubjectFilters);
     foreach(var file in extra){int at=Random.Shared.Next(Math.Max(1,pool.Count-1));pool.Add(file);(pool[at],pool[^1])=(pool[^1],pool[at]);}
    }
   }finally{busy.Remove(id);UpdateMeter();if(folders!=null&&!managing)CountMatches();}
  }catch(Exception e){ReportError(e);}finally{incorporating.Remove(id);}
 }
}
