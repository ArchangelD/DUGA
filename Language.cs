using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;
using Forms=System.Windows.Forms;

namespace FrostLineLens {
static class L10n {
 public static bool Russian {get;set;}
 public static string T(string ru,string en){return Russian?ru:en;}
 public static string Code {get{return Russian?"ru":"en";}}
 public static bool IsRussian(XElement state){return (string)state.Attribute("language")=="ru";}
}
sealed partial class LensWindow {
 void SetLanguage(bool russian){
  if(L10n.Russian==russian)return;
  L10n.Russian=russian;
  if(ManagedWidget){foreach(var slot in fleet){slot.Window.RefreshLanguage();slot.Window.SaveSettings();}}else{RefreshLanguage();SaveSettings();}
 }
 void RefreshLanguage(){
  if(orb==null)return;
  System.Windows.Automation.AutomationProperties.SetName(orb,L10n.T("Линза. Раскрыть ярлыки","DUGA orb. Show shortcuts"));
  System.Windows.Automation.AutomationProperties.SetName(settingDisk,L10n.T("Шар настроек. Назад к ярлыкам","Settings orb. Back to shortcuts"));
  System.Windows.Automation.AutomationProperties.SetName(closeCue,L10n.T("Свернуть DUGA в трей","Hide DUGA to tray"));
  closeCue.ToolTip=L10n.T("Свернуть DUGA в трей","Hide DUGA to tray");
  addQuick.ToolTip=L10n.T("Добавить ярлык","Add shortcut");
  backQuick.Content=L10n.T("‹ Назад","‹ Back");backQuick.ToolTip=L10n.T("Назад к ярлыкам","Back to shortcuts");
  colorValue.ToolTip=L10n.T("Скопировать HEX","Copy HEX");
  foreach(var control in new[]{closeCue,addQuick,backQuick,colorValue})System.Windows.Automation.AutomationProperties.SetName(control,(string)control.ToolTip);
  for(int i=0;i<SettingCount;i++)UpdateSettingsCaption(i);
  if(!settingMode)RemoveWing();
  RefreshCascade();UpdateBadge();UpdateColorControls();QueueMask();
  if(tray!=null){
   bool visible=tray.Visible;
   DisposeTray();CreateTray(visible);
  }
 }
 void AddLanguageTrayMenu(Forms.ContextMenuStrip menu){
  var entry=new Forms.ToolStripMenuItem(L10n.T("Язык / Language","Language / Язык"));
  var en=new Forms.ToolStripMenuItem("English"){Checked=!L10n.Russian};
  var ru=new Forms.ToolStripMenuItem("Русский"){Checked=L10n.Russian};
  en.Click+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>SetLanguage(false)));
  ru.Click+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>SetLanguage(true)));
  entry.DropDownItems.Add(en);entry.DropDownItems.Add(ru);menu.Items.Add(entry);
 }
 public void TestLanguage(string file){
  Check(!L10n.Russian&&L10n.Code=="en"&&!L10n.IsRussian(new XElement("lens")),"English is default for fresh and old profiles");
  Check(labels[0]=="File Explorer","fresh starter shortcuts start in English");
  labels[0]="Мой ярлык";
  var hwnd=new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
  CreateTray(false);
  try{
   Check(tray.Text=="DUGA "+Entry.VersionLabel(Entry.CurrentVersion)+" is running"&&trayMenu.Items[0].Text=="Show DUGA","English tray");
   SwitchSettings(true);items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(cascade[0].Page==SettingPage.View&&cascade[0].Nodes[9].Label.Text=="Language: English","visible English language control");
   RenderCascadeOpen(cascade[0],RevealDuration,false);
   SaveSettingsPreview(file,"-English",new Rect(FrameX-225,FrameY-155,545,473));
   ClickCascade(SettingPage.View,9);
   Check(L10n.Russian&&L10n.IsRussian(new XElement("lens",new XAttribute("language",L10n.Code))),"persisted Russian value round-trips");
   Check(settingCaptions[4].Text=="Вид"&&cascade[0].Nodes[9].Label.Text=="Язык: Русский"&&trayMenu.Items[0].Text=="Показать DUGA","root, nested and tray captions change live");
   Check(labels[0]=="Мой ярлык","custom shortcut names stay intact");
   SaveSettingsPreview(file,"-Russian",new Rect(FrameX-225,FrameY-155,545,473));
   ClickCascade(SettingPage.View,9);
   Check(!L10n.Russian&&settingCaptions[4].Text=="Appearance"&&cascade[0].Nodes[9].Label.Text=="Language: English","live switch back to English");
   File.WriteAllText(file+".txt","PASS: English defaults; live radial switch English/Russian; tray captions; language round-trip; custom shortcut name preserved.");
  }finally{DisposeTray();}
 }
}}
