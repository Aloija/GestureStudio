partial class Studio{
 static Color Rgb(string value)=>(Color)ColorConverter.ConvertFromString(value);
 static string HexCode(Color c)=>$"#{c.R:X2}{c.G:X2}{c.B:X2}";
 static readonly Dictionary<string,SolidColorBrush> tonesUI=new(StringComparer.OrdinalIgnoreCase);
 static Color baseTone=Color.FromRgb(36,37,39);
 static bool Light(Color c)=>.299*c.R+.587*c.G+.114*c.B>142;
 static Color ToneColor(string hex){
  Color c=Rgb(hex);if(baseTone==Color.FromRgb(36,37,39))return c;
  bool light=Light(baseTone);
  if(c.R>=150)return light?(c.R>=216?Color.FromRgb(24,25,28):Color.FromRgb(56,58,63)):c;
  double sign=light?-1:1;
  byte Shift(byte x,int diff)=>(byte)Math.Clamp(x+diff*sign,0,255);
  return Color.FromRgb(Shift(baseTone.R,c.R-36),Shift(baseTone.G,c.G-37),Shift(baseTone.B,c.B-39));
 }
 static SolidColorBrush Surface(string key){
  if(!tonesUI.TryGetValue(key,out var brush))tonesUI[key]=brush=new SolidColorBrush(ToneColor(key));
  return brush;
 }
 void ApplyTheme(){
  baseTone=Rgb(cfg.BaseColor);
  foreach(var pair in tonesUI.ToArray()){
   if(pair.Value.IsFrozen)tonesUI.Remove(pair.Key);else pair.Value.Color=ToneColor(pair.Key);
  }
  foreach(var hex in new[]{"#242527","#303136","#34363A","#53565C","#45474C","#404348","#414348","#F1F3F6","#686A70","#FFFFFF","#2B2C2F","#55575B"})
   Application.Current.Resources["Surface"+hex.Substring(1)]=new SolidColorBrush(ToneColor(hex));
  Accent(cfg.Accent);
 }
 static Color HueColor(double h,double s,double v){
  double k=h/60;double c=s*v,x=c*(1-Math.Abs(k%2-1)),m=v-c;
  var (r,g,b)=((int)k%6) switch{0=>(c,x,0d),1=>(x,c,0d),2=>(0d,c,x),3=>(0d,x,c),4=>(x,0d,c),_=>(c,0d,x)};
  byte Byte(double a)=>(byte)Math.Clamp(Math.Round(255*(a+m)),0,255);
  return Color.FromRgb(Byte(r),Byte(g),Byte(b));
 }
 string CustomColor(string initial){
  string result=null;var w=Dialog("Выбор цвета",402,510,false);w.WindowStyle=WindowStyle.None;w.ResizeMode=ResizeMode.NoResize;w.AllowsTransparency=true;w.Background=Brushes.Transparent;
  bool resume=run!=null&&!paused;if(resume)paused=true;
  w.Body=FitPage(Picker(initial,hex=>{result=hex;w.Close();},w.Close));
  try{w.ShowDialog();}finally{if(resume&&run!=null){paused=false;watch.Restart();}}
  if(result!=null){cfg.RecentColors.Remove(result);cfg.RecentColors.Insert(0,result);cfg.RecentColors=cfg.RecentColors.Take(8).ToList();}
  return result;
 }
 FrameworkElement Picker(string initial,Action<string> accept,Action cancel){
  var head=new DockPanel();Put(head,Small("×",cancel),Dock.Right);head.Children.Add(T("Выбор цвета",19));
  const int width=313,height=220;
  var field=new Canvas{Width=width,Height=height,Cursor=Cursors.Cross,ClipToBounds=true};
  var hue=new Canvas{Width=22,Height=height,Cursor=Cursors.Hand,Margin=new Thickness(13,0,0,0)};
  LinearGradientBrush Fade(Color start,Color end,bool vertical)=>new(start,end,new Point(),vertical?new Point(0,1):new Point(1,0));
  foreach(var gradient in new[]{Fade(Colors.White,Color.FromArgb(0,255,255,255),false),Fade(Color.FromArgb(0,0,0,0),Colors.Black,true)})
   field.Children.Add(new Border{Width=width,Height=height,Background=gradient});
  var rainbow=new LinearGradientBrush{StartPoint=new Point(),EndPoint=new Point(0,1)};
  for(int j=0;j<=6;j++)rainbow.GradientStops.Add(new GradientStop(HueColor(60*j,1,1),j/6d));
  hue.Background=rainbow;
  Border Ring(double w,double h,int radius)=>new(){Width=w,Height=h,CornerRadius=new CornerRadius(radius),BorderBrush=Brushes.Black,BorderThickness=new Thickness(1),IsHitTestVisible=false,Child=new Border{BorderBrush=Brushes.White,BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(radius)}};
  var dot=Ring(16,16,9);var marker=Ring(30,8,3);field.Children.Add(dot);hue.Children.Add(marker);Canvas.SetLeft(marker,-4);
  var hex=Box("",99);hex.MaxLength=7;hex.ToolTip="HEX · #RRGGBB";
  var rgb=Single("",12,muted);rgb.Margin=new Thickness(3);
  var old=new Border{Width=45,Height=36,CornerRadius=new CornerRadius(5,0,0,5),Background=new SolidColorBrush(Rgb(initial)),ToolTip="Исходный цвет",Cursor=Cursors.Hand};
  var next=new Border{Width=45,Height=36,CornerRadius=new CornerRadius(0,5,5,0),ToolTip="Новый цвет"};
  var ok=Small("Применить",()=>accept(HexCode(((SolidColorBrush)next.Background).Color)),true);ok.IsDefault=true;
  double h=0,s=0,v=0;bool writing=false;
  void Paint(bool write=true){
   Color c=HueColor(h,s,v);next.Background=new SolidColorBrush(c);field.Background=new SolidColorBrush(HueColor(h,1,1));
   Canvas.SetLeft(dot,s*width-8);Canvas.SetTop(dot,(1-v)*height-8);Canvas.SetTop(marker,h/360*height-4);
   rgb.Text=$"{c.R}  {c.G}  {c.B}";ok.IsEnabled=true;hex.Foreground=Surface("#FFFFFF");
   if(write){writing=true;hex.Text=HexCode(c);writing=false;}
  }
  void Set(Color c,bool write=true){
   double max=Math.Max(c.R,Math.Max(c.G,c.B)),min=Math.Min(c.R,Math.Min(c.G,c.B));
   if(max>min)h=System.Drawing.Color.FromArgb(c.R,c.G,c.B).GetHue();
   s=max==0?0:1-min/max;v=max/255;Paint(write);
  }
  void Track(Canvas target,Action<Point> move){
   target.MouseLeftButtonDown+=(_,e)=>{target.CaptureMouse();move(e.GetPosition(target));};
   target.MouseMove+=(_,e)=>{if(target.IsMouseCaptured)move(e.GetPosition(target));};
   target.MouseLeftButtonUp+=(_,_)=>target.ReleaseMouseCapture();
  }
  Track(field,p=>{s=Math.Clamp(p.X/width,0,1);v=1-Math.Clamp(p.Y/height,0,1);Paint();});
  Track(hue,p=>{h=360*Math.Clamp(p.Y/height,0,1);Paint();});
  hex.TextChanged+=(_,_)=>{if(writing)return;var str=hex.Text.TrimStart('#');if(str.Length==6&&str.All(Uri.IsHexDigit))Set(Rgb("#"+str),false);else{hex.Foreground=Brushes.Salmon;ok.IsEnabled=false;}};
  old.MouseLeftButtonDown+=(_,_)=>Set(Rgb(initial));
  var recent=Row();foreach(var value in cfg.RecentColors.Concat(new[]{cfg.Accent,cfg.BaseColor,cfg.Color,"#FFFFFF","#FFDB91","#92C9FF","#FFABCA","#A1C7AA","#B2ABD7"}).Distinct().Take(8)){
   var b=Small("",()=>Set(Rgb(value)));b.Width=36;b.Height=31;b.Background=new SolidColorBrush(Rgb(value));b.ToolTip=value;recent.Children.Add(b);
  }
  Set(Rgb(initial));
  var preview=Row(old,next,hex,rgb);preview.Margin=new Thickness(0,10,0,0);
  var actions=Row(Small("Отмена",cancel),ok);actions.HorizontalAlignment=HorizontalAlignment.Right;actions.Margin=new Thickness(0,9,0,0);
  var plane=Row(field,hue);plane.Margin=new Thickness(0,10,0,0);
  return new Border{Child=Col(head,plane,preview,T(cfg.RecentColors.Count==0?"Образцы":"Последние цвета и образцы",13,muted),recent,actions),Width=390,Padding=new Thickness(19),CornerRadius=new CornerRadius(13),BorderBrush=Surface("#55575B"),BorderThickness=new Thickness(1),Background=Surface("#2D2E31")};
 }
 WrapPanel Samples(string[] colors,Func<string> read,Action<string> change){
  var panel=Row();string own=colors.Contains(read())?"#787E8E":read();
  void Paint(){
   panel.Children.Clear();int selected=Array.IndexOf(colors,read());
   foreach(var (value,j) in colors.Append(own).Select((v,j)=>(v,j))){
    bool custom=j==colors.Length;
    var tile=new Border{Background=new SolidColorBrush(Rgb(value)),Width=31,Height=31,CornerRadius=new CornerRadius(6),BorderThickness=new Thickness(1),BorderBrush=Ink("#44888888")};
    if(custom)tile.Child=new TextBlock{Text="＋",Foreground=Light(Rgb(value))?Brushes.Black:Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,FontSize=18};
    var b=Small("",()=>{var chosen=custom?CustomColor(read()):value;if(chosen==null)return;if(custom)own=chosen;change(chosen);Paint();});
    b.Content=new Border{Child=tile,CornerRadius=new CornerRadius(10),Padding=new Thickness(2),BorderThickness=new Thickness(2),BorderBrush=(custom?selected<0:j==selected)?accentText:Brushes.Transparent};
    b.Background=Brushes.Transparent;b.Padding=new Thickness(0);b.ToolTip=custom?"Свой цвет":value;panel.Children.Add(b);
   }
  }
  Paint();return panel;
 }
}
