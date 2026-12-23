using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace FrostLineLens {
sealed partial class LensWindow {
 Dictionary<int,int> CaptureWingOffsets(){
  var all=new Dictionary<int,int>();
  foreach(var pair in parkedWings)
   if(pair.Key<RevealedCount&&Links(page*8+pair.Key).Count>0)all[pair.Key]=(int)Math.Round(pair.Value.Strip.Target);
  if(activeWing>=0&&activeWing<RevealedCount&&wingStrip!=null&&Links(page*8+activeWing).Count>0)
   all[activeWing]=(int)Math.Round(wingStrip.Target);
  return all;
 }
 void RebuildWingRing(Dictionary<int,int> offsets,int selected,int animateRoot=-1,double maxFactor=1,double reserve=0){
  RemoveWing();wingRoomReserve=reserve;
  if(offsets.Count==0){if(launcherEdgeFactor!=1){launcherEdgeFactor=1;ApplyLayoutDimensions();}return;}
  if(!offsets.ContainsKey(selected))selected=offsets.Keys.OrderBy(i=>i).First();
  var layouts=PlanWingRing(offsets.Keys);
  var area=CascadeBounds();
  // Opening a ring is local: keep the root geometry fixed. If a shared
  // circle cannot fit, use separate sectors in the free space rather than
  // shortening any already visible parent rays.
  if((!testMode||edgeTestArea.HasValue)&&!area.IsEmpty&&!layouts.Values.All(a=>area.Contains(WingBounds(a)))){
   var occupied=new List<Tuple<Point,double>>{Tuple.Create(LayoutCenter,orbDiameter/2.0+4)};
   for(int i=0;i<RevealedCount;i++)occupied.Add(Tuple.Create(centers[i],items[i].Width/2+3));
   var local=new Dictionary<int,WingArc>();
   foreach(int root in offsets.Keys.OrderBy(i=>i==selected?1:0).ThenBy(i=>i)){
    var candidate=FitLocalShortcutArc(root,area,occupied);
    if(candidate==null)continue;
    local[root]=candidate;
    for(int n=0;n<candidate.Count;n++)occupied.Add(Tuple.Create(candidate.Icon(n),candidate.IconSize/2+3));
   }
   layouts=local;
  }
  var union=Rect.Empty;
  foreach(var arc in layouts.Values)union.Union(WingBounds(arc));
  for(int i=0;i<RevealedCount;i++){
   double half=items[i].Width/2+3;
   union.Union(new Rect(centers[i].X-half,centers[i].Y-half,2*half,2*half));
  }
  KeepOpenedBranchOnScreen(union);
  if((!testMode||edgeTestArea.HasValue)&&!area.IsEmpty&&!layouts.Values.All(a=>area.Contains(WingBounds(a)))){
   layouts=layouts.Where(x=>area.Contains(WingBounds(x.Value))).ToDictionary(x=>x.Key,x=>x.Value);
   if(layouts.Count==0){ShowHint(L10n.T("Мало места. Передвинь шар или уменьши размеры.","Not enough room. Move the orb or reduce the sizes."),centers[selected]);return;}
   if(!layouts.ContainsKey(selected))selected=layouts.Keys.First();
  }
  foreach(var pair in layouts.OrderBy(x=>x.Key==selected?1:0).ThenBy(x=>x.Key)){
   PaintWing(pair.Key,offsets[pair.Key],pair.Value,pair.Key==animateRoot);
   if(pair.Key!=selected)ParkActiveWing();
  }
  ProtectLineGroups();
 }
 WingArc FitLocalShortcutArc(int root,Rect area,List<Tuple<Point,double>> occupied){
  var anchor=centers[root];var axis=WingDirection(anchor);
  for(int count=Math.Min(WingPageSize,Links(page*8+root).Count);count>=1;count--)
   for(double size=WantedWingIconSize;;size=Math.Max(24,size-8)){
    foreach(double turn in new[]{0.0,20,-20,45,-45,75,-75,105,-105,145,-145,180}){
     var direction=Rotate(axis,turn);
     foreach(double half in new[]{Math.Min(87,Math.Max(12,18*(count-1))),Math.Min(87,Math.Max(12,30*(count-1)))}.Distinct()){
      double stem=Math.Max(3,7.5+(layoutSize[3]-14)*.45);
      double spacing=count<=1?0:(size+8)/(2*Math.Sin(half*Math.PI/(180*(count-1))));
      double minimum=Math.Max(spacing,items[root].Width/2+size/2+stem+8);
      foreach(double orbit in new[]{Math.Max(minimum,61+(count-1)*4+layoutSize[2]-GeometryDefaults[2]+stem),minimum,minimum+22}.Distinct()){
       double slotHalf=count==1?0:half;
       var candidate=new WingArc(anchor,direction,count,orbit,slotHalf,size,stem,Math.Max(7,slotHalf+5),Math.Max(7,slotHalf+5),-slotHalf,slotHalf);
       if(!area.Contains(WingBounds(candidate)))continue;
       if(Enumerable.Range(0,count).Any(n=>occupied.Any(q=>(q.Item1-candidate.Icon(n)).Length<q.Item2+size/2+3)))continue;
       if(Enumerable.Range(0,25).Any(n=>occupied.Any(q=>(q.Item1-candidate.RailAt(n/24.0)).Length<q.Item2+3)))continue;
       return candidate;
      }
     }
    }
    if(size<=24)break;
   }
  return null;
 }
 Dictionary<int,WingArc> PlanWingRing(IEnumerable<int> openRoots){
  var roots=openRoots.Distinct().OrderBy(i=>WingHeading(centers[i])).ToArray();
  var result=new Dictionary<int,WingArc>();
  if(roots.Length==0)return result;
  if(roots.Length==1){
   int i=roots[0];var singleArea=CascadeBounds();if(wingRoomReserve>0&&singleArea.Width>wingRoomReserve*2&&singleArea.Height>wingRoomReserve*2)singleArea.Inflate(-wingRoomReserve,-wingRoomReserve);result[i]=FitVisibleWingArc(centers[i],i,Math.Min(Links(page*8+i).Count,WingPageSize),singleArea);return result;
  }
  var headings=roots.Select(i=>WingHeading(centers[i])).ToArray();
  var left=new double[roots.Length];var right=new double[roots.Length];
  double size=WantedWingIconSize,stem=7.5+(layoutSize[3]-14)*.45;
  double preferred=0,clearance=0;
  for(int i=0;i<RevealedCount;i++)clearance=Math.Max(clearance,(centers[i]-LayoutCenter).Length+items[i].Width/2+12);
  for(int j=0;j<roots.Length;j++){
   int i=roots[j];
   left[j]=Math.Min(89,HeadingGap(headings[(j+roots.Length-1)%roots.Length],headings[j])/2);
   right[j]=Math.Min(89,HeadingGap(headings[j],headings[(j+1)%roots.Length])/2);
   var anchor=centers[i];
   var count=Math.Min(WingPageSize,Links(page*8+i).Count);
   var natural=CompactWing(WingLayout(anchor,WingDirection(anchor),count,WingHalfAngle(count),size,items[i].Width/2),i);
   preferred=Math.Max(preferred,(natural.Middle-LayoutCenter).Length);
  }
  var area=CascadeBounds();
  // Fit the whole circle when the user's large settings would otherwise push sectors off the monitor.
  if(!area.IsEmpty){
   double room=double.PositiveInfinity;
   for(int j=0;j<roots.Length;j++){
    var axis=WingDirection(centers[roots[j]]);
    for(int k=0;k<=16;k++)room=Math.Min(room,RayRoom(LayoutCenter,Rotate(axis,-left[j]+(left[j]+right[j])*k/16.0),size/2+6,area));
   }
   room-=wingRoomReserve+4;
   if(preferred+stem+size/2>room)stem=Math.Max(3,Math.Min(stem,room-clearance-size/2));
   if(preferred+stem+size/2>room&&size>24)size=Math.Max(24,Math.Min(size,2*(room-clearance-stem)));
   preferred=Math.Min(preferred,room-stem-size/2);
  }
  double radius=Math.Max(clearance,preferred);
  double orbit=radius+stem+size/2;
  double step=2*Math.Asin(Math.Min(.99,(size+8)/(2*orbit)))*180/Math.PI;
  for(int j=0;j<roots.Length;j++){
   int i=roots[j];double span=left[j]+right[j];
   int capacity=Math.Max(1,1+(int)Math.Floor(Math.Max(0,span-step)/step));
   int visible=Math.Min(Math.Min(WingPageSize,capacity),Links(page*8+i).Count);
   double iconHalf=(visible-1)*step/2;
   double from=-left[j]+step/2+iconHalf,to=right[j]-step/2-iconHalf;
   double middle=from<=to?Math.Max(from,Math.Min(0,to)):(right[j]-left[j])/2;
   double first=middle-iconHalf,last=middle+iconHalf;
   // A boundary shared with another open group stays exact. Free ends stop by their icons.
   double railLeft=left[j]<89?left[j]:Math.Min(left[j],Math.Max(5,-first+step/2));
   double railRight=right[j]<89?right[j]:Math.Min(right[j],Math.Max(5,last+step/2));
   result[i]=new WingArc(LayoutCenter,WingDirection(centers[i]),visible,orbit,89,size,stem,railLeft,railRight,first,last);
  }
  return result;
 }
 static double WingHeading(Point point){
  var ray=point-LayoutCenter;return Math.Atan2(ray.Y,ray.X)*180/Math.PI;
 }
 static double HeadingGap(double from,double to){return (to-from+360)%360;}
 void CloseRingGroup(int root){
  var offsets=CaptureWingOffsets();if(!offsets.Remove(root))return;
  RebuildWingRing(offsets,activeWing);
 }
 void ReflowVisibleRing(int preferredRoot){
  RebuildWingRing(CaptureWingOffsets(),preferredRoot);
 }
 void TestCommonRing(string file){
  var keep=parallelArcs;var count=targets.Count;var originals=new List<Branch[]>();
  try{
   Collapse();SetOpen(true);parallelArcs=true;
   while(targets.Count<8){targets.Add("notepad.exe");labels.Add("Other group");}
   RefreshPage();
   for(int root=0;root<8;root++){
    var itemsForRoot=Links(root);originals.Add(itemsForRoot.ToArray());itemsForRoot.Clear();
    for(int j=0;j<(root==0?2:24);j++)itemsForRoot.Add(new Branch("Ring "+root+" "+j,(j%2==0?"explorer.exe":"notepad.exe")));
   }
   ShowWing(3);ShowWing(0);
   var left=parkedWings[3].Strip.Arc;var upper=wingStrip.Arc;
   Check(left.Center==LayoutCenter&&upper.Center==LayoutCenter&&Math.Abs(left.Radius-upper.Radius)<.001&&
    (left.End-upper.Start).Length<.01,"upper and left arcs join on the same circle");
   SaveSettingsPreview(file,"-AlignedPair",new Rect(FrameX+W/2-280,FrameY+H/2-280,560,550));
   for(int root=0;root<8;root++)if(root!=0&&root!=3)ShowWing(root);
   var all=parkedWings.Select(x=>x.Value.Strip.Arc).Concat(new[]{wingStrip.Arc}).OrderBy(a=>WingHeading(a.Middle)).ToArray();
   Check(all.Length==8&&all.All(a=>a.Center==LayoutCenter&&Math.Abs(a.Radius-all[0].Radius)<.001),"all eight groups share center and radius");
   for(int i=0;i<all.Length;i++){
    var a=all[i];var b=all[(i+1)%all.Length];
    Check((a.End-b.Start).Length<.01,"adjacent sectors meet including the wraparound");
    Check((a.Icon(a.Count-1)-b.Icon(0)).Length>=a.IconSize+2,"icon hit targets do not overlap across sectors");
   }
   Check(ApplyNativeMask(),"all visible bands can be masked together");
   foreach(var root in CaptureWingOffsets().Keys){
    var strip=root==activeWing?wingStrip:parkedWings[root].Strip;if(strip.Max==0)continue;
    var axis=strip.Arc.Axis;var outer=strip.Arc.Center+axis*(WingBandOuter(strip.Arc)-4);
    Check(WingAt(outer)==root&&NativeIncludes(outer),"full-band wheel hit is routed to its own sector "+root);
   }
   var adjacent=parkedWings[0].Strip;
   int selected=activeWing;ScrollWingBy(selected,2);
   Check(wingStrip.Offset==2&&adjacent.Offset==0&&parkedWings.Count==7,"scrolling one sector does not move its neighbors");
   CloseRingGroup(2);Check(parkedWings.Count==6&&wingStrip.Offset==2,"closing a group leaves the others and retains scroll position");
   ShowWing(2);
   hint.Visibility=Visibility.Collapsed;
   SaveSettingsPreview(file,"-AlignedRing",new Rect(FrameX+W/2-280,FrameY+H/2-280,560,560));
   Check(parkedWings.Count==7&&RevealedCount==8,"all eight sectors remain available");
  }finally{
   RemoveWing();
   for(int i=0;i<originals.Count;i++){Links(i).Clear();Links(i).AddRange(originals[i]);}
   targets.RemoveRange(count,targets.Count-count);labels.RemoveRange(count,labels.Count-count);
   parallelArcs=keep;Collapse();RefreshPage();
  }
 }
}}
