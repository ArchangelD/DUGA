using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace FrostLineLens {
sealed partial class LensWindow {
 const int WingPageSize=16;
 sealed class WingCell {
  public Button Button;
  public Path Stem;
  public Ellipse Tip;
  public PathFigure Figure;
  public LineSegment Segment;
  public double Ink;
  public bool Opening;
  public FrameworkElement[] Parts {get{return new FrameworkElement[]{Stem,Tip,Button};}}
 }
 sealed class WingStrip {
  public WingArc Arc;
  public BranchStroke[] Rails;
  public Point Anchor;
  public List<Branch> Links;
  public readonly Dictionary<int,WingCell> Cells=new Dictionary<int,WingCell>();
  public double Offset,Target,From;
  public int Max {get{return Math.Max(0,Links.Count-Arc.Count);}}
 }
 WingStrip wingStrip;
 readonly Stopwatch wingScrollClock=new Stopwatch();
 bool wingScrolling;
 int wingWheelRoot=-1,wingWheelRemainder;
 static double BoundOffset(double value,int max){return Math.Max(0,Math.Min(value,max));}
 int WingOffsetForChild(int slot,int child){
  int capacity=WingPageSize;
  if(parallelArcs&&slot/8==page){
   int root=slot%8;ParkedWing parked;
   if(activeWing==root&&wingStrip!=null)capacity=wingStrip.Arc.Count;
   else if(parkedWings.TryGetValue(root,out parked))capacity=parked.Strip.Arc.Count;
   else if(activeWing>=0&&Links(slot).Count>0){var existing=CaptureWingOffsets();existing[root]=0;capacity=PlanWingRing(existing.Keys)[root].Count;}
  }
  return Math.Max(0,Math.Min(child-capacity/2,Links(slot).Count-capacity));
 }
 void PutWingCell(WingCell cell, WingStrip strip,double local,bool animateOpening,List<Point> shownCenters){
  var at=strip.Arc.Icon(local);var ray=strip.Arc.Ray(local);
  var start=strip.Anchor+ray*strip.Arc.Radius;var end=at-ray*(strip.Arc.IconSize/2+1);
  cell.Figure.StartPoint=start;cell.Segment.Point=end;
  Canvas.SetLeft(cell.Button,at.X-strip.Arc.IconSize/2);Canvas.SetTop(cell.Button,at.Y-strip.Arc.IconSize/2);
  Canvas.SetLeft(cell.Tip,end.X-1.6);Canvas.SetTop(cell.Tip,end.Y-1.6);
  double alpha=Clamp(1-Math.Max(-local,local-(strip.Arc.Count-1))/.74);
  if(!animateOpening){
   if(cell.Opening){cell.Button.BeginAnimation(OpacityProperty,null);cell.Tip.BeginAnimation(OpacityProperty,null);cell.Stem.BeginAnimation(OpacityProperty,null);cell.Stem.BeginAnimation(Path.StrokeDashOffsetProperty,null);cell.Opening=false;}
   cell.Stem.StrokeDashOffset=0;
   cell.Button.Opacity=cell.Tip.Opacity=alpha;cell.Stem.Opacity=cell.Ink*alpha;
  }
  cell.Button.IsHitTestVisible=alpha>.74;cell.Button.IsTabStop=alpha>.74;
  if(alpha>.74)shownCenters.Add(at);
 }
 WingCell CreateWingCell(WingStrip strip,int index,double local,bool animate,int parent,List<FrameworkElement> visuals,Branch group){
  var link=strip.Links[index];var size=strip.Arc.IconSize;var at=strip.Arc.Icon(local);
  var ray=strip.Arc.Ray(local);var start=strip.Anchor+ray*strip.Arc.Radius;var end=at-ray*(size/2+1);
  double ink=BrightWhiteActive?1:.64;
  var stroke=WingStroke(start,new LineSegment(end,true),ink);
  // This geometry is edited in place as the shortcut follows the rail.
  var figure=new PathFigure{StartPoint=start};var segment=new LineSegment(end,true);figure.Segments.Add(segment);
  stroke.Path.Data=new PathGeometry(new[]{figure}){Transform=new TranslateTransform(FrameX,FrameY)};
  var tip=new Ellipse{Fill=branchTipTone,IsHitTestVisible=false};
  Place(tip,end.X-1.6,end.Y-1.6,3.2,3.2);
  var button=RoundButton(size,false,paths[(parent+index)%paths.Length]);button.Tag=link.Target;SetArt(button,link.Target,link.Icon,link);
  var content=(Grid)button.Content;var image=(Image)content.Children[2];var glyph=(Path)content.Children[1];
  image.Width=image.Height=22*size/WingDefaultIconSize;glyph.Width=glyph.Height=16*size/WingDefaultIconSize;
  Place(button,at.X-size/2,at.Y-size/2,size,size);Canvas.SetZIndex(button,group==null?4:5);
  button.ToolTip=link.Name;System.Windows.Automation.AutomationProperties.SetName(button,link.Name);
  int slot=page*8+parent;
  button.MouseEnter+=(s,e)=>{outsideSince=-1;hint.Visibility=Visibility.Collapsed;};
  button.MouseLeave+=(s,e)=>Schedule();
  button.Click+=(s,e)=>{
   if(group==null&&link.Children.Count>0){
    if(thirdRoot==parent&&thirdParent==link){CloseThirdWing();if(launcherEdgeFactor!=1||wingRoomReserve>0)RebuildWingRing(CaptureWingOffsets(),parent);}else ShowThirdWing(parent,link);
   }else RunShortcut(link.Target,link.Name);
  };
  if(group==null){
   button.ContextMenu=WingMenu(parent,link);HookShortcutDrag(button,()=>new MoveRef(slot,Links(slot).Contains(link)?Links(slot).IndexOf(link):-2));
  }else{
   button.ContextMenu=ThirdWingMenu(parent,group,link);
   HookShortcutDrag(button,()=>new MoveRef(slot,Links(slot).Contains(group)?Links(slot).IndexOf(group):-2,group.Children.Contains(link)?group.Children.IndexOf(link):-2));
  }
  var cell=new WingCell{Button=button,Stem=stroke.Path,Tip=tip,Figure=figure,Segment=segment,Ink=ink,Opening=animate};
  visuals.AddRange(cell.Parts);
  if(animate){double lag=108+Math.Abs(local-(strip.Arc.Count-1)*.5)*7;AnimateWingRail(stroke,lag,50);FadeWingIcon(tip,lag+38);FadeWingIcon(button,lag+52);}
  return cell;
 }
 void RenderWingStrip(double offset,bool opening=false){
  DrawWingStrip(wingStrip,offset,opening,activeWing,wingVisuals,wingCenters,null);
 }
 void DrawWingStrip(WingStrip strip,double offset,bool opening,int parent,List<FrameworkElement> visuals,List<Point> shownCenters,Branch group){
  if(strip==null)return;
  if(!opening)FinishWingOpening(strip);
  strip.Offset=BoundOffset(offset,strip.Max);
  int first=Math.Max(0,(int)Math.Ceiling(strip.Offset-.73));
  int last=Math.Min(strip.Links.Count-1,(int)Math.Floor(strip.Offset+strip.Arc.Count-1+.73));
  foreach(var index in strip.Cells.Keys.Where(n=>n<first||n>last).ToArray()){
   foreach(var visual in strip.Cells[index].Parts){canvas.Children.Remove(visual);visuals.Remove(visual);}
   strip.Cells.Remove(index);
  }
  shownCenters.Clear();
  for(int index=first;index<=last;index++){
   double local=index-strip.Offset;WingCell cell;
   if(!strip.Cells.TryGetValue(index,out cell)){cell=CreateWingCell(strip,index,local,opening,parent,visuals,group);strip.Cells.Add(index,cell);}
   PutWingCell(cell,strip,local,opening,shownCenters);
  }
  QueueMask();
 }
 void StopWingScroll(bool settle=false){
  if(wingScrolling){CompositionTarget.Rendering-=OnWingScrollFrame;wingScrollClock.Stop();wingScrolling=false;}
  if(settle&&wingStrip!=null&&Math.Abs(wingStrip.Offset-wingStrip.Target)>.001)RenderWingStrip(wingStrip.Target);
 }
 void OnWingScrollFrame(object sender,EventArgs e){
  if(wingStrip==null){StopWingScroll();return;}
  double t=Clamp(wingScrollClock.Elapsed.TotalMilliseconds/195);
  RenderWingStrip(wingStrip.From+(wingStrip.Target-wingStrip.From)*Ease(t));
  if(t>=1){StopWingScroll();ProtectLineGroups();}
 }
 bool MakeWingCurrent(int root){
  if(root==activeWing)return wingStrip!=null;
  if(!parkedWings.ContainsKey(root))return false;
  ParkActiveWing();return RestoreParkedWing(root);
 }
 bool ScrollWingBy(int root,int delta){
  if(root==ThirdWingId)return ScrollThirdBy(delta);
  if(delta==0||!MakeWingCurrent(root))return false;
  var strip=wingStrip;
  double next=BoundOffset(Math.Round(strip.Target)+delta,strip.Max);
  if(Math.Abs(next-strip.Target)<.001)return false;
  SetWingScrollTarget(next);return true;
 }
 void SetWingScrollTarget(double target){
  if(wingStrip==null)return;
  if(activeWing==thirdRoot&&Math.Abs(target-wingStrip.Offset)>.001)CloseThirdWing();
  StopWingScroll();hint.Visibility=Visibility.Collapsed;
  wingStrip.Target=BoundOffset(target,wingStrip.Max);
  if(testMode||!SystemParameters.ClientAreaAnimation||Math.Abs(wingStrip.Target-wingStrip.Offset)<.001){RenderWingStrip(wingStrip.Target);ProtectLineGroups();return;}
  wingStrip.From=wingStrip.Offset;wingScrollClock.Restart();wingScrolling=true;
  CompositionTarget.Rendering+=OnWingScrollFrame;
 }
 int WingAt(Point p){
  int hovered=-1;var nearest=double.PositiveInfinity;
  Action<int,IEnumerable<FrameworkElement>,WingStrip> check=(id,visuals,strip)=>{
   double d=double.PositiveInfinity;
   foreach(var el in visuals){
    if(el.Visibility!=Visibility.Visible)continue;
    var path=el as Path;
    if(path!=null){
     var rail=path.Tag as WingDragRailTag;
     if(WingStrokeContains(path,p,8)&&(strip==null||!strip.Arc.Shared||strip.Arc.Covers(p))){
      double distance=rail==null?4:1+Math.Abs((p-rail.Anchor).Length-rail.Radius)/8;
      d=Math.Min(d,distance);
     }
     continue;
    }
    if(!el.IsHitTestVisible)continue;
    double x=Coord(Canvas.GetLeft(el)),y=Coord(Canvas.GetTop(el)),width=el.Width,height=el.Height;
    if(double.IsNaN(width)||double.IsNaN(height)||width<=0||height<=0)continue;
    if(new Rect(x-3,y-3,width+6,height+6).Contains(p))
     d=Math.Min(d,(new Point(x+width/2,y+height/2)-p).Length/Math.Max(width,height));
   }
   if(d<nearest){nearest=d;hovered=id;}
  };
  if(thirdStrip!=null)check(ThirdWingId,thirdVisuals,thirdStrip);
  if(activeWing>=0)check(activeWing,wingVisuals,wingStrip);
  foreach(var pair in parkedWings)check(pair.Key,pair.Value.Visuals,pair.Value.Strip);
  if(hovered>=0)return hovered;
  if(activeWing>=0&&(p-centers[activeWing]).Length<=items[activeWing].Width/2+2)return activeWing;
  foreach(var pair in parkedWings)if((p-centers[pair.Key]).Length<=items[pair.Key].Width/2+2)return pair.Key;
  return -1;
 }
 void OnLauncherWheel(object sender,MouseWheelEventArgs e){
  if(settingMode||!open||CommandsOpen||menuOpen||draggingItem!=null||e.Delta==0)return;
  e.Handled=RouteWingWheel(e.GetPosition(canvas),e.Delta);
 }
 bool RouteWingWheel(Point point,int rawDelta){
  int root=wingDragRoot>=0?wingDragRoot:WingAt(point);
  if(root>=0){
   if(wingWheelRoot!=root){wingWheelRoot=root;wingWheelRemainder=0;}
   wingWheelRemainder-=rawDelta;
   int notches=wingWheelRemainder/120;wingWheelRemainder%=120;
   if(wingDragRoot>=0)lastWingDrag=point;
   if(notches!=0)ScrollWingBy(root,notches);
   return true;
  }
  wingWheelRoot=-1;wingWheelRemainder=0;
  if(Pages<2)return false;
  ChangePage(rawDelta<0?1:-1);return true;
 }
 void RefreshWingOffset(int root,int offset){
  if(activeWing==root)RemoveActiveWing();else RemoveParkedWing(root);
  ShowWing(root,offset);
 }
 void TestPagedWings(string file){
  var first=Links(0);var second=Links(1);var a=first.ToArray();var b=second.ToArray();var prior=parallelArcs;
  try{
   Collapse();SetOpen(true);first.Clear();second.Clear();
   var samples=new[]{"notepad.exe","explorer.exe","ms-settings:"};
   for(int i=0;i<35;i++)first.Add(new Branch("Scroll fixture "+(i+1),samples[i%samples.Length]));
   second.Add(new Branch("Neighbor fixture","explorer.exe"));parallelArcs=true;
   ShowWing(0);Check(wingCenters.Count==16&&wingStrip.Offset==0&&WingAt(wingCenters[5])==0,"first sixteen remain accessible");
   Check(!wingVisuals.OfType<StackPanel>().Any(),"no page numbers or arrow controls on the arc");
   Check(wingStrip.Cells[6].Stem.Data.Transform.Value.OffsetX==FrameX,"moving stems share the rail coordinate system");
   var resident=wingStrip.Cells[6].Button;var before=Canvas.GetTop(resident);
   RenderWingStrip(.5);
   Check(ReferenceEquals(resident,wingStrip.Cells[6].Button)&&Math.Abs(Canvas.GetTop(resident)-before)>.1&&wingStrip.Cells[16].Button.Opacity>0&&wingStrip.Cells[0].Button.Opacity<1,"same button travels on the curve, only edge icons fade");
   SetWingScrollTarget(0);
   var p=wingCenters[5];RouteWingWheel(p,-60);Check(wingStrip.Offset==0,"partial wheel input accumulates");
   RouteWingWheel(p,-60);Check(wingStrip.Offset==1&&(string)wingStrip.Cells[1].Button.ToolTip=="Scroll fixture 2"&&ReferenceEquals(resident,wingStrip.Cells[6].Button),"one wheel notch advances one icon");
   RouteWingWheel(wingCenters[5],-360);Check(wingStrip.Offset==4,"a larger wheel delta advances multiple icons");
   TestWingGrab();
   ShowWing(1);
   var neighbor=wingVisuals[0];
   ScrollWingBy(0,99);
   Check(activeWing==0&&wingStrip.Offset==wingStrip.Max&&wingCenters.Count==wingStrip.Arc.Count&&parkedWings[1].Visuals.Contains(neighbor),"right edge clamps with a full sector and neighbor untouched");
   Check(FindShortcutResults("Scroll fixture 34").Single().Child==33,"search stores absolute child index");
   FindShortcutResults("Scroll fixture 23").ForEach(r=>ActivateShortcutResult(r,true));
   Check(activeWing==0&&wingStrip.Cells.ContainsKey(22),"search reveals a shortcut within the continuous strip");
   Check(ReadLinks(WriteSlot(0)).Count==35&&BackupCodec.Stamp(StateDoc()).Element("slot").Elements("child").Count()==35,"large group survives profile and backup");
   hint.Visibility=Visibility.Collapsed;SaveSettingsPreview(file,"-QuickScroll",new Rect(FrameX+W/2-270,FrameY+H/2-370,540,545));
  }finally{RemoveWing();first.Clear();first.AddRange(a);second.Clear();second.AddRange(b);parallelArcs=prior;Collapse();}
 }
}}
