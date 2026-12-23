using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Path=System.Windows.Shapes.Path;

namespace FrostLineLens {
sealed partial class LensWindow {
 sealed class ArcPlan {
  public Point Hub;public Vector Axis;public double Radius,Outset,Tilt;public bool Fits,Clear;
 }
 struct LineSpan {
  public Point A,B;
  public LineSpan(Point a,Point b){A=a;B=b;}
 }
 sealed class Clearance {
  public readonly List<LineSpan> Lines=new List<LineSpan>();
  public readonly List<Tuple<Point,double>> Nodes=new List<Tuple<Point,double>>();
  public void Add(Clearance q){Lines.AddRange(q.Lines);Nodes.AddRange(q.Nodes);}
 }
 static double DistToLine(Point p,LineSpan line){
  Vector v=line.B-line.A;
  double t=v.LengthSquared<1e-8?0:Math.Max(0,Math.Min(1,Vector.Multiply(p-line.A,v)/v.LengthSquared));
  return (p-(line.A+v*t)).LengthSquared;
 }
 static bool NearLines(LineSpan a,LineSpan b,double gap){
  if(Math.Max(a.A.X,a.B.X)+gap<Math.Min(b.A.X,b.B.X)||Math.Max(b.A.X,b.B.X)+gap<Math.Min(a.A.X,a.B.X)||
     Math.Max(a.A.Y,a.B.Y)+gap<Math.Min(b.A.Y,b.B.Y)||Math.Max(b.A.Y,b.B.Y)+gap<Math.Min(a.A.Y,a.B.Y))return false;
  double c1=Vector.CrossProduct(a.B-a.A,b.A-a.A),c2=Vector.CrossProduct(a.B-a.A,b.B-a.A);
  double c3=Vector.CrossProduct(b.B-b.A,a.A-b.A),c4=Vector.CrossProduct(b.B-b.A,a.B-b.A);
  if(c1*c2<0&&c3*c4<0)return true;
  double d=gap*gap;
  return DistToLine(a.A,b)<d||DistToLine(a.B,b)<d||DistToLine(b.A,a)<d||DistToLine(b.B,a)<d;
 }
 static bool NearNode(LineSpan a,Tuple<Point,double> node,double pad){
  double r=node.Item2+pad;return DistToLine(node.Item1,a)<r*r;
 }
 static int CollisionCount(Clearance candidate,Clearance prior,int limit=1){
  int hits=0;
  foreach(var n in candidate.Nodes){
   foreach(var old in prior.Nodes)if((n.Item1-old.Item1).LengthSquared<Math.Pow(n.Item2+old.Item2+4,2)&&++hits>=limit)return hits;
   foreach(var line in prior.Lines)if(NearNode(line,n,3)&&++hits>=limit)return hits;
  }
  foreach(var line in candidate.Lines){
   foreach(var n in prior.Nodes)if(NearNode(line,n,3)&&++hits>=limit)return hits;
   foreach(var other in prior.Lines)if(NearLines(line,other,3)&&++hits>=limit)return hits;
  }
  return hits;
 }
 static void SampleArc(Clearance target,Point center,Vector axis,double radius,double from,double to){
  int steps=Math.Max(1,(int)Math.Ceiling(Math.Abs(to-from)/6));
  Point a=center+Rotate(axis,from)*radius;
  for(int i=1;i<=steps;i++){var b=center+Rotate(axis,from+(to-from)*i/steps)*radius;target.Lines.Add(new LineSpan(a,b));a=b;}
 }
 static Clearance SettingClearance(ArcPlan plan,int count){
  var c=new Clearance();
  double gap=count%2==0?plan.Tilt*.60:plan.Tilt/(count-1);
  if(count==2){SampleArc(c,plan.Hub,plan.Axis,plan.Radius,-5,-(plan.Tilt+13));SampleArc(c,plan.Hub,plan.Axis,plan.Radius,5,plan.Tilt+13);}
  else{
   SampleArc(c,plan.Hub,plan.Axis,plan.Radius,0,-gap+3.5);SampleArc(c,plan.Hub,plan.Axis,plan.Radius,-gap-3.5,-(plan.Tilt+10));
   SampleArc(c,plan.Hub,plan.Axis,plan.Radius,0,gap-3.5);SampleArc(c,plan.Hub,plan.Axis,plan.Radius,gap+3.5,plan.Tilt+10);
  }
  for(int i=0;i<count;i++){
   var ray=Rotate(plan.Axis,NodeAngle(i,count,plan.Tilt));
   Point node=plan.Hub+ray*(plan.Radius+plan.Outset);
   c.Nodes.Add(Tuple.Create(node,16.0));
   c.Lines.Add(new LineSpan(plan.Hub+ray*plan.Radius,node-ray*19));
  }
  return c;
 }
 Clearance RootClearance(Point[] positions,double size,double radius,int count){
  var c=new Clearance();c.Nodes.Add(Tuple.Create(LayoutCenter,(settingMode?orbDiameter+42:orbDiameter)/2.0+1));
  // Conservatively reserve the main circular rail including its decorative breaks.
  SampleArc(c,LayoutCenter,new Vector(1,0),radius,0,360);
  for(int i=0;i<count;i++){
   var ray=positions[i]-LayoutCenter;ray.Normalize();
   c.Nodes.Add(Tuple.Create(positions[i],size/2));
   c.Lines.Add(new LineSpan(LayoutCenter+ray*radius,positions[i]-ray*(size/2+3)));
  }
  return c;
 }
 static void AddPathLines(Clearance outSet,Path p){
  if(p==null||p.Data==null)return;
  var geometry=p.Data.GetFlattenedPathGeometry(.5,ToleranceType.Absolute);
  var offset=new Vector(Coord(Canvas.GetLeft(p)),Coord(Canvas.GetTop(p)));
  Func<Point,Point> convert=q=>(geometry.Transform==null?q:geometry.Transform.Transform(q))+offset;
  foreach(var figure in geometry.Figures){
   var last=convert(figure.StartPoint);
   foreach(var s in figure.Segments){
    var line=s as LineSegment;var poly=s as PolyLineSegment;
    if(line!=null){var next=convert(line.Point);outSet.Lines.Add(new LineSpan(last,next));last=next;}
    else if(poly!=null)foreach(var x in poly.Points){var next=convert(x);outSet.Lines.Add(new LineSpan(last,next));last=next;}
   }
  }
 }
 Clearance ExistingSettingClearance(){
  var c=new Clearance();c.Nodes.Add(Tuple.Create(LayoutCenter,(settingMode?orbDiameter+42:orbDiameter)/2.0+1));
  for(int i=0;i<RevealedCount;i++){c.Nodes.Add(Tuple.Create(centers[i],items[i].Width/2));AddPathLines(c,wires[i]);}
  foreach(var layer in ShownSettings()){
   foreach(var rail in layer.Rails)AddPathLines(c,rail.Path);
   foreach(var n in layer.Nodes){c.Nodes.Add(Tuple.Create(n.Center,n.Button.Width/2));AddPathLines(c,n.Stem.Path);}
  }
  return c;
 }
 ArcPlan ChooseSettingPlan(SettingPage page,Point parent,Point origin,Rect area,double startDistance,double factor,Clearance prior,bool search){
  var forward=SettingBranchAxis(page,parent,origin,area);
  double score;
  var best=SearchSettingAxis(page,parent,forward,forward,area,startDistance,factor,prior,search,20,out score);
  // Do not bend merely because a different bearing makes the layout bigger.
  // Complete the existing contraction along the exact parent stem first.
  if(!search||factor>.001||area.IsEmpty||!SidewaysSettings()||(best.Fits&&best.Clear))return best;
  double bestCost=score;
  foreach(double d in new[]{10.0,20,35,50,70,90,120,150}){
   ArcPlan fit=null;double fitCost=double.PositiveInfinity;
   foreach(int sign in new[]{-1,1}){
    var sector=Rotate(forward,d*sign);
    double cost;var candidate=SearchSettingAxis(page,parent,forward,sector,area,startDistance,factor,prior,true,4,out cost);
    cost+=d*.45;
    if(candidate.Fits&&candidate.Clear){if(cost<fitCost){fit=candidate;fitCost=cost;}}
    else if(cost<bestCost){bestCost=cost;best=candidate;}
   }
   if(fit!=null)return fit;
  }
  return best;
 }
 ArcPlan SearchSettingAxis(SettingPage page,Point parent,Vector stem,Vector axis,Rect area,double startDistance,double factor,Clearance prior,bool search,int maxSteps,out double scoreOut){
  int count=BranchNames(page).Length;scoreOut=0;
  double baseline=EffectiveBranchOffset(factor),tilt=SettingTilt(count);
  ArcPlan best=null;double bestScore=double.PositiveInfinity;
  // Preserve the selected ray. Try shifting the next arc farther outward first,
  // then narrowing its sweep or reducing its radius without changing saved sliders.
  foreach(double sweep in new[]{tilt,Math.Min(tilt,68),Math.Min(tilt,55),Math.Min(tilt,44)}.Distinct()){
   for(int step=0;step<=(search?maxSteps:0);step++){
    var hub=parent+stem*(baseline+12*step);
    double radius,outset;FitSettingShape(page,hub,axis,count,sweep,area,startDistance,factor,out radius,out outset);
    foreach(double shrink in (search?new[]{0.0,12,24,36}:new[]{0.0})){
     double r=Math.Max(18,radius-shrink);
     double orbit=Math.Max(r+22,Math.Max(radius+outset-shrink,38/(2*Math.Sin(sweep*Math.PI/(180*(count-1))))));
     var plan=new ArcPlan{Hub=hub,Axis=axis,Radius=r,Outset=orbit-r,Tilt=sweep};
     var shape=SettingClearance(plan,count);
     double spill=0;
     if(!area.IsEmpty)foreach(var n in shape.Nodes){
      var pt=n.Item1;double pad=42;
      spill+=Math.Max(0,area.Left+pad-pt.X)+Math.Max(0,pt.X+pad-area.Right)+Math.Max(0,area.Top+pad-pt.Y)+Math.Max(0,pt.Y+pad-area.Bottom);
     }
     plan.Fits=spill<.01;
     int hits=CollisionCount(shape,prior,search?20:1);plan.Clear=hits==0;
     if(plan.Fits&&plan.Clear){scoreOut=step*1.6+shrink*.10+(tilt-sweep)*.30;return plan;}
     double score=spill*10+hits*60+step*1.6+shrink*.10+(tilt-sweep)*.30;
     if(score<bestScore){bestScore=score;scoreOut=score;best=plan;}
     if(!search)return best;
    }
   }
  }
  return best;
 }
 // Clip only unrelated line groups when a cramped desktop leaves no safe
 // geometry. Intentional joints inside a ring and between shared sectors stay intact.
 static Geometry InFrame(Path path,double width){
  var g=path.Data.GetWidenedPathGeometry(new Pen(Brushes.White,width));
  var shift=new Vector(Coord(Canvas.GetLeft(path))+FrameX,Coord(Canvas.GetTop(path))+FrameY);
  if(shift.LengthSquared>.001){
   var group=new GeometryGroup();group.Children.Add(g);group.Transform=new TranslateTransform(shift.X,shift.Y);g=group.GetFlattenedPathGeometry();
  }
  return g;
 }
 static GeometryGroup NewObstacle(){return new GeometryGroup{FillRule=FillRule.Nonzero};}
 static void AddNodeObstacle(GeometryGroup group,FrameworkElement visual,bool round){
  if(visual==null||visual.Visibility==Visibility.Collapsed||double.IsNaN(visual.Width)||double.IsNaN(visual.Height)||visual.Width<=0||visual.Height<=0)return;
  double x=Coord(Canvas.GetLeft(visual))+FrameX,y=Coord(Canvas.GetTop(visual))+FrameY;
  group.Children.Add(round?(Geometry)new EllipseGeometry(new Point(x+visual.Width/2,y+visual.Height/2),visual.Width/2+2,visual.Height/2+2):new RectangleGeometry(new Rect(x-2,y-2,visual.Width+4,visual.Height+4)));
 }
 void ProtectLineGroups(){
  if(!open&&!settingMode&&!CommandsOpen)return;
  var prior=NewObstacle();var labels=NewObstacle();
  if(settingMode){
   foreach(var c in settingCaptions)if(c!=null&&c.Visibility==Visibility.Visible)AddNodeObstacle(labels,c,false);
   foreach(var layer in ShownSettings())foreach(var n in layer.Nodes)if(n.Label.Visibility==Visibility.Visible)AddNodeObstacle(labels,n.Label,false);
  }
  Action<IEnumerable<Path>,IEnumerable<FrameworkElement>> protect=(paths,nodes)=>{
   var list=paths.Where(x=>x!=null&&x.Data!=null).ToArray();
   var obstacles=NewObstacle();obstacles.Children.Add(prior.Clone());if(labels.Children.Count>0)obstacles.Children.Add(labels);
   // Clip in the path's own coordinates so its decorative arcs remain vector paths.
   Geometry clip=null;
   if(obstacles.Children.Count>0){
    var rect=new RectangleGeometry(new Rect(0,0,FullW,FullH));
    clip=new CombinedGeometry(GeometryCombineMode.Exclude,rect,obstacles);clip.Freeze();
   }
   foreach(var path in list){
    var shape=InFrame(path,6);
    path.Clip=null;
    if(clip!=null&&shape.FillContainsWithDetail(obstacles)!=IntersectionDetail.Empty){
     double dx=Coord(Canvas.GetLeft(path))+FrameX,dy=Coord(Canvas.GetTop(path))+FrameY;
     if(Math.Abs(dx)+Math.Abs(dy)<.01)path.Clip=clip;
     else{var local=clip.Clone();local.Transform=new TranslateTransform(-dx,-dy);local.Freeze();path.Clip=local;}
    }
   }
   foreach(var path in list)prior.Children.Add(InFrame(path,7));
   foreach(var n in nodes)AddNodeObstacle(prior,n,true);
  };
  protect(wires.Take(RevealedCount),items.Take(RevealedCount).Cast<FrameworkElement>().Concat(new[]{settingMode?settingDisk:orb}));
  foreach(var layer in ShownSettings().Concat(folding)){
   protect(layer.Rails.Select(x=>x.Path).Concat(layer.Nodes.Select(n=>n.Stem.Path)),layer.Nodes.Select(n=>(FrameworkElement)n.Button));
  }
  // All second-ring sectors have the same polar circle when multiple groups are
  // open: treat them as one layer so the exact shared endpoints are retained.
  var second=wingVisuals.Concat(parkedWings.Values.SelectMany(w=>w.Visuals)).ToArray();
  protect(second.OfType<Path>().Where(x=>!IsWingDragRail(x)),second.OfType<Button>());
  protect(thirdVisuals.OfType<Path>().Where(x=>!IsWingDragRail(x)),thirdVisuals.OfType<Button>());
  protect(wingDropPreview,new FrameworkElement[0]);
 }
 void ClearRootProtection(){foreach(var path in wires)if(path!=null)path.Clip=null;}
 Geometry VisibleLine(Path path){
  Geometry shape=InFrame(path,1);
  if(path.Clip!=null){
   double dx=Coord(Canvas.GetLeft(path))+FrameX,dy=Coord(Canvas.GetTop(path))+FrameY;
   var clip=new GeometryGroup();clip.Children.Add(path.Clip);clip.Transform=new TranslateTransform(dx,dy);
   shape=new CombinedGeometry(GeometryCombineMode.Intersect,shape,clip);
  }
  return shape;
 }
 void AssertVisibleGroupsClear(){
  var prior=NewObstacle();
  Action<IEnumerable<Path>> check=paths=>{
   var group=paths.Where(x=>x!=null&&x.Data!=null).Select(x=>VisibleLine(x)).ToArray();
   if(prior.Children.Count>0)foreach(var shape in group)Check(shape.FillContainsWithDetail(prior)==IntersectionDetail.Empty,"visible lines of different groups have no intersection");
   foreach(var shape in group)prior.Children.Add(shape);
  };
  check(wires.Take(RevealedCount));
  foreach(var layer in ShownSettings())check(layer.Rails.Select(r=>r.Path).Concat(layer.Nodes.Select(n=>n.Stem.Path)));
  check(wingVisuals.Concat(parkedWings.Values.SelectMany(w=>w.Visuals)).OfType<Path>().Where(x=>!IsWingDragRail(x)));
  check(thirdVisuals.OfType<Path>().Where(x=>!IsWingDragRail(x)));
 }
 void TestArcClearance(string file){
  var saved=(int[])layoutSize.Clone();var priorParallel=parallelArcs;
  try{
   Collapse();edgeTestArea=new Rect(-700,-290,1600,790);testSidewaysSettings=true;
   layoutSize[0]=110;layoutSize[1]=80;layoutSize[2]=130;layoutSize[3]=90;parallelArcs=true;
   SwitchSettings(true);items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   ClickCascade(SettingPage.View,4);Check(cascade.Count==2&&settingsPage==SettingPage.OrbStyle,"sphere style branch reproduced");
   ProtectLineGroups();
   AssertVisibleGroupsClear();
   foreach(var layer in ShownSettings())RenderCascadeOpen(layer,RevealDuration);
   RefreshCascade();var crop=edgeTestArea.Value;crop.Offset(FrameX,FrameY);SaveSettingsPreview(file,"-NoCrossing",crop);
   // All appearance submenus, the deepest path, and simultaneous root branches.
   foreach(var destination in new[]{SettingPage.Contrast,SettingPage.Reveal,SettingPage.MotionStyle,SettingPage.Color,SettingPage.Palette}){
    if(destination==SettingPage.MotionStyle&&settingsPage!=SettingPage.Reveal)GoToSettingsPage(SettingPage.Reveal);
    if(destination==SettingPage.Palette&&settingsPage!=SettingPage.Color)GoToSettingsPage(SettingPage.Color);
    GoToSettingsPage(destination);ProtectLineGroups();AssertVisibleGroupsClear();
   }
   GoToSettingsPage(SettingPage.View);ClickCascade(SettingPage.View,4);
   items[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(parkedSettings.ContainsKey(SettingPage.View),"appearance and shortcut settings remain concurrent");
   ProtectLineGroups();AssertVisibleGroupsClear();
   SwitchSettings(false);Collapse();
   var left=Links(0);var right=Links(1);var sa=left.ToArray();var sb=right.ToArray();
   try{
    left.Clear();right.Clear();for(int i=0;i<20;i++){left.Add(new Branch("A "+i,"notepad.exe"));right.Add(new Branch("B "+i,"explorer.exe"));}
    for(int i=0;i<8;i++)left[0].Children.Add(new Branch("C "+i,"notepad.exe"));
    // A generous work area exercises the complete two-ring/third-ring arrangement.
    edgeTestArea=new Rect(-700,-650,1600,1400);
    SetOpen(true);ShowWing(0);ShowWing(1);ProtectLineGroups();AssertVisibleGroupsClear();
    ShowThirdWing(0,left[0]);Check(thirdStrip!=null,"third ring opens for crossing check");
    ProtectLineGroups();AssertVisibleGroupsClear();
    ScrollThirdBy(1);ProtectLineGroups();AssertVisibleGroupsClear();
   }finally{RemoveWing();left.Clear();right.Clear();left.AddRange(sa);right.AddRange(sb);}

  }finally{testSidewaysSettings=false;edgeTestArea=null;SwitchSettings(false);Collapse();parallelArcs=priorParallel;Array.Copy(saved,layoutSize,saved.Length);ApplyLayoutDimensions();ClearRootProtection();}
 }
}
}
