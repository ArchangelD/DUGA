using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace FrostLineLens {
sealed partial class LensWindow {
 int commandIndex=-1,commandInputEpoch,commandGroupPage;
 readonly List<int> commandGroups=new List<int>();
 const int GroupsPerBranch=5;
 bool CommandsOpen {get{return commandIndex>=0;}}
 static bool IsShortcutCommandPage(SettingPage p){return p>=SettingPage.CommandRoot&&p<=SettingPage.CommandGroup;}
 static string[] CommandMainNames {get{return new[]{ L10n.T("Открыть","Open"),L10n.T("Добавить внутрь","Add nested"),L10n.T("Первым","Move to first"),L10n.T("В группу","Move to group"),L10n.T("Заменить","Replace"),L10n.T("Убрать ярлык","Remove shortcut"),L10n.T("В избранное","Add to favorites"),L10n.T("Изменить значок","Change icon") };}}
 static string[] CommandAddNames {get{return new[]{ L10n.T("Файл или программа","File or app"),L10n.T("Папка","Folder"),L10n.T("Назад","Back") };}}
 static string[] CommandReplaceNames {get{return new[]{ L10n.T("На файл или программу","With a file or app"),L10n.T("На папку","With a folder"),VirtualTitle,L10n.T("Назад","Back") };}}
 static readonly string[] CommandMainGlyphs={
  "M5 4 L20 12 5 20 Z","M3 6 L9 6 11 8 21 8 21 19 3 19 Z M12 11 L12 17 M9 14 L15 14",
  "M12 19 L12 5 M6 11 L12 5 18 11 M6 2 L18 2","M5 8 L19 8 M15 4 L19 8 15 12 M19 16 L5 16 M9 12 L5 16 9 20",
  "M4 20 L8 19 20 7 17 4 5 16 Z M14 7 L17 10","M5 6 L19 6 M8 6 L8 20 16 20 16 6 M9 3 L15 3",FavoriteStar,"M4 20 L8 19 20 7 17 4 5 16 Z M14 7 L17 10"};
 const string CommandBackGlyph="M19 12 L5 12 M11 6 L5 12 11 18";
 string[] ShortcutCommandNames(SettingPage p){
  if(p==SettingPage.CommandRoot){
   var names=CommandMainNames;
   if(commandIndex<0)return names;
   string target=targets[page*8+commandIndex];
   if(!IsVirtualTarget(target)){names[6]=FavoriteAction(target);return names;}
   names[0]=L10n.T("Раскрыть","Expand");names[4]=L10n.T("Изменить","Edit");Array.Resize(ref names,6);return names;
  }
  if(p==SettingPage.CommandAdd)return CommandAddNames;
  if(p==SettingPage.CommandReplace)return CommandReplaceNames;
  var rows=new List<string>();
  int start=commandGroupPage*GroupsPerBranch;
  for(int j=start;j<Math.Min(start+GroupsPerBranch,commandGroups.Count);j++)rows.Add(RootDisplayName(commandGroups[j]));
  if(rows.Count==0)rows.Add(L10n.T("Нет подходящих групп","No eligible groups"));
  if(commandGroups.Count>GroupsPerBranch)rows.Add(L10n.T("Ещё группы","More groups"));
  rows.Add(L10n.T("Назад","Back"));return rows.ToArray();
 }
 string ShortcutCommandGlyph(SettingPage p,int i){
  if(p==SettingPage.CommandRoot)return CommandMainGlyphs[i];
  if(i==ShortcutCommandNames(p).Length-1)return CommandBackGlyph;
  if(p==SettingPage.CommandGroup)return i>=Math.Min(GroupsPerBranch,commandGroups.Count-commandGroupPage*GroupsPerBranch)?ArrowGlyph:FolderGlyph;
  return i==0?FileGlyph:p==SettingPage.CommandReplace&&i==2?VirtualGlyph:FolderGlyph;
 }
 Point ShortcutCommandAnchor(SettingPage p){
  if(p==SettingPage.CommandRoot)return centers[commandIndex];
  int origin=p==SettingPage.CommandAdd?1:p==SettingPage.CommandGroup?3:4;
  return cascade[0].Nodes[origin].Center;
 }
 void OpenShortcutCommands(int index){
  if(exiting||settingMode||index<0||index>=RevealedCount)return;
  if(CommandsOpen&&commandIndex==index){CloseShortcutCommands();return;}
  CloseShortcutCommands();SetOpen(true);RemoveWing();hint.Visibility=Visibility.Collapsed;
  commandIndex=index;commandInputEpoch++;closeTimer.Stop();
  AddCascadeLayer(SettingPage.CommandRoot);SyncPopupInput();QueueMask();
 }
 void CloseShortcutCommands(bool smooth=true){
  if(!CommandsOpen)return;
  commandIndex=-1;commandInputEpoch++;
  TrimCascade(0,smooth);SyncPopupInput();QueueMask();Schedule();
 }
 void OpenCommandSubpage(SettingPage p){
  TrimCascade(1);
  AddCascadeLayer(p);QueueMask();
 }
 void UseShortcutCommand(SettingPage p,int choice){
  if(!CommandsOpen||settingMode||exiting)return;
  int i=commandIndex,slot=page*8+i;
  if(slot<0||slot>=targets.Count)return;
  if(p==SettingPage.CommandRoot){
   switch(choice){
    case 0:CloseShortcutCommands(false);if(IsVirtualTarget(targets[slot]))ShowWing(i);else RunShortcut(targets[slot],labels[slot]);break;
    case 1:OpenCommandSubpage(SettingPage.CommandAdd);break;
    case 2:CloseShortcutCommands(false);MoveToFront(slot);break;
    case 3:
     commandGroups.Clear();commandGroupPage=0;
     for(int n=0;n<labels.Count;n++)if(CanTransfer(new MoveRef(slot),new MoveRef(n),true))commandGroups.Add(n);
     OpenCommandSubpage(SettingPage.CommandGroup);break;
    case 4:if(IsVirtualTarget(targets[slot])){CloseShortcutCommands(false);EditVirtualShortcut(slot);}else OpenCommandSubpage(SettingPage.CommandReplace);break;
    case 6:CloseShortcutCommands(false);ToggleFavorite(targets[slot]);break;
    case 7:CloseShortcutCommands(false);EditShortcutIcon(slot);break;
    case 5:
     if(labels.Count<=1)return;
     CloseShortcutCommands(false);
     RememberShortcutEdit();labels.RemoveAt(slot);targets.RemoveAt(slot);Links(slot);branches.RemoveAt(slot);
     page=Math.Min(page,Pages-1);RefreshPage();SaveSettings();break;
   }
   return;
  }
  if(choice==ShortcutCommandNames(p).Length-1){TrimCascade(1);QueueMask();return;}
  if(p==SettingPage.CommandAdd){CloseShortcutCommands(false);AddWing(i,choice==1);return;}
  if(p==SettingPage.CommandReplace){
   CloseShortcutCommands(false);
   if(choice==2){EditVirtualShortcut(slot);return;}string path=PickTarget(choice==1);
   if(ReplaceShortcut(slot,null,path)){RefreshPage();SaveSettings();}
   return;
  }
  int start=commandGroupPage*GroupsPerBranch;
  if(choice<Math.Min(GroupsPerBranch,commandGroups.Count-start)){
   var destination=commandGroups[start+choice];CloseShortcutCommands(false);
   Transfer(new MoveRef(slot),new MoveRef(destination),true);
  }else if(commandGroups.Count>GroupsPerBranch){
   commandGroupPage=(commandGroupPage+1)%((commandGroups.Count+GroupsPerBranch-1)/GroupsPerBranch);
   OpenCommandSubpage(p);
  }
 }
 void TestShortcutTrees(string file){
  SetOpen(true);
  var list=Links(0);var fixture=new Branch("Demo nested","notepad.exe");list.Add(fixture);
  try{
   var right=new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,System.Windows.Input.MouseButton.Right){RoutedEvent=UIElement.MouseRightButtonUpEvent};
   items[0].RaiseEvent(right);
   Check(right.Handled,"right-click handler routes to the radial shortcut commands");
   Check(CommandsOpen&&cascade.Count==1&&cascade[0].Page==SettingPage.CommandRoot&&items[0].ContextMenu==null&&activeWing<0,"right gesture draws the command branch instead of a native menu");
   AssertBranchBearing(cascade[0],centers[0],LayoutCenter);
   ClickCascade(SettingPage.CommandRoot,4);
   Check(cascade.Count==2&&cascade[1].Page==SettingPage.CommandReplace&&cascade[1].Nodes.Length==4,"replacement commands are a second radial tier");
   AssertBranchBearing(cascade[1],cascade[0].Nodes[4].Center,cascade[0].Hub);
   ClickCascade(SettingPage.CommandReplace,3);
   Check(CommandsOpen&&cascade.Count==1,"back leaves the shortcut command tree visible");
   SaveSettingsPreview(file,"-ShortcutCommands");
   items[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(!CommandsOpen&&activeWing==0&&wingCenters.Count==list.Count,"left-click opens the nested shortcuts, not the parent program");
   items[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(activeWing<0,"another left click collapses the nested tree");
  }finally{list.Remove(fixture);Collapse();}
 }
}}
