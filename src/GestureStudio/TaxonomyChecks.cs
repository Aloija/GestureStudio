partial class Studio{
 void CheckTaxonomy(string path,Action<string> render){
 var views=GroupOrder(11).Where(i=>definitions[i].Id is "view" or "camera" or "perspective").ToArray();
 if(views.Length!=1||!new[]{14,15,16,17,48,49,50,18}.All(groups[views.Single()].Contains))throw new Exception("View group");
 var angle=Bit(16)|Bit(48)|Bit(18);var oldCamera=Array.FindIndex(definitions,d=>d.Id=="camera");
 if(Apply(Bit(11),angle)!=(Bit(11)|angle)||!ClauseMatches(angle,new(angle,0))||ClauseMatches(Bit(16),new(0,0,0,Bit(oldCamera))))throw new Exception("View presets");
 var oldTags=cfg.Tags;var oldFilters=cfg.Filters;var oldF=cfg.Filter;var oldD=cfg.Deny;int oldVersion=cfg.TagVersion;
 var savedGroups=cfg.UserGroups;var savedTags=cfg.UserTags;var savedNext=cfg.NextTagSlot;
 var packedLegacy=(Mask)((1L<<20)|(1L<<21)|(1L<<11)|(1L<<(32+5)));
 cfg.Tags=new(CI){{path,packedLegacy}};cfg.Filters=new(){{"Legacy",new[]{Bit(20),Bit(21)}}};cfg.Filter=Bit(20);cfg.Deny=Bit(21);cfg.TagVersion=4;Migrate();
 if(RuleOn(cfg.Tags[path])!=(Bit(0)|Bit(7)|Bit(11))||RuleOff(cfg.Tags[path])!=Bit(5)||cfg.Filter!=Bit(7)||cfg.Deny!=Bit(0)||cfg.Filters["Legacy"][0]!=Bit(7))throw new Exception("legacy taxonomy migration");
 if(orderedTags.Contains(20)||orderedTags.Contains(21))throw new Exception("obsolete tags");
 if(Apply(Bit(3),Bit(42))!=(Bit(3)|Bit(42))||Apply(Bit(3)|Bit(42),Bit(4))!=Bit(4))throw new Exception("conditional costume");
 if(Relevant(Array.FindIndex(definitions,g=>g.Id=="costume"),Bit(11))||!Relevant(Array.FindIndex(definitions,g=>g.Id=="costume"),Bit(11)|Bit(3)))throw new Exception("costume visibility");
 string group=NewTagId(),one=NewTagId(),two=NewTagId();cfg.UserGroups=new(){new(group,"Test category",true,Keys(11))};
 cfg.UserTags=new(){new(one,150,"First",group),new(two,151,"Second",group)};cfg.NextTagSlot=152;BuildTaxonomy();
 int g=Array.FindIndex(definitions,d=>d.Id==group);
 if(Apply(Bit(150),Bit(151))!=Bit(151)||Relevant(g,Bit(10))||!Relevant(g,Bit(11)))throw new Exception("custom taxonomy");
 cfg.Tags[path]=Bit(151)|RemoveBits(Bit(150));cfg.Filter=Bit(151);cfg.Filters["Custom"]=new[]{Bit(151),Bit(150)};Save();
 var reread=Data.Read<Settings>("settings");if(reread.Tags[path]!=cfg.Tags[path]||reread.Filter!=Bit(151)||reread.UserTags.Count!=2||reread.Filters["Custom"][1]!=Bit(150))throw new Exception("wide mask roundtrip");
 var pack=JsonSerializer.Deserialize<TagPack>(JsonSerializer.Serialize(PackTags(),Data.opt),Data.opt);
 if(pack.Tags[path]!=cfg.Tags[path]||pack.UserTags.Length!=2)throw new Exception("custom export");
 cfg.UserGroups=new();cfg.UserTags=new(){new(NewTagId(),150,"Local","subject")};cfg.NextTagSlot=151;BuildTaxonomy();var result=PlanTagImport(pack);
 if(result.map[150]!=151||result.map[151]!=152||RemapImportedRule(pack.Tags[path],result.map)!=(Bit(152)|RemoveBits(Bit(151))))throw new Exception("custom import slot collision");
 cfg.UserGroups=result.groups;cfg.UserTags=result.tags;cfg.NextTagSlot=result.next;BuildTaxonomy();
 var view=TaxonomySettings();view.Measure(new Size(450,440));view.Arrange(new Rect(0,0,450,440));view.UpdateLayout();
 // Verify actual registry contains all newly requested categories and weapon types.
 if(!groups[0].Contains(30)||!definitions.Single(x=>x.Id=="objects").Tags.Contains(92)||!definitions.Single(x=>x.Id=="machines").Tags.Contains(102)||!definitions.Single(x=>x.Id=="machines").Tags.Contains(103))throw new Exception("built-in taxonomy");
 cfg.Tags=oldTags;cfg.Filters=oldFilters;cfg.Filter=oldF;cfg.Deny=oldD;cfg.TagVersion=oldVersion;cfg.UserGroups=savedGroups;cfg.UserTags=savedTags;cfg.NextTagSlot=savedNext;BuildTaxonomy();Save();
 }
}

