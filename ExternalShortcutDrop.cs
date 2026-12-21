using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

namespace FrostLineLens {
sealed partial class LensWindow {
 string[] IncomingShortcuts(DragEventArgs e,MoveRef target){
  var list=DropChildren(target);
  if(draggingItem!=null||settingMode||exiting||!open||list==null||
     (e.AllowedEffects&DragDropEffects.Copy)==0||list.Count>=WingLimit)
   return new string[0];
  try{
   if(!e.Data.GetDataPresent(DataFormats.FileDrop,false))return new string[0];
   var paths=e.Data.GetData(DataFormats.FileDrop,false) as string[];
   if(paths==null)return new string[0];
   var incoming=new List<string>();
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase){DropParentTarget(target)};
   foreach(var child in list)seen.Add(child.Target);
   foreach(var path in paths){
    if(incoming.Count>=64)break;
    if(!String.IsNullOrWhiteSpace(path)&&Path.IsPathRooted(path)&&seen.Add(path))incoming.Add(path);
   }
   return incoming.ToArray();
  }catch(ExternalException){return new string[0];}
  catch(ArgumentException){return new string[0];}
 }
 int AddDroppedShortcuts(string[] paths,MoveRef target){
  if(paths.Length==0)return 0;
  var links=DropChildren(target);if(links==null)return 0;
  var added=new List<Branch>();
  var known=new HashSet<string>(StringComparer.OrdinalIgnoreCase){DropParentTarget(target)};
  foreach(var child in links)known.Add(child.Target);
  foreach(var path in paths){
   if(links.Count+added.Count>=WingLimit)break;
   if(!File.Exists(path)&&!Directory.Exists(path))continue;
   string saved;
   if(!TryKeepShortcutTarget(path,out saved)||!known.Add(saved))continue;
   added.Add(new Branch(LabelFor(path),saved));
  }
  if(added.Count==0)return 0;
  RememberShortcutEdit();
  links.AddRange(added);
  SaveSettings();
  outsideSince=-1;
  if(target.Child<0)RefreshWingOffset(target.Root%8,WingOffsetForChild(target.Root,links.Count-1));
  else ShowThirdWing(target.Root%8,Links(target.Root)[target.Child],links.Count-1);
  Schedule();
  return added.Count;
 }
 static DragEventArgs DropFixture(Button button,RoutedEvent kind,IDataObject data,DragDropEffects effects){
  var e=(DragEventArgs)Activator.CreateInstance(typeof(DragEventArgs),BindingFlags.Instance|BindingFlags.NonPublic,
   null,new object[]{data,DragDropKeyStates.None,effects,button,new Point()},null);
  e.RoutedEvent=kind;button.RaiseEvent(e);return e;
 }
 void TestExternalDrop(){
  SwitchSettings(false);
  SetOpen(true);
  var button=items[0];
  var children=Links(0);
  var original=children.ToArray();
  var path=Environment.GetEnvironmentVariable("DUGA_DROP_TEST_LINK")??Path.Combine(Environment.SystemDirectory,"cmd.exe");
  var data=new DataObject(DataFormats.FileDrop,new[]{path});
  var text=new DataObject(DataFormats.UnicodeText,path);
  try{
   children.Clear();
   var enter=DropFixture(button,DragDrop.PreviewDragOverEvent,data,DragDropEffects.Copy|DragDropEffects.Move);
   Check(enter.Handled&&enter.Effects==DragDropEffects.Copy&&children.Count==0&&wingDropPreview.Count==2,"drag hover requests copy and never adds early");
   Check(DropFixture(button,DragDrop.PreviewDropEvent,text,DragDropEffects.Copy).Effects==DragDropEffects.None,"non-file payload rejected");
   Check(DropFixture(button,DragDrop.PreviewDropEvent,data,DragDropEffects.Move).Effects==DragDropEffects.None,"move-only sources cannot delete originals");
   var drop=DropFixture(button,DragDrop.PreviewDropEvent,data,DragDropEffects.Copy|DragDropEffects.Move);
   Check(drop.Handled&&drop.Effects==DragDropEffects.Copy&&File.Exists(path)&&children.Count==1&&children[0].Name==LabelFor(path)&&activeWing==0&&wingDropPreview.Count==0,"external drop adds into the hovered root");
   string archived=children[0].Target;
   Check(ReadLinks(WriteSlot(0))[0].Target==archived,"external child persists in the same format as manual children");
   if(Path.GetExtension(path).Equals(".lnk",StringComparison.OrdinalIgnoreCase)){
    Check(archived!=path&&File.Exists(archived),"uses an independent copy of the actual Windows shortcut");
    var before=File.ReadAllBytes(path);
    var moved=path+".moved";
    File.Move(path,moved);
    try{Check(!File.Exists(path)&&System.Linq.Enumerable.SequenceEqual(before,File.ReadAllBytes(archived)),"moving the original keeps link arguments and metadata in the independent copy");}
    finally{File.Move(moved,path);}
   }
   Check(DropFixture(button,DragDrop.PreviewDropEvent,data,DragDropEffects.Copy).Effects==DragDropEffects.None&&children.Count==1,"same source is not added twice");
   var folder=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
   var program=Path.Combine(Environment.SystemDirectory,"notepad.exe");
   var batch=new DataObject(DataFormats.FileDrop,new[]{folder,program,path});
   Check(DropFixture(button,DragDrop.PreviewDragOverEvent,batch,DragDropEffects.Copy).Effects==DragDropEffects.Copy&&wingPreviewCount>=2,"drag preview grows for a batch");
   Check(DropFixture(button,DragDrop.PreviewDropEvent,batch,DragDropEffects.Copy).Effects==DragDropEffects.Copy&&children.Count==3&&children[1].Target==folder&&children[2].Target==program,"batch keeps order and excludes duplicate source");
   while(children.Count<WingLimit-1)children.Add(new Branch("fixture","notepad.exe"));
   var limited=new DataObject(DataFormats.FileDrop,new[]{Path.Combine(Environment.SystemDirectory,"calc.exe"),Path.Combine(Environment.SystemDirectory,"whoami.exe")});
   Check(DropFixture(button,DragDrop.PreviewDropEvent,limited,DragDropEffects.Copy).Effects==DragDropEffects.Copy&&children.Count==WingLimit,"batch stops at arc capacity");
   Check(DropFixture(button,DragDrop.PreviewDropEvent,batch,DragDropEffects.Copy).Effects==DragDropEffects.None&&children.Count==WingLimit,"full arc never overflows");
   SwitchSettings(true);
   Check(DropFixture(button,DragDrop.PreviewDropEvent,data,DragDropEffects.Copy).Effects==DragDropEffects.None,"cannot add by dropping on a settings item");
  }finally{children.Clear();children.AddRange(original);SwitchSettings(false);Collapse();}
 }
}}
