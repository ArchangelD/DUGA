using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Xml.Linq;
namespace FrostLineLens {
sealed partial class LensWindow {
 const int WingLimit=BackupCodec.MaxChildren;
 const double MarginSpace=60;
 // Allow a deep outward cascade on a wide desktop instead of bending inside an artificial frame edge.
 const double ExtraX=960,FrameX=MarginSpace+ExtraX;
 const double ExtraY=650,FrameY=MarginSpace+ExtraY;
 const double FullW=W+2*FrameX,FullH=H+2*FrameY;
 readonly Canvas frame=new Canvas{Width=FullW,Height=FullH,ClipToBounds=true};
 sealed class Branch {
  public string Name,Target,Icon;
  public readonly List<Branch> Children=new List<Branch>();
  public Branch(string name,string target){Name=name;Target=target;}
  public Branch DeepCopy(){
   var copy=new Branch(Name,Target){Icon=Icon};
   foreach(var child in Children)copy.Children.Add(new Branch(child.Name,child.Target){Icon=child.Icon});
   return copy;
  }
 }
 readonly List<List<Branch>> branches=new List<List<Branch>>();
 readonly List<Point> wingCenters=new List<Point>();
 readonly List<FrameworkElement> wingVisuals=new List<FrameworkElement>();
 int activeWing=-1;
 List<Branch> Links(int slot){
  while(branches.Count<=slot)branches.Add(new List<Branch>());
  return branches[slot];
 }
 static List<Branch> ReadLinks(XElement slot,Func<string,string> migrate=null,int depth=1){
  var list=new List<Branch>();
  if(depth>2)return list;
  foreach(var item in slot.Elements("child")){
   var name=(string)item.Attribute("name");var target=(string)item.Attribute("path");
   if(string.IsNullOrWhiteSpace(name)||string.IsNullOrWhiteSpace(target))continue;
   if(list.Count>=WingLimit)break;
   var link=new Branch(name,migrate==null?target:migrate(target)){Icon=ReadCustomIcon(item)};
   if(depth<2)link.Children.AddRange(ReadLinks(item,migrate,depth+1));
   list.Add(link);
  }
  return list;
 }
 static XElement WriteBranch(Branch link,int depth=1){
  var node=new XElement("child",new XAttribute("name",link.Name),new XAttribute("path",link.Target));
  if(link.Icon!=null)node.SetAttributeValue("icon",link.Icon);
  if(depth<2)foreach(var child in link.Children)node.Add(WriteBranch(child,depth+1));
  return node;
 }
 void RemoveWing(){
  ClearRootProtection();StopShortcutMicroMotion();
  StopAllWingOpenings();
  CloseThirdWing();
  EndWingDrag();
  StopWingScroll();wingWheelRoot=-1;wingWheelRemainder=0;
  foreach(var wing in parkedWings.Values)foreach(var visual in wing.Visuals)canvas.Children.Remove(visual);
  parkedWings.Clear();RemoveActiveWing();
  if(!settingMode&&(launcherEdgeFactor!=1||wingRoomReserve>0)){launcherEdgeFactor=1;wingRoomReserve=0;ApplyLayoutDimensions();QueueMask();}
 }
 void RemoveActiveWing(){
  if(thirdRoot==activeWing)CloseThirdWing();
  if(wingDragRoot==activeWing&&activeWing>=0)EndWingDrag();
  StopWingScroll();FinishWingOpening(wingStrip);wingStrip=null;
   ClearWingDropPreview();
  activeWing=-1;
  foreach(var node in wingVisuals)canvas.Children.Remove(node);
  wingVisuals.Clear();wingCenters.Clear();QueueMask();
 }
 static bool OnWingRoute(Point p,Point anchor,Point end){
  var v=end-anchor;
  var t=Math.Max(0,Math.Min(1,Vector.Multiply(p-anchor,v)/v.LengthSquared));
  return (p-(anchor+t*v)).LengthSquared<=19*19;
 }
 void ShowWing(int slotIndex,int requestedOffset=-1){
  IdleState(true);
  int slot=page*8+slotIndex;
  if(!open||settingMode||draggingItem!=null||slotIndex<0||slotIndex>=RevealedCount)return;
  if(activeWing==slotIndex&&requestedOffset<0)return;
  var links=Links(slot);
  if(links.Count==0){if(!parallelArcs)RemoveWing();return;}
  if(parallelArcs){
   if(requestedOffset<0&&parkedWings.ContainsKey(slotIndex)){ParkActiveWing();RestoreParkedWing(slotIndex);return;}
   var offsets=CaptureWingOffsets();offsets[slotIndex]=Math.Max(0,requestedOffset);
   RebuildWingRing(offsets,slotIndex,slotIndex);return;
  }
  RebuildWingRing(new Dictionary<int,int>{{slotIndex,Math.Max(0,requestedOffset)}},slotIndex,slotIndex);
 }
 void PaintWing(int root,int offset,WingArc arc,bool animate){
  activeWing=root;activeWingIconSize=arc.IconSize;
  wingStrip=new WingStrip{Arc=arc,Anchor=arc.Center,Links=Links(page*8+root)};
  wingStrip.Target=BoundOffset(offset,wingStrip.Max);
  bool custom=animate&&UseCustomWingMotion;
  wingStrip.Rails=new List<BranchStroke>(WingRails(arc,BrightWhiteActive?1:.64)).ToArray();
  foreach(var rail in wingStrip.Rails){
   wingVisuals.Add(rail.Path);if(animate&&!custom)AnimateWingRail(rail,0,180);
  }
  if(wingStrip.Max>0)AddWingDragRail(root,arc);
  RenderWingStrip(wingStrip.Target,animate&&!custom);
  if(custom)StartWingOpening(wingStrip,centers[root]);
 }

