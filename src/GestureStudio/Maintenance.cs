partial class Studio{
 static void ReportError(Exception e){
  try{Directory.CreateDirectory(Data.Home);File.AppendAllText(Path.Combine(Data.Home,"errors.log"),DateTime.Now+" "+e+"\n");}catch{}
 }
 string BackupFolder=>string.IsNullOrEmpty(cfg.BackupPath)?Path.Combine(Data.Home,"Backups"):cfg.BackupPath;
 static bool DataFile(string n)=>n is "settings.json" or "identities.json" or "run.json"||System.Text.RegularExpressions.Regex.IsMatch(n,@"^[a-fA-F0-9]{64}\.(gz|dirs\.json)$");
 static void SnapshotZip(string target){
  Directory.CreateDirectory(Path.GetDirectoryName(target));
  var tmp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(var zip=ZipFile.Open(tmp,ZipArchiveMode.Create)){
    foreach(var file in Directory.EnumerateFiles(Data.Home).Where(x=>DataFile(Path.GetFileName(x))))
     zip.CreateEntryFromFile(file,Path.GetFileName(file),CompressionLevel.Fastest);
   }
   File.Move(tmp,target,true);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 bool backing;
 async void Daily(bool manual=false){
  if(backing||(!manual&&!cfg.AutoBackup)||!File.Exists(Data.FileOf("settings")))return;
  backing=true;var folder=BackupFolder;
  try{
   await Task.Run(()=>{
    var file=Path.Combine(folder,DateTime.Now.ToString(manual?"'Manual-'yyyyMMdd-HHmmss'.zip'":"'GestureStudio-Daily-'yyyyMMdd'.zip'"));
    if(!manual&&(File.Exists(file)||Directory.Exists(folder)&&Directory.GetFiles(folder,"GestureStudio-Daily-????????.zip").Any(z=>File.GetLastWriteTimeUtc(z)>=File.GetLastWriteTimeUtc(Data.FileOf("settings")))))return;
    SnapshotZip(file);
    if(!manual)foreach(var old in Directory.GetFiles(folder,"GestureStudio-Daily-????????.zip").Where(f=>System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f),@"^GestureStudio-Daily-\d{8}\.zip$")).OrderDescending().Skip(7))File.Delete(old);
   });
   if(manual)Info("Копия сохранена в "+folder);
  }catch(Exception e){ReportError(e);if(manual)Info(e.Message);}finally{backing=false;}
 }
 static void Unpack(string path,string dest){
  Directory.CreateDirectory(dest);
  using var z=ZipFile.OpenRead(path);
  foreach(var entry in z.Entries.Where(x=>DataFile(x.FullName))){
   if(entry.Length>512L*1024*1024)throw new IOException("Слишком большой файл в копии.");
   entry.ExtractToFile(Path.Combine(dest,entry.FullName),false);
  }
  var settings=JsonSerializer.Deserialize<Settings>(File.ReadAllBytes(Path.Combine(dest,"settings.json")),Data.opt);
  if(settings?.Folders==null||settings.Tags==null||settings.Log==null)throw new InvalidDataException();
  foreach(var f in Directory.GetFiles(dest,"*.json"))using(JsonDocument.Parse(File.ReadAllBytes(f))){}
 }
 static void RecoverStartup(){
  var staged=Path.Combine(Data.Home,"restore-next");
  if(!Directory.Exists(staged))return;
  var before=Path.Combine(Data.Home,"before-restore-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".zip");
  SnapshotZip(before);
  foreach(var f in Directory.GetFiles(staged).Where(x=>DataFile(Path.GetFileName(x))))File.Copy(f,Path.Combine(Data.Home,Path.GetFileName(f)),true);
  foreach(var n in new[]{"run","identities"})if(!File.Exists(Path.Combine(staged,n+".json")))File.Delete(Data.FileOf(n));
  Directory.Move(staged,staged+"-"+Guid.NewGuid().ToString("N"));
 }
 void RestoreZip(){
  if(run!=null||busy.Count>0||identityWorking){Info("Заверши практику и дождись окончания фоновых задач.");return;}
  var pick=new Microsoft.Win32.OpenFileDialog{Filter="Резервная копия|*.zip",InitialDirectory=BackupFolder};
  if(pick.ShowDialog()!=true||MessageBox.Show("Заменить данные из копии при следующем запуске? Текущие данные сохранятся отдельно. Приложение закроется.",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  try{var tmp=Path.Combine(Data.Home,"restore-"+Guid.NewGuid().ToString("N"));Unpack(pick.FileName,tmp);Directory.Move(tmp,Path.Combine(Data.Home,"restore-next"));Close();}catch(Exception e){Info(e.Message);}
 }
 static string preferredCache;
 static int previewQuality=84;
 static string CacheDir=>preferredCache??Path.Combine(Data.Home,"Previews");
 void ConfigureCache(){
  preferredCache=string.IsNullOrEmpty(cfg.PreviewFolder)?null:Path.Combine(cfg.PreviewFolder,"GestureStudio-Previews");
  previewQuality=Math.Clamp(cfg.ThumbQuality,50,100);
 }
 static string PreviewPath(string f){
  var h=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(f.ToUpperInvariant())));
  return Path.Combine(CacheDir,h[..2],h+".jpg");
 }
 static readonly System.Collections.Concurrent.ConcurrentDictionary<string,byte> verified=new(StringComparer.OrdinalIgnoreCase);
 static BitmapSource CachedPhoto(string f,bool validate=false){
  string path=PreviewPath(f);
  try{
   if(File.Exists(path)&&(!validate||!File.Exists(f)||File.GetLastWriteTimeUtc(path)==File.GetLastWriteTimeUtc(f)))return Data.Decode(path,320);
  }catch{}
  var bmp=Data.Decode(f,320);
  var temp=path+Guid.NewGuid().ToString("N");
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   var enc=new JpegBitmapEncoder{QualityLevel=previewQuality};enc.Frames.Add(BitmapFrame.Create(bmp));
   using(var stream=File.Create(temp))enc.Save(stream);
   File.SetLastWriteTimeUtc(temp,File.GetLastWriteTimeUtc(f));File.Move(temp,path,true);
  }catch{try{File.Delete(temp);}catch{}}
  return bmp;
 }
 static long TrimCache(int gb,bool clear=false){
  if(!Directory.Exists(CacheDir))return 0;
  var files=new DirectoryInfo(CacheDir).EnumerateFiles("*.jpg",SearchOption.AllDirectories).Where(x=>x.Name.Length==68).ToArray();
  long total=files.Sum(x=>x.Length);
  foreach(var file in files.OrderBy(f=>f.LastAccessTimeUtc)){
   if(!clear&&total<=gb*1073741824L)break;
   try{long n=file.Length;file.Delete();total-=n;}catch{}
  }
  return total;
 }
 System.Threading.CancellationTokenSource building;
 TextBlock cacheStatus;
 async void CacheWork(int action){
  if(building!=null){if(action!=0)building.Cancel();else cacheStatus.Text="Кеширование выполняется…";return;}
  var status=cacheStatus;int max=cfg.CacheGB;
  try{
   if(action==2&&MessageBox.Show("Удалить локальные миниатюры?",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
   if(action==1){
    building=new();var token=building.Token;
    var paths=cfg.Folders.Where(f=>f.Enabled&&cache.ContainsKey(f.Id)).SelectMany(f=>f.Selected(cache[f.Id])).Distinct(CI).ToArray();
    int failed=0;
    for(int n=0;n<paths.Length&&!token.IsCancellationRequested;n++){
     if(n%20==0)cacheStatus.Text=$"Кеширование · {n:N0} / {paths.Length:N0} · пропущено {failed}";
     try{await Task.Run(()=>CachedPhoto(paths[n],true));}catch{failed++;}
     if(n%1000==999)await Task.Run(()=>TrimCache(max));
    }
   }
   if(action==2){verified.Clear();small.Clear();order.Clear();}
   var size=await Task.Run(()=>TrimCache(max,action==2));
   cacheStatus.Text=$"Миниатюры · {size/1048576d:N0} МБ на диске";
  }catch(Exception e){ReportError(e);}finally{if(action==1){building?.Dispose();building=null;}}
 }
 HashSet<string> offline=new(CI);
 bool probing;
 async void CheckNetwork(){
  if(probing)return;probing=true;
  try{
   var before=offline.ToHashSet(CI);foreach(var f in cfg.Folders.Where(f=>f.Enabled).ToArray()){
    bool available=await Task.Run(()=>Directory.Exists(f.Path)).WaitAsync(TimeSpan.FromSeconds(4)).ContinueWith(t=>t.IsCompletedSuccessfully&&t.Result);
    if(!available)offline.Add(f.Path);
    else if(offline.Remove(f.Path)&&!cache.ContainsKey(f.Id))Index(f,false);
   }
   if(!before.SetEquals(offline)){verified.Clear();small.Clear();order.Clear();if(!managing&&run==null&&folders!=null)CountMatches();else if(managing&&collection==0)Rows();}
  }finally{probing=false;}
 }
 void Maintenance(){
  Daily();CheckNetwork();StartMonitoring();
  var pulse=new DispatcherTimer{Interval=TimeSpan.FromSeconds(45)};int n=0;
  pulse.Tick+=(_,_)=>{CheckNetwork();if(++n%20==0)Daily();};pulse.Start();
  _=Task.Run(()=>{try{TrimCache(cfg.CacheGB);}catch(Exception e){ReportError(e);}});
 }
}
