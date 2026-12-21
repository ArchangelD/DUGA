using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Xml.Linq;

namespace FrostLineLens {
sealed partial class LensWindow {
 void TestThirdBranchData(){
  var source=Links(0);
  var parent=source[0];
  var first=new Branch("Model alpha","explorer.exe");
  var second=new Branch("Model beta","ms-settings:display");
  var leaf=new Branch("Model leaf","https://example.test/third-ring");
  source.Add(first);source.Add(second);source.Add(leaf);
  try{
   Check(Transfer(new MoveRef(0,3),new MoveRef(0,0),true)&&source.Count==3&&parent.Children[0]==leaf,"Ctrl moves a leaf into a third ring");
   Check(!CanTransfer(new MoveRef(0,0),new MoveRef(0,1),true)&&!CanTransfer(new MoveRef(0,0),new MoveRef(0,0,0),false),"reject excess-depth and parent↔descendant moves");
   Check(Transfer(new MoveRef(0,1),new MoveRef(0,2),true)&&second.Children[0]==first,"second third-ring destination setup");
   Check(Transfer(new MoveRef(0,0,0),new MoveRef(0,1,0),false)&&second.Children[0]==leaf&&parent.Children[0]==first,"third-ring cross-group reorder safely swaps leaves");
   string name;
   Check(FavoriteLabel(leaf.Target,out name)&&name==leaf.Name&&FindShortcutResults("Model leaf").Single().Grandchild==0,"favorites and search resolve third-ring leaves");
   favoriteTargets.Add(leaf.Target);
   var xml=StateDoc();
   var round=ReadLinks(WriteSlot(0),target=>target);
   Check(round[1].Children[0].Name==leaf.Name&&round[1].Children[0].Target==leaf.Target,"third ring profile round-trip preserves link and hierarchy");
   var stamp=BackupCodec.Stamp(xml);
   Check(stamp.Element("favorites").Element("favorite")!=null,"favorites can point at third-ring leaves in validated backups");
   var broken=new XElement(xml);
   broken.Element("slot").Element("child").Element("child").Add(new XElement("child",new XAttribute("name","too deep"),new XAttribute("path","notepad.exe")));
   bool rejected=false;try{BackupCodec.Stamp(broken);}catch(InvalidDataException){rejected=true;}
   Check(rejected,"backup refuses fourth ring markup");
   var rootSlot=0;var originalParent=parent;
   Check(Transfer(new MoveRef(0,0),new MoveRef(1),true)&&Links(1)[0].Target==first.Target,"promoting a parent preserves its descendants as second-ring entries");
   Check(UndoShortcutEdit()&&Links(rootSlot)[0]!=originalParent&&Links(rootSlot)[0].Children[0].Target==first.Target,"undo deep-copies and restores third-ring sibling structure");
   var block=OrganizerRows().Where(x=>x.Root==0&&x.Child==1).ToArray();
   Check(block.Length==2&&BatchMoveOrganizer(block,-1).StartsWith(L10n.T("Выбери","Select"),StringComparison.Ordinal),"bulk manager rejects ambiguous parent and child double selection");
  }finally{
   favoriteTargets.RemoveAll(x=>x==leaf.Target);
   var restored=Links(0);
   if(restored.Count>0){restored.RemoveRange(1,restored.Count-1);restored[0].Children.Clear();}
   ClearShortcutUndo();RefreshPage();SaveSettings();
  }
 }
}}
