using System;
using System.Windows;

namespace FrostLineLens {
sealed partial class LensWindow {
 void FitOversizeLauncher(){
  if(testMode||!IsLoaded||(orbDiameter<=78&&layoutSize[1]<=52&&layoutSize[3]<=38&&layoutSize[2]<=90))return;
  var area=CascadeBounds();if(area.IsEmpty)return;
  double sphere=settingMode?settingDisk.Width:orb.Width;var visible=new Rect(LayoutCenter.X-sphere/2,LayoutCenter.Y-sphere/2,sphere,sphere);
  for(int i=0;i<(settingMode||moreOpen?VisibleCount:Math.Min(VisibleCount,4));i++){
   double d=items[i].Width;
   visible.Union(new Rect(centers[i].X-d/2,centers[i].Y-d/2,d,d));
  }
  if(settingMode)visible.Inflate(0,20);else visible.Union(new Rect(96,QuickRowBottom(),80,17));
  double x=FitAxis(visible.Left,visible.Right,area.Left,area.Right);
  double y=FitAxis(visible.Top,visible.Bottom,area.Top,area.Bottom);
  if(Math.Abs(x)>.5)Left+=x;
  if(Math.Abs(y)>.5)Top+=y;
 }
 Rect BranchNodeBounds(Point p,Vector ray,double pad,bool caption){
  Rect bounds=new Rect(p.X-pad,p.Y-pad,pad*2,pad*2);
  if(caption){ray.Normalize();bounds.Union(CaptionRect(p,ray));}
  return bounds;
 }
 void KeepOpenedBranchOnScreen(Rect branch){
  if(testMode||!IsLoaded||branch.IsEmpty)return;
  var area=CascadeBounds();if(area.IsEmpty||area.Contains(branch))return;
  branch.Union(new Rect(LayoutCenter.X-orb.Width/2,LayoutCenter.Y-orb.Height/2,orb.Width,orb.Height));
  Left+=FitAxis(branch.Left,branch.Right,area.Left,area.Right);
  Top+=FitAxis(branch.Top,branch.Bottom,area.Top,area.Bottom);
 }
 double QuickRowBottom(){return System.Windows.Controls.Canvas.GetTop(addQuick)+22;}
 static double FitAxis(double first,double last,double lo,double hi){
  if(last-first>=hi-lo)return (lo+hi-first-last)/2;
  if(first<lo)return lo-first;
  return last>hi?hi-last:0;
 }
}}
