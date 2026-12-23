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
  public Point Hub;public Vector Axis;public double Radius,Outset,Tilt;public bool Fits,Clear;public int NodeHits;
 }
 struct LineSpan {
  public Point A,B;
  public LineSpan(Point a,Point b){A=a;B=b;}
 }
 sealed class Clearance {
  public readonly List<LineSpan> Lines=new List<LineSpan>();
  public readonly List<Tuple<Point,double>> Nodes=new List<Tuple<Point,double>>();
  public readonly List<Rect> Captions=new List<Rect>();
  public void Add(Clearance q){Lines.AddRange(q.Lines);Nodes.AddRange(q.Nodes);Captions.AddRange(q.Captions);}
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
 Clearance ExistingSettingClearance(bool preserveCaptions=false){
  var c=new Clearance();c.Nodes.Add(Tuple.Create(LayoutCenter,(settingMode?orbDiameter+42:orbDiameter)/2.0+1));
  for(int i=0;i<RevealedCount;i++){c.Nodes.Add(Tuple.Create(centers[i],items[i].Width/2));AddPathLines(c,wires[i]);}
  foreach(var layer in ShownSettings()){
   foreach(var rail in layer.Rails)AddPathLines(c,rail.Path);
   foreach(var n in layer.Nodes){c.Nodes.Add(Tuple.Create(n.Center,n.Button.Width/2));AddPathLines(c,n.Stem.Path);}
  }
  if(preserveCaptions){
   foreach(var layer in folding){foreach(var rail in layer.Rails)AddPathLines(c,rail.Path);foreach(var n in layer.Nodes){c.Nodes.Add(Tuple.Create(n.Center,n.Button.Width/2));AddPathLines(c,n.Stem.Path);}}
   var labels=settingCaptions.Concat(ShownSettings().Concat(folding).SelectMany(l=>l.Nodes.Select(n=>n.Label)));
   foreach(var label in labels)if(label!=null&&label.Visibility==Visibility.Visible&&!double.IsNaN(label.Width)&&!double.IsNaN(label.Height)&&label.Width>0&&label.Height>0){
    var box=new Rect(Coord(Canvas.GetLeft(label)),Coord(Canvas.GetTop(label)),label.Width,label.Height);box.Inflate(2,2);c.Captions.Add(box);
   }
  }
  return c;
 }
 // Compare usable curves, not just the first in-bounds candidate. A short gap
 // from the parent is not worth reducing a 120-DIP ring to 20 DIP.
 double SettingReadability(ArcPlan p){
  if(p==null||!p.Fits||p.NodeHits>0)return double.NegativeInfinity;
  return Math.Min(p.Radius,Math.Max(18,BranchRadius))+.60*p.Outset+.10*p.Tilt+(p.Clear?10:0);
 }
 // Test the same caption anchor, actual localized WPF text metrics and
 // occupied stem rectangles used by LayoutSettingsLabels. A plan must leave
 // room for the full text at a readable size, not merely the icon hit boxes.
 sealed class SettingCaptionFit {
  public Size[] Text;public Rect[] Reserved;
 }
 SettingCaptionFit MeasureSettingCaptions(SettingPage page,Clearance prior){
  var text=new Size[BranchNames(page).Length];
  for(int i=0;i<text.Length;i++){
   var label=new TextBlock{Text=SettingNameFor(page,i),FontFamily=FontFamily,FontSize=8.5};
   label.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
   text[i]=new Size(Math.Max(20,Math.Ceiling(label.DesiredSize.Width)+2),Math.Ceiling(label.DesiredSize.Height)+1);
  }
  var occupied=prior.Nodes.Select(n=>NodeBox(n.Item1,n.Item2+1)).Concat(prior.Captions).ToList();
  foreach(var span in prior.Lines){var box=new Rect(span.A,span.B);box.Inflate(1.5,1.5);occupied.Add(box);}
  return new SettingCaptionFit{Text=text,Reserved=occupied.ToArray()};
 }
 bool FullSettingCaptions(SettingPage page,ArcPlan plan,Rect area,SettingCaptionFit fit,bool boundaryOnly=false){
  int count=fit.Text.Length;var rays=Enumerable.Range(0,count).Select(i=>Rotate(plan.Axis,NodeAngle(SettingSlot(page,i),count,plan.Tilt))).ToArray();
  var points=rays.Select(ray=>plan.Hub+ray*(plan.Radius+plan.Outset)).ToArray();
  var occupied=new List<Rect>(fit.Reserved);
  for(int i=0;i<count;i++){
   var pt=points[i];int side=CaptionSide(rays[i]);double w=fit.Text[i].Width,h=fit.Text[i].Height,g=20;
   if(w>144)return false;
   var cap=new Rect(Math.Abs(side)==2?(side<0?pt.X-g-w:pt.X+g):pt.X-w/2,Math.Abs(side)==2?pt.Y-h/2:side<0?pt.Y-g-h:pt.Y+g,w,h);
   if(!area.Contains(cap))return false;
   if(boundaryOnly)continue;
   cap.Inflate(4,1);if(occupied.Any(box=>box.IntersectsWith(cap))||points.Where((pt2,k)=>k!=i).Any(pt2=>NodeBox(pt2,17).IntersectsWith(cap)))return false;
   cap.Inflate(-2,0);occupied.Add(cap);
  }
  return true;
 }
 ArcPlan ChooseSettingPlan(SettingPage page,Point parent,Point origin,Rect area,double startDistance,double factor,Clearance prior,bool search,bool readableTail=false,bool fitOnly=false,bool stablePlacement=false){
  var forward=SettingBranchAxis(page,parent,origin,area);
  double score;
  var best=SearchSettingAxis(page,parent,forward,forward,area,startDistance,factor,prior,search,20,out score,null,fitOnly);
  if(!search||area.IsEmpty||fitOnly&&best.Fits)return best;
  // Ancestors may contract to leave room for their descendants. The current
  // tail need not inherit that contraction if its own outward sector has room.
  bool small=!best.Fits||!best.Clear||best.Radius<Math.Max(18,BranchRadius)*.82;
  if(readableTail&&small&&factor<.999){
   double trialScore;
   var full=SearchSettingAxis(page,parent,forward,forward,area,startDistance,factor,prior,true,20,out trialScore,1);
   if(SettingReadability(full)>SettingReadability(best)+.01){best=full;score=trialScore;}
  }
  // Frozen ancestors are obstacles, but the outgoing parent ray remains the
  // primary bearing. A moderately smaller, readable child on that side is
  // preferable to a full-size child which appears to belong to another button.
  if(stablePlacement&&readableTail&&search&&!area.IsEmpty){
   double minimum=Math.Max(36,Math.Max(18,BranchRadius)*.35);
   var captionFit=MeasureSettingCaptions(page,prior);
   if(best.Fits&&best.Clear&&best.Radius>=minimum&&best.Radius>=Math.Max(18,BranchRadius)*.72&&FullSettingCaptions(page,best,area,captionFit,true))return best;
   var aligned=FindStableFreeArc(page,parent,forward,area,startDistance,factor,prior,null,true,captionFit);
   if(aligned!=null)return aligned;
  }
  // Prefer the actual parent ray, but a small bend is better than an
  // overlapping or unreadably crushed terminal menu.
  small=!best.Fits||!best.Clear||best.Radius<Math.Max(18,BranchRadius)*.72;
  if(!SidewaysSettings()&&!stablePlacement)return best;
  if(!small&&(factor>.001||best.Fits&&best.Clear))return best;
  if(!readableTail&&factor>.001&&best.NodeHits==0)return best;
  double bestCost=score,bestQuality=SettingReadability(best);
  foreach(double d in new[]{10.0,20,35,50,70,90,120,150}){
   if(factor>.001&&d>35&&!stablePlacement)break;
   ArcPlan fit=null;double fitCost=double.PositiveInfinity;
   foreach(int sign in new[]{-1,1}){
    var sector=Rotate(forward,d*sign);
    double cost;var candidate=SearchSettingAxis(page,parent,forward,sector,area,startDistance,factor,prior,true,d<=35?8:4,out cost,readableTail?1:(double?)null,fitOnly);
    cost+=d*.45;
    if(candidate.Fits&&candidate.NodeHits==0){
     double quality=SettingReadability(candidate)-.24*d;
     if(quality>bestQuality+2){bestQuality=quality;best=candidate;bestCost=cost;}
     if(candidate.Clear&&cost<fitCost){fit=candidate;fitCost=cost;}
    }
    else if(double.IsNegativeInfinity(bestQuality)&&(candidate.Fits&&!best.Fits||candidate.Fits==best.Fits&&cost<bestCost)){bestCost=cost;best=candidate;}
   }
   if(!readableTail&&fit!=null)return fit;
   if(best.Fits&&best.Clear&&best.Radius>=Math.Max(18,BranchRadius)*.94)break;
  }
  // If the original outward hub itself causes overlap, pivot the gap into
  // a nearby free sector. This is a last resort: a safe exact stem wins.
  if(!fitOnly&&(!best.Fits||best.NodeHits>0||stablePlacement&&readableTail&&best.Radius<Math.Max(18,BranchRadius)*.72)){
   foreach(double d in new[]{20.0,35,50,70,90,120,150,180}){
    ArcPlan safe=null;double quality=double.NegativeInfinity;
    foreach(int sign in new[]{-1,1}){
     var sector=Rotate(forward,d*sign);double cost;
     var candidate=SearchSettingAxis(page,parent,sector,sector,area,startDistance,factor,prior,true,stablePlacement?8:4,out cost,readableTail?1:(double?)null);
     if(candidate.Fits&&candidate.NodeHits==0){double q=SettingReadability(candidate);if(q>quality){quality=q;safe=candidate;}}
     else if(candidate.Fits&&!best.Fits||candidate.Fits==best.Fits&&candidate.NodeHits<best.NodeHits)best=candidate;
    }
    if(safe!=null){if(!best.Fits||best.NodeHits>0)return safe;if(SettingReadability(safe)-.20*d>SettingReadability(best)+4)best=safe;if(best.Radius>=Math.Max(18,BranchRadius)*.94)break;}
   }
  }
  if(stablePlacement&&(!best.Fits||best.NodeHits>0||readableTail&&best.Radius<Math.Max(18,BranchRadius)*.72))
   best=FindStableFreeArc(page,parent,forward,area,startDistance,factor,prior,best);
  return best;
 }
 // Last resort for independently placed children on a crowded monitor. Search
 // nearby free sectors and progressively farther hubs, using only cheap
 // bounds/rectangle tests until a candidate has no occupied button or label.
 ArcPlan FindStableFreeArc(SettingPage page,Point parent,Vector forward,Rect area,double startDistance,double factor,Clearance prior,ArcPlan best,bool aligned=false,SettingCaptionFit captionFit=null){
  int count=BranchNames(page).Length;double tilt=SettingTilt(count),gap=EffectiveBranchOffset(factor);
  double quality=SettingReadability(best);
  double limit=Math.Min(620,Math.Max(area.Width,area.Height)*.55);
  var names=BranchNames(page);
  var deviations=aligned?new[]{0.0,10,20,35,50,70}:new[]{0.0,15,30,45,60,75,90,120,150,180};
  var trials=aligned?deviations.SelectMany(d=>new[]{0.0,24,48,72}.Select(shrink=>Tuple.Create(d,shrink))):new[]{0.0,24,48}.SelectMany(shrink=>deviations.Select(d=>Tuple.Create(d,shrink)));
  double minimum=Math.Max(36,Math.Max(18,BranchRadius)*.35),lastDeviation=-1;
  foreach(var trial in trials){
   double d=trial.Item1,shrink=trial.Item2;
   if(aligned&&d!=lastDeviation&&best!=null)return best;
   lastDeviation=d;
   {
    foreach(int sign in d==0||d==180?new[]{1}:new[]{-1,1}){
     var axis=Rotate(forward,d*sign);
     foreach(double sweep in new[]{tilt,Math.Min(tilt,68),Math.Min(tilt,55),Math.Min(tilt,44)}.Distinct()){
      var rays=Enumerable.Range(0,count).Select(i=>Rotate(axis,NodeAngle(i,count,sweep))).ToArray();
      for(double distance=gap;distance<=limit;distance+=24){
       Point hub=parent+axis*distance;double radius,outset;FitSettingShape(page,hub,axis,count,sweep,area,startDistance,1,out radius,out outset);
       double r=Math.Max(18,radius-shrink),orbit=Math.Max(r+22,Math.Max(radius+outset-shrink,38/(2*Math.Sin(sweep*Math.PI/(180*(count-1))))));
       if(aligned&&r<minimum)continue;
       var plan=new ArcPlan{Hub=hub,Axis=axis,Radius=r,Outset=orbit-r,Tilt=sweep,Fits=true};
       var points=new Point[count];bool safe=true;
       for(int i=0;i<count;i++){
        var pt=hub+rays[i]*orbit;points[i]=pt;
        if(!area.Contains(NodeBox(pt,42))||prior.Nodes.Any(n=>(pt-n.Item1).LengthSquared<Math.Pow(16+n.Item2+4,2))||prior.Captions.Any(b=>NodeBox(pt,17).IntersectsWith(b))){safe=false;break;}
       }
       if(!safe)continue;
       int labels=0;
       for(int i=0;i<count;i++){
        var pt=points[i];int side=CaptionSide(rays[i]);double w=Math.Max(30,Math.Min(112,names[i].Length*5.2+4)),h=15,g=20;
        var cap=new Rect(Math.Abs(side)==2?(side<0?pt.X-g-w:pt.X+g):pt.X-w/2,Math.Abs(side)==2?pt.Y-h/2:side<0?pt.Y-g-h:pt.Y+g,w,h);
        if(area.Contains(cap)&&!prior.Captions.Any(box=>box.IntersectsWith(cap))&&!prior.Nodes.Any(n=>NodeBox(n.Item1,n.Item2+2).IntersectsWith(cap))&&!points.Where((pt2,k)=>k!=i).Any(pt2=>NodeBox(pt2,17).IntersectsWith(cap)))labels++;
       }
       if(aligned&&!FullSettingCaptions(page,plan,area,captionFit))continue;
       if(aligned)labels=count;
       double estimate=Math.Min(r,Math.Max(18,BranchRadius))+.60*plan.Outset+.10*sweep-.20*d-.035*(distance-gap)+4*labels;
       if(estimate+10<=quality+1)continue;
       plan.Clear=CollisionCount(SettingClearance(plan,count),prior,1)==0;
       if(aligned&&!plan.Clear)continue;
       double q=estimate+(plan.Clear?10:0);
       if(q>quality+1){quality=q;best=plan;}
       if(plan.Clear&&r>=Math.Max(18,BranchRadius)*.94&&labels==count&&d<=45)return plan;
      }
     }
    }
   }
   if(!aligned&&best!=null&&best.Fits&&best.NodeHits==0&&d==deviations.Last())break;
  }
  return best;
 }
 ArcPlan SearchSettingAxis(SettingPage page,Point parent,Vector stem,Vector axis,Rect area,double startDistance,double factor,Clearance prior,bool search,int maxSteps,out double scoreOut,double? shapeFactor=null,bool fitOnly=false){
  int count=BranchNames(page).Length;scoreOut=0;
  double baseline=EffectiveBranchOffset(factor),tilt=SettingTilt(count);
  double fitFactor=shapeFactor??factor;
  ArcPlan best=null,clear=null;double bestScore=double.PositiveInfinity,clearScore=double.PositiveInfinity;
  // Try ALL outward positions at the original curve size before contracting.
  // Previously shrink was the inner loop, so the very first 18-DIP fit won.
  foreach(double shrink in (search?new[]{0.0,12,24,36}:new[]{0.0})){
   foreach(double sweep in new[]{tilt,Math.Min(tilt,68),Math.Min(tilt,55),Math.Min(tilt,44)}.Distinct()){
    double normalRadius,normalOutset;
    FitSettingShape(page,parent,axis,count,sweep,Rect.Empty,startDistance,fitFactor,out normalRadius,out normalOutset);
    for(int step=0;step<=(search?maxSteps:0);step++){
     var hub=parent+stem*(baseline+12*step);
     double radius,outset;FitSettingShape(page,hub,axis,count,sweep,area,startDistance,fitFactor,out radius,out outset);
     double r=Math.Max(18,radius-shrink);
     double orbit=Math.Max(r+22,Math.Max(radius+outset-shrink,38/(2*Math.Sin(sweep*Math.PI/(180*(count-1))))));
     var plan=new ArcPlan{Hub=hub,Axis=axis,Radius=r,Outset=orbit-r,Tilt=sweep};
     double spill=0;
     if(!area.IsEmpty)for(int k=0;k<count;k++){
      var pt=hub+Rotate(axis,NodeAngle(k,count,sweep))*orbit;const double pad=42;
      spill+=Math.Max(0,area.Left+pad-pt.X)+Math.Max(0,pt.X+pad-area.Right)+Math.Max(0,area.Top+pad-pt.Y)+Math.Max(0,pt.Y+pad-area.Bottom);
     }
     plan.Fits=spill<.01;
     double loss=4*Math.Max(0,normalRadius-r)+2*Math.Max(0,normalOutset-plan.Outset);
     double cost=step*1.6+(tilt-sweep)*.30+loss;
     // During the factor probes there is no descendant after this leaf, so
     // only its existence inside the work area matters. The chosen visible
     // layout still runs the exact clearance solve once in AddCascadeLayer.
     if(fitOnly){
      if(plan.Fits){plan.Clear=true;scoreOut=cost;return plan;}
      double edgeScore=spill*10+cost;
      if(best==null||edgeScore<bestScore){best=plan;bestScore=edgeScore;scoreOut=edgeScore;}
      if(!search)return best;
      continue;
     }
     // An off-screen candidate cannot beat any already in-bounds candidate.
     // Skip constructing dozens of sampled rail segments in that common case.
     if(search&&!plan.Fits&&(clear!=null||best!=null&&best.Fits))continue;
     // A crossed decorative line can be clipped later; overlapping icon hit
     // targets cannot. Prefer zero node conflicts even when a rail must clip.
     for(int k=0;k<count;k++){
      var pt=hub+Rotate(axis,NodeAngle(k,count,sweep))*orbit;
      foreach(var other in prior.Nodes)if((pt-other.Item1).LengthSquared<Math.Pow(16+other.Item2+4,2))plan.NodeHits++;
      foreach(var box in prior.Captions)if(NodeBox(pt,17).IntersectsWith(box))plan.NodeHits++;
     }
     if(search&&plan.NodeHits>0&&(clear!=null||best!=null&&best.Fits==plan.Fits&&best.NodeHits==0))continue;
     var shape=SettingClearance(plan,count);
     int hits=CollisionCount(shape,prior,1);plan.Clear=hits==0&&plan.NodeHits==0;
     // Count all collisions only if this candidate could improve the fallback.
     // A clear candidate always wins regardless of how badly other rails cross.
     if(search&&!plan.Clear){
      if(clear!=null)continue;
      double lower=spill*10+60+cost+plan.NodeHits*1200;
      if(best!=null&&(best.Fits&&!plan.Fits||best.Fits==plan.Fits&&lower>=bestScore))continue;
      hits=CollisionCount(shape,prior,20);
     }
     if(plan.Fits&&plan.Clear){
      if(!search||loss<.01&&Math.Abs(sweep-tilt)<.01){scoreOut=cost;return plan;}
      if(cost<clearScore){clearScore=cost;clear=plan;}
     }
     double score=spill*10+hits*60+cost+plan.NodeHits*1200;
     if(best==null||plan.Fits&&!best.Fits||plan.Fits==best.Fits&&score<bestScore){bestScore=score;scoreOut=score;best=plan;}
     if(!search)return best;
    }
   }
   // A reasonably sized clear plan is preferable to a more heavily shrunk one.
   if(clear!=null&&clear.Radius>=Math.Max(18,BranchRadius)*.94){scoreOut=clearScore;return clear;}
  }
  if(clear!=null){scoreOut=clearScore;return clear;}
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
 void ProtectLineGroups(SettingLayer only=null){
  if(!open&&!settingMode&&!CommandsOpen)return;
  var prior=NewObstacle();var labels=NewObstacle();
  if(settingMode){
   foreach(var c in settingCaptions)if(c!=null&&c.Visibility==Visibility.Visible)AddNodeObstacle(labels,c,false);
   foreach(var layer in ShownSettings())foreach(var n in layer.Nodes)if(n.Label.Visibility==Visibility.Visible)AddNodeObstacle(labels,n.Label,false);
  }
  Action<IEnumerable<Path>,IEnumerable<FrameworkElement>,bool> protect=(paths,nodes,change)=>{
   var list=paths.Where(x=>x!=null&&x.Data!=null).ToArray();
   if(!change){foreach(var path in list)prior.Children.Add(InFrame(path,7));foreach(var n in nodes)AddNodeObstacle(prior,n,true);return;}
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
  protect(wires.Take(RevealedCount),items.Take(RevealedCount).Cast<FrameworkElement>().Concat(new[]{settingMode?settingDisk:orb}),only==null);
  foreach(var layer in ShownSettings().Concat(folding).Where(l=>l!=only)){
   protect(layer.Rails.Select(x=>x.Path).Concat(layer.Nodes.Select(n=>n.Stem.Path)),layer.Nodes.Select(n=>(FrameworkElement)n.Button),only==null);
  }
  if(only!=null){protect(only.Rails.Select(x=>x.Path).Concat(only.Nodes.Select(n=>n.Stem.Path)),only.Nodes.Select(n=>(FrameworkElement)n.Button),true);return;}
  // All second-ring sectors have the same polar circle when multiple groups are
  // open: treat them as one layer so the exact shared endpoints are retained.
  var second=wingVisuals.Concat(parkedWings.Values.SelectMany(w=>w.Visuals)).ToArray();
  protect(second.OfType<Path>().Where(x=>!IsWingDragRail(x)),second.OfType<Button>(),true);
  protect(thirdVisuals.OfType<Path>().Where(x=>!IsWingDragRail(x)),thirdVisuals.OfType<Button>(),true);
  protect(wingDropPreview,new FrameworkElement[0],true);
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
  // Pairwise actual visible clips avoid WPF's nonzero aggregate winding
  // ambiguity when many preserved path geometries meet at nearby points.
  var prior=new List<Geometry>();
  Action<IEnumerable<Path>> check=paths=>{
   var group=paths.Where(x=>x!=null&&x.Data!=null).Select(x=>VisibleLine(x)).ToArray();
   foreach(var shape in group)foreach(var earlier in prior)Check(shape.FillContainsWithDetail(earlier)==IntersectionDetail.Empty,"visible lines of different groups have no intersection");
   prior.AddRange(group);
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
