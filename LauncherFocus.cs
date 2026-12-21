using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace FrostLineLens {
sealed partial class LensWindow {
 [DllImport("user32.dll")] [return:MarshalAs(UnmanagedType.Bool)]
 static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint process);
 bool IsLauncherForeground(){
  var hwnd=new WindowInteropHelper(this).Handle;
  return hwnd!=IntPtr.Zero&&GetForegroundWindow()==hwnd;
 }
 // Passive on hover; an intentional click opts into ordinary Windows keyboard focus.
 static int MouseActivationResult(IntPtr details){
  long bits=details.ToInt64();
  int hit=(int)(bits&0xFFFF),mouse=(int)((bits>>16)&0xFFFF);
  return hit==1&&(mouse==0x0201||mouse==0x0204||mouse==0x0203||mouse==0x0206)?1:3;
 }
 void FocusLauncherOnRequest(bool focusControl){
  if(testMode||exiting)return;
  var hwnd=new WindowInteropHelper(this).Handle;
  if(hwnd==IntPtr.Zero)return;
  EndHazeLiftForActivation(hwnd);
  if(!IsLauncherForeground()&&!SetForegroundWindow(hwnd))return;
  if(focusControl)Keyboard.Focus(settingMode?settingDisk:orb);
 }
 void HookLauncherFocus(){
  AddHandler(Mouse.PreviewMouseDownEvent,new MouseButtonEventHandler((s,e)=>{
   if(e.ChangedButton==MouseButton.Left||e.ChangedButton==MouseButton.Right)FocusLauncherOnRequest(false);
  }),true);
  Activated+=(s,e)=>{EndHazeLiftForActivation(new WindowInteropHelper(this).Handle);ResumeFocusBackdrop();};
  Deactivated+=(s,e)=>Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
   if(exiting||IsLauncherForeground())return;
   var hwnd=new WindowInteropHelper(this).Handle;
   uint ours,active;
   var foreground=GetForegroundWindow();
   if(hwnd!=IntPtr.Zero&&foreground!=IntPtr.Zero&&GetWindowThreadProcessId(hwnd,out ours)!=0&&
     GetWindowThreadProcessId(foreground,out active)!=0&&ours==active)return; // owned dialogs and menus
   SuspendFocusBackdrop();
  }));
 }
}}
