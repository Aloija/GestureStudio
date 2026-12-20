partial class Studio{
 void CheckDialogs(){
  IEnumerable<DependencyObject> Children(DependencyObject root){
   foreach(var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>()){
    yield return child;
    foreach(var item in Children(child))yield return item;
   }
  }
  bool clicked=false;
  void Click(string caption,string file){
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(60)};
   int ticks=0;
   timer.Tick+=(_,_)=>{
    var w=Application.Current.Windows.OfType<StudioDialog>().LastOrDefault();
    if(w==null){timer.Stop();return;}
    var button=Children(w).OfType<Button>().FirstOrDefault(b=>Equals(b.Content,caption)&&b.IsEnabled);
    if(button==null&&++ticks<60)return;
    timer.Stop();
    if(button==null||w.WindowStyle!=WindowStyle.None){w.Close();return;}

    w.UpdateLayout();
    var bmp=new RenderTargetBitmap((int)w.ActualWidth,(int)w.ActualHeight,96,96,PixelFormats.Pbgra32);
    bmp.Render(w);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
    using(var output=File.Create(file))png.Save(output);
    clicked=true;button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   };
   timer.Start();
  }
  Click("Отмена","confirm.png");
  if(Ask(this,"Завершить занятие или сохранить для продолжения?","Gesture Studio",MessageBoxButton.YesNoCancel,yes:"Завершить",no:"Сохранить")!=MessageBoxResult.Cancel||!clicked)throw new Exception("Dialog cancel");
  Click("Да","question.png");
  if(Ask(this,"Заменить пресет?","Gesture Studio",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)throw new Exception("Dialog yes");
 }
}