 ContextMenu WingMenu(int parent,Branch link){
  var cm=new ContextMenu();HookPopupDismiss(cm);
  if(link.Children.Count>0){
   var openTarget=new MenuItem{Header=L10n.T("Открыть файл или папку","Open file or folder")};
   openTarget.Click+=(s,e)=>RunShortcut(link.Target,link.Name);cm.Items.Add(openTarget);
  }
  var add=new MenuItem{Header=L10n.T("Добавить на третье кольцо","Add to third ring")};
  add.IsEnabled=link.Children.Count<WingLimit;
  foreach(bool folder in new[]{false,true}){
   var pick=new MenuItem{Header=folder?L10n.T("Папку…","Folder…"):L10n.T("Файл или программу…","File or app…")};
   pick.Click+=(s,e)=>PickThirdTarget(parent,link,folder);add.Items.Add(pick);
  }
  cm.Items.Add(add);
  cm.Items.Add(AddToArcMenu(Links(page*8+parent).Count<WingLimit,folder=>AddWing(parent,folder)));
  cm.Items.Add(CreateReplaceMenu(parent,link));
  var customize=new MenuItem{Header=L10n.T("Изменить значок…","Change icon…")};customize.Click+=(s,e)=>{if(Links(page*8+parent).Contains(link))EditShortcutIcon(page*8+parent,link);};cm.Items.Add(customize);
  var favorite=new MenuItem{Header=FavoriteAction(link.Target)};favorite.Click+=(s,e)=>ToggleFavorite(link.Target);cm.Items.Add(favorite);
  cm.Opened+=(s,e)=>favorite.Header=FavoriteAction(link.Target);
  var remove=new MenuItem{Header=L10n.T("Убрать вложенный ярлык","Remove nested shortcut")};remove.Click+=(s,e)=>{
   var links=Links(page*8+parent);if(!links.Contains(link))return;int offset=activeWing==parent&&wingStrip!=null?(int)Math.Round(wingStrip.Offset):WingOffsetForChild(page*8+parent,links.IndexOf(link));RememberShortcutEdit();links.Remove(link);SaveSettings();RefreshWingOffset(parent,offset);
  };cm.Items.Add(remove);
  var transfer=new MenuItem{Header=L10n.T("Переместить в группу","Move to group")};cm.Items.Insert(0,transfer);cm.Opened+=(s,e)=>{menuOpen=true;int slot=page*8+parent;int child=Links(slot).IndexOf(link);if(child>=0)PopulateGroupMoves(transfer,new MoveRef(slot,child));};
  cm.Closed+=(s,e)=>{menuOpen=false;outsideSince=-1;Schedule();};
  return cm;
 }
 MenuItem AddToArcMenu(bool enabled,Action<bool> pickTarget){
  var entry=new MenuItem{Header=L10n.T("Добавить на эту дугу","Add to this arc"),IsEnabled=enabled};
  foreach(bool folder in new[]{false,true}){
   var pick=new MenuItem{Header=folder?L10n.T("Папку…","Folder…"):L10n.T("Файл или программу…","File or app…")};
   pick.Click+=(s,e)=>pickTarget(folder);entry.Items.Add(pick);
  }
  return entry;
 }
 MenuItem CreateReplaceMenu(int index,Branch child){
  var replace=new MenuItem{Header=L10n.T("Заменить ярлык","Replace shortcut")};
  replace.ToolTip=L10n.T("Сохраняет место и вложенные ярлыки","Keeps its position and nested shortcuts");
  foreach(bool folder in new[]{false,true}){
   var item=new MenuItem{Header=folder?L10n.T("На папку…","With a folder…"):L10n.T("На файл или программу…","With a file or app…")};
   item.Click+=(s,e)=>{
    int slot=page*8+index;
    var path=PickTarget(folder);
    if(!ReplaceShortcut(slot,child,path))return;
    if(child==null)RefreshPage();
    else RefreshWingOffset(index,WingOffsetForChild(slot,Links(slot).IndexOf(child)));
    SaveSettings();
   };
   replace.Items.Add(item);
  }
  return replace;
 }
 bool ReplaceShortcut(int slot,Branch child,string path){
  if(slot<0||slot>=targets.Count||string.IsNullOrWhiteSpace(path))return false;
  if(child!=null&&!Links(slot).Exists(item=>item==child||item.Children.Contains(child)))return false;
  string name=LabelFor(path);string kept;if(!TryKeepShortcutTarget(path,out kept)){ReportShortcutCopyFailure();return false;}path=kept;RememberShortcutEdit();string prior=child==null?targets[slot]:child.Target;
  if(child==null){targets[slot]=path;labels[slot]=name;}
  else{child.Target=path;child.Name=name;}
  RetargetFavorite(prior,path);
  return true;
 }
 void TestReplaceShortcut(){
  Check(CommandReplaceNames.Length==4,"radial replacement exposes files, folders and virtual groups");
  int count=targets.Count;string label=labels[0],target=targets[0],untouched=targets[1];
  var children=Links(0);var child=new Branch("fixture","notepad.exe");children.Add(child);
  try{
   var dir=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
   Check(!ReplaceShortcut(0,null,null)&&targets[0]==target,"cancel preserves target");
   Check(ReplaceShortcut(0,null,dir)&&targets[0]==dir&&targets[1]==untouched&&targets.Count==count&&Links(0)==children&&children.Contains(child),"replace root target in place with children intact");
   Check(ReplaceShortcut(0,child,"explorer.exe")&&child.Target=="explorer.exe"&&child.Name=="explorer"&&targets[0]==dir,"replace child without altering parent");
  }finally{children.Remove(child);labels[0]=label;targets[0]=target;}
 }
 void AddWing(int index,bool folder){
  int slot=page*8+index;
  if(slot>=targets.Count)return;
  var list=Links(slot);
  if(list.Count>=WingLimit){GraphiteTheme.Notice(this,L10n.T("Лимит вложенных ярлыков","Nested shortcut limit"),L10n.T("На одну дугу можно добавить до ","Each arc can hold up to ")+WingLimit+L10n.T(" ярлыков."," shortcuts."));return;}
  bool prior=menuOpen;menuOpen=true;string path=null;
  try{path=PickTarget(folder);}finally{menuOpen=prior;}
  if(path==null)return;
  string kept;if(!TryKeepShortcutTarget(path,out kept)){ReportShortcutCopyFailure();return;}RememberShortcutEdit();list.Add(new Branch(LabelFor(path),kept));SaveSettings();SetOpen(true);RefreshWingOffset(index,WingOffsetForChild(slot,list.Count-1));
 }
 string PickTarget(bool folder){
  if(folder){using(var dlg=new System.Windows.Forms.FolderBrowserDialog{Description=L10n.T("Выбери папку для ярлыка","Choose a folder for the shortcut"),ShowNewFolderButton=false})
    return dlg.ShowDialog()==System.Windows.Forms.DialogResult.OK?dlg.SelectedPath:null;}
  var pick=ChooseFile();return pick.ShowDialog(this)==true?pick.FileName:null;
 }
 static string LabelFor(string path){
  if(Directory.Exists(path)){string label=new DirectoryInfo(path).Name;return string.IsNullOrWhiteSpace(label)?path:label;}
  return System.IO.Path.GetFileNameWithoutExtension(path);
 }
 void SaveWingPreview(string file,string suffix="-Nested"){
  frame.Measure(new Size(FullW,FullH));frame.Arrange(new Rect(0,0,FullW,FullH));frame.UpdateLayout();
  var bmp=new RenderTargetBitmap((int)FullW*2,(int)FullH*2,192,192,PixelFormats.Pbgra32);
  bmp.Render(frame);
  var px=new byte[(int)FullW*(int)FullH*16];bmp.CopyPixels(px,(int)FullW*8,0);
  Check(px[3]==0,"outer frame corner fully transparent");
  var scene=new DrawingVisual();
  using(var dc=scene.RenderOpen()){dc.DrawRectangle(Linear("#303338","#171A20"),null,new Rect(0,0,FullW,FullH));dc.DrawImage(bmp,new Rect(0,0,FullW,FullH));}
  var dark=new RenderTargetBitmap((int)FullW*2,(int)FullH*2,192,192,PixelFormats.Pbgra32);dark.Render(scene);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(dark));
  using(var f=File.Create(System.IO.Path.ChangeExtension(file,null)+suffix+".png"))enc.Save(f);
 }
}}
