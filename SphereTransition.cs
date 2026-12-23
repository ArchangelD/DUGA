using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FrostLineLens {
sealed partial class LensWindow {
 const double SettingsGrowTime=380,SettingsArcDelay=145,SettingsShrinkTime=295;
 readonly Stopwatch sphereClock=new Stopwatch();
 readonly ScaleTransform sphereScale=new ScaleTransform();
 Button sphereMorphDisk;
 double sphereMorphFrom;

 double VisibleSphereWidth(Button disk){
  return disk.Width*(disk==sphereMorphDisk?sphereScale.ScaleX:1);
 }
 void StartSphereMorph(double from,bool manual){
  sphereMorphDisk=settingMode?settingDisk:orb;
  sphereMorphFrom=from;
  sphereMorphDisk.RenderTransformOrigin=new Point(.5,.5);
  sphereMorphDisk.RenderTransform=sphereScale;
  RenderSphereMorph(0);
  if(manual)return;
  sphereClock.Restart();
  CompositionTarget.Rendering+=OnSphereFrame;
 }
 // Hold the center still: first grow the lens, then let the arc trace and icons catch up.
 void RenderSphereMorph(double ms){
  double t=Clamp(ms/(settingMode?SettingsGrowTime:SettingsShrinkTime));
  t=t*t*(3-2*t);
  double ratio=1+(sphereMorphFrom/sphereMorphDisk.Width-1)*(1-t);
  sphereScale.ScaleX=sphereScale.ScaleY=ratio;
  if(settingMode){
   RenderMotion(Clamp((ms-SettingsArcDelay)/RevealDuration));
   if(UseCustomWingMotion)RenderRootCustomOpening(motionStyle,phase,extraPhase);
   double back=Clamp((ms-225)/150);
   backQuick.Opacity=back;backQuick.IsHitTestVisible=back>=.7;backQuick.IsTabStop=back>=.7;
  }
  QueueMask();
 }
 void OnSphereFrame(object sender,EventArgs e){
  double ms=sphereClock.Elapsed.TotalMilliseconds;
  RenderSphereMorph(ms);
  if(ms>=(settingMode?SettingsArcDelay+RevealDuration:SettingsShrinkTime)){
   StopSphereMorph();QueueMask();
  }
 }
 void StopSphereMorph(){
  if(sphereMorphDisk==null)return;
  CompositionTarget.Rendering-=OnSphereFrame;
  sphereClock.Stop();
  sphereMorphDisk.RenderTransform=Transform.Identity;
  sphereMorphDisk=null;
  backQuick.Opacity=1;backQuick.IsHitTestVisible=true;backQuick.IsTabStop=true;
 }
 void TestSphereMorph(){
  SwitchSettings(false);
  double small=orb.Width,large=settingDisk.Width;
  var center=LayoutCenter;
  SwitchSettings(true,true);
  Check(sphereMorphDisk==settingDisk&&orb.Visibility==Visibility.Collapsed&&Math.Abs(VisibleSphereWidth(settingDisk)-small)<.01,"settings starts at the old diameter with one visible lens");
  Check(wires[0].Opacity==0&&items[0].Opacity==0&&backQuick.Opacity==0,"settings waits for the sphere before drawing the ring");
  var edge=center+new Vector((small+large)/4,0);
  Check(ApplyNativeMask()&&!NativeIncludes(edge),"native mask starts at launcher diameter");
  RenderSphereMorph(130);
  double early=VisibleSphereWidth(settingDisk);
  Check(early>small&&early<large&&wires[0].Opacity==0,"sphere grows visibly before the ring");
  SwitchSettings(false,true);
  Check(settingDisk.Visibility==Visibility.Collapsed&&Math.Abs(VisibleSphereWidth(orb)-early)<.01,"early reverse starts at the displayed diameter, without a jump");
  RenderSphereMorph(120);
  Check(VisibleSphereWidth(orb)>small&&VisibleSphereWidth(orb)<early,"reverse shrinks the same centered sphere");
  RenderSphereMorph(SettingsShrinkTime);
  StopSphereMorph();
  Check(!open&&Math.Abs(VisibleSphereWidth(orb)-small)<.01&&orb.Visibility==Visibility.Visible,"reverse ends on the collapsed launcher");
  SwitchSettings(true,true);
  RenderSphereMorph(260);
  Check(wires[0].Opacity>0&&items[0].Opacity==0&&VisibleSphereWidth(settingDisk)>early,"arc traces while the sphere finishes growing");
  RenderSphereMorph(SettingsArcDelay+RevealDuration);
  StopSphereMorph();
  Check(settingDisk.Visibility==Visibility.Visible&&orb.Visibility==Visibility.Collapsed&&VisibleSphereWidth(settingDisk)==large&&items[0].IsHitTestVisible,"settings ends with one large sphere and working buttons");
  Check(Math.Abs(Canvas.GetLeft(settingDisk)+large/2-center.X)<.01&&Math.Abs(Canvas.GetTop(settingDisk)+large/2-center.Y)<.01,"sphere center stays fixed");
  Check(ApplyNativeMask()&&NativeIncludes(edge),"native mask includes the expanded rim");
 }
}}
