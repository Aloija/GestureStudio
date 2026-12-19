partial class Studio{
 bool showTones,showPalette;
 int paletteRevision;
 StackPanel colorsBar;
 void ScaleButton(StackPanel rail,bool palette){
  var button=I(palette?"palette":"tones",palette?"Палитра":"Шкала тонов",palette?TogglePalette:ToggleTones);
  RailStyle(button);
  var arrow=ToolButton("⌄",palette?"Количество цветов":"Количество тонов",()=>ScaleOptions(button,palette));
  arrow.Width=14;arrow.Margin=arrow.Padding=new Thickness(0);arrow.Background=Brushes.Transparent;
  button.MouseRightButtonUp+=(_,_)=>ScaleOptions(button,palette);
  marks.Add((button,()=>palette?showPalette:showTones));
  rail.Children.Add(new StackPanel{Orientation=Orientation.Horizontal,Children={button,arrow}});
 }
 void ScaleOptions(Button anchor,bool palette){
  var popup=new System.Windows.Controls.Primitives.Popup{StaysOpen=false,AllowsTransparency=true,PlacementTarget=anchor,Placement=System.Windows.Controls.Primitives.PlacementMode.Left};
  var value=Single("",15);value.Width=38;value.TextAlignment=TextAlignment.Center;
  int n=Math.Clamp(palette?cfg.PaletteCount:cfg.ToneCount,2,16);
  CheckBox sync=null;Button minus=null,plus=null;
  minus=Small("−",()=>Adjust(-1));plus=Small("+",()=>Adjust(1));
  void Update(){value.Text=n.ToString();minus.IsEnabled=n>2;plus.IsEnabled=n<16;}
  void Adjust(int change){
   n=Math.Clamp(n+change,2,16);Update();
   if(palette){cfg.PaletteCount=n;showPalette=true;RefreshPalette();}
   else{cfg.ToneCount=n;showTones=true;cfg.SyncTones=false;sync.IsChecked=false;}
   DrawScale();PaintTools();
  }
  Update();
  var list=Col(Single(palette?"Цвета палитры":"Градации тона",13,mint),Row(minus,value,plus));
  if(!palette){
   sync=C("Как в постеризации",cfg.SyncTones,on=>{cfg.SyncTones=on;showTones=true;DrawScale();PaintTools();});
   list.Children.Add(sync);
  }
  popup.Child=MenuPanel(list);popup.IsOpen=true;
 }
 static Border ColorChip(Color color,int count,string detail=""){
  var hex=$"#{color.R:X2}{color.G:X2}{color.B:X2}";
  var chip=new Border{Background=new SolidColorBrush(color),Width=264d/count,Height=20,Cursor=Cursors.Hand,ToolTip=detail+hex+" · Скопировать HEX"};
  chip.MouseLeftButtonDown+=(_,e)=>{e.Handled=true;try{Clipboard.SetText(hex);}catch{}};
  return chip;
 }
 void TogglePalette(){showPalette=!showPalette;DrawScale();PaintTools();RefreshPalette();}
 async void RefreshPalette(){
  var revision=++paletteRevision;var source=raw;
  colorsBar.Children.Clear();
  if(!showPalette||source==null)return;
  int count=Math.Clamp(cfg.PaletteCount,2,16);
  try{
   await Task.Delay(85);
   if(revision!=paletteRevision)return;
   var colors=await Task.Run(()=>PhotoPalette.Extract(source,count));
   if(revision!=paletteRevision||source!=raw||!showPalette)return;
   foreach(var color in colors)colorsBar.Children.Add(ColorChip(color,colors.Length));
  }catch(Exception e){if(revision==paletteRevision)ReportError(e);}
 }
}
