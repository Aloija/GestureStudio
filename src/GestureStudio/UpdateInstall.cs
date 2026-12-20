partial class Studio{
 static readonly string[] programFiles={"GestureStudio.exe","onnxruntime.dll","onnxruntime_providers_shared.dll","LICENSE","ThirdPartyNotices.txt","MobileSAM-LICENSE.txt"};
 static void CleanUpdate(string stage){
  try{
   if(!Directory.Exists(stage)||File.GetAttributes(stage).HasFlag(FileAttributes.ReparsePoint))return;
   foreach(string file in programFiles.Append("package.zip"))File.Delete(Path.Combine(stage,file));
   Directory.Delete(stage);
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static void ReplaceProgram(string stage,string target,Action restart){
  // Keep the previous portable installation separate from settings and user files.
  string backup=Path.Combine(stage,"previous.zip");
  using(var zip=ZipFile.Open(backup,ZipArchiveMode.Create)){
   foreach(string name in programFiles){
    var old=Path.Combine(target,name);
    if(File.Exists(old))zip.CreateEntryFromFile(old,name,CompressionLevel.NoCompression);
   }
  }
  var replaced=new List<string>();
  try{
   foreach(string name in programFiles){
    string dest=Path.Combine(target,name);
    string temp=Path.Combine(stage,"new-"+name);
    File.Copy(Path.Combine(stage,name),temp);
    File.Move(temp,dest,true);replaced.Add(name);
   }
   restart();
  }catch{
   using var zip=ZipFile.OpenRead(backup);
   foreach(string name in replaced){
    string dest=Path.Combine(target,name);
    if(zip.GetEntry(name) is {} entry)entry.ExtractToFile(dest,true);else File.Delete(dest);
   }
   throw;
  }
 }
 static bool UpdateStage(string name)=>name.StartsWith(".gs-update-",StringComparison.Ordinal)
  &&Guid.TryParseExact(name[11..],"N",out _);
 static void ApplyUpdate(string[] args){
  var stage=new DirectoryInfo(AppContext.BaseDirectory);
  if(!UpdateStage(stage.Name)||stage.Parent==null||args.Length!=3||!int.TryParse(args[1],out int pid))return;
  try{
   using var parent=Process.GetProcessById(pid);
   if(!parent.WaitForExit(60000))return;
  }catch(ArgumentException){}
  string home=stage.Parent.FullName;
  string app=Path.Combine(home,programFiles[0]);
  if(!File.Exists(app))return;
  void Restart(bool success){
   var start=new ProcessStartInfo(app){UseShellExecute=false,WorkingDirectory=home};
   start.ArgumentList.Add(success?"--updated":"--update-failed");start.ArgumentList.Add(stage.Name);
   start.ArgumentList.Add(Environment.ProcessId.ToString());
   using var child=Process.Start(start)??throw new IOException("Не удалось перезапустить приложение.");
  }
  try{
   if(args[2]!=buildNumber.ToString())throw new InvalidDataException("Сборка не соответствует выпуску.");
   ReplaceProgram(stage.FullName,home,()=>Restart(true));
  }catch(Exception e){ReportError(e);Restart(false);}
 }
 static async Task FinishUpdate(string[] args){
  if(args.Length!=3||!UpdateStage(args[1])||!int.TryParse(args[2],out int pid))return;
  try{
   using var helper=Process.GetProcessById(pid);
   using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(30));
   await helper.WaitForExitAsync(timeout.Token);
  }catch(ArgumentException){}catch(OperationCanceledException){return;}
  string dir=Path.Combine(AppContext.BaseDirectory,args[1]);
  if(!Directory.Exists(dir)||File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint))return;
  if(args[0]=="--updated"){
   File.Move(Path.Combine(dir,"previous.zip"),Path.Combine(AppContext.BaseDirectory,"GestureStudio.previous.zip"),true);
   CleanUpdate(dir);
  }
 }
}
