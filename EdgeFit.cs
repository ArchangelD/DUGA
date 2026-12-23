using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace FrostLineLens {
sealed partial class LensWindow {
 Rect? edgeTestArea;
 bool testSidewaysSettings;
 bool SidewaysSettings(){
  if(edgeTestArea.HasValue)return testSidewaysSettings;
  if(testMode||!IsVisible||PresentationSource.FromVisual(canvas)==null)return false;
  var pos=canvas.PointToScreen(LayoutCenter);
  var work=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)pos.X,(int)pos.Y)).WorkingArea;
  return work.Width>=work.Height*1.25;
 }
 int SettingsRootSlot(int index){
  if(!settingMode||!SidewaysSettings())return index;
  switch(index){
   case 4:return 3; // View gets the horizontal left slot.
   case 3:return 4;
   case 2:return 1; // Shortcuts gets the horizontal right slot.
   case 1:return 2;
   default:return index;
  }
 }
 bool SidewaysBranch(SettingPage page){
  return SidewaysSettings()&&(page==SettingPage.View||page==SettingPage.Backup||page==SettingPage.Reveal||
   page==SettingPage.ReflectionPattern||page==SettingPage.MotionStyle||page==SettingPage.HoverStyle||page==SettingPage.OrbStyle||page==SettingPage.Color||
   page==SettingPage.Contrast||page==SettingPage.Palette);
 }
 Vector SettingBranchAxis(SettingPage page,Point parent,Point origin,Rect area){
  var axis=parent-origin;axis.Normalize();
  // The landscape root buttons already occupy their intended slots. All
  // descendants inherit the actual selected stem, not a monitor-wide bias.
  return axis;
 }
 int SettingSlot(SettingPage page,int index){
  if(!SidewaysBranch(page))return index;
  // Put the branches with another level near the outward center of each arc.
  if(page==SettingPage.View){if(index==7)return 4;if(index==4)return 7;}
  if(page==SettingPage.Reveal){if(index==5)return 2;if(index==2)return 5;}
  return index;
 }
 double settingsEdgeFactor=1,launcherEdgeFactor=1,wingRoomReserve;
 readonly HashSet<TextBlock> hiddenSettingsLabels=new HashSet<TextBlock>();
 static double RayRoom(Point from,Vector ray,double pad,Rect area){
  if(area.IsEmpty)return double.PositiveInfinity;
  double limit=double.PositiveInfinity;
  if(ray.X>1e-8)limit=Math.Min(limit,(area.Right-pad-from.X)/ray.X);
  else if(ray.X<-1e-8)limit=Math.Min(limit,(area.Left+pad-from.X)/ray.X);
  if(ray.Y>1e-8)limit=Math.Min(limit,(area.Bottom-pad-from.Y)/ray.Y);
  else if(ray.Y<-1e-8)limit=Math.Min(limit,(area.Top+pad-from.Y)/ray.Y);
  return limit;
 }
 void EffectiveRootGeometry(Rect area,out double size,out double radius){
  size=layoutSize[1];
  double minRadius=(settingMode?orbDiameter+42:orbDiameter)/2.0+7;
  radius=Math.Max(MainArcRadius+layoutSize[2]-67,minRadius);
  if(area.IsEmpty||!area.Contains(LayoutCenter))return;
  double room=Math.Min(Math.Min(LayoutCenter.X-area.Left,area.Right-LayoutCenter.X),Math.Min(LayoutCenter.Y-area.Top,area.Bottom-LayoutCenter.Y));
  // Preserve the saved size; reduce icons/radius only if even a minimum external ray cannot fit.
  double capacity=Math.Min((room-5)*2*Math.Sin(Math.PI/8)-8,2*(room-minRadius-8));
  size=Math.Min(size,Math.Max(24,capacity));
  radius=Math.Max(minRadius,Math.Min(radius,room-size/2-9));
 }
 Point AdaptiveRootPoint(int i,double radius,double size,double factor,Rect area){
  var original=standardCenters[SettingsRootSlot(i)];var ray=original-LayoutCenter;ray.Normalize();
  double desired=(original-LayoutCenter).Length+(radius-MainArcRadius)+(layoutSize[3]-14)+(size-40)/2;
  double spacing=(size+8)/(2*Math.Sin(Math.PI/8));
  double minimum=Math.Max(spacing,radius+size/2+5);
  desired=Math.Max(minimum,desired);
  double distance=minimum+(desired-minimum)*factor;
  double edgeX=(FrameX+W/2-Math.Max(size/2,settingMode?63:0)-6)/Math.Max(.001,Math.Abs(ray.X));
  double edgeY=(FrameY+H/2-size/2-(settingMode?24:6))/Math.Max(.001,Math.Abs(ray.Y));
  distance=Math.Min(distance,Math.Min(edgeX,edgeY));
  double room=RayRoom(LayoutCenter,ray,size/2+3,area);
  distance=Math.Min(distance,Math.Max(minimum,room));
  if(factor>=.999&&Math.Abs(radius-MainArcRadius)<.001&&size==40&&layoutSize[3]==14&&room>=(original-LayoutCenter).Length)return original;
  return LayoutCenter+ray*distance;
 }
 static double SettingTilt(int count){return count==2?38:count==3?62:count>=9?83:76;}
 double GapAdjustment {get{return (layoutSize[4]-50)*(layoutSize[4]<50?.5:1.4);}}
 double EffectiveBranchOffset(double factor){return Math.Max(5,BranchOffset+GapAdjustment-(1-factor)*12);}
 void FitSettingShape(SettingPage target,Point hub,Vector axis,int count,double tilt,Rect limits,double startDistance,double factor,out double radius,out double outset){
  double baseline=target==SettingPage.Reveal?Math.Max(BranchNodeOutset(count),64):BranchNodeOutset(count);
  double desiredOutset=(sharedRayLength?baseline+(layoutSize[3]-GeometryDefaults[3])*.55:baseline)+(count>=9?24:0);
  desiredOutset=Math.Max(22,desiredOutset);
  double desiredRadius=Math.Max(startDistance-BranchOffset+1,BranchRadius);
  double minRadius=Math.Max(18,startDistance-EffectiveBranchOffset(factor)+1);
  double minOrbit=Math.Max(minRadius+22,38/(2*Math.Sin(tilt*Math.PI/(180*(count-1)))));
  double desiredOrbit=Math.Max(minOrbit,desiredRadius+desiredOutset);
  double wanted=minOrbit+(desiredOrbit-minOrbit)*factor;
  double room=double.PositiveInfinity;
  // Leave one caption-height between the outer button and screen border.
  for(int i=0;i<count;i++)room=Math.Min(room,RayRoom(hub,Rotate(axis,NodeAngle(i,count,tilt)),42,limits));
  double orbit=Math.Max(minOrbit,Math.Min(wanted,room));
  radius=Math.Max(minRadius,Math.Min(desiredRadius,orbit-22));
  outset=orbit-radius;
 }
 static int RootIndex(SettingPage page){
  switch(page){case SettingPage.View:return 4;case SettingPage.Shortcuts:return 2;case SettingPage.Backup:return 5;case SettingPage.Geometry:return 7;case SettingPage.Position:return 3;default:return -1;}
 }
 int ChildIndex(SettingPage page){return page==SettingPage.ReflectionPattern?PatternIndex:page==SettingPage.MotionStyle?5:page==SettingPage.HoverStyle?7:page==SettingPage.OrbStyle?4:page==SettingPage.Reveal?7:page==SettingPage.Contrast?6:page==SettingPage.Color&&editingIconTint?5:3;}
 bool SettingsPathFits(SettingPage[] pages,double factor,Rect area){
  if(pages.Length==0)return true;
  double rootSize,rootRadius;EffectiveRootGeometry(area,out rootSize,out rootRadius);
  int first=RootIndex(pages[0]);if(first<0)return true;
  var positions=Enumerable.Range(0,SettingCount).Select(i=>AdaptiveRootPoint(i,rootRadius,rootSize,factor,area)).ToArray();
  var prior=RootClearance(positions,rootSize,rootRadius,SettingCount);
  Point parent=positions[first],origin=LayoutCenter;
  for(int level=0;level<pages.Length;level++){
   var page=pages[level];if((parent-origin).LengthSquared<.01)return false;int n=BranchNames(page).Length;
   var plan=ChooseSettingPlan(page,parent,origin,area,level==0?rootSize/2+2:18,factor,prior,level>0,false,level==pages.Length-1);
   if(!plan.Fits)return false;
   prior.Add(SettingClearance(plan,n));
   if(level+1<pages.Length){parent=plan.Hub+Rotate(plan.Axis,NodeAngle(SettingSlot(page,ChildIndex(pages[level+1])),n,plan.Tilt))*(plan.Radius+plan.Outset);origin=plan.Hub;}
  }
  return true;
 }
 void RefitOpenedSettings(bool force,bool callerRefresh=false,bool depthReflow=false){
  if(!settingMode||(!IsVisible&&!edgeTestArea.HasValue))return;
  var area=CascadeBounds();if(area.IsEmpty)return;
  var active=cascade.Select(x=>x.Page).ToArray();
  var parked=parkedSettings.ToDictionary(x=>x.Key,x=>x.Value.Select(y=>y.Page).ToArray());
  var all=parked.Values.Concat(new[]{active});
  double factor=0;
  // Try the largest space-efficient fit; keep all user slider values untouched.
  for(int i=20;i>=0;i--){double f=i/20.0;if(all.All(x=>SettingsPathFits(x,f,area))){factor=f;break;}}
  if(!force&&!depthReflow&&Math.Abs(factor-settingsEdgeFactor)<.001)return;
  bool animateTail=!force&&cascade.Count>0&&cascade[cascade.Count-1].Opening;
  double priorTime=animateTail?cascade[cascade.Count-1].MotionTime:0;
  settingsEdgeFactor=factor;StopCascadeMotion();ClearCascadeFolds();
  foreach(var l in ShownSettings().ToArray())RemoveLayerVisuals(l);
  cascade.Clear();parkedSettings.Clear();ApplyLayoutDimensions();
  foreach(var entry in parked){
   for(int i=0;i<entry.Value.Length;i++)AddCascadeLayer(entry.Value[i],RevealDuration,true,i==entry.Value.Length-1);
   parkedSettings.Add(entry.Key,new List<SettingLayer>(cascade));cascade.Clear();
  }
  for(int i=0;i<active.Length;i++){if(animateTail&&i==active.Length-1){AddCascadeLayer(active[i],null,true);if(priorTime>0)RenderCascadeOpen(cascade[cascade.Count-1],priorTime);}else AddCascadeLayer(active[i],RevealDuration,true,i==active.Length-1);}
  settingsPage=active.Length==0?SettingPage.Root:active[active.Length-1];
  if(!callerRefresh)RefreshCascade();QueueMask();
 }
 WingArc FitVisibleWingArc(Point anchor,int root,int count,Rect area){
  var best=FitWingArc(anchor,root,count,area);
  if(area.IsEmpty||area.Contains(WingBounds(best)))return best;
  // Compact the rays first. If even the shortest geometry cannot fit, use the existing smooth paging.
  for(int n=count-1;n>=1;n--){
   var candidate=FitWingArc(anchor,root,n,area);
   if(area.Contains(WingBounds(candidate)))return candidate;
  }
  return FitWingArc(anchor,root,1,area);
 }
 static Rect NodeBox(Point at,double half){return new Rect(at.X-half,at.Y-half,2*half,2*half);}
 sealed class CaptionPlacement {
  public TextBlock Label;public Button Button;public Point Center;public int Side;
 }
 static int CaptionSide(Vector ray){return Math.Abs(ray.X)>.5*Math.Abs(ray.Y)?(ray.X<0?-2:2):(ray.Y<0?-1:1);}
 void LayoutSettingsLabels(SettingLayer only=null,bool preserveExisting=false){
  if(!settingMode||settingCaptions[0]==null)return;
  var area=CascadeBounds();if(area.IsEmpty)return;
  if(!preserveExisting)hiddenSettingsLabels.Clear();
  var occupied=new List<Rect>{NodeBox(LayoutCenter,settingDisk.Width/2+2)};
  var captions=new List<CaptionPlacement>();
  // The chosen edge and horizontal center belong to the button, not to the free space around it.
  for(int i=0;i<SettingCount;i++)occupied.Add(NodeBox(centers[i],items[i].Width/2+1));
  foreach(var layer in ShownSettings().Reverse())foreach(var n in layer.Nodes){
   occupied.Add(NodeBox(n.Center,n.Button.Width/2+1));
   var ray=n.Center-layer.Hub;ray.Normalize();
   captions.Add(new CaptionPlacement{Label=n.Label,Button=n.Button,Center=n.Center,Side=CaptionSide(ray)});
  }
  for(int i=0;i<SettingCount;i++)captions.Add(new CaptionPlacement{Label=settingCaptions[i],Button=items[i],Center=centers[i],Side=i==0?-1:1});
  if(preserveExisting){
   var newLabels=new HashSet<TextBlock>(only==null?new TextBlock[0]:only.Nodes.Select(n=>n.Label));
   var alive=new HashSet<TextBlock>(captions.Select(c=>c.Label));
   hiddenSettingsLabels.RemoveWhere(label=>!alive.Contains(label));
   foreach(var c in captions.Where(c=>!newLabels.Contains(c.Label))){
    var label=c.Label;if(label.Visibility!=Visibility.Visible||double.IsNaN(label.Width)||double.IsNaN(label.Height)||label.Width<=0||label.Height<=0)continue;
    var box=new Rect(Coord(Canvas.GetLeft(label)),Coord(Canvas.GetTop(label)),label.Width,label.Height);box.Inflate(2,1);occupied.Add(box);
   }
   // The new captions cannot cover existing rails: their clipping stays intact.
   var previous=new Clearance();
   foreach(var w in wires.Take(RevealedCount))AddPathLines(previous,w);
   foreach(var l in ShownSettings().Concat(folding).Where(l=>l!=only)){
    foreach(var rail in l.Rails)AddPathLines(previous,rail.Path);
    foreach(var n in l.Nodes)AddPathLines(previous,n.Stem.Path);
   }
   foreach(var span in previous.Lines){var box=new Rect(span.A,span.B);box.Inflate(1.5,1.5);occupied.Add(box);}
   captions=captions.Where(c=>newLabels.Contains(c.Label)).ToList();
  }
  foreach(var c in captions){
   var label=c.Label;hiddenSettingsLabels.Remove(label);label.Visibility=Visibility.Visible;label.TextTrimming=TextTrimming.CharacterEllipsis;
   label.TextWrapping=TextWrapping.NoWrap;label.Width=double.NaN;label.Height=double.NaN;
   var pos=c.Center;double gap=c.Button.Width/2+4;
   bool found=false;Rect chosen=Rect.Empty;
   // Shrink the text first. If it still cannot fit, trim it on the SAME anchor; never search for another position.
   foreach(int mode in new[]{0,1,2}){
    foreach(double font in new[]{10.0,9.5,9.0,8.5}){
     label.FontSize=font;label.TextTrimming=TextTrimming.None;label.TextWrapping=TextWrapping.NoWrap;label.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
     double natural=Math.Max(20,Math.Ceiling(label.DesiredSize.Width)+2),line=Math.Ceiling(label.DesiredSize.Height)+1;
     bool side=Math.Abs(c.Side)==2;
     double anchor=pos.X+(side?Math.Sign(c.Side)*gap:0);
     double maxWidth=Math.Min(144,side?(c.Side<0?anchor-area.Left:area.Right-anchor):2*Math.Min(pos.X-area.Left,area.Right-pos.X));
     if(!side)foreach(var other in captions){
      if(other==c||other.Side!=c.Side)continue;
      double delta=Math.Abs(other.Center.X-pos.X);
      if(delta>1&&Math.Abs(other.Center.Y-pos.Y)<line*.75)maxWidth=Math.Min(maxWidth,Math.Max(24,delta-3));
     }
     double w=Math.Min(natural,maxWidth);
     double h=mode==1?line*2:line;
     if(mode==0&&w<natural)continue;
     var y=side?pos.Y-h/2:c.Side<0?pos.Y-gap-h:pos.Y+gap;
     if(y<area.Top||y+h>area.Bottom)continue;
     foreach(var other in occupied){
      if(other.Bottom<y-1||other.Top>y+h+1)continue;
      if(side&&(c.Side<0?other.Left>=anchor:other.Right<=anchor))continue;
      if(other.Left<=anchor&&other.Right>=anchor){w=0;break;}
      double avail=(side?(c.Side<0?anchor-other.Right:other.Left-anchor):2*(other.Right<anchor?anchor-other.Right:other.Left-anchor))-4;
      if(avail<w){if(mode==0){w=0;break;}w=avail;}
     }
     if(w<Math.Min(natural,24))continue;
     if(mode==1){
      // Only wrap at word boundaries, never split or ellipsize a single word.
      var type=new System.Windows.Media.Typeface(label.FontFamily,label.FontStyle,label.FontWeight,label.FontStretch);
      if(label.Text.Split(' ').Any(word=>new System.Windows.Media.FormattedText(word,System.Globalization.CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,type,font,label.Foreground,System.Windows.Media.VisualTreeHelper.GetDpi(label).PixelsPerDip).Width>w-1))continue;
      label.TextWrapping=TextWrapping.WrapWithOverflow;
      label.Measure(new Size(w,double.PositiveInfinity));
      if(label.DesiredSize.Width>w+.2||label.DesiredSize.Height>h)continue;
      h=Math.Ceiling(label.DesiredSize.Height)+1;
      y=side?pos.Y-h/2:c.Side<0?pos.Y-gap-h:pos.Y+gap;
     }
     label.TextTrimming=mode==2?TextTrimming.CharacterEllipsis:TextTrimming.None;
     chosen=new Rect(side?(c.Side<0?anchor-w:anchor):anchor-w/2,y,w,h);
     var clearance=chosen;clearance.Inflate(2,1);occupied.Add(clearance);
     found=true;break;
    }
    if(found)break;
   }
   if(Array.IndexOf(settingCaptions,label)>=0)c.Button.ToolTip=label.Text;
   if(found){label.Width=chosen.Width;label.Height=chosen.Height;Canvas.SetLeft(label,chosen.X);Canvas.SetTop(label,chosen.Y);label.Visibility=Array.IndexOf(settingCaptions,label)<0||c.Button.Opacity>.01?Visibility.Visible:Visibility.Collapsed;}
   else{hiddenSettingsLabels.Add(label);label.Visibility=Visibility.Collapsed;label.IsHitTestVisible=false;}
   if(found&&label.Background==ShortcutHitFill)label.IsHitTestVisible=c.Button.IsHitTestVisible;
  }
  // The text may have a completely new rectangle even when only one setting changes.
  QueueMask();
 }
 void TestSidewaysSettings(string file){
  var savedLeft=Left;var savedTop=Top;
  try{
   Collapse();edgeTestArea=new Rect(-700,-290,1600,790);testSidewaysSettings=true;
   SwitchSettings(true);
   Check(centers[4].X<LayoutCenter.X&&Math.Abs(centers[4].Y-LayoutCenter.Y)<.01,"View root is directly left of the orb");
   Check(centers[2].X>LayoutCenter.X&&Math.Abs(centers[2].Y-LayoutCenter.Y)<.01,"Shortcuts root is directly right of the orb");
   Check(centers[3].X<LayoutCenter.X&&centers[3].Y<LayoutCenter.Y,"Position takes the former View slot");
   items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   ClickCascade(SettingPage.View,7);ClickCascade(SettingPage.Reveal,5);
   Check(settingsPage==SettingPage.MotionStyle&&cascade.Count==3,"sideways appearance cascade opens three levels");
   var occupied=centers.Take(SettingCount).Select((at,index)=>NodeBox(at,items[index].Width/2)).ToList();
   var origin=LayoutCenter;
   foreach(var layer in cascade){
    Check(layer.Hub.X<origin.X,"appearance cascade expands to the left");
    foreach(var node in layer.Nodes){
     var box=NodeBox(node.Center,16);
     Check(edgeTestArea.Value.Contains(box),"sideways controls remain within landscape work area");
     Check(!occupied.Any(previous=>previous.IntersectsWith(box)),"sideways controls do not overlap neighboring buttons: "+layer.Page+" "+node.Center);
     occupied.Add(box);
    }
    origin=layer.Hub;
   }
   Check(Left==savedLeft&&Top==savedTop,"sideways cascade preserves orb coordinates");
   foreach(var layer in cascade)RenderCascadeOpen(layer,RevealDuration);
   RefreshCascade();
   var savedParallel=parallelArcs;
   try{
    parallelArcs=true;items[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Check(CurrentSettingsRoot==SettingPage.Shortcuts&&parkedSettings.ContainsKey(SettingPage.View)&&cascade[0].Hub.X>centers[2].X,"parallel mode opens Shortcuts to the right while View remains on the left");
    foreach(var layer in ShownSettings())RenderCascadeOpen(layer,RevealDuration);
    RefreshCascade();
    var crop=new Rect(FrameX+W/2-710,FrameY+H/2-300,1250,625);
    SaveSettingsPreview(file,"-Sideways",crop);
   }finally{RemoveParkedSettings();parallelArcs=savedParallel;}
   GoToSettingsPage(SettingPage.Root);items[5].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(cascade.Count==1&&cascade[0].Hub.X>centers[5].X,"backup cascade opens toward the right edge");
  }finally{testSidewaysSettings=false;edgeTestArea=null;SwitchSettings(false);Collapse();}
 }
 void TestEdgeFit(string file){
  var prior=(int[])layoutSize.Clone();var priorParallel=parallelArcs;bool priorShared=sharedRayLength;
  var savedLeft=Left;var savedTop=Top;
  try{
   Collapse();layoutSize[0]=110;layoutSize[1]=80;layoutSize[2]=130;layoutSize[3]=90;sharedRayLength=true;parallelArcs=true;
   // Fixed sphere near top-left; the three-level appearance path must use less reach.
   edgeTestArea=new Rect(-285,-325,1150,940);
   SwitchSettings(true);var rootBefore=centers.ToArray();double rootFactor=settingsEdgeFactor;
   items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   var viewLayer=cascade[0];var viewCenters=viewLayer.Nodes.Select(n=>n.Center).ToArray();var viewStems=viewLayer.Nodes.Select(n=>n.Stem.Path.Data).ToArray();
   ClickCascade(SettingPage.View,7);
   var revealLayer=cascade[1];var revealCenters=revealLayer.Nodes.Select(n=>n.Center).ToArray();var revealStems=revealLayer.Nodes.Select(n=>n.Stem.Path.Data).ToArray();
   var stableLabels=ShownSettings().SelectMany(l=>l.Nodes.Select(n=>n.Label)).Concat(settingCaptions).ToDictionary(l=>l,l=>Tuple.Create(Canvas.GetLeft(l),Canvas.GetTop(l),l.Width,l.Height,l.Visibility));
   ClickCascade(SettingPage.Reveal,5);
   Check(settingsPage==SettingPage.MotionStyle,"three-level settings path remains reachable");
   Check(rootBefore.SequenceEqual(centers)&&rootFactor==settingsEdgeFactor&&Object.ReferenceEquals(cascade[0],viewLayer)&&Object.ReferenceEquals(cascade[1],revealLayer),"opening child retains live ancestor layout and root");
   Check(viewCenters.SequenceEqual(viewLayer.Nodes.Select(n=>n.Center))&&viewStems.SequenceEqual(viewLayer.Nodes.Select(n=>n.Stem.Path.Data))&&revealCenters.SequenceEqual(revealLayer.Nodes.Select(n=>n.Center))&&revealStems.SequenceEqual(revealLayer.Nodes.Select(n=>n.Stem.Path.Data)),"existing child curves and node positions are frozen");
   Check(stableLabels.All(x=>x.Value.Equals(Tuple.Create(Canvas.GetLeft(x.Key),Canvas.GetTop(x.Key),x.Key.Width,x.Key.Height,x.Key.Visibility))),"opening child retains all original captions");
   Check(Left==savedLeft&&Top==savedTop,"opening near edge never moves the sphere");
   Check(layoutSize[3]==90,"adaptive ray length never updates saved slider");
   foreach(var layer in ShownSettings())foreach(var n in layer.Nodes)
    Check(edgeTestArea.Value.Contains(NodeBox(n.Center,16)),"edge fit keeps icons inside work area");
   System.IO.File.WriteAllLines(file+"-edge-labels.txt",ShownSettings().SelectMany(l=>l.Nodes.Select(n=>l.Page+" "+n.Label.Text+" btn "+n.Center+" label "+Canvas.GetLeft(n.Label)+","+Canvas.GetTop(n.Label)+" w="+n.Label.Width+" visible="+n.Label.Visibility)).Concat(new[]{"factor="+settingsEdgeFactor}));
   Check(cascade[cascade.Count-1].Nodes.All(n=>n.Label.Visibility==Visibility.Visible),"all four animation choices retain readable captions");
   foreach(var layer in ShownSettings())foreach(var n in layer.Nodes.Where(x=>x.Label.Visibility==Visibility.Visible)){
    Check(n.Label.FontSize>=8.5&&n.Label.FontSize<=10,"caption scales within legible range");
    var ray=n.Center-layer.Hub;ray.Normalize();double gap=n.Button.Width/2+4;int side=CaptionSide(ray);
    var x=Canvas.GetLeft(n.Label);var y=Canvas.GetTop(n.Label);
    if(Math.Abs(side)==2){
     Check(Math.Abs(y+n.Label.Height/2-n.Center.Y)<.01,"side caption aligns with own icon");
     Check(Math.Abs((side<0?x+n.Label.Width:x)-(n.Center.X+Math.Sign(side)*gap))<.01,"side caption never changes edge");
    }else{
     Check(Math.Abs(x+n.Label.Width/2-n.Center.X)<.01,"vertical caption aligns with own icon");
     Check(Math.Abs((side<0?y+n.Label.Height:y)-(n.Center.Y+Math.Sign(side)*gap))<.01,"vertical caption never changes edge");
    }
   }
   var anchored=ShownSettings().SelectMany(l=>l.Nodes).Where(n=>n.Label.Visibility==Visibility.Visible).ToDictionary(n=>n.Label,n=>new Point(Canvas.GetLeft(n.Label)+n.Label.Width/2,Canvas.GetTop(n.Label)));
   RefreshNavigation(null);
   foreach(var entry in anchored)Check(entry.Key.Visibility==Visibility.Visible&&entry.Value==new Point(Canvas.GetLeft(entry.Key)+entry.Key.Width/2,Canvas.GetTop(entry.Key)),"refresh retains settled caption position");
   var visible=ShownSettings().SelectMany(l=>l.Nodes.Select(n=>n.Label)).Concat(settingCaptions).Where(l=>l.Visibility==Visibility.Visible).ToArray();
   var boxes=visible.Select(l=>new Rect(Canvas.GetLeft(l),Canvas.GetTop(l),l.Width,l.Height)).ToArray();
   for(int i=0;i<boxes.Length;i++)for(int j=0;j<i;j++)Check(!boxes[i].IntersectsWith(boxes[j]),"visible captions do not overlap");
   foreach(var l in ShownSettings())foreach(var n in l.Nodes)foreach(var b in boxes)Check(!b.IntersectsWith(NodeBox(n.Center,n.Button.Width/2)),"visible labels avoid every branch icon");
   var crop=edgeTestArea.Value;crop.Offset(FrameX,FrameY);SaveSettingsPreview(file,"-EdgeFit",crop);
   Check(settingsEdgeFactor==rootFactor,"deep cascade fits locally without compressing ancestors");
   SettingsBack();SettingsBack();SettingsBack();
   Check(settingsEdgeFactor==rootFactor&&rootBefore.SequenceEqual(centers)&&layoutSize[3]==90&&Left==savedLeft&&Top==savedTop,"closing branches leaves root geometry and configured reach intact");
   SwitchSettings(false);Collapse();var oldPage=page;int oldCount=targets.Count;page=0;
   while(targets.Count<4){targets.Add("notepad.exe");labels.Add("Edge fixture");}RefreshPage();SetOpen(true);parallelArcs=true;
   var a=Links(0);var other=Links(3);var sa=a.ToArray();var sb=other.ToArray();
   try{
    a.Clear();other.Clear();for(int k=0;k<16;k++){a.Add(new Branch("Edge "+k,"notepad.exe"));other.Add(new Branch("Other "+k,"explorer.exe"));}
    for(int k=0;k<12;k++)a[0].Children.Add(new Branch("Third "+k,"notepad.exe"));
    ShowWing(0);ShowWing(3);
    System.IO.File.WriteAllText(file+"-edge-wings.txt","factor="+launcherEdgeFactor+" page="+page+" revealed="+RevealedCount+" parallel="+parallelArcs+" active="+activeWing+" groups="+string.Join(",",CaptureWingOffsets().Keys)+" area="+edgeTestArea.Value+" planned="+string.Join(";",PlanWingRing(new[]{0,3}).Select(x=>x.Key+":"+WingBounds(x.Value).ToString())));Check(SecondStrip(0)!=null&&SecondStrip(3)!=null,"two edge sectors remain open");
    Check(edgeTestArea.Value.Contains(WingBounds(SecondStrip(0).Arc))&&edgeTestArea.Value.Contains(WingBounds(SecondStrip(3).Arc)),"two sectors fit without moving the orb");
    ShowThirdWing(0,a[0]);
    Check(thirdStrip!=null&&edgeTestArea.Value.Contains(WingBounds(thirdStrip.Arc)),"third ring fits without moving orb");
    Check(Left==savedLeft&&Top==savedTop&&layoutSize[3]==90,"shortcut expansion preserves orb and configured reach");
   }finally{RemoveWing();a.Clear();a.AddRange(sa);other.Clear();other.AddRange(sb);targets.RemoveRange(oldCount,targets.Count-oldCount);labels.RemoveRange(oldCount,labels.Count-oldCount);page=oldPage;}

  }finally{edgeTestArea=null;settingsEdgeFactor=launcherEdgeFactor=1;SwitchSettings(false);Collapse();parallelArcs=priorParallel;sharedRayLength=priorShared;Array.Copy(prior,layoutSize,prior.Length);ApplyLayoutDimensions();RefreshPage();}
 }
}}
