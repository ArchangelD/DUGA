using System.Xml.Linq;
using System.Linq;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;

namespace FrostLineLens {
sealed partial class LensWindow {
 bool settingMode;
 Button settingDisk,closeCue;
 bool closeCueInvokedInTest;
 void CreateSettingDisk(){
  const double size=96;
  settingDisk=RoundButton(size,true,"M12 12");
  settingDisk.Visibility=Visibility.Collapsed;
  System.Windows.Automation.AutomationProperties.SetName(settingDisk,L10n.T("Шар настроек. Назад к ярлыкам","Settings orb. Back to shortcuts"));
  settingDisk.Click+=(s,e)=>SettingsBack();
  HookSphereDrag(settingDisk);
  Place(settingDisk,(W-size)/2,(H-size)/2,size,size);
  const double cueSize=size/3;
  closeCue=RoundButton(cueSize,false,"M6 6 L18 18 M18 6 L6 18",false);
  closeCue.Visibility=Visibility.Collapsed;
  closeCue.ToolTip=L10n.T("Свернуть DUGA в трей","Hide DUGA to tray");
  System.Windows.Automation.AutomationProperties.SetName(closeCue,L10n.T("Свернуть DUGA в трей","Hide DUGA to tray"));
  Place(closeCue,(W-cueSize)/2,(H-cueSize)/2,cueSize,cueSize);
  Canvas.SetZIndex(closeCue,6);
  closeCue.Click+=(s,e)=>{HideCloseCue();BeginExitMotion();};
  settingDisk.MouseRightButtonUp+=CenterRightGesture;
  closeCue.MouseRightButtonUp+=CenterRightGesture;
  orb.PreviewMouseDown+=LauncherCloseGesture;settingDisk.PreviewMouseDown+=LauncherCloseGesture;closeCue.PreviewMouseDown+=LauncherCloseGesture;
 }
 readonly System.Diagnostics.Stopwatch exitClock=new System.Diagnostics.Stopwatch();
 readonly ScaleTransform exitScale=new ScaleTransform(1,1);
 double exitFrom,exitExtraFrom;
 Button exitDisk;
 bool exiting,centerFolding;
 SettingLayer[] centerFoldLayers=new SettingLayer[0];
 readonly System.Collections.Generic.Dictionary<FrameworkElement,double> centerFoldWing=new System.Collections.Generic.Dictionary<FrameworkElement,double>();
 void BeginExitMotion(bool foldOnly=false){
  if(exiting)return;
  HideCloseCue();
  centerFolding=foldOnly;
  if(!testMode&&!SystemParameters.ClientAreaAnimation){if(foldOnly)FinishCenterFold();else FinishHideToTray();return;}
  exiting=true;SyncFocusBackdrop();StopSphereMorph();StopCascadeMotion();ClearCascadeFolds();
  if(foldOnly){
   StopAllWingOpenings(false);StopWingScroll();StopThirdScroll();StopShortcutMicroMotion();
   centerFoldLayers=ShownSettings().ToArray();
   centerFoldWing.Clear();
   foreach(var visual in ShownWingVisuals().Distinct())centerFoldWing[visual]=visual.Opacity;
   foreach(var layer in centerFoldLayers)layer.ReverseFrom=layer.MotionTime;
  }else foreach(var layer in cascade)layer.ReverseFrom=layer.MotionTime;
  exitFrom=phase;exitExtraFrom=extraPhase;exitDisk=settingMode?settingDisk:orb;
  closeTimer.Stop();CancelIdle();StopMotion();open=false;
  canvas.IsHitTestVisible=false;UpdateBadge();
  colorValue.Visibility=Visibility.Collapsed;channelSlider.Visibility=Visibility.Collapsed;HideSizeSlider();
  exitDisk.RenderTransformOrigin=new Point(.5,.5);
  exitDisk.RenderTransform=exitScale;
  if(testMode&&(!foldOnly||!idleNativeTest)){
   if(foldOnly){RenderExitFrame(270);FinishCenterFold();return;}
   closeCueInvokedInTest=true;RenderExitFrame(0);return;
  }
  exitClock.Restart();
  CompositionTarget.Rendering+=OnExitFrame;
 }
 void RenderExitFrame(double ms){
  double fold=Clamp(ms/270);
  RenderMotion(exitFrom*(1-fold),exitExtraFrom*(1-fold));
  if(centerFolding){
   foreach(var layer in centerFoldLayers)RenderCascadeOpen(layer,layer.ReverseFrom*(1-fold),false);
   foreach(var pair in centerFoldWing)pair.Key.Opacity=pair.Value*(1-fold);
   QueueMask();return;
  }
  RenderCascadeExit(ms);
  double shrink=Clamp((ms-270)/170);
  double size=1-shrink*shrink;
  exitScale.ScaleX=exitScale.ScaleY=size;
  exitDisk.Opacity=1-shrink*shrink*shrink;
 }
 void OnExitFrame(object sender,EventArgs e){
  double ms=exitClock.Elapsed.TotalMilliseconds;
  RenderExitFrame(ms);
  if(centerFolding){if(ms>=270)FinishCenterFold();}
  else if(ms>=440)FinishHideToTray();
 }
 // The orb cross is a hide operation. Only the explicit tray exit closes the WPF window.
 void FinishHideToTray(){
  centerFolding=false;centerFoldLayers=new SettingLayer[0];centerFoldWing.Clear();
  MarkWidgetHidden();
  StopExitMotion();
  HideCloseCue();
  if(trackedPopup!=null)trackedPopup.IsOpen=false;
  Hide();
  EndWingDrag();
  CloseFocusBackdrop();
  hazeTimer.Stop();RestoreHazeOrder(new System.Windows.Interop.WindowInteropHelper(this).Handle);
  closeTimer.Stop();
  StopSphereMorph();
  StopMotion();
  StopCascadeMotion();
  ClearCascadeFolds();
  exiting=false;
  canvas.IsHitTestVisible=true;
  orb.RenderTransform=settingDisk.RenderTransform=Transform.Identity;
  orb.Opacity=settingDisk.Opacity=1;
  exitScale.ScaleX=exitScale.ScaleY=1;
  if(settingMode){SwitchSettings(false);StopSphereMorph();}
  open=false;pinned=false;
  RefreshPage();
  StopPopupInput();
  SaveSettings();
 }
 void StopExitMotion(){
  CompositionTarget.Rendering-=OnExitFrame;
  exitClock.Stop();
 }
 void TestExitFrames(){
  Check(exiting&&exitScale.ScaleX==1&&orb.Visibility==Visibility.Collapsed&&!canvas.IsHitTestVisible,"exit starts on settings sphere only");
  RenderExitFrame(125);
  Check(wires[0].Opacity>0&&wires[0].StrokeDashOffset>0&&items[0].Opacity==0&&exitScale.ScaleX==1,"shortcuts disappear first; arcs retract while sphere holds");
  RenderExitFrame(350);
  Check(wires[0].Opacity==0&&exitScale.ScaleX>0&&exitScale.ScaleX<1,"sphere shrinks after arcs");
  RenderExitFrame(440);
  Check(exitScale.ScaleX==0&&settingDisk.Opacity==0,"final sphere becomes an invisible point");
  exiting=false;canvas.IsHitTestVisible=true;
  settingDisk.RenderTransform=Transform.Identity;settingDisk.Opacity=1;
  open=true;RefreshPage();
 }
 void CenterRightGesture(object sender,MouseButtonEventArgs e){
  if(e.ChangedButton!=MouseButton.Right)return;
  e.Handled=true;
  if(exiting||menuOpen||shortcutOrganizerOpen||!IsEnabled||idleMoveLoop||IsMouseCaptureWithin||draggingItem!=null||wingDragRoot>=0)return;
  HideCloseCue();
  if(settingMode||open||phase>.001||extraPhase>.001||CommandsOpen||activeWing>=0||cascade.Count>0||parkedSettings.Count>0||folding.Count>0){
   BeginExitMotion(true);
  }else SwitchSettings(true);
 }
 void FinishCenterFold(){
  StopExitMotion();centerFolding=false;centerFoldLayers=new SettingLayer[0];centerFoldWing.Clear();
  exiting=false;open=false;pinned=false;canvas.IsHitTestVisible=true;
  orb.RenderTransform=settingDisk.RenderTransform=Transform.Identity;
  orb.Opacity=settingDisk.Opacity=1;exitScale.ScaleX=exitScale.ScaleY=1;
  EndWingDrag();CloseShortcutCommands(false);
  if(settingMode)SwitchSettings(false);
  else{RemoveWing();ClearCascadeFolds();RefreshPage();SyncPopupInput();SyncFocusBackdrop();}
  // Unlike an idle fold, retain the latch until pointer exit or explicit click.
  idleHoverAnchor=null;suppressHover=true;closeTimer.Stop();CancelIdle();QueueMask();
 }
 void LauncherCloseGesture(object sender,MouseButtonEventArgs e){
  if(e.ChangedButton!=MouseButton.Middle||exiting)return;
  e.Handled=true;ToggleCloseCue();
 }
 void ToggleCloseCue(){
  if(closeCue.Visibility==Visibility.Visible){HideCloseCue();return;}
  double size=settingMode?settingDisk.Width/3:Math.Max(18,orb.Width/3);
  SizeButton(closeCue,LayoutCenter,size);
  closeCue.Visibility=Visibility.Visible;
 }
 void TestLauncherClose(){
  var press=new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Middle){RoutedEvent=UIElement.PreviewMouseDownEvent};
  orb.RaiseEvent(press);
  Check(press.Handled&&closeCue.Visibility==Visibility.Visible&&!settingMode&&orb.Visibility==Visibility.Visible,"middle click arms the launcher close without opening settings");
  Check(Math.Abs(Canvas.GetLeft(closeCue)+closeCue.Width/2-W/2)<.01,"launcher close remains centered");
  closeCue.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(closeCueInvokedInTest&&exiting&&exitDisk==orb&&closeCue.Visibility==Visibility.Collapsed,"launcher cross triggers exit on the small orb");
  RenderExitFrame(350);
  Check(exitScale.ScaleX<1&&exitScale.ScaleX>0&&orb.Opacity<1,"small orb shrinks with the same final animation");
  RenderExitFrame(440);
  Check(exitScale.ScaleX==0&&orb.Opacity==0,"small orb fades away completely");
  exiting=false;canvas.IsHitTestVisible=true;
  orb.RenderTransform=Transform.Identity;orb.Opacity=1;
 }
 void HideCloseCue(){if(closeCue!=null)closeCue.Visibility=Visibility.Collapsed;}
 void UpdateSphereVisibility(){
  // Hide the outgoing sphere before showing the incoming one.
  if(settingMode){
   orb.Visibility=Visibility.Collapsed;
   settingDisk.Visibility=Visibility.Visible;
  }else{
   if(settingDisk!=null)settingDisk.Visibility=Visibility.Collapsed;
   orb.Visibility=Visibility.Visible;
  }
 }

