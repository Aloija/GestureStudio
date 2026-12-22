partial class Studio{
 static void CheckUpdatesOffline(string root){
  string dir=Directory.CreateDirectory(Path.Combine(root,"update-check")).FullName;
  var stage=Directory.CreateDirectory(Path.Combine(dir,".gs-update-"+Guid.NewGuid().ToString("N")));
  if(!UpdateStage(stage.Name)||UpdateStage(".gs-update-.."))throw new Exception("Staging directory");
  string file=Path.Combine(stage.FullName,"package.zip");
  using(var zip=ZipFile.Open(file,ZipArchiveMode.Create)){
   foreach(string name in programFiles){
    File.WriteAllText(Path.Combine(dir,name),"old");
    using var writer=new StreamWriter(zip.CreateEntry(name).Open());writer.Write("new");
   }
  }
  var digest=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file)));
  const string tag="build-20991231235959",asset="GestureStudio-2.3.4-win-x64.zip";
  var release=ReadRelease(JsonSerializer.SerializeToElement(new{tag_name=tag,draft=false,prerelease=false,assets=new[]{
   new{name=asset,size=new FileInfo(file).Length,digest="sha256:"+digest,browser_download_url=ProjectUrl+"/releases/download/"+tag+"/"+asset}
  }}));
  var web=WebAsset(tag,$"<li><a href=\"/Aloija/GestureStudio/releases/download/{tag}/{asset}\"></a><clipboard-copy value=\"sha256:{digest}\"></clipboard-copy></li>");
  if(web.Url!=release.Url||web.Hash!=release.Hash)throw new Exception("Web release");
  if(release.Number<=buildNumber)throw new Exception("Release comparison");
  try{ExtractUpdate(file,stage.FullName,new string('0',64));throw new Exception("Digest mismatch allowed");}catch(InvalidDataException){}
  ExtractUpdate(file,stage.FullName,release.Hash);
  try{ReplaceProgram(stage.FullName,dir,()=>throw new IOException("test"));throw new Exception("Rollback missing");}catch(IOException){}
  if(programFiles.Any(n=>File.ReadAllText(Path.Combine(dir,n))!="old"))throw new Exception("Rollback");
  File.Delete(Path.Combine(stage.FullName,"previous.zip"));
  bool restarted=false;
  ReplaceProgram(stage.FullName,dir,()=>restarted=true);
  if(!restarted||programFiles.Any(n=>File.ReadAllText(Path.Combine(dir,n))!="new"))throw new Exception("Install");
 }
}
