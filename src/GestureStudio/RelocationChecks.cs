partial class Studio{
 void CheckRelocation(string sample){
 var fixture=Directory.CreateDirectory(Path.Combine(Data.Home,"relocation-test")).FullName;
 var old=Directory.CreateDirectory(Path.Combine(fixture,"old")).FullName;
 string one=Path.Combine(old,"one.jpg"),two=Path.Combine(old,"two.jpg");File.WriteAllBytes(one,new byte[]{1,2,3,4,5});File.WriteAllBytes(two,new byte[]{6,7,8,9});
 var a=Fingerprint(one);var b=Fingerprint(two);
 var fingerprints=new Dictionary<string,FileStamp>(CI){{one,a}};
 var anchors=new Dictionary<string,FolderAnchor[]>(CI){{old,new[]{new FolderAnchor("one.jpg",a),new FolderAnchor("two.jpg",b)}}};
 var next=Path.Combine(fixture,"renamed");Directory.Move(old,next);var newOne=Path.Combine(next,"new-one.jpg");File.Move(Path.Combine(next,"one.jpg"),newOne);
 var moves=FindRelocations(new[]{newOne,Path.Combine(next,"two.jpg")},fingerprints,anchors);
 if(moves.GetValueOrDefault(old)!=next||moves.GetValueOrDefault(one)!=newOne||MapPath(Path.Combine(old,"other.jpg"),moves)!=Path.Combine(next,"other.jpg"))throw new Exception("relocation inference");
 var original=cfg.Tags;var originalIds=cfg.Fingerprints;var originalAnchors=cfg.Anchors;
 cfg.Tags=new(CI){{one,256},{old,128}};cfg.Fingerprints=fingerprints;cfg.Anchors=anchors;
 Relocate(moves);if(cfg.Tags.GetValueOrDefault(newOne)!=256||cfg.Tags.GetValueOrDefault(next)!=128||cfg.Fingerprints.GetValueOrDefault(newOne)!=a)throw new Exception("metadata relocation");
 var pack=JsonSerializer.Deserialize<TagPack>(JsonSerializer.Serialize(PackTags(),Data.opt),Data.opt);if(pack.Tags[newOne]!=256||pack.Anchors[next].Length!=2)throw new Exception("tag pack");
 var separate=Directory.CreateDirectory(Path.Combine(fixture,"separate")).FullName;
 var movedAgain=Path.Combine(separate,"standalone.jpg");File.Move(newOne,movedAgain);
 Relocate(new Dictionary<string,string>(CI){{newOne,movedAgain}});
 if((Effective(movedAgain)&(128|256))!=(128|256))throw new Exception("inherited relocation");
 cfg.Tags=original;cfg.Fingerprints=originalIds;cfg.Anchors=originalAnchors;resolved.Clear();
 }}