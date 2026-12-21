using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace FrostLineLens {
static class MissingShortcut {
 // Inspect only explicit local paths. Never evaluate URLs, UNC, mapped shares or reparse points.
 enum PathState { Unknown, Present, Missing }
 static PathState LocalPath(string raw,out string full){
  full=null;
  var p=Environment.ExpandEnvironmentVariables((raw??"").Trim().Trim('"'));
  if(p.Length<3||!((p[0]>='A'&&p[0]<='Z')||(p[0]>='a'&&p[0]<='z'))||p[1]!=':'||
   (p[2]!='\\'&&p[2]!='/')||p.IndexOf(':',2)>=0||p.IndexOfAny(new[]{'*','?','<','>','|'})>=0)return PathState.Unknown;
  try{
   full=Path.GetFullPath(p);
   var root=Path.GetPathRoot(full);
   var kind=new DriveInfo(root).DriveType;
   if(kind==DriveType.NoRootDirectory)return PathState.Missing;
   if(kind!=DriveType.Fixed&&kind!=DriveType.Ram)return PathState.Unknown;
   // Check root-to-leaf. Leaf-first can traverse a junction before discovering it.
   var current=root;
   foreach(string part in full.Substring(root.Length).Split(new[]{'\\'},StringSplitOptions.RemoveEmptyEntries)){
    current=Path.Combine(current,part);
    if((File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)return PathState.Unknown;
   }
   return PathState.Present;
  }catch(FileNotFoundException){return PathState.Missing;}
   catch(DirectoryNotFoundException){return PathState.Missing;}
   catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
   catch(NotSupportedException){}catch(System.Security.SecurityException){}
  return PathState.Unknown;
 }
 public static string Find(string target){
  if(LensWindow.IsVirtualTarget(target))return null;
  string full;
  var result=LocalPath(target,out full);
  if(result==PathState.Missing)return full;
  if(result!=PathState.Present||!full.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))return null;
  try{
   string local;
   using(var file=File.Open(full,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){
    if(file.Length<76||file.Length>2*1024*1024)return null;
    using(var reader=new BinaryReader(file))local=LinkPath(reader.ReadBytes((int)file.Length));
   }
   // Only the stored local target, never evaluate a network alternative or follow another shortcut.
   return LocalPath(local,out full)==PathState.Missing?full:null;
  }catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
  return null;
 }
 static int I32(byte[] data,int at){
  return at>=0&&at<=data.Length-4?BitConverter.ToInt32(data,at):-1;
 }
 static string Terminated(byte[] data,int start,int end,bool unicode){
  int step=unicode?2:1;
  for(int j=start;j<=end-step;j+=step){
   if(data[j]==0&&(!unicode||data[j+1]==0))
    return (unicode?Encoding.Unicode:Encoding.Default).GetString(data,start,j-start);
  }
  return null;
 }
 internal static string LinkPath(byte[] bytes){
  // MS-SHLLINK §2.1, §2.2, §2.3. Never interpret non-local LinkInfo.
  if(bytes==null||bytes.Length<76||I32(bytes,0)!=76)return null;
  var id=new byte[16];Array.Copy(bytes,4,id,0,16);
  if(new Guid(id)!=new Guid("00021401-0000-0000-c000-000000000046"))return null;
  int flags=I32(bytes,20);
  if((flags&2)==0||(flags&0x100)!=0)return null; // No LinkInfo, or ForceNoLinkInfo.
  int offset=76;
  if((flags&1)!=0){if(bytes.Length<78)return null;offset+=2+BitConverter.ToUInt16(bytes,76);}
  int size=I32(bytes,offset),head=I32(bytes,offset+4),info=I32(bytes,offset+8);
  if(size<28||size>bytes.Length-offset||head<28||head>size||(info&1)==0)return null;
  int path=I32(bytes,offset+16),suffix=I32(bytes,offset+24);
  bool wide=head>=36&&I32(bytes,offset+28)>0&&I32(bytes,offset+32)>0;
  if(wide){path=I32(bytes,offset+28);suffix=I32(bytes,offset+32);}
  if(path<head||path>=size||suffix<head||suffix>=size)return null;
  string root=Terminated(bytes,offset+path,offset+size,wide),tail=Terminated(bytes,offset+suffix,offset+size,wide);
  if(string.IsNullOrEmpty(root)||tail==null)return null;
  if(tail.Length==0)return root;
  if(tail[0]=='\\'||tail[0]=='/'||tail.IndexOf(':')>=0||tail.IndexOf("..",StringComparison.Ordinal)>=0)return null;
  return root.EndsWith("\\"+tail,StringComparison.OrdinalIgnoreCase)?root:root.TrimEnd('\\')+"\\"+tail;
 }
}
sealed partial class LensWindow {
 sealed class MissingRow {
  public string Name{get;set;}
  public string Place{get;set;}
  public string Path{get;set;}
  public string Target;
  public MoveRef Position;
 }
 static string MissingTabName{get{return L10n.T("Битые ярлыки","Broken shortcuts");}}
 List<MissingRow> FindBrokenShortcuts(){
  var broken=new List<MissingRow>();
  var known=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(var row in OrganizerRows()){
   var position=new MoveRef(row.Root,row.Child,row.Grandchild);
   string target=row.Child<0?targets[row.Root]:BranchAt(position).Target;
   string missing;
   if(!known.TryGetValue(target,out missing)){missing=MissingShortcut.Find(target);known[target]=missing;}
   if(missing!=null)broken.Add(new MissingRow{Name=row.Name,Place=row.Place,Path=missing,Position=position,Target=target});
  }
  return broken;
 }
 bool RepairShortcut(MissingRow missing,string raw){
  if(missing==null||string.IsNullOrWhiteSpace(raw)||!IsValidMove(missing.Position)||MissingShortcut.Find(raw)!=null)return false;
  int root=missing.Position.Root,index=missing.Position.Child;
  var child=index<0?null:BranchAt(missing.Position);
  string current=child==null?targets[root]:child.Target;
  if(!string.Equals(current,missing.Target,StringComparison.OrdinalIgnoreCase)||string.Equals(current,raw,StringComparison.OrdinalIgnoreCase))return false;
  string saved;
  if(!TryKeepShortcutTarget(raw,out saved)){ReportShortcutCopyFailure();return false;}
  if(string.Equals(current,saved,StringComparison.OrdinalIgnoreCase)||MissingShortcut.Find(saved)!=null)return false;
  RememberShortcutEdit();
  if(child==null)targets[root]=saved;
  else child.Target=saved;
  RetargetFavorite(current,saved);
  FinishOrganizerEdit();
  return true;
 }
 TabItem BuildBrokenShortcutTab(Action refreshManage){
  var shell=new DockPanel{Margin=new Thickness(9)};
  var note=OrganizerNote(L10n.T("Здесь показаны ярлыки с отсутствующим локальным путём. Выбери новый файл или папку, чтобы сохранить название и место ярлыка.","Shortcuts with a missing local path appear here. Choose a new file or folder to keep the shortcut's name and position."));
  DockAt(shell,note,Dock.Top);
  var status=OrganizerNote("");DockAt(shell,status,Dock.Bottom);
  var list=OrganizerGrid();
  list.IsReadOnly=true;list.SelectionMode=DataGridSelectionMode.Single;
  list.Columns.Add(OrganizerTextColumn(L10n.T("Ярлык","Shortcut"),"Name",155));
  list.Columns.Add(OrganizerTextColumn(L10n.T("Где находится","Location"),"Place",125));
  list.Columns.Add(new DataGridTextColumn{Header=L10n.T("Отсутствующий путь","Missing path"),Binding=new System.Windows.Data.Binding("Path"),Width=new DataGridLength(1,DataGridLengthUnitType.Star),MinWidth=160});
  System.Windows.Automation.AutomationProperties.SetName(list,MissingTabName);
  Action scan=()=>{
   var rows=FindBrokenShortcuts();list.ItemsSource=rows;
   status.Text=rows.Count==0?L10n.T("Битых локальных ярлыков не найдено.","No missing local shortcut targets found."):L10n.T("Найдено: ","Found: ")+rows.Count;
  };
  Action<bool> replace=folder=>{
   var row=list.SelectedItem as MissingRow;
   if(row==null)return;
   string selected=null;
   if(folder){
    using(var dlg=new System.Windows.Forms.FolderBrowserDialog{Description=L10n.T("Выбери новую папку","Choose the replacement folder"),ShowNewFolderButton=false})
     if(dlg.ShowDialog()==System.Windows.Forms.DialogResult.OK)selected=dlg.SelectedPath;
   }else{
    var pick=ChooseFile();if(pick.ShowDialog(Window.GetWindow(shell))==true)selected=pick.FileName;
   }
   if(selected==null)return;
   if(!RepairShortcut(row,selected)){
    status.Text=L10n.T("Ярлык не изменён. Проверь новый путь.","The shortcut was not changed. Check the replacement path.");return;
   }
   refreshManage();scan();
   status.Text=L10n.T("Путь обновлён. ","Target updated. ")+status.Text;
  };
  var actions=new WrapPanel();
  actions.Children.Add(OrganizerButton(L10n.T("Проверить снова","Scan again"),scan));
  var file=OrganizerButton(L10n.T("Выбрать файл…","Choose file…"),()=>replace(false));
  var dir=OrganizerButton(L10n.T("Выбрать папку…","Choose folder…"),()=>replace(true));
  file.IsEnabled=dir.IsEnabled=false;
  list.SelectionChanged+=(s,e)=>file.IsEnabled=dir.IsEnabled=list.SelectedItem!=null;
  actions.Children.Add(file);actions.Children.Add(dir);
  DockAt(shell,actions,Dock.Top);shell.Children.Add(list);
  var tab=new TabItem{Header=MissingTabName,Content=shell};
  tab.AddHandler(System.Windows.Controls.Primitives.Selector.SelectedEvent,new RoutedEventHandler((s,e)=>{if(e.Source==tab)scan();}));
  return tab;
 }
 void TestBrokenShortcutRepair(string file){
  var folder=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file)),"QA","Repair-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(folder);
  string absent=Path.Combine(folder,"gone.exe"),replacement=Path.Combine(folder,"replacement.txt");
  File.WriteAllText(replacement,"fixture");
  Check(MissingShortcut.Find(absent)==absent&&MissingShortcut.Find(replacement)==null,"checks local missing and present paths");
  foreach(var special in new[]{"notepad.exe","explorer.exe","ms-settings:display","https://example.test/xy",@"\\not-a-server\share\file",VirtualTarget(1)})
   Check(MissingShortcut.Find(special)==null,"special, relative and UNC targets are not resolved");
  var old=targets[0];var identity=labels[0];var missing=new Branch("Keep child name",absent);var kids=Links(0);
  try{
   targets[0]=absent;kids.Add(missing);ToggleFavorite(absent);
   var rows=FindBrokenShortcuts().FindAll(x=>x.Position.Root==0);
   Check(rows.Count==2&&!RepairShortcut(rows[0],null)&&targets[0]==absent,"scanner lists root and nested missing targets and cancellation is inert");
   Check(RepairShortcut(rows[0],replacement)&&targets[0]==replacement&&labels[0]==identity&&kids.Contains(missing),"repair root in place keeps name and children");
   Check(RepairShortcut(rows[1],folder)&&missing.Target==folder&&missing.Name=="Keep child name","repair nested folder keeps child placement and name");
   Check(FavoriteIndex(folder)>=0&&FavoriteIndex(absent)<0,"favorite follows the repaired target after the last duplicate is replaced");
   Check(UndoShortcutEdit()&&FavoriteIndex(absent)>=0&&Links(0).Exists(x=>x.Target==absent&&x.Name=="Keep child name"),"repair supports shortcut undo");
  }finally{targets[0]=old;Links(0).RemoveAll(x=>x.Name=="Keep child name"&&(x.Target==folder||x.Target==absent));favoriteTargets.RemoveAll(x=>x==absent||x==folder);ClearShortcutUndo();}
  var fixture=Environment.GetEnvironmentVariable("DUGA_DROP_TEST_LINK");
  if(!string.IsNullOrEmpty(fixture)&&File.Exists(fixture)){
   var link=File.ReadAllBytes(fixture);string embedded=MissingShortcut.LinkPath(link);
   Check(embedded!=null&&embedded.EndsWith("notepad.exe",StringComparison.OrdinalIgnoreCase),"reads local target from an actual Windows link without invoking Shell");
  }
  var report=BuildBrokenShortcutTab(()=>{});Check((string)report.Header==MissingTabName&&((DockPanel)report.Content).Children.Count==4,"translated scanner tab and controls");
 }
}}
