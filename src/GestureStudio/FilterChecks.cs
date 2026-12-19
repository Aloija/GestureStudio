partial class Studio{
 void CheckFilterTabs(){
 var old=cfg.Filter;var deny=cfg.Deny;var saved=cfg.SubjectFilters;
 cfg.Filter=cfg.Deny=0;cfg.SubjectFilters=new();
 Cycle(11);Cycle(5,11);Cycle(3,11);Cycle(1);Cycle(27,1);Cycle(14,11);Cycle(16,1);
 Mask human=Bit(11)|Bit(5)|Bit(3)|Bit(14);
 Mask bird=Bit(1)|Bit(27)|Bit(16);
 if((cfg.Filter&subjectBits)!=(Bit(11)|Bit(1)))throw new Exception("two subject selection");
 if(!MatchesFilter(human,cfg.Filter,cfg.Deny,cfg.SubjectFilters)||!MatchesFilter(bird,cfg.Filter,cfg.Deny,cfg.SubjectFilters)||MatchesFilter(human&~Bit(5),cfg.Filter,cfg.Deny,cfg.SubjectFilters)||MatchesFilter(bird&~Bit(27),cfg.Filter,cfg.Deny,cfg.SubjectFilters)||MatchesFilter(Bit(10),cfg.Filter,cfg.Deny,cfg.SubjectFilters))throw new Exception("independent OR filters");
 Cycle(6,11);Cycle(6,11);if(!MatchesFilter(bird,cfg.Filter,cfg.Deny,cfg.SubjectFilters))throw new Exception("category exclusions leak");
 var copy=JsonSerializer.Deserialize<Dictionary<int,FilterClause>>(JsonSerializer.Serialize(cfg.SubjectFilters,Data.opt),Data.opt);
 if(copy[1]!=cfg.SubjectFilters[1]||copy[11]!=cfg.SubjectFilters[11])throw new Exception("filter tabs serialization");
 Mask legacy=Bit(11)|Bit(5)|Bit(1)|Bit(27),excluded=Bit(28);var tabs=SplitLegacy(ref legacy,ref excluded);if(legacy!=(Bit(11)|Bit(1))||tabs[11].Include!=Bit(5)||tabs[1].Include!=Bit(27)||tabs[1].Exclude!=Bit(28)||tabs[11].Exclude!=0)throw new Exception("legacy split");
 int gender=Array.FindIndex(definitions,g=>g.Id=="gender"),species=Array.FindIndex(definitions,g=>g.Id=="species");
 if(GroupForSubject(gender,1)||Relevant(gender,Bit(1)|Bit(5))||GroupOrder(1).First()!=species)throw new Exception("animal grouping");
 ClearGalleryTags();GalleryRoot(3,11);GalleryChange(gender,11,3,5);GalleryRoot(3,1);GalleryChange(species,1,3,27);
 if(!Accept(human)||!Accept(bird)||Accept(human&~Bit(5))||Accept(bird&~Bit(27)))throw new Exception("gallery independent OR");
 GalleryChange(gender,11,2,-1);if(Accept(human)||!Accept(bird)||!Accept(Bit(11)))throw new Exception("gallery missing category");
 ClearGalleryTags();
 var today=new DateTime(2026,12,19);if(Streaks(new[]{today.AddDays(-4),today.AddDays(-3),today.AddDays(-2),today.AddDays(-1),today.AddDays(-1)},today)!=(4,4)||Streaks(new[]{today.AddDays(-4),today.AddDays(-3),today},today)!=(1,2)||Streaks(new[]{today.AddDays(-4)},today)!=(0,1))throw new Exception("streak calculation");
 cfg.Filter=old;cfg.Deny=deny;cfg.SubjectFilters=saved;
 }
}

