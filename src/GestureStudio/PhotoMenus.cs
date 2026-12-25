partial class Studio{
 sealed record PhotoContext(string[] Files,bool Practice,bool Strip,(string Label,Action Click)[] Actions){public Action Selected;}
 System.Windows.Controls.Primitives.Popup photoPopup;

 void OpenPhotoMenu(string path,Window owner,Action finished,params (string Label,Action Click)[] actions)=>
  EditTags(path,false,owner,finished,new PhotoContext(new[]{path},false,false,actions));

 async void CopyPhoto(string path){
  try{var bitmap=await Task.Run(()=>Data.Decode(path,4096));Clipboard.SetImage(bitmap);}
  catch(Exception e){Info("Не удалось скопировать изображение. "+e.Message);}
 }

 void SessionPhotoMenu(string path,bool strip=false){
  if(run==null||path==null||loading||closeDraft!=null||photoPopup!=null||(!strip&&back==0&&run.Phase==3))return;
  var session=run;var wasPaused=paused;paused=true;Tick();
  void Resume(){
   if(run!=session)return;
   if(!wasPaused&&WindowState!=WindowState.Minimized){paused=false;watch.Restart();Tick();}
  }
  try{
   var menu=new PhotoContext(new[]{path},!strip,strip,Array.Empty<(string,Action)>());
   EditTags(path,false,this,Resume,menu);
  }catch{Resume();throw;}
 }

 void PhotoActions(DockPanel body,string path,PhotoContext menu,Action close){
  var files=menu.Files;
  bool AllIn(List<string> list){
   if(files.Length==1)return list.Contains(path,CI);
   var set=list.ToHashSet(CI);return files.All(set.Contains);
  }
  void SetMembership(List<string> list,bool add){
   var targets=files.ToHashSet(CI);
   list.RemoveAll(targets.Contains);if(add)list.AddRange(files);
   Save();
  }
  Button ItemToggle(string label,Action action){
   var b=Small(label,action);
   b.Padding=new Thickness(7,5,7,5);b.Margin=new Thickness(2);return b;
  }
  Button Item(string label,Action action)=>ItemToggle(label,()=>{menu.Selected=action;close();});
  bool starred=AllIn(cfg.Star),blocked=AllIn(cfg.Block);
  var star=Item(starred?"Убрать из избранного":"В избранное",()=>{
   SetMembership(cfg.Star,!starred);
   if(run!=null&&CI.Equals(current,path))Mark(heart,!starred);
  });
  var copy=Item("Копировать",()=>CopyPhoto(path));
  copy.ToolTip="Скопировать изображение · до 4096 пикселей по длинной стороне";
  var folder=Item("Папка",()=>Reveal(path));folder.ToolTip="Открыть расположение";
  Put(body,Row(star,folder,copy),Dock.Top);
  var context=Row();
  foreach(var item in menu.Actions)context.Children.Add(Item(item.Label,item.Click));
  if(menu.Strip)context.Children.Add(Item("Показать следующей",()=>QueueNext(path)));
  Put(body,context,Dock.Top);
  if(menu.Practice){
   var options=Row();Put(body,options,Dock.Top);
   void Toggle(string key,params Button[] buttons){
    options.Children.Clear();
    if(options.Tag as string==key){options.Tag=null;return;}
    options.Tag=key;foreach(var b in buttons)options.Children.Add(b);
   }
   context.Children.Add(ItemToggle("Отображение  ⌄",()=>Toggle("view",
    Item(MenuState("Ч/б",gray),Gray),Item(MenuState("Зеркало",fx),()=>{fx=!fx;Transform();}),
    Item("Повернуть",Rotate),Item("Сбросить масштаб",()=>{zoom=1;offset=default;Transform();}))));
   if(!run.Free&&back==0)context.Children.Add(ItemToggle("Добавить время  ⌄",()=>Toggle("time",
    new[]{5,10,15,30,45,60,120,300}.Select(n=>Item("+"+Clock(n),()=>{
     run.Extra+=n;warning=false;Tick();Checkpoint();
    })).ToArray())));
  }
  var heading=new DockPanel();Put(heading,T("Теги",13,mint),Dock.Left);heading.Children.Add(Rule());Put(body,heading,Dock.Top);
  if(!menu.Practice||back==0){
   var exclude=Item(blocked?"Вернуть в практику":"Исключить из практики",()=>{
    if(menu.Practice&&!blocked){Block();return;}
    SetMembership(cfg.Block,!blocked);
    if(menu.Strip&&!blocked){
     pool.Remove(path);if(run.Queued==path)run.Queued=null;
     Checkpoint();if(pool.Count==0)HideStrip();else DrawStrip();
    }
   });
   exclude.HorizontalAlignment=HorizontalAlignment.Left;
   Put(body,exclude,Dock.Bottom);
  }
 }
}
