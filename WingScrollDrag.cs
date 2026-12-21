using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace FrostLineLens {
sealed partial class LensWindow {
 int wingDragRoot=-1;
 Point lastWingDrag;
 sealed class WingDragRailTag { public Point Anchor;public double Radius; }
 bool IsWingDragRail(FrameworkElement el){return el.Tag is WingDragRailTag;}
 double WingBandOuter(WingArc arc){return arc.Orbit+arc.IconSize/2+Math.Max(9,arc.IconSize*.16);}
 void AddWingDragRail(int root,WingArc arc,System.Collections.Generic.List<FrameworkElement> visuals=null){
  var center=arc.Center;
  var first=arc.Start-center;first.Normalize();
  var last=arc.End-center;last.Normalize();
  double inside=Math.Max(1,arc.Radius-12),outside=WingBandOuter(arc);
  var geometry=new StreamGeometry{Transform=new TranslateTransform(FrameX,FrameY)};
  using(var pen=geometry.Open()){
   pen.BeginFigure(center+first*outside,true,true);
   pen.ArcTo(center+last*outside,new Size(outside,outside),0,false,SweepDirection.Clockwise,true,false);
   pen.LineTo(center+last*inside,true,false);
   pen.ArcTo(center+first*inside,new Size(inside,inside),0,false,SweepDirection.Counterclockwise,true,false);
  }
  geometry.Freeze();
  var hit=new Path{Data=geometry,Fill=ShortcutHitFill,Tag=new WingDragRailTag{Anchor=center,Radius=arc.Radius}};
  Place(hit,-FrameX,-FrameY,FullW,FullH);
  Canvas.SetZIndex(hit,-2);
  (visuals??wingVisuals).Add(hit);ArmWingDrag(hit,root);
 }
 bool WingStrokeContains(Path path,Point p,double width){
  if(path.Data==null)return false;
  var at=p-new Vector(Coord(Canvas.GetLeft(path)),Coord(Canvas.GetTop(path)));
  if(IsWingDragRail(path))return path.Data.FillContains(at);
  return path.Data.StrokeContains(new Pen(Brushes.Black,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},at);
 }
 bool InWingDragSurface(Point p){
  return ShownWingVisuals().Any(el=>el.Visibility==Visibility.Visible&&IsWingDragRail(el)&&WingStrokeContains((Path)el,p,0));
 }

 void ArmWingDrag(FrameworkElement el,int root){
  el.Cursor=Cursors.SizeAll;
  el.PreviewMouseLeftButtonDown+=(s,e)=>{
   var point=e.GetPosition(canvas);
   int hit=WingAt(point),target=hit<0?root:hit;
   if(!CanDragWing(target))return;
   if(!testMode&&!canvas.CaptureMouse())return;
   StartWingDrag(target,point);e.Handled=true;
  };
 }
 void InstallWingDrag(){
  PreviewMouseMove+=(s,e)=>{
   if(wingDragRoot<0)return;
   if(e.LeftButton!=MouseButtonState.Pressed){EndWingDrag();return;}
   AdvanceWingDrag(e.GetPosition(canvas));e.Handled=true;
  };
  PreviewMouseLeftButtonUp+=(s,e)=>{if(wingDragRoot>=0){EndWingDrag();e.Handled=true;}};
  canvas.LostMouseCapture+=(s,e)=>{if(e.OriginalSource==canvas)EndWingDrag();};
 }
 bool CanDragWing(int root){
  return !settingMode&&!exiting&&open&&!menuOpen&&!CommandsOpen&&draggingItem==null&&
   (root==ThirdWingId?thirdStrip!=null&&thirdStrip.Max>0:root>=0&&root<RevealedCount&&(activeWing==root||parkedWings.ContainsKey(root))&&(root==activeWing?wingStrip:parkedWings[root].Strip).Max>0);
 }
 void StartWingDrag(int root,Point point){
  if(root==ThirdWingId){
   if(thirdStrip==null)return;StopThirdScroll();thirdStrip.Target=thirdStrip.Offset;
  }else{
   if(!MakeWingCurrent(root))return;
   if(root==thirdRoot)CloseThirdWing();
   StopWingScroll();wingStrip.Target=wingStrip.Offset;
  }
  wingDragRoot=root;lastWingDrag=point;
  outsideSince=-1;closeTimer.Stop();hint.Visibility=Visibility.Collapsed;
 }
 void EndWingDrag(){
  if(wingDragRoot<0)return;
  int root=wingDragRoot;wingDragRoot=-1;
  if(root==ThirdWingId&&thirdStrip!=null&&!thirdScrollClock.IsRunning)SetThirdScrollTarget(Math.Round(thirdStrip.Offset,MidpointRounding.AwayFromZero));
  if(root==activeWing&&wingStrip!=null&&!wingScrolling)SetWingScrollTarget(Math.Round(wingStrip.Offset,MidpointRounding.AwayFromZero));
  if(Mouse.Captured==canvas)canvas.ReleaseMouseCapture();
  outsideSince=-1;Schedule();
 }
 void AdvanceWingDrag(Point point){
  int root=wingDragRoot;
  var strip=root==ThirdWingId?thirdStrip:root==activeWing?wingStrip:null;
  if(!CanDragWing(root)||strip==null){EndWingDrag();return;}
  var a=lastWingDrag-strip.Anchor;var b=point-strip.Anchor;
  lastWingDrag=point;
  if(a.Length<25||b.Length<25)return;
  double angle=Math.Atan2(Vector.CrossProduct(a,b),Vector.Multiply(a,b));
  if(Math.Abs(angle)>=Math.PI/2||Math.Abs(angle)<.00001)return;
  var next=BoundOffset(strip.Offset-angle/strip.Arc.SlotRadians,strip.Max);
  if(root==ThirdWingId){StopThirdScroll();strip.Target=next;DrawThirdWing(next);}
  else{StopWingScroll();strip.Target=next;RenderWingStrip(next);}
 }
 void TestWingGrab(){
  var band=(Path)wingVisuals.First(v=>IsWingDragRail(v));
  var arc=wingStrip.Arc;var anchor=arc.Center;var onRail=arc.RailAt(.25);
  var midway=onRail-anchor;midway.Normalize();
  var between=(arc.Ray(7)+arc.Ray(8));between.Normalize();
  var gutter=anchor+between*arc.Orbit;
  var outsideIcon=anchor+between*(arc.Orbit+arc.IconSize/2+4);
  var outsideBand=anchor+between*(WingBandOuter(arc)+11);
  Check(WingStrokeContains(band,onRail,0)&&InWingDragSurface(onRail)&&ApplyNativeMask()&&NativeIncludes(onRail),"visible rail and shaped scroll region agree in WPF and Win32");
  Check(InWingDragSurface(gutter)&&NativeIncludes(gutter)&&WingAt(gutter)==activeWing&&
        InWingDragSurface(outsideIcon)&&NativeIncludes(outsideIcon)&&WingAt(outsideIcon)==activeWing,"wheel works between icons and beyond their outer edge");
  Check(!InWingDragSurface(outsideBand)&&!NativeIncludes(outsideBand),"scroll band stays bounded outside the icon row");

  var mid=wingStrip.Cells[(int)Math.Round(wingStrip.Offset)+8].Button;
  frame.Measure(new Size(FullW,FullH));frame.Arrange(new Rect(0,0,FullW,FullH));frame.UpdateLayout();
  var center=new Point(Canvas.GetLeft(mid)+mid.Width/2,Canvas.GetTop(mid)+mid.Height/2);
  var hit=VisualTreeHelper.HitTest(canvas,center);var node=hit==null?null:hit.VisualHit;
  while(node!=null&&node!=mid)node=VisualTreeHelper.GetParent(node);
  Check(node==mid,"the shortcut wins hit testing over the wide transparent rail");
  double former=wingStrip.Offset;
  StartWingDrag(0,onRail);
  var shifted=anchor+Rotate(onRail-anchor,-wingStrip.Arc.SlotRadians*180/Math.PI*.6);
  AdvanceWingDrag(shifted);
  Check(Math.Abs(wingStrip.Offset-former-.6)<.01&&wingDragRoot==0,"held rail moves the strip by a fraction of a shortcut");
  RouteWingWheel(shifted,-120);
  Check(wingStrip.Offset==former+2&&wingDragRoot==0,"wheel while held moves the same arc once");
  EndWingDrag();
  Check(wingStrip.Offset==former+2&&wingDragRoot==-1,"releasing after a wheel step does not move again");
 }
}}
