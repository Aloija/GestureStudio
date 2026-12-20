partial class Studio{
 static Window ActiveOwner()=>Application.Current?.Windows.OfType<Window>().FirstOrDefault(w=>w.IsActive);
 sealed class StudioDialog:Window{
  readonly DockPanel layout=new();
  public UIElement Body {set=>layout.Children.Add(value);}
  public StudioDialog(Window owner,string title,double width,double height,bool resizable=true,bool caption=true){
   if(owner?.IsVisible==true)Owner=owner;
   Title=title;Icon=Owner?.Icon;ShowInTaskbar=Owner==null;
   WindowStartupLocation=Owner==null?WindowStartupLocation.CenterScreen:WindowStartupLocation.CenterOwner;
   WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
   FontFamily=Owner?.FontFamily??new FontFamily("Segoe UI");FontSize=15;Foreground=Surface("#FFFFFF");
   Width=Math.Min(width,SystemParameters.WorkArea.Width*.97);
   Height=Math.Min(height,SystemParameters.WorkArea.Height*.94);
   MinWidth=Math.Min(Width,380);MinHeight=Math.Min(Height,260);
   if(resizable){
    System.Windows.Shell.WindowChrome.SetWindowChrome(this,new System.Windows.Shell.WindowChrome{
     CaptionHeight=0,ResizeBorderThickness=new Thickness(5),GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false});
   }else ResizeMode=ResizeMode.NoResize;
   if(caption){
    var bar=new DockPanel{Background=Brushes.Transparent,Margin=new Thickness(2,0,2,6)};
    void Toggle()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    void ControlButton(string glyph,string label,Action action){
     var b=Small(glyph,action);b.Width=34;b.Height=30;b.Padding=new Thickness(0);b.FontSize=17;
     b.ToolTip=label;b.Focusable=false;Put(bar,b,Dock.Right);
    }
    ControlButton("×","Закрыть",Close);
    if(resizable)ControlButton("□","Развернуть или восстановить",Toggle);
    if(Icon!=null)Put(bar,new Image{Source=Icon,Width=19,Height=19,Margin=new Thickness(5,0,1,0)},Dock.Left);
    bar.Children.Add(Single(title,15));
    bar.MouseLeftButtonDown+=(_,e)=>{if(resizable&&e.ClickCount==2)Toggle();else if(e.LeftButton==MouseButtonState.Pressed)DragMove();};
    Put(layout,bar,Dock.Top);
    Put(layout,new Border{Height=1,Background=Surface("#505154"),Margin=new Thickness(3,0,3,5)},Dock.Top);
    Content=new Border{Child=layout,CornerRadius=new CornerRadius(10),Padding=new Thickness(7),
     Background=Surface(dark),BorderBrush=Surface("#61646A"),BorderThickness=new Thickness(1)};
   }else Content=layout;
   PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
  }
 }
 StudioDialog Dialog(string title,double width,double height,bool caption=true)=>
  new(ActiveOwner()??this,title,width,Math.Max(240,height),height>=300&&caption,caption);
 static MessageBoxResult Ask(string message,string title="Gesture Studio",MessageBoxButton buttons=MessageBoxButton.OK,
  MessageBoxImage image=MessageBoxImage.None,MessageBoxResult initial=MessageBoxResult.None)=>
  Ask(null,message,title,buttons,image,initial);
 static MessageBoxResult Ask(Window owner,string message,string title="Gesture Studio",MessageBoxButton buttons=MessageBoxButton.OK,
  MessageBoxImage image=MessageBoxImage.None,MessageBoxResult initial=MessageBoxResult.None,string yes="Да",string no="Нет"){
  var w=new StudioDialog(ActiveOwner()??owner,image==MessageBoxImage.Warning?"Предупреждение":title,450,180,false);
  w.SizeToContent=SizeToContent.Height;w.MaxHeight=SystemParameters.WorkArea.Height*.9;
  var body=new DockPanel{Margin=new Thickness(9,4,9,7)};
  var actions=Row();actions.HorizontalAlignment=HorizontalAlignment.Right;
  Put(body,actions,Dock.Bottom);
  var text=T(message);text.Margin=new Thickness(6,9,6,18);
  var scroll=SlimScroll(text);scroll.MaxHeight=Math.Max(60,w.MaxHeight-155);body.Children.Add(scroll);
  var result=buttons==MessageBoxButton.YesNo?MessageBoxResult.No:MessageBoxResult.Cancel;
  void Choice(string label,MessageBoxResult value,bool primary=false){
   var b=B(label,()=>{result=value;w.Close();},primary&&accent.Color.A!=0);
   b.MinWidth=84;b.IsDefault=value==initial;actions.Children.Add(b);
   if(b.IsDefault)w.Loaded+=(_,_)=>b.Focus();
  }
  if(buttons==MessageBoxButton.OK){initial=MessageBoxResult.OK;Choice("ОК",initial,true);}
  else{
   if(initial==MessageBoxResult.None)initial=result;
   if(buttons==MessageBoxButton.YesNoCancel)Choice("Отмена",MessageBoxResult.Cancel);
   Choice(no,MessageBoxResult.No);Choice(yes,MessageBoxResult.Yes,true);
  }
  w.Body=body;w.ShowDialog();return result;
 }
}
