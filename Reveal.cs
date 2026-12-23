using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Xml.Linq;
using Forms=System.Windows.Forms;

namespace FrostLineLens {
sealed partial class LensWindow {
 enum LensRevealMode{Hover,Click,Hotkey}
 LensRevealMode revealMode;
 public const string RevealShortcut="Ctrl+Shift+F11";
 const int RevealHotkeyId=0x464C;
 const uint RevealModifiers=0x4006,RevealVirtualKey=0x7A; // MOD_NOREPEAT | MOD_CONTROL | MOD_SHIFT, VK_F11
 IntPtr revealHotkeyWindow;
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint vk);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
 bool RevealOnHover {get{return !suppressHover&&sphereMorphDisk==null&&!settingMode&&!exiting&&revealMode==LensRevealMode.Hover;}}
 bool RevealHotkeyAvailable {get{return testMode||(ManagedWidget?fleetHost!=null&&fleetHost.revealHotkeyWindow!=IntPtr.Zero:revealHotkeyWindow!=IntPtr.Zero);}}
 string RevealModeLabel {get{return revealMode==LensRevealMode.Hover?L10n.T("Наведение","Hover"):revealMode==LensRevealMode.Click?L10n.T("Клик","Click"):RevealHotkeyAvailable?RevealShortcut:L10n.T("Клик (клавиши заняты)","Click (hotkey unavailable)");}}
 bool EnsureRevealHotkey(){
  if(ManagedWidget)return EnsureFleetReveal();
  if(RevealHotkeyAvailable)return true;
  var hwnd=new WindowInteropHelper(this).Handle;
  if(hwnd==IntPtr.Zero||!RegisterHotKey(hwnd,RevealHotkeyId,RevealModifiers,RevealVirtualKey))return false;
  revealHotkeyWindow=hwnd;return true;
 }
 void ReleaseRevealHotkey(){
  if(ManagedWidget){SyncFleetReveal();return;}
  if(revealHotkeyWindow==IntPtr.Zero)return;
  UnregisterHotKey(revealHotkeyWindow,RevealHotkeyId);
  revealHotkeyWindow=IntPtr.Zero;
 }
 void SyncRevealHotkey(){
  if(revealMode==LensRevealMode.Hotkey)EnsureRevealHotkey();
  else ReleaseRevealHotkey();
 }
 void RevealOrbClicked(){
  if(settingMode||exiting)return;
  if(revealMode==LensRevealMode.Hotkey&&RevealHotkeyAvailable){if(open)Collapse();return;}
  if(pinned){Collapse();return;}
  pinned=true;closeTimer.Stop();SetOpen(true);
 }
 void ToggleLauncherFromHotkey(){
  if(revealMode!=LensRevealMode.Hotkey||!RevealHotkeyAvailable||menuOpen||exiting)return;
  if(open&&!settingMode&&(testMode||IsLauncherForeground())){Collapse();return;}
  if(!testMode){RevealFromTray();return;}
  pinned=true;closeTimer.Stop();SetOpen(true);
 }
 bool ApplyRevealMode(LensRevealMode next){
  if(next==LensRevealMode.Hotkey&&!EnsureRevealHotkey()){
   if(!testMode)GraphiteTheme.Notice(this,L10n.T("Сочетание занято","Hotkey unavailable"),L10n.T("Не удалось зарегистрировать ","Could not register ")+RevealShortcut+L10n.T(". Режим раскрытия не изменён.",". The reveal mode is unchanged."));
   return false;
  }
  revealMode=next;
  if(next!=LensRevealMode.Hotkey)ReleaseRevealHotkey();
  SaveSettings();
  return true;
 }
 void LoadRevealMode(XElement root){
  LoadIdle(root);int value;
  revealMode=int.TryParse((string)root.Attribute("reveal"),out value)&&value>=0&&value<=2?(LensRevealMode)value:LensRevealMode.Hover;
  if(IsLoaded&&!testMode)SyncRevealHotkey();
 }
 void StoreRevealMode(XElement root){
  StoreIdle(root);root.SetAttributeValue("reveal",(int)revealMode);
 }
 void AddRevealTrayMenu(Forms.ContextMenuStrip root){
  var entry=new Forms.ToolStripMenuItem(L10n.T("Раскрытие ярлыков","Reveal shortcuts"));
  var names=new[]{L10n.T("При наведении","On hover"),L10n.T("По клику","On click"),L10n.T("По клавишам (","With hotkey (")+RevealShortcut+")"};
  for(int i=0;i<names.Length;i++){
   var mode=(LensRevealMode)i;
   var item=new Forms.ToolStripMenuItem(names[i]);
   item.Click+=(s,e)=>{var w=IsFleetHost?PreferredWidget():this;if(w!=null)w.ApplyRevealMode(mode);};
   entry.DropDownItems.Add(item);
  }
  entry.DropDownOpening+=(s,e)=>{
   var w=IsFleetHost?PreferredWidget():this;if(w==null)w=this;
   for(int i=0;i<entry.DropDownItems.Count;i++){
    var item=(Forms.ToolStripMenuItem)entry.DropDownItems[i];
    item.Checked=(int)w.revealMode==i;
   }
   entry.DropDownItems[2].Text=w.RevealHotkeyAvailable||w.revealMode!=LensRevealMode.Hotkey?names[2]:names[2]+L10n.T(" — занято, доступен клик"," — unavailable; click instead");
  };
  root.Items.Add(entry);
 }
 void TestRevealModes(){
  var prev=revealMode;
  var oldSuppress=suppressHover;
  try{
   suppressHover=false;
   LoadRevealMode(new XElement("lens"));Check(RevealOnHover,"old profiles keep hover");
   Check(ApplyRevealMode(LensRevealMode.Click)&&!RevealOnHover,"click-only disables hover");
   RevealOrbClicked();Check(open&&pinned,"click opens click-only mode");
   RevealOrbClicked();Check(!open,"second click collapses");
   Check(ApplyRevealMode(LensRevealMode.Hotkey)&&!RevealOnHover,"hotkey-only disables hover");
   RevealOrbClicked();Check(!open,"left click does not open hotkey-only mode");
   ToggleLauncherFromHotkey();Check(open&&pinned,"hotkey opens and pins launcher");
   ToggleLauncherFromHotkey();Check(!open,"second hotkey collapses");
   var root=StateDoc();Check((string)BackupCodec.Stamp(root).Attribute("reveal")=="2","mode included in backups");
   LoadRevealMode(new XElement("lens",new XAttribute("reveal","9")));Check(revealMode==LensRevealMode.Hover,"invalid saved mode restored to hover");
   LoadRevealMode(root);Check(revealMode==LensRevealMode.Hotkey,"stored hotkey mode restored");
  }finally{if(open)Collapse();revealMode=prev;suppressHover=oldSuppress;}
 }
}}
