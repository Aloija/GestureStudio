partial class Studio{
 Border inspector;ColumnDefinition inspectorCol;GridSplitter grip;StackPanel editor;bool brushMode;Mask paintMask;string stampedPath,stampStatus;bool stampAdded;string[] folderTargets;
 FrameworkElement Inspect(FrameworkElement gallery){
 var grid=new Grid();grid.ColumnDefinitions.Add(new(){MinWidth=155});inspectorCol=new(){Width=new GridLength(0)};grid.ColumnDefinitions.Add(inspectorCol);grid.Children.Add(gallery);
 editor=Col();inspector=new Border{Child=SlimScroll(editor),Padding=new Thickness(9,4,3,5),Background=Ink("#2D2E31"),Margin=new Thickness(5,0,0,8),Visibility=Visibility.Collapsed};
 grip=new GridSplitter{Width=5,HorizontalAlignment=HorizontalAlignment.Left,Background=Ink("#494A4C"),Visibility=Visibility.Collapsed,ResizeDirection=GridResizeDirection.Columns,ResizeBehavior=GridResizeBehavior.PreviousAndCurrent};
 grip.DragCompleted+=(_,_)=>{cfg.InspectorWidth=inspectorCol.ActualWidth;Save();};
 foreach(var t in new FrameworkElement[]{inspector,grip}){Grid.SetColumn(t,1);grid.Children.Add(t);}
 grid.SizeChanged+=(_,_)=>{inspectorCol.MaxWidth=Math.Max(174,grid.ActualWidth-180);};
 brushMode=false;folderTargets=null;stampedPath=stampStatus=null;return grid;}
 void InspectTags(string[] dirs=null){
 folderTargets=dirs;brushMode=false;inspectorCol.MinWidth=174;inspectorCol.Width=new GridLength(Math.Max(174,cfg.InspectorWidth));grip.Visibility=inspector.Visibility=Visibility.Visible;PaintInspector();}
 void CloseInspector(){brushMode=false;folderTargets=null;stampStatus=stampedPath=null;inspectorCol.MinWidth=0;inspectorCol.Width=new GridLength(0);grip.Visibility=inspector.Visibility=Visibility.Collapsed;Highlights();}
 void Stamp(string f){if(paintMask==0)return;bool remove=(Effective(f)&paintMask)==paintMask;stampedPath=f;stampAdded=!remove;stampStatus=(remove?"− Снято: ":"✓ Добавлено: ")+Summary(paintMask);ApplyBatch(remove?0:paintMask,remove?paintMask:0,new[]{f});}
 void PaintInspector(){
 if(inspector==null||inspector.Visibility!=Visibility.Visible)return;
 editor.Children.Clear();var files=folderTargets??selection.ToArray();bool dirs=folderTargets!=null;
 var head=new DockPanel();Put(head,Small("×",CloseInspector),Dock.Right);head.Children.Add(T(brushMode?"Кисть тегов":(dirs?"Папки · ":"Фото · ")+files.Length,16,mint));editor.Children.Add(head);
 editor.Children.Add(Row(Small("Выбор",()=>{brushMode=false;Highlights();},!brushMode),Small("Кисть",()=>{brushMode=true;folderTargets=null;Highlights();},brushMode)));
 if(brushMode){editor.Children.Add(T("Выбери теги и нажимай на фото. Повторный клик снимает набор.",12,muted));if(stampStatus!=null)editor.Children.Add(Card(Single(Path.GetFileName(stampedPath),12),T(stampStatus,13,mint)));}
 else if(dirs)editor.Children.Add(Single(Path.GetFileName(files[0]),13,muted));
 else if(files.Length==0)editor.Children.Add(T("Выдели фотографии",13,muted));
 Mask common=files.Length==0?0:AllTags,any=0,local=0,off=0;
 if(!brushMode)foreach(var f in files){Mask mask=dirs?FolderMask(f):Effective(f);any|=mask;common&=mask;Mask rule=cfg.Tags.GetValueOrDefault(f);local|=RuleOn(rule);off|=RuleOff(rule);}
 foreach(int g in EditorGroupOrder(brushMode?paintMask:any)){
 if(!Relevant(g,brushMode?paintMask:any,local))continue;var row=Row();editor.Children.Add(TagSection(g,row));
 foreach(int i in groups[g]){if(!TagRelevant(i,brushMode?paintMask:any,local))continue;Mask bit=Bit(i);bool on=(common&bit)!=0;
 var b=TagButton(i,()=>{if(brushMode){paintMask=Toggle(paintMask,i);if((paintMask&Bit(3))==0)paintMask&=~costumeBits;stampStatus=stampedPath=null;Highlights();return;}ApplyBatch(on?0:bit,on?bit:0,files);});
 b.IsEnabled=brushMode||files.Length>0;Mark(b,brushMode?(paintMask&bit)!=0:on);
 var frame=new Border{Child=b,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),Margin=new Thickness(1)};
 if(!brushMode){
 if(on&&(local&bit)==0){Mark(b,false);frame.BorderBrush=accent;b.ToolTip="Унаследован";}
 else if(!on&&(any&bit)!=0){b.Background=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1),GradientStops={new GradientStop(Color.FromRgb(66,67,72),.87),new GradientStop(accent.Color,.87)}};b.ToolTip="Есть у части выделенных";}
 else if(!on&&(off&bit)!=0){((TextBlock)((WrapPanel)b.Content).Children[1]).TextDecorations=TextDecorations.Strikethrough;b.ToolTip="Снят вручную";}}
 row.Children.Add(frame);}}
 if(!brushMode&&files.Length>0)editor.Children.Add(Row(Small("Наследовать",()=>{undo=new(CI);foreach(var f in files){undo[f]=cfg.Tags.GetValueOrDefault(f);cfg.Tags.Remove(f);}resolved.Clear();Save();if(collection==0)Rows();ReloadGallery();}),Small("Без тегов",()=>ApplyBatch(0,AllTags,files))));
 if(brushMode)editor.Children.Add(Small("Очистить кисть",()=>{paintMask=0;stampStatus=stampedPath=null;Highlights();}));
 editor.Children.Add(T("Ctrl+Z — отменить правку",12,muted));}
}