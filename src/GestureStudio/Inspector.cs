partial class Studio{
 Border inspector;RowDefinition shelfRow;DockPanel tagLayout;bool filtering;GridSplitter grip;DockPanel editor;StackPanel brushPanel;ScrollViewer brushScroll;bool brushMode;Mask paintMask;string stampedPath,stampStatus;bool stampAdded;string[] folderTargets;
 FrameworkElement Inspect(FrameworkElement gallery){
 var grid=new Grid();grid.RowDefinitions.Add(new(){MinHeight=165});shelfRow=new(){Height=new GridLength(0)};grid.RowDefinitions.Add(shelfRow);grid.Children.Add(gallery);
 editor=new DockPanel{LastChildFill=false,Width=38};brushPanel=Col();tagPanel=new(){Wide=true};
 tagLayout=new DockPanel();tagPanel.Query=Box("");var controls=brushScroll=SlimScroll(brushPanel);controls.Width=160;
 Put(tagLayout,editor,Dock.Left);Put(tagLayout,controls,Dock.Left);tagLayout.Children.Add(SlimScroll(tagPanel.Rows));
 inspector=new Border{Child=tagLayout,Padding=new Thickness(9,8,6,6),Background=Surface("#2D2E31"),Margin=new Thickness(10,5,10,7),CornerRadius=new CornerRadius(8),Visibility=Visibility.Collapsed};
 grip=new GridSplitter{Height=5,HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Top,Background=Surface("#494A4C"),Visibility=Visibility.Collapsed,ResizeDirection=GridResizeDirection.Rows,ResizeBehavior=GridResizeBehavior.PreviousAndCurrent,Margin=new Thickness(10,0,10,0)};
 grip.DragCompleted+=(_,_)=>{cfg.InspectorHeight=shelfRow.ActualHeight;Save();};
 foreach(var t in new FrameworkElement[]{inspector,grip}){Grid.SetRow(t,1);grid.Children.Add(t);}
 grid.SizeChanged+=(_,_)=>{shelfRow.MaxHeight=Math.Max(135,grid.ActualHeight-240);controls.Width=Math.Clamp(grid.ActualWidth*.17,132,180);};
 filtering=false;brushMode=false;folderTargets=null;stampedPath=stampStatus=null;return grid;}
 void OpenShelf(UIElement content){
  inspector.Child=content;shelfRow.MinHeight=135;shelfRow.Height=new GridLength(Math.Max(135,cfg.InspectorHeight));
  grip.Visibility=inspector.Visibility=Visibility.Visible;
 }
 void InspectTags(string[] dirs=null){
  if(collection==0)cfg.HideTags=false;filtering=false;RefreshLabels();folderTargets=dirs;brushMode=false;OpenShelf(tagLayout);PaintInspector();}
 void CloseInspector(){if(collection==0)cfg.HideTags=true;filtering=false;RefreshLabels();brushMode=false;folderTargets=null;stampStatus=stampedPath=null;shelfRow.MinHeight=0;shelfRow.Height=new GridLength(0);grip.Visibility=inspector.Visibility=Visibility.Collapsed;Highlights();}


 void PaintInspector(){
 if(filtering||inspector==null||inspector.Visibility!=Visibility.Visible)return;
 var files=folderTargets??selection.ToArray();bool dirs=folderTargets!=null;
 editor.Children.Clear();brushPanel.Children.Clear();brushScroll.Visibility=brushMode?Visibility.Visible:Visibility.Collapsed;
 void ModeIcon(string key,string tip,Action click,bool selected,Dock dock=Dock.Top){
  var button=I(key,tip,click);button.Width=32;button.Height=32;button.Content=Glyph(button,key,18);
  if(selected)Mark(button,true);
  Put(editor,button,dock);
 }
 var target=dirs&&files.Length>0?$"Папки · {files.Length}\n{files[0]}":files.Length>0?$"Фото · {files.Length}":"Выделение";
 ModeIcon("folder",target,()=>{brushMode=false;if(collection==0&&selection.Count==0&&active!=null)folderTargets=MenuTargets(active).Select(x=>x.Path).ToArray();Highlights();},!brushMode);
 ModeIcon("brush","Кисть тегов",()=>{brushMode=true;folderTargets=null;Highlights();},brushMode);
 ModeIcon("exit","Закрыть разметку",CloseInspector,false,Dock.Bottom);
 if(brushMode){brushPanel.Children.Add(BrushControls());if(stampStatus!=null)brushPanel.Children.Add(Card(Single(Path.GetFileName(stampedPath),12),T(stampStatus,13,mint)));}
 Mask common=files.Length==0?0:AllTags,any=0,local=0,off=0,allLocal=common,allOff=common;
 if(!brushMode)foreach(var f in files){Mask mask=dirs?FolderMask(f):Effective(f);any|=mask;common&=mask;Mask rule=cfg.Tags.GetValueOrDefault(f);local|=RuleOn(rule);off|=RuleOff(rule);allLocal&=RuleOn(rule);allOff&=RuleOff(rule);}
 TagGroups(tagPanel,brushMode?paintMask:any,brushMode?0:local|off,brushMode?paintMask:common,i=>{
 Mask bit=Bit(i);bool on=(common&bit)!=0;
 var b=TagButton(i,()=>{if(brushMode){paintMask=Toggle(paintMask,i);if((paintMask&Bit(3))==0)paintMask&=~costumeBits;stampStatus=stampedPath=null;Highlights();return;}UpdateRules(files,rule=>CycleTag(rule,i,(allLocal&bit)!=0,(allOff&bit)!=0));});
 b.IsEnabled=brushMode||files.Length>0;Mark(b,brushMode?(paintMask&bit)!=0:on);
 var frame=new Border{Child=b,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),Margin=new Thickness(1)};
 if(!brushMode){
 if(on&&(local&bit)==0){Mark(b,false);frame.BorderBrush=accent;b.ToolTip=files.Length==1?OriginOf(files[0],i):"Унаследован";}
 else if(!on&&(any&bit)!=0){b.Background=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1),GradientStops={new GradientStop(Color.FromRgb(66,67,72),.87),new GradientStop(accent.Color,.87)}};b.ToolTip="Есть у части выделенных";}
 else if(!on&&(off&bit)!=0){((TextBlock)((WrapPanel)b.Content).Children[1]).TextDecorations=TextDecorations.Strikethrough;b.ToolTip="Снят вручную";}}
 return frame;},PaintInspector);
 if(!brushMode&&files.Length>0)tagPanel.Rows.Children.Add(Row(Small("Наследовать",()=>{undo=new(CI);foreach(var f in files){undo[f]=cfg.Tags.GetValueOrDefault(f);cfg.Tags.Remove(f);}resolved.Clear();Save();if(collection==0)Rows();ReloadGallery();}),Small("Без тегов",()=>ApplyBatch(0,AllTags,files))));
 if(brushMode)tagPanel.Rows.Children.Add(Small("Очистить кисть",()=>{paintMask=0;stampStatus=stampedPath=null;Highlights();}));
 }
}
