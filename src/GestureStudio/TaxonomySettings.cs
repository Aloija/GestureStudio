partial class Studio{
 static string NewTagId()=>Guid.NewGuid().ToString("N");
 void RemoveUserTags(IEnumerable<UserTag> items){
 var gone=items.ToArray();Mask bits=gone.Aggregate(Mask.Zero,(m,t)=>m|Bit(t.Slot));
 foreach(var k in cfg.Tags.Keys.ToArray()){var old=cfg.Tags[k];var next=old&~bits;if(RuleOff(old)!=AllTags)next&=~RemoveBits(bits);if(next==0)cfg.Tags.Remove(k);else cfg.Tags[k]=next;}
 cfg.Filter&=~bits;cfg.Deny&=~bits;RemoveClauseBits(cfg.SubjectFilters,bits);foreach(var tabs in cfg.SubjectPresets.Values)RemoveClauseBits(tabs,bits);foreach(var pair in cfg.Filters.Values)for(int i=0;i<pair.Length;i++)pair[i]&=~bits;
 cfg.UserTags.RemoveAll(t=>gone.Any(x=>x.Id==t.Id));var ids=gone.Select(x=>x.Id).ToHashSet();
 cfg.UserGroups=cfg.UserGroups.Select(g=>g with{Subjects=(g.Subjects??Array.Empty<string>()).Where(x=>!ids.Contains(x)).ToArray()}).ToList();
 if(File.Exists(Data.FileOf("run"))&&run==null){var saved=Data.Read<Run>("run");if(saved.TagMask.HasValue)saved.TagMask=saved.TagMask.Value&~bits;if(saved.Deny.HasValue)saved.Deny=saved.Deny.Value&~bits;RemoveClauseBits(saved.SubjectFilters,bits);Data.Write("run",saved);}
 undo=null;paintMask=0;ClearGalleryTags();}
 FrameworkElement TaxonomySettings(){
 if(run!=null)return Card(T("Категории и теги",17,mint),T("Заверши текущую сессию, чтобы изменить структуру тегов.",14,muted));
 var page=Col();var chooser=Pick(Array.Empty<string>(),"",false);chooser.Width=250;var list=Col();var form=Col();
 int[] menuOrder=Array.Empty<int>();string selected="subject";bool refreshing=false;
 string[] iconKeys={"tag","topic11","topic1","topic2","topic10","topic12","topic25","topic0","topic7","topic3","topic9","topic8","topic14","topic23","heart","clock"};
 string[] icons={"Ярлык","Люди","Животные","Предметы","Пейзажи","Техника","Архитектура","Портрет","Поза","Одежда","Руки","Ноги","Ракурс","Горы","Сердце","Время"};
 void Refresh(){
 refreshing=true;BuildTaxonomy();menuOrder=EditorGroupOrder(0).ToArray();chooser.ItemsSource=menuOrder.Select(i=>definitions[i].Name).ToArray();chooser.SelectedIndex=Math.Max(0,Array.FindIndex(menuOrder,i=>definitions[i].Id==selected));selected=definitions[menuOrder[chooser.SelectedIndex]].Id;refreshing=false;PaintList();}
 void Commit(){Save();Refresh();form.Children.Clear();}
 string Clean(TextBox box){string n=box.Text.Trim();if(n.Length==0||n.Length>48)throw new InvalidOperationException("Введи название от 1 до 48 символов.");return n;}
 void Backup(){Data.Write("before-taxonomy-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"),cfg);}
 void EditGroup(UserGroup existing=null){
 form.Children.Clear();var name=Box(existing?.Name??"",220);var chosen=new HashSet<string>(existing?.Subjects??Array.Empty<string>());
 bool exclusive=existing?.Single??false;var groupIcon=Pick(icons,"",false);groupIcon.Width=150;groupIcon.SelectedIndex=Math.Max(0,Array.IndexOf(iconKeys,existing?.Icon??"tag"));
 var choices=Row();foreach(int i in groups[0]){
 var key=TagKey(i);Button chip=null;chip=TagButton(i,()=>{if(!chosen.Add(key))chosen.Remove(key);Mark(chip,chosen.Contains(key));});Mark(chip,chosen.Contains(key));choices.Children.Add(chip);}
 var save=Small("Сохранить",()=>{
 try{var n=Clean(name);if(definitions.Any(g=>g.Id!=existing?.Id&&CI.Equals(g.Name,n)))throw new InvalidOperationException("Категория с таким названием уже есть.");
 var group=new UserGroup(existing?.Id??NewTagId(),n,exclusive,chosen.ToArray(),iconKeys[groupIcon.SelectedIndex]);
 if(existing!=null){int ix=cfg.UserGroups.FindIndex(x=>x.Id==existing.Id);cfg.UserGroups[ix]=group;}else cfg.UserGroups.Add(group);
 selected=group.Id;Commit();}catch(Exception e){Info(e.Message);}},true);
 form.Children.Add(Card(T(existing==null?"Новая категория":"Изменить категорию",16,mint),Row(T("Название",13),name),Row(T("Иконка",13),groupIcon),C("Только один тег в категории",exclusive,v=>exclusive=v),T("Показывать для выбранных основных категорий. Если ничего не выбрано — для всех.",13,muted),choices,Row(save,Small("Отмена",()=>form.Children.Clear()))));name.Focus();}
 void EditTag(UserTag existing=null){
 form.Children.Clear();var group=definitions.First(g=>g.Id==selected);
 var name=Box(existing?.Name??"",220);var ico=Pick(icons,"",false);ico.Width=150;ico.SelectedIndex=Math.Max(0,Array.IndexOf(iconKeys,existing?.Icon??"tag"));
 var save=Small("Сохранить",()=>{
 try{string n=Clean(name);if(group.Tags.Any(i=>i!=existing?.Slot&&CI.Equals(names[i],n)))throw new InvalidOperationException("Такой тег уже есть в этой категории.");
 if(existing!=null){int ix=cfg.UserTags.FindIndex(t=>t.Id==existing.Id);cfg.UserTags[ix]=existing with{Name=n,Icon=iconKeys[ico.SelectedIndex]};}
 else{if(cfg.NextTagSlot>=SlotCount)throw new InvalidOperationException("Достигнут лимит пользовательских тегов.");cfg.UserTags.Add(new(NewTagId(),cfg.NextTagSlot++,n,selected,iconKeys[ico.SelectedIndex]));}
 Commit();}catch(Exception e){Info(e.Message);}},true);
 form.Children.Add(Card(T(existing==null?"Новый тег":"Изменить тег",16,mint),Row(T("Название",13),name),Row(T("Иконка",13),ico),Row(save,Small("Отмена",()=>form.Children.Clear()))));name.Focus();}
 void ConfirmRemove(string label,Action action){
 if(MessageBox.Show(this,$"Удалить «{label}»? Назначения этих тегов будут удалены из разметки и фильтров. Перед удалением сохранится резервная копия настроек.",Title,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 try{Backup();action();Commit();}catch(Exception e){Info(e.Message);}}

 void ShiftTag(UserTag t,int delta){var siblings=cfg.UserTags.Where(x=>x.Group==t.Group).ToList();int j=siblings.IndexOf(t)+delta;if(j<0||j>=siblings.Count)return;int a=cfg.UserTags.IndexOf(t),b=cfg.UserTags.IndexOf(siblings[j]);(cfg.UserTags[a],cfg.UserTags[b])=(cfg.UserTags[b],cfg.UserTags[a]);Commit();}
 void PaintList(){
 list.Children.Clear();var group=definitions.First(g=>g.Id==selected);var custom=cfg.UserGroups.FirstOrDefault(g=>g.Id==selected);
 if(selected!="subject"){
  void Move(int delta){
   var order=menuOrder.Skip(1).Select(i=>definitions[i].Id).ToList();int k=order.IndexOf(selected),j=k+delta;
   if(k<0||j<0||j>=order.Count)return;(order[k],order[j])=(order[j],order[k]);cfg.TagOrder=order;Commit();
  }
  list.Children.Add(Row(C("Показывать группу",!cfg.HiddenGroups.Contains(selected),on=>{if(on)cfg.HiddenGroups.Remove(selected);else cfg.HiddenGroups.Add(selected);}),C("Закрепить",cfg.PinnedGroups.Contains(selected),on=>{if(on)cfg.PinnedGroups.Add(selected);else cfg.PinnedGroups.Remove(selected);}),Small("↑",()=>Move(-1)),Small("↓",()=>Move(1))));
 }
 list.Children.Add(Row(Small("Сбросить вид и порядок",()=>{cfg.TagOrder.Clear();cfg.HiddenGroups.Clear();cfg.HiddenTags.Clear();cfg.PinnedGroups.Clear();Commit();})));
 var head=Row(Small("+ Тег",()=>EditTag(),true));if(custom!=null){
 head.Children.Add(Small("Изменить",()=>EditGroup(custom)));head.Children.Add(Small("Удалить",()=>ConfirmRemove(custom.Name,()=>{RemoveUserTags(cfg.UserTags.Where(t=>t.Group==custom.Id));cfg.UserGroups.RemoveAll(g=>g.Id==custom.Id);selected="subject";})));}list.Children.Add(head);
 var native=Row();foreach(int i in group.Tags.Where(i=>i<CustomStart)){var btn=TagButton(i,()=>{Flip(cfg.HiddenTags,TagKey(i));Commit();});Mark(btn,!cfg.HiddenTags.Contains(TagKey(i)));btn.ToolTip="Показывать при разметке и поиске. Назначенные теги сохранятся";native.Children.Add(btn);}
 if(native.Children.Count>0)list.Children.Add(TagSection(Array.FindIndex(definitions,g=>g.Id==selected),native));
 foreach(var t in cfg.UserTags.Where(t=>t.Group==selected)){
 var line=new DockPanel();Put(line,Small("×",()=>ConfirmRemove(t.Name,()=>RemoveUserTags(new[]{t}))),Dock.Right);Put(line,Small("Изменить",()=>EditTag(t)),Dock.Right);Put(line,Small("↓",()=>ShiftTag(t,1)),Dock.Right);Put(line,Small("↑",()=>ShiftTag(t,-1)),Dock.Right);
 var b=TagButton(t.Slot,()=>EditTag(t));b.HorizontalAlignment=HorizontalAlignment.Left;b.Background=Surface(panel);line.Children.Add(b);list.Children.Add(line);}
 if(group.Tags.Length==0)list.Children.Add(T("Добавь первый тег в эту категорию.",13,muted));}
 chooser.SelectionChanged+=(_,_)=>{if(refreshing||chooser.SelectedIndex<0)return;selected=definitions[menuOrder[chooser.SelectedIndex]].Id;form.Children.Clear();PaintList();};
 page.Children.Add(T("Категории и теги",17,mint));page.Children.Add(T("Собственные теги можно добавлять в любую группу, включая основные категории.",13,muted));
 page.Children.Add(Row(chooser,Small("+ Категория",()=>EditGroup())));page.Children.Add(form);page.Children.Add(list);
 Refresh();var scroll=SlimScroll(page);scroll.MaxHeight=440;return scroll;}
}


