partial class Studio{
 FrameworkElement SoundControl(){
  var arrow=ToolButton("⌄","Громкость",VolumeMenu);arrow.Width=16;arrow.Margin=arrow.Padding=new Thickness(0);arrow.Background=Brushes.Transparent;
  sound.MouseRightButtonUp+=(_,e)=>{e.Handled=true;VolumeMenu();};
  return new StackPanel{Orientation=Orientation.Horizontal,Children={sound,arrow}};
 }
 void VolumeMenu(){
  var popup=new System.Windows.Controls.Primitives.Popup{StaysOpen=false,AllowsTransparency=true,PlacementTarget=sound,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
  var label=Single(cfg.Volume.ToString("P0"));label.Width=62;
  var slider=Adjust((int)Math.Round(cfg.Volume*100),0,100,n=>{cfg.Volume=n/100d;label.Text=cfg.Volume.ToString("P0");});
  slider.IsMoveToPointEnabled=true;
  popup.Child=MenuPanel(Col(Row(T("Громкость",14,mint),label),slider));popup.IsOpen=true;
 }
 static ComboBox Choose(string[] labels,int current,Action<int> update){
  var box=Pick(labels,"",false);box.SelectedIndex=Math.Clamp(current,0,labels.Length-1);
  box.SelectionChanged+=(_,_)=>{if(box.SelectedIndex>=0)update(box.SelectedIndex);};return box;
 }
 static ComboBox ChoiceSeconds(int value,int min,int max,Action<int> set){
  var box=Choose(Enumerable.Range(min,max-min+1).Select(i=>i==0?"Выкл.":i+" с").ToArray(),value-min,i=>set(i+min));box.Width=96;return box;
 }
}
