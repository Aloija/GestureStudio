using System.Security.Cryptography;
record FileStamp(long Size,string Sha);
record FolderAnchor(string Relative,FileStamp Stamp);
class IdentityStore{public Dictionary<string,FileStamp> Files=new();public Dictionary<string,FolderAnchor[]> Folders=new();}
partial class Studio{
 DispatcherTimer identityTimer;
 void SaveIdentities()=>Data.Write("identities",new IdentityStore{Files=cfg.Fingerprints,Folders=cfg.Anchors});
 System.Threading.CancellationTokenSource fullHash;
 async void RememberAll(){
 if(identityWorking||busy.Count!=0||run!=null){Info("Дождись завершения текущей работы.");return;}
 if(MessageBox.Show(this,"Сохранить отпечатки всех проиндексированных фото? Придётся прочитать оригиналы один раз. На сетевом диске это может занять много времени. Процесс можно остановить.",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 var paths=cache.Values.SelectMany(x=>x).Distinct(CI).Where(p=>!cfg.Fingerprints.ContainsKey(p)).ToArray();if(paths.Length==0){Info("Все загруженные фото уже имеют отпечатки.");return;}
 identityWorking=true;fullHash=new();var token=fullHash.Token;
 var w=Dialog("Отпечатки библиотеки",480,220);var stat=T("Подготовка…",16);var progress=new ProgressBar{Minimum=0,Maximum=paths.Length,Height=7,Foreground=accent,Margin=new Thickness(10)};
 var stop=B("Остановить",()=>fullHash.Cancel());w.Content=Col(stat,progress,stop);w.Closing+=(_,e)=>{if(identityWorking){e.Cancel=true;fullHash.Cancel();}};w.Show();
 int count=0,failed=0;
 try{for(int i=0;i<paths.Length&&!token.IsCancellationRequested;i+=256){
 var batch=paths.Skip(i).Take(256).ToArray();
 var found=await Task.Run(()=>{var result=new Dictionary<string,FileStamp>(CI);foreach(var p in batch){if(token.IsCancellationRequested)break;var id=Fingerprint(p);if(id!=null)result[p]=id;}return result;});
 foreach(var kv in found)cfg.Fingerprints[kv.Key]=kv.Value;
 count+=batch.Length;failed+=batch.Length-found.Count;progress.Value=count;stat.Text=$"{count:N0} / {paths.Length:N0} · Отпечатков: {cfg.Fingerprints.Count:N0}";
 if(i%2048==0)SaveIdentities();
 }SaveIdentities();}
 catch(Exception ex){Info(ex.Message);}
 finally{identityWorking=false;fullHash.Dispose();fullHash=null;w.Close();QueueIdentity();Info($"Отпечатков сохранено: {cfg.Fingerprints.Count:N0}. Недоступно или пропущено: {failed:N0}.");}}

 bool identityWorking,identityAgain;
 HashSet<string> identityTried=new(CI);
 static FileStamp Fingerprint(string p){
 try{using var f=new FileStream(p,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,65536,FileOptions.SequentialScan);long size=f.Length;var hash=Convert.ToHexString(SHA256.HashData(f));return f.Length==size?new(size,hash):null;}catch{return null;}}
 void QueueIdentity(){
 if(Environment.GetCommandLineArgs().Contains("--test")||cfg==null)return;
 if(identityTimer==null){identityTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};identityTimer.Tick+=(_,_)=>{identityTimer.Stop();_ = CaptureIdentity();};}
 identityTimer.Stop();identityTimer.Start();}
 async Task CaptureIdentity(bool retry=false){
 if(identityWorking){identityAgain=true;return;}if(busy.Count!=0){QueueIdentity();return;}identityWorking=true;
 try{
 if(retry)identityTried.Clear();
 var catalog=cache.Values.ToArray();
 var knownFiles=new HashSet<string>(cfg.Tags.Keys.Where(p=>Data.extensions.Contains(Path.GetExtension(p))),CI);
 knownFiles.UnionWith(cfg.Star);knownFiles.UnionWith(cfg.Block);knownFiles.UnionWith(cfg.Completed);knownFiles.UnionWith(cfg.Log.Select(x=>x.File));
 var files=knownFiles.Where(p=>!cfg.Fingerprints.ContainsKey(p)&&identityTried.Add(p)).ToArray();
 var dirs=cfg.Tags.Keys.Where(p=>!knownFiles.Contains(p)&&!cfg.Anchors.ContainsKey(p)&&identityTried.Add(p)).ToArray();
 if(files.Length+dirs.Length==0)return;
 var result=await Task.Run(()=>{
 var ids=new Dictionary<string,FileStamp>(CI);var anchors=new Dictionary<string,FolderAnchor[]>(CI);
 // At most two full-content hashes per marked folder, plus individually marked files.
 var need=dirs.ToDictionary(p=>p,p=>new List<string>(),CI);
 if(need.Count>0)foreach(var a in catalog)foreach(var p in a){
 for(var d=Path.GetDirectoryName(p);d!=null;d=Path.GetDirectoryName(d))
 if(need.TryGetValue(d,out var samples)&&samples.Count<2&&!samples.Contains(p,CI))samples.Add(p);}
 foreach(var f in files){var id=Fingerprint(f);if(id!=null)ids[f]=id;}
 foreach(var (folder,samples) in need){
 var fp=samples.Select(p=>new FolderAnchor(Path.GetRelativePath(folder,p),ids.TryGetValue(p,out var id)?id:Fingerprint(p))).Where(x=>x.Stamp!=null).ToArray();
 if(fp.Length>0)anchors[folder]=fp;}
 return (ids,anchors);});
 foreach(var (p,id) in result.ids)if(cfg.Tags.ContainsKey(p)||cfg.Star.Contains(p,CI)||cfg.Block.Contains(p,CI)||cfg.Completed.Contains(p,CI)||cfg.Log.Any(x=>CI.Equals(x.File,p)))cfg.Fingerprints[p]=id;
 foreach(var (p,a) in result.anchors)if(cfg.Tags.ContainsKey(p))cfg.Anchors[p]=a;
 if(result.ids.Count+result.anchors.Count>0)SaveIdentities();
 }catch(Exception ex){Debug.WriteLine(ex);}
 finally{identityWorking=false;if(identityAgain){identityAgain=false;QueueIdentity();}}}
 static string Ascend(string file,string relative){
 var p=file;for(int i=0;i<relative.Split(new[]{'\\','/'},StringSplitOptions.RemoveEmptyEntries).Length;i++)p=Path.GetDirectoryName(p);
 return p;}
 static string MapPath(string p,IReadOnlyDictionary<string,string> moves){
 if(string.IsNullOrEmpty(p))return p;if(moves.TryGetValue(p,out var exact))return exact;
 for(var d=Path.GetDirectoryName(p);d!=null;d=Path.GetDirectoryName(d))if(moves.TryGetValue(d,out var dest))return Path.Combine(dest,Path.GetRelativePath(d,p));return p;}
 // Match full SHA-256 + length, and only accept unambiguous candidates.
 static Dictionary<string,string> FindRelocations(string[] candidates,Dictionary<string,FileStamp> files,Dictionary<string,FolderAnchor[]> dirs,HashSet<string> present=null){
 var moves=new Dictionary<string,string>(CI);
 var absentFiles=files.Where(x=>(present==null||!present.Contains(x.Key))&&!File.Exists(x.Key)).ToArray();
 var absentDirs=dirs.Where(x=>!Directory.Exists(x.Key)&&x.Value.Length>0).ToArray();
 if(absentFiles.Length+absentDirs.Length==0)return moves;
 var need=absentFiles.Select(x=>x.Value).Concat(absentDirs.SelectMany(x=>x.Value.Select(a=>a.Stamp))).ToHashSet();
 var sizes=need.Select(x=>x.Size).ToHashSet();var matches=new Dictionary<FileStamp,List<string>>();
 foreach(var p in candidates.Distinct(CI)){
 try{if(!sizes.Contains(new FileInfo(p).Length))continue;}catch{continue;}
 var id=Fingerprint(p);if(id==null||!need.Contains(id))continue;
 if(!matches.TryGetValue(id,out var list))matches[id]=list=new();list.Add(p);}
 foreach(var (path,anchors) in absentDirs){
 HashSet<string> options=null;
 foreach(var anchor in anchors){
 var parents=(matches.GetValueOrDefault(anchor.Stamp)??new()).Select(p=>Ascend(p,anchor.Relative)).Where(p=>p!=null).ToHashSet(CI);
 if(options==null)options=parents;else options.IntersectWith(parents);}
 if(options?.Count==1)moves[path]=options.Single();}
 foreach(var (path,id) in absentFiles){if(matches.TryGetValue(id,out var list)&&list.Count==1)moves[path]=list[0];}
 // Never map two distinct source paths to one target.
 foreach(var dup in moves.GroupBy(x=>x.Value,CI).Where(g=>g.Count()>1).ToArray())foreach(var kv in dup)moves.Remove(kv.Key);
 return moves;}
 void Relocate(IReadOnlyDictionary<string,string> moves){
 if(moves.Count==0)return;
 string Map(string p)=>MapPath(p,moves);
 var movedPhotoMasks=moves.Where(x=>cfg.Fingerprints.ContainsKey(x.Key)&&!cfg.Tags.ContainsKey(x.Value)&&!CI.Equals(Map(Path.GetDirectoryName(x.Key)),Path.GetDirectoryName(x.Value))).ToDictionary(x=>x.Value,x=>Effective(x.Key),CI);
 var tags=new Dictionary<string,Mask>(cfg.Tags,CI);
 foreach(var kv in cfg.Tags){string dest=Map(kv.Key);if(CI.Equals(dest,kv.Key))continue;
 // If destination already has independent markup, preserve both and don't overwrite.
 if(tags.TryGetValue(dest,out var different)&&different!=kv.Value)continue;
 tags.Remove(kv.Key);tags[dest]=kv.Value;}cfg.Tags=tags;
 cfg.Completed=cfg.Completed.Select(Map).Distinct(CI).ToList();cfg.Star=cfg.Star.Select(Map).Distinct(CI).ToList();cfg.Block=cfg.Block.Select(Map).Distinct(CI).ToList();
 cfg.Log=cfg.Log.Select(x=>x with{File=Map(x.File)}).ToList();
 Dictionary<string,T> Remap<T>(Dictionary<string,T> src){var dst=new Dictionary<string,T>(CI);foreach(var x in src)dst.TryAdd(Map(x.Key),x.Value);return dst;}
 cfg.Fingerprints=Remap(cfg.Fingerprints);cfg.Anchors=Remap(cfg.Anchors);resolved.Clear();
 foreach(var (p,mask) in movedPhotoMasks){Mask current=Effective(p);if(mask==current)continue;Mask rule=cfg.Tags.GetValueOrDefault(p);Mask add=mask&~current,remove=current&~mask;rule=(rule&~remove&~RemoveBits(add))|add|RemoveBits(remove);cfg.Tags[p]=rule;}SaveIdentities();
 foreach(var f in cfg.Folders){f.Hidden=f.Hidden.Select(Map).Distinct(CI).ToList();f.Choices=Remap(f.Choices);}
 foreach(var k in cfg.PracticePresets.Keys.ToArray()){
 var p=cfg.PracticePresets[k];
 cfg.PracticePresets[k]=p with{Folders=p.Folders.Select(x=>x with{Path=Map(x.Path),Choices=Remap(x.Choices)}).ToArray()};}
 foreach(var k in cfg.Sources.Keys.ToArray())cfg.Sources[k]=cfg.Sources[k].Select(x=>x with{Path=Map(x.Path),Choices=Remap(x.Choices)}).ToArray();
 if(run==null&&File.Exists(Data.FileOf("run"))){var r=Data.Read<Run>("run");r.Current=Map(r.Current);r.Seen=r.Seen.Select(Map).ToList();r.Queued=Map(r.Queued);if(r.Direct!=null)r.Direct=r.Direct.Select(Map).ToArray();Data.Write("run",r);}
 resolved.Clear();undo=null;
 }
 async Task<int> Recover(string[] candidates,string[] presentPaths=null){
 // Do not relocate during a session with an active image queue.
 if(run!=null||cfg.Fingerprints.Count+cfg.Anchors.Count==0||candidates.Length==0)return 0;
 var files=new Dictionary<string,FileStamp>(cfg.Fingerprints,CI);var dirs=new Dictionary<string,FolderAnchor[]>(cfg.Anchors,CI);
 var moves=await Task.Run(()=>FindRelocations(candidates,files,dirs,presentPaths==null?null:presentPaths.ToHashSet(CI)));if(moves.Count==0||run!=null)return 0;
 Data.Write("before-relocate-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"),cfg);Relocate(moves);Save();return moves.Count;
 }
}