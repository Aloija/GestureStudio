partial class Studio{
 HashSet<string> selectedDirs=new(CI);List<Branch> shownDirs=new();string dirAnchor;
 void ChooseDir(Branch n,ModifierKeys mods){
 int first=shownDirs.FindIndex(x=>x.Key==dirAnchor),last=shownDirs.IndexOf(n);
 if(!mods.HasFlag(ModifierKeys.Control))selectedDirs.Clear();
 if(mods.HasFlag(ModifierKeys.Shift)&&first>=0){for(int i=Math.Min(first,last);i<=Math.Max(first,last);i++)selectedDirs.Add(shownDirs[i].Key);}
 else{if(!selectedDirs.Add(n.Key))selectedDirs.Remove(n.Key);dirAnchor=n.Key;}
 if(inspector?.Visibility==Visibility.Visible&&!filtering&&!brushMode)folderTargets=MenuTargets(n).Select(x=>x.Path).ToArray();RememberPosition();active=n;pendingFolder=null;cfg.LastFolder=n.Key;selection.Clear();anchor=-1;galleryScroll.ScrollToTop();HighlightDirs();if(fileSearch.Text.Length>0)fileSearch.Clear();else ReloadGallery();RestorePosition();
 if(selectedDirs.Count>1)treeInfo.Text="Выбрано папок: "+selectedDirs.Count;}
 void Context(string title,params (string label,Action act)[] items){
 var popup=new System.Windows.Controls.Primitives.Popup{Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint,StaysOpen=false,AllowsTransparency=true};
 var stack=Col(Single(title,13,mint),Rule());
 stack.Width=244;
 foreach(var pair in items)if(pair.act!=null)stack.Children.Add(MenuChoice(pair.label,()=>{popup.IsOpen=false;Dispatcher.BeginInvoke(pair.act);}));
 popup.Child=MenuPanel(stack);popup.IsOpen=true;}
 void RemoveBranches(Branch[] nodes){
 if(nodes.Length==0)return;
 var what=nodes.Length==1?nodes[0].Path:"Выбрано папок: "+nodes.Length;
 if(Ask(what+"\n\nУбрать из списка вместе с подпапками? Фото и теги сохранятся. Папку можно снова добавить через «＋ Добавить».",Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 DropBranches(nodes);Save();UpdateCount();BuildTree();}
 void DropBranches(Branch[] nodes){
 foreach(var n in nodes){
 if(n.Parent==null)cfg.Folders.Remove(n.Root);
 else if(!n.Root.Removed(n.Path))n.Root.Hidden.Add(n.Path);}
 while(active!=null&&(!cfg.Folders.Contains(active.Root)||active.Root.Removed(active.Path)))active=active.Parent;
 selectedDirs.Clear();dirAnchor=null;selection.Clear();anchor=-1;galleryScroll.ScrollToTop();}
 Branch[] MenuTargets(Branch n)=>selectedDirs.Contains(n.Key)&&shownDirs.Contains(n)?shownDirs.Where(x=>selectedDirs.Contains(x.Key)).ToArray():new[]{n};
 void DirMenu(Branch n){
 var nodes=MenuTargets(n);var dirs=nodes.Select(x=>x.Path).Distinct(CI).ToArray();
 Context(dirs.Length==1?n.Title:$"Папок: {dirs.Length}",
 ("Назначить теги",()=>{InspectTags(dirs);}),
 ("Убрать из списка",()=>RemoveBranches(nodes)),
 ("Обновить индекс",()=>{foreach(var f in nodes.Select(x=>x.Root).Distinct())Index(f,true);}),
 ("Открыть расположение",dirs.Length==1?()=>System.Diagnostics.Process.Start("explorer.exe","\""+n.Path+"\""):null),
 ("Сменить путь папки",dirs.Length==1?()=>MoveLocation(n.Path):null),
 ("Настройки источника…",dirs.Length==1?()=>{RootOptions(n.Root);}:null));}
 void ExcludeFromLibrary(string[] files){
 if(files.Length==0)return;
 if(Ask($"Исключить из практики {files.Length:N0} фото?\nФайлы останутся на диске и будут доступны в «Исключённых».",Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 var blocked=cfg.Block.ToHashSet(CI);foreach(var f in files)if(blocked.Add(f))cfg.Block.Add(f);
 Save();selection.Clear();anchor=-1;ReloadGallery();UpdateCount();
 }
 void PhotoMenu(int index){
 var file=results[index];if(!selection.Contains(file)){selection.Clear();SelectOne(index,false);}
 var files=selection.ToArray();
 var menu=new PhotoContext(files,false,false,new (string,Action)[]{
  ("Просмотреть",()=>{var i=results.IndexOf(file);if(i>=0)PreviewPhoto(i);}),("Рисовать",()=>StartFiles(files)),("Выбрать все",AllPhotos),("Снять",ClearPhotoSelection)});
 EditTags(file,false,this,()=>{if(managing)ReloadGallery();},menu);
 }
 Button TagButton(int i,Action click){
 var b=Small("",click);b.Padding=new Thickness(6,6,6,6);b.Margin=new Thickness(2);
 b.Content=Row(Glyph(b,TagIcon(i),16),new TextBlock{Text=names[i],Margin=new Thickness(4,0,0,0),MaxWidth=146,TextWrapping=TextWrapping.Wrap,FontSize=13});return b;}
}
