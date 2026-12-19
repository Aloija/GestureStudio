partial class Studio {
 int wandSize;
 bool strokeAdd;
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
  wandPath.Points=new PointCollection{down,new Point(p.X,down.Y),p,new Point(down.X,p.Y)};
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
  if(path!=null&&(path[0].X==path[2].X||path[0].Y==path[2].Y))return;
  sketch.Removed=null;sketch.Restored=false;sketch.Future.Clear();
  sketch.Seeds.Add(new(Norm(down),strokeAdd,wandSize,path));
  wandVisible=true;RefreshWand();
 }
 static void PaintStroke(bool[] mask,int w,int h,WandStep step){
  var box=new Rect(step.path[0],step.path[2]);
  static int Edge(double pos,int size)=>Math.Clamp((int)Math.Ceiling(pos*size-.5),0,size);
  int left=Edge(box.Left,w),right=Edge(box.Right,w),bottom=Edge(box.Bottom,h);
  for(int row=Edge(box.Top,h);row<bottom;row++)Array.Fill(mask,step.add,row*w+left,right-left);
 }
}
