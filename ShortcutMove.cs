using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace FrostLineLens {
sealed partial class LensWindow {
 sealed class MoveRef {
  public readonly int Root,Child,Grandchild;
  public MoveRef(int root,int child=-1,int grandchild=-1){Root=root;Child=child;Grandchild=grandchild;}
 }
 const string DragType="FrostLine.LocalShortcutMove";
 MoveRef draggingItem;
 string dragKey;
 bool IsValidMove(MoveRef t){
  if(t==null||t.Root<0||t.Root>=labels.Count||t.Child< -1||t.Grandchild< -1)return false;
  if(t.Child<0)return t.Grandchild<0;
  var family=Links(t.Root);
  return t.Child<family.Count&&(t.Grandchild<0||t.Grandchild<family[t.Child].Children.Count);
 }
 List<Branch> MoveList(MoveRef t){return t.Grandchild<0?Links(t.Root):Links(t.Root)[t.Child].Children;}
 int MoveIndex(MoveRef t){return t.Grandchild<0?t.Child:t.Grandchild;}
 Branch BranchAt(MoveRef t){return MoveList(t)[MoveIndex(t)];}
 static bool SameChild(MoveRef a,MoveRef b){return a.Root==b.Root&&a.Child==b.Child;}
 bool NestUnderBranch(MoveRef a,MoveRef b,bool control){return control&&a.Child>=0&&b.Child>=0&&b.Grandchild<0;}
 bool CanTransfer(MoveRef a,MoveRef b,bool control){
  if(!IsValidMove(a)||!IsValidMove(b)||(SameChild(a,b)&&a.Grandchild==b.Grandchild))return false;
  if(a.Child<0&&b.Child<0){
   if(!control)return true;
   return labels.Count>1&&!IsVirtualTarget(targets[a.Root])&&Links(a.Root).Count==0&&Links(b.Root).Count<WingLimit;
  }
  if(a.Child<0)return false;
  if(b.Child<0)return control?labels.Count<64:(a.Grandchild>=0||a.Root!=b.Root)&&Links(b.Root).Count<WingLimit;
  if(SameChild(a,b)&&(a.Grandchild<0||b.Grandchild<0))return false;
  var incoming=BranchAt(a);var outgoing=BranchAt(b);
  if(NestUnderBranch(a,b,control))return incoming.Children.Count==0&&outgoing.Children.Count<WingLimit;
  if(b.Grandchild>=0&&incoming.Children.Count>0)return false;
  if(a.Grandchild>=0&&outgoing.Children.Count>0)return false;
  return true;
 }
 static void Swap<T>(List<T> list,int a,int b){T x=list[a];list[a]=list[b];list[b]=x;}
 bool Transfer(MoveRef a,MoveRef b,bool control){
  if(settingMode||!CanTransfer(a,b,control))return false;RememberShortcutEdit();
  Links(labels.Count-1);
  if(a.Child<0){
   if(control){
    Links(b.Root).Add(new Branch(labels[a.Root],targets[a.Root]){Icon=RootIcon(a.Root)});
    labels.RemoveAt(a.Root);targets.RemoveAt(a.Root);branches.RemoveAt(a.Root);
   }else{Swap(labels,a.Root,b.Root);Swap(targets,a.Root,b.Root);Swap(branches,a.Root,b.Root);}
  }else{
   var source=MoveList(a);var ai=MoveIndex(a);var current=source[ai];
   if(NestUnderBranch(a,b,control)){
    var destination=BranchAt(b).Children;
    source.RemoveAt(ai);destination.Add(current);
   }else if(b.Child>=0){
    var dest=MoveList(b);int bi=MoveIndex(b);source[ai]=dest[bi];dest[bi]=current;
   }else{
    source.RemoveAt(ai);
    if(control){labels.Insert(b.Root,current.Name);targets.Insert(b.Root,current.Target);branches.Insert(b.Root,current.Children);SetRootIcon(current.Children,current.Icon);}
    else Links(b.Root).Add(current);
   }
  }
  page=Math.Min(page,Pages-1);RefreshPage();SaveSettings();return true;
 }
 void MoveToFront(int idx){
  if(settingMode||idx<=0||idx>=labels.Count)return;RememberShortcutEdit();
  Links(labels.Count-1);
  var name=labels[idx];var path=targets[idx];var children=Links(idx);
  labels.RemoveAt(idx);targets.RemoveAt(idx);branches.RemoveAt(idx);
  labels.Insert(0,name);targets.Insert(0,path);branches.Insert(0,children);
  page=0;RefreshPage();SaveSettings();
 }
 void HookShortcutDrag(Button b,Func<MoveRef> getItem){
  Point? start=null;
  var hoverBrush=BrushFrom("#D2DAED");
  Brush edgeBefore=null;
  var body=(System.Windows.Shapes.Ellipse)((Grid)b.Content).Children[0];
  Action<bool> highlight=active=>{
   if(active){if(edgeBefore==null)edgeBefore=body.Stroke;body.Stroke=hoverBrush;}
   else if(edgeBefore!=null){body.Stroke=edgeBefore;edgeBefore=null;}
   RefreshIconPlate((Grid)b.Content);
  };
  b.AllowDrop=true;
  b.GiveFeedback+=(s,e)=>{if(draggingItem!=null)UpdateShortcutGhostFromCursor();};
  b.PreviewMouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(b);};
  b.PreviewMouseLeftButtonUp+=(s,e)=>{start=null;};
  b.PreviewMouseMove+=(s,e)=>{
   if(settingMode||draggingItem!=null||!start.HasValue||e.LeftButton!=MouseButtonState.Pressed)return;
   Point now=e.GetPosition(b);
   if(Math.Abs(now.X-start.Value.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(now.Y-start.Value.Y)<SystemParameters.MinimumVerticalDragDistance)return;
   var item=getItem();if(!IsValidMove(item))return;
   e.Handled=true;start=null;b.ReleaseMouseCapture();
   draggingItem=item;dragKey=Guid.NewGuid().ToString("N");stopPointerForDrag();BeginShortcutGhost(b);
   try{DragDrop.DoDragDrop(b,new DataObject(DragType,dragKey),DragDropEffects.Move);}
   finally{
    draggingItem=null;dragKey=null;RemoveShortcutGhost();highlight(false);outsideSince=-1;
    var settle=pendingShortcutSettle;pendingShortcutSettle=null;if(settle!=null)settle();Schedule();
   }
  };
  DragEventHandler can=(s,e)=>{
   bool ctrl=(e.KeyStates&DragDropKeyStates.ControlKey)!=0;
   bool ours=draggingItem!=null&&e.Data.GetDataPresent(DragType,false)&&Equals(e.Data.GetData(DragType,false),dragKey);
   bool valid=ours&&!settingMode&&CanTransfer(draggingItem,getItem(),ctrl);
   var incoming=ours?new string[0]:IncomingShortcuts(e,getItem());
   e.Effects=valid?DragDropEffects.Move:incoming.Length>0?DragDropEffects.Copy:DragDropEffects.None;
   highlight(e.Effects!=DragDropEffects.None);SetShortcutDragTarget(b,e.Effects!=DragDropEffects.None);if(!ours)PreviewWingDrop(incoming.Length==0?null:getItem(),incoming.Length);e.Handled=true;
  };
  b.PreviewDragEnter+=can;b.PreviewDragOver+=can;
  b.PreviewDragLeave+=(s,e)=>{highlight(false);SetShortcutDragTarget(b,false);ClearWingDropPreview();};
  b.PreviewDrop+=(s,e)=>{ClearWingDropPreview();
   bool ctrl=(e.KeyStates&DragDropKeyStates.ControlKey)!=0;
   if(draggingItem==null||!e.Data.GetDataPresent(DragType,false)||!Equals(e.Data.GetData(DragType,false),dragKey)){
    var target=getItem();
    e.Effects=AddDroppedShortcuts(IncomingShortcuts(e,target),target)>0?DragDropEffects.Copy:DragDropEffects.None;
    if(e.Effects==DragDropEffects.Copy)PulseDroppedTarget(target);
   }else {
    var from=draggingItem;var to=getItem();
    var settle=PrepareShortcutSettle(from,to,ctrl);
    if(Transfer(from,to,ctrl)){e.Effects=DragDropEffects.Move;pendingShortcutSettle=settle;}
    else e.Effects=DragDropEffects.None;
   }
   highlight(false);SetShortcutDragTarget(b,false);e.Handled=true;
  };
 }
 void stopPointerForDrag(){CloseShortcutCommands(false);closeTimer.Stop();hint.Visibility=Visibility.Collapsed;QueueMask();}
 void PopulateGroupMoves(MenuItem menu,MoveRef item){
  menu.Items.Clear();
  for(int j=0;j<labels.Count;j++){
   var dst=new MoveRef(j);bool attachMain=item.Child<0;
   if(!CanTransfer(item,dst,attachMain))continue;
   var entry=new MenuItem{Header=(j+1)+". "+RootDisplayName(j)};entry.Click+=(s,e)=>Transfer(item,dst,attachMain);
   if(labels.Count<=8)menu.Items.Add(entry);
   else{
    string pageName=L10n.T("Страница ","Page ")+(j/8+1);MenuItem folder=null;
    foreach(MenuItem group in menu.Items)if((string)group.Header==pageName){folder=group;break;}
    if(folder==null){folder=new MenuItem{Header=pageName};menu.Items.Add(folder);}
    folder.Items.Add(entry);
   }
  }
  menu.IsEnabled=menu.Items.Count>0;
 }
 void TestTransfer(){
  labels.Clear();targets.Clear();branches.Clear();page=0;settingMode=false;
  foreach(string nm in new[]{"A","B","C"}){labels.Add(nm);targets.Add("notepad.exe");}
  Links(0).Add(new Branch("Kid","notepad.exe"));
  Check(Transfer(new MoveRef(0),new MoveRef(1),false)&&labels[1]=="A"&&Links(1)[0].Name=="Kid","drag reorders parent and its children together");
  Check(Transfer(new MoveRef(1,0),new MoveRef(2),false)&&Links(2)[0].Name=="Kid"&&Links(1).Count==0,"drag nested between parents");
  Check(Transfer(new MoveRef(2,0),new MoveRef(1),true)&&labels[1]=="Kid"&&Links(3).Count==0,"promote a child to main list");
  Check(Transfer(new MoveRef(1),new MoveRef(3),true)&&labels.Count==3&&Links(2)[0].Name=="Kid","nest a main shortcut without deleting it");
  Check(!Transfer(new MoveRef(2),new MoveRef(0),true),"do not flatten main shortcut with children");
  MoveToFront(2);Check(labels[0]=="C"&&Links(0)[0].Name=="Kid","move first keeps its children");
  TestThirdBranchData();
 }
}}
