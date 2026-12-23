using System;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FrostLineLens {
sealed partial class LensWindow {
 string testShortcutArchive;
 string ShortcutArchiveFolder {
  get{return testMode?testShortcutArchive:Path.Combine(Path.GetDirectoryName(config),"Ярлыки");}
 }
 static bool ArchivedShortcutType(string path){
  return !String.IsNullOrWhiteSpace(path)&&(path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)||path.EndsWith(".url",StringComparison.OrdinalIgnoreCase));
 }
 bool TryShortcutCopyInfo(string path,out string copy,out byte[] content){
  copy=path;content=null;
  if(!ArchivedShortcutType(path))return true;
  try{
   string folder=ShortcutArchiveFolder;
   if(String.IsNullOrEmpty(folder))return false;
   path=Path.GetFullPath(path);
   if(String.Equals(Path.GetDirectoryName(path),folder,StringComparison.OrdinalIgnoreCase)&&File.Exists(path)){copy=path;return true;}
   using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
    if(file.Length==0||file.Length>2*1024*1024)return false;
    content=new byte[(int)file.Length];int read=0,n;
    while(read<content.Length&&(n=file.Read(content,read,content.Length-read))>0)read+=n;
    if(read!=content.Length)return false;
   }
   string hash;
   using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(content)).Replace("-","");
   copy=Path.Combine(folder,hash+Path.GetExtension(path).ToLowerInvariant());return true;
  }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
   catch(ArgumentException){return false;}catch(NotSupportedException){return false;}catch(System.Security.SecurityException){return false;}
 }
 bool TryKeepShortcutTarget(string path,out string saved){
  saved=path;
  string copy;byte[] content;
  if(!TryShortcutCopyInfo(path,out copy,out content))return false;
  if(content==null){saved=copy;return true;}
  try{
   string folder=Path.GetDirectoryName(copy);Directory.CreateDirectory(folder);
   if(!File.Exists(copy)){
    string tmp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".part");
    try{File.WriteAllBytes(tmp,content);File.Move(tmp,copy);}
    finally{if(File.Exists(tmp))File.Delete(tmp);}
   }
   saved=copy;return true;
  }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}catch(System.Security.SecurityException){return false;}
 }
 string MigrateShortcutTarget(string path){
  string kept;
  return !testMode&&TryKeepShortcutTarget(path,out kept)?kept:path;
 }
 void ReportShortcutCopyFailure(){
  if(!testMode)GraphiteTheme.Notice(this,L10n.T("Не удалось скопировать ярлык","Could not copy the shortcut"),L10n.T("Проверь, что исходный ярлык доступен. Текущий ярлык не изменён.","Check that the original shortcut is accessible. The current shortcut is unchanged."));
 }
 void TestRegression228(){
  SwitchSettings(false);Collapse();
  int original=labels.Count;int oldPage=page;
  var oldSize=(int[])layoutSize.Clone();
  try{
   while(labels.Count<5){labels.Add("Fixture "+labels.Count);targets.Add("notepad.exe");}
   page=0;RefreshPage();SetOpen(true);
   Check(items[4].Visibility==Visibility.Visible&&items[4].IsHitTestVisible,"root extras show without a separate button");
   Collapse();SetOpen(true);Check(items[4].Visibility==Visibility.Visible&&items[4].IsHitTestVisible,"every reopening shows all occupied root slots");
   SwitchSettings(true);GoToSettingsPage(SettingPage.Geometry);
   SelectDimension(1);CommitDimension(100);
   SelectDimension(3);CommitDimension(100);
   var prior=centers[4];
   items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   var view=cascade.Find(x=>x.Page==SettingPage.View);
   Check((prior-centers[4]).Length<.01,"after Sizes, the View icon retains its current position");
   AssertBranchBearing(view,centers[4],LayoutCenter);
   SwitchSettings(false);SetOpen(true);
   ShowHint("Demo",centers[1]);
   double hintX=Canvas.GetLeft(hint)+hint.DesiredSize.Width/2;
   Check(Math.Abs(hintX-centers[1].X)<1,"tooltip follows a large shortcut instead of clamping to the default bounds");
  }finally{
   SwitchSettings(false);Collapse();
   if(labels.Count>original){labels.RemoveRange(original,labels.Count-original);targets.RemoveRange(original,targets.Count-original);}
   if(branches.Count>original)branches.RemoveRange(original,branches.Count-original);
   Array.Copy(oldSize,layoutSize,oldSize.Length);ApplyLayoutDimensions();page=oldPage;RefreshPage();
  }
 }
}}
