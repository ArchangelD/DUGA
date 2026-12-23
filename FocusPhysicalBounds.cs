using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace FrostLineLens {
sealed partial class LensWindow {
 // Only the native blur HWND uses physical per-monitor coordinates. WPF's
 // application/thread DPI policy and the existing widget layout stay unchanged.
 [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
 [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(ScreenPoint pt,uint flags);
 [StructLayout(LayoutKind.Sequential)] struct FocusMonitorInfo {public int Size;public NativeRect Monitor,Work;public uint Flags;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor,ref FocusMonitorInfo info);
 sealed class FocusPhysicalScope:IDisposable {
  IntPtr previous;
  public bool Enabled{get{return previous!=IntPtr.Zero;}}
  public FocusPhysicalScope(){try{previous=SetThreadDpiAwarenessContext(new IntPtr(-4));if(previous==IntPtr.Zero)previous=SetThreadDpiAwarenessContext(new IntPtr(-3));}catch(EntryPointNotFoundException){previous=IntPtr.Zero;}}
  public void Dispose(){if(previous!=IntPtr.Zero){SetThreadDpiAwarenessContext(previous);previous=IntPtr.Zero;}}
 }
 static bool FocusPhysicalPoint(FrameworkElement element,System.Windows.Point local,out ScreenPoint physical){
  physical=new ScreenPoint();var src=PresentationSource.FromVisual(element) as HwndSource;if(src==null)return false;
  var logical=element.PointToScreen(local);var point=new LightScreenPoint{X=(int)Math.Round(logical.X),Y=(int)Math.Round(logical.Y)};
  try{if(!LogicalToPhysicalPointForPerMonitorDPI(src.Handle,ref point))return false;}catch(EntryPointNotFoundException){return false;}
  physical=new ScreenPoint{X=point.X,Y=point.Y};return true;
 }
 static Rectangle FocusMonitorBounds(ScreenPoint point){
  var monitor=MonitorFromPoint(point,2);var info=new FocusMonitorInfo{Size=Marshal.SizeOf(typeof(FocusMonitorInfo))};
  if(monitor==IntPtr.Zero||!GetMonitorInfo(monitor,ref info))return Rectangle.Empty;
  return Rectangle.FromLTRB(info.Monitor.Left,info.Monitor.Top,info.Monitor.Right,info.Monitor.Bottom);
 }
 static bool FocusWindowMatches(IntPtr hwnd,Rectangle bounds){
  NativeRect actual;return GetWindowRect(hwnd,out actual)&&actual.Left==bounds.Left&&actual.Top==bounds.Top&&actual.Right==bounds.Right&&actual.Bottom==bounds.Bottom;
 }
 static bool FocusLayerMatches(FocusLayerWindow window,Rectangle bounds){
  using(var scope=new FocusPhysicalScope())return scope.Enabled==window.Physical&&FocusWindowMatches(window.Handle,bounds);
 }
 static bool PositionFocusLayer(FocusLayerWindow window,IntPtr widget,Rectangle bounds,uint flags){
  using(var scope=new FocusPhysicalScope()){
   if(scope.Enabled!=window.Physical||!SetWindowPos(window.Handle,widget,bounds.Left,bounds.Top,bounds.Width,bounds.Height,flags))return false;
   return FocusWindowMatches(window.Handle,bounds);
  }
 }
 Rectangle FocusScreenBounds(){
  var logical=canvas.PointToScreen(LayoutCenter);ScreenPoint physical;
  bool converted=FocusPhysicalPoint(canvas,LayoutCenter,out physical);
  using(var scope=new FocusPhysicalScope()){
   if(scope.Enabled)return converted?FocusMonitorBounds(physical):Rectangle.Empty;
   // Older systems without the DPI-context API keep their internally consistent
   // logical coordinates. Never mix a physical monitor with a virtualized HWND.
   return System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)logical.X,(int)logical.Y)).Bounds;
  }
 }
}
}