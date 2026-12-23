global using System;
global using System.IO;
global using System.Linq;
global using System.Collections.Generic;
global using System.Threading.Tasks;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Input;
global using System.Windows.Media;
global using System.Windows.Media.Imaging;
global using System.Windows.Threading;
global using System.Diagnostics;
global using System.Text.Json;
global using System.IO.Compression;
global using Forms=System.Windows.Forms;
class Folder {
 public List<string> Hidden=new();
 public static bool Within(string dir,string parent)=>dir.Equals(parent,StringComparison.OrdinalIgnoreCase)||dir.StartsWith(parent.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);
 public bool Removed(string dir)=>Hidden.Any(p=>Within(dir,p));
 public bool Restore(string dir){
 if(Hidden.RemoveAll(p=>dir.Equals(p,StringComparison.OrdinalIgnoreCase))==0)return false;
 Enabled=true;Choices[dir]=true;return true;}
 public bool OnlyChildren; public Dictionary<string,bool> Choices=new(StringComparer.OrdinalIgnoreCase);
 public bool IsOn(string dir){
 if(!Enabled||Removed(dir))return false;if(dir.Equals(Path,StringComparison.OrdinalIgnoreCase))return !OnlyChildren;
 while(dir!=null&&!dir.Equals(Path,StringComparison.OrdinalIgnoreCase)){if(Choices.TryGetValue(dir,out var on))return on;dir=System.IO.Path.GetDirectoryName(dir);}return Deep;}
 public IEnumerable<string> Selected(string[] files){
 if(!Enabled)return Array.Empty<string>();if(Hidden.Count==0&&Choices.Count==0&&!OnlyChildren)return Deep?files:files.Where(Contains);
 var known=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
 return files.Where(p=>{var dir=System.IO.Path.GetDirectoryName(p);if(!known.TryGetValue(dir,out var on))known[dir]=on=IsOn(dir);return on;});}
 public string Path; public bool Enabled=true,Deep=true; public string Id=Guid.NewGuid().ToString("N"); public int Count=-1;
 public bool Contains(string p)=>Deep?p.StartsWith(System.IO.Path.TrimEndingDirectorySeparator(Path).TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase):string.Equals(System.IO.Path.GetDirectoryName(p),Path,StringComparison.OrdinalIgnoreCase);
}
record Entry(string File,DateTime Date,double Seconds,string Session,int Limit);
record Step(int Count,int Seconds);
class Run { public bool Replay; public string[] Direct;public string Queued;
 public Mask? TagMask,Deny;public Dictionary<int,FilterClause> SubjectFilters;
 public string Id=Guid.NewGuid().ToString("N"), Current="";
 public List<Step> Plan=new(); public List<string> Seen=new();
 // File, Seconds and Limit also deserialize skipped entries saved by earlier versions.
 public record FrameState(string File,double Seconds,int Limit,double? Elapsed=null,int Phase=0,int Extra=0,FrameState AfterBreak=null);
 public Dictionary<string,FrameState> Skipped=new();
 public List<FrameState> Interrupted=new();
 public FrameState AfterBreak;
 public int RestoredLimit;
 public FrameState SnapshotFrame()=>new(Current,Used,Free?0:Memory?Times.Sum():Limit,Elapsed,Phase,Extra,AfterBreak);
 public void RestoreFrame(FrameState frame){
  Current=frame.File;Used=frame.Seconds;Elapsed=frame.Elapsed??(Memory?0:frame.Seconds);
  Phase=frame.Phase;Extra=frame.Extra;AfterBreak=frame.AfterBreak;
  RestoredLimit=Phase==3||Memory||Free?0:frame.Limit;
 }
 public int Done,Phase; public double Elapsed,Used; public int Extra;
 public bool Memory; public int[] Times;
 public int Rest,Every; public bool Free=>Plan.Count==0;
 public int Total=>Plan.Sum(x=>x.Count);
 public int Limit {get{if(Phase==3)return Rest;if(Memory)return Times[Phase];if(RestoredLimit>0)return RestoredLimit;int i=Done;foreach(var s in Plan){if(i<s.Count)return s.Seconds;i-=s.Count;}return 0;}}
}
record FolderChoice(string Path,bool Enabled,bool Deep,bool Only,Dictionary<string,bool> Choices);
class Settings {
 public bool HideTree,FolderLabels,AutoMinimizePause=true,StartFull,HideTimer,MirrorRails,RememberPosition=true,RememberPin,LastPin,SkipSummary,KeepScales,LastPalette,LastTones,RememberOpacity;
 public int PreviewLabels=1,WarnSeconds=5,FocusSeconds=4,Countdown,Voice,UiScale=100,SnapRadius=7,TickLength=10,LineWidth=15;
 public int BlurAmount=12,ThumbQuality=84;public bool MonitorFolders=true,HideOffline,CompactUI,SoundAtStart;public string PreviewFolder="";public double LastAlpha=1;
 public string BaseColor="#242527",TextAccent="";
 public List<string> RecentColors=new();
 public string LineColor="#FFDB91",SoundFile="";
 public bool BreakSound=true,ShowHints=true;
 public HashSet<string> FavoriteTags=new(),ClosedCompact=new();
 public HashSet<string> PinnedGroups=new(),OpenGroups=new(){"subject","gender"},HiddenGroups=new(),HiddenTags=new(),HiddenTools=new();
 public List<string> TagOrder=new();
 public Dictionary<int,string> BrushNames=new();
 public bool AutoBackup=true,AutoNext,SyncTones,KeepTimer=true,AutoFocus,Snap=true,AngleGuide,KeepEffects;
 public int Shade=60,SampleSize=3,PaletteCount=6,ToneCount=11,ExtraTime=30,CacheGB=5,GridAlpha=80,GridWeight=15,GridCustom=8;
 public int Brightness,Contrast,LastGrid,LastLevels; public bool LastGray;public double LastBlur;
 public HashSet<string> ExpandedFolders=new(StringComparer.OrdinalIgnoreCase);
 public string GridColor="#FFFFFF",BackupPath="",LastFolder="";
 public Dictionary<string,string> Keys=new();
 public Dictionary<int,Mask> BrushesByNumber=new();
 public Dictionary<string,PracticePreset> Sessions=new();
 public Dictionary<string,PracticePreset> PracticePresets=new(); public bool DiaryList,HideTags;
 [System.Text.Json.Serialization.JsonIgnore] public Dictionary<string,FileStamp> Fingerprints=new(StringComparer.OrdinalIgnoreCase);
 [System.Text.Json.Serialization.JsonIgnore] public Dictionary<string,FolderAnchor[]> Anchors=new(StringComparer.OrdinalIgnoreCase);
 public Dictionary<string,FolderChoice[]> Sources=new();public Dictionary<string,Mask[]> Filters=new();public List<UserGroup> UserGroups=new();public List<UserTag> UserTags=new();public int NextTagSlot=128;public int FilterSchema;public Dictionary<int,FilterClause> SubjectFilters=new();public Dictionary<string,Dictionary<int,FilterClause>> SubjectPresets=new();public double InspectorHeight=240;
 public double PanelWidth=252;public int TagVersion; public int ThumbSize=138;
 public string OwnAccent,OwnBackground; public bool IsCustomAccent,IsCustomBackground;
 public string Accent="#B1C1D0"; public Mask Filter,Deny; public Dictionary<string,Mask> Tags=new(StringComparer.OrdinalIgnoreCase);
 public List<Folder> Folders=new(); public List<Entry> Log=new();
 public List<string> Star=new(),Block=new(); public Dictionary<string,string> Presets=new();
 public string Color="#000000",Time="60",Number="10",Mix="10x30, 5x60, 2x300",Memory="30,120,30",Rest="0,60";
 public bool BackgroundChosen; public double Overlay=.55; public DateTime SkipBefore; public List<string> Completed=new(); public bool Sound=true,Warn,Exclude,Favorites; public double Volume=.45,W=1040,H=780,X=double.NaN,Y=double.NaN; public int Mode;
}
static class Data {
 public static string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GestureStudio");
 public static JsonSerializerOptions opt=new(){Converters={new MaskConverter()},IncludeFields=true,IgnoreReadOnlyProperties=true,NumberHandling=System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals};
 public static string FileOf(string key)=>Path.Combine(Home,key+".json");
 public static T Read<T>(string k) where T:new()=>File.Exists(FileOf(k))?JsonSerializer.Deserialize<T>(File.ReadAllBytes(FileOf(k)),opt):new();
 public static void Write(string k,object v){
 string f=FileOf(k);File.WriteAllBytes(f+".tmp",JsonSerializer.SerializeToUtf8Bytes(v,opt));File.Move(f+".tmp",f,true);}
 public static string Index(Folder f)=>Path.Combine(Home,f.Id+".gz");
 public static string[] Load(Folder f){using var z=new GZipStream(File.OpenRead(Index(f)),CompressionMode.Decompress);return JsonSerializer.Deserialize<string[]>(z);}
 public static HashSet<string> extensions=new(".jpg .jpeg .jfif .png .bmp .gif .tif .tiff .webp .heic .avif".Split(),StringComparer.OrdinalIgnoreCase);
 public static string[] Scan(Folder f,Action<string[]> partial,Action<int,int,bool> progress=null){
 var found=new List<string>();var files=new List<string>();var dirs=new Stack<string>();dirs.Push(f.Path);
 var clock=Stopwatch.StartNew();void Report(){if(clock.ElapsedMilliseconds<180)return;clock.Restart();progress?.Invoke(files.Count,found.Count,false);}
 while(dirs.Count>0){
 var d=dirs.Pop();found.Add(d);Report();
 foreach(var p in Directory.EnumerateFiles(d))if(extensions.Contains(Path.GetExtension(p))){files.Add(p);Report();if(files.Count==32||files.Count%4000==0)partial(files.ToArray());}
 foreach(var sub in Directory.EnumerateDirectories(d))if((File.GetAttributes(sub)&FileAttributes.ReparsePoint)==0)dirs.Push(sub);
 }
 progress?.Invoke(files.Count,found.Count,true);var a=files.ToArray();var file=Index(f);
 using(var z=new GZipStream(File.Create(file+".tmp"),CompressionLevel.Fastest))JsonSerializer.Serialize(z,a);
 File.Move(file+".tmp",file,true);Write(f.Id+".dirs",found);return a;
 }
 public static BitmapSource Decode(string p,int size=2200){
 using var stream=new FileStream(p,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
 var frame=BitmapFrame.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
 int o=1;
 try{var meta=frame.Metadata as BitmapMetadata;foreach(var key in new[]{"/app1/ifd/{ushort=274}","/ifd/{ushort=274}","/eXIf/ifd/{ushort=274}"}){try{if(meta?.GetQuery(key) is object v){o=Convert.ToInt32(v);break;}}catch{}}}catch{}
 int w=frame.PixelWidth,h=frame.PixelHeight;
 stream.Position=0;var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=stream;
 if(Math.Max(w,h)>size){if(w>=h)b.DecodePixelWidth=size;else b.DecodePixelHeight=size;}b.EndInit();b.Freeze();
 BitmapSource result=b;
 if(o>=2&&o<=8){
 var t=new TransformGroup();if(o is 2 or 5 or 7)t.Children.Add(new ScaleTransform(-1,1));if(o==4)t.Children.Add(new ScaleTransform(1,-1));
 int r=o switch{3=>180,5 or 8=>270,6 or 7=>90,_=>0};if(r!=0)t.Children.Add(new RotateTransform(r));
 result=new TransformedBitmap(b,t);result.Freeze();}
 return result;
 }
 public static BitmapSource Filter(BitmapSource b,bool gray,int levels,int light=0,int contrast=0){
 if(!gray&&levels==0&&light==0&&contrast==0)return b;
 var f=new FormatConvertedBitmap(b,PixelFormats.Bgra32,null,0);int stride=f.PixelWidth*4;var data=new byte[stride*f.PixelHeight];f.CopyPixels(data,stride,0);
 if(levels>1){
 int width=f.PixelWidth,height=f.PixelHeight,r=Math.Clamp(Math.Max(width,height)/600,1,5);
 var tmp=new byte[data.Length];
 for(int pass=0;pass<2;pass++){
 Parallel.For(0,height,y=>{int a=y*stride;for(int x=0;x<width;x++,a+=4){
 int b0=0,g0=0,r0=0,n=0;
 for(int k=Math.Max(-r,-x);k<=Math.Min(r,width-1-x);k++){int j=a+k*4;if(Math.Abs(data[j+1]-data[a+1])>32)continue;b0+=data[j];g0+=data[j+1];r0+=data[j+2];n++;}
 tmp[a]=(byte)((b0+n/2)/n);tmp[a+1]=(byte)((g0+n/2)/n);tmp[a+2]=(byte)((r0+n/2)/n);}});
 Parallel.For(0,height,y=>{int a=y*stride;for(int x=0;x<width;x++,a+=4){
 int b0=0,g0=0,r0=0,n=0;
 for(int k=Math.Max(-r,-y);k<=Math.Min(r,height-1-y);k++){int j=a+k*stride;if(Math.Abs(tmp[j+1]-tmp[a+1])>32)continue;b0+=tmp[j];g0+=tmp[j+1];r0+=tmp[j+2];n++;}
 data[a]=(byte)((b0+n/2)/n);data[a+1]=(byte)((g0+n/2)/n);data[a+2]=(byte)((r0+n/2)/n);}});
 }}
 for(int i=0;i<data.Length;i+=4){
 if(light!=0||contrast!=0)for(int c=i;c<i+3;c++)data[c]=(byte)Math.Clamp((data[c]-128)*(1+contrast/100d)+128+light*2,0,255);
 if(gray&&levels<2)data[i]=data[i+1]=data[i+2]=(byte)((data[i]*19+data[i+1]*183+data[i+2]*54)>>8);}
 if(levels>1)PhotoPalette.Tonal(data,levels,gray);
 var a=BitmapSource.Create(f.PixelWidth,f.PixelHeight,96,96,PixelFormats.Bgra32,null,data,stride);a.Freeze();return a;
 }
}
