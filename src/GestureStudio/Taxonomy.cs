global using Mask=System.Numerics.BigInteger;
class MaskConverter:System.Text.Json.Serialization.JsonConverter<Mask>{
 public override Mask Read(ref Utf8JsonReader reader,Type type,JsonSerializerOptions options){
 if(reader.TokenType==JsonTokenType.String)return Mask.Parse(reader.GetString(),System.Globalization.CultureInfo.InvariantCulture);
 using var doc=JsonDocument.ParseValue(ref reader);return Mask.Parse(doc.RootElement.GetRawText(),System.Globalization.CultureInfo.InvariantCulture);}
 public override void Write(Utf8JsonWriter writer,Mask value,JsonSerializerOptions options)=>writer.WriteStringValue(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
}
record UserGroup(string Id,string Name,bool Single,string[] Subjects,string Icon="tag");
record UserTag(string Id,int Slot,string Name,string Group,string Icon="tag");
record GroupDef(string Id,string Name,bool Single,int[] Tags,string[] Subjects,string Requires=null,string Icon=null);
partial class Studio{
 const int SlotCount=1024,CustomStart=128;
 static Mask Bit(int i)=>Mask.One<<i;
 static readonly Mask AllTags=Bit(SlotCount)-1;
 static string[] names=new string[SlotCount];
 static Mask[] conflicts=new Mask[SlotCount];
 static int[][] groups;
 static string[] category;
 static GroupDef[] definitions;
 static Mask activeBits,costumeBits,subjectBits; static Mask[] groupMasks;
 static int[] orderedTags;
 static readonly string[] builtInNames={
 "Портреты","Животные","Предметы","В одежде","Без одежды","Мужчины","Женщины","Позы","Ноги","Руки","Пейзажи","Люди","Техника","Группа","Спереди","Сзади","Сбоку","Три четверти","Сильный ракурс / сокращение","Торс","В полный рост","Голова","Лес","Горы","Вода","Город","Небо","Птицы","Млекопитающие","Рептилии",
 "Архитектура","Плечевой пояс","Спина","Таз","Стоя","Сидя","Лёжа","На коленях","На корточках","В воздухе","Статичная","Динамичная","Повседневная","Историческая","Спортивная","Фантастическая","Доспехи","Драпировки","Сверху","Снизу","На уровне объекта","Рыбы","Амфибии","Насекомые","Паукообразные","Морские беспозвоночные","Лапы","Крылья","Хвост","Шерсть","Перья","Чешуя","Панцирь","Поля","Пустыня","Побережье","Болота","Джунгли","Пещеры","Холмы","Экстерьер","Интерьер","Архитектурные детали","Руины","Историческая","Современная","Индустриальная","Фантастическая","Двери","Окна","Арки","Колонны","Лестницы","Крыши","Бытовые предметы","Мебель","Посуда","Инструменты","Украшения","Одежда","Еда","Скульптуры","Растения","Одиночный предмет","Натюрморт","Наземный транспорт","Авиация","Водный транспорт","Космическая техника","Роботы","Механизмы","Промышленное оборудование","Холодное оружие","Огнестрельное оружие","Общий вид","Технические детали","Внутреннее устройство","В полный рост","По колено","По пояс","По грудь","По плечи","Крупный план","Деталь","По бёдра"};
 static string BuiltKey(int i)=>"b"+i;
 static string[] Keys(params int[] a)=>a.Select(BuiltKey).ToArray();
 static GroupDef G(string id,string label,bool single,int[] tags,int[] subjects=null,int requires=-1)=>new(id,label,single,tags,subjects==null?Array.Empty<string>():Keys(subjects),requires<0?null:BuiltKey(requires));
 static GroupDef[] BuiltGroups()=>new[]{
 G("subject","Основная категория",false,new[]{11,1,2,10,12,30}),
 G("reference","Тип референса",false,new[]{7,0},new[]{11,1}),
 G("body","Части тела",false,new[]{9,8,19,31,32,33,56,57,58},new[]{11,1}),
 G("clothes","Одежда",true,new[]{4,3},new[]{11}),
 G("gender","Пол / группа",true,new[]{5,6,13},new[]{11}),
 G("pose","Положение тела",false,new[]{34,35,36,37,38,39},new[]{11}),
 G("motion","Характер позы",true,new[]{40,41},new[]{11}),
 G("costume","Одежда и костюмы",false,new[]{42,43,44,45,46,47},new[]{11},3),
 // Keep the next two slots for conditions in older filter presets.
 G("view","Ракурс",false,new[]{14,15,16,17,48,49,50,18},new[]{11,1,2,12,30}),
 G("camera","Положение камеры",false,new[]{48,49,50},new[]{11,1,2,12,30}),
 G("perspective","Перспектива",false,new[]{18},new[]{11,1,2,12,30}),
 G("terrain","Местность",false,new[]{22,23,24,25,26,63,64,65,66,67,68,69},new[]{10}),
 G("species","Виды животных",false,new[]{27,28,29,51,52,53,54,55},new[]{1}),
 G("cover","Покров животного",false,new[]{59,60,61,62},new[]{1}),
 G("architecture","Тип архитектуры",false,new[]{70,71,72,73},new[]{30}),
 G("archstyle","Стиль архитектуры",false,new[]{74,75,76,77},new[]{30}),
 G("archparts","Элементы архитектуры",false,new[]{78,79,80,81,82,83},new[]{30}),
 G("objects","Виды предметов",false,new[]{84,85,86,87,88,89,90,91,92},new[]{2}),
 G("arrangement","Композиция предметов",false,new[]{93,94},new[]{2}),
 G("machines","Виды техники",false,new[]{95,96,97,98,99,100,101,102,103},new[]{12}),
 G("machinedetail","Детализация техники",false,new[]{104,105,106},new[]{12}),
 G("crop","Кроп",true,new[]{107,108,114,109,110,111,112,113},new[]{11})};
 void BuildTaxonomy(){
 cfg.UserGroups??=new();cfg.UserTags??=new();cfg.NextTagSlot=Math.Max(CustomStart,Math.Max(cfg.NextTagSlot,cfg.UserTags.Select(t=>t.Slot+1).DefaultIfEmpty(CustomStart).Max()));
 names=new string[SlotCount];Array.Copy(builtInNames,names,builtInNames.Length);
 foreach(var t in cfg.UserTags)if(t.Slot>=CustomStart&&t.Slot<SlotCount)names[t.Slot]=t.Name;
 for(int j=0;j<cfg.UserTags.Count;j++)if(cfg.UserTags[j].Group is "camera" or "perspective")cfg.UserTags[j]=cfg.UserTags[j] with{Group="view"};
 foreach(var list in new[]{cfg.OpenGroups,cfg.PinnedGroups})if(list.Remove("camera")|list.Remove("perspective"))list.Add("view");
 var all=BuiltGroups().Concat(cfg.UserGroups.Select(g=>new GroupDef(g.Id,g.Name,g.Single,Array.Empty<int>(),g.Subjects??Array.Empty<string>(),null,g.Icon))).ToArray();
 definitions=all.Select(g=>g with{Tags=g.Tags.Concat(cfg.UserTags.Where(t=>t.Group==g.Id&&t.Slot>=CustomStart&&t.Slot<SlotCount).Select(t=>t.Slot)).Distinct().ToArray()}).ToArray();
 groups=definitions.Select(g=>g.Tags).ToArray();category=definitions.Select(g=>g.Name).ToArray();
 groupMasks=groups.Select(g=>g.Aggregate(Mask.Zero,(m,x)=>m|Bit(x))).ToArray();subjectBits=groupMasks[0];costumeBits=groupMasks[Array.FindIndex(definitions,g=>g.Id=="costume")];
 orderedTags=groups.SelectMany(x=>x).Distinct().ToArray();activeBits=orderedTags.Aggregate(Mask.Zero,(m,i)=>m|Bit(i));
 conflicts=new Mask[SlotCount];int[] old={4,124|2048,123|2048,22,14,8262,8230,0,0,0,0,6,0,96};
 for(int i=0;i<old.Length;i++)conflicts[i]=old[i];
 foreach(var g in definitions.Where(g=>g.Single)){var mask=g.Tags.Aggregate(Mask.Zero,(m,i)=>m|Bit(i));foreach(int i in g.Tags)conflicts[i]|=mask&~Bit(i);}
 resolved.Clear();}
 Mask KeyMask(string key){if(key==null)return 0;if(key.StartsWith("b")&&int.TryParse(key.AsSpan(1),out int id)&&id>=0&&id<builtInNames.Length)return Bit(id);var t=cfg.UserTags.FirstOrDefault(x=>x.Id==key);return t==null?Mask.Zero:Bit(t.Slot);}
 string TagKey(int i)=>i<CustomStart?BuiltKey(i):cfg.UserTags.FirstOrDefault(x=>x.Slot==i)?.Id;
 Mask SubjectMask(GroupDef g)=>g.Subjects.Aggregate(Mask.Zero,(m,k)=>m|KeyMask(k));
 static Mask CategoryBits(int i)=>groupMasks[i];
 bool Relevant(int g,Mask mask,Mask extra=default){
 if(g==0)return true;var group=definitions[g];var subjects=mask&CategoryBits(0);var present=(mask|extra)&CategoryBits(g);
 if(group.Requires!=null&&(mask&KeyMask(group.Requires))==0)return false;
 if(group.Id=="gender"&&subjects!=0&&(subjects&Bit(11))==0)return false;
 return present!=0||subjects==0||group.Subjects.Length==0||(subjects&SubjectMask(group))!=0;}
 bool TagRelevant(int i,Mask mask,Mask extra=default){
 if(((mask|extra)&Bit(i))!=0)return true;var subjects=mask&CategoryBits(0);if(subjects==0)return true;
 if(i is 56 or 57 or 58)return (subjects&Bit(1))!=0;
 if(i is 8 or 9 or 19 or 31 or 32 or 33)return (subjects&Bit(11))!=0;
 return true;}
 static IEnumerable<int> SetBits(Mask bits){bits&=AllTags;while(bits!=0){var bit=bits&-bits;yield return (int)bit.GetBitLength()-1;bits-=bit;}}
 static string Summary(Mask mask){
 var main=groups[0].Where(i=>(mask&Bit(i))!=0).Select(i=>names[i]);var other=orderedTags.Where(i=>(CategoryBits(0)&Bit(i))==0&&(mask&Bit(i))!=0).Select(i=>names[i]);
 string a=string.Join(" · ",main),b=string.Join(" · ",other);return a.Length==0?b.Length==0?"Нет тегов":b:b.Length==0?a:a+"  |  "+b;}
 static void TagText(TextBlock label,Mask mask){
 var m=mask&CategoryBits(0);var other=mask&~CategoryBits(0)&activeBits;
 label.Text="";label.Inlines.Clear();label.ToolTip=Summary(mask);
 if(m!=0)label.Inlines.Add(new System.Windows.Documents.Run(Summary(m)){Foreground=accentText,FontWeight=FontWeights.SemiBold});
 if(m!=0&&other!=0)label.Inlines.Add(new System.Windows.Documents.Run("  |  "){Foreground=Surface(muted)});
 if(other!=0||m==0)label.Inlines.Add(new System.Windows.Documents.Run(Summary(other)){Foreground=Surface(muted)});
 }
 static FrameworkElement TagSection(int g,UIElement row){
 var head=T(category[g],g==0?14:12,g==0?mint:muted);head.FontWeight=g==0?FontWeights.SemiBold:FontWeights.Normal;
 if(g!=0){
 var key=definitions[g].Icon;if(key!=null&&paths.TryGetValue(key,out var geo)){var shape=new System.Windows.Shapes.Path{Data=Geometry.Parse(geo),Stroke=Surface(muted),StrokeThickness=1.6,Stretch=Stretch.Uniform,Width=13,Height=13,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(7,0,0,0)};return Col(Row(shape,head),row);}return Col(head,row);}
 return new Border{Child=Col(head,row),Padding=new Thickness(5),Margin=new Thickness(2,5,2,6),Background=Surface("#383A3E"),CornerRadius=new CornerRadius(8),BorderBrush=accent,BorderThickness=new Thickness(1)};}
 string TagIcon(int i){
 if(i>=107&&i<=114)return "cropTag";
  if(paths.ContainsKey("topic"+i))return "topic"+i;
 if(i>=CustomStart)return cfg.UserTags.FirstOrDefault(t=>t.Slot==i)?.Icon is string k&&paths.ContainsKey(k)?k:"tag";
 if(i>=107)return "finder";
 if(i==30)return "topic25";
 if(i>=95)return "topic12";if(i>=84)return "topic2";if(i>=70)return "topic25";if(i>=63)return "topic10";if(i>=51)return "topic1";if(i>=48)return "topic14";if(i>=42)return "topic3";if(i>=34)return "topic7";return "topic19";}
}



