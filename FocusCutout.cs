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
  Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{focusCutoutQueued=false;if(focusLayer!=null&&!UpdateFocusCutout()){if(FocusBackdropWanted)SyncFocusBackdrop();else CloseFocusBackdrop();}}));
 }
 bool AddFocusCutout(List<NativeRect> list,bool physical){
  if(!IsVisible||exiting)return true;
  var b=settingMode?settingDisk:orb;if(b==null||b.ActualWidth<=0||PresentationSource.FromVisual(b)==null)return true;
  if(physical){
   ScreenPoint a,z;
   if(!FocusPhysicalPoint(b,new System.Windows.Point(0,0),out a)||!FocusPhysicalPoint(b,new System.Windows.Point(b.ActualWidth,b.ActualHeight),out z))return false;
   list.Add(new NativeRect{Left=a.X-1,Top=a.Y-1,Right=z.X+1,Bottom=z.Y+1});return true;
  }
  var from=b.PointToScreen(new System.Windows.Point(0,0));var to=b.PointToScreen(new System.Windows.Point(b.ActualWidth,b.ActualHeight));
  list.Add(new NativeRect{Left=(int)Math.Floor(from.X)-1,Top=(int)Math.Floor(from.Y)-1,Right=(int)Math.Ceiling(to.X)+1,Bottom=(int)Math.Ceiling(to.Y)+1});return true;
 }
 bool UpdateFocusCutout(){
  if(focusLayer==null)return true;var holes=new List<NativeRect>();
  if(ManagedWidget){foreach(var slot in fleet)if(slot.Window!=null&&!slot.Window.AddFocusCutout(holes,focusLayer.Physical))return false;}
  else if(!AddFocusCutout(holes,focusLayer.Physical))return false;
  using(var scope=new FocusPhysicalScope()){
   return scope.Enabled==focusLayer.Physical&&FocusWindowMatches(focusLayer.Handle,focusLayerBounds)&&ApplyFocusCutout(focusLayer.Handle,focusLayerBounds,holes,ref focusCutoutKey);
  }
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