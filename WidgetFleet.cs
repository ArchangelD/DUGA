using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Xml.Linq;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace FrostLineLens {
sealed partial class LensWindow {
 sealed class WidgetSlot {
  public string Id,Monitor="";
  public double X=.5,Y=.5;
  public bool Hidden,Missing;
  public LensWindow Window;
  public WidgetSlot(string id){Id=id;}
 }
 const int WidgetLimit=8;
 static readonly string FleetRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FrostLineGraphite");
 static List<WidgetSlot> fleet;
 static string fleetTestRoot;
 static LensWindow fleetHost;
 static bool fleetClosing,fleetRawRegistered;
 static DispatcherTimer fleetDisplayTimer;
 WidgetSlot widgetSlot;
 bool widgetRemoving;
 bool ManagedWidget {get{return widgetSlot!=null&&fleet!=null;}}
 bool IsFleetHost {get{return ManagedWidget&&fleetHost==this;}}
 static string ProfilePath(string root,string id){
  return id=="main"?Path.Combine(root,"settings-v258.xml"):Path.Combine(root,"Widgets",id,"settings.xml");
 }
 static string FleetFile(string root){return Path.Combine(root,"widgets-v258.xml");}
 static double Fraction(double value){return double.IsNaN(value)||double.IsInfinity(value)?.5:Math.Max(0,Math.Min(1,value));}
 static List<WidgetSlot> ReadFleet(string path){
  var slots=new List<WidgetSlot>{new WidgetSlot("main")};
  if(!File.Exists(path))return slots;
  try{
   var doc=XElement.Load(path);
   if(doc.Name!="widgets")return slots;
   foreach(var node in doc.Elements("widget")){
    string id=(string)node.Attribute("id");Guid guid;
    if(id!="main"&&(!Guid.TryParseExact(id,"N",out guid)||slots.Count>=WidgetLimit||slots.Any(w=>w.Id==id)))continue;
    var slot=id=="main"?slots[0]:new WidgetSlot(id);
    slot.Monitor=(string)node.Attribute("monitor")??"";
    double x,y;
    if(double.TryParse((string)node.Attribute("x"),NumberStyles.Float,CultureInfo.InvariantCulture,out x))slot.X=Fraction(x);
    if(double.TryParse((string)node.Attribute("y"),NumberStyles.Float,CultureInfo.InvariantCulture,out y))slot.Y=Fraction(y);
    slot.Hidden=(string)node.Attribute("hidden")=="1";
    if(id!="main")slots.Add(slot);
   }
  }catch(IOException){}catch(System.Xml.XmlException){}catch(UnauthorizedAccessException){}
  return slots;
 }
 static XElement FleetDoc(IEnumerable<WidgetSlot> slots){
  return new XElement("widgets",slots.Select(w=>new XElement("widget",new XAttribute("id",w.Id),new XAttribute("monitor",w.Monitor),
   new XAttribute("x",w.X.ToString("R",CultureInfo.InvariantCulture)),new XAttribute("y",w.Y.ToString("R",CultureInfo.InvariantCulture)),new XAttribute("hidden",w.Hidden?"1":"0"))));
 }
 static void SaveFleet(){
  if(fleet==null)return;
  try{string root=fleetTestRoot??FleetRoot;Directory.CreateDirectory(root);BackupCodec.WriteAtomic(FleetFile(root),FleetDoc(fleet));}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static Forms.Screen FindDisplay(WidgetSlot slot,Forms.Screen[] screens){
  return screens.FirstOrDefault(s=>string.Equals(s.DeviceName,slot.Monitor,StringComparison.OrdinalIgnoreCase));
 }
 static Point DisplayPoint(WidgetSlot slot,Drawing.Rectangle area){
  // Leave the central sphere inside the work area, even after a resolution change.
  double mx=Math.Min(85,area.Width/2.0),my=Math.Min(85,area.Height/2.0);
  return new Point(area.Left+Math.Max(mx,Math.Min(area.Width-mx,slot.X*area.Width)),
                   area.Top+Math.Max(my,Math.Min(area.Height-my,slot.Y*area.Height)));
 }
 public static void StartFleet(Application app){
  fleet=ReadFleet(FleetFile(FleetRoot));
  app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
  foreach(var slot in fleet){
   slot.Window=new LensWindow(false,slot,FleetRoot);
   if(fleetHost==null){fleetHost=slot.Window;app.MainWindow=fleetHost;new WindowInteropHelper(fleetHost).EnsureHandle();}
  }
  fleetHost.CreateTray(true);
  fleetHost.RegisterShortcutSearch();SyncFleetReveal();
  foreach(var slot in fleet)slot.Window.RestoreWidgetDisplay(true);
  SaveFleet();
  fleetDisplayTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
  fleetDisplayTimer.Tick+=(s,e)=>{fleetDisplayTimer.Stop();if(!fleetClosing){foreach(var slot in fleet)slot.Window.RestoreWidgetDisplay(false);SaveFleet();}};
  SystemEvents.DisplaySettingsChanged+=FleetDisplayChanged;
  app.SessionEnding+=(s,e)=>{SaveFleet();foreach(var slot in fleet)slot.Window.SaveSettings();};
  app.Exit+=(s,e)=>SystemEvents.DisplaySettingsChanged-=FleetDisplayChanged;
 }
 static void FleetDisplayChanged(object sender,EventArgs e){
  if(fleetHost==null||fleetClosing)return;
  fleetHost.Dispatcher.BeginInvoke(new Action(()=>{if(fleetClosing)return;fleetDisplayTimer.Stop();fleetDisplayTimer.Start();}));
 }
 void RestoreWidgetDisplay(bool initial){
  if(!ManagedWidget||fleetClosing)return;
  if(string.IsNullOrEmpty(widgetSlot.Monitor)){
   if(widgetSlot.Hidden){widgetSlot.Monitor=Forms.Screen.PrimaryScreen.DeviceName;return;}
   Show();UpdateLayout();CaptureWidgetPlacement();return;
  }
  var display=FindDisplay(widgetSlot,Forms.Screen.AllScreens);
  if(display==null){
   widgetSlot.Missing=true;
   if(IsVisible||exiting)FinishHideToTray();
   return;
  }
  widgetSlot.Missing=false;
  if(widgetSlot.Hidden)return;
  if(!IsVisible)Show();
  UpdateLayout();PlaceWidgetOn(display);
 }
 void PlaceWidgetOn(Forms.Screen display){
  if(!IsVisible||PresentationSource.FromVisual(canvas)==null)return;
  var target=DisplayPoint(widgetSlot,display.WorkingArea);
  var origin=canvas.PointToScreen(LayoutCenter);
  var delta=PresentationSource.FromVisual(canvas).CompositionTarget.TransformFromDevice.Transform(target-origin);
  Left+=delta.X;Top+=delta.Y;
  QueueMask();RefitOpenedSettings(true);
  // A move across a mixed-DPI boundary can update the transform on the next layout pass.
  Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
   if(fleetClosing||!IsVisible||widgetSlot.Missing||!string.Equals(widgetSlot.Monitor,display.DeviceName,StringComparison.OrdinalIgnoreCase)||PresentationSource.FromVisual(canvas)==null)return;
   var current=canvas.PointToScreen(LayoutCenter);
   var correction=PresentationSource.FromVisual(canvas).CompositionTarget.TransformFromDevice.Transform(target-current);
   if(correction.Length>.5){Left+=correction.X;Top+=correction.Y;QueueMask();}
  }));
 }
 void CaptureWidgetPlacement(){
  if(!ManagedWidget||!IsVisible||widgetSlot.Missing||PresentationSource.FromVisual(canvas)==null)return;
  var p=canvas.PointToScreen(LayoutCenter);
  var screen=Forms.Screen.FromPoint(new Drawing.Point((int)p.X,(int)p.Y));
  var area=screen.WorkingArea;
  widgetSlot.Monitor=screen.DeviceName;
  widgetSlot.X=Fraction((p.X-area.Left)/Math.Max(1,area.Width));widgetSlot.Y=Fraction((p.Y-area.Top)/Math.Max(1,area.Height));
  SaveFleet();
 }
 void ReassignWidget(Forms.Screen display){
  if(!ManagedWidget||display==null)return;
  widgetSlot.Monitor=display.DeviceName;widgetSlot.X=widgetSlot.Y=.5;
  widgetSlot.Hidden=widgetSlot.Missing=false;
  RestoreWidgetDisplay(false);SaveSettings();SaveFleet();
 }
 void SetWidgetHidden(bool hidden){
  if(!ManagedWidget)return;
  widgetSlot.Hidden=hidden;SaveFleet();
  if(hidden){if(IsVisible||exiting)FinishHideToTray();}
  else if(!widgetSlot.Missing)RestoreWidgetDisplay(false);
 }
 void MarkWidgetHidden(){if(ManagedWidget&&!widgetSlot.Missing){widgetSlot.Hidden=true;SaveFleet();}}
 void MarkWidgetShown(){if(ManagedWidget&&!widgetSlot.Missing){widgetSlot.Hidden=false;SaveFleet();}}
 static string WidgetName(WidgetSlot slot){
  int i=fleet.IndexOf(slot)+1;
  return i==1?L10n.T("Виджет 1 (основной)","Widget 1 (main)"):L10n.T("Виджет ","Widget ")+i;
 }
 static string DisplayName(Forms.Screen screen){
  int n;string device=screen.DeviceName;int start=device.LastIndexOf("DISPLAY",StringComparison.OrdinalIgnoreCase);
  if(start<0||!int.TryParse(device.Substring(start+7),out n))n=Array.FindIndex(Forms.Screen.AllScreens,s=>s.DeviceName==device)+1;
  return L10n.T("Монитор ","Display ")+n+" · "+screen.Bounds.Width+" × "+screen.Bounds.Height+(screen.Primary?L10n.T(" (основной)"," (primary)"):"");
 }
 static LensWindow PreferredWidget(bool revealModeOnly=false){
  if(fleet==null)return fleetHost;
  var cursor=Forms.Cursor.Position;
  var monitor=Forms.Screen.FromPoint(cursor).DeviceName;
  var options=fleet.Where(s=>!s.Missing&&(!revealModeOnly||s.Window.revealMode==LensRevealMode.Hotkey)).ToArray();
  if(options.Length==0)return null;
  var match=options.Where(s=>s.Monitor==monitor).ToArray();
  if(match.Length==0)match=options;
  return match.OrderBy(s=>s.Hidden?1:0).ThenBy(s=>{
   var screen=FindDisplay(s,Forms.Screen.AllScreens);
   if(screen==null)return double.MaxValue;
   var p=DisplayPoint(s,screen.WorkingArea);
   return (p.X-cursor.X)*(p.X-cursor.X)+(p.Y-cursor.Y)*(p.Y-cursor.Y);
  }).First().Window;
 }
 static void AddWidget(Forms.Screen screen){
  if(fleet.Count>=WidgetLimit)return;
  var slot=new WidgetSlot(Guid.NewGuid().ToString("N")){Monitor=screen.DeviceName};
  int same=fleet.Count(w=>w.Monitor==screen.DeviceName&&!w.Hidden);
  if(same>0){slot.X=.30+(same%3)*.20;slot.Y=.30+(same/3%3)*.20;}
  slot.Window=new LensWindow(fleetTestRoot!=null,slot,fleetTestRoot??FleetRoot);
  if(fleetTestRoot!=null)slot.Window.Opacity=0;
  fleet.Add(slot);
  slot.Window.RestoreWidgetDisplay(true);
  slot.Window.SaveSettings();SaveFleet();SyncFleetReveal();
 }
 static void ExitFleet(){
  if(fleetClosing)return;
  fleetClosing=true;SaveFleet();if(fleetDisplayTimer!=null)fleetDisplayTimer.Stop();
  if(fleetHost!=null){
   fleetHost.UnregisterShortcutSearch();
   if(fleetHost.revealHotkeyWindow!=IntPtr.Zero){UnregisterHotKey(fleetHost.revealHotkeyWindow,RevealHotkeyId);fleetHost.revealHotkeyWindow=IntPtr.Zero;}
   if(fleetRawRegistered){RegisterPopupInput(IntPtr.Zero,false);fleetRawRegistered=false;}
  }
  foreach(var slot in fleet.ToArray())slot.Window.Close();
  Application.Current.Shutdown();
 }
 static void SyncFleetReveal(){
  if(fleetHost==null||fleetClosing)return;
  if(fleet.Any(s=>s.Window.revealMode==LensRevealMode.Hotkey))EnsureFleetReveal();
  else if(fleetHost.revealHotkeyWindow!=IntPtr.Zero){UnregisterHotKey(fleetHost.revealHotkeyWindow,RevealHotkeyId);fleetHost.revealHotkeyWindow=IntPtr.Zero;}
 }
 static bool EnsureFleetReveal(){
  if(fleetHost==null)return false;
  if(fleetHost.revealHotkeyWindow!=IntPtr.Zero)return true;
  var hwnd=new WindowInteropHelper(fleetHost).Handle;
  if(hwnd==IntPtr.Zero||!RegisterHotKey(hwnd,RevealHotkeyId,RevealModifiers,RevealVirtualKey))return false;
  fleetHost.revealHotkeyWindow=hwnd;return true;
 }
 static void SyncFleetRawInput(){
  if(fleetClosing||fleetHost==null)return;
  bool want=fleet.Any(w=>w.Window.popupInputRegistered);
  if(want==fleetRawRegistered)return;
  fleetRawRegistered=want?RegisterPopupInput(new WindowInteropHelper(fleetHost).Handle,true):!RegisterPopupInput(IntPtr.Zero,false);
 }
 static void DispatchFleetRawInput(IntPtr input){
  foreach(var slot in fleet.ToArray())if(slot.Window.popupInputRegistered)slot.Window.OnPopupInput(input);
 }
 void AddFleetTrayMenu(Forms.ContextMenuStrip root){
  var entry=new Forms.ToolStripMenuItem(L10n.T("Виджеты","Widgets"));
  entry.DropDownItems.Add(new Forms.ToolStripMenuItem("…"));
  entry.DropDownOpening+=(s,e)=>PopulateFleetMenu(entry);
  root.Items.Add(entry);
 }
 void PopulateFleetMenu(Forms.ToolStripMenuItem entry){
   foreach(Forms.ToolStripItem old in entry.DropDownItems.Cast<Forms.ToolStripItem>().ToArray())old.Dispose();
   entry.DropDownItems.Clear();
   var add=new Forms.ToolStripMenuItem(L10n.T("Добавить виджет","Add widget")){Enabled=fleet.Count<WidgetLimit};
   foreach(var display in Forms.Screen.AllScreens){
    var d=display;add.DropDownItems.Add(DisplayName(d),null,(a,b)=>Dispatcher.BeginInvoke(new Action(()=>AddWidget(d))));
   }
   entry.DropDownItems.Add(add);entry.DropDownItems.Add(new Forms.ToolStripSeparator());
   foreach(var slot in fleet){
    var name=WidgetName(slot);
    var w=slot.Window;
    var group=new Forms.ToolStripMenuItem(name+(slot.Missing?L10n.T(" · монитор отключён"," · display disconnected"):slot.Hidden?L10n.T(" · скрыт"," · hidden"):""));
    var show=new Forms.ToolStripMenuItem(slot.Hidden||!w.IsVisible?L10n.T("Показать","Show"):L10n.T("Скрыть","Hide")){Enabled=!slot.Missing};
    show.Click+=(a,b)=>Dispatcher.BeginInvoke(new Action(()=>w.SetWidgetHidden(w.IsVisible)));
    group.DropDownItems.Add(show);
    var settings=new Forms.ToolStripMenuItem(L10n.T("Настройки","Settings")){Enabled=!slot.Missing};
    settings.Click+=(a,b)=>Dispatcher.BeginInvoke(new Action(()=>{w.SetWidgetHidden(false);w.RevealFromTray();w.SwitchSettings(true);}));
    group.DropDownItems.Add(settings);
    var search=new Forms.ToolStripMenuItem(L10n.T("Поиск ярлыков…","Search shortcuts…")){Enabled=!slot.Missing};
    search.Click+=(a,b)=>Dispatcher.BeginInvoke(new Action(()=>{w.SetWidgetHidden(false);w.ShowShortcutSearch();}));
    group.DropDownItems.Add(search);
    var move=new Forms.ToolStripMenuItem(L10n.T("Переместить на монитор","Move to display"));
    foreach(var display in Forms.Screen.AllScreens){
     var d=display;var item=new Forms.ToolStripMenuItem(DisplayName(d)){Checked=slot.Monitor==d.DeviceName};
     item.Click+=(a,b)=>Dispatcher.BeginInvoke(new Action(()=>w.ReassignWidget(d)));move.DropDownItems.Add(item);
    }
    group.DropDownItems.Add(move);
    if(slot.Id!="main"){
     var remove=new Forms.ToolStripMenuItem(L10n.T("Убрать виджет…","Remove widget…"));
     remove.Click+=(a,b)=>Dispatcher.BeginInvoke(new Action(()=>{
      if(MessageBox.Show(L10n.T("Убрать этот шар? Его профиль останется на диске.","Remove this orb? Its profile will remain on disk."),"DUGA",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
      w.widgetRemoving=true;fleet.Remove(slot);w.Close();SaveFleet();SyncFleetReveal();SyncFleetRawInput();
     }));group.DropDownItems.Add(remove);
    }
    entry.DropDownItems.Add(group);
   }
   GraphiteTrayRenderer.Apply((Forms.ToolStripDropDownMenu)entry.DropDown);
 }
 void TestWidgetFleet(string file){
  string folder=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file)),"FleetFixture-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(folder);
  var a=new WidgetSlot("main"){Monitor="DISPLAY1",X=.31,Y=.72};
  var b=new WidgetSlot(Guid.NewGuid().ToString("N")){Monitor="DISPLAY2",X=.65,Y=.42,Hidden=true};
  var state=FleetDoc(new[]{a,b});BackupCodec.WriteAtomic(FleetFile(folder),state);
  var restored=ReadFleet(FleetFile(folder));
  Check(restored.Count==2&&restored[1].Hidden&&restored[1].Monitor=="DISPLAY2"&&Math.Abs(restored[1].X-.65)<.0001,"fleet persists monitor, hidden state and monitor-relative position");
  var bounds=new Drawing.Rectangle(-1920,0,1920,1080);
  var point=DisplayPoint(restored[1],bounds);
  Check(point.X<0&&Math.Abs(point.X-(-1920+.65*1920))<.01,"monitor-relative negative-origin placement");
  Check(FindDisplay(new WidgetSlot("x"){Monitor="__DUGA_DISCONNECTED_TEST__"},Forms.Screen.AllScreens)==null,"missing monitor cannot silently remap");
  var one=new LensWindow(true,a,folder);var two=new LensWindow(true,b,folder);
  try{
   one.labels[0]="Widget A";two.labels[0]="Widget B";one.layoutSize[0]=GeometryDefaults[0];two.layoutSize[0]=GeometryMax[0];one.glassOpacity=.8;two.glassOpacity=.95;one.iconHoverStyle=IconHoverStyle.SoftGlow;two.iconHoverStyle=IconHoverStyle.Off;
   Directory.CreateDirectory(Path.GetDirectoryName(one.config));Directory.CreateDirectory(Path.GetDirectoryName(two.config));
   var doc1=one.StateDoc();doc1.SetAttributeValue("language",L10n.Code);var doc2=two.StateDoc();doc2.SetAttributeValue("language",L10n.Code);
   BackupCodec.WriteAtomic(one.config,doc1);BackupCodec.WriteAtomic(two.config,doc2);
   one.labels[0]="temporary";two.labels[0]="temporary";one.iconHoverStyle=IconHoverStyle.Sweep;two.iconHoverStyle=IconHoverStyle.Sweep;one.LoadSettings(SystemParameters.WorkArea);two.LoadSettings(SystemParameters.WorkArea);
   Check(one.config!=two.config&&one.labels[0]=="Widget A"&&two.labels[0]=="Widget B"&&one.glassOpacity==.8&&two.glassOpacity==.95&&one.layoutSize[0]!=two.layoutSize[0],"independent settings, shortcuts and sizes round-trip");
   Check(one.iconHoverStyle==IconHoverStyle.SoftGlow&&two.iconHoverStyle==IconHoverStyle.Off,"independent hover appearance per widget round-trip");
   var h1=new WindowInteropHelper(one).EnsureHandle();var h2=new WindowInteropHelper(two).EnsureHandle();
   Check(h1!=IntPtr.Zero&&h2!=IntPtr.Zero&&h1!=h2,"two distinct native widget windows");
   one.SetOpen(true);two.SetOpen(false);
   Check(one.open&&!two.open&&one.items[0].IsHitTestVisible&&!two.items[0].IsHitTestVisible,"independent reveal state");
   // Exercise manager menu and topology with zero-opacity test windows and an isolated manifest.
   fleetTestRoot=folder;fleet=new List<WidgetSlot>{a,b};fleetHost=one;a.Window=one;b.Window=two;
   one.Opacity=two.Opacity=0;one.CreateTray(false);
   Check(one.tray!=null&&!one.tray.Visible&&two.tray==null,"one shared tray only");
   var menu=(Forms.ToolStripMenuItem)one.trayMenu.Items[7];one.PopulateFleetMenu(menu);
   Check(menu.DropDownItems.Count==4&&((Forms.ToolStripMenuItem)menu.DropDownItems[0]).DropDownItems.Count==Forms.Screen.AllScreens.Length,"tray exposes both widgets and connected monitors");
   var display=Forms.Screen.PrimaryScreen;
   a.Monitor=b.Monitor=display.DeviceName;a.Hidden=b.Hidden=false;
   one.RestoreWidgetDisplay(false);two.RestoreWidgetDisplay(false);
   Check(one.IsVisible&&two.IsVisible,"both widgets visible independently");
   two.SetWidgetHidden(true);Check(one.IsVisible&&!two.IsVisible&&b.Hidden,"hide only the selected widget");
   two.SetWidgetHidden(false);Check(two.IsVisible&&!b.Hidden,"show restores selected widget");
   b.Monitor="__DUGA_DISCONNECTED_TEST__";two.RestoreWidgetDisplay(false);
   Check(one.IsVisible&&!two.IsVisible&&b.Missing&&!b.Hidden&&b.Monitor=="__DUGA_DISCONNECTED_TEST__","display loss preserves desired visibility and binding");
   b.Monitor=display.DeviceName;two.RestoreWidgetDisplay(false);
   Check(two.IsVisible&&!b.Missing&&!b.Hidden,"display reconnect restores window");
   var other=Forms.Screen.AllScreens.FirstOrDefault(d=>!d.Primary);
   if(other!=null){
    two.ReassignWidget(other);
    Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));two.UpdateLayout();
    var pt=two.canvas.PointToScreen(LayoutCenter);
    Check(Forms.Screen.FromPoint(new Drawing.Point((int)pt.X,(int)pt.Y)).DeviceName==other.DeviceName&&a.Monitor==display.DeviceName&&one.IsVisible,"second widget lands on the actual second display; first stays put");
   }
   AddWidget(display);Check(fleet.Count==3&&fleet[2].Window.IsVisible&&fleet[2].Window.tray==null&&fleet[2].Window.config.StartsWith(folder,StringComparison.OrdinalIgnoreCase),"actual add command creates independent third widget and no tray icon");
   one.PopulateFleetMenu(menu);Check(menu.DropDownItems.Count==5,"tray updates after adding widget");
   Check(ReadFleet(FleetFile(folder)).Count==3,"manager persists newly added widget");
  }finally{
   fleetClosing=true;
   if(fleet!=null){foreach(var slot in fleet.ToArray())slot.Window.Close();}
   else{one.Close();two.Close();}
   fleet=null;fleetHost=null;fleetTestRoot=null;fleetClosing=false;
  }
 }
}
}
