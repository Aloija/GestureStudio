partial class Studio{
 HashSet<string> selectedDirs=new(CI);List<Branch> shownDirs=new();string dirAnchor;
 void ChooseDir(Branch n,ModifierKeys mods){
 int first=shownDirs.FindIndex(x=>x.Key==dirAnchor),last=shownDirs.IndexOf(n);
 if(!mods.HasFlag(ModifierKeys.Control))selectedDirs.Clear();
 if(mods.HasFlag(ModifierKeys.Shift)&&first>=0){for(int i=Math.Min(first,last);i<=Math.Max(first,last);i++)selectedDirs.Add(shownDirs[i].Key);}
 else{if(!selectedDirs.Add(n.Key))selectedDirs.Remove(n.Key);dirAnchor=n.Key;}
 if(inspector?.Visibility==Visibility.Visible&&!brushMode)folderTargets=MenuTargets(n).Select(x=>x.Path).ToArray();active=n;selection.Clear();anchor=-1;galleryScroll.ScrollToTop();HighlightDirs();if(fileSearch.Text.Length>0)fileSearch.Clear();else ReloadGallery();
 if(selectedDirs.Count>1)treeInfo.Text="Выбрано папок: "+selectedDirs.Count;}
 void Context(string title,params (string label,Action act)[] items){
 var popup=new System.Windows.Controls.Primitives.Popup{Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint,StaysOpen=false,AllowsTransparency=true};
 var stack=Col(Single(title,13,mint),Rule());
 foreach(var pair in items){if(pair.act==null)continue;var b=Small("",()=>{popup.IsOpen=false;Dispatcher.BeginInvoke(pair.act);});b.Content=new TextBlock{Text=pair.label,Width=218};b.Margin=new Thickness(1);b.Background=Ink("#37393D");b.MouseEnter+=(_,_)=>b.Background=Ink("#555962");b.MouseLeave+=(_,_)=>b.Background=Ink("#37393D");stack.Children.Add(b);}
 popup.Child=new Border{Child=stack,Width=258,Background=Ink(panel),CornerRadius=new CornerRadius(10),Padding=new Thickness(8),BorderThickness=new Thickness(1),BorderBrush=Ink("#61646A")};popup.IsOpen=true;}
 void RemoveBranches(Branch[] nodes){
 if(nodes.Length==0)return;
 var what=nodes.Length==1?nodes[0].Path:"Выбрано папок: "+nodes.Length;
 if(MessageBox.Show(what+"\n\nУбрать из списка вместе с подпапками? Фото и теги сохранятся. Папку можно снова добавить через «＋ Добавить».",Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 DropBranches(nodes);Save();UpdateCount();BuildTree();}
 void DropBranches(Branch[] nodes){
 foreach(var n in nodes){
 if(n.Parent==null)cfg.Folders.Remove(n.Root);
 else if(!n.Root.Removed(n.Path))n.Root.Hidden.Add(n.Path);}
 while(active!=null&&(!cfg.Folders.Contains(active.Root)||active.Root.Removed(active.Path)))active=active.Parent;
 selectedDirs.Clear();dirAnchor=null;selection.Clear();anchor=-1;galleryScroll.ScrollToTop();}
 Branch[] MenuTargets(Branch n)=>selectedDirs.Contains(n.Key)?shownDirs.Where(x=>selectedDirs.Contains(x.Key)).ToArray():new[]{n};
 void DirMenu(Branch n){
 var nodes=MenuTargets(n);var dirs=nodes.Select(x=>x.Path).Distinct(CI).ToArray();
 Context(dirs.Length==1?n.Title:$"Папок: {dirs.Length}",
 ("Назначить теги",()=>{InspectTags(dirs);}),
 ("Убрать из списка",()=>RemoveBranches(nodes)),
 ("Обновить индекс",()=>{foreach(var f in nodes.Select(x=>x.Root).Distinct())Index(f,true);}),
 ("Открыть расположение",dirs.Length==1?()=>System.Diagnostics.Process.Start("explorer.exe","\""+n.Path+"\""):null),
 ("Сменить путь папки",dirs.Length==1?()=>MoveLocation(n.Path):null),
 ("Настройки источника…",dirs.Length==1?()=>{RootOptions(n.Root);}:null));}
 void PhotoMenu(int index){
 var file=results[index];if(!selection.Contains(file)){selection.Clear();SelectOne(index,false);}
 var files=selection.ToArray();
 void Change(List<string> list,bool add){var set=new HashSet<string>(files,CI);list.RemoveAll(f=>set.Contains(f));if(add)list.AddRange(files);Save();if(collection>0)Lists(collection==2);else ReloadGallery();}
 bool star=files.All(cfg.Star.Contains),blocked=files.All(cfg.Block.Contains);
 Context(files.Length==1?Path.GetFileName(file):$"Фото: {files.Length}",("Просмотреть",()=>PreviewPhoto(index)),
 ("Назначить теги",()=>{Batch();}),
 (star?"Убрать из избранного":"В избранное",()=>Change(cfg.Star,!star)),(blocked?"Вернуть в практику":"Исключить из практики",()=>Change(cfg.Block,!blocked)),
 ("Открыть расположение",()=>Reveal(file)),("Выбрать все",AllPhotos),("Снять выделение",()=>{selection.Clear();anchor=-1;Highlights();}));}
 Button TagButton(int i,Action click){
 var b=Small("",click);b.Padding=new Thickness(6,6,6,6);b.Margin=new Thickness(2);
 b.Content=Row(Glyph(b,TagIcon(i),16),new TextBlock{Text=" "+names[i],FontSize=13});return b;}
}