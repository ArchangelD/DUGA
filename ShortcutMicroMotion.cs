using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace FrostLineLens {
sealed partial class LensWindow {
 double glowLevel;
 Rectangle shortcutGhost;
 Button glowButton,dragTargetButton;
 readonly Stopwatch glowClock=new Stopwatch(),settleClock=new Stopwatch();
 sealed class SettleIcon {public Button Button;public Vector Delta;public double Tilt;}
 readonly List<SettleIcon> settling=new List<SettleIcon>();
 Action pendingShortcutSettle;
 bool microFrame;
 bool MicroMotionEnabled {get{return !testMode&&!settingMode&&!exiting&&SystemParameters.ClientAreaAnimation;}}
 void UpdateMicroFrame(){
  bool active=glowClock.IsRunning||settleClock.IsRunning||movingHovers>0;
  if(active==microFrame)return;microFrame=active;
  if(active)CompositionTarget.Rendering+=OnShortcutMicroFrame;else CompositionTarget.Rendering-=OnShortcutMicroFrame;
 }
 void OnShortcutMicroFrame(object sender,EventArgs args){
  if(movingHovers>0)AdvanceShortcutHovers(HoverTime());
  if(glowClock.IsRunning)RenderShortcutGlow(Clamp(glowClock.Elapsed.TotalMilliseconds/320));
  if(settleClock.IsRunning)RenderShortcutSettle(Clamp(settleClock.Elapsed.TotalMilliseconds/260));
  UpdateMicroFrame();
 }
 static Point ShortcutCenter(Button b){return new Point(Coord(Canvas.GetLeft(b))+b.Width/2,Coord(Canvas.GetTop(b))+b.Height/2);}
 // Scale the artwork inside the existing hit target, not its Button or the
 // arc. This composes with the parent's fan/settle transform and never changes
 // the window region. Nothing is sampled or allocated on a settled hover.
 sealed class HoverArt {
  public Button Button;public Grid Grid;public FrameworkElement Vector,Image;
  public Transform OldVector,OldImage;public Point OldVectorOrigin,OldImageOrigin;
  public Brush OldBackground;public RadialGradientBrush Accent;public ScaleTransform Scale;
  public double From,To,Value,Start,Duration;public bool Moving;public IconHoverStyle Style;
 }
 readonly Dictionary<Button,HoverArt> hovers=new Dictionary<Button,HoverArt>();
 int movingHovers;
 static double HoverTime(){return Stopwatch.GetTimestamp()*(1000.0/Stopwatch.Frequency);}
 bool? hoverInputOverride,hoverAnimationOverride;
 bool HoverInputEnabled {get{return (hoverInputOverride??!testMode)&&!exiting&&(open||settingMode||CommandsOpen);}}
 bool HoverAnimationAllowed {get{return hoverAnimationOverride??SystemParameters.ClientAreaAnimation;}}
 void HookShortcutHover(Button b){
  Action sync=()=>SetShortcutHover(b,b.IsMouseOver&&b.IsHitTestVisible&&b.IsVisible);
  b.MouseEnter+=(s,e)=>SetShortcutHover(b,true);
  b.MouseLeave+=(s,e)=>SetShortcutHover(b,false);
  // A fan may finish opening under an already stationary pointer. Also
  // reconcile after a native region/child image change without a new enter.
  b.IsHitTestVisibleChanged+=(s,e)=>{if(b.IsMouseOver||hovers.ContainsKey(b))sync();};
  b.MouseMove+=(s,e)=>{HoverArt h;if(b.IsMouseOver&&(!hovers.TryGetValue(b,out h)||h.To==0))sync();};
  b.IsVisibleChanged+=(s,e)=>{if(!b.IsVisible)EndShortcutHover(b);};
  b.Unloaded+=(s,e)=>{EndShortcutHover(b);if(glowButton==b)RemoveShortcutGlow();if(dragTargetButton==b)SetShortcutDragTarget(b,false);};
 }
 void SetShortcutHover(Button b,bool active){
  if(b==null)return;
  HoverArt h;
  if(!hovers.TryGetValue(b,out h)){
   if(!active||!HoverInputEnabled||iconHoverStyle==IconHoverStyle.Off||!b.IsHitTestVisible||draggingItem!=null||wingDragRoot>=0||b==dragTargetButton)return;
   var g=b.Content as Grid;if(g==null||g.Children.Count!=3)return;
   var v=(FrameworkElement)g.Children[1];var i=(FrameworkElement)g.Children[2];
   var brush=new RadialGradientBrush(Color.FromArgb(57,172,205,228),Color.FromArgb(0,172,205,228)){
    Center=new Point(.5,.5),GradientOrigin=new Point(.46,.43),RadiusX=.49,RadiusY=.49,Opacity=0};
   h=new HoverArt{Style=iconHoverStyle,Button=b,Grid=g,Vector=v,Image=i,OldVector=v.RenderTransform,OldImage=i.RenderTransform,
    OldImageOrigin=i.RenderTransformOrigin,OldVectorOrigin=v.RenderTransformOrigin,OldBackground=g.Background,Accent=brush,Scale=new ScaleTransform(1,1)};
   hovers.Add(b,h);g.Background=brush;v.RenderTransformOrigin=i.RenderTransformOrigin=new Point(.5,.5);
   v.RenderTransform=i.RenderTransform=h.Scale;
  }
  if(!HoverInputEnabled||h.Style!=iconHoverStyle){EndShortcutHover(b);return;}
  if(!active&&h.Style!=IconHoverStyle.SoftGlow){EndShortcutHover(b);return;}
  if(!HoverAnimationAllowed){
   if(h.Moving){h.Moving=false;movingHovers--;}
   if(active){h.Value=h.To=1;ApplyStaticHover(h);}
   else EndShortcutHover(b);
   UpdateMicroFrame();return;
  }
  double target=active?1:0;if(h.To==target)return;
  // Retarget from the last presented sample (including a fast reversal), not
  // from a nominal 0/1 endpoint. Keep a single pair of transforms per icon.
  h.From=h.Value;h.To=target;h.Start=HoverTime();
  h.Duration=h.Style==IconHoverStyle.Sweep?320:h.Style==IconHoverStyle.Pulse?250:Math.Max(55,(active?165:145)*Math.Sqrt(Math.Abs(target-h.From)));
  if(!h.Moving){h.Moving=true;movingHovers++;}UpdateMicroFrame();
 }
 void AdvanceShortcutHovers(double now){
  if(movingHovers==0)return;
  // Remove finished fade-outs after iteration; no per-frame array or new
  // transform, no native-region rebuild, no full-window layout.
  finishedHovers.Clear();
  foreach(var pair in hovers){
   var h=pair.Value;if(!h.Moving)continue;
   if(!HoverInputEnabled||draggingItem!=null||wingDragRoot>=0){finishedHovers.Add(pair.Key);continue;}
   if(!HoverAnimationAllowed){
    h.Moving=false;movingHovers--;h.Value=h.To;ApplyStaticHover(h);
    if(h.To==0)finishedHovers.Add(pair.Key);continue;
   }
   double t=Clamp((now-h.Start)/h.Duration),q=t*t*(3-2*t);
   h.Value=h.From+(h.To-h.From)*q;
   if(h.Style==IconHoverStyle.Sweep){
    SetIconHoverSweep(h.Button,-110+300*Ease(t),t>=1?0:.87*Math.Sin(Math.PI*t));
   }else if(h.Style==IconHoverStyle.Pulse){
    double pulse=t>=1?0:Math.Sin(Math.PI*t);
    h.Scale.ScaleX=h.Scale.ScaleY=1+.09*pulse;h.Accent.Opacity=.6*pulse;SetIconHoverInk(h.Button,.72*pulse,false);
   }else{
    h.Scale.ScaleX=h.Scale.ScaleY=1+.105*h.Value;h.Accent.Opacity=h.Value;SetIconHoverInk(h.Button,h.Value);
   }
   if(t>=1){h.Moving=false;movingHovers--;if(h.To==0)finishedHovers.Add(pair.Key);}
  }
  foreach(var b in finishedHovers)EndShortcutHover(b);finishedHovers.Clear();UpdateMicroFrame();
 }
 void ApplyStaticHover(HoverArt h){
  h.Scale.ScaleX=h.Scale.ScaleY=1;SetIconHoverSweep(h.Button,0,0);
  h.Accent.Opacity=(h.Style==IconHoverStyle.SoftGlow?.65:0)*h.Value;
  SetIconHoverInk(h.Button,.85*h.Value,h.Style==IconHoverStyle.SoftGlow);
 }
 readonly List<Button> finishedHovers=new List<Button>();
 void EndShortcutHover(Button b){
  HoverArt h;if(!hovers.TryGetValue(b,out h))return;
  if(h.Moving)movingHovers--;
  if(h.Vector.RenderTransform==h.Scale){h.Vector.RenderTransform=h.OldVector;h.Vector.RenderTransformOrigin=h.OldVectorOrigin;}
  if(h.Image.RenderTransform==h.Scale){h.Image.RenderTransform=h.OldImage;h.Image.RenderTransformOrigin=h.OldImageOrigin;}
  if(h.Grid.Background==h.Accent)h.Grid.Background=h.OldBackground;SetIconHoverInk(b,0);SetIconHoverSweep(b,0,0);
  hovers.Remove(b);UpdateMicroFrame();
 }
 void ClearShortcutHovers(){foreach(var b in hovers.Keys.ToArray())EndShortcutHover(b);}
 // The drag target uses the same antialiased plate as ordinary hover, not
 // a second one-pixel ellipse drawn on top of it. Keep the finite pulse.
 void StartShortcutGlow(Button b){
  RemoveShortcutGlow();glowButton=b;glowClock.Restart();RenderShortcutGlow(0);UpdateMicroFrame();
 }
 void RenderShortcutGlow(double p){
  if(glowButton==null)return;
  var b=glowButton;
  if(p>=1||!canvas.Children.Contains(b)||b.Visibility!=Visibility.Visible||settingMode||!open){
   RemoveShortcutGlow();if(dragTargetButton==b&&b.IsVisible)SetIconHoverInk(b,.72);return;
  }
  glowLevel=.48+.50*Math.Sin(Math.PI*p);
  SetIconHoverInk(b,glowLevel);
 }
 void RemoveShortcutGlow(){
  glowClock.Stop();if(glowButton!=null)SetIconHoverInk(glowButton,0);
  glowButton=null;glowLevel=0;UpdateMicroFrame();
 }
 void BeginShortcutGhost(Button b,bool testFixture=false){
  if(!MicroMotionEnabled&&!testFixture)return;
  ClearShortcutHovers();RemoveShortcutGhost();var brush=new VisualBrush((Visual)b.Content){Stretch=Stretch.Uniform};
  double size=Math.Min(75,Math.Max(25,b.Width*.95));
  shortcutGhost=new Rectangle{Fill=brush,Opacity=.78,IsHitTestVisible=false,RadiusX=5,RadiusY=5};
  var c=ShortcutCenter(b);Place(shortcutGhost,c.X+12,c.Y+10,size,size);Canvas.SetZIndex(shortcutGhost,25);if(!testFixture)UpdateShortcutGhostFromCursor();
 }
 void UpdateShortcutGhostFromCursor(){
  ScreenPoint pos;if(shortcutGhost==null||!GetCursorPos(out pos))return;
  UpdateShortcutGhost(canvas.PointFromScreen(new Point(pos.X,pos.Y)));
 }
 void UpdateShortcutGhost(Point p){
  if(shortcutGhost==null)return;var area=CascadeBounds();var box=new Rect(p.X+12,p.Y+10,shortcutGhost.Width,shortcutGhost.Height);
  var visibility=area.IsEmpty||!area.Contains(box)?Visibility.Collapsed:Visibility.Visible;
  if(shortcutGhost.Visibility==visibility&&Math.Abs(Canvas.GetLeft(shortcutGhost)-box.X)<.25&&Math.Abs(Canvas.GetTop(shortcutGhost)-box.Y)<.25)return;
  shortcutGhost.Visibility=visibility;
  Canvas.SetLeft(shortcutGhost,box.X);Canvas.SetTop(shortcutGhost,box.Y);QueueMask();
 }
 void RemoveShortcutGhost(){if(shortcutGhost!=null){canvas.Children.Remove(shortcutGhost);shortcutGhost=null;QueueMask();}}
 void ScaleShortcutArt(Button b,bool active,bool animate){
  if(b==null)return;
  var g=b.Content as Grid;if(g==null||g.Children.Count<3)return;
  foreach(FrameworkElement el in new FrameworkElement[]{(FrameworkElement)g.Children[1],(FrameworkElement)g.Children[2]}){
   var scale=el.RenderTransform as ScaleTransform;
   if(scale==null){scale=new ScaleTransform(1,1);el.RenderTransformOrigin=new Point(.5,.5);el.RenderTransform=scale;}
   double from=scale.ScaleX,to=active?1.12:1;
   scale.BeginAnimation(ScaleTransform.ScaleXProperty,null);scale.BeginAnimation(ScaleTransform.ScaleYProperty,null);
   scale.ScaleX=scale.ScaleY=to;
   if(animate){var a=new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(125)){FillBehavior=FillBehavior.Stop,EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
    scale.BeginAnimation(ScaleTransform.ScaleXProperty,a);scale.BeginAnimation(ScaleTransform.ScaleYProperty,a);}
  }
 }
 void SetShortcutDragTarget(Button b,bool active){
  if(active&&!MicroMotionEnabled)return;
  if(active){
   if(dragTargetButton==b)return;
   if(dragTargetButton!=null){ScaleShortcutArt(dragTargetButton,false,MicroMotionEnabled);SetIconHoverInk(dragTargetButton,0);}
   EndShortcutHover(b);dragTargetButton=b;ScaleShortcutArt(b,true,true);StartShortcutGlow(b);
  }else if(dragTargetButton==b){
   ScaleShortcutArt(b,false,MicroMotionEnabled);SetIconHoverInk(b,0);dragTargetButton=null;
   if(glowButton==b)RemoveShortcutGlow();
  }
 }
 Button ShortcutButtonFor(MoveRef r){
  if(r==null||r.Root/8!=page||r.Root%8>=RevealedCount)return null;
  if(r.Child<0)return items[r.Root%8];
  var strip=r.Grandchild<0?SecondStrip(r.Root%8):thirdRoot==r.Root%8?thirdStrip:null;WingCell cell;
  return strip!=null&&strip.Cells.TryGetValue(r.Grandchild<0?r.Child:r.Grandchild,out cell)?cell.Button:null;
 }
 void BeginShortcutSettle(params SettleIcon[] entries){
  StopShortcutSettle();foreach(var entry in entries)if(entry.Button!=null&&canvas.Children.Contains(entry.Button))settling.Add(entry);
  if(settling.Count==0)return;settleClock.Restart();RenderShortcutSettle(0);UpdateMicroFrame();
 }
 void RenderShortcutSettle(double p){
  double q=Ease(Clamp(p));foreach(var entry in settling){
   if(!canvas.Children.Contains(entry.Button))continue;
   if(p>=1){entry.Button.RenderTransform=Transform.Identity;continue;}
   double scale=1+.09*Math.Sin(Math.PI*p),tilt=entry.Tilt*(1-q);
   var m=Matrix.Identity;m.Scale(scale,scale);m.Rotate(tilt);m.Translate(entry.Delta.X*(1-q),entry.Delta.Y*(1-q));
   entry.Button.RenderTransformOrigin=new Point(.5,.5);entry.Button.RenderTransform=new MatrixTransform(m);
  }
  if(p>=1)StopShortcutSettle();QueueMask();
 }
 void StopShortcutSettle(){
  foreach(var entry in settling)entry.Button.RenderTransform=Transform.Identity;
  settling.Clear();settleClock.Stop();UpdateMicroFrame();QueueMask();
 }
 void StopShortcutMicroMotion(){
  ClearShortcutHovers();RemoveShortcutGlow();if(draggingItem==null)RemoveShortcutGhost();StopShortcutSettle();
  if(dragTargetButton!=null){ScaleShortcutArt(dragTargetButton,false,false);SetIconHoverInk(dragTargetButton,0);dragTargetButton=null;}
 }
 void PulseDroppedTarget(MoveRef target){
  if(!MicroMotionEnabled)return;var button=ShortcutButtonFor(target);if(button!=null)BeginShortcutSettle(new SettleIcon{Button=button,Tilt=-3});
 }
 Action PrepareShortcutSettle(MoveRef a,MoveRef b,bool control){
  if(!CanTransfer(a,b,control))return null;
  var ab=ShortcutButtonFor(a);var bb=ShortcutButtonFor(b);
  Point from=ab==null?LayoutCenter:ShortcutCenter(ab),to=bb==null?LayoutCenter:ShortcutCenter(bb);
  Branch moved=a.Child<0?null:BranchAt(a);
  Branch displaced=b.Child>=0&&!NestUnderBranch(a,b,control)?BranchAt(b):null;
  return ()=>{
   if(!MicroMotionEnabled&&!testMode)return;
   if(a.Child<0&&b.Child<0&&!control){
    var left=ShortcutButtonFor(a);var right=ShortcutButtonFor(b);
    BeginShortcutSettle(new SettleIcon{Button=left,Delta=left==null?new Vector():to-ShortcutCenter(left),Tilt=-4},
     new SettleIcon{Button=right,Tilt=4});return;
   }
   int dest=b.Root;
   if(a.Child<0&&control&&a.Root<b.Root)dest--;
   if(dest/8!=page||dest%8>=RevealedCount||dest<0||dest>=labels.Count)return;
   if(b.Child<0&&control&&a.Child>=0){PulseDroppedTarget(new MoveRef(dest));return;}
   int child=-1,grand=-1;var list=Links(dest);
   if(moved==null&&list.Count>0)child=list.Count-1;
   else if(moved!=null){child=list.IndexOf(moved);if(child<0)for(int j=0;j<list.Count;j++){int k=list[j].Children.IndexOf(moved);if(k>=0){child=j;grand=k;break;}}}
   if(child<0){PulseDroppedTarget(new MoveRef(dest));return;}
   int root=dest%8;RebuildWingRing(new Dictionary<int,int>{{root,WingOffsetForChild(dest,child)}},root,-1);
   if(grand>=0){ShowThirdWing(root,list[child],grand);if(thirdStrip!=null){FinishWingOpening(thirdStrip);DrawThirdWing(thirdStrip.Target,false);}}
   var target=ShortcutButtonFor(new MoveRef(dest,child,grand));
   if(target!=null){
    var settled=new List<SettleIcon>{new SettleIcon{Button=target,Tilt=4}};
    if(displaced!=null&&a.Root==dest){
     int oldChild=list.IndexOf(displaced),oldGrand=-1;
     if(oldChild<0)for(int j=0;j<list.Count;j++){int k=list[j].Children.IndexOf(displaced);if(k>=0){oldChild=j;oldGrand=k;break;}}
     if(oldChild>=0){var old=ShortcutButtonFor(new MoveRef(dest,oldChild,oldGrand));if(old!=null&&old!=target)settled.Add(new SettleIcon{Button=old,Delta=to-ShortcutCenter(old),Tilt=-4});}
    }
    BeginShortcutSettle(settled.ToArray());
   }
  };
 }
 void TestShortcutMicroMotion(){
  SwitchSettings(false);SetOpen(true);
  try{
   var b=items[0];StartShortcutGlow(b);RenderShortcutGlow(.5);
   Check(glowButton==b&&glowLevel>.5&&ApplyNativeMask()&&NativeIncludes(ShortcutCenter(b)),"hover ring is visible and input transparent");
   RenderShortcutGlow(1);Check(glowButton==null&&!glowClock.IsRunning,"hover pulse ends without idle animation");
   ScaleShortcutArt(b,true,false);Check(((ScaleTransform)((FrameworkElement)((Grid)b.Content).Children[1]).RenderTransform).ScaleX>1,"drag target grows artwork");
   ScaleShortcutArt(b,false,false);
   BeginShortcutGhost(b,true);var pointer=LayoutCenter+new Vector(115,72);UpdateShortcutGhost(pointer);
   Check(shortcutGhost!=null&&!shortcutGhost.IsHitTestVisible&&shortcutGhost.Visibility==Visibility.Visible&&Canvas.GetLeft(shortcutGhost)==pointer.X+12&&Canvas.GetTop(shortcutGhost)==pointer.Y+10,"drag ghost stays offset from cursor and does not intercept input");
   Check(ApplyNativeMask()&&NativeIncludes(new Point(Canvas.GetLeft(shortcutGhost)+shortcutGhost.Width/2,Canvas.GetTop(shortcutGhost)+shortcutGhost.Height/2)),"native region covers the moving drag preview");
   RemoveShortcutGhost();Check(shortcutGhost==null,"drag preview removed on release");
   var a=items[0];var other=items[1];var start=ShortcutCenter(other)-ShortcutCenter(a);
   BeginShortcutSettle(new SettleIcon{Button=a,Delta=start,Tilt=-4},new SettleIcon{Button=other,Delta=-start,Tilt=4});
   Check(Math.Abs(a.RenderTransform.Value.OffsetX-start.X)<.01&&Math.Abs(a.RenderTransform.Value.OffsetY-start.Y)<.01,"swap starts at former icon position");
   RenderShortcutSettle(.5);var offset=new Vector(a.RenderTransform.Value.OffsetX,a.RenderTransform.Value.OffsetY);
   Check(offset.Length>0&&offset.Length<start.Length&&ApplyNativeMask()&&NativeIncludes(ShortcutCenter(a)+offset),"swap travels with native mask");
   RenderShortcutSettle(1);Check(a.RenderTransform.Value.IsIdentity&&other.RenderTransform.Value.IsIdentity&&!settleClock.IsRunning&&!microFrame,"drop settles exactly; frame loop stops");
   // Exercise actual transfer followed by its resolved destination, not merely a standalone transform.
   var first=labels[0];var second=labels[1];var action=PrepareShortcutSettle(new MoveRef(0),new MoveRef(1),false);
   Check(action!=null&&Transfer(new MoveRef(0),new MoveRef(1),false)&&labels[1]==first&&labels[0]==second,"drag model swaps entries");
   action();Check(settling.Count==2&&settling[1].Delta.Length<.001,"successful swap animates displaced shortcut and settles dragged shortcut in place");RenderShortcutSettle(1);
   Transfer(new MoveRef(0),new MoveRef(1),false);
   var one=Links(0);var two=Links(1);var keepOne=one.ToArray();var keepTwo=two.ToArray();
   try{
    one.Clear();two.Clear();var branch=new Branch("Micro A","notepad.exe");var next=new Branch("Micro B","explorer.exe");
    one.Add(branch);two.Add(next);ShowWing(0);
    var transfer=PrepareShortcutSettle(new MoveRef(0,0),new MoveRef(1,0),false);
    Check(transfer!=null&&Transfer(new MoveRef(0,0),new MoveRef(1,0),false)&&two[0]==branch,"nested drag destination is updated");
    transfer();Check(SecondStrip(1)!=null&&settling.Count==1&&settling[0].Button==SecondStrip(1).Cells[0].Button,"nested drag reopens and settles on the relocated shortcut");
    RenderShortcutSettle(1);
   }finally{RemoveWing();one.Clear();one.AddRange(keepOne);two.Clear();two.AddRange(keepTwo);}
  }finally{StopShortcutMicroMotion();Collapse();}
 }
}}
