partial class Studio{
 Border inspector;RowDefinition shelfRow;DockPanel tagLayout;bool filtering;GridSplitter grip;StackPanel editor;bool brushMode;Mask paintMask;string stampedPath,stampStatus;bool stampAdded;string[] folderTargets;
 FrameworkElement Inspect(FrameworkElement gallery){
 var grid=new Grid();grid.RowDefinitions.Add(new(){MinHeight=165});shelfRow=new(){Height=new GridLength(0)};grid.RowDefinitions.Add(shelfRow);grid.Children.Add(gallery);
 editor=Col();tagPanel=new(){Wide=true};
 tagLayout=new DockPanel();tagPanel.Query=Box("");tagPanel.Query.Width=double.NaN;tagPanel.Query.ToolTip="Найти тег или группу";tagPanel.Query.TextChanged+=(_,_)=>PaintInspector(true);var controls=SlimScroll(editor);controls.Width=160;controls.Margin=new Thickness(0,0,10,0);
 Put(tagLayout,controls,Dock.Left);tagLayout.Children.Add(SlimScroll(tagPanel.Rows));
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


 void PaintInspector()=>PaintInspector(false);
 void PaintInspector(bool queryOnly){
 if(filtering||inspector==null||inspector.Visibility!=Visibility.Visible)return;
 var files=folderTargets??selection.ToArray();bool dirs=folderTargets!=null;
 if(!queryOnly){editor.Children.Clear();
 var head=new DockPanel();Put(head,Small("×",CloseInspector),Dock.Right);head.Children.Add(T(brushMode?"Кисть тегов":(dirs?"Папки · ":files.Length==0?"Разметка":"Фото · ")+(files.Length==0?"":files.Length.ToString()),16,mint));editor.Children.Add(head);
 editor.Children.Add(Row(Small("Выделение",()=>{brushMode=false;Highlights();},!brushMode),Small("Кисть",()=>{brushMode=true;folderTargets=null;Highlights();},brushMode)));
 var find=new DockPanel();var icon=Small("",()=>tagPanel.Query.Focus());icon.Content=Glyph(icon,"search",14);Dense(icon);Put(find,icon,Dock.Left);var reset=Small("×",()=>tagPanel.Query.Clear());Dense(reset);Put(find,reset,Dock.Right);if(tagPanel.Query.Parent is Panel old)old.Children.Remove(tagPanel.Query);find.Children.Add(tagPanel.Query);editor.Children.Add(find);
 if(brushMode){editor.Children.Add(BrushControls());if(stampStatus!=null)editor.Children.Add(Card(Single(Path.GetFileName(stampedPath),12),T(stampStatus,13,mint)));}
 else if(dirs)editor.Children.Add(Single(Path.GetFileName(files[0]),13,muted));
 else if(files.Length==0)editor.Children.Add(T("Выдели фотографии",13,muted));
 }
 Mask common=files.Length==0?0:AllTags,any=0,local=0,off=0;
 if(!brushMode)foreach(var f in files){Mask mask=dirs?FolderMask(f):Effective(f);any|=mask;common&=mask;Mask rule=cfg.Tags.GetValueOrDefault(f);local|=RuleOn(rule);off|=RuleOff(rule);}
 TagGroups(tagPanel,brushMode?paintMask:any,brushMode?0:local|off,brushMode?paintMask:common,i=>{
 Mask bit=Bit(i);bool on=(common&bit)!=0;
 var b=TagButton(i,()=>{if(brushMode){paintMask=Toggle(paintMask,i);if((paintMask&Bit(3))==0)paintMask&=~costumeBits;stampStatus=stampedPath=null;Highlights();return;}ApplyBatch(on?0:bit,on?bit:0,files);});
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
