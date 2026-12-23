using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;

namespace FrostLineLens {
sealed partial class LensWindow {
 bool parallelArcs;
 readonly Dictionary<SettingPage,List<SettingLayer>> parkedSettings=new Dictionary<SettingPage,List<SettingLayer>>();
 readonly Dictionary<int,ParkedWing> parkedWings=new Dictionary<int,ParkedWing>();
 sealed class ParkedWing {
  public List<Point> Centers;
  public List<FrameworkElement> Visuals;
  public double Size;
  public WingStrip Strip;
 }
 IEnumerable<SettingLayer> ShownSettings(){return cascade.Concat(parkedSettings.Values.SelectMany(x=>x));}
 IEnumerable<FrameworkElement> ShownWingVisuals(){return wingVisuals.Concat(parkedWings.Values.SelectMany(x=>x.Visuals)).Concat(thirdVisuals);}
 SettingPage CurrentSettingsRoot{get{return cascade.Count==0?SettingPage.Root:cascade[0].Page;}}
 void RemoveParkedSettings(){
  foreach(var path in parkedSettings.Values)foreach(var layer in path)RemoveLayerVisuals(layer);
  parkedSettings.Clear();QueueMask();
 }
 void FocusSettingsPath(){
  settingsPage=cascade.Count==0?SettingPage.Root:cascade[cascade.Count-1].Page;
  sizeSelection=-1;HideCloseCue();UpdateSizeSlider();UpdateColorControls();RefreshCascade();QueueMask();
 }
 void ParkSettingsPath(){
  if(cascade.Count==0)return;
  // There is one shared editor in the sphere. Discard unsaved live color edits when leaving its path.
  if(settingsPage==SettingPage.Color||settingsPage==SettingPage.Palette)GoToSettingsPage(SettingPage.View);
  StopCascadeMotion();
  foreach(var layer in cascade)RenderCascadeOpen(layer,RevealDuration);
  parkedSettings[CurrentSettingsRoot]=new List<SettingLayer>(cascade);
  cascade.Clear();FocusSettingsPath();
 }
 void UseParallelRoot(SettingPage target){
  if(CurrentSettingsRoot==target){GoToSettingsPage(SettingPage.Root);return;}
  List<SettingLayer> earlier;
  if(parkedSettings.TryGetValue(target,out earlier)){
   parkedSettings.Remove(target);
   // Clicking the root icon of an already-open branch toggles it off independently.
   foreach(var layer in earlier)RemoveLayerVisuals(layer);
   RefitOpenedSettings(false);RefreshCascade();QueueMask();return;
  }
  ParkSettingsPath();
  GoToSettingsPage(target);
 }
 void SelectOwningPath(SettingLayer layer){
  if(!parallelArcs||cascade.Contains(layer))return;
  var pair=parkedSettings.FirstOrDefault(x=>x.Value.Contains(layer));
  if(pair.Value==null)return;
  ParkSettingsPath();
  parkedSettings.Remove(pair.Key);
  cascade.AddRange(pair.Value);FocusSettingsPath();
 }
 void ReflowParkedSettings(){
  if(parkedSettings.Count==0)return;
  var order=parkedSettings.ToArray();
  var selected=new List<SettingLayer>(cascade);
  RemoveParkedSettings();cascade.Clear();
  foreach(var entry in order){
   foreach(var layer in entry.Value)AddCascadeLayer(layer.Page,RevealDuration);
   parkedSettings.Add(entry.Key,new List<SettingLayer>(cascade));
   cascade.Clear();
  }
  cascade.AddRange(selected);ProtectLineGroups();QueueMask();
 }
 void RemoveParkedWing(int root){
  if(thirdRoot==root)CloseThirdWing();
  ParkedWing wing;
  if(!parkedWings.TryGetValue(root,out wing))return;
  if(wingDragRoot==root)EndWingDrag();
  FinishWingOpening(wing.Strip);
  foreach(var visual in wing.Visuals)canvas.Children.Remove(visual);
  parkedWings.Remove(root);QueueMask();
 }
 void ParkActiveWing(){
  if(activeWing>=0){
   StopWingScroll(true);
   parkedWings.Add(activeWing,new ParkedWing{Centers=new List<Point>(wingCenters),Visuals=new List<FrameworkElement>(wingVisuals),Size=activeWingIconSize,Strip=wingStrip});wingStrip=null;
   wingCenters.Clear();wingVisuals.Clear();activeWing=-1;
  }
 }
 bool RestoreParkedWing(int root){
  ParkedWing wing;
  if(!parkedWings.TryGetValue(root,out wing))return false;
  parkedWings.Remove(root);activeWing=root;activeWingIconSize=wing.Size;wingStrip=wing.Strip;
  wingCenters.AddRange(wing.Centers);wingVisuals.AddRange(wing.Visuals);QueueMask();return true;
 }
 bool InParkedWingRoute(Point p){
  foreach(var entry in parkedWings)foreach(var end in entry.Value.Centers)
   if((p-end).Length<=entry.Value.Size/2+4||OnWingRoute(p,centers[entry.Key],end))return true;
  return false;
 }
 void ToggleWing(int root){
  if(parkedWings.ContainsKey(root)||(parallelArcs&&activeWing==root))CloseRingGroup(root);
  else if(activeWing==root){
   RemoveWing();if(launcherEdgeFactor!=1){launcherEdgeFactor=1;ApplyLayoutDimensions();QueueMask();}
  }else{
   ShowWing(root);pinned=true;closeTimer.Stop();
  }
 }
 void ToggleParallelArcs(){
  parallelArcs=!parallelArcs;
  if(!parallelArcs){
   RemoveParkedSettings();
   foreach(int root in parkedWings.Keys.ToArray())RemoveParkedWing(root);
   if(activeWing>=0&&wingStrip!=null&&wingStrip.Arc.Shared){int root=activeWing;int offset=(int)Math.Round(wingStrip.Target);RemoveWing();ShowWing(root,offset);}
  }
  RefitOpenedSettings(false);RefreshCascade();SaveSettings();
 }
 void TestParallelArcs(string file){
  var keep=parallelArcs;var sizes=new XElement("lens");StoreLayoutDimensions(sizes);
  var a=new Branch("Fixture A","notepad.exe");var b=new Branch("Fixture B","explorer.exe");
  try{
   Check(!parallelArcs,"old profiles keep the single branch behavior");
   SwitchSettings(true);items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   ClickCascade(SettingPage.View,7);ClickCascade(SettingPage.Reveal,3);
   Check(parallelArcs&&(string)BackupCodec.Stamp(StateDoc()).Attribute("parallelArcs")=="1","multi-arc setting is backed up");
   SettingsBack();
   var original=cascade[0];
   items[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(CurrentSettingsRoot==SettingPage.Geometry&&ShownSettings().Count()==2&&parkedSettings[SettingPage.View][0]==original,
     "View stays open alongside Sizes");
   Check(ApplyNativeMask()&&NativeIncludes(original.Nodes[0].Center)&&NativeIncludes(cascade[0].Nodes[0].Center),"both settings arcs stay clickable");
   ClickCascade(SettingPage.Geometry,3);sizeSlider.Value=24;
   var view=parkedSettings[SettingPage.View][0];
   AssertBranchBearing(view,centers[4],LayoutCenter);
   SaveSettingsPreview(file,"-ParallelArcs",new Rect(FrameX+W/2-435,FrameY+H/2-389,740,770));
   view.Nodes[6].Button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(settingsPage==SettingPage.Contrast&&parkedSettings.ContainsKey(SettingPage.Geometry),"parked branch remains interactive");
   items[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(!parkedSettings.ContainsKey(SettingPage.Geometry)&&settingsPage==SettingPage.Contrast,"an open root toggles off without hiding the other");
   SwitchSettings(false);
   Check(parkedSettings.Count==0&&cascade.Count==0,"closing settings clears the entire visible tree");
   Links(0).Add(a);Links(1).Add(b);SetOpen(true);
   items[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));items[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(activeWing==1&&parkedWings.ContainsKey(0)&&ApplyNativeMask()&&NativeIncludes(parkedWings[0].Centers[0]),"two shortcut groups stay open and clickable");
   items[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(activeWing==1&&parkedWings.Count==0,"clicking earlier group again closes only that group");
   items[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));ToggleParallelArcs();
   Check(!parallelArcs&&parkedWings.Count==0,"switching back closes other groups");
  }finally{parallelArcs=keep;Links(0).Remove(a);Links(1).Remove(b);SwitchSettings(false);Collapse();LoadLayoutDimensions(sizes);ApplyLayoutDimensions();}
 }
}}
