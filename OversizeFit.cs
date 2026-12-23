using System;
using System.Windows;

namespace FrostLineLens {
sealed partial class LensWindow {
 void FitOversizeLauncher(){
  if(testMode&&!edgeTestArea.HasValue)return;
  if(!settingMode&&activeWing<0){launcherEdgeFactor=1;wingRoomReserve=0;}
  ApplyLayoutDimensions();
 }
 Rect BranchNodeBounds(Point p,Vector ray,double pad,bool caption){
  Rect bounds=new Rect(p.X-pad,p.Y-pad,pad*2,pad*2);
  if(caption){ray.Normalize();bounds.Union(CaptionRect(p,ray));}
  return bounds;
 }
 void KeepOpenedBranchOnScreen(Rect branch){
  // Branch layout adapts to the work area. Only an explicit drag/position command can move the orb.
  QueueMask();
 }
 double QuickRowBottom(){return System.Windows.Controls.Canvas.GetTop(addQuick)+22;}
 static double FitAxis(double first,double last,double lo,double hi){
  if(last-first>=hi-lo)return (lo+hi-first-last)/2;
  if(first<lo)return lo-first;
  return last>hi?hi-last:0;
 }
}}
