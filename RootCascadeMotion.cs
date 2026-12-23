using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace FrostLineLens {
sealed partial class LensWindow {
 bool rootCustomVisuals;
 static readonly int[] RootWaveOrder={0,2,4,6,7,1,3,5};
 // All these transforms are temporary. Saved positions and the native layout remain exact.
 static void AnimatePathAbout(Path path,Point center,double scale,double angle){
  var local=new Point(center.X-Coord(Canvas.GetLeft(path)),center.Y-Coord(Canvas.GetTop(path)));
  path.RenderTransformOrigin=new Point(0,0);
  path.RenderTransform=new MatrixTransform(MotionMatrix(local,scale,angle));
 }
 static Matrix MotionMatrix(Point hub,double scale,double angle){
  var matrix=Matrix.Identity;
  matrix.ScaleAt(scale,scale,hub.X,hub.Y);
  matrix.RotateAt(angle,hub.X,hub.Y);
  return matrix;
 }
 static void MoveVisual(FrameworkElement visual,Vector delta,double scale=1,bool blur=false,double blurRadius=0){
  if(visual==null)return;
  visual.RenderTransformOrigin=new Point(.5,.5);
  var matrix=Matrix.Identity;matrix.Scale(scale,scale);matrix.Translate(delta.X,delta.Y);
  visual.RenderTransform=new MatrixTransform(matrix);
  if(blur){
   var fx=visual.Effect as BlurEffect;if(fx==null){fx=new BlurEffect{RenderingBias=RenderingBias.Performance};visual.Effect=fx;}
   fx.Radius=blurRadius;
  }
 }
 static void ResetMotionVisual(FrameworkElement visual,bool effect=false){
  if(visual==null)return;
  visual.RenderTransform=Transform.Identity;
  if(effect&&visual.Effect is BlurEffect)visual.Effect=null;
 }
 void ResetRootCustomMotion(){
  if(!rootCustomVisuals)return;
  for(int i=0;i<items.Length;i++){
   ResetMotionVisual(wires[i]);ResetMotionVisual(items[i],true);
   ResetMotionVisual(tips[i]);if(i<SettingCount)ResetMotionVisual(settingCaptions[i]);
  }
  rootCustomVisuals=false;
 }
 void RenderRootCustomOpening(WingMotionStyle style,double main,double extra){
  if(style==WingMotionStyle.Standard)return;
  var hub=LayoutCenter;
  for(int i=0;i<items.Length;i++){
   if(i>=RevealedCount)continue;
   double p=Clamp(i<4||settingMode?main:extra);
   if(p>=1)continue;
   rootCustomVisuals=true;
   bool wave=style==WingMotionStyle.Wave,glass=style==WingMotionStyle.Glass,fan=style==WingMotionStyle.Fan;
   double q=Ease(p),scale=glass?.82+.18*q:fan?.91+.09*q:1;
   double angle=fan?(i%2==0?1:-1)*33*(1-q):0;
   double delay=wave?RootWaveOrder[i]*.026:0;
   double rail=wave?Ease(Clamp((p-delay)/.58)):Ease(Clamp(p/.72));
   double lit=wave?Ease(Clamp((p-delay-.37)/.42)):Ease(Clamp((p-.07)/.83));
   wires[i].StrokeDashOffset=spans[i]*(1-rail);
   wires[i].Opacity=rail<=0?0:BrightWhiteActive?1:.84-.39*lit;
   items[i].Opacity=lit;tips[i].Opacity=BrightWhiteActive?lit:RevealTip(lit);
   items[i].IsHitTestVisible=items[i].IsTabStop=false;
   if(i<SettingCount&&settingCaptions[i]!=null)settingCaptions[i].Opacity=lit;
   if(wave)continue;
   var transform=MotionMatrix(hub,scale,angle);
   AnimatePathAbout(wires[i],hub,scale,angle);
   var at=centers[i];var delta=transform.Transform(at)-at;
   var tipAt=new Point(Coord(Canvas.GetLeft(tips[i]))+tips[i].Width/2,Coord(Canvas.GetTop(tips[i]))+tips[i].Height/2);
   MoveVisual(tips[i],transform.Transform(tipAt)-tipAt,scale);
   MoveVisual(items[i],delta,glass?scale:1,glass,3*(1-q));
   if(i<SettingCount)MoveVisual(settingCaptions[i],delta);
  }
 }
 void ResetCascadeCustomVisuals(SettingLayer layer){
  foreach(var rail in layer.Rails)ResetMotionVisual(rail.Path);
  foreach(var n in layer.Nodes){
   ResetMotionVisual(n.Stem.Path);ResetMotionVisual(n.Button,true);
   ResetMotionVisual(n.Tip);ResetMotionVisual(n.Label);ResetMotionVisual(n.Tip.Tag as FrameworkElement);
  }
 }
 void RenderCascadeCustomOpening(SettingLayer layer,double p,bool enable){
  if(layer.Style==WingMotionStyle.Standard)return;
  p=Clamp(p);
  if(p>=1){ResetCascadeCustomVisuals(layer);return;}
  bool wave=layer.Style==WingMotionStyle.Wave,fan=layer.Style==WingMotionStyle.Fan,glass=layer.Style==WingMotionStyle.Glass;
  double q=Ease(p),scale=glass?.82+.18*q:fan?.91+.09*q:1;
  double span=0;
  foreach(var n in layer.Nodes)span=Math.Max(span,Math.Abs(MotionAngle(layer.Axis,n.Center-layer.Hub)));
  span=Math.Max(1,span);
  for(int j=0;j<layer.Rails.Length;j++){
   var rail=layer.Rails[j];
   double travel=wave?Ease(Clamp(p/.56)):Ease(Clamp(p/.76));
   rail.Path.StrokeDashOffset=rail.Span*(1-travel);rail.Path.Opacity=rail.Level*Clamp(p*9);
   if(!wave){
    // Circle fragments rotate inward as they unfurl, then settle on the original arc.
    int side=layer.Rails.Length==2?(j==0?-1:1):(j%2==0?-1:1);
    AnimatePathAbout(rail.Path,layer.Hub,scale,fan?-side*24*(1-q):0);
   }
  }
  foreach(var n in layer.Nodes){
   double bearing=MotionAngle(layer.Axis,n.Center-layer.Hub),dist=Math.Abs(bearing)/span;
   double delay=wave?dist*.22:dist*.10;
   double stem=Ease(Clamp((p-delay)/(wave?.40:.70)));
   double lit=Ease(Clamp((p-delay-.20)/(wave?.44:.62)));
   n.Stem.Path.StrokeDashOffset=n.Stem.Span*(1-stem);
   n.Stem.Path.Opacity=n.Stem.Level*Clamp(stem*3);
   n.Button.Opacity=n.Label.Opacity=lit;n.Tip.Opacity=BrightWhiteActive?lit:RevealTip(lit);
   n.Button.IsHitTestVisible=n.Button.IsTabStop=false;n.Label.IsHitTestVisible=false;
   var swatch=n.Tip.Tag as FrameworkElement;if(swatch!=null)swatch.Opacity=lit;
   if(wave)continue;
   double angle=fan?-bearing*(1-q)*.65:0;
   var transform=MotionMatrix(layer.Hub,scale,angle);
   AnimatePathAbout(n.Stem.Path,layer.Hub,scale,angle);
   var delta=transform.Transform(n.Center)-n.Center;
   var tipAt=new Point(Coord(Canvas.GetLeft(n.Tip))+n.Tip.Width/2,Coord(Canvas.GetTop(n.Tip))+n.Tip.Height/2);
   MoveVisual(n.Tip,transform.Transform(tipAt)-tipAt,scale);
   MoveVisual(n.Button,delta,glass?scale:1,glass,3*(1-q));
   MoveVisual(n.Label,delta);MoveVisual(swatch,delta);
  }
 }
 void TestRootAndCascadeMotion(){
  var saved=motionStyle;
  try{
   Collapse();SetOpen(true);
   for(int i=1;i<=3;i++){
    var style=(WingMotionStyle)i;RenderMotion(.42,.42);RenderRootCustomOpening(style,.42,.42);
    Check(items[0].Opacity>0&&!items[0].IsHitTestVisible,"root custom motion gates interactive controls");
    if(style==WingMotionStyle.Fan)Check(!items[0].RenderTransform.Value.IsIdentity,"fan moves root icons");
    if(style==WingMotionStyle.Glass)Check(items[0].Effect is BlurEffect,"glass blurs root icons");
    Check(ApplyNativeMask(),"root motion native region");
    var delta=items[0].RenderTransform.Transform(new Point(0,0));Check(NativeIncludes(centers[0]+new Vector(delta.X,delta.Y)),"native region tracks transformed root icon");
    RenderMotion(1,1);
    Check(items[0].RenderTransform.Value.IsIdentity&&items[0].Effect==null&&items[0].Opacity==1&&items[0].IsHitTestVisible,"root animation settles and restores input");
   }
   SwitchSettings(true);
   for(int i=1;i<=3;i++){
    RenderMotion(.55);RenderRootCustomOpening((WingMotionStyle)i,.55,0);
    Check(ApplyNativeMask()&&!items[4].IsHitTestVisible,"settings main ring uses selected custom motion");
    RenderMotion(1);Check(items[4].IsHitTestVisible&&items[4].RenderTransform.Value.IsIdentity,"settings main ring settles and restores input");
   }
   items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   var layer=cascade[0];var node=layer.Nodes[layer.Nodes.Length/2];
   for(int i=1;i<=3;i++){
    var style=(WingMotionStyle)i;layer.Style=style;RenderCascadeOpen(layer,RevealDuration*.42);
    Check(!node.Button.IsHitTestVisible&&node.Button.Opacity>0,"settings motion gates interactive controls");
    if(style==WingMotionStyle.Fan)Check(!node.Button.RenderTransform.Value.IsIdentity,"fan moves setting icons");
    if(style==WingMotionStyle.Glass)Check(node.Button.Effect is BlurEffect,"glass blurs setting icons");
    Check(ApplyNativeMask(),"settings custom native region");
    var delta=node.Button.RenderTransform.Transform(new Point(0,0));Check(NativeIncludes(node.Center+new Vector(delta.X,delta.Y)),"native region tracks transformed settings icon");
    RenderCascadeOpen(layer,RevealDuration);
    Check(node.Button.RenderTransform.Value.IsIdentity&&node.Button.Effect==null&&node.Button.Opacity==1&&node.Button.IsHitTestVisible,"settings animation settles and restores input");
   }
   layer.Style=WingMotionStyle.Standard;
  }finally{SwitchSettings(false);Collapse();motionStyle=saved;RefreshPage();}
 }
}}

