using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
namespace FrostLineLens {
sealed partial class LensWindow {
 string focusCutoutKey;bool focusCutoutQueued;
 void QueueAllFocusCutouts(){
  if(ManagedWidget){foreach(var slot in fleet){if(slot.Window!=null)slot.Window.QueueFocusCutout();}}
  else QueueFocusCutout();
 }
 void QueueFocusCutout(){
  if(focusLayer==null||focusCutoutQueued)return;focusCutoutQueued=true;
  Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{focusCutoutQueued=false;UpdateFocusCutout();}));
 }
 void AddFocusCutout(List<NativeRect> list){
  if(!IsVisible||exiting)return;
  var b=settingMode?settingDisk:orb;if(b==null||b.ActualWidth<=0||PresentationSource.FromVisual(b)==null)return;
  var center=b.PointToScreen(new System.Windows.Point(b.ActualWidth/2,b.ActualHeight/2));
  var root=PresentationSource.FromVisual(b).CompositionTarget.TransformToDevice;
  double rx=b.ActualWidth*root.M11/2,ry=b.ActualHeight*root.M22/2;
  list.Add(new NativeRect{Left=(int)Math.Floor(center.X-rx)-1,Top=(int)Math.Floor(center.Y-ry)-1,Right=(int)Math.Ceiling(center.X+rx)+1,Bottom=(int)Math.Ceiling(center.Y+ry)+1});
 }
 void UpdateFocusCutout(){
  if(focusLayer==null)return;var holes=new List<NativeRect>();
  if(ManagedWidget){foreach(var slot in fleet)if(slot.Window!=null)slot.Window.AddFocusCutout(holes);}
  else AddFocusCutout(holes);
  ApplyFocusCutout(focusLayer.Handle,focusLayerBounds,holes,ref focusCutoutKey);
 }
 static bool ApplyFocusCutout(IntPtr layer,Rectangle bounds,List<NativeRect> holes,ref string cache){
  var key=new StringBuilder();key.Append(bounds.X).Append(':').Append(bounds.Y).Append(':').Append(bounds.Width).Append(':').Append(bounds.Height);
  foreach(var r in holes)key.Append('/').Append(r.Left).Append(':').Append(r.Top).Append(':').Append(r.Right).Append(':').Append(r.Bottom);
  var value=key.ToString();if(value==cache)return true;
  IntPtr mask=CreateRectRgn(0,0,bounds.Width,bounds.Height);if(mask==IntPtr.Zero)return false;
  try{
   foreach(var r in holes){
    if(r.Right<=bounds.Left||r.Bottom<=bounds.Top||r.Left>=bounds.Right||r.Top>=bounds.Bottom)continue;
    var cut=CreateEllipticRgn(r.Left-bounds.Left,r.Top-bounds.Top,r.Right-bounds.Left,r.Bottom-bounds.Top);
    if(cut==IntPtr.Zero)return false;try{if(CombineRgn(mask,mask,cut,4)==0)return false;}finally{DeleteObject(cut);}
   }
   if(SetWindowRgn(layer,mask,true)==0)return false;
   mask=IntPtr.Zero;cache=value;return true;
  }finally{if(mask!=IntPtr.Zero)DeleteObject(mask);}
 }
}
}