 Button backQuick;
 readonly TextBlock[] settingCaptions=new TextBlock[SettingCount];
 string[] settingNames {get{return new[]{ L10n.T("Непрозрачность","Opacity"),L10n.T("Поверх окон","Always on top"),L10n.T("Ярлыки","Shortcuts"),L10n.T("Положение","Position"),L10n.T("Вид","Appearance"),L10n.T("Копия","Backup"),L10n.T("Автозапуск","Startup"),L10n.T("Размеры","Sizes") };}}
 readonly string[] settingPaths={
  "M12 3 C9 8 5 10 5 15 A7 7 0 0 0 19 15 C19 10 15 8 12 3 Z M7 16 C9 18 15 18 17 16",
  "M4 5 L20 5 20 19 4 19 Z M4 8 L20 8 M12 11 L12 16 M9 13 L12 10 15 13",
  "M3 5 L9 5 11 8 21 8 21 19 3 19 Z M12 11 L12 17 M9 14 L15 14",
  "M6 4 L21 4 21 19 M8 8 L17 17 M11 17 L17 17 17 11","M3 12 Q12 2 21 12 Q12 22 3 12 Z M15 12 A3 3 0 1 1 9 12 A3 3 0 1 1 15 12","M4 3 L17 3 20 6 20 21 4 21 Z M8 3 L8 9 16 9 16 3 M8 16 L16 16","M12 3 L12 12 M17 5 A8 8 0 1 1 7 5","M4 10 L4 4 10 4 M14 4 L20 4 20 10 M20 14 L20 20 14 20 M10 20 L4 20 4 14 M8 16 L16 8"};
 string SettingName(int idx){return SettingNameFor(SettingPage.Root,idx);}
 string SettingNameFor(SettingPage p,int idx){
  if(idx<0||idx>=BranchNames(p).Length)return "";
  if(p==SettingPage.Geometry&&idx<layoutSize.Length)return GeometryNames[idx]+" "+GetDimension(idx)+(idx==4?"%":"");
  if(p==SettingPage.Color&&idx<3)return ColorNames[idx]+" "+(idx==0?draftTint.R:idx==1?draftTint.G:draftTint.B);
  if(p==SettingPage.OrbStyle&&idx<ReflectionIndex)return (idx==(int)orbStyle?"✓ ":"")+OrbStyleNames[idx];
  if(p==SettingPage.View&&idx==9)return L10n.T("Язык: Русский","Language: English");
  if(p==SettingPage.View&&idx==8)return L10n.T("Фон значков: ","Icon backgrounds: ")+(iconBackground?L10n.T("вкл.","on"):L10n.T("выкл.","off"));
  if(p==SettingPage.View&&idx<3)return (iconLook==(IconLook)idx?"✓ ":"")+ViewNames[idx];
  if(p==SettingPage.ReflectionPattern)return (PatternChoices[idx]==ActiveLightPattern?"✓ ":"")+PatternNames[idx];
  if(p==SettingPage.MotionStyle)return (idx==(int)motionStyle?"✓ ":"")+MotionStyleNames[idx];
  if(p==SettingPage.HoverStyle)return (idx==(int)iconHoverStyle?"✓ ":"")+IconHoverStyleNames[idx];
  if(p==SettingPage.Reveal&&idx==7)return RevealNames[idx];
  if(p==SettingPage.Reveal&&idx==6)return IdleLabel;
  if(p==SettingPage.Reveal&&idx==5)return RevealNames[idx];
  if(p==SettingPage.Reveal&&idx==4)return FocusBackdropText;
  if(p==SettingPage.Reveal&&idx==3)return L10n.T("Несколько дуг: ","Multiple arcs: ")+(parallelArcs?L10n.T("вкл.","on"):L10n.T("выкл.","off"));
  if(p==SettingPage.Reveal)return ((int)revealMode==idx?"✓ ":"")+RevealNames[idx];
  if(p==SettingPage.Contrast)return ((int)wallpaperContrast==idx?"✓ ":"")+ContrastNames[idx];
  if(p!=SettingPage.Root)return BranchNames(p)[idx];
  if(idx==0)return L10n.T("Непрозрачность ","Opacity ")+((int)Math.Round(glassOpacity*100))+"%";
  if(idx==1)return L10n.T("Поверх окон: ","Always on top: ")+(Topmost?L10n.T("да","on"):L10n.T("нет","off"));
  if(idx==6)return L10n.T("Автозапуск: ","Startup: ")+(startupEntry!=null&&startupEntry.Checked?L10n.T("вкл.","on"):L10n.T("выкл.","off"));
  return settingNames[idx];
 }
 void InitSettingsUI(){
  CreateSettingDisk();backQuick=Quick(L10n.T("‹ Назад","‹ Back"),L10n.T("Назад к ярлыкам","Back to shortcuts"),101,189,62);
  backQuick.Click+=(s,e)=>SettingsBack();
  InitSettingPages();
  for(int i=0;i<SettingCount;i++){
   var text=new TextBlock{Foreground=captionTone,FontSize=10.5,TextAlignment=TextAlignment.Center,IsHitTestVisible=false,
     Visibility=Visibility.Collapsed};
   settingCaptions[i]=text;Place(text,centers[i].X-63,(i==0?centers[i].Y-40:centers[i].Y+22),126,17);Canvas.SetZIndex(text,2);
  }
 }
 void SwitchSettings(bool on,bool manualMorph=false){
  if(settingMode==on||exiting)return;
  double from=VisibleSphereWidth(settingMode?settingDisk:orb);
  StopSphereMorph();
  CloseShortcutCommands(false);
  settingsClickEpoch++;closeSettingsAfterFold=false;
  HideCloseCue();
  closeTimer.Stop();
  StopMotion();open=false;RemoveWing();hint.Visibility=Visibility.Collapsed;
  if(!on&&IsVisible){
   var p=System.Windows.Input.Mouse.GetPosition(canvas);
   suppressHover=(p-new Point(Ox+R,Oy+R)).LengthSquared<=orb.Width*orb.Width/4;
  }
  RemoveParkedSettings();TrimCascade(0,false);ClearCascadeFolds();channel=-1;iconDraft=null;RefreshIconTint();PaintOrbTint(orbTint);
  settingMode=on;QueueAllFocusCutouts();IdleState(false);settingsEdgeFactor=1;launcherEdgeFactor=1;hiddenSettingsLabels.Clear();if(on)focusBackdropSuppressed=false;SyncPopupInput();settingsPage=SettingPage.Root;pinned=on;sizeSelection=-1;UpdateSizeSlider();ApplyLayoutDimensions();UpdateColorControls();
  RefreshPage();
  if(on)FitOversizeLauncher(); if(manualMorph||(!testMode&&SystemParameters.ClientAreaAnimation)){
   open=on;UpdateBadge();
   StartSphereMorph(from,manualMorph);
  }else if(on)SetOpen(true);
  SyncFocusBackdrop();
 }
 void DispatchSetting(int idx){
  if(idx<0||idx>=VisibleCount)return;
  HideCloseCue();

  switch(idx){
   case 0:
    var steps=new[]{1.0,.90,.80,.70};int current=Array.FindIndex(steps,x=>Math.Abs(x-glassOpacity)<.01);
    ApplyOpacity(steps[(current+1)%steps.Length]);SaveSettings();UpdateSettingsCaption(idx);break;
   case 1:
    Topmost=!Topmost;SaveSettings();UpdateSettingsCaption(idx);break;
   case 2: OpenRootBranch(SettingPage.Shortcuts);break;
   case 4: OpenRootBranch(SettingPage.View);break;
   case 5: OpenRootBranch(SettingPage.Backup);break;
   case 6: if(!testMode)ToggleStartup();break;
   case 7: OpenRootBranch(SettingPage.Geometry);break;
   case 3: OpenRootBranch(SettingPage.Position);break;
  }
 }
 void UpdateSettingsCaption(int i){
  if(!settingMode||i>=SettingCount||settingCaptions[i]==null)return;
  settingCaptions[i].Text=SettingName(i);
  System.Windows.Automation.AutomationProperties.SetName(items[i],SettingName(i));
  LayoutSettingsLabels();
 }
 void SaveSettingsPreview(string file,string suffix="-Settings",Rect? viewport=null){
  frame.InvalidateMeasure();frame.InvalidateArrange();frame.Measure(new Size(FullW,FullH));frame.Arrange(new Rect(0,0,FullW,FullH));frame.UpdateLayout();var origin=canvas.TranslatePoint(new Point(0,0),frame);Check(Math.Abs(origin.X-FrameX)<.01&&Math.Abs(origin.Y-FrameY)<.01,"settings centered in actual window");
  var bmp=new RenderTargetBitmap((int)FullW*2,(int)FullH*2,192,192,PixelFormats.Pbgra32);
  bmp.Render(frame);
  var view=viewport??new Rect(0,0,FullW,FullH);
  var scene=new DrawingVisual();
  using(var dc=scene.RenderOpen()){dc.DrawRectangle(Linear("#303338","#171A20"),null,new Rect(0,0,view.Width,view.Height));dc.DrawImage(bmp,new Rect(-view.X,-view.Y,FullW,FullH));}
  var dark=new RenderTargetBitmap((int)view.Width*2,(int)view.Height*2,192,192,PixelFormats.Pbgra32);dark.Render(scene);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(dark));
  using(var f=File.Create(System.IO.Path.ChangeExtension(file,null)+suffix+".png"))enc.Save(f);
 }

 enum SettingPage { Root, View, Color, Palette, Shortcuts, Backup, Contrast, Geometry, Reveal, CommandRoot, CommandAdd, CommandReplace, CommandGroup, Position, OrbStyle, MotionStyle, ReflectionPattern, HoverStyle }
 SettingPage settingsPage;
 Button colorValue;
 Slider channelSlider;
 int channel=-1;
 bool syncSlider,editingIconTint;

 Color draftTint;
 static readonly Color[] Tints={Color.FromRgb(160,160,168),Color.FromRgb(80,173,170),Color.FromRgb(116,152,214),Color.FromRgb(161,134,206),Color.FromRgb(197,152,100)};
 static string[] TintNames {get{return new[]{ L10n.T("Серый","Gray"),L10n.T("Лагуна","Lagoon"),L10n.T("Лёд","Ice"),L10n.T("Аметист","Amethyst"),L10n.T("Янтарь","Amber"),L10n.T("HEX из буфера","HEX from clipboard") };}}
 static string[] ColorNames {get{return new[]{ L10n.T("Красный","Red"),L10n.T("Зелёный","Green"),L10n.T("Синий","Blue"),L10n.T("Палитра","Palette"),L10n.T("Вставить HEX","Paste HEX"),L10n.T("Применить","Apply") };}}
 static string[] ViewNames {get{return new[]{ L10n.T("Значки Windows","Windows icons"),L10n.T("Контуры","Outline icons"),L10n.T("Монохром","Monochrome"),L10n.T("Цвет шара","Orb color"),L10n.T("Стиль шара","Orb style"),L10n.T("Цвет значков","Icon color"),L10n.T("Контраст","Contrast"),L10n.T("Раскрытие","Reveal"),L10n.T("Фон значков","Icon backgrounds"),L10n.T("Язык","Language") };}}
 static string[] RevealNames {get{return new[]{ L10n.T("При наведении","On hover"),L10n.T("По клику","On click"),RevealShortcut,L10n.T("Несколько дуг","Multiple arcs"),L10n.T("Расфокус фона","Background blur"),L10n.T("Анимация","Animation"),L10n.T("Автосворачивание","Auto-collapse"),L10n.T("Анимация наведения","Hover animation") };}}
 static string[] ContrastNames {get{return new[]{ L10n.T("Мой стиль","Custom"),L10n.T("Для тёмных обоев","For dark wallpapers"),L10n.T("Для светлых обоев","For light wallpapers"),L10n.T("Ярко-белый","Bright white") };}}
 static string[] IconPresetNames {get{return new[]{ L10n.T("Светлый","Light"),L10n.T("Тёмный","Dark"),L10n.T("Серые","Gray"),L10n.T("Чёрные","Black"),L10n.T("Лагуна","Lagoon"),L10n.T("Лёд","Ice"),L10n.T("Аметист","Amethyst"),L10n.T("HEX из буфера","HEX from clipboard") };}}
 static Color IconPreset(int i){return i==0?LightGlyph:i==1?DarkGlyph:i==2?GrayGlyph:i==3?Colors.Black:Tints[i-3];}
 static string[] ShortcutNames {get{return new[]{ L10n.T("Файл или программа","File or app"),L10n.T("Папка","Folder"),VirtualTitle,L10n.T("Управление ярлыками","Manage shortcuts"),L10n.T("Импорт с рабочего стола","Import from desktop") };}}
 static string[] BackupNames {get{return new[]{ L10n.T("Экспорт","Export"),L10n.T("Восстановить","Restore"),L10n.T("Папка снимков","Snapshots folder") };}}
 const string CheckGlyph="M5 12 L10 17 20 7", ColorGlyph="M12 3 C9 8 5 10 5 15 A7 7 0 0 0 19 15 C19 10 15 8 12 3 Z";
 const string FileGlyph="M5 3 L15 3 19 7 19 21 5 21 Z M15 3 L15 7 19 7 M8 12 L16 12 M8 16 L16 16";
 const string FolderGlyph="M3 6 L9 6 11 8 21 8 21 19 3 19 Z";
 const string ArrowGlyph="M12 4 L12 17 M7 12 L12 17 17 12 M4 20 L20 20";
 const string CopyGlyph="M7 5 L20 5 20 21 7 21 Z M4 17 L4 3 16 3";
 string[] BranchNames(SettingPage p){
  if(IsShortcutCommandPage(p))return ShortcutCommandNames(p);
  switch(p){
   case SettingPage.ReflectionPattern:return PatternNames;
   case SettingPage.MotionStyle:return MotionStyleNames;
   case SettingPage.HoverStyle:return IconHoverStyleNames;
   case SettingPage.OrbStyle:return OrbStyleNames;
   case SettingPage.View:return ViewNames;
   case SettingPage.Contrast:return ContrastNames;
   case SettingPage.Reveal:return RevealNames;
   case SettingPage.Color:return ColorNames;
   case SettingPage.Palette:return editingIconTint?IconPresetNames:TintNames;
   case SettingPage.Shortcuts:return ShortcutNames;
   case SettingPage.Backup:return BackupNames;
   case SettingPage.Geometry:return GeometryNames; case SettingPage.Position:return PositionNames;
   default:return settingNames;
  }
 }
 string SettingGlyph(SettingPage p,int i){
  if(IsShortcutCommandPage(p))return ShortcutCommandGlyph(p,i);
  switch(p){
   case SettingPage.View:
    if(i==4)return OrbStyleGlyph;
    if(i==9)return "M12 3 A9 9 0 1 1 11.99 3 M3 12 L21 12 M12 3 C6 8 6 16 12 21 M12 3 C18 8 18 16 12 21";
    if(i<3)return i==0?"M4 4 L20 4 20 20 4 20 Z M12 4 L12 20 M4 12 L20 12":i==1?"M4 4 L20 4 20 20 4 20 Z":"M12 3 A9 9 0 1 1 11.99 3 M12 3 L12 21";
    if(i==8)return iconBackground?"M12 4 A8 8 0 1 1 11.99 4 M9 12 L11 14 15 10":"M12 4 A8 8 0 1 1 11.99 4 M6 18 L18 6"; if(i==6)return "M12 3 A9 9 0 1 1 11.99 3 M12 3 L12 21"; return i==3||i==5?ColorGlyph:"M20 11 A8 8 0 1 1 17 6 M21 4 L21 10 15 10";
   case SettingPage.ReflectionPattern:return PatternChoices[i]==ActiveLightPattern?CheckGlyph:PatternGlyphs[i];
   case SettingPage.OrbStyle:return i==PatternIndex?PatternGlyphs[Array.IndexOf(PatternChoices,ActiveLightPattern)]:i==(int)orbStyle?CheckGlyph:OrbStyleGlyph;
   case SettingPage.Contrast:return i==(int)wallpaperContrast?CheckGlyph:i==0?settingPaths[4]:i==1?"M15 3 A9 9 0 1 0 21 15 C15 16 11 11 15 3 Z":"M12 7 A5 5 0 1 1 11.99 7 M12 2 L12 5 M12 19 L12 22 M2 12 L5 12 M19 12 L22 12";
   case SettingPage.Color:return i<3?ColorGlyph:i==3?settingPaths[4]:i==4?CopyGlyph:CheckGlyph;
   case SettingPage.Palette:return i<BranchNames(p).Length-1?ColorGlyph:CopyGlyph;
   case SettingPage.Geometry:return GeometryGlyphs[i]; case SettingPage.Position:return i==0?settingPaths[3]:CenterGlyph;
   case SettingPage.MotionStyle:return i==(int)motionStyle?CheckGlyph:i==0?settingPaths[7]:i==1?"M4 16 Q12 2 20 16 M12 9 L12 4":i==2?"M12 19 L5 7 M12 19 L12 3 M12 19 L19 7":"M12 3 A9 9 0 1 1 11.99 3 M7 12 L17 12";
   case SettingPage.HoverStyle:return i==(int)iconHoverStyle?CheckGlyph:IconHoverGlyph(i);
   case SettingPage.Reveal:return i==7?IconHoverGlyph(0):i==6?(autoFold?CheckGlyph:"M12 3 A9 9 0 1 1 11.99 3 M12 7 L12 12 16 15"):i==5?"M4 16 Q12 2 20 16 M4 16 L7 13 M12 9 L12 5 M20 16 L17 13":(i==4?focusBackdrop:i==3?parallelArcs:i==(int)revealMode)?CheckGlyph:settingPaths[7];
   case SettingPage.Shortcuts:return i==0?FileGlyph:i==1?FolderGlyph:i==2?VirtualGlyph:i==3?CopyGlyph:ArrowGlyph;
   case SettingPage.Backup:return i==2?FolderGlyph:i==0?ArrowGlyph:"M12 20 L12 7 M7 12 L12 7 17 12 M4 4 L20 4";
   default:return settingPaths[i];
  }
 }
 void InitSettingPages(){
  colorValue=Quick("#A0A0A8",L10n.T("Скопировать HEX","Copy HEX"),96,113,72);
  colorValue.Click+=(s,e)=>{try{Clipboard.SetText(Hex(draftTint));}catch(System.Runtime.InteropServices.ExternalException){}};
  channelSlider=new Slider{Minimum=0,Maximum=255,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Visibility=Visibility.Collapsed,
   Background=Brushes.Transparent,Foreground=BrushFrom("#CED6E2")};
  Place(channelSlider,87,145,90,20);
  Canvas.SetZIndex(colorValue,3);Canvas.SetZIndex(channelSlider,3);
  channelSlider.ValueChanged+=(s,e)=>{if(!syncSlider&&channel>=0)SetChannel((int)channelSlider.Value);};
  channelSlider.PreviewMouseWheel+=(s,e)=>{if(channel>=0){SetChannel((int)channelSlider.Value+(e.Delta>0?1:-1));e.Handled=true;}};
 }
 void SetChannel(int value){
  byte n=(byte)Math.Max(0,Math.Min(255,value));
  PreviewTint(Color.FromRgb(channel==0?n:draftTint.R,channel==1?n:draftTint.G,channel==2?n:draftTint.B));
 }
 void PreviewTint(Color color){
    draftTint=color;
  if(editingIconTint){iconDraft=color;RefreshIconTint();}
  else PaintOrbTint(color);
  UpdateColorControls();
  RefreshCascade();
 }
 void UpdateColorControls(){
  bool color=settingMode&&(settingsPage==SettingPage.Color||settingsPage==SettingPage.Palette);
  colorValue.Visibility=color?Visibility.Visible:Visibility.Collapsed;
  colorValue.Content=Hex(draftTint);
  channelSlider.Visibility=color&&channel>=0?Visibility.Visible:Visibility.Collapsed;
  if(channel>=0){
   var value=channel==0?draftTint.R:channel==1?draftTint.G:draftTint.B;
   syncSlider=true;channelSlider.Value=value;syncSlider=false;
   channelSlider.ToolTip=ColorNames[channel]+": "+value+L10n.T(" · колесо ±1"," · scroll ±1");
   System.Windows.Automation.AutomationProperties.SetName(channelSlider,ColorNames[channel]);
  }
 }
 void SettingsBack(){
  if(closeCue.Visibility==Visibility.Visible){HideCloseCue();return;}
  switch(settingsPage){
   case SettingPage.Root:SwitchSettings(false);break;
   case SettingPage.Palette:GoToSettingsPage(SettingPage.Color);break;
   case SettingPage.ReflectionPattern:GoToSettingsPage(SettingPage.OrbStyle);break;
   case SettingPage.MotionStyle:case SettingPage.HoverStyle:GoToSettingsPage(SettingPage.Reveal);break;
   case SettingPage.Color:case SettingPage.Contrast:case SettingPage.Reveal:case SettingPage.OrbStyle:GoToSettingsPage(SettingPage.View);break;
   default:GoToSettingsPage(SettingPage.Root);break;
  }
 }
 void PasteTint(){
  try{
   Color c;
   if(Clipboard.ContainsText()&&OrbColorDialog.TryHex(Clipboard.GetText(),out c)){PreviewTint(c);return;}
  }catch(System.Runtime.InteropServices.ExternalException){}
  if(!testMode)GraphiteTheme.Notice(this,L10n.T("В буфере нет цвета","No color in the clipboard"),L10n.T("Скопируй HEX в формате #RRGGBB.","Copy a HEX color in #RRGGBB format."));
 }
 void OpenTintEditor(bool icons){
  if(settingsPage==SettingPage.Color||settingsPage==SettingPage.Palette){
   if(editingIconTint==icons){GoToSettingsPage(settingsPage==SettingPage.Palette?SettingPage.Color:SettingPage.View);return;}
   GoToSettingsPage(SettingPage.View);
  }
  editingIconTint=icons;channel=-1;draftTint=icons?(iconTint??LightGlyph):(orbTint??Tints[0]);
  PreviewTint(draftTint);GoToSettingsPage(SettingPage.Color);
 }
 void UseSettingsBranch(SettingPage p,int i){
  if(IsShortcutCommandPage(p)){UseShortcutCommand(p,i);return;}
  switch(p){
   case SettingPage.View:
    if(i<3){iconLook=(IconLook)i;RefreshCascade();SaveSettings();}
    else if(i==6)GoToSettingsPage(settingsPage==SettingPage.Contrast?SettingPage.View:SettingPage.Contrast);
    else if(i==7)GoToSettingsPage(settingsPage==SettingPage.Reveal?SettingPage.View:SettingPage.Reveal);
    else if(i==8){SetIconBackground(!iconBackground);RefreshCascade();}
    else if(i==9)SetLanguage(!L10n.Russian);
    else if(i==3||i==5)OpenTintEditor(i==5);
    else if(i==4)GoToSettingsPage(settingsPage==SettingPage.OrbStyle?SettingPage.View:SettingPage.OrbStyle);
    break;
   case SettingPage.ReflectionPattern:SelectPattern(i);break;
   case SettingPage.OrbStyle:SelectOrbStyle(i);break;
   case SettingPage.Color:
    if(i<3){channel=i;UpdateColorControls();QueueMask();}
    else if(i==3)GoToSettingsPage(SettingPage.Palette);
    else if(i==4)PasteTint();
    else if(i==5){if(editingIconTint){iconTint=draftTint;ApplyWallpaperContrast(WallpaperContrast.Custom);}else SetOrbTint(draftTint);SaveSettings();channel=-1;GoToSettingsPage(SettingPage.View);}
    break;
   case SettingPage.Palette:
    if(i<BranchNames(p).Length-1)PreviewTint(editingIconTint?IconPreset(i):Tints[i]);
    else PasteTint();
    break;
   case SettingPage.Contrast:
    if(i>=0&&i<ContrastNames.Length){ApplyWallpaperContrast((WallpaperContrast)i);SaveSettings();}
    break;
   case SettingPage.Shortcuts:if(i<2)AddSlot(i==1);else if(i==2)EditVirtualShortcut();else OpenShortcutOrganizer(i==4);break;
   case SettingPage.Geometry:SelectDimension(i);break; case SettingPage.Position:MoveWidget(i==1);break;
   case SettingPage.Reveal:if(i==7){GoToSettingsPage(settingsPage==SettingPage.HoverStyle?SettingPage.Reveal:SettingPage.HoverStyle);break;}if(i==6){ToggleIdle();break;}if(i==5){GoToSettingsPage(settingsPage==SettingPage.MotionStyle?SettingPage.Reveal:SettingPage.MotionStyle);break;}if(i==4)ToggleFocusBackdrop();else if(i==3)ToggleParallelArcs();else ApplyRevealMode((LensRevealMode)i);RefreshCascade();break;
   case SettingPage.MotionStyle:motionStyle=(WingMotionStyle)i;SaveSettings();RefreshCascade();break;
   case SettingPage.HoverStyle:ClearShortcutHovers();iconHoverStyle=(IconHoverStyle)i;SaveSettings();RefreshCascade();break;
   case SettingPage.Backup:
    if(i==0)ExportBackup();
    else if(i==1)ImportBackup();
    else if(i==2&&Directory.Exists(SnapshotDirectory))RunShortcut(SnapshotDirectory,L10n.T("Снимки DUGA","DUGA snapshots"));
    break;
  }
 }


 sealed class BranchStroke {
  public System.Windows.Shapes.Path Path;public double Span,From,To,Level;
 }
 sealed class SettingNode {
  public Button Button;public TextBlock Label;public BranchStroke Stem;public System.Windows.Shapes.Ellipse Tip;public Point Center;public int Order;
 }
 sealed class SettingLayer {
  public SettingPage Page;public SettingNode[] Nodes;public BranchStroke[] Rails;public Point Hub;public Vector Axis;public WingMotionStyle Style;public bool Opening;public double MotionTime,ReverseFrom,FoldStart;
 }
 readonly System.Collections.Generic.List<SettingLayer> cascade=new System.Collections.Generic.List<SettingLayer>();


 static SettingPage ParentPage(SettingPage p){
  return p==SettingPage.ReflectionPattern?SettingPage.OrbStyle:(p==SettingPage.MotionStyle||p==SettingPage.HoverStyle)?SettingPage.Reveal:p==SettingPage.Color||p==SettingPage.Contrast||p==SettingPage.Reveal||p==SettingPage.OrbStyle?SettingPage.View:p==SettingPage.Palette?SettingPage.Color:SettingPage.Root;
 }
 Point BranchParent(SettingPage p){
  if(IsShortcutCommandPage(p))return ShortcutCommandAnchor(p);
  if(p==SettingPage.View)return centers[4];
  if(p==SettingPage.Shortcuts)return centers[2];
  if(p==SettingPage.Backup)return centers[5];
  if(p==SettingPage.Geometry)return centers[7]; if(p==SettingPage.Position)return centers[3];
  return cascade[cascade.Count-1].Nodes[p==SettingPage.ReflectionPattern?PatternIndex:p==SettingPage.MotionStyle?5:p==SettingPage.HoverStyle?7:p==SettingPage.OrbStyle?4:p==SettingPage.Reveal?7:p==SettingPage.Contrast?6:p==SettingPage.Color&&editingIconTint?5:3].Center;
 }
 static Vector Rotate(Vector axis,double degrees){
  double rad=degrees*Math.PI/180,c=Math.Cos(rad),s=Math.Sin(rad);
  return new Vector(c*axis.X-s*axis.Y,s*axis.X+c*axis.Y);
 }
 Rect CascadeBounds(){
  if(edgeTestArea.HasValue)return edgeTestArea.Value;
  var bound=new Rect(-FrameX+6,-FrameY+6,FullW-12,FullH-12);
  if(!IsVisible||testMode)return bound;
  var pos=canvas.PointToScreen(new Point(W/2,H/2));
  var r=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)pos.X,(int)pos.Y)).WorkingArea;
  var dpi=PresentationSource.FromVisual(canvas).CompositionTarget.TransformToDevice;
  bound.Intersect(new Rect(W/2+(r.Left-pos.X)/dpi.M11+6,H/2+(r.Top-pos.Y)/dpi.M22+6,r.Width/dpi.M11-12,r.Height/dpi.M22-12));
  return bound;
 }
 const double MainArcRadius=119*.56,BranchOffset=33,CaptionWidth=106;
 double BranchRadius {get{return MainArcRadius+layoutSize[2]-GeometryDefaults[2];}}

 double BranchNodeOutset(int count){return count>=9?Math.Max(31,(count>=10?138:113)-BranchRadius):31;}
 static double NodeAngle(int i,int count,double tilt){return -tilt+2*tilt*i/(count-1);}
 static double CaptionOffsetY(Vector ray){return ray.Y<-.46?-33:16;}
 static double CaptionOffsetX(Vector ray){return ray.X*24;}
 static Rect CaptionRect(Point pt,Vector ray){
  return new Rect(pt.X-CaptionWidth/2+CaptionOffsetX(ray),pt.Y+CaptionOffsetY(ray),CaptionWidth,17);
 }
 void DrawCascadeItem(SettingNode n,SettingPage page,int index){
  string label=SettingNameFor(page,index);
  n.Label.Text=page==SettingPage.View&&index==8?L10n.T("Фон: ","Icon BG: ")+(iconBackground?L10n.T("вкл.","on"):L10n.T("выкл.","off")):label;n.Button.ToolTip=label;
  System.Windows.Automation.AutomationProperties.SetName(n.Button,label);
  var grid=(Grid)n.Button.Content;
  var glyph=(System.Windows.Shapes.Path)grid.Children[grid.Children.Count-2];
  glyph.Data=Geometry.Parse(SettingGlyph(page,index));
  if(page==SettingPage.View&&index<3){
   // The same folder, rendered three ways. Keep each sample visible even when selected.
   var art=(Image)grid.Children[grid.Children.Count-1];
   art.Source=SelectIconArt(art,"explorer.exe",(IconLook)index);
   art.Visibility=art.Source==null?Visibility.Collapsed:Visibility.Visible;
   glyph.Visibility=art.Source==null?Visibility.Visible:Visibility.Collapsed;
  }
 }
 void RefreshNavigation(SettingLayer added){
  if(added!=null){for(int i=0;i<added.Nodes.Length;i++)DrawCascadeItem(added.Nodes[i],added.Page,i);LayoutSettingsLabels(added,true);ProtectLineGroups(added);}
  else hiddenSettingsLabels.RemoveWhere(label=>!canvas.Children.Contains(label));
  QueueMask();
 }
 void RefreshCascade(){
  foreach(var layer in ShownSettings())for(int i=0;i<layer.Nodes.Length;i++)DrawCascadeItem(layer.Nodes[i],layer.Page,i);
  if(settingMode)LayoutSettingsLabels();
  ProtectLineGroups();
 }
 TimeSpan? cascadeFrameStamp;
 void StopCascadeMotion(){
  CompositionTarget.Rendering-=OnCascadeFrame;cascadeFrameStamp=null;
 }
 void OnCascadeFrame(object sender,EventArgs args){
  if(!ShownSettings().Any(l=>l.Opening)){StopCascadeMotion();return;}
  var stamp=((RenderingEventArgs)args).RenderingTime;
  // Do not bill time spent constructing controls or fitting the work area to the
  // reveal. Start on its first composition and never skip directly to the end
  // if the dispatcher was temporarily blocked (e.g. moving across displays).
  if(cascadeFrameStamp==stamp)return;
  double step=cascadeFrameStamp.HasValue?Limit((stamp-cascadeFrameStamp.Value).TotalMilliseconds,0,42):1000.0/60;
  cascadeFrameStamp=stamp;
  bool mask=false;foreach(var layer in ShownSettings().Where(l=>l.Opening).ToArray()){
   RenderCascadeOpen(layer,layer.MotionTime+step);
   if(layer.Style==WingMotionStyle.Fan||layer.Style==WingMotionStyle.Glass||!layer.Opening)mask=true;
  }
  if(mask)QueueMask();if(!ShownSettings().Any(l=>l.Opening))StopCascadeMotion();
 }
 // The root still uses its own trailing-stroke timing. A settings branch has a
 // different rhythm: its icons fade in alongside their stems rather than all in
 // the final 28 ms. Smoothstep reaches exact endpoints without a flash.
 static double CascadeRamp(double elapsed,double delay,double duration){
  double t=Clamp((elapsed-delay)/duration);return t*t*(3-2*t);
 }
 void PaintSettingStroke(BranchStroke stroke,double travel,double alpha){
  stroke.Path.StrokeDashOffset=stroke.Span*(1-travel);
  stroke.Path.Opacity=(BrightWhiteActive?1:stroke.Level)*alpha;
 }
 void RenderCascadeOpen(SettingLayer layer,double ms,bool enable=true){
  ms=Math.Max(0,Math.Min(RevealDuration,ms));
  layer.MotionTime=ms;layer.Opening=enable&&ms<RevealDuration;
  if(layer.Style!=WingMotionStyle.Standard&&ms<RevealDuration){RenderCascadeCustomOpening(layer,ms/RevealDuration,enable);return;}
  foreach(var rail in layer.Rails){
   double delay=rail.From>.5?40:0;
   PaintSettingStroke(rail,Ease(Clamp((ms-delay)/185)),CascadeRamp(ms,delay,85));
  }
  foreach(var node in layer.Nodes){
   double delay=7*node.Order;double lit=CascadeRamp(ms,10+delay,211);
   PaintSettingStroke(node.Stem,Ease(Clamp((ms-17-delay)/168)),CascadeRamp(ms,10+delay,95));
   node.Button.Opacity=node.Label.Opacity=lit;node.Tip.Opacity=(BrightWhiteActive?1:.6)*lit;
   node.Button.IsHitTestVisible=node.Button.IsTabStop=enable&&lit>.70;
   node.Label.IsHitTestVisible=node.Button.IsHitTestVisible&&node.Label.Background==ShortcutHitFill&&!hiddenSettingsLabels.Contains(node.Label);
   var swatch=node.Tip.Tag as UIElement;if(swatch!=null)swatch.Opacity=lit;
  }
  RenderCascadeCustomOpening(layer,ms/RevealDuration,enable);
 }

 BranchStroke MakeBranchStroke(Point start,PathSegment segment,double from,double to,double level){
  var geom=new PathGeometry(new[]{new PathFigure(start,new[]{segment},false)});
  geom.Transform=new TranslateTransform(FrameX,FrameY);geom.Freeze();
  double span=0;
  foreach(var figure in geom.GetFlattenedPathGeometry().Figures){
   var prev=figure.StartPoint;
   foreach(var s in figure.Segments){
    var line=s as LineSegment;
    if(line!=null){span+=(line.Point-prev).Length;prev=line.Point;}
    var poly=s as PolyLineSegment;
    if(poly!=null)foreach(var p in poly.Points){span+=(p-prev).Length;prev=p;}
   }
  }
  const double width=.78;
  span=Math.Max(1,span/width);
  var wire=new System.Windows.Shapes.Path{Data=geom,Stroke=branchArcTone,StrokeThickness=width,StrokeDashArray=new DoubleCollection{span,span+1},Opacity=level,IsHitTestVisible=false};
  Place(wire,-FrameX,-FrameY,FullW,FullH);Canvas.SetZIndex(wire,-1);
  return new BranchStroke{Path=wire,Span=span,From=from,To=to,Level=level};
 }
 double FitBranchRadius(Point hub,Vector axis,int count,double tilt,Rect limits,double startDistance=22,double? requestedOutset=null){
  double outset=requestedOutset??BranchNodeOutset(count);
  double wanted=Math.Max(startDistance-BranchOffset+1,BranchRadius);
  if(limits.IsEmpty)return wanted;
  // Reduce only the outer extent of this branch at an edge, not its bearing.
  // Leave enough arc for the 32-DIP controls to stay separate.
  double minimum=Math.Max(Math.Max(28,startDistance-BranchOffset+1),38/(2*Math.Sin(tilt*Math.PI/(180*(count-1))))-outset);
  for(double radius=wanted;radius>minimum;radius-=1)
   if(SettingsBranchFits(hub,axis,count,tilt,radius+outset,limits))return radius;
  return Math.Min(wanted,minimum);
 }
 bool SettingsBranchFits(Point hub,Vector axis,int count,double tilt,double orbit,Rect limits){
  for(int i=0;i<count;i++){
   var ray=Rotate(axis,NodeAngle(i,count,tilt));
   if(!limits.Contains(BranchNodeBounds(hub+ray*orbit,ray,17,true)))return false;
  }
  return true;
 }
 BranchStroke CircleSegment(Point hub,Vector axis,double radius,double from,double to,double begin,double finish){
  var start=hub+Rotate(axis,from)*radius;
  var end=hub+Rotate(axis,to)*radius;
  return MakeBranchStroke(start,new ArcSegment(end,new Size(radius,radius),0,false,to>from?SweepDirection.Clockwise:SweepDirection.Counterclockwise,true),begin,finish,.48);
 }
 void AddCascadeLayer(SettingPage target,double? renderAt=null,bool batch=false,bool readableTail=true,bool stableNavigation=false){
  if(!stableNavigation&&cascade.Count>0&&cascade[cascade.Count-1].Opening)RenderCascadeOpen(cascade[cascade.Count-1],RevealDuration);
  RemoveFoldingPage(target);
  var parent=BranchParent(target);
  var origin=cascade.Count==0?new Point(W/2,H/2):cascade[cascade.Count-1].Hub;
  var area=CascadeBounds();
  int count=BranchNames(target).Length;
  const double size=32;
  int rootIndex=Array.IndexOf(centers,parent);
  double startDistance=cascade.Count==0&&rootIndex>=0?items[rootIndex].Width/2+2:cascade.Count==0?22:18;
  var prior=ExistingSettingClearance(stableNavigation);
  bool search=cascade.Count>0||parkedSettings.Count>0;
  var plan=ChooseSettingPlan(target,parent,origin,area,startDistance,settingMode?settingsEdgeFactor:1,prior,search,readableTail,false,stableNavigation);
  if(stableNavigation&&!search&&(!plan.Fits||plan.NodeHits>0))
   plan=ChooseSettingPlan(target,parent,origin,area,startDistance,settingMode?settingsEdgeFactor:1,prior,true,true,false,true);
  double tilt=plan.Tilt,radius=plan.Radius,outset=plan.Outset;var axis=plan.Axis;var hub=plan.Hub;
  var layer=new SettingLayer{Page=target,Nodes=new SettingNode[count],Hub=hub};
  const double rimStart=.12,rimGap=.81,rimOuter=.93;
  double gap=count%2==0?tilt*.60:tilt/(count-1);
  const double halfBreak=3.5;
  if(count==2)
   layer.Rails=new[]{CircleSegment(hub,axis,radius,-5,-(tilt+13),rimStart,rimOuter),CircleSegment(hub,axis,radius,5,tilt+13,rimStart,rimOuter)};
  else
   layer.Rails=new[]{
     CircleSegment(hub,axis,radius,0,-gap+halfBreak,rimStart,rimGap),
     CircleSegment(hub,axis,radius,-gap-halfBreak,-(tilt+10),rimGap,rimOuter),
     CircleSegment(hub,axis,radius,0,gap-halfBreak,rimStart,rimGap),
     CircleSegment(hub,axis,radius,gap+halfBreak,tilt+10,rimGap,rimOuter)};
  for(int i=0;i<count;i++){
   int idx=i;
   double angle=NodeAngle(SettingSlot(target,i),count,tilt);
   var ray=Rotate(axis,angle);
   var pt=hub+ray*(radius+outset);
   var from=hub+ray*radius;
   var end=pt-ray*(size/2+3.0);
   double stemStart=count==2||Math.Abs(angle)>gap?rimOuter:rimGap;
   var stem=MakeBranchStroke(from,new LineSegment(end,true),stemStart,1,.58);
   var tip=new System.Windows.Shapes.Ellipse{Fill=branchTipTone,IsHitTestVisible=false};
   Place(tip,end.X-1.6,end.Y-1.6,3.2,3.2);
   var b=RoundButton(size,false,SettingGlyph(target,i));Place(b,pt.X-size/2,pt.Y-size/2,size,size);Canvas.SetZIndex(b,4);
   var label=new TextBlock{Foreground=captionTone,FontSize=10.5,IsHitTestVisible=false,TextTrimming=TextTrimming.CharacterEllipsis,TextAlignment=TextAlignment.Center};
   var cap=CaptionRect(pt,ray);
   Place(label,cap.X,cap.Y,cap.Width,cap.Height);Canvas.SetZIndex(label,4);
   if(target==SettingPage.View&&(i==8||i==9)){
    label.Background=ShortcutHitFill;label.Cursor=Cursors.Hand;Canvas.SetZIndex(label,3);
    // These two captions are existing click targets for the same shortcut.
    // Highlight their owner without turning other text into desktop hit zones.
    label.MouseEnter+=(s,e)=>{if(label.IsHitTestVisible&&b.IsHitTestVisible)SetShortcutHover(b,true);};
    label.MouseLeave+=(s,e)=>{if(!b.IsMouseOver)SetShortcutHover(b,false);};
    label.MouseLeftButtonUp+=(s,e)=>{if(!exiting&&b.IsHitTestVisible&&settingMode){SelectOwningPath(layer);
     e.Handled=true;UseSettingsBranch(target,idx);
    }};
   }
   ((UIElement)b.Content).Opacity=BrightWhiteActive?1:glassOpacity;
   if(target==SettingPage.Palette&&i<count-1){
    var swatch=new System.Windows.Shapes.Ellipse{Width=11,Height=11,Fill=new SolidColorBrush(editingIconTint?IconPreset(i):Tints[i]),Stroke=BrushFrom("#96BBC2CE"),StrokeThickness=.65,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,IsHitTestVisible=false};
    swatch.Margin=new Thickness(0,0,1,0);
    // Keep the 3-child shape layout used by PaintGlyph.
    var overlay=new Grid{IsHitTestVisible=false};
    Place(overlay,pt.X+4,pt.Y-size/2,11,11);overlay.Children.Add(swatch);Canvas.SetZIndex(overlay,5);
    tip.Tag=overlay;
   }
   var n=new SettingNode{Button=b,Label=label,Stem=stem,Tip=tip,Center=pt,Order=Math.Min(3,(count-1)/2-Math.Min(i,count-1-i))};layer.Nodes[i]=n;
   DrawCascadeItem(n,target,i);
   if(IsShortcutCommandPage(target))b.ToolTip=BranchNames(target)[i];
   b.Click+=(s,e)=>{if(!exiting){SelectOwningPath(layer);HideCloseCue();UseSettingsBranch(target,idx);}};
  }
  if(!renderAt.HasValue){
   Rect bounds=Rect.Empty;
   foreach(var active in ShownSettings()){foreach(var n in active.Nodes)bounds.Union(BranchNodeBounds(n.Center,n.Center-active.Hub,17,true));}
   foreach(var n in layer.Nodes)bounds.Union(BranchNodeBounds(n.Center,n.Center-hub,17,true));
   KeepOpenedBranchOnScreen(bounds);
  }
  layer.Axis=axis;layer.Style=UseCustomWingMotion?motionStyle:WingMotionStyle.Standard;
  cascade.Add(layer);
  if(!batch)ProtectLineGroups();
  StopCascadeMotion();
  if(renderAt.HasValue){RenderCascadeOpen(layer,renderAt.Value);}
  else if(!testMode&&SystemParameters.ClientAreaAnimation){
   RenderCascadeOpen(layer,0);cascadeFrameStamp=null;
   CompositionTarget.Rendering+=OnCascadeFrame;
  }else RenderCascadeOpen(layer,RevealDuration);
 }
 readonly System.Collections.Generic.List<SettingLayer> folding=new System.Collections.Generic.List<SettingLayer>();
 readonly System.Diagnostics.Stopwatch foldClock=System.Diagnostics.Stopwatch.StartNew();
 const double BranchFoldSpeed=1.18;
 void RemoveLayerVisuals(SettingLayer layer){
  foreach(var r in layer.Rails)canvas.Children.Remove(r.Path);
  foreach(var n in layer.Nodes){
   canvas.Children.Remove(n.Button);canvas.Children.Remove(n.Label);
   canvas.Children.Remove(n.Stem.Path);canvas.Children.Remove(n.Tip);
   var swatch=n.Tip.Tag as UIElement;if(swatch!=null)canvas.Children.Remove(swatch);
  }
 }
 void RemoveFoldingPage(SettingPage p){
  for(int i=folding.Count-1;i>=0;i--)
   if(folding[i].Page==p){RemoveLayerVisuals(folding[i]);folding.RemoveAt(i);}
 }
 void ClearCascadeFolds(){
  CompositionTarget.Rendering-=OnFoldFrame;
  foreach(var layer in folding)RemoveLayerVisuals(layer);
  folding.Clear();
 }
 void TrimCascade(int count,bool animate=true,bool testFold=false){
  if(cascade.Count<=count)return;
  StopCascadeMotion();
  double start=foldClock.Elapsed.TotalMilliseconds;
  bool useMotion=animate&&(testFold||(!testMode&&SystemParameters.ClientAreaAnimation));
  while(cascade.Count>count){
   var layer=cascade[cascade.Count-1];cascade.RemoveAt(cascade.Count-1);
   if(useMotion&&layer.MotionTime>0){
    layer.FoldStart=start;layer.ReverseFrom=layer.MotionTime;
    RenderCascadeOpen(layer,layer.MotionTime,false);
    folding.Add(layer);start+=36;
   }else RemoveLayerVisuals(layer);
  }
  if(useMotion&&!testFold&&folding.Count>0){
   CompositionTarget.Rendering-=OnFoldFrame;CompositionTarget.Rendering+=OnFoldFrame;
  }
 }
 void OnFoldFrame(object sender,EventArgs args){
  AdvanceCascadeFolds(foldClock.Elapsed.TotalMilliseconds);
  if(folding.Count==0){
   CompositionTarget.Rendering-=OnFoldFrame;
   if(closeSettingsAfterFold)SwitchSettings(false);
  }
 }
 void AdvanceCascadeFolds(double now){
  bool removed=false;
  for(int i=folding.Count-1;i>=0;i--){
   var layer=folding[i];
   double frame=layer.ReverseFrom-Math.Max(0,now-layer.FoldStart)*BranchFoldSpeed;
   RenderCascadeOpen(layer,frame,false);
   if(frame<=0){RemoveLayerVisuals(layer);folding.RemoveAt(i);removed=true;}
  }
  if(removed){if(!settingMode)ProtectLineGroups();QueueMask();}
 }
 void MaskCascade(IntPtr region,Matrix dpi){
  foreach(var layer in ShownSettings())MaskLayer(region,dpi,layer);
  foreach(var layer in folding)MaskLayer(region,dpi,layer);
 }
 void MaskLayer(IntPtr region,Matrix dpi,SettingLayer layer){
  foreach(var r in layer.Rails)MaskLine(region,r.Path,dpi);
  foreach(var n in layer.Nodes){
   MaskLine(region,n.Stem.Path,dpi);MaskControl(region,n.Tip,dpi,true);
   MaskControl(region,n.Button,dpi,true);MaskControl(region,n.Label,dpi,false);
  }
 }
 void RenderCascadeExit(double ms){
  int total=cascade.Count;
  for(int i=0;i<total;i++){
   var layer=cascade[i];
   double progress=Clamp((ms-(total-1-i)*48)/(270-(total-1)*48));
   RenderCascadeOpen(layer,layer.ReverseFrom*(1-progress),false);
  }
 }
 void AdjustCascadeOpacity(){
  foreach(var layer in ShownSettings())foreach(var n in layer.Nodes)((UIElement)n.Button.Content).Opacity=BrightWhiteActive?1:glassOpacity;
 }
 void OpenRootBranch(SettingPage target){if(parallelArcs)UseParallelRoot(target);else GoToSettingsPage(settingsPage==target?SettingPage.Root:target);}
 void GoToSettingsPage(SettingPage destination){
  closeSettingsAfterFold=false;
  bool geometryChange=settingsPage==SettingPage.Geometry||destination==SettingPage.Geometry;

  HideCloseCue();
  if((settingsPage==SettingPage.Color||settingsPage==SettingPage.Palette)&&destination!=SettingPage.Color&&destination!=SettingPage.Palette){
   channel=-1;iconDraft=null;RefreshIconTint();PaintOrbTint(orbTint);
  }
  if(geometryChange){settingsPage=destination;ApplyLayoutDimensions();}
  int existing=cascade.FindIndex(x=>x.Page==destination);SettingLayer added=null;
  if(destination==SettingPage.Root)TrimCascade(0);
  else if(existing>=0)TrimCascade(existing+1);
  else{
   var parent=ParentPage(destination);
   TrimCascade(parent==SettingPage.Root?0:cascade.FindIndex(x=>x.Page==parent)+1);
   AddCascadeLayer(destination,null,true,true,true);added=cascade.Last();
  }
  settingsPage=destination;if(destination!=SettingPage.Geometry)sizeSelection=-1;UpdateSizeSlider();UpdateColorControls();RefreshNavigation(added);
  if(!testMode&&ShownSettings().Any(l=>l.Opening)){CompositionTarget.Rendering-=OnCascadeFrame;CompositionTarget.Rendering+=OnCascadeFrame;}
 }
 void ClickCascade(SettingPage p,int i){
  cascade.Find(layer=>layer.Page==p).Nodes[i].Button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 }
 double StemLength(SettingLayer layer,int i){
  var figure=((PathGeometry)layer.Nodes[i].Stem.Path.Data).Figures[0];
  return (((LineSegment)figure.Segments[0]).Point-figure.StartPoint).Length;
 }
 void TestSharedRayLength(string file){
  var saved=new XElement("lens");StoreLayoutDimensions(saved);
  var migrated=new XElement(saved);migrated.SetAttributeValue("sharedRayLength",null);
  migrated.SetAttributeValue("rayLength",SizeFromPercent(3,24));
  LoadLayoutDimensions(migrated);ApplyLayoutDimensions();
  SwitchSettings(true);items[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  double oldStem=StemLength(cascade[0],2);AssertExteriorOnly(cascade[0]);
  Check(!sharedRayLength&&Math.Abs(oldStem-12)<.01,"v2.34 layout preserved even at slider setting 24");
  ClickCascade(SettingPage.Geometry,3);
  double beforeRoot=(centers[0]-LayoutCenter).Length;sizeSlider.Value=41;
  double longStem=StemLength(cascade[0],2);AssertExteriorOnly(cascade[0]);
  Check(sharedRayLength&&longStem>oldStem+15&&(centers[0]-LayoutCenter).Length>beforeRoot,"dragging slider extends root and already-open branch");
  AssertBranchBearing(cascade[0],centers[7],LayoutCenter);
  SaveSettingsPreview(file,"-SharedRays",new Rect(FrameX+W/2-475,FrameY+H/2-270,775,705));
  items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(StemLength(cascade[0],3)>oldStem+15,"View uses shared ray length");
  ClickCascade(SettingPage.View,3);
  Check(StemLength(cascade[1],3)>oldStem+15,"color submenu uses shared ray length");
  ClickCascade(SettingPage.Color,3);
  Check(StemLength(cascade[2],3)>oldStem+15,"palette submenu uses shared ray length");
  foreach(var layer in cascade)AssertExteriorOnly(layer);
  var persisted=BackupCodec.Stamp(StateDoc());
  Check((string)persisted.Attribute("sharedRayLength")=="1","backup persists all-level scaling");
  SwitchSettings(false);SetOpen(true);
  OpenShortcutCommands(0);
  Check(StemLength(cascade[0],2)>oldStem+15,"right-click commands use the same ray length");
  ClickCascade(SettingPage.CommandRoot,1);
  Check(StemLength(cascade[1],1)>oldStem+15,"command submenus use the same ray length");
  CloseShortcutCommands(false);
  var wing=WingLayout(centers[0],WingDirection(centers[0]),2,38);
  Check(wing.Orbit-wing.Radius-wing.IconSize/2>20,"nested shortcut groups respect the same slider");
  Collapse();LoadLayoutDimensions(saved);ApplyLayoutDimensions();RefreshPage();
 }
 void TestUserGeometry230(string file){
  var keep=(int[])layoutSize.Clone();
  layoutSize[0]=100;layoutSize[1]=63;layoutSize[2]=142;layoutSize[3]=122;
  SwitchSettings(true);
  items[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  ClickCascade(SettingPage.Geometry,2);
  var a=cascade[0].Hub-centers[7];a.Normalize();
  TestFlushLauncher(MainArcRadius+142-67);
  SaveSettingsPreview(file,"-Angle142");
  CommitDimension(175);
  var b=cascade[0].Hub-centers[7];b.Normalize();
  Check((a-b).Length<.001&&b.X<0&&b.Y>0,"reported 142 to 175 change never flips a large geometry branch");
  TestFlushLauncher(MainArcRadius+175-67);
  SaveSettingsPreview(file,"-Angle175");
  backQuick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  items[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  var shortcuts=cascade[0];var origin=centers[2];var down=new Vector(0,1);
  Check((shortcuts.Hub-origin-down*BranchOffset).Length<.01&&shortcuts.Nodes[2].Center.X==origin.X&&
        shortcuts.Nodes.All(n=>n.Center.Y>origin.Y),"reported lower Shortcuts branch: same downward heading at 175, all five below parent");
  var edge=new Rect(-350,-350,984,origin.Y+500);
  var compact=FitBranchRadius(shortcuts.Hub,down,5,76,edge);
  Check(compact<BranchRadius&&Enumerable.Range(0,5).All(i=>{
   var ray=Rotate(down,NodeAngle(i,5,76));var p=shortcuts.Hub+ray*(compact+31);
   return edge.Contains(BranchNodeBounds(p,ray,17,true));
  }),"near lower edge the Shortcuts arc shrinks on exactly the same heading");
  SaveSettingsPreview(file,"-Shortcuts175",new Rect(FrameX+W/2-370,FrameY+H/2-380,740,945));
  SwitchSettings(false);
  Array.Copy(keep,layoutSize,keep.Length);ApplyLayoutDimensions();RefreshPage();
 }
 void AssertExteriorOnly(SettingLayer layer){
  foreach(var rail in layer.Rails){
   var f=((PathGeometry)rail.Path.Data).Figures[0];
   Check(f.Segments.Count==1&&f.Segments[0] is ArcSegment,"only circular segments, no interior radial connectors");
  }
  var first=((PathGeometry)layer.Rails[0].Path.Data).Figures[0];
  double radius=((ArcSegment)first.Segments[0]).Size.Width;
  foreach(var n in layer.Nodes){
   var f=((PathGeometry)n.Stem.Path.Data).Figures[0];
   var pt=((LineSegment)f.Segments[0]).Point;
   Check(Math.Abs((f.StartPoint-layer.Hub).Length-radius)<.05&&(pt-layer.Hub).Length>radius,
    "stem starts on rim and only extends outwards");
  }
 }
 void AssertBranchBearing(SettingLayer layer,Point chosen,Point origin){
  AssertExteriorOnly(layer);
  var ray=chosen-origin;ray.Normalize();
  var drawn=layer.Hub-chosen;drawn.Normalize();
  Check((ray-drawn).Length<.001,"branch continues the selected icon ray: "+layer.Page);
 }
 void TestSettingsBranches(string file){
  foreach(var page in new[]{SettingPage.View,SettingPage.Shortcuts,SettingPage.Backup,SettingPage.Geometry,SettingPage.Position}){
   var anchor=BranchParent(page);AddCascadeLayer(page,RevealDuration);
   AssertBranchBearing(cascade[0],anchor,LayoutCenter);
   TrimCascade(0,false);
  }
  var keepLook=iconLook;var keepTint=orbTint;
  var rootCenter=Canvas.GetLeft(items[4]);var rootGlyph=settingCaptions[4].Text;
  items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(cascade.Count==1&&settingsPage==SettingPage.View&&VisibleCount==SettingCount&&items[4].Visibility==Visibility.Visible&&Canvas.GetLeft(items[4])==rootCenter&&settingCaptions[4].Text==rootGlyph,"View retains the root ring and positions");
  var first=cascade[0];
  var viewButton=first.Nodes[3].Button;
  var contourSample=(Image)((Grid)first.Nodes[1].Button.Content).Children[2];
  var monoSample=(Image)((Grid)first.Nodes[2].Button.Content).Children[2];
  Check(contourSample.Source!=null&&monoSample.Source!=null&&!Object.ReferenceEquals(contourSample.Source,monoSample.Source),"View shows distinct samples of the same icon");
  Check(first.Rails.Length==4&&(first.Hub-centers[4]-new Vector(-BranchOffset/Math.Sqrt(2),-BranchOffset/Math.Sqrt(2))).Length<.01,"settings follow a broken outward half-circle instead of a column");
  var middleRail=((PathGeometry)first.Rails[0].Path.Data).Figures[0];
  var topRail=((PathGeometry)first.Rails[1].Path.Data).Figures[0];
  var circle=(ArcSegment)middleRail.Segments[0];
  Check(Math.Abs(circle.Size.Width-circle.Size.Height)<.01&&Math.Abs(circle.Size.Width-119*.56)<.01&&(middleRail.StartPoint-topRail.StartPoint).Length>7,"circular root radius and a real gap between fragments");
  var nearest=first.Nodes[first.Nodes.Length/2];var outer=first.Nodes[0];
  RenderCascadeOpen(first,0);
  Check(first.Rails[0].Path.Opacity==0&&nearest.Button.Opacity==0&&!nearest.Button.IsHitTestVisible,"branch born hidden and cannot be clicked");
  RenderCascadeOpen(first,32);
  Check(first.Rails[0].Path.Opacity>0&&first.Rails[1].Path.Opacity==0&&nearest.Button.Opacity<.05,"central arc draws before the outer sections, without an interior line");
  RenderCascadeOpen(first,125);
  Check(first.Rails[0].Path.Opacity>0&&nearest.Button.Opacity>.2&&nearest.Button.Opacity<.8&&outer.Button.Opacity>.2&&outer.Button.Opacity<.85,"icons and arc become visible together across several frames");
  RenderCascadeOpen(first,245);
  Check(nearest.Button.Opacity>.90&&outer.Button.Opacity>.90&&nearest.Tip.Opacity>=.59&&nearest.Stem.Path.StrokeDashOffset==0,"icons and endpoints settle continuously before the final frame");
  RenderCascadeOpen(first,RevealDuration);
  Check(Array.TrueForAll(first.Nodes,n=>n.Button.Opacity==1&&n.Button.IsHitTestVisible&&n.Stem.Path.StrokeDashOffset==0),"finished branch settles all shortcuts and stems");
  SaveSettingsPreview(file,"-HalfArc");
  ClickCascade(SettingPage.View,8);
  var rootPlate=(System.Windows.Shapes.Ellipse)((Grid)items[5].Content).Children[0];
  var childPlate=(System.Windows.Shapes.Ellipse)((Grid)first.Nodes[0].Button.Content).Children[0];
  Check(!iconBackground&&rootPlate.Fill==ShortcutHitFill&&rootPlate.Stroke==Brushes.Transparent&&childPlate.Fill==ShortcutHitFill,"icon backgrounds removed without hiding buttons");
  Check(ApplyNativeMask()&&NativeIncludes(centers[5])&&items[5].IsHitTestVisible,"transparent shortcut retains native click area");
  Check((string)BackupCodec.Stamp(StateDoc()).Attribute("iconBackground")=="0","disabled background saved to backup");
  SaveSettingsPreview(file,"-NoIconBackground");
  var control=first.Nodes[8];
  var local=new Point(control.Button.Width/2+9,control.Button.Height/2+7);
  var image=new RenderTargetBitmap((int)FullW,(int)FullH,96,96,PixelFormats.Pbgra32);
  image.Render(frame);
  var pixel=new byte[4];
  var at=control.Button.TranslatePoint(local,frame);
  image.CopyPixels(new Int32Rect((int)at.X,(int)at.Y,1,1),pixel,4,0);
  Check(pixel[3]>0&&pixel[3]<=3,"layered-window pixel alpha outside glyph: "+pixel[3]);
  Check(control.Button.IsHitTestVisible&&VisualTreeHelper.HitTest(control.Button,local)!=null,"WPF hit test outside the glyph");
  Check(ApplyNativeMask()&&NativeIncludes(control.Center+new Vector(9,7)),"painted icon remains inside the native mask");
  var click=new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent};
  control.Label.RaiseEvent(click);
  Check(click.Handled&&iconBackground&&rootPlate.Fill!=ShortcutHitFill&&childPlate.Fill!=ShortcutHitFill,"clicking the label restores the backgrounds");
  ClickCascade(SettingPage.View,8);ClickCascade(SettingPage.View,8);
  Check(iconBackground&&((string)BackupCodec.Stamp(StateDoc()).Attribute("iconBackground"))=="1","the icon can disable and re-enable on the same page");
  AssertBranchBearing(first,centers[4],LayoutCenter);
  ClickCascade(SettingPage.View,1);
  Check(iconLook==IconLook.Outline&&settingsPage==SettingPage.View,"outline selection in place");
  RenderCascadeOpen(first,249);
  double openingOpacity=first.Nodes[0].Button.Opacity;var openingStem=first.Nodes[3].Stem.Path.Data;var openingCenter=first.Nodes[3].Center;
  ClickCascade(SettingPage.View,3);
  Check(first.Opening&&first.MotionTime==249&&first.Nodes[0].Button.Opacity==openingOpacity&&first.Nodes[3].Center==openingCenter&&Object.ReferenceEquals(openingStem,first.Nodes[3].Stem.Path.Data),"opening a child preserves prior in-flight geometry and animation progress");
  RenderCascadeOpen(first,RevealDuration);
  AssertBranchBearing(cascade[1],first.Nodes[3].Center,first.Hub);
  Check(cascade.Count==2&&settingsPage==SettingPage.Color&&colorValue.Visibility==Visibility.Visible&&orb.Visibility==Visibility.Collapsed&&cascade[0].Nodes[3].Button==viewButton,"Color extends View and retains prior branch controls");
  Check(ApplyNativeMask()&&NativeIncludes(cascade[1].Nodes[3].Center),"native visible branch has a hit area");
  ClickCascade(SettingPage.Color,0);
  Check(channelSlider.Visibility==Visibility.Visible&&channel==0,"radial channel slider");
  channelSlider.Value=73;
  Check(draftTint.R==73&&orbTint==keepTint,"slider previews without committing");
  ClickCascade(SettingPage.Color,3);
  Check(cascade.Count==3&&settingsPage==SettingPage.Palette,"third cascade tier");
  AssertBranchBearing(cascade[2],cascade[1].Nodes[3].Center,cascade[1].Hub);
  Check(cascade.TrueForAll(l=>l.Rails.Length==4&&Math.Abs(((ArcSegment)((PathGeometry)l.Rails[1].Path.Data).Figures[0].Segments[0]).Size.Height-MainArcRadius)<.01),"all three tiers repeat the same circular arcs");
  RenderCascadeOpen(cascade[2],100);
  Check(cascade[2].Nodes[0].Button.Opacity>.05&&cascade[2].Nodes[0].Button.Opacity<.65&&Math.Abs(((UIElement)cascade[2].Nodes[0].Tip.Tag).Opacity-cascade[2].Nodes[0].Button.Opacity)<.001&&first.Nodes[0].Button.Opacity==1,"palette swatch fades together with its icon; earlier ring remains visible");
  RenderCascadeOpen(cascade[2],RevealDuration);
  ClickCascade(SettingPage.Palette,2);
  Check(draftTint==Tints[2]&&settingsPage==SettingPage.Palette,"preset selection leaves ancestor and palette visible");
  SaveSettingsPreview(file,"-Cascade");
  var childArc=cascade[2];var parentArc=cascade[1];
  TrimCascade(2,true,true);
  Check(folding.Count==1&&!childArc.Nodes[0].Button.IsHitTestVisible&&parentArc.Nodes[0].Button.Opacity==1,"only the child folds, and it stops accepting clicks");
  AdvanceCascadeFolds(childArc.FoldStart+105);
  Check(childArc.Nodes[0].Button.Opacity>0&&childArc.Nodes[0].Button.Opacity<1&&childArc.Rails[0].Path.Opacity>0&&canvas.Children.Contains(childArc.Rails[0].Path),"icons fade continuously as the arc retracts");
  AdvanceCascadeFolds(childArc.FoldStart+230);
  Check(childArc.Rails[0].Path.StrokeDashOffset>0&&childArc.Rails[0].Path.Opacity>0,"last part of the closing animation retracts the arc");
  AdvanceCascadeFolds(childArc.FoldStart+330);
  Check(folding.Count==0&&!canvas.Children.Contains(childArc.Rails[0].Path)&&parentArc.Nodes[0].Button.Opacity==1,"closed branch removed only after reverse finishes");
  AddCascadeLayer(SettingPage.Palette);
  foreach(var layer in cascade)layer.ReverseFrom=layer.MotionTime;
  RenderCascadeExit(270);
  Check(cascade.TrueForAll(l=>Array.TrueForAll(l.Rails,a=>a.Path.Opacity==0)&&Array.TrueForAll(l.Nodes,n=>n.Button.Opacity==0&&n.Stem.Path.Opacity==0)),"attached half-arcs retract with the cascade");
  backQuick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(cascade.Count==2&&settingsPage==SettingPage.Color&&viewButton==cascade[0].Nodes[3].Button,"back collapses only the last tier");
  backQuick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(settingsPage==SettingPage.View&&orbTint==keepTint&&colorValue.Visibility==Visibility.Collapsed,"back cancels tint preview");
  RenderCascadeOpen(first,249);
  double oldOpening=first.MotionTime;var oldStem=first.Nodes[3].Stem.Path.Data;
  ClickCascade(SettingPage.View,3);
  Check(first.Opening&&first.MotionTime==oldOpening&&Object.ReferenceEquals(oldStem,first.Nodes[3].Stem.Path.Data),"reopening child never snaps the parent to a new frame");RenderCascadeOpen(first,RevealDuration);ClickCascade(SettingPage.Color,5);
  Check(settingsPage==SettingPage.View&&orbTint.HasValue,"apply stores tint");
  var keepIcon=iconTint;var changedOrb=orbTint;
  ClickCascade(SettingPage.View,5);ClickCascade(SettingPage.Color,3);ClickCascade(SettingPage.Palette,1);
  Check(editingIconTint&&iconDraft==DarkGlyph&&iconTint==keepIcon&&orbTint==changedOrb,"dark icon preview is independent of the orb");
  backQuick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));ClickCascade(SettingPage.Color,5);
  Check(iconTint==DarkGlyph&&iconDraft==null&&orbTint==changedOrb,"apply commits only the icon color");
  Check((string)BackupCodec.Stamp(StateDoc()).Attribute("iconColor")==Hex(DarkGlyph),"icon color exported to backup");
  SaveSettingsPreview(file,"-DarkIcons");
  ClickCascade(SettingPage.View,5);ClickCascade(SettingPage.Color,3);
  Check(cascade[2].Nodes.Length==8,"icon palette retains custom colors and includes neutral gray");
  ClickCascade(SettingPage.Palette,2);
  Check(iconDraft==GrayGlyph&&iconTint==DarkGlyph,"gray previews without overwriting dark");
  SaveSettingsPreview(file,"-GrayIcons");
  ClickCascade(SettingPage.Palette,3);
  Check(iconDraft==Colors.Black&&iconTint==DarkGlyph,"pure black is separate from graphite");
  var blackOutline=PickIconArt("explorer.exe",IconLook.Outline) as BitmapSource;
  var blackMono=PickIconArt("explorer.exe",IconLook.Mono) as BitmapSource;
  foreach(var art in new[]{blackOutline,blackMono}){
   var rgb=new byte[art.PixelWidth*art.PixelHeight*4];art.CopyPixels(rgb,art.PixelWidth*4,0);
   bool visible=false;
   for(int k=0;k<rgb.Length;k+=4)if(rgb[k+3]>0){visible=true;Check((rgb[k]|rgb[k+1]|rgb[k+2])==0,"black icon pixels, not white with a black backdrop");}
   Check(visible,"black outline and monochrome both visible");
  }
  backQuick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));ClickCascade(SettingPage.Color,5);
  Check(iconTint==Colors.Black&&(string)BackupCodec.Stamp(StateDoc()).Attribute("iconColor")=="#000000","apply persists black as RGB");
  iconTint=DarkGlyph;RefreshIconTint();
  ClickCascade(SettingPage.View,5);ClickCascade(SettingPage.Color,3);ClickCascade(SettingPage.Palette,0);
  backQuick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));backQuick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(iconTint==DarkGlyph&&iconDraft==null,"cancel restores committed icon color");
  var originalReveal=revealMode;
  ClickCascade(SettingPage.View,7);ClickCascade(SettingPage.Reveal,1);
  Check(settingsPage==SettingPage.Reveal&&revealMode==LensRevealMode.Click,"appearance branch changes the launcher reveal mode");
  ApplyRevealMode(originalReveal);
  backQuick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  iconTint=keepIcon;RefreshIconTint();
  var customColor=EffectiveIconColor;
  ClickCascade(SettingPage.View,6);ClickCascade(SettingPage.Contrast,2);
  Check(rootArcTone.Color==InkDark&&captionTone.Color==InkDark&&EffectiveIconColor==InkDark&&branchTipTone.Color==InkDark,"one preset recolors lines, captions and symbols together");
  Check((string)BackupCodec.Stamp(StateDoc()).Attribute("wallpaperContrast")=="2","wallpaper contrast is verified and saved");
  ClickCascade(SettingPage.Contrast,1);
  Check(rootArcTone.Color==Colors.White&&captionTone.Color==Colors.White&&EffectiveIconColor==Colors.White,"light ink coordinates lines, captions and symbols");
  ClickCascade(SettingPage.Contrast,3);
  Check(BrightWhiteActive&&EffectiveIconColor==Colors.White&&wires[0].Opacity==1&&((string)BackupCodec.Stamp(StateDoc()).Attribute("wallpaperContrast"))=="3","bright white mode is opaque and can be saved");
  SaveSettingsPreview(file,"-BrightWhite");
  ClickCascade(SettingPage.Contrast,0);
  Check(EffectiveIconColor==customColor&&rootArcTone.Color==Color.FromRgb(192,192,206),"custom style restores exact original ink and manual tint");
  backQuick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  items[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check((cascade[0].Hub-centers[2]-new Vector(0,BranchOffset)).Length<.01,"Shortcuts opens down along its button axis");
  Check(settingsPage==SettingPage.Shortcuts&&VisibleCount==SettingCount&&cascade.Count==1&&cascade[0].Nodes.Length==5,"shortcut branch keeps the root ring");
  SaveSettingsPreview(file,"-PublicDirection",new Rect(FrameX+W/2-190,FrameY+H/2-145,380,445));
  items[5].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check((cascade[0].Hub-centers[5]-new Vector(BranchOffset/Math.Sqrt(2),-BranchOffset/Math.Sqrt(2))).Length<.01,"Backup opens up-right along its button axis");
  Check(settingsPage==SettingPage.Backup&&VisibleCount==SettingCount&&cascade.Count==1&&cascade[0].Nodes.Length==3,"backup branch keeps the root ring");
  backQuick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  iconLook=keepLook;SetOrbTint(keepTint);RefreshPage();
  Check(settingsPage==SettingPage.Root&&cascade.Count==0&&settingDisk.Visibility==Visibility.Visible,"settings branch returns to unchanged root");
  items[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  ClickCascade(SettingPage.Geometry,3);
  var initialRadius=(centers[0]-LayoutCenter).Length;var geometryAnchor=centers[7];var geometryHub=cascade[0].Hub;
  CommitDimension(30);
  Check((centers[0]-LayoutCenter).Length>initialRadius+15&&(cascade[0].Hub-geometryHub-(centers[7]-geometryAnchor)).Length<.01,"drag preview moves the setting ring and keeps the editor branch anchored");
  Check(wires[0].Data.Bounds.Height>MainArcRadius,"preview redraws the main rays immediately");
  sizeSlider.ApplyTemplate();
  if(!SystemParameters.HighContrast)Check(sizeSlider.Template.FindName("PART_Track",sizeSlider)!=null&&sizeSlider.Template.FindName("Rail",sizeSlider)!=null,"styled slider retains native track");
  Check(settingsPage==SettingPage.Geometry&&sizeSlider.Visibility==Visibility.Visible&&layoutSize[3]==30&&layoutSize[0]==54,"geometry slider changes the selected parameter only");
  SaveSettingsPreview(file,"-Dimensions");
  ClickCascade(SettingPage.Geometry,2);
  var oldSize=((ArcSegment)((PathGeometry)cascade[0].Rails[1].Path.Data).Figures[0].Segments[0]).Size.Width;
  var oldAxis=cascade[0].Hub-centers[7];oldAxis.Normalize();
  var oldFan=(FanPoint(standardCenters[0],0,4)-standardCenters[0]).Length;
  Check(sizeSlider.Maximum==100,"normalized radial slider range");CommitDimension(180);
  var newSize=((ArcSegment)((PathGeometry)cascade[0].Rails[1].Path.Data).Figures[0].Segments[0]).Size.Width;
  var axis=cascade[0].Hub-centers[7];axis.Normalize();
  Check((oldAxis-axis).Length<.001&&axis.X<0&&axis.Y>0,"sizing keeps the same outward diagonal all the way to maximum");
  var edgeArea=new Rect(-235,-130,640,585);
  double fitted=FitBranchRadius(cascade[0].Hub,axis,5,76,edgeArea);
  Check(fitted<newSize,"at the edge this branch shortens instead of turning");
  for(int k=0;k<5;k++){
   var ray=Rotate(axis,NodeAngle(k,5,76));var point=cascade[0].Hub+ray*(fitted+31);
   Check(edgeArea.Contains(new Rect(point.X-17,point.Y-17,34,34))&&edgeArea.Contains(CaptionRect(point,ray)),"edge fit keeps geometry icons and captions visible");
  }
  Check(newSize>oldSize&&newSize<=BranchRadius+.01&&cascade[0].Nodes[0].Button.Opacity==1,"nested geometry arc resizes immediately with no reopening animation");
  Check((FanPoint(standardCenters[0],0,4)-standardCenters[0]).Length>oldFan+112,"nested launcher shortcut fan follows the same spread");
  SaveSettingsPreview(file,"-WideNested");
  items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  ClickCascade(SettingPage.View,6);
  Check(cascade.Count==2&&cascade.TrueForAll(l=>Math.Abs(((ArcSegment)((PathGeometry)l.Rails[1].Path.Data).Figures[0].Segments[0]).Size.Width-BranchRadius)<.01),"reopened View and Contrast both use the persisted radius");
  items[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  ClickCascade(SettingPage.Geometry,5);
  Check(layoutSize[3]==14&&sizeSlider.Visibility==Visibility.Collapsed,"reset sizes restores defaults and closes the slider");
  Check(ApplyNativeMask(),"native region for outside settings check");
  DismissSettingsAt(new Point(W/2,H/2));Check(settingMode,"right-click area inside settings does not close it");
  DismissSettingsAt(new Point(-330,-330));Check(!settingMode&&orb.Visibility==Visibility.Visible,"right click outside returns to the launcher, without exiting");
  SwitchSettings(true);
 }
}}
