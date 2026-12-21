using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace FrostLineLens {
sealed partial class LensWindow {
 sealed class ShortcutUndo {
  public string[] Names,Targets,Favorites;
  public List<Branch>[] Branches;
  public int Page;
  public bool More;
 }
 ShortcutUndo shortcutUndo;
 bool CanUndoShortcutEdit {get{return shortcutUndo!=null&&!exiting&&draggingItem==null&&!menuOpen;}}
 void RememberShortcutEdit(){
  var snapshot=new ShortcutUndo{Names=labels.ToArray(),Targets=targets.ToArray(),Favorites=favoriteTargets.ToArray(),Branches=new List<Branch>[labels.Count],Page=page,More=moreOpen};
  for(int i=0;i<snapshot.Branches.Length;i++){
   var group=new List<Branch>();
   if(i<branches.Count)foreach(var link in branches[i])group.Add(link.DeepCopy());
   snapshot.Branches[i]=group;
  }
  shortcutUndo=snapshot;
 }
 void ClearShortcutUndo(){shortcutUndo=null;}
 bool UndoShortcutEdit(){
  if(!CanUndoShortcutEdit)return false;
  var snapshot=shortcutUndo;
  ClearShortcutUndo();
  labels.Clear();labels.AddRange(snapshot.Names);
  targets.Clear();targets.AddRange(snapshot.Targets);
  favoriteTargets.Clear();favoriteTargets.AddRange(snapshot.Favorites);
  branches.Clear();branches.AddRange(snapshot.Branches);
  page=Math.Max(0,Math.Min(snapshot.Page,Pages-1));
  moreOpen=!settingMode&&open&&snapshot.More&&VisibleCount>4;
  RefreshPage();
  SaveSettings();
  return true;
 }
 void OnShortcutUndoKey(object sender,KeyEventArgs e){
  if(e.Key!=Key.Z||Keyboard.Modifiers!=ModifierKeys.Control||settingMode||CommandsOpen||
     !IsKeyboardFocusWithin||e.OriginalSource is TextBoxBase||e.OriginalSource is System.Windows.Controls.PasswordBox)return;
  if(UndoShortcutEdit())e.Handled=true;
 }
 void TestShortcutUndo(){
  SwitchSettings(false);Collapse();SetOpen(true);
  labels.Clear();labels.AddRange(new[]{"Alpha","Beta","Gamma"});
  targets.Clear();targets.AddRange(new[]{"notepad.exe","explorer.exe","ms-settings:"});
  page=0;branches.Clear();Links(0).Add(new Branch("Old child","notepad.exe"));RefreshPage();
  ClearShortcutUndo();
  Check(!UndoShortcutEdit(),"undo is one step, initially unavailable");
  Check(!ReplaceShortcut(0,null,null)&&!CanUndoShortcutEdit,"cancelled replacement does not overwrite undo");
  var child=Links(0)[0];
  Check(ReplaceShortcut(0,child,"explorer.exe")&&child.Name=="explorer"&&CanUndoShortcutEdit,"child replacement records the previous tree");
  ApplyOpacity(.75);
  Check(UndoShortcutEdit()&&Links(0)[0].Name=="Old child"&&Links(0)[0].Target=="notepad.exe"&&Links(0)[0]!=child&&Math.Abs(glassOpacity-.75)<.001,
   "undo restores child by value and preserves appearance");
  Check(!UndoShortcutEdit(),"one undo consumes the snapshot");
  items[0].RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Right){RoutedEvent=UIElement.MouseRightButtonUpEvent});
  ClickCascade(SettingPage.CommandRoot,5);
  Check(labels.Count==2&&UndoShortcutEdit()&&labels[0]=="Alpha"&&Links(0).Count==1,"undo restores removed root and its entire branch");
  ShowWing(0);
  var menu=WingMenu(0,Links(0)[0]);
  ((System.Windows.Controls.MenuItem)menu.Items[menu.Items.Count-1]).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.MenuItem.ClickEvent));
  Check(Links(0).Count==0&&UndoShortcutEdit()&&Links(0)[0].Name=="Old child","undo restores child removed via its context menu");
  Check(Transfer(new MoveRef(0,0),new MoveRef(1),false)&&Links(1).Count==1&&UndoShortcutEdit()&&Links(0).Count==1&&Links(1).Count==0,
   "undo reverts a cross-group drag");
  MoveToFront(2);
  Check(labels[0]=="Gamma"&&UndoShortcutEdit()&&labels[0]=="Alpha","undo restores root order and page");
  Check(ApplyVirtualShortcut(0,0,"Group")&&IsVirtualTarget(targets[0])&&UndoShortcutEdit()&&targets[0]=="notepad.exe"&&Links(0).Count==1,
   "undo restores a target replaced with a virtual group");
  RememberShortcutEdit();ClearShortcutUndo();Check(!CanUndoShortcutEdit,"profile import can invalidate previous undo");
  Collapse();
 }
}}
