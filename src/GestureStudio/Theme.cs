partial class Studio{
 Window Dialog(string title,double width,double height){
 var w=new Window{Owner=this,Icon=Icon,WindowStartupLocation=WindowStartupLocation.CenterOwner,Title=title,Background=Surface(dark),Foreground=Brushes.White,Width=Math.Min(width,SystemParameters.WorkArea.Width*.97),Height=Math.Min(height,SystemParameters.WorkArea.Height*.94),MinHeight=300,MinWidth=380,FontSize=15,FontFamily=FontFamily};
 w.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;w.Close();}};return w;}
 void Theme(){
 Icon=BitmapDecoder.Create(new Uri("pack://application:,,,/GestureStudio.ico"),BitmapCreateOptions.None,BitmapCacheOption.OnLoad).Frames.OrderByDescending(x=>x.PixelWidth).First();
 var res=Application.Current.Resources;
 var sliders=(Style)System.Windows.Markup.XamlReader.Parse("""
 <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Slider">
 <Setter Property="IsMoveToPointEnabled" Value="True"/><Setter Property="Height" Value="28"/>
 <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Slider">
 <Grid Background="Transparent">
 <Border Background="{DynamicResource Surface686A70}" CornerRadius="2" Height="4" Margin="4,0"/>
 <Track x:Name="PART_Track" VerticalAlignment="Center">
 <Track.DecreaseRepeatButton><RepeatButton Command="Slider.DecreaseLarge"><RepeatButton.Template><ControlTemplate TargetType="RepeatButton"><Border CornerRadius="2" Height="4" Background="{DynamicResource AccentBrush}"/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
 <Track.Thumb><Thumb Width="16" Height="22"><Thumb.Template><ControlTemplate TargetType="Thumb"><Grid Background="Transparent"><Ellipse Width="14" Height="14" x:Name="grip" Stroke="#D5DFEC" StrokeThickness="1" Fill="{DynamicResource AccentBrush}"/></Grid>
 <ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="grip" Property="Fill" Value="White"/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
 <Track.IncreaseRepeatButton><RepeatButton Command="Slider.IncreaseLarge" Opacity="0"/></Track.IncreaseRepeatButton>
 </Track></Grid></ControlTemplate></Setter.Value></Setter></Style>
 """);res[typeof(Slider)]=sliders;ComboTheme();
 var tips=new Style(typeof(ToolTip));tips.Setters.Add(new Setter(Control.BackgroundProperty,Surface("#303136").Clone()));tips.Setters.Add(new Setter(Control.ForegroundProperty,Brushes.White));tips.Setters.Add(new Setter(Control.BorderBrushProperty,Surface("#55575B").Clone()));tips.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(9,5,9,5)));res[typeof(ToolTip)]=tips;
 }
 static Brush Heat(int n){var c=accent.Color;double amount=n==0?0:n<5?.19:n<15?.33:.47;
 var bg=Surface("#303134").Color;return new SolidColorBrush(Color.FromRgb((byte)(bg.R+(c.R-bg.R)*amount),(byte)(bg.G+(c.G-bg.G)*amount),(byte)(bg.B+(c.B-bg.B)*amount)));}
}
