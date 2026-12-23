using System;
using System.IO;
using System.Reflection;
using System.Windows.Interop;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace FrostLineLens {
sealed partial class LensWindow {
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run", RunValue="FrostLineLens";
 static string ExePath {get{return Assembly.GetExecutingAssembly().Location;}}
 static string LegacyStartupCommand {get{return "\""+ExePath+"\"";}}
 static string StartupCommand {get{return LegacyStartupCommand+" --startup";}}
 static bool ThisStartup(string command){return string.Equals(command,StartupCommand,StringComparison.OrdinalIgnoreCase)||string.Equals(command,LegacyStartupCommand,StringComparison.OrdinalIgnoreCase);}
 Forms.NotifyIcon tray;
 Forms.ContextMenuStrip trayMenu;
 Forms.ToolStripMenuItem startupEntry;
 Drawing.Icon trayArt;
 void CreateTray(bool visible){
  if(tray!=null)return;
  trayArt=Drawing.Icon.ExtractAssociatedIcon(ExePath);
  trayMenu=new Forms.ContextMenuStrip();
  trayMenu.Items.Add(L10n.T("Показать DUGA","Show DUGA"),null,(s,e)=>QueueRevealFromTray());
  startupEntry=new Forms.ToolStripMenuItem(L10n.T("Запускать с Windows","Start with Windows"));
  startupEntry.Click+=(s,e)=>ToggleStartup();
  trayMenu.Opening+=(s,e)=>UpdateStartupMenu();
  trayMenu.Items.Add(startupEntry);
  var searchEntry=new Forms.ToolStripMenuItem(L10n.T("Поиск ярлыков…","Search shortcuts…"),null,(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{var w=IsFleetHost?PreferredWidget():this;if(w!=null){if(w.ManagedWidget)w.SetWidgetHidden(false);w.ShowShortcutSearch();}})));
  trayMenu.Opening+=(s,e)=>searchEntry.ShortcutKeyDisplayString=shortcutSearchWindow==IntPtr.Zero?"":ShortcutSearchKeys;
  trayMenu.Items.Add(searchEntry);
  trayMenu.Items.Add(L10n.T("Управление ярлыками…","Manage shortcuts…"),null,(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{var w=IsFleetHost?PreferredWidget():this;if(w!=null){if(w.ManagedWidget)w.SetWidgetHidden(false);w.OpenShortcutOrganizer(false);}})));
  AddRevealTrayMenu(trayMenu);
  var undoEntry=new Forms.ToolStripMenuItem(L10n.T("Отменить действие с ярлыком","Undo shortcut change"),null,(s,e)=>{var w=IsFleetHost?PreferredWidget():this;if(w!=null)w.UndoShortcutEdit();});
  trayMenu.Items.Add(undoEntry);trayMenu.Opening+=(s,e)=>{var w=IsFleetHost?PreferredWidget():this;undoEntry.Enabled=w!=null&&w.CanUndoShortcutEdit;};
  AddLanguageTrayMenu(trayMenu);
  if(IsFleetHost)AddFleetTrayMenu(trayMenu);
  trayMenu.Items.Add(new Forms.ToolStripSeparator());
  trayMenu.Items.Add(L10n.T("Выйти из DUGA","Exit DUGA"),null,(s,e)=>{if(IsFleetHost)ExitFleet();else Close();});
  GraphiteTrayRenderer.Apply(trayMenu);
  tray=new Forms.NotifyIcon{Icon=trayArt??Drawing.SystemIcons.Application,Text=Entry.TrayStatus,ContextMenuStrip=trayMenu,Visible=visible};
  if(visible){RegisterShortcutSearch();UpdateStartupMenu();}
  tray.MouseUp+=OnTrayMouseUp;
 }
 void DisposeTray(){UnregisterShortcutSearch();
  if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;}
  if(trayMenu!=null){trayMenu.Dispose();trayMenu=null;}
  if(trayArt!=null){trayArt.Dispose();trayArt=null;}
 }
 void OnTrayMouseUp(object sender,Forms.MouseEventArgs e){
  if(e.Button==Forms.MouseButtons.Left)QueueRevealFromTray();
 }
 void QueueRevealFromTray(){
  Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(()=>{var w=IsFleetHost?PreferredWidget():this;if(w!=null)w.RevealFromTray();}));
 }
 void RevealFromTray(){
  if(ManagedWidget&&widgetSlot.Missing)return;
  if(centerFolding)FinishCenterFold();else if(exiting)FinishHideToTray();
  if(ManagedWidget){if(!IsVisible)SetWidgetHidden(false);MarkWidgetShown();}
  if(WindowState==System.Windows.WindowState.Minimized)WindowState=System.Windows.WindowState.Normal;
  if(!IsVisible)Show();
  FitNativeCanvas(new WindowInteropHelper(this).Handle);
  if(!settingMode){outsideSince=-1;suppressHover=false;pinned=true;closeTimer.Stop();SetOpen(true);}
  ResumeFocusBackdrop();
  var hwnd=new WindowInteropHelper(this).Handle;
  if(hwnd!=IntPtr.Zero){
   SetWindowPos(hwnd,Topmost?AboveNormal:IntPtr.Zero,0,0,0,0,KeepSizePositionAndFocus|0x40);
   FocusLauncherOnRequest(true);
  }
  QueueMask();
 }
 static string ReadStartup(){
  using(var key=Registry.CurrentUser.OpenSubKey(RunKey))
   return key==null?null:key.GetValue(RunValue,null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
 }
 void UpdateStartupMenu(){
  if(startupEntry==null){UpdateSettingsCaption(6);return;}
  try{
   var current=ReadStartup();
   startupEntry.Checked=ThisStartup(current);
   startupEntry.Text=!startupEntry.Checked&&!string.IsNullOrEmpty(current)?L10n.T("Запускать эту версию с Windows","Start this version with Windows"):L10n.T("Запускать с Windows","Start with Windows");
   startupEntry.Enabled=true;UpdateSettingsCaption(6);
  }catch(System.Security.SecurityException){startupEntry.Enabled=false;}
   catch(UnauthorizedAccessException){startupEntry.Enabled=false;}
 }
 void ToggleStartup(){
  try{
   using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
    if(key==null)throw new IOException(L10n.T("Windows не открыла настройки автозапуска.","Windows could not open startup settings."));
    if(ThisStartup(key.GetValue(RunValue) as string))key.DeleteValue(RunValue,false);
    else key.SetValue(RunValue,StartupCommand,RegistryValueKind.String);
   }
   if(ManagedWidget){fleetHost.UpdateStartupMenu();foreach(var slot in fleet)slot.Window.UpdateSettingsCaption(6);}else UpdateStartupMenu();
  }catch(UnauthorizedAccessException e){ReportStartupError(e);}
   catch(System.Security.SecurityException e){ReportStartupError(e);}
   catch(IOException e){ReportStartupError(e);}
 }
 void ReportStartupError(Exception e){GraphiteTheme.Notice(this,L10n.T("Не удалось изменить автозапуск","Could not change startup"),e.Message);}
 void TestTray(){
  CreateTray(false);
  try{
   Check(trayArt!=null&&!tray.Visible&&tray.Text==Entry.TrayStatus&&trayMenu.Items.Count==9,"tray points to the built-in orb and has explicit status");
   if(!Forms.SystemInformation.HighContrast){
    Check(trayMenu.Renderer is GraphiteTrayRenderer,"graphite tray renderer");
    foreach(var item in new[]{(Forms.ToolStripMenuItem)trayMenu.Items[4],(Forms.ToolStripMenuItem)trayMenu.Items[6]})
     Check(item.DropDown.Renderer is GraphiteTrayRenderer&&item.DropDown.BackColor==trayMenu.BackColor,"graphite tray submenu renderer");
    trayMenu.PerformLayout();
    Check(trayMenu.Region!=null&&!trayMenu.Region.IsVisible(0,0)&&trayMenu.Region.IsVisible(trayMenu.Width/2,1),"rounded native tray region");
   }
   Check(StartupCommand=="\""+ExePath+"\" --startup"&&ThisStartup(LegacyStartupCommand)&&!ThisStartup(LegacyStartupCommand+" --other")&&File.Exists(ExePath)&&!startupEntry.Checked,"startup targets this EXE with a quoted path and is not changed on launch");
  }finally{DisposeTray();}
 }
}}
