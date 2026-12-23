using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Xml.Linq;
namespace FrostLineLens {
sealed partial class LensWindow {
 const long IdleAfter=30000;
 bool autoFold=true,idleClosed,idleNativeTest,idlePress,idleExternalDrag,idleMoveLoop;
 long idleDue=-1;
 long? idleFixtureTime;
 ScreenPoint? idlePointer,idleHoverAnchor;
 readonly DispatcherTimer idleTimer=new DispatcherTimer(DispatcherPriority.Background);
 string IdleLabel{get{return autoFold?L10n.T("Автосворачивание: 30 сек","Auto-collapse: 30 sec"):L10n.T("Автосворачивание: выкл.","Auto-collapse: off");}}
 long IdleNow{get{return idleFixtureTime??pointerClock.ElapsedMilliseconds;}}
 void StoreIdle(XElement root){if(!autoFold)root.SetAttributeValue("autoFold","0");}
 void LoadIdle(XElement root){autoFold=(string)root.Attribute("autoFold")!="0";IdleState(false);}
 void ToggleIdle(){autoFold=!autoFold;IdleState(true);SaveSettings();RefreshCascade();}
 // No global input hook or idle rendering. One timer is armed only for a visible, open
 // launcher. Pointer messages update the deadline without allocating a new timer per move.
 void AttachIdle(){
  idleTimer.Tick+=(s,e)=>IdleTick();
  AddHandler(Mouse.PreviewMouseMoveEvent,new MouseEventHandler((s,e)=>{
   ScreenPoint p;if(GetCursorPos(out p))IdleMove(p);
  }),true);
  AddHandler(Mouse.PreviewMouseDownEvent,new MouseButtonEventHandler((s,e)=>{idlePress=true;IdleState(true);}),true);
  AddHandler(Mouse.PreviewMouseUpEvent,new MouseButtonEventHandler((s,e)=>{idlePress=false;IdleState(true);}),true);
  AddHandler(Mouse.PreviewMouseWheelEvent,new MouseWheelEventHandler((s,e)=>IdleState(true)),true);
  AddHandler(Keyboard.PreviewKeyDownEvent,new KeyEventHandler((s,e)=>{if(IsKeyboardFocusWithin)IdleState(true);}),true);
  AddHandler(DragDrop.PreviewDragOverEvent,new DragEventHandler((s,e)=>{idleExternalDrag=true;IdleState(true);}),true);
  AddHandler(DragDrop.PreviewDragLeaveEvent,new DragEventHandler((s,e)=>{idleExternalDrag=false;IdleState(true);}),true);
  AddHandler(DragDrop.PreviewDropEvent,new DragEventHandler((s,e)=>{idleExternalDrag=false;IdleState(true);}),true);
  GotMouseCapture+=(s,e)=>IdleState(true);
  LostMouseCapture+=(s,e)=>IdleState(true);
  IsVisibleChanged+=(s,e)=>IdleState(true);
  IsEnabledChanged+=(s,e)=>IdleState(true);
  Closed+=(s,e)=>{idleClosed=true;CancelIdle();};
 }
 bool SameIdlePoint(ScreenPoint? old,ScreenPoint p){return old.HasValue&&old.Value.X==p.X&&old.Value.Y==p.Y;}
 void IdleMove(ScreenPoint p){
  if(SameIdlePoint(idlePointer,p))return;idlePointer=p;
  if(idleHoverAnchor.HasValue&&!SameIdlePoint(idleHoverAnchor,p)){
   idleHoverAnchor=null;suppressHover=false;
   if(!open&&orb!=null&&orb.IsMouseOver&&RevealOnHover)SetOpen(true);
  }
  IdleState(true);
 }
 bool PermitHoverAfterIdle(){
  if(!idleHoverAnchor.HasValue)return true;
  ScreenPoint p;if(!GetCursorPos(out p)||SameIdlePoint(idleHoverAnchor,p))return false;
  idleHoverAnchor=null;suppressHover=false;return true;
 }
 bool IdleEligible {get{return autoFold&&open&&!settingMode&&!exiting&&!idleClosed&&
  (testMode&&!idleNativeTest||IsVisible)&&IsEnabled&&!menuOpen&&!CommandsOpen&&trackedPopup==null&&!shortcutOrganizerOpen;}}
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr hwnd);
 bool IdleHeld(){
  if(idleMoveLoop||wingDragRoot>=0||draggingItem!=null||IsMouseCaptureWithin)return true;
  bool down=Mouse.LeftButton==MouseButtonState.Pressed||Mouse.RightButton==MouseButtonState.Pressed||Mouse.MiddleButton==MouseButtonState.Pressed;
  if(!down){idlePress=false;idleExternalDrag=false;}
  if((idlePress||idleExternalDrag)&&down)return true;
  if(trayMenu!=null&&trayMenu.Visible)return true;
  if(ManagedWidget&&fleetHost!=null&&fleetHost.trayMenu!=null&&fleetHost.trayMenu.Visible)return true;
  if(!testMode||idleNativeTest){var hwnd=new WindowInteropHelper(this).Handle;if(hwnd!=IntPtr.Zero&&!IsWindowEnabled(hwnd))return true;}
  return false;
 }
 void CancelIdle(){idleTimer.Stop();idleDue=-1;}
 void ScheduleIdle(long wait){
  if((testMode&&!idleNativeTest)||idleTimer.IsEnabled)return;
  idleTimer.Interval=TimeSpan.FromMilliseconds(Math.Max(1,wait));idleTimer.Start();
 }
 void IdleState(bool activity){
  if(!IdleEligible){CancelIdle();return;}
  long now=IdleNow;if(activity||idleDue<0)idleDue=now+IdleAfter;
  ScheduleIdle(idleDue-now);
 }
 void IdleTick(){
  idleTimer.Stop();
  if(!IdleEligible){CancelIdle();return;}
  long now=IdleNow;
  if(idleDue<0){IdleState(true);return;}
  if(now<idleDue){ScheduleIdle(idleDue-now);return;}
  if(IdleHeld()){
   // Normal releases reset the full timeout. If an external modal loop swallowed the
   // release, resume a complete timeout instead of closing under the user's pointer.
   idleDue=now+IdleAfter;ScheduleIdle(IdleAfter);return;
  }
  ScreenPoint p;if(revealMode==LensRevealMode.Hover&&GetCursorPos(out p))idleHoverAnchor=p;
  CancelIdle();Collapse();
 }
}
}