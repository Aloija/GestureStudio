record FilterClause(Mask Include,Mask Exclude,Mask Missing=default,Mask Required=default,Mask AnyGroups=default);
partial class Studio{
 static readonly FilterClause EmptyClause=new(0,0);
 static Dictionary<int,FilterClause> CopyClauses(Dictionary<int,FilterClause> src)=>src==null?new():new(src);
 static string[] Priorities(int subject)=>subject switch{
 11=>new[]{"reference","gender","clothes","body","pose","motion","crop","costume","view"},
 1=>new[]{"species","reference","body","cover","view"},
 2=>new[]{"objects","arrangement","view"},
 10=>new[]{"terrain"},
 12=>new[]{"machines","machinedetail","view"},
 30=>new[]{"architecture","archstyle","archparts","view"},
 _=>Array.Empty<string>()};
 static bool OldView(int i)=>definitions[i].Id is "camera" or "perspective";
 IEnumerable<int> GroupOrder(int subject,Mask context=default){
 if(subject<0)return EditorGroupOrder(0).Skip(1);
  var order=cfg.TagOrder.Concat(Priorities(subject)).Distinct().ToArray();return Enumerable.Range(1,groups.Length-1).Where(i=>!OldView(i)).OrderBy(i=>{int rank=Array.IndexOf(order,definitions[i].Id);return rank<0?100+i:rank;});}
 IEnumerable<int> EditorGroupOrder(Mask mask){
 var roots=groups[0].Where(i=>(mask&Bit(i))!=0).ToArray();
 if(roots.Length==0)roots=groups[0];
 return new[]{0}.Concat(roots.SelectMany(s=>GroupOrder(s).Where(g=>GroupForSubject(g,s)))).Concat(Enumerable.Range(1,groups.Length-1)).Where(i=>!OldView(i)).Distinct();}
 bool GroupForSubject(int g,int subject){
 if(g==0)return true;if(subject<0)return true;
 var def=definitions[g];return def.Subjects.Length==0||(SubjectMask(def)&Bit(subject))!=0;}
 bool GroupForTab(int g,int subject,Mask positive){
 return GroupForSubject(g,subject)&&(definitions[g].Requires==null||(positive&KeyMask(definitions[g].Requires))!=0);}
 bool TagForSubject(int tag,int subject){
 if(subject<0)return true;
 if(tag is 56 or 57 or 58)return subject==1;
 if(tag is 8 or 9 or 19 or 31 or 32 or 33)return subject==11;
 return true;}
 Mask CompatibleMask(int subject,Mask mask){
 Mask result=0;
 for(int g=1;g<groups.Length;g++)if(GroupForSubject(g,subject))
 foreach(int i in groups[g])if(TagForSubject(i,subject))result|=Bit(i);
 return result&mask;}
 Mask CompatibleGroupMask(int subject,Mask mask){
 Mask result=0;foreach(int g in SetBits(mask))if(g>0&&g<groups.Length&&GroupForSubject(g,subject))result|=Bit(g);return result;}
 int[] TabSubjects(Mask positive,Mask negative=default){
 var selected=positive&subjectBits;
 return groups[0].Where(i=>selected==0?(negative&Bit(i))==0:(selected&Bit(i))!=0).ToArray();}
 Dictionary<int,FilterClause> SplitLegacy(ref Mask mask,ref Mask deny){
 var result=new Dictionary<int,FilterClause>();var root=mask&subjectBits;if(root==0)return result;
 foreach(int i in groups[0].Where(i=>(root&Bit(i))!=0))result[i]=new(CompatibleMask(i,mask),CompatibleMask(i,deny));
 mask=root;deny&=subjectBits;return result;}
 static Mask InsertCropGroup(Mask bits){
  int index=Array.FindIndex(definitions,g=>g.Id=="crop");
  var lower=Bit(index)-1;
  return (bits&lower)|((bits&~lower)<<1);
 }
 void MigrateFilters(){
 if(cfg.FilterSchema>=2)return;
 if(cfg.FilterSchema==1){
  // Saved group masks use array positions. Crop was inserted before custom groups.
  void Shift(Dictionary<int,FilterClause> tabs){
   if(tabs==null)return;
   foreach(var key in tabs.Keys.ToArray()){
    var c=tabs[key];
    tabs[key]=c with{Missing=InsertCropGroup(c.Missing),Required=InsertCropGroup(c.Required),AnyGroups=InsertCropGroup(c.AnyGroups)};
   }
  }
  if(cfg.UserGroups.Count>0){
   Shift(cfg.SubjectFilters);
   foreach(var tabs in cfg.SubjectPresets.Values)Shift(tabs);
   foreach(var preset in cfg.PracticePresets.Values.Concat(cfg.Sessions.Values))Shift(preset.Subjects);
   if(File.Exists(Data.FileOf("run")))try{
    var r=Data.Read<Run>("run");if(r.SubjectFilters!=null){Shift(r.SubjectFilters);Data.Write("run",r);}
   }catch(Exception e){Debug.WriteLine(e);}
  }
  cfg.FilterSchema=2;return;
 }
 cfg.SubjectFilters=SplitLegacy(ref cfg.Filter,ref cfg.Deny);
 foreach(var kv in cfg.Filters){if(kv.Value.Length<2)continue;var m=kv.Value[0];var d=kv.Value[1];cfg.SubjectPresets[kv.Key]=SplitLegacy(ref m,ref d);kv.Value[0]=m;kv.Value[1]=d;}
 if(File.Exists(Data.FileOf("run"))){try{var r=Data.Read<Run>("run");if(r.TagMask.HasValue){var m=r.TagMask.Value;var d=r.Deny??0;r.SubjectFilters=SplitLegacy(ref m,ref d);r.TagMask=m;r.Deny=d;Data.Write("run",r);}}catch{}}
 cfg.FilterSchema=2;}
 static bool ClauseMatches(Mask mask,FilterClause clause){
 if((mask&clause.Exclude)!=0)return false;
 Mask need=clause.Include;
 if(need!=0)foreach(var g in SetBits(clause.AnyGroups)){
 if(g>=groups.Length)continue;var selected=CategoryBits(g)&need;
 if(selected!=0&&(mask&selected)==0)return false;need&=~selected;}
 if((mask&need)!=need)return false;
 foreach(int g in SetBits(clause.Missing|clause.Required)){if(g>=groups.Length)continue;if(((mask&CategoryBits(g))!=0)!=((clause.Required&Bit(g))!=0))return false;}return true;}
 static bool MatchesFilter(Mask photo,Mask positive,Mask negative,Dictionary<int,FilterClause> tabs){
 if((photo&negative)!=0)return false;var roots=positive&subjectBits;
 if(roots==0)return (photo&positive)==positive;
 // Each selected primary category is an alternative, with independent conditions.
 foreach(int s in SetBits(roots&photo))if(ClauseMatches(photo,tabs?.GetValueOrDefault(s)??EmptyClause)&&(photo&(positive&~subjectBits))==(positive&~subjectBits))return true;
 return false;}
 static void CycleBits(ref Mask positive,ref Mask negative,int j,bool root=false){
 var bit=Bit(j);if((positive&bit)!=0){positive&=~bit;negative|=bit;}else if((negative&bit)!=0)negative&=~bit;else positive=root?positive|bit:Toggle(positive,j);}
 FilterClause MainClause(int subject){
 return (cfg.Filter&subjectBits)==0?new(cfg.Filter&~subjectBits,cfg.Deny&~subjectBits):cfg.SubjectFilters.GetValueOrDefault(subject)??EmptyClause;}
 void ChangeMainRoot(int subject){
 bool hadRoots=(cfg.Filter&subjectBits)!=0;var prior=MainClause(subject);CycleBits(ref cfg.Filter,ref cfg.Deny,subject,true);
 if((cfg.Filter&Bit(subject))!=0){
 cfg.SubjectFilters[subject]=hadRoots?EmptyClause:new(CompatibleMask(subject,prior.Include),CompatibleMask(subject,prior.Exclude));
 cfg.Filter&=subjectBits;cfg.Deny&=subjectBits;
 }else cfg.SubjectFilters.Remove(subject);
 }
 void Cycle(int j,int subject=-1){
 if((Bit(j)&subjectBits)!=0){ChangeMainRoot(j);return;}
 if((cfg.Filter&subjectBits)==0){CycleBits(ref cfg.Filter,ref cfg.Deny,j);if((cfg.Filter&Bit(3))==0){cfg.Filter&=~costumeBits;cfg.Deny&=~costumeBits;}return;}
 if(subject<0||((cfg.Filter&Bit(subject))==0))return;
 var c=MainClause(subject);var a=c.Include;var b=c.Exclude;if((a&Bit(j))!=0){a&=~Bit(j);b|=Bit(j);}else if((b&Bit(j))!=0)b&=~Bit(j);else a|=Bit(j);
 if((a&Bit(3))==0){a&=~costumeBits;b&=~costumeBits;}
 Mask any=c.AnyGroups;for(int g=1;g<groups.Length;g++)if((CategoryBits(g)&Bit(j))!=0&&(conflicts[j]&a&~Bit(j))!=0)any|=Bit(g);
 cfg.SubjectFilters[subject]=c with{Include=a,Exclude=b,AnyGroups=any};}
 static void RemoveClauseBits(Dictionary<int,FilterClause> tabs,Mask bits){
 if(tabs==null)return;foreach(var key in tabs.Keys.ToArray()){if((Bit(key)&bits)!=0)tabs.Remove(key);else{var c=tabs[key];tabs[key]=c with{Include=c.Include&~bits,Exclude=c.Exclude&~bits};}}}
}

