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
 long hazeLastContact;
 bool hazeLifted;
 IntPtr hazePrevious;
 static bool IsFocusHazeLayer(string name){
  return name=="FocusHaze.Overlay"||name=="FocusHaze.TransitionOverlay"
     ||name.StartsWith("FocusHaze.Overlay.",StringComparison.Ordinal)
     ||name.StartsWith("FocusHaze.TransitionOverlay.",StringComparison.Ordinal);
 }
 void HookFocusHazeInteraction(){
  MouseEnter+=(s,e)=>TouchFocusHaze();
  AddHandler(System.Windows.Input.Mouse.PreviewMouseDownEvent,new System.Windows.Input.MouseButtonEventHandler((s,e)=>TouchFocusHaze()),true);
  hazeTimer.Tick+=(s,e)=>{
   if(IsMouseOver||IsMouseCaptureWithin){
    hazeLastContact=pointerClock.ElapsedMilliseconds;
    TryLiftFromHaze();
   }else if(pointerClock.ElapsedMilliseconds-hazeLastContact>=330){
    RestoreHazeOrder(new WindowInteropHelper(this).Handle);
    hazeTimer.Stop();
   }
  };
 }
 void TouchFocusHaze(){
  if(!IsLoaded||exiting)return;
  hazeLastContact=pointerClock.ElapsedMilliseconds;
  TryLiftFromHaze();
  if(!hazeTimer.IsEnabled)hazeTimer.Start();
 }
 void TryLiftFromHaze(){
  if(Topmost||exiting||IsLauncherForeground())return;
  var hwnd=new WindowInteropHelper(this).Handle;
  if(hwnd==IntPtr.Zero||(hazeLifted&&(GetWindowExStyle(hwnd,ExStyle)&NativeTopmost)!=0))return;
  ScreenPoint pointer;if(!GetCursorPos(out pointer))return;
  var previous=GetWindow(hwnd,PreviousWindow);
  for(var h=previous;h!=IntPtr.Zero;h=GetWindow(h,PreviousWindow)){
   NativeRect rect;
   if(!IsWindowVisible(h)||!GetWindowRect(h,out rect)||!rect.Contains(pointer))continue;
   if(GetClassName(h,hazeClassBuffer,hazeClassBuffer.Capacity)>0&&IsFocusHazeLayer(hazeClassBuffer.ToString())){
    LiftOverHaze(hwnd,previous);return;
   }
  }
 }
 void LiftOverHaze(IntPtr hwnd,IntPtr previous){
  if(SetWindowPos(hwnd,AboveNormal,0,0,0,0,KeepSizePositionAndFocus)){
   hazePrevious=previous;hazeLifted=true;
  }
 }
 void EndHazeLiftForActivation(IntPtr hwnd){
  if(!hazeLifted)return;
  hazeLifted=false;hazePrevious=IntPtr.Zero;
  if(!Topmost&&hwnd!=IntPtr.Zero)SetWindowPos(hwnd,OrdinaryZOrder,0,0,0,0,KeepSizePositionAndFocus);
 }
 void RestoreHazeOrder(IntPtr hwnd){
  if(!hazeLifted)return;
  hazeLifted=false;
  if(Topmost||hwnd==IntPtr.Zero)return;
  SetWindowPos(hwnd,OrdinaryZOrder,0,0,0,0,KeepSizePositionAndFocus);
  if(hazePrevious!=IntPtr.Zero&&IsWindow(hazePrevious)&&(GetWindowExStyle(hazePrevious,ExStyle)&NativeTopmost)==0)
   SetWindowPos(hwnd,hazePrevious,0,0,0,0,KeepSizePositionAndFocus);
 }
 void TestFocusHazePriority(IntPtr hwnd){
  Check(IsFocusHazeLayer("FocusHaze.Overlay")&&IsFocusHazeLayer("FocusHaze.TransitionOverlay.1")&&!IsFocusHazeLayer("FocusHaze.TaskbarOverlay")&&!IsFocusHazeLayer("ordinary app"),"recognize only FocusHaze screen layers");
  var foreground=GetForegroundWindow();
  using(var overlay=new HwndSource(new HwndSourceParameters("FrostLine z-order test"){Width=1,Height=1,WindowStyle=unchecked((int)0x80000000)})){
   // Hidden one-pixel fixture: the real SetWindowPos path without changing apps or desktop pixels.
   Check(SetWindowPos(hwnd,overlay.Handle,0,0,0,0,KeepSizePositionAndFocus),"fixture behind haze");
   LiftOverHaze(hwnd,overlay.Handle);
   Check(hazeLifted&&!Topmost&&(GetWindowExStyle(hwnd,ExStyle)&NativeTopmost)!=0,"temporary priority doesn't change the saved setting");
   Check(GetForegroundWindow()==foreground,"priority lift does not take keyboard focus");
   RestoreHazeOrder(hwnd);
   Check(!hazeLifted&&(GetWindowExStyle(hwnd,ExStyle)&NativeTopmost)==0&&GetWindow(hwnd,PreviousWindow)==overlay.Handle,"restore ordinary z-order behind the overlay");
   Check(GetForegroundWindow()==foreground,"restoring does not take keyboard focus");
   LiftOverHaze(hwnd,overlay.Handle);
   Check(SendWindowMessage(hwnd,MouseActivate,hwnd,new IntPtr(0x02010001)).ToInt64()==1&&!hazeLifted&&hazePrevious==IntPtr.Zero&&(GetWindowExStyle(hwnd,ExStyle)&NativeTopmost)==0,"explicit click leaves hover priority before Windows activates the launcher");
   Topmost=true;LiftOverHaze(hwnd,overlay.Handle);RestoreHazeOrder(hwnd);
   Check((GetWindowExStyle(hwnd,ExStyle)&NativeTopmost)!=0&&Topmost,"leave manually pinned window on top");
   Topmost=false;
  }
 }
 bool nativeMaskQueued;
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
  if(message==0x0312&&wparam.ToInt64()==ShortcutSearchHotkeyId){handled=true;Dispatcher.BeginInvoke(new Action(ShowShortcutSearch));return IntPtr.Zero;}
  if(message==0x0312&&wparam.ToInt64()==RevealHotkeyId){handled=true;ToggleLauncherFromHotkey();return IntPtr.Zero;}
  if(message==0x00FF&&(trackedPopup!=null||settingMode||CommandsOpen||FocusBackdropReceivesOutsideClick))OnPopupInput(lparam);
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
  if(testMode||nativeMaskQueued||Dispatcher.HasShutdownStarted)return;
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
  const double bleed=1.6;
  var a=dpi.Transform(new Point(x-bleed,y-bleed));var b=dpi.Transform(new Point(x+boxW+bleed,y+boxH+bleed));
  int x1=(int)Math.Floor(a.X),y1=(int)Math.Floor(a.Y),x2=(int)Math.Ceiling(b.X),y2=(int)Math.Ceiling(b.Y);
  Grow(region,round?CreateEllipticRgn(x1,y1,x2,y2):CreateRoundRectRgn(x1,y1,x2,y2,(int)(8*dpi.M11),(int)(8*dpi.M22)));
 }
 void MaskLine(IntPtr region,System.Windows.Shapes.Path path,Matrix dpi){
  if(path==null||path.Data==null)return;
  bool grabRail=IsWingDragRail(path);
  var geometry=(grabRail?path.Data:path.Data.GetWidenedPathGeometry(new Pen(Brushes.Black,4))).GetFlattenedPathGeometry();
  double x=Coord(Canvas.GetLeft(path))+FrameX,y=Coord(Canvas.GetTop(path))+FrameY;
  foreach(var figure in geometry.Figures){
   var points=new List<MaskPoint>();
   Action<Point> add=q=>{var p=dpi.Transform((geometry.Transform==null?q:geometry.Transform.Transform(q))+new Vector(x,y));points.Add(new MaskPoint((int)Math.Round(p.X),(int)Math.Round(p.Y)));};
   add(figure.StartPoint);
   foreach(var seg in figure.Segments){
    var line=seg as LineSegment;if(line!=null){add(line.Point);continue;}
    var poly=seg as PolyLineSegment;if(poly!=null)foreach(var p in poly.Points)add(p);
   }
   if(points.Count>=3)Grow(region,CreatePolygonRgn(points.ToArray(),points.Count,2));
  }
 }
 bool ApplyNativeMask(){
  var src=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
  if(src==null||src.CompositionTarget==null||orb==null)return false;
  var dpi=src.CompositionTarget.TransformToDevice;
  var region=CreateRectRgn(0,0,0,0);if(region==IntPtr.Zero)return false;
  try{
   MaskControl(region,orb,dpi,true);MaskControl(region,settingDisk,dpi,true);
   if(open||phase>0){
    int count=(settingMode||moreOpen||extraPhase>0)?VisibleCount:Math.Min(4,VisibleCount);
    for(int i=0;i<count;i++){
     MaskLine(region,wires[i],dpi);
     MaskControl(region,tips[i],dpi,true);
     MaskControl(region,items[i],dpi,true);
    }
    MaskControl(region,addQuick,dpi,false);
    MaskControl(region,moreQuick,dpi,false);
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
   probe.Hide();
   probe.OnTrayMouseUp(null,new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,0,0,0));
   Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
   Check(probe.IsVisible&&probe.open&&probe.pinned,"single left tray click restores a hidden launcher and opens it");
   Check(!probe.Topmost&&(GetWindowExStyle(hwnd,ExStyle)&NativeTopmost)==0,"explicit restore does not leave DUGA always on top");
   probe.WindowState=WindowState.Minimized;
   probe.OnTrayMouseUp(null,new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,0,0,0));
   Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
   Check(probe.WindowState==WindowState.Normal&&probe.IsVisible&&probe.open,"tray click restores a minimized window");
   probe.SwitchSettings(true);probe.items[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(probe.cascade.Count==1&&probe.ApplyNativeMask(),"actual geometry branch receives native region");
   var layer=probe.cascade[0];
   foreach(var n in layer.Nodes){
    var d=probe.CanvasPixels(hwnd);var at=n.Center+new Vector(FrameX,FrameY);
    double x=at.X*d.Width/FullW,y=at.Y*d.Height/FullH;
    Check(GetClientRect(hwnd,out r)&&x>=0&&y>=0&&x<r.Right&&y<r.Bottom&&probe.NativeIncludes(n.Center),"all five settings nodes in actual client and mask");
   }
   probe.SaveSettingsPreview(file,"-CompleteDimensions",new Rect(FrameX+W/2-350,FrameY+H/2-165,550,460));
  }finally{probe.Close();}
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
