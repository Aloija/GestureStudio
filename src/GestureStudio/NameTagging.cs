using System.Text.RegularExpressions;
partial class Studio{
 static readonly (int id,string expression)[] NameKeywords={
 (11,@"people|люди"),(5,@"male|man|men|мужчин\w*|мужск\w*"),(6,@"female|woman|women|girls?|lady|queen|женщин\w*|женск\w*"),(13,@"couples?|duo|group poses?|together|парные позы|групповые позы"),
 (7,@"poses?|gesture drawing|figure drawing|поз[аы]?|наброски"),(0,@"portraits?|portrets?|портрет\w*"),(8,@"legs?|feet|foot|ноги|стопы"),(9,@"hands?|руки|кисти"),
 (3,@"clothed|costumes?|outfits?|dress|armor|armour|knights?|одежда|в одежде|костюм\w*|доспех\w*|рыцар\w*"),(4,@"nude|naked|underwear|lingerie|без одежды|ню|белье"),
 (41,@"action|dynamic|dynamics|fighting|combat|экшен|экшн|динамич\w*"),(40,@"static|static poses?|статич\w*"),
 (18,@"hyper angles?|extreme angles?|foreshortening|strong perspective|хайпер англ|гипер англ|сильный ракурс|сокращение"),
 (14,@"front view|front facing|спереди"),(15,@"back view|rear view|сзади"),(16,@"side view|profile view|сбоку"),(17,@"three quarter|3 quarter|три четверти"),(48,@"top view|from above|сверху"),(49,@"low angle|from below|снизу"),
 (34,@"standing|стоя"),(35,@"sitting|seated|сидя"),(36,@"lying|lying down|лежа"),(37,@"kneeling|on the knees?|на коленях"),(38,@"squatting|crouching|на корточках"),
 (46,@"armor|armour|knights?|доспех\w*|рыцар\w*"),(43,@"historical costumes?|historical clothing|исторический костюм"),(44,@"sportswear|sport clothing|спортивная одежда"),(45,@"fantasy costumes?|fantasy clothing|фэнтези костюм"),
 (10,@"landscapes?|пейзаж\w*"),(22,@"forests?|лес"),(23,@"mountains?|горы"),(63,@"fields?|поля"),(64,@"deserts?|пустыня"),
 (1,@"animals?|животн\w*"),(27,@"birds?|птиц\w*"),(28,@"mammals?|млекопитающ\w*"),(29,@"reptiles?|рептил\w*"),(51,@"fish|рыбы"),(53,@"insects?|насеком\w*"),
 (30,@"architecture|архитектура"),(70,@"exteriors?|экстерьер"),(71,@"interiors?|интерьер"),(73,@"ruins?|руины"),
 (2,@"still life|натюрморт|objects?|предметы"),(94,@"still life|натюрморт"),(85,@"furniture|мебель"),(92,@"plants?|растения"),
 (12,@"vehicles?|machines?|техника"),(95,@"cars?|motorcycles?|trucks?|автомобил\w*"),(96,@"aircraft|airplanes?|самолет\w*"),(99,@"robots?|робот\w*"),
 (102,@"cold weapons?|melee weapons?|холодное оружие"),(103,@"firearms?|огнестрельное оружие")
 };
 static readonly (int id,Regex pattern)[] NamePatterns=NameKeywords.Select(x=>(x.id,new Regex(@"(?<![\p{L}\p{N}])(?:"+x.expression+@")(?![\p{L}\p{N}])",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.Compiled))).ToArray();
 static Mask NameHints(string name){
  name=Regex.Replace(name.Replace('_',' ').Replace('-',' ').Replace('ё','е'),@"\s+"," ");
  Mask hint=0;foreach(var (i,pattern) in NamePatterns)if(pattern.IsMatch(name))hint|=Bit(i);
  if((hint&Bit(13))!=0)hint&=~(Bit(5)|Bit(6));
  foreach(var g in definitions.Where(x=>x.Single)){
   var bits=g.Tags.Aggregate(Mask.Zero,(m,i)=>m|Bit(i));if(SetBits(hint&bits).Skip(1).Any())hint&=~bits;
  }
  var humans=Bit(5)|Bit(6)|Bit(13)|Bit(7)|Bit(0)|Bit(3)|Bit(4)|Bit(41)|Bit(40)|Bit(46);
  if((hint&humans)!=0)hint|=Bit(11);
  if((hint&(Bit(22)|Bit(23)|Bit(63)|Bit(64)))!=0)hint|=Bit(10);
  if((hint&(Bit(27)|Bit(28)|Bit(29)|Bit(51)|Bit(53)))!=0)hint|=Bit(1);
  if((hint&(Bit(85)|Bit(92)|Bit(94)))!=0)hint|=Bit(2);
  if((hint&(Bit(70)|Bit(71)|Bit(73)))!=0)hint|=Bit(30);
  if((hint&(Bit(95)|Bit(96)|Bit(99)|Bit(102)|Bit(103)))!=0)hint|=Bit(12);
  return hint;
 }
 static Mask MergeHints(Mask parent,Mask own){
  if((own&subjectBits)!=0)parent&=~subjectBits;
  foreach(var i in SetBits(own))parent&=~conflicts[i];
  return parent|own;
 }
 static Mask SafeHints(Mask hints,Mask effective,Mask denied){
  Mask add=0;
  if((effective&subjectBits)!=0)hints&=~(subjectBits&~effective);
  foreach(int i in SetBits(hints&activeBits&~effective&~denied)){
   if((conflicts[i]&(effective|add))!=0)continue;
   if((Bit(i)&subjectBits)!=0&&((effective|add)&subjectBits)!=0)continue;
   // Only assign secondary tags compatible with the original or proposed category.
   int g=Array.FindIndex(groups,x=>x.Contains(i));if(g<0)continue;
   var subject=(effective|add)&subjectBits;if(subject==0)subject=hints&subjectBits;
   if(g!=0&&definitions[g].Subjects.Length>0&&!definitions[g].Subjects.Any(k=>int.TryParse(k.AsSpan(1),out var s)&&(subject&Bit(s))!=0))continue;
   if((Bit(i)&costumeBits)!=0&&((effective|add|hints)&Bit(3))==0)continue;
   add|=Bit(i);
  }
  // Apply cannot remove previously assigned values.
  if((Apply(effective,add)&effective)!=effective)return 0;
  return add;
 }
 record AutoTagPlan(Dictionary<string,Mask> Changes,int Folders,int Photos,int Scanned);
 static AutoTagPlan PlanNames(Branch[] roots,Dictionary<string,Mask> original){
  var rules=new Dictionary<string,Mask>(original,CI);var changes=new Dictionary<string,Mask>(CI);
  var effective=new Dictionary<string,Mask>(CI);var denied=new Dictionary<string,Mask>(CI);var hints=new Dictionary<string,Mask>(CI);
  Mask E(string path){if(string.IsNullOrEmpty(path))return 0;if(effective.TryGetValue(path,out var value))return value;return effective[path]=Apply(E(Path.GetDirectoryName(path)),rules.GetValueOrDefault(path));}
  Mask D(string path){if(string.IsNullOrEmpty(path))return 0;if(denied.TryGetValue(path,out var value))return value;return denied[path]=D(Path.GetDirectoryName(path))|RuleOff(original.GetValueOrDefault(path));}
  Mask H(string dir){if(string.IsNullOrEmpty(dir))return 0;if(hints.TryGetValue(dir,out var value))return value;return hints[dir]=MergeHints(H(Path.GetDirectoryName(dir)),NameHints(Path.GetFileName(dir)));}
  var fileHints=new Dictionary<string,Mask>(CI);var allowed=new Dictionary<Branch,Mask>();int scanned=0,photos=0,folders=0;
  Mask Scan(Branch b){
   Mask common=AllTags;bool any=false;
   foreach(var f in b.Files){var e=E(f);var h=MergeHints(H(b.Path),NameHints(Path.GetFileNameWithoutExtension(f)));var add=SafeHints(h,e,D(f));fileHints[f]=add;common&=e|add;scanned++;any=true;if(add!=0)photos++;}
   foreach(var child in b.Children){var c=Scan(child);if(child.Count>0){common&=c;any=true;}}
   return allowed[b]=any?common:0;
  }
  foreach(var b in roots)Scan(b);
  void Put(string p,Mask add){if(add==0)return;var rule=rules.GetValueOrDefault(p);rules[p]=rule|add;changes[p]=rule|add;}
  // Assign to folders only where every descendant permits the same tag. Otherwise use the individual photo.
  void Assign(Branch b,Mask inherited){
   var old=Apply(inherited,original.GetValueOrDefault(b.Path));var add=SafeHints(H(b.Path)&allowed[b],old,D(b.Path));
   if(add!=0){Put(b.Path,add);folders++;}
   var now=Apply(inherited,rules.GetValueOrDefault(b.Path));
   foreach(var f in b.Files){var newEffective=Apply(now,original.GetValueOrDefault(f));Put(f,SafeHints(fileHints[f],newEffective,D(f)));}
   foreach(var child in b.Children)Assign(child,now);
  }
  foreach(var b in roots)Assign(b,E(Path.GetDirectoryName(b.Path)));
  var finalCache=new Dictionary<string,Mask>(CI);
  Mask Final(string path){if(string.IsNullOrEmpty(path))return 0;if(finalCache.TryGetValue(path,out var value))return value;return finalCache[path]=Apply(Final(Path.GetDirectoryName(path)),rules.GetValueOrDefault(path));}
  photos=0;
  foreach(var f in fileHints.Keys){var before=E(f);var after=Final(f);if((before&after)!=before)throw new InvalidOperationException("Авторазметка затронула существующие теги.");if(before!=after)photos++;}
  return new(changes,folders,photos,scanned);
 }
 void CheckNameTags(){
  var f=new Folder{Path=Path.Combine(Data.Home,"Female Action Hyper Angle"),Id="autotest"};
  var a=Path.Combine(f.Path,"001.jpg");var b=Path.Combine(f.Path,"male standing.jpg");var c=Path.Combine(f.Path,"002.jpg");
  var root=Tree(f,new[]{a,b,c},new[]{f.Path});
  var original=new Dictionary<string,Mask>(CI){{b,Bit(5)},{c,Bit(13)}};
  var plan=PlanNames(new[]{root},original);
  Mask Rule(string p)=>plan.Changes.GetValueOrDefault(p,original.GetValueOrDefault(p));
  var ar=Apply(Rule(root.Path),Rule(a));var br=Apply(Rule(root.Path),Rule(b));var cr=Apply(Rule(root.Path),Rule(c));
  if((ar&(Bit(6)|Bit(41)|Bit(18)))!=(Bit(6)|Bit(41)|Bit(18))||(br&Bit(5))==0||(cr&Bit(13))==0||(br&Bit(6))!=0||(cr&Bit(6))!=0)throw new Exception("Name tags");
 }
 async void AutoTagLibrary(){
  if(roots.Count==0||busy.Count!=0){Info("Дождись завершения индексации библиотеки.");return;}
  if(MessageBox.Show(this,"Авторазметка приблизительная. Она ищет ключевые слова в названиях папок и фотографий, не анализируя сами изображения. Уже назначенные теги и ручные исключения сохраняются.\n\nПодготовить разметку для всей библиотеки?",Title,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  var snapshot=roots.ToArray();var original=new Dictionary<string,Mask>(cfg.Tags,CI);
  shell.IsEnabled=false;Cursor=Cursors.Wait;
  try{
   var plan=await Task.Run(()=>PlanNames(snapshot,original));
   shell.IsEnabled=true;Cursor=null;
   if(plan.Changes.Count==0){Info("Новых очевидных тегов не найдено.");return;}
   if(MessageBox.Show(this,$"Проверено {plan.Scanned:N0} фото. Предлагается дополнить разметку {plan.Folders:N0} папок и около {plan.Photos:N0} фото.\n\nПрименить? Перед изменением будет создана резервная копия. Отменить можно Ctrl+Z в библиотеке.",Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   Data.Write("before-name-tags-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"),cfg);
   undo=new(CI);var previous=new Dictionary<string,Mask>(CI);foreach(var (p,rule) in plan.Changes){if(cfg.Tags.GetValueOrDefault(p)!=original.GetValueOrDefault(p))continue;previous[p]=cfg.Tags.GetValueOrDefault(p);cfg.Tags[p]=rule;}undo=previous;
   resolved.Clear();Save();Rows();ReloadGallery();UpdateCount();Info($"Авторазметка применена. Изменено правил: {previous.Count:N0}.");
  }catch(Exception e){Info(e.Message);}finally{shell.IsEnabled=true;Cursor=null;}
 }
}
