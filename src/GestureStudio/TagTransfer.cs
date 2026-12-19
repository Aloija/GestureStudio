partial class Studio{
 record TagPack(int Version,int TagVersion,string[] Roots,Dictionary<string,Mask> Tags,Dictionary<string,FileStamp> Fingerprints,Dictionary<string,FolderAnchor[]> Anchors,UserGroup[] UserGroups=null,UserTag[] UserTags=null);
 TagPack PackTags(){
 var src=cfg.Folders.Select(f=>f.Path).ToHashSet(CI);
 foreach(var p in cfg.Tags.Keys)if(!src.Any(r=>Folder.Within(p,r)))src.Add(Data.extensions.Contains(Path.GetExtension(p))?Path.GetDirectoryName(p):p);
 return new(1,5,src.ToArray(),new(cfg.Tags,CI),new(cfg.Fingerprints,CI),new(cfg.Anchors,CI),cfg.UserGroups.ToArray(),cfg.UserTags.ToArray());}
 async void ExportTags(){
 var dialog=new Microsoft.Win32.SaveFileDialog{FileName="GestureStudio-tags-"+DateTime.Now.ToString("yyyyMMdd"),Filter="Разметка Gesture Studio|*.json"};
 if(dialog.ShowDialog(this)!=true)return;
 try{await CaptureIdentity(true);File.WriteAllText(dialog.FileName,JsonSerializer.Serialize(PackTags(),Data.opt));Info($"Экспортировано {cfg.Tags.Count:N0} правил. Сами фотографии в файл не входят.");}catch(Exception ex){Info(ex.Message);}}
 static Mask MergeObsolete(Mask bits){if((bits&Bit(20))!=0)bits|=Bit(7);if((bits&Bit(21))!=0)bits|=Bit(0);return bits&~(Bit(20)|Bit(21));}
 static Mask MergeObsoleteRule(Mask rule){var on=MergeObsolete(rule&AllTags);var off=RuleOff(rule);return on|RemoveBits(off==AllTags?off:MergeObsolete(off)&~on);}
 static Mask UpgradeRule(Mask value,int version){
 if(version>=5)return value;
 long v=(long)value;
 if(version==0)v=(v&127)|(((v>>8)==127?2047:((v>>8)&127))<<16);
 if(version<=1&&v==(8191<<16))v=16383<<16;
 if(version<=3){int off=(int)(v>>16)&16383;return (v&16383)|RemoveBits(off==16383?AllTags:(Mask)off);}
 long removed=(v>>32)&((1L<<30)-1);return (v&((1L<<30)-1))|RemoveBits(removed==((1L<<30)-1)?AllTags:(Mask)removed);}
 (List<UserGroup> groups,List<UserTag> tags,int next,Dictionary<int,int> map) PlanTagImport(TagPack p){
 var cats=cfg.UserGroups.ToList();var tags=cfg.UserTags.ToList();int slot=cfg.NextTagSlot;
 var map=Enumerable.Range(0,builtInNames.Length).ToDictionary(i=>i);
 foreach(var g in p.UserGroups??Array.Empty<UserGroup>()){
 if(g==null||string.IsNullOrWhiteSpace(g.Id)||!Guid.TryParse(g.Id,out _)||string.IsNullOrWhiteSpace(g.Name))throw new InvalidDataException("Некорректная пользовательская категория.");
 if(!cats.Any(x=>x.Id==g.Id))cats.Add(g);}
 var known=BuiltGroups().Select(g=>g.Id).Concat(cats.Select(g=>g.Id)).ToHashSet();
 foreach(var t in p.UserTags??Array.Empty<UserTag>()){
 if(t==null||!Guid.TryParse(t.Id,out _)||t.Slot<CustomStart||t.Slot>=SlotCount||string.IsNullOrWhiteSpace(t.Name)||!known.Contains(t.Group)||map.ContainsKey(t.Slot))throw new InvalidDataException("Некорректный пользовательский тег.");
 var existing=tags.FirstOrDefault(x=>x.Id==t.Id);if(existing!=null){map[t.Slot]=existing.Slot;continue;}
 if(slot>=SlotCount)throw new InvalidOperationException("Достигнут лимит пользовательских тегов.");
 map[t.Slot]=slot;tags.Add(t with{Slot=slot++});}
 return (cats,tags,slot,map);}
 static Mask RemapImportedRule(Mask rule,Dictionary<int,int> map){
 Mask Copy(Mask v){Mask output=0;foreach(int i in SetBits(v))if(map.TryGetValue(i,out var pos))output|=Bit(pos);return output;}
 var off=RuleOff(rule);return Copy(rule&AllTags)|RemoveBits(off==AllTags?AllTags:Copy(off));}
 void ImportTags(){
 if(run!=null||busy.Count!=0||identityWorking){Info("Заверши текущую сессию или индексацию перед импортом.");return;}
 var d=new Microsoft.Win32.OpenFileDialog{Filter="Разметка Gesture Studio|*.json;*.zip"};if(d.ShowDialog(this)!=true)return;
 try{
 TagPack p;
 if(d.FileName.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)){
 using var zip=ZipFile.OpenRead(d.FileName);var item=zip.GetEntry("settings.json")??throw new InvalidDataException("Нет settings.json");
 using var stream=item.Open();var old=JsonSerializer.Deserialize<Settings>(stream,Data.opt);
 p=new(1,old.TagVersion,old.Folders.Select(f=>f.Path).ToArray(),old.Tags,old.Fingerprints,old.Anchors,old.UserGroups.ToArray(),old.UserTags.ToArray());var identityEntry=zip.GetEntry("identities.json");if(identityEntry!=null){using var identityStream=identityEntry.Open();var ids=JsonSerializer.Deserialize<IdentityStore>(identityStream,new JsonSerializerOptions{IncludeFields=true});p=p with{Fingerprints=ids.Files,Anchors=ids.Folders};}}
 else p=JsonSerializer.Deserialize<TagPack>(File.ReadAllText(d.FileName),Data.opt);
 if(p?.Version!=1||p.TagVersion<0||p.TagVersion>5||p.Roots==null||p.Tags==null||p.Roots.Concat(p.Tags.Keys).Any(s=>string.IsNullOrWhiteSpace(s)||!Path.IsPathFullyQualified(s)))throw new InvalidDataException("Неверный формат разметки");
 var w=Dialog("Расположение библиотеки",680,700);
 var roots=p.Roots.ToHashSet(CI);
 foreach(var f in p.Tags.Keys)if(!roots.Any(r=>Folder.Within(f,r)))roots.Add(Data.extensions.Contains(Path.GetExtension(f))?Path.GetDirectoryName(f):f);
 var entries=new Dictionary<string,TextBox>(CI);var list=Col();
 foreach(var root in roots.OrderBy(x=>x,CI)){
 var box=Box(root,370);entries[root]=box;
 list.Children.Add(Card(Single(root,12,muted),Row(box,Small("Выбрать…",()=>{var picker=new Microsoft.Win32.OpenFolderDialog{Title="Новое расположение: "+root};if(picker.ShowDialog(w)==true)box.Text=picker.FolderName;}))));}
 var scroll=SlimScroll(list);scroll.MaxHeight=440;
 void Commit(){
 var moves=new Dictionary<string,string>(CI);
 try{
 foreach(var kv in entries){var dest=Path.TrimEndingDirectorySeparator(Path.GetFullPath(kv.Value.Text.Trim()));if(!CI.Equals(kv.Key,dest))moves[kv.Key]=dest;}
 var plan=PlanTagImport(p);var imported=new Dictionary<string,Mask>(CI);
 foreach(var pair in p.Tags){var value=UpgradeRule(pair.Value,p.TagVersion);if(p.TagVersion>=5)value=RemapImportedRule(value,plan.map);imported.TryAdd(MapPath(pair.Key,moves),MergeObsoleteRule(value));}
 int conflicts=imported.Count(x=>cfg.Tags.TryGetValue(x.Key,out var value)&&value!=x.Value);
 bool overwrite=false;if(conflicts>0){var q=MessageBox.Show(w,$"Конфликтов: {conflicts:N0}.\nЗаменить существующие правила импортированными?\nДа — заменить; нет — сохранить местные.",Title,MessageBoxButton.YesNoCancel);if(q==MessageBoxResult.Cancel)return;overwrite=q==MessageBoxResult.Yes;}
 Data.Write("before-tags-import-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"),cfg);
 cfg.UserGroups=plan.groups;cfg.UserTags=plan.tags;cfg.NextTagSlot=plan.next;BuildTaxonomy();
 foreach(var kv in imported)if(overwrite||!cfg.Tags.ContainsKey(kv.Key))cfg.Tags[kv.Key]=kv.Value;
 foreach(var kv in p.Fingerprints??new())if(kv.Value!=null)cfg.Fingerprints.TryAdd(MapPath(kv.Key,moves),kv.Value);
 foreach(var kv in p.Anchors??new())if(kv.Value!=null)cfg.Anchors.TryAdd(MapPath(kv.Key,moves),kv.Value);
 resolved.Clear();SaveIdentities();Save();w.Close();
 int added=0;
 foreach(var root in roots.Select(r=>MapPath(r,moves)).Distinct(CI))
 if(!cfg.Folders.Any(f=>Folder.Within(root,f.Path))){var f=new Folder{Path=root,Id=KeyFor(root),Enabled=Directory.Exists(root)};cfg.Folders.Add(f);if(f.Enabled)Index(f,false);added++;}
 Save();Info($"Разметка импортирована: {imported.Count:N0} правил. Добавлено источников: {added}.");}
 catch(Exception ex){Info(ex.Message);}}
 var body=Col(T("Сопоставление папок",22),T("Укажи новое расположение каждого источника. Сохрани прежний путь, если папка находится там же.",14,muted),scroll,Row(B("Отмена",w.Close),B("Импортировать",Commit,true)));
 body.Margin=new Thickness(14);w.Content=body;w.ShowDialog();}
 catch(Exception ex){Info(ex.Message);}}
 async void RecoverAll(){
 if(busy.Count!=0||identityWorking||run!=null){Info("Дождись завершения фоновой обработки и сессии.");return;}
 if(MessageBox.Show(this,"Проверить все проиндексированные файлы по сохранённым отпечаткам? На сетевом диске это может занять время.",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 var candidates=cache.Values.SelectMany(x=>x).ToArray();if(candidates.Length==0){Info("Сначала загрузи каталог.");return;}
 var count=await Recover(candidates);Info("Восстановлено привязок: "+count+".");}
}
