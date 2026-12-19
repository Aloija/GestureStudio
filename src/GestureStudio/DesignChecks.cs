partial class Studio{
 void CheckAppearance(Action<string> render){
  var previous=Content;
  cfg.BaseColor="#30303F";cfg.TextAccent="#F3D0C2";ApplyTheme();
  if(Surface(dark).Color!=Rgb(cfg.BaseColor)||accentText.Color!=Rgb(cfg.TextAccent)||Surface(panel).Color==Surface(dark).Color)throw new Exception("Theme tones");
  render("theme.png");
  if(((SolidColorBrush)shell.Background).Color!=baseTone)throw new Exception("Stale theme");
  cfg.BaseColor="#E3E4E6";cfg.TextAccent="";ApplyTheme();render("light.png");
  cfg.BaseColor="#30303F";cfg.TextAccent="#F3D0C2";ApplyTheme();
  Content=new Grid{Background=Surface(dark),Children={FitPage(Picker("#A64936",_=>{},()=>{}))}};
  render("picker.png");
  Content=previous;cfg.BaseColor=dark;cfg.TextAccent="";ApplyTheme();
  if(HueColor(120,1,1)!=Colors.Lime||HueColor(240,1,1)!=Colors.Blue)throw new Exception("Picker conversion");
 }
}
