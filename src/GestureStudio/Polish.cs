partial class Studio{
 static Viewbox FitPage(FrameworkElement content)=>new(){Child=content,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
 static Border Tray(UIElement item)=>new(){Child=item,Padding=new Thickness(5),Margin=new Thickness(4),Background=Ink("#AB000000"),CornerRadius=new CornerRadius(8),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
 static ScrollViewer SlimScroll(UIElement content){
 var sc=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};sc.HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
 var style=(Style)System.Windows.Markup.XamlReader.Parse("""
 <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ScrollBar">
 <Setter Property="Width" Value="11"/>
 <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ScrollBar">
 <Border Background="{DynamicResource Surface242527}" Padding="2,4">
 <Track x:Name="PART_Track" IsDirectionReversed="True" Orientation="Vertical">
 <Track.DecreaseRepeatButton><RepeatButton Opacity="0" Command="ScrollBar.PageUpCommand"/></Track.DecreaseRepeatButton>
 <Track.Thumb><Thumb MinHeight="24" Background="#505154">
 <Thumb.Style><Style TargetType="Thumb"><Setter Property="Template"><Setter.Value>
 <ControlTemplate TargetType="Thumb"><Border x:Name="handle" CornerRadius="4" Background="{TemplateBinding Background}"/>
 <ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="handle" Property="Background" Value="#818388"/></Trigger>
 <Trigger Property="IsDragging" Value="True"><Setter TargetName="handle" Property="Background" Value="#9A9DA1"/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate></Setter.Value></Setter></Style></Thumb.Style>
 </Thumb></Track.Thumb>
 <Track.IncreaseRepeatButton><RepeatButton Opacity="0" Command="ScrollBar.PageDownCommand"/></Track.IncreaseRepeatButton>
 </Track></Border></ControlTemplate></Setter.Value></Setter></Style>
 """);
 sc.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=style;return sc;}
 TextBlock sourceCount;
 TextBlock filterLabel;
 int ChosenCount(){
 var paths=new HashSet<string>(CI);
 foreach(var f in cfg.Folders.Where(x=>x.Enabled)){
 if(f.IsOn(f.Path))paths.Add(f.Path);
 if(directories.TryGetValue(f.Id,out var dirs)&&dirs.Count>0){foreach(var d in dirs)if(f.IsOn(d))paths.Add(d);}
 else if(cache.TryGetValue(f.Id,out var files))foreach(var dir in files.Select(p=>Path.GetDirectoryName(p)).Distinct(CI))
 for(var d=dir;d!=null&&Folder.Within(d,f.Path);d=Path.GetDirectoryName(d))if(f.IsOn(d))paths.Add(d);}
 return paths.Count;}
 void UpdateCount(){if(sourceCount!=null)sourceCount.Text="Папки   ·   "+ChosenCount()+" выбрано";}
 WrapPanel Swatches(bool isAccent,Action changed=null){
 var values=isAccent?new[]{"#B1C1D0","#B8B1D7","#9ABCB1","#CFAD9A","#D6A9B6","#D2BF8C","#BFBFBF","#7FA8C8"}:new[]{"#000000","#1C1C1C","#343434","#555555","#808080","#B3B3B3","#DDDDDD","#FFFFFF"};
 var row=Row();var list=new List<Border>();var tiles=new List<Border>();
 string Current()=>isAccent?cfg.Accent:cfg.Color;
 string own=isAccent?cfg.OwnAccent:cfg.OwnBackground;
 if(own==null)own=values.Contains(Current())?(isAccent?"#887DB5":"#586674"):Current();
 bool custom=(isAccent?cfg.IsCustomAccent:cfg.IsCustomBackground)||!values.Contains(Current());
 void Paint(){
 for(int i=0;i<list.Count;i++){
 bool selected=custom?i==8:i<8&&values[i]==Current();list[i].BorderBrush=selected?accentText:Brushes.Transparent;
 var hex=i==8?own:values[i];tiles[i].Background=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
 if(i==8)((TextBlock)tiles[i].Child).Foreground=System.Drawing.ColorTranslator.FromHtml(hex).GetBrightness()>.56?Brushes.Black:Brushes.White;
 }}
 for(int j=0;j<=8;j++){
 int i=j;var tile=new Border{Width=31,Height=31,CornerRadius=new CornerRadius(6),BorderThickness=new Thickness(1),BorderBrush=Ink("#44888888")};
 if(i==8)tile.Child=new TextBlock{Text="＋",FontSize=19,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
 var border=new Border{BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(10),Padding=new Thickness(2),Child=tile};list.Add(border);tiles.Add(tile);
 var button=B("",()=>{
 if(i==8){var selectedColor=CustomColor(Current());if(selectedColor==null)return;own=selectedColor;}
 custom=i==8;var c=custom?own:values[i];
 if(isAccent){cfg.IsCustomAccent=custom;cfg.OwnAccent=own;Accent(c);}else{cfg.IsCustomBackground=custom;cfg.OwnBackground=own;cfg.BackgroundChosen=true;cfg.Color=c;if(run!=null)SetBG();}
 Paint();Save();changed?.Invoke();});
 button.Content=border;button.Padding=new Thickness(0);button.Background=Brushes.Transparent;button.Margin=new Thickness(3);button.ToolTip=i==8?"Свой цвет":values[i];row.Children.Add(button);}
 Paint();return row;}
 double lastBlur=12;void SetBlur(double radius){if(radius>0)lastBlur=radius;photo.Effect=radius<=0?null:new System.Windows.Media.Effects.BlurEffect{Radius=radius};PaintTools();}
 void BlurPopup(Button target){
 var popup=new System.Windows.Controls.Primitives.Popup{PlacementTarget=target,Placement=System.Windows.Controls.Primitives.PlacementMode.Right,AllowsTransparency=true,StaysOpen=false};
 var slider=new Slider{Minimum=0,Maximum=60,Value=(photo.Effect as System.Windows.Media.Effects.BlurEffect)?.Radius??0,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Width=204,Margin=new Thickness(10)};
 var label=T(slider.Value.ToString("0"),15,mint);slider.ValueChanged+=(_,_)=>{SetBlur(slider.Value);label.Text=slider.Value.ToString("0");};
 popup.Child=Card(Row(T("Размытие",16),label),slider);popup.IsOpen=true;}
}
