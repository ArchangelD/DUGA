using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
namespace FrostLineLens {
sealed partial class LensWindow {
 sealed class RootIconChoice{internal string Value;}
 readonly ConditionalWeakTable<List<Branch>,RootIconChoice> rootIcons=new ConditionalWeakTable<List<Branch>,RootIconChoice>();
 internal static bool ValidCustomIcon(string value){
  if(value==null)return true;
  if(VirtualIconIndex(value)>=0)return true;
  string name,a,b;int style;return PhosphorChoice.TryRead(value,out name,out style,out a,out b);
 }
 static string ReadCustomIcon(XElement e){var s=(string)e.Attribute("icon");return ValidCustomIcon(s)?s:null;}
 string RootIcon(List<Branch> children){RootIconChoice c;return rootIcons.TryGetValue(children,out c)?c.Value:null;}
 string RootIcon(int slot){return RootIcon(Links(slot));}
 void SetRootIcon(List<Branch> children,string choice){rootIcons.Remove(children);if(choice!=null&&ValidCustomIcon(choice))rootIcons.Add(children,new RootIconChoice{Value=choice});}
 void SetRootIcon(int slot,string choice){SetRootIcon(Links(slot),choice);}
 string CustomForTarget(string target){
  for(int i=0;i<targets.Count;i++){
   if(FavoriteComparer.Equals(targets[i],target))return RootIcon(i);
   if(i>=branches.Count)continue;
   foreach(var branch in branches[i]){
    if(FavoriteComparer.Equals(branch.Target,target))return branch.Icon;
    foreach(var leaf in branch.Children)if(FavoriteComparer.Equals(leaf.Target,target))return leaf.Icon;
   }
  }
  return null;
 }
 IconArtState ButtonIconState(Button button){
  var grid=button.Content as Grid;if(grid==null||grid.Children.Count!=3)return null;
  var image=grid.Children[2] as Image;return image==null?null:image.Tag as IconArtState;
 }
 Branch ButtonBranch(Button button){var state=ButtonIconState(button);return state==null?null:state.BranchLink;}
 bool ApplyShortcutIcon(int root,Branch child,string choice,string name){
  if(root<0||root>=labels.Count||!ValidCustomIcon(choice))return false;
  bool isVirtual=child==null&&IsVirtualTarget(targets[root]);
  string oldName=child==null?labels[root]:child.Name;
  name=(name??"").Trim();if(name.Length==0&&!isVirtual)name=oldName;
  if(isVirtual?!ValidVirtualName(name):(name.Length>255||name.Any(char.IsControl)||name.Length==0))return false;
  if((child==null?RootIcon(root):child.Icon)==choice&&name==oldName)return true;
  RememberShortcutEdit();
  if(child==null){SetRootIcon(root,choice);labels[root]=name;}
  else{child.Icon=choice;child.Name=name;}
  // Repaint visible controls without rebuilding any open arc or changing geometry.
  foreach(var button in canvas.Children.OfType<Button>()){
   int i=Array.IndexOf(items,button);
   if(i>=0){if(!settingMode){UpdateIcon(i);System.Windows.Automation.AutomationProperties.SetName(button,RootDisplayName(page*8+i));}continue;}
   var link=ButtonBranch(button);if(link!=null){SetArt(button,link.Target,link.Icon,link);button.ToolTip=link.Name;System.Windows.Automation.AutomationProperties.SetName(button,link.Name);}
  }
  RefreshFavorites();SaveSettings();QueueMask();return true;
 }
 void TestCustomShortcutIcons(string file){
  var old=StateDoc();var keep=iconLook;
  try{
   Collapse();SwitchSettings(false);labels.Clear();targets.Clear();branches.Clear();favoriteTargets.Clear();page=0;
   labels.AddRange(new[]{"Alpha","Duplicate","Gamma"});targets.AddRange(new[]{"notepad.exe","notepad.exe","explorer.exe"});
   var child=new Branch("Nested","explorer.exe");var leaf=new Branch("Third","notepad.exe");child.Children.Add(leaf);Links(0).Add(child);
   string c=PhosphorChoice.Encode("folder",2,"#8FC7F7","#B39AEA"),d=PhosphorChoice.Encode("star",4,"#FF8040","#20A060");
   Check(c!=null&&d!=null,"canonical Phosphor choices");
   Check(ApplyShortcutIcon(0,null,c,"Alpha")&&ApplyShortcutIcon(0,child,d,child.Name)&&ApplyShortcutIcon(0,leaf,c,leaf.Name),"change root, second and third independently");
   Check(RootIcon(1)==null&&targets[0]==targets[1],"duplicate targets have separate artwork");
   for(int look=0;look<3;look++){
    iconLook=(IconLook)look;RefreshPage();var state=ButtonIconState(items[0]);var image=(Image)((Grid)items[0].Content).Children[2];
    Check(state.Custom==c&&image.Source!=null,"explicit art in all global modes");
   }
   var stamped=BackupCodec.Stamp(StateDoc());var linked=ReadLinks(stamped.Element("slot"));
   Check(ReadCustomIcon(stamped.Element("slot"))==c&&linked[0].Icon==d&&linked[0].Children[0].Icon==c,"backup retains icon at all depths");
   var bad=new XElement(stamped);bad.Element("slot").SetAttributeValue("icon","ph:folder:99:ABCDEF:FFFFFF");
   bool rejected=false;try{BackupCodec.Stamp(bad);}catch(System.IO.InvalidDataException){rejected=true;}Check(rejected,"invalid icon backup rejected");
   Check(Transfer(new MoveRef(0),new MoveRef(1),false)&&RootIcon(1)==c&&RootIcon(0)==null,"root swap preserves distinct icon");
   Check(UndoShortcutEdit()&&RootIcon(0)==c&&RootIcon(1)==null&&Links(0)[0].Children[0].Icon==c,"undo preserves icon tree");
   var selected=Links(0)[0];Check(ApplyShortcutIcon(0,selected,null,selected.Name)&&selected.Icon==null,"restore original");
   Check(UndoShortcutEdit()&&Links(0)[0].Icon==d,"undo restores customized child");
   System.IO.File.WriteAllText(file+"-custom-icons.txt","PASS root/second/third, duplicate targets, native artwork in all looks, backup validation, reorder, undo, remove override.");
  }finally{
   Collapse();labels.Clear();targets.Clear();branches.Clear();
   foreach(var slot in old.Elements("slot")){
    labels.Add((string)slot.Attribute("name"));targets.Add((string)slot.Attribute("path"));
    var children=ReadLinks(slot);branches.Add(children);SetRootIcon(children,ReadCustomIcon(slot));
   }
   LoadFavoriteTargets(old);iconLook=keep;page=0;ClearShortcutUndo();RefreshPage();
  }
 }
 void EditShortcutIcon(int root,Branch child=null,Window owner=null){
  if(testMode||root<0||root>=labels.Count)return;
  string target=child==null?targets[root]:child.Target;
  string name=child==null?labels[root]:child.Name;
  string selected=child==null?RootIcon(root):child.Icon;
  bool shell=!IsVirtualTarget(target);
  if(!shell&&selected==null)selected=target;
  bool wasMenu=menuOpen;menuOpen=true;closeTimer.Stop();hint.Visibility=Visibility.Collapsed;
  try{
   TextBox input;Func<string> choice;
   var dialog=BuildIconPicker(selected,name,false,shell,out input,out choice,shell?ShortcutIcon.Load(target,128):null);
   dialog.Owner=owner??this;
   if(dialog.ShowDialog()==true)ApplyShortcutIcon(root,child,choice(),input.Text);
  }finally{menuOpen=wasMenu;outsideSince=-1;Schedule();QueueMask();}
 }
}
}
