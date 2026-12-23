using System.Linq;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
namespace FrostLineLens {
sealed partial class LensWindow {
 const int NoActivate=0x08000000, ToolWindow=0x80, AppWindow=0x40000, ExStyle=-20, MouseActivate=0x0021;
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetWindowExStyle(IntPtr hwnd,int index);
 [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetWindowExStyle(IntPtr hwnd,int index,int style);
 [DllImport("user32.dll",EntryPoint="SendMessageW")] static extern IntPtr SendWindowMessage(IntPtr hwnd,int message,IntPtr wp,IntPtr lp);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
 void ConfigurePassiveWindow(IntPtr hwnd){
  int current=GetWindowExStyle(hwnd,ExStyle);
  // WPF ShowActivated=false keeps startup passive. Do not retain WS_EX_NOACTIVATE:
  // intentional activation should use the normal Windows foreground path.
  int desired=(current|ToolWindow)&~(NoActivate|AppWindow);
  if(current==desired)return;
  SetWindowExStyle(hwnd,ExStyle,desired);
  SetWindowPos(hwnd,IntPtr.Zero,0,0,0,0,0x37);
 }
 void VerifyPassiveWindow(IntPtr hwnd){
  int flags=GetWindowExStyle(hwnd,ExStyle);
  Check((flags&(NoActivate|ToolWindow|AppWindow))==ToolWindow,"window can activate explicitly without appearing in task switch");
  Check(SendWindowMessage(hwnd,MouseActivate,hwnd,new IntPtr(0x02010001)).ToInt64()==1&&SendWindowMessage(hwnd,MouseActivate,hwnd,new IntPtr(0x02040001)).ToInt64()==1,"explicit left and right clicks use ordinary activation and are delivered");
  Check(SendWindowMessage(hwnd,MouseActivate,hwnd,new IntPtr(0x02000001)).ToInt64()==3&&SendWindowMessage(hwnd,MouseActivate,hwnd,new IntPtr(0x02070001)).ToInt64()==3,"hover and middle-click remain passive");
 }
 const int NativeTopmost=8, KeepSizePositionAndFocus=0x13;
 static readonly IntPtr AboveNormal=new IntPtr(-1), OrdinaryZOrder=new IntPtr(-2);
 const uint PreviousWindow=3;
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd,uint relation);
 [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder name,int size);
 [StructLayout(LayoutKind.Sequential)] struct NativeRect {
  public int Left,Top,Right,Bottom;
  public bool Contains(ScreenPoint pt){return pt.X>=Left&&pt.X<Right&&pt.Y>=Top&&pt.Y<Bottom;}
 }
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out NativeRect bounds);
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd,out NativeRect bounds);
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
 [StructLayout(LayoutKind.Sequential)] struct MinMaxInfo {
  public ScreenPoint Reserved,MaxSize,MaxPosition,MinTrack,MaxTrack;
 }
 Size CanvasPixels(IntPtr hwnd){
  var src=HwndSource.FromHwnd(hwnd);
  var dpi=src==null||src.CompositionTarget==null
    ?new Matrix(GetDpiForWindow(hwnd)/96.0,0,0,GetDpiForWindow(hwnd)/96.0,0,0)
    :src.CompositionTarget.TransformToDevice;
  return new Size(Math.Ceiling(FullW*(dpi.M11>0?dpi.M11:1)),Math.Ceiling(FullH*(dpi.M22>0?dpi.M22:1)));
 }
 void FitNativeCanvas(IntPtr hwnd){
  if(hwnd==IntPtr.Zero||WindowState==WindowState.Minimized)return;
  var size=CanvasPixels(hwnd);NativeRect r;
  if(GetClientRect(hwnd,out r)&&r.Right-r.Left>=size.Width-1&&r.Bottom-r.Top>=size.Height-1)return;
  SetWindowPos(hwnd,IntPtr.Zero,0,0,(int)size.Width,(int)size.Height,0x216);
 }
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 readonly DispatcherTimer hazeTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(85)};
 readonly System.Text.StringBuilder hazeClassBuffer=new System.Text.StringBuilder(256);
 bool hazeLifted;IntPtr hazePrevious,hazeAnchor,hazeFocusHook,hazeObjectHook;
 readonly HashSet<IntPtr> hazePassed=new HashSet<IntPtr>();
 delegate void HazeEvent(IntPtr hook,uint type,IntPtr hwnd,int obj,int child,uint thread,uint ms);
 HazeEvent hazeCallback;
 [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,HazeEvent callback,uint process,uint thread,uint flags);
 [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
 [DllImport("gdi32.dll")]static extern bool RectInRegion(IntPtr region,ref NativeRect rect);
 static bool IsFocusHazeLayer(string name){
  return name=="FocusHaze.Overlay"||name=="FocusHaze.TransitionOverlay"||name.StartsWith("FocusHaze.Overlay.",StringComparison.Ordinal)||name.StartsWith("FocusHaze.TransitionOverlay.",StringComparison.Ordinal);
 }
 bool KnownHaze(IntPtr h){return GetClassName(h,hazeClassBuffer,hazeClassBuffer.Capacity)>0&&IsFocusHazeLayer(hazeClassBuffer.ToString());}
 static bool Intersection(NativeRect a,NativeRect b,out NativeRect r){
  r=new NativeRect{Left=Math.Max(a.Left,b.Left),Top=Math.Max(a.Top,b.Top),Right=Math.Min(a.Right,b.Right),Bottom=Math.Min(a.Bottom,b.Bottom)};
  return r.Right>r.Left&&r.Bottom>r.Top;
 }
 static bool CoversArea(IntPtr h,NativeRect screen){
  NativeRect wr,cut;if(!IsWindowVisible(h)||!GetWindowRect(h,out wr)||!Intersection(wr,screen,out cut))return false;
  IntPtr reg=CreateRectRgn(0,0,0,0);if(reg==IntPtr.Zero)return true;
  try{
   if(GetWindowRgn(h,reg)==0)return true;
   cut.Left-=wr.Left;cut.Right-=wr.Left;cut.Top-=wr.Top;cut.Bottom-=wr.Top;
   return RectInRegion(reg,ref cut);
  }finally{DeleteObject(reg);}
 }
 bool BlocksWidget(IntPtr h,IntPtr window){
  NativeRect r;return IsWindowVisible(h)&&GetWindowRect(h,out r)&&CoversArea(window,r);
 }
 void HookFocusHazeInteraction(){
  hazeTimer.Tick+=(s,e)=>{hazeTimer.Stop();TryLiftFromHaze();};
  Loaded+=(s,e)=>{
   hazeCallback=(hook,type,h,obj,child,thread,ms)=>{
    if(h==IntPtr.Zero||child!=0||obj!=0)return;
    if(type==3||h==hazeAnchor||hazePassed.Contains(h)||((type==0x8002||type==0x8004||type==0x800B)&&KnownHaze(h)))QueueHazeCheck();
   };
   // Only z-order/visibility changes. No keyboard hooks, window contents, screenshots
   // or constant foreground polling. No app is activated by these notifications.
   hazeFocusHook=SetWinEventHook(3,3,IntPtr.Zero,hazeCallback,0,0,2);
   hazeObjectHook=SetWinEventHook(0x8000,0x800B,IntPtr.Zero,hazeCallback,0,0,2);
   QueueHazeCheck();
  };
  MouseEnter+=(s,e)=>QueueHazeCheck();Activated+=(s,e)=>QueueHazeCheck();Deactivated+=(s,e)=>QueueHazeCheck();
  LocationChanged+=(s,e)=>QueueHazeCheck();IsVisibleChanged+=(s,e)=>QueueHazeCheck();
  Closed+=(s,e)=>{hazeTimer.Stop();if(hazeFocusHook!=IntPtr.Zero)UnhookWinEvent(hazeFocusHook);if(hazeObjectHook!=IntPtr.Zero)UnhookWinEvent(hazeObjectHook);hazeFocusHook=hazeObjectHook=IntPtr.Zero;};
 }
 void QueueHazeCheck(){if(IsLoaded&&IsVisible&&!exiting&&!hazeTimer.IsEnabled)hazeTimer.Start();}
 void TryLiftFromHaze(){
  if(!IsVisible||exiting)return;var hwnd=new WindowInteropHelper(this).Handle;if(hwnd==IntPtr.Zero)return;
  if(Topmost||IsLauncherForeground()){ForgetHaze();return;}
  var button=settingMode?settingDisk:orb;if(button==null||PresentationSource.FromVisual(button)==null)return;
  var a=button.PointToScreen(new Point(0,0));var b=button.PointToScreen(new Point(button.ActualWidth,button.ActualHeight));
  ProtectFromHaze(hwnd,new NativeRect{Left=(int)Math.Floor(a.X),Top=(int)Math.Floor(a.Y),Right=(int)Math.Ceiling(b.X),Bottom=(int)Math.Ceiling(b.Y)});
 }
 void ProtectFromHaze(IntPtr hwnd,NativeRect orbArea){
  if(Topmost||(GetWindowExStyle(hwnd,ExStyle)&NativeTopmost)!=0)return;
  if(hazeLifted){
   foreach(IntPtr w in hazePassed)if(IsWindow(w)&&BlocksWidget(w,hwnd)){RestoreHazeOrder(hwnd);return;}
   if(!IsWindow(hazeAnchor)||!CoversArea(hazeAnchor,orbArea))RestoreHazeOrder(hwnd);
  }
  var previous=GetWindow(hwnd,PreviousWindow);var seen=new List<IntPtr>();int count=0;
  IntPtr candidate=IntPtr.Zero;
  for(var h=previous;h!=IntPtr.Zero&&++count<=256;h=GetWindow(h,PreviousWindow)){
   if(!IsWindowVisible(h))continue;
   if((GetWindowExStyle(h,ExStyle)&NativeTopmost)!=0)break; // never enter the topmost band
   if(KnownHaze(h)){
    if(CoversArea(h,orbArea))candidate=h;continue;
   }
   if(candidate!=IntPtr.Zero||BlocksWidget(h,hwnd))break;
   seen.Add(h);
  }
  if(candidate==IntPtr.Zero)return;
  var above=GetWindow(candidate,PreviousWindow);
  if(above!=IntPtr.Zero&&(GetWindowExStyle(above,ExStyle)&NativeTopmost)!=0)above=IntPtr.Zero; // ordinary HWND_TOP
  if(SetWindowPos(hwnd,above,0,0,0,0,KeepSizePositionAndFocus|0x200)){
   if(!hazeLifted)hazePrevious=previous;foreach(IntPtr w in seen)hazePassed.Add(w);
   hazeAnchor=candidate;hazeLifted=true;
  }
 }
 void ForgetHaze(){hazeLifted=false;hazePrevious=hazeAnchor=IntPtr.Zero;hazePassed.Clear();}
 void EndHazeLiftForActivation(IntPtr hwnd){if(hazeLifted)ForgetHaze();}
 void RestoreHazeOrder(IntPtr hwnd){
  if(!hazeLifted)return;var prev=hazePrevious;ForgetHaze();
  if(!Topmost&&hwnd!=IntPtr.Zero&&prev!=IntPtr.Zero&&IsWindow(prev)&&(GetWindowExStyle(prev,ExStyle)&NativeTopmost)==0)
    SetWindowPos(hwnd,prev,0,0,0,0,KeepSizePositionAndFocus|0x200);
 }
 bool nativeMaskQueued,nativeMaskTest;
 [StructLayout(LayoutKind.Sequential)] struct MaskPoint {public int X,Y; public MaskPoint(int x,int y){X=x;Y=y;}}
 [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int x1,int y1,int x2,int y2);
 [DllImport("gdi32.dll")] static extern IntPtr CreateEllipticRgn(int x1,int y1,int x2,int y2);
 [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int x1,int y1,int x2,int y2,int w,int h);
 [DllImport("gdi32.dll")] static extern IntPtr CreatePolygonRgn(MaskPoint[] points,int count,int mode);
 [DllImport("gdi32.dll")] static extern int CombineRgn(IntPtr d,IntPtr a,IntPtr b,int mode);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
 [DllImport("gdi32.dll")] static extern bool PtInRegion(IntPtr h,int x,int y);
 [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h,IntPtr r,bool repaint);
 [DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr h,IntPtr r);
 IntPtr MaskHook(IntPtr hwnd,int message,IntPtr wparam,IntPtr lparam,ref bool handled){
  if(message==0x0312&&wparam.ToInt64()==ShortcutSearchHotkeyId){handled=true;Dispatcher.BeginInvoke(new Action(()=>{var w=IsFleetHost?PreferredWidget():this;if(w!=null){if(w.ManagedWidget)w.SetWidgetHidden(false);w.ShowShortcutSearch();}}));return IntPtr.Zero;}
  if(message==0x0312&&wparam.ToInt64()==RevealHotkeyId){handled=true;var w=IsFleetHost?PreferredWidget(true):this;if(w!=null)w.ToggleLauncherFromHotkey();return IntPtr.Zero;}
  if(message==0x00FF){if(IsFleetHost)DispatchFleetRawInput(lparam);else if(!ManagedWidget&&(trackedPopup!=null||settingMode||CommandsOpen||FocusBackdropReceivesOutsideClick))OnPopupInput(lparam);}
  if(message==MouseActivate){
   int result=MouseActivationResult(lparam);
   if(result==1)EndHazeLiftForActivation(hwnd);
   handled=true;return new IntPtr(result);
  }
  if(message==0x0024&&lparam!=IntPtr.Zero){
   var info=(MinMaxInfo)Marshal.PtrToStructure(lparam,typeof(MinMaxInfo));
   var size=CanvasPixels(hwnd);
   info.MaxTrack.X=Math.Max(info.MaxTrack.X,(int)size.Width);
   info.MaxTrack.Y=Math.Max(info.MaxTrack.Y,(int)size.Height);
   Marshal.StructureToPtr(info,lparam,false);
  }
  if(message==0x02E0&&!testMode)Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>FitNativeCanvas(hwnd)));
  if(message==0x007e&&!testMode)Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(SyncFocusBackdrop));
  if(message==0x02E0||message==0x0006)QueueMask();
  return IntPtr.Zero;
 }
 void QueueMask(){
  if((testMode&&!nativeMaskTest)||nativeMaskQueued||Dispatcher.HasShutdownStarted)return;
  nativeMaskQueued=true;
  Dispatcher.BeginInvoke(DispatcherPriority.Render,new Action(()=>{nativeMaskQueued=false;ApplyNativeMask();}));
 }
 static void Grow(IntPtr region,IntPtr piece){
  if(piece==IntPtr.Zero)return;
  try{CombineRgn(region,region,piece,2);}finally{DeleteObject(piece);}
 }
 static double Coord(double c){return double.IsNaN(c)?0:c;}
 void MaskControl(IntPtr region,FrameworkElement visual,Matrix dpi,bool round){
  if(visual==null||visual.Visibility!=Visibility.Visible)return;
  double boxW=visual.Width,boxH=visual.Height,x=Coord(Canvas.GetLeft(visual))+FrameX,y=Coord(Canvas.GetTop(visual))+FrameY;
  if(double.IsNaN(boxW)||double.IsNaN(boxH)){visual.Measure(new Size(220,65));boxW=visual.DesiredSize.Width;boxH=visual.DesiredSize.Height;}
  if(visual==sphereMorphDisk){
   double scale=sphereScale.ScaleX;
   x+=boxW*(1-scale)/2;y+=boxH*(1-scale)/2;
   boxW*=scale;boxH*=scale;
  }
  if(boxW<=0||boxH<=0)return;
  if(visual!=sphereMorphDisk&&visual.RenderTransform!=null&&!visual.RenderTransform.Value.IsIdentity){
   var origin=new Point(boxW*visual.RenderTransformOrigin.X,boxH*visual.RenderTransformOrigin.Y);
   var bounds=visual.RenderTransform.TransformBounds(new Rect(-origin.X,-origin.Y,boxW,boxH));
   x+=origin.X+bounds.X;y+=origin.Y+bounds.Y;boxW=bounds.Width;boxH=bounds.Height;
  }
  // Preserve the subpixel halo of thin icon plates at both Windows DPI modes.
  // The actual painted/clickable circle is unchanged; transparent fringe remains transparent.
  bool aaPlate=visual is Button&&((Button)visual).Content is IconPlateGrid;
  double bleed=visual.Effect is System.Windows.Media.Effects.BlurEffect?4.6:aaPlate?2.6:1.6;
  var a=dpi.Transform(new Point(x-bleed,y-bleed));var b=dpi.Transform(new Point(x+boxW+bleed,y+boxH+bleed));
  int x1=(int)Math.Floor(a.X),y1=(int)Math.Floor(a.Y),x2=(int)Math.Ceiling(b.X),y2=(int)Math.Ceiling(b.Y);
  Grow(region,round?CreateEllipticRgn(x1,y1,x2,y2):visual is TextBlock?CreateRectRgn(x1,y1,x2,y2):CreateRoundRectRgn(x1,y1,x2,y2,(int)(8*dpi.M11),(int)(8*dpi.M22)));
 }
 // The union on the HWND still follows every transformed path. Do not flatten its
 // same frozen silhouette or intersect the collision clip anew on each opening frame.
 sealed class RailMaskShape{internal Geometry Data,Clip;internal bool Grab;internal Point[][] Pieces;}
 readonly System.Runtime.CompilerServices.ConditionalWeakTable<System.Windows.Shapes.Path,RailMaskShape> railMasks=new System.Runtime.CompilerServices.ConditionalWeakTable<System.Windows.Shapes.Path,RailMaskShape>();
 static Point[][] FlattenMaskPath(System.Windows.Shapes.Path path,bool grab){
  Geometry silhouette=grab?path.Data:path.Data.GetWidenedPathGeometry(new Pen(Brushes.Black,4));
  if(!grab&&path.Clip!=null)silhouette=new CombinedGeometry(GeometryCombineMode.Intersect,silhouette,path.Clip);
  var geometry=silhouette.GetFlattenedPathGeometry();var result=new List<Point[]>();
  var trans=geometry.Transform==null?Matrix.Identity:geometry.Transform.Value;
  foreach(var f in geometry.Figures){var pts=new List<Point>{trans.Transform(f.StartPoint)};
   foreach(var seg in f.Segments){var line=seg as LineSegment;var poly=seg as PolyLineSegment;
    if(line!=null)pts.Add(trans.Transform(line.Point));else if(poly!=null)foreach(var v in poly.Points)pts.Add(trans.Transform(v));
   }if(pts.Count>=3)result.Add(pts.ToArray());
  }return result.ToArray();
 }
 void MaskLine(IntPtr region,System.Windows.Shapes.Path path,Matrix dpi){
  if(path==null||path.Data==null)return;bool grab=IsWingDragRail(path);
  var cache=railMasks.GetOrCreateValue(path);
  if(cache.Pieces==null||!path.Data.IsFrozen||path.Clip!=null&&!path.Clip.IsFrozen||cache.Data!=path.Data||cache.Clip!=path.Clip||cache.Grab!=grab){
   cache.Pieces=FlattenMaskPath(path,grab);cache.Data=path.Data;cache.Clip=path.Clip;cache.Grab=grab;
  }
  var transform=path.RenderTransform==null?Matrix.Identity:path.RenderTransform.Value;
  transform.Translate(Coord(Canvas.GetLeft(path))+FrameX,Coord(Canvas.GetTop(path))+FrameY);transform.Append(dpi);
  foreach(var polygon in cache.Pieces){var pts=new MaskPoint[polygon.Length];for(int i=0;i<pts.Length;i++){
    var p=transform.Transform(polygon[i]);pts[i]=new MaskPoint((int)Math.Round(p.X),(int)Math.Round(p.Y));
   }Grow(region,CreatePolygonRgn(pts,pts.Length,2));}
 }
 bool ApplyNativeMask(){
  var src=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
  if(src==null||src.CompositionTarget==null||orb==null)return false;
  var dpi=src.CompositionTarget.TransformToDevice;
  var region=CreateRectRgn(0,0,0,0);if(region==IntPtr.Zero)return false;
  try{
   MaskControl(region,orb,dpi,true);MaskControl(region,settingDisk,dpi,true);
   if(open||phase>0){
    int count=VisibleCount;
    for(int i=0;i<count;i++){
     MaskLine(region,wires[i],dpi);
     MaskControl(region,tips[i],dpi,true);
     MaskControl(region,items[i],dpi,true);
    }
    MaskControl(region,addQuick,dpi,false);
    MaskControl(region,backQuick,dpi,false);
    MaskControl(region,colorValue,dpi,false);
    MaskControl(region,channelSlider,dpi,false);
    MaskControl(region,sizeSlider,dpi,false);
    MaskControl(region,favoriteBar,dpi,false);
    MaskControl(region,hint,dpi,false);
    foreach(var label in settingCaptions)MaskControl(region,label,dpi,false);
    foreach(var preview in wingDropPreview)MaskLine(region,preview,dpi);
    foreach(var child in ShownWingVisuals()){
     if(child.Visibility!=Visibility.Visible)continue;
     var line=child as System.Windows.Shapes.Path;
     if(line!=null)MaskLine(region,line,dpi);else MaskControl(region,child,dpi,true);
    }
   }
   MaskControl(region,shortcutGhost,dpi,true);
   MaskCascade(region,dpi);
   if(SetWindowRgn(src.Handle,region,IsVisible)==0)return false;
   region=IntPtr.Zero;
   return true;
  }finally{if(region!=IntPtr.Zero)DeleteObject(region);}
 }
 void TestFullNativeTrayWindow(string file){
  var probe=new LensWindow(true){Opacity=0,Left=-10000,Top=-10000};
  try{
   var helper=new WindowInteropHelper(probe);var hwnd=helper.EnsureHandle();
   var focusBeforeShow=GetForegroundWindow();
   probe.Show();probe.UpdateLayout();probe.FitNativeCanvas(hwnd);
   Check(focusBeforeShow==IntPtr.Zero||GetForegroundWindow()!=hwnd,"ShowActivated false preserves passive startup without WS_EX_NOACTIVATE");
   NativeRect r;var goal=probe.CanvasPixels(hwnd);
   Check(GetClientRect(hwnd,out r)&&r.Right-r.Left>=goal.Width-1&&r.Bottom-r.Top>=goal.Height-1,
    "actual native client contains full DPI-scaled canvas "+r.Right+"x"+r.Bottom+" of "+goal);
   probe.Collapse();probe.OnTrayMouseUp(null,new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Right,1,0,0,0));
   Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
   Check(!probe.open,"right click does not open launcher");
   probe.orbStyle=OrbStyle.ChromaticHalo;probe.PaintOrbTint(null);probe.UpdateLayout();
   var local=new Point(probe.orb.ActualWidth/2,probe.orb.ActualHeight/2);
   var inner=probe.orb.TranslatePoint(local,probe.canvas);
   Check(probe.ApplyNativeMask()&&probe.NativeIncludes(inner)&&probe.orb.InputHitTest(local)!=null,"halo center belongs to native region and routes to the launcher");
   // The same cross click & completion used by the real animated path, not a direct Hide().
   probe.CreateTray(false);
   var originalTray=probe.tray;
   bool probeClosed=false;probe.Closed+=(sender,args)=>probeClosed=true;
   probe.ToggleCloseCue();probe.closeCue.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(probe.exiting,"launcher cross starts its hide animation");
   probe.RenderExitFrame(440);probe.FinishHideToTray();
   Check(!probe.IsVisible&&!probe.exiting&&!probeClosed&&probe.tray==originalTray&&IsWindow(hwnd)&&probe.canvas.IsHitTestVisible,"orb cross hides the native window without disposing the tray or closing the process");
   probe.OnTrayMouseUp(null,new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,0,0,0));
   Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
   Check(probe.IsVisible&&probe.open&&probe.pinned,"single left tray click restores a hidden launcher and opens it");
   Check(!probe.Topmost&&(GetWindowExStyle(hwnd,ExStyle)&NativeTopmost)==0,"explicit restore does not leave DUGA always on top");
   probe.WindowState=WindowState.Minimized;
   probe.OnTrayMouseUp(null,new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,0,0,0));
   Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
   Check(probe.WindowState==WindowState.Normal&&probe.IsVisible&&probe.open,"tray click restores a minimized window");
   probe.SwitchSettings(true);
   // Unlike the clip's mouse-leave workaround, a stationary caption update queues the region itself.
   probe.nativeMaskTest=true;probe.ApplyNativeMask();
   probe.DispatchSetting(0);
   Check(probe.nativeMaskQueued,"caption update queues native region without mouse motion");
   Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
   Check(!probe.nativeMaskQueued,"caption mask flushed through actual dispatcher");
   foreach(var label in probe.settingCaptions.Where(l=>l.Visibility==Visibility.Visible)){
    double x=Canvas.GetLeft(label),y=Canvas.GetTop(label);
    Check(probe.NativeIncludes(new Point(x+.5,y+.5))&&probe.NativeIncludes(new Point(x+label.Width-.5,y+label.Height-.5)),"native region covers the complete reflowed caption rectangle");
   }
   probe.nativeMaskTest=false;
   probe.items[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(probe.cascade.Count==1&&probe.ApplyNativeMask(),"actual geometry branch receives native region");
   var layer=probe.cascade[0];
   foreach(var n in layer.Nodes){
    var d=probe.CanvasPixels(hwnd);var at=n.Center+new Vector(FrameX,FrameY);
    double x=at.X*d.Width/FullW,y=at.Y*d.Height/FullH;
    Check(GetClientRect(hwnd,out r)&&x>=0&&y>=0&&x<r.Right&&y<r.Bottom&&probe.NativeIncludes(n.Center),"all five settings nodes in actual client and mask");
   }
   probe.ClickCascade(SettingPage.Geometry,0);
   Check(probe.sizeSlider.Visibility==Visibility.Visible&&probe.orbStyle==OrbStyle.ChromaticHalo,"halo center still hosts the live size control");
   probe.SaveSettingsPreview(file,"-CompleteDimensions",new Rect(FrameX+W/2-350,FrameY+H/2-165,550,460));
   probe.ToggleCloseCue();probe.closeCue.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   probe.RenderExitFrame(440);probe.FinishHideToTray();
   Check(!probe.IsVisible&&!probe.settingMode&&!probeClosed&&probe.tray==originalTray&&IsWindow(hwnd),"settings cross minimizes to tray without terminating");
   probe.OnTrayMouseUp(null,new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,0,0,0));
   Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
   Check(probe.IsVisible&&probe.open&&!probe.settingMode&&probe.orb.Opacity==1&&probe.exitScale.ScaleX==1,"tray restore resets sphere and opens launcher after settings hide");
   probe.ToggleCloseCue();probe.closeCue.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   probe.RevealFromTray();
   Check(probe.IsVisible&&probe.open&&!probe.exiting&&probe.orb.Opacity==1,"tray click during hide animation restores immediately");
   probe.ToggleCloseCue();probe.closeCue.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   probe.RenderExitFrame(440);probe.FinishHideToTray();
   ((System.Windows.Forms.ToolStripMenuItem)probe.trayMenu.Items[probe.trayMenu.Items.Count-1]).PerformClick();
   Check(probeClosed&&probe.tray==null&&!IsWindow(hwnd),"explicit Exit DUGA tray command fully closes hidden launcher");
  }finally{if(!probe.Dispatcher.HasShutdownStarted&&new WindowInteropHelper(probe).Handle!=IntPtr.Zero)probe.Close();}
 }
 bool NativeIncludes(Point inner){
  var src=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
  var r=CreateRectRgn(0,0,0,0);
  try{
   if(src==null||r==IntPtr.Zero||GetWindowRgn(src.Handle,r)==0)return false;
   var d=src.CompositionTarget.TransformToDevice.Transform(inner+new Vector(FrameX,FrameY));
   return PtInRegion(r,(int)Math.Round(d.X),(int)Math.Round(d.Y));
  }finally{if(r!=IntPtr.Zero)DeleteObject(r);}
 }
}}
