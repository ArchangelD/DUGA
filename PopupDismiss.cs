using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;

namespace FrostLineLens {
sealed partial class LensWindow {
 const uint RawRemove=1,RawInputSink=0x100,ReadInput=0x10000003;
 const ushort LeftButtonDown=1,RightButtonDown=4;
 [StructLayout(LayoutKind.Sequential)] struct RawMouseDevice {
  public ushort Page,Usage;
  public uint Flags;
  public IntPtr Window;
 }
 [StructLayout(LayoutKind.Sequential)] struct RawMouseInput {
  public uint Type,Size;
  public IntPtr Device,Param;
  public ushort Flags,Padding,Buttons,ButtonData;
  public uint RawButtons;
  public int X,Y;
  public uint Extra;
 }
 [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(RawMouseDevice[] devices,uint count,uint structureSize);
 [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr handle,uint command,out RawMouseInput data,ref uint size,uint headerSize);
 static readonly uint RawHeaderSize=(uint)(8+2*IntPtr.Size);
 ContextMenu trackedPopup;
 bool popupInputRegistered,closeSettingsAfterFold;
 int settingsClickEpoch;
 static bool RegisterPopupInput(IntPtr hwnd,bool enabled){
  var mouse=new RawMouseDevice{Page=1,Usage=2,Flags=enabled?RawInputSink:RawRemove,Window=enabled?hwnd:IntPtr.Zero};
  return RegisterRawInputDevices(new[]{mouse},1,(uint)Marshal.SizeOf(typeof(RawMouseDevice)));
 }
 void HookPopupDismiss(ContextMenu menu){
  menu.Opened+=(s,e)=>{
   if(testMode)return;
   trackedPopup=menu;
   SyncPopupInput();
  };
  menu.Closed+=(s,e)=>{if(trackedPopup==menu){trackedPopup=null;SyncPopupInput();}};
 }
 void SyncPopupInput(){
  IdleState(false);
  if(testMode)return;
  bool want=!shortcutOrganizerOpen&&(trackedPopup!=null||settingMode||CommandsOpen||FocusBackdropReceivesOutsideClick);
  if(ManagedWidget){popupInputRegistered=want;SyncFleetRawInput();return;}
  if(want==popupInputRegistered)return;
  if(want)popupInputRegistered=RegisterPopupInput(new WindowInteropHelper(this).Handle,true);
  else{RegisterPopupInput(IntPtr.Zero,false);popupInputRegistered=false;}
 }
 void StopPopupInput(){
  trackedPopup=null;
  if(ManagedWidget){popupInputRegistered=false;SyncFleetRawInput();return;}
  if(!popupInputRegistered)return;
  RegisterPopupInput(IntPtr.Zero,false);popupInputRegistered=false;
 }
 static bool IsOutsideDismissGesture(ushort buttons,bool hasMenu,bool inSettings){
  return hasMenu?(buttons&(LeftButtonDown|RightButtonDown))!=0:inSettings&&(buttons&RightButtonDown)!=0;
 }
 void OnPopupInput(IntPtr input){
  if(shortcutOrganizerOpen)return;
  RawMouseInput mouse;
  uint size=(uint)Marshal.SizeOf(typeof(RawMouseInput));
  if(GetRawInputData(input,ReadInput,out mouse,ref size,RawHeaderSize)!=size||mouse.Type!=0)return;
  bool dismiss=IsOutsideDismissGesture(mouse.Buttons,trackedPopup!=null||CommandsOpen,settingMode);
  bool suppress=FocusBackdropReceivesOutsideClick&&(mouse.Buttons&(LeftButtonDown|RightButtonDown))!=0;
  if(!dismiss&&!suppress)return;
  ScreenPoint pointer;
  if(!GetCursorPos(out pointer))return;
  var menu=trackedPopup;var epoch=settingsClickEpoch;bool wasSettings=settingMode;int wasCommands=commandInputEpoch;bool wasCommandTree=CommandsOpen;
  var point=new Point(pointer.X,pointer.Y);
  Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>{
   if(suppress&&PresentationSource.FromVisual(canvas)!=null&&!NativeIncludes(canvas.PointFromScreen(point))&&(menu==null||!PopupContainsPoint(menu,point)))SuspendFocusBackdrop();
   if(!dismiss)return;
   if(menu!=null){if(trackedPopup==menu&&menu.IsOpen&&!PopupContainsPoint(menu,point))menu.IsOpen=false;return;}
   if(wasCommandTree&&CommandsOpen&&wasCommands==commandInputEpoch&&PresentationSource.FromVisual(canvas)!=null){
    if(!NativeIncludes(canvas.PointFromScreen(point)))CloseShortcutCommands();
    return;
   }
   if(wasSettings&&settingMode&&epoch==settingsClickEpoch&&!exiting&&PresentationSource.FromVisual(canvas)!=null)
    DismissSettingsAt(canvas.PointFromScreen(point));
  }));
 }
 void DismissSettingsAt(Point p){
  if(!settingMode||exiting||NativeIncludes(p))return;
  if(cascade.Count>0)GoToSettingsPage(SettingPage.Root);
  if(folding.Count>0)closeSettingsAfterFold=true;
  else SwitchSettings(false);
 }
 static bool OverPopupElement(FrameworkElement element,Point screen){
  if(element==null||!element.IsVisible||PresentationSource.FromVisual(element)==null||element.ActualWidth<=0||element.ActualHeight<=0)return false;
  return new Rect(new Point(),element.RenderSize).Contains(element.PointFromScreen(screen));
 }
 static bool PopupContainsPoint(ItemsControl root,Point screen){
  if(root is ContextMenu&&OverPopupElement(root,screen))return true;
  for(int i=0;i<root.Items.Count;i++){
   var item=(root.Items[i] as MenuItem)??(root.ItemContainerGenerator.ContainerFromIndex(i) as MenuItem);
   if(item==null||!item.IsSubmenuOpen||item.Template==null)continue;
   var popup=item.Template.FindName("PART_Popup",item) as Popup;
   if(popup!=null&&OverPopupElement(popup.Child as FrameworkElement,screen))return true;
   if(PopupContainsPoint(item,screen))return true;
  }
  return false;
 }
 void TestPopupDismiss(IntPtr hwnd){
  Check(IsOutsideDismissGesture(1,true,false)&&IsOutsideDismissGesture(4,true,false),"outside-click route accepts left and right press for the shortcut menu");
  Check(!IsOutsideDismissGesture(1,false,true)&&IsOutsideDismissGesture(4,false,true)&&!IsOutsideDismissGesture(16,true,true),"settings still require right press; middle-click remains separate");
  Check(Marshal.OffsetOf(typeof(RawMouseInput),"Buttons").ToInt32()==RawHeaderSize+4,"right-button field matches the native Raw Input layout");
  Check(RegisterPopupInput(hwnd,true),"read-only mouse notifications can register on the passive window");
  Check(RegisterPopupInput(hwnd,false),"mouse notifications removed when menu closes");
  var menu=new ContextMenu();
  Check(!PopupContainsPoint(menu,new Point(100,100)),"closed menu owns no hit area");
 }
}}
