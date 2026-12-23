using System.Xml.Linq;
using System.Linq;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FrostLineLens {
sealed partial class LensWindow {
 const double WingDefaultIconSize=31;
 double activeWingIconSize=WingDefaultIconSize;
 double WantedWingIconSize{get{return Math.Max(24,layoutSize[1] < 40 ? WingDefaultIconSize+(layoutSize[1]-40)*.7 : layoutSize[1]-9*Math.Max(0,(100-layoutSize[1])/60.0));}}
 readonly List<System.Windows.Shapes.Path> wingDropPreview=new List<System.Windows.Shapes.Path>();
 int wingPreviewRoot=-1,wingPreviewChild=-1,wingPreviewCount;
 sealed class WingArc {
  readonly Point center;
  readonly Vector axis;
  readonly double half;
  readonly double railLeft,railRight,firstAngle,lastAngle;
  public readonly bool Shared;
  public readonly double Orbit,Radius,IconSize;
  public readonly int Count;
  public WingArc(Point center,Vector axis,int count,double orbit,double half,double iconSize,double stemLength){
   this.center=center;this.axis=axis;Count=count;Orbit=orbit;Radius=orbit-iconSize/2-stemLength;IconSize=iconSize;this.half=half;
   railLeft=railRight=Math.Min(89,half+5);firstAngle=count<=1?0:-half;lastAngle=count<=1?0:half;
  }
  public WingArc(Point center,Vector axis,int count,double orbit,double half,double iconSize,double stemLength,double left,double right,double first,double last):this(center,axis,count,orbit,half,iconSize,stemLength){
   Shared=true;railLeft=left;railRight=right;firstAngle=first;lastAngle=last;
  }
  public double SlotRadians{get{return Count<=1?Math.Max(8,(railLeft+railRight)/2)*Math.PI/180:((lastAngle-firstAngle)/(Count-1))*Math.PI/180;}}
  public Vector Ray(double i){return Rotate(axis,Math.Max(-railLeft,Math.Min(railRight,firstAngle+i*SlotRadians*180/Math.PI)));}
  public Point RailAt(double t){return center+Rotate(axis,-railLeft+(railLeft+railRight)*t)*Radius;}
  public bool Covers(Point p){var ray=p-center;double angle=Math.Atan2(Vector.CrossProduct(axis,ray),Vector.Multiply(axis,ray))*180/Math.PI;return angle>=-railLeft-.01&&angle<=railRight+.01;}
  public Point Icon(double i){return center+Ray(i)*Orbit;}
  public Point Middle{get{return center+axis*Radius;}}
  public Point Start{get{return RailAt(0);}}
  public Point End{get{return RailAt(1);}}
  public WingArc WithCount(int count){return count==Count?this:new WingArc(center,axis,count,Orbit,Math.Max(30,half*(count-1)/Math.Max(1,Count-1)),IconSize,Orbit-Radius-IconSize/2);}
  public Point Center{get{return center;}}
  public WingArc Translated(Vector delta){return new WingArc(center+delta,axis,Count,Orbit,half,IconSize,Orbit-Radius-IconSize/2);}
  public Vector Axis{get{return axis;}}
 }
 static double WingHalfAngle(int count){return Math.Min(87,Math.Max(30,18*(count-1)));}
 WingArc WingLayout(Point anchor,Vector axis,int count,double half,double iconSize=WingDefaultIconSize,double rootHalf=20){
  double required=count<=1?0:(iconSize+8)/(2*Math.Sin(half*Math.PI/(180*(count-1))));
  double orbit=Math.Max(61+(count-1)*4+layoutSize[2]-GeometryDefaults[2],Math.Max(required,rootHalf+iconSize/2+22));
  double stem=7.5+(layoutSize[3]-14)*.45;return new WingArc(anchor,axis,count,orbit+Math.Max(0,stem-7.5),half,iconSize,stem);
 }
 static Vector WingDirection(Point anchor){
  var axis=anchor-new Point(W/2,H/2);if(axis.LengthSquared<.01)return new Vector(1,0);
  axis.Normalize();return axis;
 }
 Point FanPoint(Point from,int index,int count){
  return WingLayout(from,WingDirection(from),count,WingHalfAngle(count)).Icon(index);
 }
 WingArc FitWingArc(Point anchor,int root,int count,Rect area){
  var preferred=WingDirection(anchor);
  double wanted=WantedWingIconSize,rootHalf=items[root].Width/2;var best=CompactWing(WingLayout(anchor,preferred,count,WingHalfAngle(count),wanted,rootHalf),root);
  if(area.IsEmpty)return best;
  double bestScore=double.PositiveInfinity;
  var standard=WingHalfAngle(count);
  double minSize=Math.Min(WingDefaultIconSize,wanted);
  for(double size=wanted;;size=Math.Max(minSize,size-8)){
   foreach(double half in new[]{standard,Math.Min(standard,70),Math.Min(standard,52)}){
    var natural=WingLayout(anchor,preferred,count,half,size,rootHalf);
    double spacing=count<=1?0:(size+8)/(2*Math.Sin(half*Math.PI/(180*(count-1))));
    double fullStem=natural.Orbit-natural.Radius-size/2;
    foreach(var stem in new[]{fullStem,Math.Max(3,fullStem*.5),3.0}.Distinct()){
    double minimum=Math.Max(spacing,rootHalf+size/2+Math.Max(10,stem+4));
    for(double orbit=Math.Max(minimum,natural.Orbit-fullStem+stem);;orbit=Math.Max(minimum,orbit-4)){
     var candidate=CompactWing(new WingArc(anchor,preferred,count,orbit,half,size,stem),root);
     var bounds=WingBounds(candidate);
     if(area.Contains(bounds))return candidate;
     double score=Math.Max(0,area.Left-bounds.Left)+Math.Max(0,bounds.Right-area.Right)+
                  Math.Max(0,area.Top-bounds.Top)+Math.Max(0,bounds.Bottom-area.Bottom);
     if(score<bestScore){bestScore=score;best=candidate;}
     if(orbit<=minimum)break;
    }
    }
   }
   if(size<=minSize)break;
  }
  return best;
 }
 WingArc CompactWing(WingArc arc,int root){
  int value=layoutSize[4];if(value>=100)return arc;
  double mainRadius=Math.Max(MainArcRadius+layoutSize[2]-67,orbDiameter/2.0+7);
  double hub=(arc.Center-LayoutCenter).Length;
  double gap=Math.Max(0,hub+arc.Radius-mainRadius);
  // Keep the arc beyond its parent button, even at the closest setting.
  double shift=Math.Min(gap*(1-value/100.0),Math.Max(0,arc.Radius-items[root].Width/2-9));
  if(shift<.01)return arc;
  Func<double,WingArc> nudge=offset=>arc.Translated(-arc.Axis*offset);
  Func<WingArc,bool> clear=candidate=>{
   for(int k=0;k<=24;k++){
    var point=candidate.RailAt(k/24.0);
    if((point-LayoutCenter).Length<mainRadius+5)return false;
    for(int j=0;j<RevealedCount;j++)if((point-centers[j]).Length<items[j].Width/2+5)return false;
   }
   for(int i=0;i<candidate.Count;i++){
    var icon=candidate.Icon(i);
    var rail=candidate.Center+candidate.Ray(i)*candidate.Radius;
    if((icon-LayoutCenter).Length<orbDiameter/2.0+candidate.IconSize/2+6||
       (rail-LayoutCenter).Length<mainRadius+6)return false;
    for(int j=0;j<RevealedCount;j++){
     double rootHalf=items[j].Width/2;
     if((icon-centers[j]).Length<rootHalf+candidate.IconSize/2+5||(rail-centers[j]).Length<rootHalf+6)return false;
    }
   }
   return true;
  };
  if(clear(nudge(shift)))return nudge(shift);
  double lo=0,hi=shift;
  for(int tries=0;tries<8;tries++){
   double middle=(lo+hi)/2;
   if(clear(nudge(middle)))lo=middle;else hi=middle;
  }
  return nudge(lo);
 }
 void TestWingDistance(){
  int saved=layoutSize[4];var parent=0;var anchor=centers[parent];
  try{
   var raw=WingLayout(anchor,WingDirection(anchor),16,WingHalfAngle(16),WingDefaultIconSize,items[parent].Width/2);
   layoutSize[4]=100;var far=CompactWing(raw,parent);
   layoutSize[4]=50;var near=CompactWing(raw,parent);
   double main=Math.Max(MainArcRadius+layoutSize[2]-67,orbDiameter/2.0+7);
   double gap=(far.Middle-LayoutCenter).Length-main;
   Check(Math.Abs((near.Middle-LayoutCenter).Length-main-gap*.5)<.05,"default secondary arc sits at half its former gap when clear");
   Check(near.Radius==far.Radius&&near.Orbit==far.Orbit&&near.Count==16&&near.Axis==far.Axis&&
     Math.Abs((near.Icon(4)-near.Icon(5)).Length-(far.Icon(4)-far.Icon(5)).Length)<.001,"gap changes position only, never spacing, count or stem length");
   var x=new XElement("lens");StoreLayoutDimensions(x);Check((int)x.Attribute("wingGap")==50&&ValidLayoutDimensions(x),"wing gap survives backup and default is 50");
   x.SetAttributeValue("wingGap","101");Check(!ValidLayoutDimensions(x),"backup rejects out-of-range gap");
   layoutSize[4]=1;var closest=CompactWing(raw,parent);
   Check(Vector.Multiply(closest.Middle-anchor,raw.Axis)>=items[parent].Width/2+8.9,"minimum gap keeps the arc outside the parent shortcut");
  }finally{layoutSize[4]=saved;}
 }
 Rect WingBounds(WingArc arc){
  var bounds=Rect.Empty;
  for(int i=0;i<arc.Count;i++)bounds.Union(BranchNodeBounds(arc.Icon(i),arc.Ray(i),arc.IconSize/2+2,false));
  if(arc.Shared)for(int i=0;i<=12;i++)bounds.Union(arc.RailAt(i/12.0));
  return bounds;
 }
 BranchStroke WingStroke(Point from,PathSegment segment,double alpha){
  return MakeBranchStroke(from,segment,0,1,alpha);
 }
 IEnumerable<BranchStroke> WingRails(WingArc arc,double alpha){
  var size=new Size(arc.Radius,arc.Radius);
  yield return WingStroke(arc.Middle,new ArcSegment(arc.Start,size,0,false,SweepDirection.Counterclockwise,true),alpha);
  yield return WingStroke(arc.Middle,new ArcSegment(arc.End,size,0,false,SweepDirection.Clockwise,true),alpha);
 }
 void AnimateWingRail(BranchStroke stroke,double delay,double duration){
  if(testMode||!SystemParameters.ClientAreaAnimation)return;
  var lag=TimeSpan.FromMilliseconds(delay);
  var d=TimeSpan.FromMilliseconds(duration);
  stroke.Path.Opacity=0;
  stroke.Path.BeginAnimation(OpacityProperty,new DoubleAnimation(0,stroke.Level,new Duration(TimeSpan.FromMilliseconds(35))){BeginTime=lag});
  stroke.Path.BeginAnimation(System.Windows.Shapes.Path.StrokeDashOffsetProperty,
   new DoubleAnimation(stroke.Span,0,new Duration(d)){BeginTime=lag,EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
 }
 void FadeWingIcon(UIElement el,double delay){
  if(testMode||!SystemParameters.ClientAreaAnimation)return;
  el.Opacity=0;el.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,new Duration(TimeSpan.FromMilliseconds(57))){BeginTime=TimeSpan.FromMilliseconds(delay)});
 }
 void PreviewWingDrop(MoveRef target,int addedCount=1){
  int root=target==null?-1:target.Root;
  int child=target==null?-1:target.Child;var list=DropChildren(target);
  int quantity=list==null?0:Math.Min(WingPageSize,Math.Min(WingLimit,list.Count+addedCount));
  if(root==wingPreviewRoot&&child==wingPreviewChild&&quantity==wingPreviewCount)return;
  ClearWingDropPreview();
  if(quantity==0)return;
  int i=root%8;
  if(child>=0){
   var arc3=PlanThirdWing(i,Links(root)[child],quantity);
   if(arc3==null)return;
   wingPreviewRoot=root;wingPreviewChild=child;wingPreviewCount=quantity;
   foreach(var rail in WingRails(arc3,BrightWhiteActive?.75:.5))wingDropPreview.Add(rail.Path);
   ProtectLineGroups();QueueMask();return;
  }
  var anchor=centers[i];
  ParkedWing parked;
  var existing=root/8!=page?null:activeWing==i?wingStrip:parkedWings.TryGetValue(i,out parked)?parked.Strip:null;
  var arc=existing!=null&&existing.Arc.Shared?existing.Arc:FitVisibleWingArc(anchor,i,quantity,CascadeBounds());
  wingPreviewRoot=root;wingPreviewCount=quantity;
  foreach(var visual in wingVisuals)visual.Visibility=Visibility.Hidden;
  foreach(var rail in WingRails(arc,BrightWhiteActive?.75:.5))wingDropPreview.Add(rail.Path);
  ProtectLineGroups();QueueMask();
 }
 void ClearWingDropPreview(){
  if(wingPreviewRoot<0)return;
  wingPreviewRoot=-1;wingPreviewChild=-1;wingPreviewCount=0;
  foreach(var line in wingDropPreview)canvas.Children.Remove(line);
  wingDropPreview.Clear();
  foreach(var visual in wingVisuals)visual.Visibility=Visibility.Visible;
  QueueMask();
 }
 void TestDynamicWing(string file){
  Collapse();SetOpen(true);
  var parent=0;
  var links=Links(parent);
  var old=links.ToArray();
  try{
   links.Clear();
   for(int i=0;i<15;i++)links.Add(new Branch("Demo "+(i+1),i%3==0?"explorer.exe":i%3==1?"notepad.exe":"ms-settings:"));
   var area=CascadeBounds();var anchor=centers[parent];
   var arc=FitWingArc(anchor,parent,links.Count,area);
   Check(arc.Orbit>WingLayout(anchor,WingDirection(anchor),4,WingHalfAngle(4)).Orbit+70,"15 shortcuts expand arc instead of compressing icons");
   for(int i=0;i<15;i++){
    var p=arc.Icon(i);
    for(int j=0;j<i;j++)Check((p-arc.Icon(j)).Length>=arc.IconSize+8-.01,"large arc keeps icons separated");
   }
   for(int root=0;root<4;root++){
    var near=centers[root];
    var edgeWork=new Rect(-near.X-14,-near.Y-14,700,600);
    var turned=FitWingArc(near,root,15,edgeWork);
    Check((turned.Axis-WingDirection(near)).Length<.01,"crowded wing never changes the selected shortcut bearing at an edge");
    var box=WingBounds(turned);
    box.Offset(FitAxis(box.Left,box.Right,edgeWork.Left,edgeWork.Right),FitAxis(box.Top,box.Bottom,edgeWork.Top,edgeWork.Bottom));
    edgeWork.Inflate(.02,.02);Check(edgeWork.Contains(box),"when needed the entire wing fits by translating the view, without turning");
   }
   int previousCount=targets.Count;
   while(targets.Count<8){targets.Add("notepad.exe");labels.Add("Direction fixture");}
   RefreshPage();
   for(int root=0;root<8;root++){
    if(root>=RevealedCount)break;
    var current=Links(root);var added=new Branch("Direction fixture","notepad.exe");current.Add(added);
    try{
     RemoveWing();ShowWing(root);
     var direction=WingDirection(centers[root]);
     var actual=wingStrip.Arc.Middle-wingStrip.Arc.Center;actual.Normalize();
     Check((actual-direction).Length<.001&&Vector.Multiply(wingStrip.Arc.Middle-centers[root],direction)>0,"opened wing faces outward after translating along shortcut ray "+root);
    }finally{RemoveWing();current.Remove(added);}
   }
   targets.RemoveRange(previousCount,targets.Count-previousCount);labels.RemoveRange(previousCount,labels.Count-previousCount);
   RefreshPage();ShowWing(parent);
   Check(wingCenters.Count==15&&wingVisuals.FindAll(x=>x is System.Windows.Shapes.Path).Count==17,"large branch draws only two half-arcs and separate outside stems");
   Check(wingVisuals.OfType<System.Windows.Shapes.Path>().Take(2).All(r=>((PathGeometry)r.Data).Figures[0].Segments[0] is ArcSegment),"shortcut group has no interior connector");
   Check(ApplyNativeMask()&&NativeIncludes(arc.Middle)&&NativeIncludes(wingCenters[14]),"native region keeps shared arc and last icon visible");
   Check(ReadLinks(WriteSlot(parent)).Count==15,"children survive the settings and backup path");
   var stamp=BackupCodec.Stamp(StateDoc());
   int n=0;foreach(var child in stamp.Element("slot").Elements("child"))n++;
   Check(n==15,"all 15 shortcuts are present in backup");
   SaveWingPreview(file,"-DynamicArc");
  }finally{RemoveWing();links.Clear();links.AddRange(old);Collapse();}
 }
}}
