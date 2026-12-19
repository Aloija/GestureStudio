partial class Studio {
 int wandSize;
 bool wandRectangle,strokeAdd;
 System.Windows.Shapes.Polygon wandPath;
 void StartStroke(Point p){
  strokeAdd=!Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);
  if(!strokeAdd&&sketch.Seeds.Count==0)return;
  if(!frame.CaptureMouse())return;
  dragging=true;down=p;
  wandPath=new System.Windows.Shapes.Polygon{IsHitTestVisible=false,Stroke=strokeAdd?Brushes.DeepSkyBlue:Brushes.OrangeRed,
   StrokeThickness=2,Fill=Ink(strokeAdd?"#3321AEFF":"#33FF5511"),Points=new PointCollection{p}};
  frame.Children.Add(wandPath);
 }
 void MoveStroke(Point p){
  var pts=wandPath.Points;
  if(pts.Count==1&&(p-down).Length<3)return;
  var b=Bounds();p=new Point(Math.Clamp(p.X,b.Left,b.Right),Math.Clamp(p.Y,b.Top,b.Bottom));
  if(wandRectangle)wandPath.Points=new PointCollection{down,new Point(p.X,down.Y),p,new Point(down.X,p.Y)};
  else if((pts[^1]-p).Length>=1)pts.Add(p);
 }
 void CancelStroke(){
  if(wandPath==null)return;
  frame.Children.Remove(wandPath);wandPath=null;
 }
 void EndStroke(Point p){
  MoveStroke(p);
  var pts=wandPath.Points;
  Point[] path=pts.Count==1?null:pts.Select(Norm).ToArray();
  CancelStroke();
  if(path!=null&&path.Length<3)return;
  sketch.Removed=null;sketch.Restored=false;sketch.Future.Clear();
  sketch.Seeds.Add(new(Norm(down),strokeAdd,wandSize,path));
  wandVisible=true;RefreshWand();
 }
 // Even-odd scanline fill in image coordinates, including the closing edge.
 static void PaintStroke(bool[] mask,int w,int h,WandStep step){
  var pts=step.path;var cuts=new List<double>();
  int start=Math.Max(0,(int)(pts.Min(p=>p.Y)*h)),end=Math.Min(h,(int)Math.Ceiling(pts.Max(p=>p.Y)*h));
  for(int row=start;row<end;row++){
   double y=(row+.5)/h;cuts.Clear();Point a=pts[^1];
   foreach(var b in pts){
    if((a.Y>y)!=(b.Y>y))cuts.Add((a.X+(b.X-a.X)*(y-a.Y)/(b.Y-a.Y))*w);
    a=b;
   }
   cuts.Sort();
   for(int k=1;k<cuts.Count;k+=2){
    int l=Math.Clamp((int)Math.Ceiling(cuts[k-1]-.5),0,w);
    int r=Math.Clamp((int)Math.Ceiling(cuts[k]-.5),0,w);
    Array.Fill(mask,step.add,row*w+l,r-l);
   }
  }
 }
}
