using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace FrostLineLens {
sealed partial class LensWindow {
 const int ThirdWingId=8;
 int thirdRoot=-1;
 Branch thirdParent;
 WingStrip thirdStrip;
 Point thirdAnchor;
 readonly List<FrameworkElement> thirdVisuals=new List<FrameworkElement>();
 readonly List<Point> thirdCenters=new List<Point>();
 readonly Stopwatch thirdScrollClock=new Stopwatch();

 List<Branch> DropChildren(MoveRef target){
  if(!IsValidMove(target)||target.Grandchild!=-1)return null;
  var links=Links(target.Root);
  return target.Child<0?links:links[target.Child].Children;
 }
 string DropParentTarget(MoveRef t){return t.Child<0?targets[t.Root]:Links(t.Root)[t.Child].Target;}
 WingStrip SecondStrip(int root){
  ParkedWing parked;
  return root==activeWing?wingStrip:parkedWings.TryGetValue(root,out parked)?parked.Strip:null;
 }
 Rect OpenRingsBounds(){
  var total=wingStrip==null?Rect.Empty:WingBounds(wingStrip.Arc);
  foreach(var other in parkedWings.Values)total.Union(WingBounds(other.Strip.Arc));
  for(int i=0;i<RevealedCount;i++)total.Union(BranchNodeBounds(centers[i],WingDirection(centers[i]),items[i].Width/2+3,false));
  return total;
 }
 WingArc PlanThirdWing(int root,Branch parent,int wanted){
  var strip=SecondStrip(root);
  if(strip==null||wanted<=0)return null;
  int i=strip.Links.IndexOf(parent);WingCell cell;
  if(!strip.Cells.TryGetValue(i,out cell)||!cell.Button.IsHitTestVisible)return null;
  var outer=strip.Arc;var axis=outer.Ray(i-strip.Offset);
  var total=OpenRingsBounds();var area=CascadeBounds();
  double naturalRadius=WingBandOuter(outer)+Math.Max(3,12+GapAdjustment),desiredStem=7.5+(layoutSize[3]-14)*.45;
  double w=Math.Min(FullW,area.IsEmpty?FullW:area.Width),h=Math.Min(FullH,area.IsEmpty?FullH:area.Height);
  var occupied=new List<Tuple<Point,double>>{Tuple.Create(LayoutCenter,orbDiameter/2.0+4)};
  for(int n=0;n<RevealedCount;n++)occupied.Add(Tuple.Create(centers[n],items[n].Width/2+3));
  foreach(var old in parkedWings.Values.Select(v=>v.Strip).Concat(new[]{wingStrip}).Where(v=>v!=null))
   for(int n=0;n<old.Arc.Count;n++)occupied.Add(Tuple.Create(old.Arc.Icon(n),old.Arc.IconSize/2+3));
  Func<WingArc,bool> fits=candidate=>{
   var bounds=WingBounds(candidate);bounds.Union(total);
   if((!area.IsEmpty&&!area.Contains(WingBounds(candidate)))||bounds.Width>w||bounds.Height>h||
      bounds.Left< -FrameX||bounds.Top< -FrameY||bounds.Right>W+FrameX||bounds.Bottom>H+FrameY)return false;
   for(int n=0;n<candidate.Count;n++){
    var at=candidate.Icon(n);if(occupied.Any(q=>(q.Item1-at).Length<q.Item2+candidate.IconSize/2+3))return false;
   }
   for(int n=0;n<=24;n++){
    var at=candidate.RailAt(n/24.0);if(occupied.Any(q=>(q.Item1-at).Length<q.Item2+3))return false;
   }
   return true;
  };
  // First keep the concentric parent ring. If that ray reaches the edge, try
  // a local sector around the clicked shortcut before reducing visible capacity.
  var anchor=outer.Icon(i-strip.Offset);
  foreach(bool concentric in new[]{true,false})
   for(int count=Math.Min(WingPageSize,wanted);count>=1;count--)
    for(double size=outer.IconSize;;size=Math.Max(Math.Min(24,outer.IconSize),size-8)){
     foreach(double turn in (concentric?new[]{0.0}:new[]{0.0,20,-20,45,-45,75,-75,105,-105,145,-145,180})){
      var direction=Rotate(axis,turn);
      foreach(double stem in new[]{Math.Max(3,desiredStem),Math.Max(3,desiredStem*.5),3.0}.Distinct())
       foreach(double radius in (concentric?new[]{naturalRadius,outer.Orbit+outer.IconSize/2+6}:new[]{Math.Max(outer.IconSize/2+10,naturalRadius-outer.Orbit),Math.Max(outer.IconSize/2+10,(size+8)*count/2.1),outer.IconSize/2+10}).Distinct()){
        double orbit=radius+size/2+stem;
        double step=2*Math.Asin(Math.Min(.99,(size+8)/(2*orbit)))*180/Math.PI;
        double half=(count-1)*step/2;if(half>68)continue;
        double rail=Math.Max(7,half+step*.55);
        var candidate=new WingArc(concentric?outer.Center:anchor,direction,count,orbit,half,size,stem,rail,rail,-half,half);
        if(fits(candidate))return candidate;
       }
     }
     if(size<=24)break;
    }
  return null;
 }
 void ShowThirdWing(int root,Branch parent,int child=-1){
  IdleState(true);
  if(!open||settingMode||parent==null)return;
  var strip=SecondStrip(root);
  int index=strip==null?-1:strip.Links.IndexOf(parent);
  if(index<0)return;
  var arc=PlanThirdWing(root,parent,parent.Children.Count);
  var area=CascadeBounds();
  if(arc==null&&parent.Children.Count>0){ShowHint(L10n.T("Нет места для третьего кольца. Уменьшите размеры.","Not enough room for the third ring. Reduce the sizes."),centers[root]);return;}
  var bounds=OpenRingsBounds();
  bool refresh=thirdRoot==root&&thirdParent==parent;
  int previous=refresh&&thirdStrip!=null?(int)Math.Round(thirdStrip.Target):0;
  CloseThirdWing();
  if(arc==null)return;
  thirdRoot=root;thirdParent=parent;thirdAnchor=strip.Arc.Icon(index-strip.Offset);
  thirdStrip=new WingStrip{Links=parent.Children,Arc=arc,Anchor=arc.Center};
  thirdStrip.Target=BoundOffset(child<0?previous:child-arc.Count/2,thirdStrip.Max);
  bounds.Union(WingBounds(arc));KeepOpenedBranchOnScreen(bounds);
  bool custom=!refresh&&UseCustomWingMotion;
  thirdStrip.Rails=WingRails(arc,BrightWhiteActive?1:.64).ToArray();
  foreach(var rail in thirdStrip.Rails){
   thirdVisuals.Add(rail.Path);if(!refresh&&!custom)AnimateWingRail(rail,0,180);
  }
  if(thirdStrip.Max>0)AddWingDragRail(ThirdWingId,arc,thirdVisuals);
  DrawThirdWing(thirdStrip.Target,!refresh&&!custom);
  if(custom)StartWingOpening(thirdStrip,thirdAnchor);
  ProtectLineGroups();outsideSince=-1;
 }
 void CloseThirdWing(){
  if(thirdStrip==null)return;
  StopThirdScroll();FinishWingOpening(thirdStrip);
  thirdStrip=null;thirdRoot=-1;thirdParent=null;
  if(wingDragRoot==ThirdWingId)EndWingDrag();
  if(wingWheelRoot==ThirdWingId){wingWheelRoot=-1;wingWheelRemainder=0;}
  foreach(var el in thirdVisuals)canvas.Children.Remove(el);
  thirdVisuals.Clear();thirdCenters.Clear();QueueMask();
 }
 void DrawThirdWing(double offset,bool opening=false){
  DrawWingStrip(thirdStrip,offset,opening,thirdRoot,thirdVisuals,thirdCenters,thirdParent);
 }
 bool InThirdWingRoute(Point p){
  return thirdStrip!=null&&thirdCenters.Any(end=>(end-p).Length<=thirdStrip.Arc.IconSize/2+4||OnWingRoute(p,thirdAnchor,end));
 }
 bool ScrollThirdBy(int delta){
  if(thirdStrip==null||delta==0)return false;
  double target=BoundOffset(Math.Round(thirdStrip.Target)+delta,thirdStrip.Max);
  if(Math.Abs(target-thirdStrip.Target)<.001)return false;
  SetThirdScrollTarget(target);return true;
 }
 void SetThirdScrollTarget(double target){
  if(thirdStrip==null)return;
  StopThirdScroll();
  thirdStrip.Target=BoundOffset(target,thirdStrip.Max);
  if(testMode||!SystemParameters.ClientAreaAnimation||Math.Abs(thirdStrip.Target-thirdStrip.Offset)<.001){
   DrawThirdWing(thirdStrip.Target);return;
  }
  thirdStrip.From=thirdStrip.Offset;thirdScrollClock.Restart();
  CompositionTarget.Rendering+=OnThirdScroll;
 }
 void OnThirdScroll(object sender,EventArgs e){
  if(thirdStrip==null){StopThirdScroll();return;}
  double t=Clamp(thirdScrollClock.Elapsed.TotalMilliseconds/195);
  DrawThirdWing(thirdStrip.From+(thirdStrip.Target-thirdStrip.From)*Ease(t));
  if(t>=1)StopThirdScroll();
 }
 void StopThirdScroll(){
  if(!thirdScrollClock.IsRunning)return;
  CompositionTarget.Rendering-=OnThirdScroll;thirdScrollClock.Reset();
 }
 void PickThirdTarget(int root,Branch parent,bool folder){
  int slot=page*8+root;int index=Links(slot).IndexOf(parent);
  if(index<0||parent.Children.Count>=WingLimit)return;
  bool prior=menuOpen;menuOpen=true;string path;
  try{path=PickTarget(folder);}finally{menuOpen=prior;}
  if(path!=null)AddDroppedShortcuts(new[]{path},new MoveRef(slot,index));
 }
 ContextMenu ThirdWingMenu(int root,Branch parent,Branch leaf){
  var menu=new ContextMenu();HookPopupDismiss(menu);
  var replace=new MenuItem{Header=L10n.T("Заменить ярлык","Replace shortcut")};
  foreach(bool folder in new[]{false,true}){
   var item=new MenuItem{Header=folder?L10n.T("На папку…","With a folder…"):L10n.T("На файл или программу…","With a file or app…")};
   item.Click+=(s,e)=>{
    if(!parent.Children.Contains(leaf))return;
    if(ReplaceShortcut(page*8+root,leaf,PickTarget(folder))){SaveSettings();ShowThirdWing(root,parent,parent.Children.IndexOf(leaf));}
   };replace.Items.Add(item);
  }
  menu.Items.Add(replace);
  var customize=new MenuItem{Header=L10n.T("Изменить значок…","Change icon…")};customize.Click+=(s,e)=>{if(parent.Children.Contains(leaf))EditShortcutIcon(page*8+root,leaf);};menu.Items.Add(customize);
  menu.Items.Add(AddToArcMenu(parent.Children.Count<WingLimit,folder=>PickThirdTarget(root,parent,folder)));
  var favorite=new MenuItem{Header=FavoriteAction(leaf.Target)};favorite.Click+=(s,e)=>ToggleFavorite(leaf.Target);menu.Items.Add(favorite);
  var remove=new MenuItem{Header=L10n.T("Убрать ярлык","Remove shortcut")};
  remove.Click+=(s,e)=>{
   var index=parent.Children.IndexOf(leaf);if(index<0)return;
   RememberShortcutEdit();parent.Children.RemoveAt(index);SaveSettings();ShowThirdWing(root,parent,Math.Min(index,parent.Children.Count-1));
  };menu.Items.Add(remove);
  menu.Opened+=(s,e)=>{menuOpen=true;favorite.Header=FavoriteAction(leaf.Target);};
  menu.Closed+=(s,e)=>{menuOpen=false;outsideSince=-1;Schedule();};
  return menu;
 }
 void TestThirdWing(string file){
  var left=Links(0);var right=Links(1);var a=left.ToArray();var b=right.ToArray();var prior=parallelArcs;
  var temp=System.IO.Path.ChangeExtension(file,"third-fixture.jpg");
  try{
   File.WriteAllBytes(temp,new byte[]{255,216,255,217});
   Collapse();SetOpen(true);left.Clear();right.Clear();parallelArcs=true;
   var folder=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
   var parent=new Branch("Trip photos",folder);
   left.Add(parent);right.Add(new Branch("Unchanged neighbor","explorer.exe"));
   ShowWing(0);ShowWing(1);
   var parked=SecondStrip(0);
   var button=parked.Cells[0].Button;
   var data=new DataObject(DataFormats.FileDrop,new[]{temp});
   Check(DropFixture(button,DragDrop.PreviewDragOverEvent,data,DragDropEffects.Copy).Effects==DragDropEffects.Copy&&parent.Children.Count==0&&wingDropPreview.Count==2,"second-ring icon accepts a copy and previews third arc");
   Check(button.Visibility==Visibility.Visible&&SecondStrip(1)!=null,"drop preview leaves second-ring groups visible");
   Check(DropFixture(button,DragDrop.PreviewDropEvent,data,DragDropEffects.Copy|DragDropEffects.Move).Effects==DragDropEffects.Copy&&File.Exists(temp)&&parent.Children.Count==1&&thirdParent==parent&&thirdStrip.Cells.Count==1&&wingDropPreview.Count==0,"drop opens third ring without moving source photo");
   Check(ReadLinks(WriteSlot(0))[0].Children[0].Target==temp,"third shortcut reloads under same parent");
   Check(DropFixture(thirdStrip.Cells[0].Button,DragDrop.PreviewDropEvent,new DataObject(DataFormats.FileDrop,new[]{folder}),DragDropEffects.Copy).Effects==DragDropEffects.None,"third ring rejects a fourth level");
   button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(thirdStrip==null&&SecondStrip(0)==parked&&SecondStrip(1)!=null,"repeated click closes only third ring");
   Check(DropFixture(button,DragDrop.PreviewDropEvent,new DataObject(DataFormats.FileDrop,new[]{Environment.SystemDirectory}),DragDropEffects.Copy).Effects==DragDropEffects.Copy&&parent.Children.Count==2,"dropping a directory also adds it to third ring");
   Check(DropFixture(button,DragDrop.PreviewDropEvent,data,DragDropEffects.Copy).Effects==DragDropEffects.None,"same file isn't duplicated");
   for(int i=0;i<24;i++)parent.Children.Add(new Branch("Third fixture "+i,"notepad.exe"));
   CloseThirdWing();button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   var arc=thirdStrip.Arc;
   Check(thirdStrip.Max>0&&arc.Radius>parked.Arc.Orbit+parked.Arc.IconSize/2,"third curve is outside second-ring icons");
   Check(ApplyNativeMask()&&NativeIncludes(thirdCenters[0])&&InHoverRoute(thirdCenters[0]),"third shortcuts receive the native input region");
   var resident=thirdStrip.Cells[1].Button;
   Check(WingAt(arc.Middle)==ThirdWingId&&RouteWingWheel(arc.Middle,-120)&&thirdStrip.Offset==1&&ReferenceEquals(resident,thirdStrip.Cells[1].Button)&&parked.Offset==0,"third ring scrolls one shortcut without moving second ring");
   StartWingDrag(ThirdWingId,arc.Middle);
   AdvanceWingDrag(arc.Center+Rotate(arc.Middle-arc.Center,-arc.SlotRadians*180/Math.PI*.6));
   Check(Math.Abs(thirdStrip.Offset-1.6)<.01,"held third ring scroll moves fractionally");
   EndWingDrag();
   var crop=OpenRingsBounds();crop.Union(WingBounds(thirdStrip.Arc));crop.Inflate(18,18);crop.Offset(FrameX,FrameY);
   SaveSettingsPreview(file,"-ThirdRing",crop);
   Check(UndoShortcutEdit()&&Links(0)[0].Children.Count==1&&Links(0)[0].Children[0].Target==temp,"undo restores third ring children by value");
  }finally{
   Collapse();left=Links(0);right=Links(1);left.Clear();left.AddRange(a);right.Clear();right.AddRange(b);parallelArcs=prior;
   if(File.Exists(temp))File.Delete(temp);
   RefreshPage();
  }
 }
}}
