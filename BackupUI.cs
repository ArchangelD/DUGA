using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using Microsoft.Win32;

namespace FrostLineLens {
sealed partial class LensWindow {
 string SnapshotDirectory {get{return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"Снимки");}}
 static string BackupFilter {get{return L10n.T("Резервная копия DUGA (*.frostline.xml)|*.frostline.xml","DUGA backup (*.frostline.xml)|*.frostline.xml");}}
 XElement StateDoc(){
  var ci=CultureInfo.InvariantCulture;
  var root=new XElement("lens",new XAttribute("x",(Left+ExtraX).ToString("R",ci)),new XAttribute("y",(Top+ExtraY).ToString("R",ci)),
   new XAttribute("top",Topmost?"1":"0"),new XAttribute("opacity",glassOpacity.ToString("R",ci)));
  StoreAppearance(root);
  for(int i=0;i<labels.Count;i++)root.Add(WriteSlot(i));
  StoreFavoriteTargets(root);
  return root;
 }
 void ExportBackup(){
  var box=new SaveFileDialog{Title=L10n.T("Сохранить резервную копию","Save backup"),DefaultExt=".frostline.xml",Filter=BackupFilter,AddExtension=true,OverwritePrompt=true,
   FileName="DUGA-"+DateTime.Now.ToString("yyyy-MM-dd")+".frostline.xml"};
  if(box.ShowDialog(this)!=true)return;
  try{
   var dest=System.IO.Path.GetFullPath(box.FileName);
   if(string.Equals(dest,config,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException(L10n.T("Выбери другое имя файла, чтобы сохранить рабочие настройки.","Choose a different file name to keep your current settings intact."));
   BackupCodec.WriteAtomic(dest,BackupCodec.Stamp(StateDoc()));
   GraphiteTheme.Notice(this,L10n.T("Копия сохранена","Backup saved"),dest);
  }catch(Exception e){GraphiteTheme.Notice(this,L10n.T("Не удалось экспортировать","Export failed"),e.Message);}
 }
 bool ConfirmImport(int count){
  var dialog=new Window{Icon=DugaBrand.AtSize(32),Owner=this,Width=368,Title=L10n.T("Восстановить копию?","Restore backup?"),SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.None,
   ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=new FontFamily("Segoe UI")};
  var body=new StackPanel();
  body.Children.Add(new TextBlock{Text=L10n.T("Восстановить копию?","Restore backup?"),FontSize=17,FontWeight=FontWeights.SemiBold,Foreground=BrushFrom("#F0F0F4")});
  body.Children.Add(new TextBlock{Text=L10n.T("В копии основных ярлыков: ","Top-level shortcuts in this backup: ")+count+L10n.T(". Перед заменой текущие ярлыки и настройки будут сохранены в папке снимков. Открывай только копии, которым доверяешь.",". Your current shortcuts and settings will be saved in the snapshots folder first. Only open backups you trust."),Margin=new Thickness(0,9,0,14),TextWrapping=TextWrapping.Wrap,Foreground=BrushFrom("#C8CBD3")});
  var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
  var cancel=new Button{Content=L10n.T("Отмена","Cancel"),IsCancel=true,Padding=new Thickness(10,4,10,4),Margin=new Thickness(0,0,7,0),Foreground=BrushFrom("#F0F0F4"),Background=BrushFrom("#30323A"),BorderBrush=BrushFrom("#656A77")};
  var ok=new Button{Content=L10n.T("Восстановить","Restore"),Padding=new Thickness(10,4,10,4),Foreground=BrushFrom("#F0F0F4"),Background=BrushFrom("#434F62"),BorderBrush=BrushFrom("#778697")};
  ok.Click+=(s,e)=>dialog.DialogResult=true;row.Children.Add(cancel);row.Children.Add(ok);body.Children.Add(row);
  dialog.Content=new Border{Child=body,Padding=new Thickness(17),CornerRadius=new CornerRadius(12),Background=BrushFrom("#FC212225"),BorderBrush=BrushFrom("#595D68"),BorderThickness=new Thickness(1)};
  dialog.Loaded+=(s,e)=>cancel.Focus();
  return dialog.ShowDialog()==true;
 }
 void ImportBackup(){
  var box=new OpenFileDialog{Title=L10n.T("Выбрать резервную копию DUGA","Choose a DUGA backup"),Filter=BackupFilter,CheckFileExists=true,Multiselect=false};
  if(box.ShowDialog(this)!=true)return;
  try{
   var incoming=BackupCodec.ReadBackup(box.FileName);
   if(!ConfirmImport(incoming.Elements("slot").Count()))return;
   var prior=BackupCodec.Stamp(StateDoc());
   Directory.CreateDirectory(SnapshotDirectory);
   var stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,7);
   string snapshot=System.IO.Path.Combine(SnapshotDirectory,"DUGA-before-"+stamp+".frostline.xml");
   BackupCodec.WriteAtomic(snapshot,prior);
   incoming.SetAttributeValue("language",L10n.Code);BackupCodec.WriteAtomic(config,incoming);ClearShortcutUndo();
   LoadSettings(SystemParameters.WorkArea);ApplyLayoutDimensions();page=0;ApplyOpacity(glassOpacity);SetOrbTint(orbTint);RefreshPage();QueueMask();
   GraphiteTheme.Notice(this,L10n.T("Копия восстановлена","Backup restored"),L10n.T("Предыдущие ярлыки и настройки сохранены. Их можно найти в «Открыть папку снимков».","Your previous shortcuts and settings are in the snapshots folder."));
  }catch(Exception e){GraphiteTheme.Notice(this,L10n.T("Не удалось восстановить","Restore failed"),e.Message);}
 }
 void TestBackup(string preview){
  var root=StateDoc();var saved=BackupCodec.Stamp(root);
  Check(root.Attribute("format")==null&&((string)saved.Attribute("version"))=="1","backup marker leaves source alone");
  var p=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(preview),"frostline-test-"+Guid.NewGuid().ToString("N")+".frostline.xml");
  try{
   BackupCodec.WriteAtomic(p,saved);
   BackupCodec.WriteAtomic(p,saved);
   Check(XNode.DeepEquals(root,BackupCodec.ReadBackup(p)),"roundtrip backup retains shortcuts, groups and appearance");
   var bad=new XElement(saved);bad.Elements("slot").First().SetAttributeValue("path","javascript:alert(1)");
   BackupCodec.WriteAtomic(p,bad);
   bool rejected=false;try{BackupCodec.ReadBackup(p);}catch(InvalidDataException){rejected=true;}
   Check(rejected,"unsafe backup target not imported");
  }finally{if(File.Exists(p))File.Delete(p);}
 }
}}
