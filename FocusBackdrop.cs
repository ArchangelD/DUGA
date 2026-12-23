using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;

namespace FrostLineLens {
sealed partial class LensWindow {
 const int FocusLayerStyles=0x080800A0; // NOACTIVATE | LAYERED | TRANSPARENT (mouse pass-through) | TOOLWINDOW
 const uint FocusLayerAlphaFlag=2;
 bool focusBackdrop,focusBackdropSuppressed,focusBackdropUnavailable;
 FocusLayerWindow focusLayer;
 Rectangle focusLayerBounds;
 readonly DispatcherTimer focusFade=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(16)};
 double focusAlpha;
 [StructLayout(LayoutKind.Sequential)] struct AcrylicAccent {
  public int State,Flags;
  public uint Tint;
  public int Animation;
 }
 [StructLayout(LayoutKind.Sequential)] struct CompositorAttribute {
  public int Id;
  public IntPtr Data;
  public UIntPtr Size;
 }
 [DllImport("user32.dll")] [return:MarshalAs(UnmanagedType.Bool)]
 static extern bool SetWindowCompositionAttribute(IntPtr hwnd,ref CompositorAttribute data);
 [DllImport("user32.dll")] [return:MarshalAs(UnmanagedType.Bool)]
 static extern bool SetLayeredWindowAttributes(IntPtr hwnd,uint color,byte alpha,uint flags);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int command);

 static bool TryDesktopAcrylic(IntPtr window){
  // Optional Win32 compositor compatibility API. Never fall back to grabbing desktop pixels.
  var accent=new AcrylicAccent{State=4,Flags=2,Tint=0x2D201A17};
  int bytes=Marshal.SizeOf(typeof(AcrylicAccent));
  var mem=Marshal.AllocHGlobal(bytes);
  try{
   Marshal.StructureToPtr(accent,mem,false);
   var attribute=new CompositorAttribute{Id=19,Data=mem,Size=(UIntPtr)(uint)bytes};
   return SetWindowCompositionAttribute(window,ref attribute);
  }catch(EntryPointNotFoundException){return false;}
  finally{Marshal.FreeHGlobal(mem);}
 }
 delegate IntPtr FocusWindowProc(IntPtr hwnd,uint msg,IntPtr wp,IntPtr lp);
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct FocusClass {
  public uint Size,Style;
  public FocusWindowProc Proc;
  public int ClassExtra,WindowExtra;
  public IntPtr Instance,Icon,Cursor,Background;
  public string Menu,Name;
  public IntPtr SmallIcon;
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern ushort RegisterClassEx(ref FocusClass wc);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr CreateWindowEx(
  int ex,string cls,string name,uint style,int x,int y,int width,int height,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr param);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr hwnd,uint msg,IntPtr wp,IntPtr lp);
 [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr hwnd);
 static readonly FocusWindowProc BackdropProc=(h,m,w,l)=>{
  if(m==0x0014)return new IntPtr(1); // no opaque background repaint over compositor material
  if(m==0x0084)return new IntPtr(-1); // HTTRANSPARENT
  if(m==0x0021)return new IntPtr(3); // MA_NOACTIVATE
  return DefWindowProc(h,m,w,l);
 };
 sealed class FocusLayerWindow:IDisposable {
  public IntPtr Handle{get;private set;}
  public bool Physical{get;private set;}
  public FocusLayerWindow(IntPtr hwnd,bool physical){Handle=hwnd;Physical=physical;}
  public void Dispose(){if(Handle!=IntPtr.Zero){DestroyWindow(Handle);Handle=IntPtr.Zero;}}
 }
 static FocusLayerWindow CreateFocusLayer(Rectangle bounds){
  using(var scope=new FocusPhysicalScope()){
   const string cls="DUGA.FocusBackdrop.238";
   var wc=new FocusClass{Size=(uint)Marshal.SizeOf(typeof(FocusClass)),Proc=BackdropProc,Instance=GetModuleHandle(null),Name=cls};
   if(RegisterClassEx(ref wc)==0&&Marshal.GetLastWin32Error()!=1410)throw new System.ComponentModel.Win32Exception();
   var h=CreateWindowEx(FocusLayerStyles,cls,"DUGA focus backdrop",0x80000000,bounds.Left,bounds.Top,
    bounds.Width,bounds.Height,IntPtr.Zero,IntPtr.Zero,wc.Instance,IntPtr.Zero);
   if(h==IntPtr.Zero)throw new System.ComponentModel.Win32Exception();
   if(!FocusWindowMatches(h,bounds)){DestroyWindow(h);throw new System.ComponentModel.Win32Exception();}
   return new FocusLayerWindow(h,scope.Enabled);
  }
 }
 static bool TransparencyAllowed(){
  if(SystemParameters.HighContrast||!SystemParameters.IsGlassEnabled)return false;
  try{
   using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
    return k==null||!Equals(k.GetValue("EnableTransparency"),0);
  }catch(System.Security.SecurityException){return false;}
   catch(UnauthorizedAccessException){return false;}
 }
 bool FocusBackdropWanted{
  get{return focusBackdrop&&!focusBackdropSuppressed&&!focusBackdropUnavailable&&!exiting&&IsVisible&&
   WindowState!=WindowState.Minimized&&!shortcutOrganizerOpen&&(open||settingMode);}
 }
 bool FocusBackdropReceivesOutsideClick{get{return focusBackdrop&&!focusBackdropSuppressed&&focusLayer!=null;}}
 string FocusBackdropText{
  get{return focusBackdrop&&focusBackdropUnavailable?L10n.T("Расфокус: недоступен","Background blur: unavailable"):L10n.T("Расфокус фона: ","Background blur: ")+(focusBackdrop?L10n.T("вкл.","on"):L10n.T("выкл.","off"));}
 }
 void InitFocusBackdrop(){
  focusFade.Tick+=(s,e)=>AnimateFocusBackdrop();
  orb.SizeChanged+=(s,e)=>QueueAllFocusCutouts();settingDisk.SizeChanged+=(s,e)=>QueueAllFocusCutouts();
  LocationChanged+=(s,e)=>QueueAllFocusCutouts();IsVisibleChanged+=(s,e)=>QueueAllFocusCutouts();
  IsVisibleChanged+=(s,e)=>SyncFocusBackdrop();
  StateChanged+=(s,e)=>SyncFocusBackdrop();
  LocationChanged+=(s,e)=>{if(focusLayer!=null)SyncFocusBackdrop();};
  DpiChanged+=(s,e)=>{if(s!=null&&(e.OldDpi.DpiScaleX!=e.NewDpi.DpiScaleX||e.OldDpi.DpiScaleY!=e.NewDpi.DpiScaleY))QueueFocusMonitorRefresh();};
  SystemEvents.DisplaySettingsChanged+=FocusDisplayChanged;
  Closed+=(s,e)=>SystemEvents.DisplaySettingsChanged-=FocusDisplayChanged;
  // Return over any interactive part of the launcher, including already-open arcs.
  AddHandler(Mouse.MouseMoveEvent,new MouseEventHandler((s,e)=>{if(focusBackdropSuppressed&&(open||settingMode))ResumeFocusBackdrop();}),true);
  orb.MouseEnter+=(s,e)=>ResumeFocusBackdrop();
  settingDisk.MouseEnter+=(s,e)=>ResumeFocusBackdrop();
  AddHandler(Mouse.PreviewMouseDownEvent,new MouseButtonEventHandler((s,e)=>ResumeFocusBackdrop()),true);
 }
 bool focusMonitorRefreshQueued;
 void FocusDisplayChanged(object sender,EventArgs args){if(!Dispatcher.HasShutdownStarted&&!Dispatcher.HasShutdownFinished)Dispatcher.BeginInvoke(new Action(QueueFocusMonitorRefresh));}
 void QueueFocusMonitorRefresh(){
  if(focusMonitorRefreshQueued||Dispatcher.HasShutdownStarted||exiting)return;focusMonitorRefreshQueued=true;
  Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{focusMonitorRefreshQueued=false;if(focusLayer!=null||FocusBackdropWanted)SyncFocusBackdrop();}));
 }
 void ToggleFocusBackdrop(){
  focusBackdrop=!focusBackdrop;focusBackdropUnavailable=focusBackdropSuppressed=false;
  SyncFocusBackdrop();RefreshCascade();SaveSettings();
 }
 void ResumeFocusBackdrop(){
  if(ManagedWidget)foreach(var slot in fleet)if(slot.Window!=this&&slot.Window!=null&&slot.Monitor==widgetSlot.Monitor)slot.Window.SuspendFocusBackdrop();
  if(!focusBackdrop)return;
  focusBackdropSuppressed=false;SyncFocusBackdrop();
 }
 void SuspendFocusBackdrop(){
  if(!focusBackdrop||focusBackdropSuppressed||!(open||settingMode))return;
  focusBackdropSuppressed=true;SyncFocusBackdrop();
 }
 void SyncFocusBackdrop(){
  if(testMode)return;
  if(!FocusBackdropWanted){
   if(focusLayer!=null)StartFocusAnimation();
   SyncPopupInput();return;
  }
  var widget=new WindowInteropHelper(this).Handle;
  if(widget==IntPtr.Zero||PresentationSource.FromVisual(canvas)==null)return;
  var area=FocusScreenBounds();
  if(area.IsEmpty){CloseFocusBackdrop();focusBackdropUnavailable=true;RefreshCascade();return;}
  if(focusLayer!=null){
   if(area!=focusLayerBounds||!FocusLayerMatches(focusLayer,area)){
    if(!PositionFocusLayer(focusLayer,widget,area,0x210)){CloseFocusBackdrop();focusBackdropUnavailable=true;RefreshCascade();return;}
    focusLayerBounds=area;
   }
   if(!UpdateFocusCutout()){CloseFocusBackdrop();focusBackdropUnavailable=true;RefreshCascade();return;}
   StartFocusAnimation();SyncPopupInput();return;
  }
  if(!TransparencyAllowed()){focusBackdropUnavailable=true;RefreshCascade();return;}
  try{
   focusLayer=CreateFocusLayer(area);focusLayerBounds=area;focusAlpha=0;
   if(!SetLayeredWindowAttributes(focusLayer.Handle,0,1,FocusLayerAlphaFlag)||!TryDesktopAcrylic(focusLayer.Handle)){
    CloseFocusBackdrop();focusBackdropUnavailable=true;RefreshCascade();return;
   }
   // Present the widget above its own click-through backdrop, without activating either window.
   SetWindowPos(widget,Topmost?AboveNormal:IntPtr.Zero,0,0,0,0,KeepSizePositionAndFocus);
   if(!PositionFocusLayer(focusLayer,widget,area,0x210)){
    CloseFocusBackdrop();focusBackdropUnavailable=true;RefreshCascade();return;
   }
   if(!UpdateFocusCutout()){CloseFocusBackdrop();focusBackdropUnavailable=true;RefreshCascade();return;}
   ShowWindow(focusLayer.Handle,4); // SW_SHOWNOACTIVATE
   if(!PositionFocusLayer(focusLayer,widget,area,0x210)){CloseFocusBackdrop();focusBackdropUnavailable=true;RefreshCascade();return;}
   StartFocusAnimation();SyncPopupInput();
  }catch(System.ComponentModel.Win32Exception){CloseFocusBackdrop();focusBackdropUnavailable=true;RefreshCascade();}
 }
 void StartFocusAnimation(){
  if(!SystemParameters.ClientAreaAnimation){AnimateFocusBackdrop(true);return;}
  if(!focusFade.IsEnabled)focusFade.Start();
 }
 void AnimateFocusBackdrop(bool instant=false){
  if(focusLayer==null){focusFade.Stop();return;}
  bool on=FocusBackdropWanted;
  focusAlpha=instant?(on?255:0):Math.Max(0,Math.Min(255,focusAlpha+(on?32:-40)));
  if(focusAlpha<=0&&!on){CloseFocusBackdrop();if(!exiting)SyncPopupInput();return;}
  SetLayeredWindowAttributes(focusLayer.Handle,0,(byte)Math.Max(1,focusAlpha),FocusLayerAlphaFlag);
  if(focusAlpha>=255)focusFade.Stop();
 }
 void CloseFocusBackdrop(){
  focusFade.Stop();focusCutoutKey=null;
  if(focusLayer!=null){focusLayer.Dispose();focusLayer=null;}
  focusAlpha=0;
 }
 void TestFocusBackdrop(){
  var old=focusBackdrop;var oldSettings=settingMode;
  Check(!focusBackdrop,"backdrop is opt-in");
  SwitchSettings(true);items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  ClickCascade(SettingPage.View,7);ClickCascade(SettingPage.Reveal,4);
  Check(focusBackdrop&&(string)BackupCodec.Stamp(StateDoc()).Attribute("focusBackdrop")=="1","backdrop option is toggled in radial View and persists");
  SuspendFocusBackdrop();Check(focusBackdropSuppressed,"leaving the launcher suppresses blur without changing the saved option");
  ResumeFocusBackdrop();Check(!focusBackdropSuppressed,"returning to the launcher re-arms background blur");
  ClickCascade(SettingPage.Reveal,4);
  Check(!focusBackdrop,"same option turns backdrop off");
  SwitchSettings(oldSettings);focusBackdrop=old;
  var before=GetForegroundWindow();
  var bounds=new Rectangle(-160,0,120,80);
  bool accepted;
  using(var candidate=CreateFocusLayer(bounds)){
   Check((GetWindowExStyle(candidate.Handle,ExStyle)&FocusLayerStyles)==FocusLayerStyles,"backdrop is click-through, not focusable and not a task switch item");
   Check(SetLayeredWindowAttributes(candidate.Handle,0,1,FocusLayerAlphaFlag),"native alpha transition works");
   accepted=TryDesktopAcrylic(candidate.Handle);
   Check(GetForegroundWindow()==before,"compositor setup does not activate the window");
  }
  focusCompositorAccepted=accepted;
 }
 bool focusCompositorAccepted;
}}
