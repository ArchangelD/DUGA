using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Xml.Linq;
using Microsoft.Win32;

namespace FrostLineLens {
static class Entry {
 const string InstanceKey=@"Local\FrostLine-Lens-Desktop-Widget";
 internal static readonly Version CurrentVersion=typeof(Entry).Assembly.GetName().Version;
 internal static string VersionLabel(Version v){return v.ToString(v.Build>0||v.Revision>0?4:2);}
 internal static string TrayStatus {get{return L10n.T("DUGA "+VersionLabel(CurrentVersion)+" — запущена","DUGA "+VersionLabel(CurrentVersion)+" is running");}}
 static bool OtherInstance(out Version runningVersion) {
  runningVersion=null;
  bool found=false;
  using(var current=Process.GetCurrentProcess()) {
   foreach(var name in new[]{"DUGA","FrostLine-Graphite-Arcs","FrostLine-Lens-Test"})
    foreach(var p in Process.GetProcessesByName(name))
     using(p) {try {
      if(p.Id==current.Id||p.SessionId!=current.SessionId)continue;
      var path=p.MainModule.FileName;
      if(String.Equals(path,current.MainModule.FileName,StringComparison.OrdinalIgnoreCase))continue;
      found=true;
      var v=FileVersionInfo.GetVersionInfo(path);
      var other=new Version(v.FileMajorPart,v.FileMinorPart,v.FileBuildPart,v.FilePrivatePart);
      if(other.Major>0&&other!=CurrentVersion){runningVersion=other;return true;}
     }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}catch(IOException){}}
  }
  return found;
 }
 internal static bool ShouldNotifyConflict(string[] args, bool interactive, bool legacyStartup, Version running){
  return interactive&&args.Length==0&&!legacyStartup&&running!=null&&running!=CurrentVersion;
 }
 static bool LegacyStartupInvocation(){
  try{
   using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
    return key!=null&&String.Equals(key.GetValue("FrostLineLens") as string,"\""+typeof(Entry).Assembly.Location+"\"",StringComparison.OrdinalIgnoreCase);
  }catch(UnauthorizedAccessException){return false;}catch(System.Security.SecurityException){return false;}
 }
 static void NotifyConflict(string[] args,Version running){
  if(!ShouldNotifyConflict(args,Environment.UserInteractive,LegacyStartupInvocation(),running))return;
  var old=VersionLabel(running);var next=VersionLabel(CurrentVersion);
  MessageBox.Show("DUGA "+old+" уже работает; "+next+" не запущена. В трее выберите «Выйти из DUGA», затем откройте новую версию.\n\nDUGA "+old+" is still running; "+next+" has not started. Choose Exit DUGA in the tray, then open the new version.","DUGA",MessageBoxButton.OK,MessageBoxImage.Information);
 }
 [STAThread] public static void Main(string[] args) {
  try {
   var app=new Application();
   GraphiteTheme.Apply(app);
   if(args.Length>0 && (args[0]=="--self-test"||args[0]=="--self-test-en")) {
    if(args.Length!=2) { Environment.ExitCode=2; return; }
    L10n.Russian=args[0]=="--self-test";new LensWindow(true).SelfTest(args[1]); return;
   }
   if(args.Length==2&&args[0]=="--contour-test"){new LensWindow(true).TestContour(args[1]);return;}
   if(args.Length==2&&args[0]=="--live-reflections"){new LensWindow(true).LiveLightTest(args[1],true);return;}
   if(args.Length==2&&args[0]=="--branch-axis"){new LensWindow(true).BranchAxisTest(args[1]);return;}
   if(args.Length==2&&args[0]=="--focus-test"){new LensWindow(true).TestSoftAndFocus(args[1]);return;}
   if(args.Length==2&&args[0]=="--idle-live-test"){new LensWindow(true).LiveIdleTest(args[1]);return;}
   if(args.Length==2&&args[0]=="--wallpaper-source-test"){WallpaperLight.VerifyWindowsSource(args[1]);return;}
   if((args.Length>=3&&args.Length<=5)&&args[0]=="--wallpaper-preview"){new LensWindow(true).ExportWallpaperPreview(args[1],args[2],args.Length>=4?int.Parse(args[3]):0,args.Length==5&&args[4]=="soft");return;}
   if(args.Length==2&&args[0]=="--locale-test"){new LensWindow(true).TestLanguage(args[1]); return;}
   if(args.Length==2&&args[0]=="--export-icon"){
    new LensWindow(true).ExportAppIcon(args[1]); return;
   }
   bool first;
   using(var gate=new System.Threading.Mutex(false,InstanceKey,out first)) {
    Version running;
    bool other=OtherInstance(out running);
    if(!first||other){NotifyConflict(args,running);return;}
    LensWindow.StartFleet(app);app.Run();
   }
  } catch(Exception e) {
   if(args.Length>1 && (args[0]=="--self-test"||args[0]=="--self-test-en"||args[0]=="--export-icon"||args[0]=="--wallpaper-preview"||args[0]=="--contour-test"||args[0]=="--live-reflections"||args[0]=="--branch-axis"||args[0]=="--focus-test"||args[0]=="--idle-live-test"||args[0]=="--locale-test")) { File.WriteAllText(args[1]+".error.txt",e.ToString()); Environment.ExitCode=1; }
   else MessageBox.Show(L10n.T("Не удалось запустить DUGA:\n","Could not start DUGA:\n")+e.Message,L10n.T("FrostLine — Линза","DUGA"));
  }
 }
}
sealed partial class LensWindow : Window {
 const double W=264,H=264, Ox=105,Oy=105, R=27;
 readonly Canvas canvas=new Canvas{Width=W,Height=H,ClipToBounds=false};
 readonly Stopwatch pointerClock=Stopwatch.StartNew();
 long outsideSince=-1;
 bool menuState;
 bool menuOpen{get{return menuState;}set{if(menuState!=value){menuState=value;IdleState(true);}}}
 readonly DispatcherTimer closeTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(60)};
 readonly Button orb;
 readonly Button[] items=new Button[8];
 readonly Dictionary<string,ImageSource> iconCache=new Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
 readonly System.Windows.Shapes.Path[] wires=new System.Windows.Shapes.Path[8];
 readonly Ellipse[] tips=new Ellipse[8];
 readonly double[] spans=new double[8];
 readonly string[] arcData={
 "M131 250 A119 119 0 0 1 250 131 L250 92",
 "M334 166 A119 119 0 0 1 369 250 L408 250",
 "M369 250 A119 119 0 0 1 250 369 L250 408",
 "M166 334 A119 119 0 0 1 131 250 L92 250",
 "M169 172 C160 155 150 151 131 131","M327 172 C344 161 351 150 369 131",
 "M327 327 C344 342 353 351 369 369","M171 328 C155 342 150 353 131 369"};
 readonly Stopwatch motionClock=new Stopwatch();
 bool motionRunning;
 double phase,motionFrom,motionTo,motionDuration, extraPhase,extraFrom,extraTo;
 Button addQuick;
 int ncResult,transitionResult,backdropResult;
 readonly List<string> labels=new List<string>{L10n.T("Проводник","File Explorer"),L10n.T("Браузер","Browser"),L10n.T("Музыка","Music"),L10n.T("Блокнот","Notepad"),L10n.T("Настройки","Settings")};
 double glassOpacity=.90;
 int page;
 int Pages {get{return Math.Max(1,(labels.Count+7)/8);}}
 int VisibleCount {get{return settingMode?SettingCount:Math.Min(8,labels.Count-page*8);}}
 string SlotLabel(int i){if(settingMode)return SettingName(i);int idx=page*8+i;return idx<labels.Count?labels[idx]:"";}
 readonly string[] paths={
  "M3 7 L10 7 12 9 21 9 21 19 3 19 Z M3 7 L3 5 10 5 12 7",
  "M21 12 A9 9 0 1 1 3 12 A9 9 0 1 1 21 12 M3 12 L21 12 M12 3 Q19 12 12 21 Q5 12 12 3",
  "M8 18 L8 7 19 4 19 15 M8 18 A2.5 2 0 1 1 3 18 A2.5 2 0 1 1 8 18 M19 15 A2.5 2 0 1 1 14 15 A2.5 2 0 1 1 19 15",
  "M4 4 L20 4 20 20 4 20 Z M8 8 L16 8 M8 12 L16 12 M8 16 L13 16",
  "M4 6 L20 6 M4 12 L20 12 M4 18 L20 18 M9 4 L9 8 M15 10 L15 14 M8 16 L8 20"};
 readonly Point[] centers={new Point(132,8.4),new Point(255.6,132),new Point(132,255.6),new Point(8.4,132),new Point(44.5147,44.5147),new Point(219.4853,44.5147),new Point(219.4853,219.4853),new Point(44.5147,219.4853)};
 readonly List<string> targets=new List<string>{"explorer.exe","https://www.google.com/",Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),"notepad.exe","ms-settings:"};
 readonly Border hint=new Border{Visibility=Visibility.Collapsed,CornerRadius=new CornerRadius(7),BorderThickness=new Thickness(1),BorderBrush=BrushFrom("#65564A"),Background=BrushFrom("#F414181F"),Padding=new Thickness(9,4,9,4),IsHitTestVisible=false};
 readonly TextBlock hintText=new TextBlock{Foreground=BrushFrom("#F1E8DA"),FontSize=12};
 readonly bool testMode;
 readonly string config;
 bool open,pinned,dragging,suppressHover;
 Point down;
 static SolidColorBrush BrushFrom(string s){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));}
 static LinearGradientBrush Linear(string a,string b){return new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a),(Color)ColorConverter.ConvertFromString(b),64);}
 static RadialGradientBrush Radial(string a,string b,double x,double y){
  var g=new RadialGradientBrush((Color)ColorConverter.ConvertFromString(a),(Color)ColorConverter.ConvertFromString(b));
  g.GradientOrigin=new Point(x,y);g.Center=new Point(x,y);g.RadiusX=.84;g.RadiusY=.84;return g;
 }
 bool orbDpiQueued;
 void QueueOrbDpiRefresh(DpiScale oldScale,DpiScale newScale){
  if(oldScale.DpiScaleX==newScale.DpiScaleX&&oldScale.DpiScaleY==newScale.DpiScaleY)return;
  if(orbDpiQueued||Dispatcher.HasShutdownStarted)return;
  orbDpiQueued=true;
  Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
   orbDpiQueued=false;
   // Read the final Visual DPI, once per disk; UpdateOrbSample's cache key
   // includes physical size/density and preserves live and liquid layers.
   if(orb!=null)UpdateOrbSample((Grid)orb.Content);
   if(settingDisk!=null)UpdateOrbSample((Grid)settingDisk.Content);
   RefreshVisibleIconResolution();
  }));
 }
 public LensWindow(bool testing):this(testing,null,FleetRoot){}
 LensWindow(bool testing,WidgetSlot slot,string profileRoot) {
  widgetSlot=slot;config=ProfilePath(profileRoot,slot==null?"main":slot.Id);
  testMode=testing; Icon=DugaBrand.AtSize(32); Title="DUGA 2.81";Width=FullW;Height=FullH;WindowStyle=WindowStyle.None;
  ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;ShowActivated=false;UseLayoutRounding=true;
  Canvas.SetLeft(canvas,FrameX);Canvas.SetTop(canvas,FrameY);frame.Children.Add(canvas);Content=frame;FontFamily=new FontFamily("Segoe UI"); WindowStartupLocation=WindowStartupLocation.Manual;
  var wa=SystemParameters.WorkArea;Left=Math.Max(wa.Left,wa.Right-(W+2*MarginSpace)-36)-ExtraX;Top=Math.Max(wa.Top,wa.Bottom-(H+2*MarginSpace)-30)-ExtraY;
  if(!testing)LoadSettings(wa);

  SourceInitialized+=(s,e)=>ConfigureTransparentWindow();
  CreateArcs();
  for(int i=0;i<items.Length;i++){
   int idx=i;var b=RoundButton(40,false,paths[i%paths.Length]);items[i]=b;
   Place(b,centers[i].X-20,centers[i].Y-20,40,40);b.Opacity=0;b.Visibility=Visibility.Collapsed;
   System.Windows.Automation.AutomationProperties.SetName(b,SlotLabel(i));
   b.MouseEnter+=(s,e)=>{outsideSince=-1;ShowHint(SlotLabel(idx),centers[idx]);};
   b.MouseLeave+=(s,e)=>{hint.Visibility=Visibility.Collapsed;QueueMask();Schedule();};
   b.GotKeyboardFocus+=(s,e)=>{ShowHint(SlotLabel(idx),centers[idx]);};
   b.LostKeyboardFocus+=(s,e)=>{hint.Visibility=Visibility.Collapsed;QueueMask();};
   b.Click+=(s,e)=>Launch(idx);
   b.MouseRightButtonUp+=(s,e)=>{if(!settingMode){e.Handled=true;OpenShortcutCommands(idx);}};
   UpdateIcon(idx);HookShortcutDrag(b,()=>new MoveRef(page*8+idx));
   b.PreviewKeyDown+=(s,e)=>{int step=Step(e.Key);if(step!=0){if(VisibleCount>0)items[(idx+step+RevealedCount)%RevealedCount].Focus();e.Handled=true;}};
  }
  // WPF can route same-scale notifications from visuals as an icon tree is
  // attached. Never treat those events as a change of the orb's material.
  DpiChanged+=(s,e)=>QueueOrbDpiRefresh(e.OldDpi,e.NewDpi);
  orb=RoundButton(2*R,true,"M10 10 L14 10 14 14 10 14 Z M6 12 L7 12 M17 12 L18 12 M12 6 L12 7 M12 17 L12 18");
  System.Windows.Automation.AutomationProperties.SetName(orb,L10n.T("Линза. Раскрыть ярлыки","DUGA orb. Show shortcuts"));
  Place(orb,Ox,Oy,2*R,2*R);
  orb.MouseEnter+=(s,e)=>{if(exiting||!PermitHoverAfterIdle())return;outsideSince=-1;if(RevealOnHover)SetOpen(true);};
  orb.MouseLeave+=(s,e)=>{if(!centerFolding)suppressHover=false;Schedule();};
  orb.Click+=(s,e)=>RevealOrbClicked();
  orb.MouseRightButtonUp+=CenterRightGesture;
  HookSphereDrag(orb);
  orb.PreviewKeyDown+=(s,e)=>{int step=Step(e.Key);if(step==0)return;pinned=true;closeTimer.Stop();SetOpen(true);items[step>0?0:RevealedCount-1].Focus();e.Handled=true;};
   hint.MaxWidth=240;hintText.TextTrimming=TextTrimming.CharacterEllipsis;
  addQuick=Quick("＋",L10n.T("Добавить ярлык","Add shortcut"),118,162,28);
  var pick=new ContextMenu();HookPopupDismiss(pick);
  var fileItem=new MenuItem{Header=L10n.T("Файл или программа…","File or app…")};fileItem.Click+=(s,e)=>AddSlot(false);pick.Items.Add(fileItem);
  var folderItem=new MenuItem{Header=L10n.T("Папка…","Folder…")};folderItem.Click+=(s,e)=>AddSlot(true);pick.Items.Add(folderItem);var group=new MenuItem{Header=VirtualTitle+"…"};group.Click+=(s,e)=>EditVirtualShortcut();pick.Items.Add(group);
  var organizer=new MenuItem{Header=L10n.T("Управление ярлыками…","Manage shortcuts…")};organizer.Click+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>OpenShortcutOrganizer(false)));pick.Items.Add(organizer);
  var previous=new MenuItem{Header=L10n.T("Предыдущая страница","Previous page")};previous.Click+=(s,e)=>ChangePage(-1);pick.Items.Add(previous);
  var next=new MenuItem{Header=L10n.T("Следующая страница","Next page")};next.Click+=(s,e)=>ChangePage(1);pick.Items.Add(next);
  pick.Opened+=(s,e)=>{previous.Header=L10n.T("Предыдущая страница","Previous page");next.Header=L10n.T("Следующая страница","Next page");previous.Visibility=next.Visibility=Pages>1?Visibility.Visible:Visibility.Collapsed;menuOpen=true;fileItem.Header=L10n.T("Файл или программа…","File or app…");folderItem.Header=L10n.T("Папка…","Folder…");group.Header=VirtualTitle+"…";organizer.Header=L10n.T("Управление ярлыками…","Manage shortcuts…");};pick.Closed+=(s,e)=>{menuOpen=false;outsideSince=-1;Schedule();};
  addQuick.ContextMenu=pick;addQuick.Click+=(s,e)=>{pick.PlacementTarget=addQuick;pick.IsOpen=true;};
  CreateFavoritesBar();InitSettingsUI();InitSizeControls();ApplyLayoutDimensions();
  PreviewMouseWheel+=OnLauncherWheel;InstallWingDrag();

  hint.Child=hintText;Canvas.SetLeft(hint,70);Canvas.SetTop(hint,95);canvas.Children.Add(hint);
  closeTimer.Tick+=(s,e)=>CheckPointer();
  AttachIdle();if(!testing){HookWallpaperLight();HookFocusHazeInteraction();InitFocusBackdrop();HookLauncherFocus();}
  PreviewKeyDown+=(s,e)=>{if(exiting){e.Handled=true;return;}if(e.Key==Key.Escape){if(settingMode)SettingsBack();else if(CommandsOpen)CloseShortcutCommands();else if(closeCue.Visibility==Visibility.Visible)HideCloseCue();else Collapse();if(!settingMode)orb.Focus();e.Handled=true;}else if(!settingMode&&open&&Pages>1&&(e.Key==Key.PageUp||e.Key==Key.PageDown)){ChangePage(e.Key==Key.PageDown?1:-1);e.Handled=true;}};
  PreviewKeyDown+=OnShortcutUndoKey;Loaded+=(s,e)=>{ConfigurePassiveWindow(new System.Windows.Interop.WindowInteropHelper(this).Handle);FitNativeCanvas(new System.Windows.Interop.WindowInteropHelper(this).Handle);ApplyNativeMask();if(!testMode&&!ManagedWidget){SyncRevealHotkey();CreateTray(true);}};
  Closing+=(s,e)=>{if(ManagedWidget&&!fleetClosing&&!widgetRemoving){e.Cancel=true;MarkWidgetHidden();FinishHideToTray();}};
  Closed+=(s,e)=>{StopShortcutMicroMotion();EndWingDrag();CloseFocusBackdrop();sizeSaveTimer.Stop();ReleaseRevealHotkey();StopPopupInput();DisposeTray();hazeTimer.Stop();closeTimer.Stop();StopMotion();StopCascadeMotion();ClearCascadeFolds();StopSphereMorph();StopExitMotion();SaveSettings();};
 }
 int RevealedCount {get{return VisibleCount;}}
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 void ConfigureTransparentWindow(){
  var src=System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(this).Handle);
  if(src==null||src.CompositionTarget==null)return;
  src.CompositionTarget.BackgroundColor=Colors.Transparent;
  src.CompositionTarget.RenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
  int off=1;
  ncResult=DwmSetWindowAttribute(src.Handle,2,ref off,4);
  transitionResult=DwmSetWindowAttribute(src.Handle,3,ref off,4);
  backdropResult=DwmSetWindowAttribute(src.Handle,38,ref off,4);
  src.AddHook(MaskHook);ConfigurePassiveWindow(src.Handle);ApplyNativeMask();
 }
 Button Quick(string caption,string name,int x,int y,int width){
  var b=new Button{Content=caption,Visibility=Visibility.Collapsed,Foreground=BrushFrom("#DADBE2"),
   Background=BrushFrom("#E619191C"),BorderBrush=BrushFrom("#535358"),BorderThickness=new Thickness(1),
   FontSize=10,Padding=new Thickness(0),ToolTip=name};
  var frame=new FrameworkElementFactory(typeof(Border));
  frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
  frame.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(BackgroundProperty));
  frame.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(BorderBrushProperty));
  frame.SetValue(Border.BorderThicknessProperty,new TemplateBindingExtension(BorderThicknessProperty));
  var label=new FrameworkElementFactory(typeof(ContentPresenter));
  label.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);label.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
  frame.AppendChild(label);b.Template=new ControlTemplate(typeof(Button)){VisualTree=frame};
  b.MouseEnter+=(s,e)=>b.BorderBrush=BrushFrom("#92939E");
  b.MouseLeave+=(s,e)=>b.BorderBrush=BrushFrom("#535358");
  System.Windows.Automation.AutomationProperties.SetName(b,name);Place(b,x,y,width,20);return b;
 }
 static int Step(Key k){return k==Key.Right||k==Key.Down?1:k==Key.Left||k==Key.Up?-1:0;}
 void Place(FrameworkElement el,double x,double y,double w,double h){el.Width=w;el.Height=h;Canvas.SetLeft(el,x);Canvas.SetTop(el,y);canvas.Children.Add(el);}
 Button RoundButton(double size,bool isOrb,string icon,bool showRim=true) {
  var root=!isOrb&&showRim?(Grid)new IconPlateGrid{Width=size,Height=size}:new Grid{Width=size,Height=size};
  Brush edge=isOrb?(Brush)BrushFrom("#0A0A0C"):Linear("#19434447","#293A3C41");
  var body=new Ellipse{Fill=!showRim?Brushes.Transparent:isOrb?(Brush)BrushFrom("#09090B"):BrushFrom("#241D1E21"),
   Stroke=showRim?edge:Brushes.Transparent,StrokeThickness=showRim?(isOrb?1.2:.7):0};
  root.Children.Add(body);
  if(root is IconPlateGrid){body.Opacity=0;RenderOptions.SetBitmapScalingMode(root,BitmapScalingMode.HighQuality);}
  if(isOrb){
   root.Children.Add(new Ellipse{Margin=new Thickness(1.7),Fill=BrushFrom("#141417"),Stroke=Linear("#535358","#121214"),StrokeThickness=.75,IsHitTestVisible=false});
   root.Children.Add(new Ellipse{Margin=new Thickness(3.1),Fill=Material(orbTint),IsHitTestVisible=false});
   root.Children.Add(new Ellipse{Margin=new Thickness(3.2),Fill=Shade(.50,.015,.52,"#858B8B97",0.0,"#427A7B84",.19,"#1265666D",.42,"#0065666D",.67),IsHitTestVisible=false});
   var focus=new Ellipse{Width=2.2,Height=2.2,Fill=BrushFrom("#AAAAB1"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Visibility=Visibility.Hidden,IsHitTestVisible=false};
   var surface=new Image{Stretch=Stretch.Fill,IsHitTestVisible=false};
   RenderOptions.SetBitmapScalingMode(surface,BitmapScalingMode.HighQuality);
   root.Children.Add(surface);root.Children.Add(new LightLayer(surface));root.Children.Add(focus);
   root.SizeChanged+=(s,e)=>UpdateOrbSample(root);
   root.Loaded+=(s,e)=>UpdateOrbSample(root);
   ApplyOrbSurface(root,orbTint);
  }
  var glyph=new System.Windows.Shapes.Path{Data=Geometry.Parse(icon),Stretch=Stretch.Uniform,Stroke=BrushFrom("#CBD3E2"),StrokeThickness=1.4,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Width=16,Height=16,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};
  if(!isOrb){
   root.Children.Add(glyph);
   root.Children.Add(new Image{Width=22,Height=22,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Center,
    VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false,Visibility=Visibility.Collapsed});
  }
  root.Opacity=glassOpacity;
  var bt=new Button{Width=size,Height=size,Content=root,BorderThickness=new Thickness(0),Padding=new Thickness(0),FocusVisualStyle=null,Background=Brushes.Transparent};
  var cp=new FrameworkElementFactory(typeof(ContentPresenter));
  bt.Template=new ControlTemplate(typeof(Button)){VisualTree=cp};
  Action accent=()=>{bool hi=bt.IsMouseOver||bt.IsKeyboardFocused;if(isOrb)root.Children[root.Children.Count-1].Visibility=bt.IsKeyboardFocused?Visibility.Visible:Visibility.Hidden;if(showRim&&!isOrb)body.Stroke=hi?(Brush)BrushFrom("#8A8B92"):edge;if(!isOrb&&showRim)PaintGlyph(bt);else glyph.Stroke=BrushFrom(hi?"#F2FAFF":"#CBD3E2");};
  bt.MouseEnter+=(s,e)=>accent();bt.MouseLeave+=(s,e)=>accent();bt.GotKeyboardFocus+=(s,e)=>accent();bt.LostKeyboardFocus+=(s,e)=>accent();
  // Both launcher and settings icons use this factory. The central sphere
  // and its close button intentionally keep their own interaction.
  if(!isOrb&&showRim){PaintGlyph(bt);HookShortcutHover(bt);}
  return bt;
 }
 static RadialGradientBrush Shade(double x,double y,double radius,params object[] stops){
  var g=new RadialGradientBrush{GradientOrigin=new Point(x,y),Center=new Point(x,y),RadiusX=radius,RadiusY=radius};
  for(int i=0;i<stops.Length;i+=2)g.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString((string)stops[i]),(double)stops[i+1]));
  g.Freeze(); return g;
 }

 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
 struct ScreenPoint { public int X,Y; }
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 [return:System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
 static extern bool GetCursorPos(out ScreenPoint pt);
 bool InHoverRoute(Point p){
  var center=new Point(Ox+R,Oy+R);
  if((p-center).LengthSquared<=Math.Pow(orbDiameter/2.0+5,2))return true;
  double quickShift=Math.Max(0,orb.Width-54)/2;if(p.X>=96&&p.X<=176&&p.Y>=153+quickShift&&p.Y<=204+quickShift)return true;
  for(int i=0;i<RevealedCount;i++){
   var endpoint=centers[i];var arm=endpoint-center;var step=p-center;
   var t=Math.Max(0,Math.Min(1,Vector.Multiply(step,arm)/arm.LengthSquared));
   if((p-endpoint).Length<=items[i].Width/2+4||(p-(center+t*arm)).LengthSquared<=24*24)return true;
  }
  if(InFavorites(p))return true;
  if(activeWing>=0)foreach(var end in wingCenters)if((p-end).Length<=activeWingIconSize/2+4||OnWingRoute(p,centers[activeWing],end))return true;
  return InParkedWingRoute(p)||InWingDragSurface(p)||InThirdWingRoute(p);
 }
 void CheckPointer(){
  if(wingDragRoot>=0||draggingItem!=null||!open||pinned||testMode){closeTimer.Stop();return;}
  if(menuOpen||CommandsOpen||!IsLoaded){outsideSince=-1;return;}

  ScreenPoint s;if(!GetCursorPos(out s))return;

  Point p=canvas.PointFromScreen(new Point(s.X,s.Y));
  if(InHoverRoute(p)){outsideSince=-1;return;}
  long now=pointerClock.ElapsedMilliseconds;
  if(outsideSince<0)outsideSince=now;
  else if(now-outsideSince>=330)SetOpen(false);
 }
 void Schedule(){if(draggingItem==null&&!pinned&&open&&!CommandsOpen&&!testMode&&!closeTimer.IsEnabled)closeTimer.Start();}

 void ShowHint(string text,Point center){
  if(settingMode||String.IsNullOrEmpty(text)){hint.Visibility=Visibility.Collapsed;QueueMask();return;}
  hintText.Text=text;hint.Visibility=Visibility.Visible;hint.InvalidateMeasure();hint.Measure(new Size(240,60));
  var size=hint.DesiredSize;
  var area=CascadeBounds();
  double pad=layoutSize[1]/2.0+7,x=center.X-size.Width/2,y=center.Y+pad;
  if(!area.IsEmpty){
   x=Math.Max(area.Left,Math.Min(area.Right-size.Width,x));
   if(y+size.Height>area.Bottom)y=center.Y-pad-size.Height;
   y=Math.Max(area.Top,Math.Min(area.Bottom-size.Height,y));
  }
  Canvas.SetLeft(hint,x);Canvas.SetTop(hint,y);QueueMask();
 }
 static bool SphereDragged(Point start,Point end){return Math.Abs(end.X-start.X)>=5||Math.Abs(end.Y-start.Y)>=5;}
 void HookSphereDrag(Button sphere){
  sphere.PreviewMouseLeftButtonDown+=(s,e)=>{dragging=false;down=e.GetPosition(sphere);};
  sphere.PreviewMouseMove+=(s,e)=>{
   if(dragging||e.LeftButton!=MouseButtonState.Pressed||!sphere.IsMouseCaptured||!SphereDragged(down,e.GetPosition(sphere)))return;
   dragging=true;e.Handled=true;
   // Hide launcher links during its drag, but leave the selected settings page intact.
   sphere.ReleaseMouseCapture();
   if(sphere==orb)Collapse();
   idleMoveLoop=true;try{DragMove();}catch(InvalidOperationException){}finally{idleMoveLoop=false;IdleState(true);}
   if(settingMode)RefitOpenedSettings(true);
   CaptureWidgetPlacement();SaveSettings();
  };
 }
 void Collapse(){EndWingDrag();CloseShortcutCommands(false);pinned=false;suppressHover=orb.IsMouseOver;closeTimer.Stop();SetOpen(false);}
 void CreateArcs(){
  var tone=rootArcTone;
  for(int i=0;i<wires.Length;i++){
   var g=PathGeometry.CreateFromGeometry(Geometry.Parse(arcData[i]));
   g.Transform=new MatrixTransform(.56,0,0,.56,-8,-8);g.Freeze();
   const double stroke=.88;
   var curve=PathGeometry.CreateFromGeometry(Geometry.Parse(arcData[i]));Point prev,pt,tangent;
   curve.GetPointAtFractionLength(0,out prev,out tangent);double len=0;
   for(int k=1;k<=64;k++){curve.GetPointAtFractionLength(k/64.0,out pt,out tangent);len+=(pt-prev).Length;prev=pt;}
   spans[i]=len*.56/stroke;
   var line=new System.Windows.Shapes.Path{Data=g,Stretch=Stretch.None,Stroke=tone,StrokeThickness=stroke,
    StrokeDashArray=new DoubleCollection{spans[i],spans[i]+2},StrokeDashOffset=spans[i],Opacity=0,IsHitTestVisible=false};
   wires[i]=line;Place(line,0,0,W,H);
   var ep=new Point(prev.X*.56-8,prev.Y*.56-8);
   tips[i]=new Ellipse{Fill=rootTipTone,Opacity=0,IsHitTestVisible=false};
   Place(tips[i],ep.X-1.6,ep.Y-1.6,3.2,3.2);
  }
 }
 static double Clamp(double x){return Math.Max(0,Math.Min(1,x));}
 static double Ease(double x){return 1-Math.Pow(1-x,2.4);}
 const double RevealDuration=310,TrailDuration=230,IconFadeDuration=28,IconStagger=14;
 static double RevealDistance(double clock){return Ease(Clamp(clock/TrailDuration));}
 static double RevealIcon(double clock){return Clamp((clock-TrailDuration)/IconFadeDuration);}
 static double RevealTip(double lit){return lit<=0?0:.60+.40*Math.Sin(Math.PI*lit);}
 void RenderMotion(double value,double secondary=-1){
  if(secondary<0)secondary=value;
  ResetRootCustomMotion();phase=value;extraPhase=secondary;UpdateSphereVisibility();
  for(int i=0;i<items.Length;i++){
   var b=items[i];bool present=i<VisibleCount;
   double clock=(i<4||settingMode?value:secondary)*RevealDuration-(settingMode?Math.Min(i,3):i%4)*IconStagger;
   double travel=present?RevealDistance(clock):0;
   double lit=present?RevealIcon(clock):0;
   wires[i].StrokeDashOffset=(1-travel)*spans[i];
   wires[i].Opacity=travel>0 ? BrightWhiteActive?1:.84-.39*lit : 0;
   tips[i].Opacity=BrightWhiteActive?lit:RevealTip(lit);
   b.Opacity=lit;
   bool enabled=open&&i<RevealedCount;
   b.Visibility=present&&(enabled||lit>0)?Visibility.Visible:Visibility.Collapsed;
   b.IsHitTestVisible=enabled&&lit>.70;
   b.IsTabStop=enabled;
   if(i<SettingCount&&settingCaptions[i]!=null){settingCaptions[i].Visibility=settingMode&&enabled&&lit>.01&&!hiddenSettingsLabels.Contains(settingCaptions[i])?Visibility.Visible:Visibility.Collapsed;settingCaptions[i].Opacity=lit;}
  }
 }
 void StopMotion(){
  if(!motionRunning)return;
  CompositionTarget.Rendering-=OnRenderMotion;motionClock.Stop();motionRunning=false;
 }
 void OnRenderMotion(object sender,EventArgs args){
  var t=Clamp(motionClock.Elapsed.TotalMilliseconds/motionDuration);
  RenderMotion(motionFrom+(motionTo-motionFrom)*t,extraFrom+(extraTo-extraFrom)*t);
  if(UseCustomWingMotion&&(motionTo>motionFrom||extraTo>extraFrom)){RenderRootCustomOpening(motionStyle,phase,extraPhase);QueueMask();}
  if(t>=1){StopMotion();QueueMask();}
 }
 void SetOpen(bool on) {
  if(open==on){if(on)IdleState(true);return;}open=on;IdleState(true);outsideSince=-1;if(on)focusBackdropSuppressed=false;
  if(!on){ClearRootProtection();CloseShortcutCommands(false);closeTimer.Stop();hint.Visibility=Visibility.Collapsed;RemoveWing();}else{FitOversizeLauncher();Schedule();}
  UpdateBadge();BeginMotion();SyncFocusBackdrop();
 }

 void BeginMotion(){
  StopShortcutMicroMotion();
  var target=open?1.0:0.0;var aux=target;
  StopMotion();
  var diff=Math.Max(Math.Abs(phase-target),Math.Abs(extraPhase-aux));
  if((testMode&&!idleNativeTest)||!SystemParameters.ClientAreaAnimation||diff<.001){RenderMotion(target,aux);QueueMask();return;}
  motionFrom=phase;motionTo=target;extraFrom=extraPhase;extraTo=aux;
  motionDuration=Math.Max(35,(open?RevealDuration:200)*diff);
  RenderMotion(phase,extraPhase);
  if(UseCustomWingMotion&&(motionTo>motionFrom||extraTo>extraFrom))RenderRootCustomOpening(motionStyle,phase,extraPhase);
  motionClock.Restart();motionRunning=true;CompositionTarget.Rendering+=OnRenderMotion;QueueMask();
 }
 void Launch(int idx){
  if(settingMode){DispatchSetting(idx);return;}
  CloseShortcutCommands();
  int slot=page*8+idx;
  if(slot>=labels.Count)return;
  if(Links(slot).Count!=0){
   ToggleWing(idx);
   return;
  }
  RunShortcut(targets[slot],labels[slot]);
 } void RunShortcut(string target,string label){if(IsVirtualTarget(target))return;
  if(testMode)return;
  Collapse();try{Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}
  catch(Exception e){GraphiteTheme.Notice(this,L10n.T("Не удалось открыть «","Could not open “")+label+L10n.T("»","”"),e.Message);}
 }
 static OpenFileDialog ChooseFile(){return new OpenFileDialog{Title=L10n.T("Выбрать ярлык","Choose a shortcut"),Filter=L10n.T("Программы и ярлыки|*.exe;*.lnk|Любой файл|*.*","Apps and shortcuts|*.exe;*.lnk|All files|*.*"),CheckFileExists=true};}
 void AddSlot(bool folder){bool prior=menuOpen;menuOpen=true;try{PickNewSlot(folder);}finally{menuOpen=prior;}}
 void PickNewSlot(bool folder){
  if(labels.Count>=64){GraphiteTheme.Notice(this,L10n.T("Лимит ярлыков","Shortcut limit"),L10n.T("Можно добавить до 64 ярлыков.","You can add up to 64 shortcuts."));return;}
  string path;
  if(folder){using(var dlg=new System.Windows.Forms.FolderBrowserDialog{Description=L10n.T("Выбери папку для ярлыка","Choose a folder for the shortcut"),ShowNewFolderButton=false}){if(dlg.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;path=dlg.SelectedPath;}}
  else {var dlg=ChooseFile();if(dlg.ShowDialog(this)!=true)return;path=dlg.FileName;}
  var name=folder?new DirectoryInfo(path).Name:System.IO.Path.GetFileNameWithoutExtension(path);string kept;if(!TryKeepShortcutTarget(path,out kept)){ReportShortcutCopyFailure();return;}AppendRootShortcut(kept,name);
 }
 void AppendRootShortcut(string path,string name,string customIcon=null){
  if(settingMode)SwitchSettings(false);
  RememberShortcutEdit();targets.Add(path);labels.Add(name);SetRootIcon(labels.Count-1,customIcon);page=(labels.Count-1)/8;RefreshPage();pinned=true;closeTimer.Stop();SetOpen(true);SaveSettings();
 }
 void UpdateIcon(int i){
  int slot=page*8+i;var b=items[i];var grid=(Grid)b.Content;
  var glyph=(System.Windows.Shapes.Path)grid.Children[grid.Children.Count-2];
  glyph.Data=Geometry.Parse(settingMode&&i<VisibleCount?settingPaths[i]:paths[i%paths.Length]);

  SetArt(b,!settingMode&&slot<targets.Count?targets[slot]:null,!settingMode&&slot<targets.Count?RootIcon(slot):null);
  if(settingMode&&i<VisibleCount)UpdateSettingsCaption(i);
 }
 void SetArt(Button button,string target,string choice=null,Branch link=null){
  var grid=(Grid)button.Content;
  var art=(Image)grid.Children[grid.Children.Count-1];var fallback=grid.Children[grid.Children.Count-2];
  int virtualIcon=VirtualIconIndex(choice??target);
  string ph,a,b;int style;
  bool custom=PhosphorChoice.TryRead(choice,out ph,out style,out a,out b);
  ImageSource source=SelectIconArt(art,virtualIcon>=0||custom?null:target,iconLook);
  if(custom)source=PhosphorArt.Icon(ph,style,a,b);
  var state=(IconArtState)art.Tag;state.Custom=choice;state.BranchLink=link;
  var vector=(System.Windows.Shapes.Path)fallback;
  if(source==null&&target!=null)vector.Data=Geometry.Parse(virtualIcon>=0?VirtualIcons[virtualIcon]:FallbackGlyph(target));
  vector.Tag=virtualIcon>=0;
  if(virtualIcon>=0)StylizeVirtualGlyph(vector);
  else{vector.StrokeThickness=1.4;vector.StrokeLineJoin=PenLineJoin.Miter;}
  art.Source=source;art.Visibility=source==null?Visibility.Collapsed:Visibility.Visible;
  fallback.Visibility=source==null?Visibility.Visible:Visibility.Collapsed;
  PaintGlyph(button);
 }
 void RefreshPage(){
  StopShortcutMicroMotion();
  CloseShortcutCommands(false);
  RemoveWing();
  for(int i=0;i<items.Length;i++){System.Windows.Automation.AutomationProperties.SetName(items[i],settingMode?SlotLabel(i):RootDisplayName(page*8+i));UpdateIcon(i);}
  StopMotion();RenderMotion(open?1:0,open?1:0);hint.Visibility=Visibility.Collapsed;UpdateBadge();QueueMask();
 }
 void ChangePage(int delta){page=(page+delta+Pages)%Pages;RefreshPage();}
 void UpdateBadge(){
  if(backQuick!=null)backQuick.Visibility=open&&settingMode?Visibility.Visible:Visibility.Collapsed;
  if(addQuick!=null){addQuick.Visibility=open&&!settingMode?Visibility.Visible:Visibility.Collapsed;addQuick.ToolTip=Pages>1?L10n.T("Добавить ярлык · колесо: другие страницы","Add shortcut · scroll for other pages"):L10n.T("Добавить ярлык","Add shortcut");}
  RefreshFavorites();
 }
 void ApplyOpacity(double alpha){glassOpacity=alpha;AdjustCascadeOpacity();foreach(var b in items){var visual=b.Content as UIElement;if(visual!=null)visual.Opacity=alpha;}var v=orb.Content as UIElement;if(v!=null)v.Opacity=alpha;if(settingDisk!=null){var w=settingDisk.Content as UIElement;if(w!=null)w.Opacity=alpha;}}
 void LoadSettings(Rect wa) {
  if(widgetSlot!=null&&widgetSlot.Id!="main"&&!File.Exists(config))return;
  try {
   var old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v254.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v253.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v252.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v251.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v250.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v249.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v248.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v247.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v246.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v245.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v244.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v243.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v242.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v241.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v240.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v239.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v238.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v237.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v236.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v235.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v234.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v233.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v232.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v231.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v230.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v229.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v228.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v227.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v226.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v225.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v224.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v223.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v222.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v221.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v220.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v219.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v218.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v217.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v216.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v215.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v214.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v213.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v212.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v211.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v210.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v29.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v28.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v27.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v26.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v25.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v24.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v23.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v22.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v21.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v20.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v19.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v18.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v17.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v16.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v15.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v14.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v13.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v12.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v11.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v10.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v9.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v8.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v7.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings-v6.xml");if(!File.Exists(old))old=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"settings.xml");if(!File.Exists(old))old=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FrostLineLensTest","settings-v3.xml");var root=XElement.Load(File.Exists(config)?config:old);if(widgetSlot==null||widgetSlot.Id=="main")L10n.Russian=L10n.IsRussian(root);LoadAppearance(root);double x,y,alpha;if(double.TryParse((string)root.Attribute("opacity"),NumberStyles.Float,CultureInfo.InvariantCulture,out alpha)&&alpha>=.70&&alpha<=1.0)glassOpacity=alpha;
   if(double.TryParse((string)root.Attribute("x"),NumberStyles.Float,CultureInfo.InvariantCulture,out x) && double.TryParse((string)root.Attribute("y"),NumberStyles.Float,CultureInfo.InvariantCulture,out y) && !double.IsInfinity(x) && !double.IsInfinity(y) && x>SystemParameters.VirtualScreenLeft-W/2 && x<SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-50 && y>SystemParameters.VirtualScreenTop-H/2 && y<SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-50){double shift=File.Exists(config)||(System.IO.Path.GetFileName(old)=="settings-v9.xml"||System.IO.Path.GetFileName(old)=="settings-v10.xml"||System.IO.Path.GetFileName(old)=="settings-v11.xml"||System.IO.Path.GetFileName(old)=="settings-v12.xml"||System.IO.Path.GetFileName(old)=="settings-v13.xml"||System.IO.Path.GetFileName(old)=="settings-v14.xml"||System.IO.Path.GetFileName(old)=="settings-v15.xml"||System.IO.Path.GetFileName(old)=="settings-v16.xml"||System.IO.Path.GetFileName(old)=="settings-v17.xml"||System.IO.Path.GetFileName(old)=="settings-v18.xml"||System.IO.Path.GetFileName(old)=="settings-v19.xml"||System.IO.Path.GetFileName(old)=="settings-v20.xml"||System.IO.Path.GetFileName(old)=="settings-v21.xml"||System.IO.Path.GetFileName(old)=="settings-v22.xml"||System.IO.Path.GetFileName(old)=="settings-v23.xml"||System.IO.Path.GetFileName(old)=="settings-v24.xml"||System.IO.Path.GetFileName(old)=="settings-v25.xml"||System.IO.Path.GetFileName(old)=="settings-v26.xml"||System.IO.Path.GetFileName(old)=="settings-v27.xml"||System.IO.Path.GetFileName(old)=="settings-v28.xml"||System.IO.Path.GetFileName(old)=="settings-v29.xml"||System.IO.Path.GetFileName(old)=="settings-v210.xml"||System.IO.Path.GetFileName(old)=="settings-v211.xml"||System.IO.Path.GetFileName(old)=="settings-v212.xml"||System.IO.Path.GetFileName(old)=="settings-v213.xml"||System.IO.Path.GetFileName(old)=="settings-v214.xml"||System.IO.Path.GetFileName(old)=="settings-v215.xml"||System.IO.Path.GetFileName(old)=="settings-v216.xml"||System.IO.Path.GetFileName(old)=="settings-v217.xml"||System.IO.Path.GetFileName(old)=="settings-v218.xml"||System.IO.Path.GetFileName(old)=="settings-v219.xml"||System.IO.Path.GetFileName(old)=="settings-v220.xml"||System.IO.Path.GetFileName(old)=="settings-v221.xml"||System.IO.Path.GetFileName(old)=="settings-v222.xml"||System.IO.Path.GetFileName(old)=="settings-v223.xml"||System.IO.Path.GetFileName(old)=="settings-v224.xml"||System.IO.Path.GetFileName(old)=="settings-v225.xml"||System.IO.Path.GetFileName(old)=="settings-v226.xml"||System.IO.Path.GetFileName(old)=="settings-v227.xml"||System.IO.Path.GetFileName(old)=="settings-v228.xml"||System.IO.Path.GetFileName(old)=="settings-v229.xml"||System.IO.Path.GetFileName(old)=="settings-v230.xml"||System.IO.Path.GetFileName(old)=="settings-v231.xml"||System.IO.Path.GetFileName(old)=="settings-v232.xml"||System.IO.Path.GetFileName(old)=="settings-v233.xml"||System.IO.Path.GetFileName(old)=="settings-v234.xml"||System.IO.Path.GetFileName(old)=="settings-v235.xml"||System.IO.Path.GetFileName(old)=="settings-v236.xml"||System.IO.Path.GetFileName(old)=="settings-v237.xml"||System.IO.Path.GetFileName(old)=="settings-v238.xml"||System.IO.Path.GetFileName(old)=="settings-v239.xml"||System.IO.Path.GetFileName(old)=="settings-v240.xml"||System.IO.Path.GetFileName(old)=="settings-v241.xml"||System.IO.Path.GetFileName(old)=="settings-v242.xml"||System.IO.Path.GetFileName(old)=="settings-v243.xml"||System.IO.Path.GetFileName(old)=="settings-v244.xml"||System.IO.Path.GetFileName(old)=="settings-v245.xml"||System.IO.Path.GetFileName(old)=="settings-v254.xml"||System.IO.Path.GetFileName(old)=="settings-v253.xml"||System.IO.Path.GetFileName(old)=="settings-v252.xml"||System.IO.Path.GetFileName(old)=="settings-v251.xml"||System.IO.Path.GetFileName(old)=="settings-v250.xml"||System.IO.Path.GetFileName(old)=="settings-v249.xml"||System.IO.Path.GetFileName(old)=="settings-v248.xml"||System.IO.Path.GetFileName(old)=="settings-v247.xml"||System.IO.Path.GetFileName(old)=="settings-v246.xml")?0:MarginSpace;
    Left=Math.Max(SystemParameters.VirtualScreenLeft,Math.Min(SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-(W+2*MarginSpace),x-shift))-ExtraX;
    Top=Math.Max(SystemParameters.VirtualScreenTop,Math.Min(SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-(H+2*MarginSpace),y-shift))-ExtraY;}
   Topmost=(string)root.Attribute("top")=="1";
   var loadedNames=new List<string>();var loadedPaths=new List<string>();var loadedBranches=new List<List<Branch>>();
   foreach(var slot in root.Elements("slot")){var file=(string)slot.Attribute("path");var name=(string)slot.Attribute("name");if(!String.IsNullOrWhiteSpace(file)&&(IsVirtualTarget(file)?VirtualIconIndex(file)>=0&&ValidVirtualName(name):!String.IsNullOrWhiteSpace(name))&&loadedNames.Count<64){loadedPaths.Add(MigrateShortcutTarget(file));loadedNames.Add(name);var children=ReadLinks(slot,MigrateShortcutTarget);SetRootIcon(children,ReadCustomIcon(slot));loadedBranches.Add(children);}}
   if(loadedNames.Count>0){labels.Clear();targets.Clear();labels.AddRange(loadedNames);targets.AddRange(loadedPaths);branches.Clear();branches.AddRange(loadedBranches);}
   LoadFavoriteTargets(root);
  } catch(IOException){} catch(System.Xml.XmlException){} catch(UnauthorizedAccessException){}
 }
 XElement WriteSlot(int i){
  var node=new XElement("slot",new XAttribute("index",i),new XAttribute("name",labels[i]),new XAttribute("path",targets[i]));
  var choice=RootIcon(i);if(choice!=null)node.SetAttributeValue("icon",choice);
  foreach(var child in Links(i))node.Add(WriteBranch(child));
  return node;
 }
 void SaveSettings(){
  RefreshFavorites();
  if(testMode)return;
  try {
   Directory.CreateDirectory(System.IO.Path.GetDirectoryName(config));
   var state=StateDoc();state.SetAttributeValue("language",L10n.Code);BackupCodec.WriteAtomic(config,state);
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void TestCloseCue(){
  Check(orb.ContextMenu==null&&settingDisk.ContextMenu==null&&closeCue.Visibility==Visibility.Collapsed,"no context menu on either sphere");
 } static void Check(bool state,string why){if(!state)throw new InvalidOperationException(why);}
 public void SelfTest(string file) { testShortcutArchive=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(file)),"QA","StoredLinks");
  var helper=new System.Windows.Interop.WindowInteropHelper(this); helper.EnsureHandle();VerifyPassiveWindow(helper.Handle);TestTray();TestLayoutDimensions();TestLauncherRayLength(file);TestSharedRayLength(file);TestParallelArcs(file);TestFullNativeTrayWindow(file);TestUserGeometry230(file);TestPopupDismiss(helper.Handle);TestFocusHazePriority(helper.Handle);TestSoftAndFocus(file);LiveLightTest(file);BranchAxisTest(file);
  Check(Title=="DUGA 2.81","new product name");TestWidgetFleet(file);
  Check(!open&&items[0].Visibility==Visibility.Collapsed,"initial state");
  Check(!SphereDragged(new Point(10,10),new Point(14,14))&&SphereDragged(new Point(10,10),new Point(10,15)),"drag threshold separates clicks and moves");
  Check(ApplyNativeMask(),"native mask SetWindowRgn collapsed");Check(NativeIncludes(new Point(132,132)),"native mask center");Check(!NativeIncludes(new Point(5,5))&&!NativeIncludes(centers[0]),"native mask collapsed excludes transparent area");
  Check(ShortcutIcon.Load("explorer.exe")!=null&&ShortcutIcon.Load(Environment.GetFolderPath(Environment.SpecialFolder.Windows))!=null,"real shell application and folder icons");
  Check(ShortcutIcon.Load(@"\\invalid-host\invalid\remote.exe")==null,"remote icon falls back");
  Check(((Image)((Grid)items[0].Content).Children[2]).Source!=null,"icon wired to visual");
  TestFavorites(file);TestAppearance();TestCloseCue();
  SetOpen(true);
  for(int i=0;i<4;i++){
   Check(items[i].Visibility==Visibility.Visible&&items[i].Opacity==1&&items[i].IsHitTestVisible,"visible item");
   Check(wires[i].StrokeDashOffset==0&&wires[i].Opacity>0&&tips[i].Opacity>0,"arc and endpoint arrived");
   Check(centers[i].X>=-FrameX+20&&centers[i].Y>=-FrameY+20&&centers[i].X+20<=W+FrameX&&centers[i].Y+20<=H+FrameY,"icon inside bounds");
   for(int k=0;k<i;k++)Check((centers[i]-centers[k]).Length>=40,"overlap");
  }
  RenderMotion(.50);Check(wires[0].StrokeDashOffset/spans[0]<wires[3].StrokeDashOffset/spans[3]&&items[0].Opacity==0,"stagger / no early shortcut");
  RenderMotion(.87);Check(items[0].Opacity>0&&items[3].Opacity==0&&!items[3].IsHitTestVisible,"light after arrival");
  RenderMotion(1);
  Check(addQuick.Visibility==Visibility.Visible&&items[4].Visibility==Visibility.Visible&&items[4].IsHitTestVisible,"all occupied root slots open immediately; add available");
  for(int j=0;j<4;j++){targets.Add("notepad.exe");labels.Add("Sample "+j);}
  RefreshPage();Check(items[7].Visibility==Visibility.Visible&&items[7].IsHitTestVisible&&tips[7].Opacity>0,"all eight shortcuts reachable");
  Check(wires[7].StrokeDashOffset==0&&InHoverRoute(centers[7]),"secondary wire and hover route");
  Check(ApplyNativeMask()&&!NativeIncludes(new Point(181,218))&&NativeIncludes(new Point(132,66)),"native mask excludes interspace but keeps visible stroke");
  for(int j=0;j<4;j++)Links(1).Add(new Branch("Item "+j,j==0?"explorer.exe":j==1?"ms-settings:":j==2?"notepad.exe":"https://www.google.com/"));
  var recovered=ReadLinks(XElement.Parse(WriteSlot(1).ToString()));
  Check(recovered.Count==4&&recovered[2].Target=="notepad.exe","nested data roundtrip");
  for(int i=0;i<8;i++){
   for(int a=0;a<4;a++){
    var at=FanPoint(centers[i],a,4);
    Check(at.X>=-FrameX+15.5&&at.X<=W+FrameX-15.5&&at.Y>=-FrameY+15.5&&at.Y<=H+FrameY-15.5,"fan inside window");
    for(int b=0;b<a;b++)Check((at-FanPoint(centers[i],b,4)).Length>31,"fan no overlap");
    for(int b=0;b<8;b++)Check((at-centers[b]).Length>35,"child no overlap with main icons");
   }
  }
  ShowWing(1);Check(activeWing==1&&wingCenters.Count==4&&InHoverRoute(wingCenters[3]),"four children with pointer route");
  Check(ApplyNativeMask()&&NativeIncludes(wingCenters[3])&&!NativeIncludes(new Point(-32,-32)),"native mask includes child fan without corners");
  SaveWingPreview(file);ShowWing(2);Check(wingCenters.Count==0&&activeWing==-1,"unrelated parent hides branch");
  Check(InHoverRoute(new Point(132,76))&&!InHoverRoute(new Point(192,28)),"hover route");
  canvas.Measure(new Size(W,H));canvas.Arrange(new Rect(0,0,W,H));canvas.UpdateLayout();
  var bmp=new RenderTargetBitmap((int)W*2,(int)H*2,192,192,PixelFormats.Pbgra32);
  bmp.Render(canvas);
  var px=new byte[(int)W*2*(int)H*2*4];bmp.CopyPixels(px,(int)W*8,0);
  Check(px[3]==0,"outer corner transparent");
  Check(px[((198*2)*(int)W*2+181*2)*4+3]==0,"clear gap pixel");
  Check(px[((132*2)*(int)W*2+132*2)*4+3]>195,"graphite lens visible");
  bool linePainted=false; for(int yy=100;yy<160;yy++)for(int xx=262;xx<266;xx++)if(px[(yy*(int)W*2+xx)*4+3]>45)linePainted=true;
  Check(linePainted,"thin line rendered away from lens and control");
  var scene=new DrawingVisual();
  using(var draw=scene.RenderOpen()){
   draw.DrawRectangle(Linear("#303338","#171A20"),null,new Rect(0,0,364,344));
   draw.DrawImage(bmp,new Rect(50,40,W,H));
  }
  var dark=new RenderTargetBitmap(728,688,192,192,PixelFormats.Pbgra32);
  dark.Render(scene);
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(dark));using(var w=File.Create(file)){encoder.Save(w);}
  ChangePage(1);Check(Pages==2&&VisibleCount==1&&items[0].Visibility==Visibility.Visible&&items[1].Visibility==Visibility.Collapsed&&wires[1].Opacity==0,"pagination");
  ChangePage(-1);Check(VisibleCount==8&&items[3].Visibility==Visibility.Visible&&items[7].Visibility==Visibility.Visible&&items[7].IsHitTestVisible,"return page shows all eight");
  ApplyOpacity(.8);Check(Math.Abs(((UIElement)orb.Content).Opacity-.8)<.001,"opacity");
  var right=new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Right){RoutedEvent=UIElement.MouseRightButtonUpEvent};
  orb.RaiseEvent(right);
  Check(right.Handled&&!settingMode&&!open&&orb.Visibility==Visibility.Visible&&suppressHover,"right click folds the launcher without hiding the sphere");
  right=new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Right){RoutedEvent=UIElement.MouseRightButtonUpEvent};
  orb.RaiseEvent(right);
  Check(right.Handled&&orb.ContextMenu==null,"right click on closed orb opens settings");
  Check(settingMode&&VisibleCount==SettingCount&&addQuick.Visibility==Visibility.Collapsed&&backQuick.Visibility==Visibility.Visible&&items[4].Visibility==Visibility.Visible&&settingCaptions[0].Visibility==Visibility.Visible,"settings radial view");
  Check(wires[0].Opacity>0&&items[0].IsHitTestVisible&&settingDisk.Width==96&&settingDisk.Visibility==Visibility.Visible&&orb.Visibility==Visibility.Collapsed,"larger matching lens and external arcs");
  DispatchSetting(0);Check(Math.Abs(glassOpacity-.70)<.001&&SettingName(0).Contains("70"),"settings opacity control");
  var top=Topmost;DispatchSetting(1);Check(top!=Topmost,"settings topmost control");DispatchSetting(1);
  Check(ApplyNativeMask()&&NativeIncludes(new Point(132,171))&&!NativeIncludes(new Point(345,345)),"native mask includes settings and no background outside the relocated captions");
    foreach(double phase in new[]{0.0,.35,1.0}){
   RenderMotion(phase);
   Check(orb.Visibility==Visibility.Collapsed&&settingDisk.Visibility==Visibility.Visible&&addQuick.Visibility==Visibility.Collapsed,"settings owns the sphere and launcher controls are hidden for every frame");
   if(phase==.35)Check(wires[0].Opacity>0&&items[0].Opacity==0&&wires[0].StrokeDashOffset>0,"settings uses launcher timing: arc leads shortcut");
  }
  Check(items[6].IsHitTestVisible&&settingCaptions[6].Text==L10n.T("Автозапуск: выкл.","Startup: off"),"auto-start is exposed as a root setting");
  TestSphereMorph();SaveSettingsPreview(file);TestSettingsBranches(file);
  var closeRight=new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Middle){RoutedEvent=UIElement.PreviewMouseDownEvent};
  settingDisk.RaiseEvent(closeRight);
  Check(closeRight.Handled&&closeCue.Visibility==Visibility.Visible&&closeCue.Width==settingDisk.Width/3&&settingMode,"middle click arms centered close without exiting");
  var closeBody=(Ellipse)((Grid)closeCue.Content).Children[0];
  Check(closeBody.StrokeThickness==0&&closeBody.Fill==Brushes.Transparent,"close glyph has no ring and keeps its transparent click target");
  SaveSettingsPreview(file,"-Close");
  closeCue.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(closeCue.Visibility==Visibility.Collapsed&&closeCueInvokedInTest,"close click starts exit motion");
  TestExitFrames();backQuick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(!open&&settingDisk.Visibility==Visibility.Collapsed&&orb.Visibility==Visibility.Visible&&items[0].Visibility==Visibility.Collapsed,"back returns to a single collapsed launcher");
  SetOpen(true);
  Check(!settingMode&&VisibleCount==8&&backQuick.Visibility==Visibility.Collapsed&&items[0].ContextMenu==null&&Canvas.GetLeft(items[0])==centers[0].X-20&&orb.Visibility==Visibility.Visible&&((Image)((Grid)items[0].Content).Children[2]).Source!=null,"back preserves launcher with local icons");
  Collapse();Check(!open&&items[3].Visibility==Visibility.Collapsed&&wires[3].Opacity==0&&!motionRunning,"collapse / no idle animation");
  TestLauncherClose();TestVirtualShortcuts(file);TestRegression228();TestExternalDrop();TestThirdWing(file);TestDynamicWing(file);TestWingDistance();TestCommonRing(file);TestPagedWings(file);TestShortcutTrees(file);TestBackup(file);TestReplaceShortcut();TestTransfer();TestShortcutMicroMotion();TestRevealModes();TestMotionStyles(file);TestIconHoverStyles(file);TestRootAndCascadeMotion();TestEdgeFit(file);TestSidewaysSettings(file);TestArcClearance(file);TestShortcutSearch();TestShortcutUndo();TestCustomShortcutIcons(file);TestDesktopOrganizer(file);TestBrokenShortcutRepair(file);
  TestOrbStyles(file);TestWallpaperLight(file);TestPatterns(file);TestIdleFold(file);TestFocusBackdrop();
  File.WriteAllText(file+".txt","PASS: collision-aware cascade layout and protected visible arcs; independent widget profile round-trip, native windows and monitor-relative topology; third-ring photo and folder drops, independent continuous scroll, native hit region, replacement and undo; eight concentric shortcut sectors, adjustable nested gap and native scroll bands through the full icon rows with precise wheel deltas and held live dragging, favorite links with backup and undo, in-place repair of broken local targets; experimental Acrylic backdrop toggle, native click-through and no activation (compositor accepted="+focusCompositorAccepted+"); 30-second per-widget idle folding; five selectable reflection shapes; monitor-local wallpaper sampling and moving reflections, exact static fallback and idle cache; eight orb styles via View, opacity at center, translucent glass, halo input and native masks, validated backups and morph; independently toggle concurrent settings arcs and shortcut groups; no interior connectors in settings, command or shortcut cascades; shared ray slider grows root, shortcut groups, command trees and all three settings tiers live; migration preserves existing appearance; tray left/right paths, DPI-correct window size and complete native Settings arc, 34-DIP outside rays with flush joins; maximum 100 on four sliders grows the previous limits by 50 percent, prior sizes retained; all eight shortcut directions, root and nested cascades follow selected bearing, exact lower management branch reproduction; search for root, nested and virtual shortcuts; undo delete, replace and move; independent .lnk preservation, ordered multi-drop, centered wide tooltip, current geometry connection and automatic full root reveal; background-off pixel hit test, native region, label and icon toggle in both directions; centered camera lens, scale-correct rounded glyphs and eight redrawn vector icons; anonymous or named virtual groups, eight icon choices, backup and editing, configurable sphere, icons, arcs and rays; non-overlapping large controls, dynamic semicircle with 15 separated shortcuts, full backup, drop preview, Explorer file-drop copy with real .lnk fixture, full-arc rejection, no duplicate, preserved internal drag transfers, first slot, validated backup and atomic restore; 3 icon modes, separate outline/mono tint, optional icon background and RGB backup persistence; direct right-click, exclusive spheres throughout motion, collapsed return; radial settings branches, RGB preview/cancel/apply, and drag threshold; retained root and ancestor settings, matched circular radius, shared forward and reverse branch reveal, live radius for root and nested branches and styled sliders, short stems and native masks, staged animated tray hide, native hide/reveal and explicit tray exit; complete caption regions with a stationary pointer; custom motion on launcher/settings main and nested rings; nested commands; passive hover, explicit mouse activation and no task-switch entry; passive normal-band dimmer protection and unaltered inactive material; DUGA tray, startup target and center wheel-click close; outside left/right clicks for shortcut menus and right-click for settings, safe shortcut replacement and radial shortcut commands; Win32 window region (closed/open/branch/settings); centered lens growth and reverse, delayed settings arcs, live native resize, settings actions/return, nested persistence and four-way fan, eight immediately visible slots, arc cues, quick add, clear background, pointer route, paging, opacity, no idle animation; DWM HRESULTs: "+ncResult+", "+transitionResult+", "+backdropResult+"");
 }
}}
