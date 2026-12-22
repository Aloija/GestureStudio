using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;

partial class Studio{
 const string ProjectUrl="https://github.com/Aloija/GestureStudio";
 const string ReleaseApi="https://api.github.com/repos/Aloija/GestureStudio/releases/latest";
 const long UpdateLimit=400L*1024*1024;
 static readonly HttpClient updateHttp=new(){Timeout=TimeSpan.FromMinutes(10)};
 static readonly string appVersion=typeof(Studio).Assembly.GetName().Version.ToString(3);
 static readonly long buildNumber=long.Parse(typeof(Studio).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(x=>x.Key=="BuildNumber").Value);
 record UpdatePackage(long Number,string Url,long Size,string Hash);
 UpdatePackage available;
 bool updating,checking;
 string updateStatus="Проверка ещё не выполнялась";
 TextBlock updateLabel;
 Button checkButton,installButton;
 FrameworkElement UpdatePage(){
  updateLabel=T(updateStatus,15);
  checkButton=Small("Проверить обновления",CheckUpdates);
  installButton=Small("Обновить",InstallUpdate,true);
  ShowUpdateStatus(updateStatus);
  return Col(Card(T("Gesture Studio  "+appVersion,23,mint),T("Сборка "+buildNumber,13,muted),
   Small("GitHub",()=>Process.Start(new ProcessStartInfo(ProjectUrl){UseShellExecute=true}))),
   Card(T("Обновления",18,mint),updateLabel,Row(checkButton,installButton)));
 }
 void ShowUpdateStatus(string text){
  updateStatus=text;
  if(updateLabel==null)return;
  updateLabel.Text=text;checkButton.IsEnabled=!checking&&!updating;
  installButton.Visibility=available==null?Visibility.Collapsed:Visibility.Visible;
  installButton.IsEnabled=!checking&&!updating;
 }
 static UpdatePackage ReadRelease(JsonElement release){
  var tag=release.GetProperty("tag_name").GetString();
  if(tag==null||!tag.StartsWith("build-",StringComparison.Ordinal)||tag.Length!=20||
     !long.TryParse(tag.AsSpan(6),System.Globalization.NumberStyles.None,null,out long number)||
     release.GetProperty("draft").GetBoolean()||release.GetProperty("prerelease").GetBoolean())throw new InvalidDataException();
  var asset=release.GetProperty("assets").EnumerateArray().Single(a=>{
   string n=a.GetProperty("name").GetString();
   return n.StartsWith("GestureStudio-",StringComparison.Ordinal)&&n.EndsWith("-win-x64.zip",StringComparison.Ordinal);
  });
  var url=asset.GetProperty("browser_download_url").GetString();
  var digest=asset.GetProperty("digest").GetString();
  long size=asset.GetProperty("size").GetInt64();
  if(size<=0||size>UpdateLimit||digest==null||digest.Length!=71||!digest.StartsWith("sha256:")||
     !digest.Skip(7).All(Uri.IsHexDigit)||url!=$"{ProjectUrl}/releases/download/{tag}/{asset.GetProperty("name").GetString()}")throw new InvalidDataException();
  return new(number,url,size,digest[7..]);
 }
 static (string Url,string Hash) WebAsset(string tag,string html){
  string prefix=$"/Aloija/GestureStudio/releases/download/{tag}/";
  var link=new System.Text.RegularExpressions.Regex(@"href=""("+System.Text.RegularExpressions.Regex.Escape(prefix)+@"GestureStudio-[0-9]+\.[0-9]+(?:\.[0-9]+)?-win-x64\.zip)""");
  var row=html.Split("</li>").Single(x=>link.IsMatch(x));
  var path=link.Match(row).Groups[1].Value;
  var match=System.Text.RegularExpressions.Regex.Match(row,@"value=""sha256:([a-fA-F0-9]{64})""");
  if(!match.Success)throw new InvalidDataException();
  return ("https://github.com"+path,match.Groups[1].Value);
 }
 static async Task<UpdatePackage> WebRelease(System.Threading.CancellationToken token){
  using var latest=await updateHttp.SendAsync(new HttpRequestMessage(HttpMethod.Head,ProjectUrl+"/releases/latest"),token);
  latest.EnsureSuccessStatusCode();
  var uri=latest.RequestMessage.RequestUri;
  var tag=uri.Segments.Last();
  if(uri.AbsoluteUri!=ProjectUrl+"/releases/tag/"+tag||tag.Length!=20||!tag.StartsWith("build-",StringComparison.Ordinal)||
     !long.TryParse(tag.AsSpan(6),System.Globalization.NumberStyles.None,null,out long number))throw new InvalidDataException();
  var html=await updateHttp.GetStringAsync(ProjectUrl+"/releases/expanded_assets/"+tag,token);
  var (url,hash)=WebAsset(tag,html);
  using var archive=await updateHttp.SendAsync(new HttpRequestMessage(HttpMethod.Head,url),token);
  archive.EnsureSuccessStatusCode();
  long size=archive.Content.Headers.ContentLength??0;
  if(size<=0||size>UpdateLimit)throw new InvalidDataException();
  return new(number,url,size,hash);
 }
 static async Task<UpdatePackage> LatestRelease(System.Threading.CancellationToken token){
  using var request=new HttpRequestMessage(HttpMethod.Get,ReleaseApi);
  request.Headers.UserAgent.ParseAdd("GestureStudio/"+appVersion);
  using var response=await updateHttp.SendAsync(request,token);
  if((int)response.StatusCode is 403 or 429)return await WebRelease(token);
  if(response.StatusCode==System.Net.HttpStatusCode.NotFound)return null;
  response.EnsureSuccessStatusCode();
  using var doc=JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(token));
  return ReadRelease(doc.RootElement);
 }
 async void CheckUpdates(){
  if(checking||updating)return;
  checking=true;available=null;ShowUpdateStatus("Проверяю обновления…");
  try{
   using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(30));
   var package=await LatestRelease(timeout.Token);
   if(package==null){updateStatus="Опубликованных сборок пока нет";return;}
   if(package.Number>buildNumber)available=package;
   updateStatus=available==null?"Установлена последняя сборка":$"Доступна сборка {package.Number} · {package.Size/1048576d:N0} МБ";
  }catch(Exception e){
   updateStatus=e is HttpRequestException or OperationCanceledException?"Не удалось связаться с GitHub. Повтори проверку позже.":"Не удалось проверить данные выпуска на GitHub.";
  }finally{checking=false;ShowUpdateStatus(updateStatus);}
 }
 static async Task FetchUpdate(UpdatePackage package,string stage,IProgress<int> progress){
  using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(10));
  var token=timeout.Token;
  using var response=await updateHttp.GetAsync(package.Url,HttpCompletionOption.ResponseHeadersRead,token);
  response.EnsureSuccessStatusCode();
  await using var source=await response.Content.ReadAsStreamAsync(token);
  string archive=Path.Combine(stage,"package.zip");
  await using(var target=new FileStream(archive,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true)){
   byte[] buffer=new byte[81920];int read,last=-1;long total=0;
   while((read=await source.ReadAsync(buffer,token))>0){
    total+=read;if(total>package.Size)throw new InvalidDataException("Неверный размер архива.");
    await target.WriteAsync(buffer.AsMemory(0,read),token);
    int percent=(int)(100*total/package.Size);
    if(last!=percent)progress.Report(last=percent);
   }
   if(total!=package.Size)throw new InvalidDataException("Загрузка прервана.");
  }
  ExtractUpdate(archive,stage,package.Hash);
  File.Delete(archive);
  // Probe the downloaded build with isolated settings before the current app exits.
  var probe=Directory.CreateTempSubdirectory("GestureStudio-check-");
  try{
   var start=new ProcessStartInfo(Path.Combine(stage,programFiles[0]),"--startup-test"){
    WorkingDirectory=probe.FullName,UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden};
   using var child=Process.Start(start)??throw new IOException("Не удалось проверить запуск.");
   using var deadline=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(40));
   await child.WaitForExitAsync(deadline.Token);
   if(child.ExitCode!=0||!File.ReadAllText(Path.Combine(probe.FullName,"startup-result.txt")).EndsWith(" Build="+package.Number))
    throw new InvalidDataException("Проверка запуска новой сборки не пройдена.");
  }finally{try{probe.Delete(true);}catch(IOException){}catch(UnauthorizedAccessException){}}

 }
 static void ExtractUpdate(string archive,string stage,string hash){
  using var input=File.OpenRead(archive);
  if(!StringComparer.OrdinalIgnoreCase.Equals(Convert.ToHexString(SHA256.HashData(input)),hash))
   throw new InvalidDataException("Контрольная сумма архива не совпадает.");
  input.Position=0;using var zip=new ZipArchive(input,ZipArchiveMode.Read);
  if(zip.Entries.Count!=programFiles.Length||zip.Entries.Sum(e=>e.Length)>UpdateLimit)throw new InvalidDataException("Неверный состав архива.");
  foreach(string name in programFiles){
   var entry=zip.GetEntry(name);
   if(entry==null||entry.Length==0)throw new InvalidDataException("В архиве отсутствует "+name);
   entry.ExtractToFile(Path.Combine(stage,name));
  }
 }
 async void InstallUpdate(){
  if(available==null||checking||updating)return;
  if(!CI.Equals(Path.GetFileName(Environment.ProcessPath),programFiles[0])){Info("Обновление доступно для автономной сборки.");return;}
  if(run!=null||busy.Count!=0||identityWorking){Info("Заверши занятие и дождись окончания индексации.");return;}
  if(Ask(this,"Скачать обновление и перезапустить Gesture Studio? Настройки и библиотека сохранятся.","Обновление",MessageBoxButton.YesNo,yes:"Обновить",no:"Отмена")!=MessageBoxResult.Yes)return;
  var package=available;
  string stage=Path.Combine(AppContext.BaseDirectory,".gs-update-"+Guid.NewGuid().ToString("N"));
  updating=true;ShowUpdateStatus("Загрузка…");
  var progress=new Progress<int>(p=>{if(updating)ShowUpdateStatus($"Загрузка · {p}%");});
  bool launched=false;
  try{
   Directory.CreateDirectory(stage);
   await Task.Run(()=>FetchUpdate(package,stage,progress));
   if(!IsLoaded||run!=null||busy.Count!=0||identityWorking||exitOptions==null){
    ShowUpdateStatus("Установка отменена. Повтори обновление в настройках.");return;
   }
   Save();
   var start=new ProcessStartInfo(Path.Combine(stage,programFiles[0])){WorkingDirectory=stage,UseShellExecute=false};
   start.ArgumentList.Add("--apply-update");start.ArgumentList.Add(Environment.ProcessId.ToString());
   start.ArgumentList.Add(package.Number.ToString());
   using var helper=Process.Start(start)??throw new IOException("Не удалось запустить обновление.");
   launched=true;Close();
  }catch(Exception e){ShowUpdateStatus("Обновление не установлено. "+e.Message);}
  finally{
   if(!launched)CleanUpdate(stage);
   updating=false;ShowUpdateStatus(updateStatus);
  }
 }
}
