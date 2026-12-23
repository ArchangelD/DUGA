using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;
namespace FrostLineLens {
sealed partial class LensWindow {
 static IntPtr FocusFixture(string name,NativeRect b){
  var wc=new FocusClass{Size=(uint)Marshal.SizeOf(typeof(FocusClass)),Proc=BackdropProc,Instance=GetModuleHandle(null),Name=name};
  if(RegisterClassEx(ref wc)==0&&Marshal.GetLastWin32Error()!=1410)throw new System.ComponentModel.Win32Exception();
  var h=CreateWindowEx(FocusLayerStyles,name,"DUGA focus QA",0x80000000,b.Left,b.Top,b.Right-b.Left,b.Bottom-b.Top,IntPtr.Zero,IntPtr.Zero,wc.Instance,IntPtr.Zero);
  if(h==IntPtr.Zero)throw new System.ComponentModel.Win32Exception();
  SetLayeredWindowAttributes(h,0,1,FocusLayerAlphaFlag);ShowWindow(h,4);return h;
 }
 static bool AboveWindow(IntPtr top,IntPtr below){
  for(var h=GetWindow(below,PreviousWindow);h!=IntPtr.Zero;h=GetWindow(h,PreviousWindow))if(h==top)return true;
  return false;
 }
 void TestFocusHazePriority(IntPtr unused){
  var origin=GetForegroundWindow();string salt=System.Diagnostics.Process.GetCurrentProcess().Id.ToString();
  var r=new NativeRect{Left=-22000,Right=-21920,Top=-16000,Bottom=-15920};
  var far=new NativeRect{Left=-20000,Top=-14000,Right=-19990,Bottom=-13990};
  IntPtr disk=IntPtr.Zero,haze=IntPtr.Zero,app=IntPtr.Zero;
  try{disk=FocusFixture("DUGA.QA.Disk."+salt,r);haze=FocusFixture("FocusHaze.Overlay.QA."+salt,r);app=FocusFixture("DUGA.QA.Ordinary."+salt,far);
   SetWindowPos(haze,IntPtr.Zero,0,0,0,0,KeepSizePositionAndFocus);SetWindowPos(app,haze,0,0,0,0,KeepSizePositionAndFocus);SetWindowPos(disk,app,0,0,0,0,KeepSizePositionAndFocus);
   Check(AboveWindow(haze,disk),"controlled external dimmer initially covers inactive disk");
   ProtectFromHaze(disk,r);
   Check(AboveWindow(disk,haze)&&hazeLifted&&(GetWindowExStyle(disk,ExStyle)&NativeTopmost)==0&&GetForegroundWindow()!=disk,"inactive orb is above recognized haze, without becoming foreground or topmost");
   SetWindowPos(app,IntPtr.Zero,r.Left,r.Top,80,80,0x214);ProtectFromHaze(disk,r);
   Check(AboveWindow(app,disk)&&!hazeLifted,"normal overlapping windows stay in front; original order is restored");
   Check(!IsFocusHazeLayer("FocusHaze.TaskbarOverlay")&&!IsFocusHazeLayer("ordinary app"),"ordinary windows and taskbar are not dimmer layers");
   SetWindowPos(haze,AboveNormal,0,0,0,0,KeepSizePositionAndFocus);ProtectFromHaze(disk,r);
   Check(!hazeLifted&&(GetWindowExStyle(disk,ExStyle)&NativeTopmost)==0,"never promote an unpinned orb over topmost windows");
   string key=null;var region=new System.Drawing.Rectangle(r.Left,r.Top,80,80);
   var holes=new List<NativeRect>{new NativeRect{Left=r.Left+20,Right=r.Left+60,Top=r.Top+20,Bottom=r.Top+60}};
   Check(ApplyFocusCutout(app,region,holes,ref key)&&!CoversArea(app,new NativeRect{Left=r.Left+39,Top=r.Top+39,Right=r.Left+41,Bottom=r.Top+41})&&CoversArea(app,new NativeRect{Left=r.Left+2,Top=r.Top+2,Right=r.Left+5,Bottom=r.Top+5}),"our acrylic excludes the orb yet still covers the surrounding desktop");
   Check(GetForegroundWindow()!=disk&&GetForegroundWindow()!=app&&GetForegroundWindow()!=haze,"QA fixture never held focus");
  }finally{ForgetHaze();foreach(var h in new[]{app,haze,disk})if(h!=IntPtr.Zero)DestroyWindow(h);}
 }
 internal void TestSoftAndFocus(string file){
  var probe=new LensWindow(true){Opacity=0,Left=-26000,Top=-20000};probe.HookLauncherFocus();
  try{
   probe.Show();probe.UpdateLayout();var hwnd=new WindowInteropHelper(probe).Handle;
   probe.ApplyOpacity(.8);probe.SwitchSettings(true);probe.items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));probe.ClickCascade(SettingPage.View,4);
   probe.reflectionPattern=LightPattern.Wave;probe.ClickCascade(SettingPage.OrbStyle,(int)OrbStyle.SoftLight);
   Check(probe.orbStyle==OrbStyle.SoftLight&&probe.ActiveLightPattern==LightPattern.Spots&&probe.reflectionPattern==LightPattern.Wave,"Soft light is a separate material and keeps the opal selection");
   var saved=BackupCodec.Stamp(probe.StateDoc());Check((string)saved.Attribute("orbStyle")=="7","Soft light in validated backup");
   probe.LoadOrbStyle(saved);Check(probe.softLightPattern==LightPattern.Spots&&probe.reflectionPattern==LightPattern.Wave,"independent default spots and other pattern roundtrip");
   probe.ClickCascade(SettingPage.OrbStyle,PatternIndex);probe.ClickCascade(SettingPage.ReflectionPattern,2);
   Check(probe.softLightPattern==LightPattern.Twin&&probe.reflectionPattern==LightPattern.Wave&&(string)BackupCodec.Stamp(probe.StateDoc()).Attribute("softLightPattern")=="2","editing Soft light's optional pattern does not change others");
   probe.ClickCascade(SettingPage.ReflectionPattern,4);
   var map=new WallpaperLight.Map{Mode=2,Border=Colors.Black};map.Add(new WallpaperLight.Display{Area=new Rect(0,0,800,400),Texture=MakeTestTile(Color.FromRgb(18,92,190),Color.FromRgb(205,94,34))});
   int active=0,passive=0;probe.Activated+=(s,e)=>active++;probe.Deactivated+=(s,e)=>passive++;
   foreach(var mode in new[]{false,true}){
    probe.SwitchSettings(mode,true);probe.StopSphereMorph();
    var g=(Grid)(mode?probe.settingDisk:probe.orb).Content;probe.UpdateLayout();probe.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));int size=(int)Math.Round(g.Width);UpdateOrbSample(g,true);
    probe.PaintLight(false);var off=ActualLightFrame(g,size);SaveLightFrame(off,file+"-Soft-neutral-"+mode+".png");
    probe.AdvanceLight(map,new Point(125,170),60,.025);probe.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));var source=((Image)g.Children[4]).Source;
    SendWindowMessage(hwnd,6,new IntPtr(1),IntPtr.Zero);probe.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));var a=ActualLightFrame(g,size);
    SendWindowMessage(hwnd,6,IntPtr.Zero,IntPtr.Zero);probe.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));var b=ActualLightFrame(g,size);
    SaveLightFrame(a,file+"-Soft-active-"+mode+".png");SaveLightFrame(b,file+"-Soft-inactive-"+mode+".png");
    File.AppendAllText(file+"-diag.txt",mode+" "+PixelDifference(a,b)+" "+probe.glassOpacity+" "+g.Opacity+" "+Object.ReferenceEquals(source,((Image)g.Children[4]).Source)+" size "+size+" events "+active+" "+passive+"\n");
    Check(PixelDifference(a,b)==0&&Math.Abs(probe.glassOpacity-.8)<.001&&Math.Abs(g.Opacity-.8)<.001&&Object.ReferenceEquals(source,((Image)g.Children[4]).Source),"same real material, manually selected opacity, and exact pixels across native focus gain/loss for "+mode);
    SaveLightFrame(a,file+"-Soft-active-"+mode+".png");SaveLightFrame(b,file+"-Soft-inactive-"+mode+".png");
   }
   Check(active>0&&passive>0&&GetForegroundWindow()!=hwnd&&(GetWindowExStyle(hwnd,ExStyle)&NativeTopmost)==0,"native focus notifications reached WPF, without actually taking user's foreground");
   File.WriteAllText(file+"-focus.txt","PASS: launcher and settings orb rendered at selected 80% opacity. Native WA_ACTIVE/WA_INACTIVE delivered ("+active+"/"+passive+"); identical before/after pixels; no topmost/foreground takeover.");
  }finally{probe.Close();}
 }
}
}