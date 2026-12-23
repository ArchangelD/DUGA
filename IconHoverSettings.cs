using System;
using System.IO;
using System.Xml.Linq;
using System.Windows;
using System.Windows.Controls;

namespace FrostLineLens {
enum IconHoverStyle { Sweep=0, SoftGlow=1, Pulse=2, Off=3 }
sealed partial class LensWindow {
 IconHoverStyle iconHoverStyle=IconHoverStyle.Sweep;
 static string[] IconHoverStyleNames {get{return new[]{L10n.T("По кругу","Circular"),L10n.T("Мягкое увеличение","Soft zoom"),L10n.T("Пульс","Pulse"),L10n.T("Без анимации","No animation")};}}
 string IconHoverGlyph(int i){
  return i==0?"M18 5 A9 9 0 1 0 20 16 M18 2 L18 6 L22 6":i==1?"M12 5 L12 19 M5 12 L19 12 M7 7 A7 7 0 1 1 7 17":i==2?"M3 12 L7 12 L10 5 L14 19 L17 12 L21 12":"M4 20 L20 4 M3 12 A9 9 0 1 0 21 12 A9 9 0 1 0 3 12";
 }
 void LoadIconHoverStyle(XElement root){
  ClearShortcutHovers();int value;iconHoverStyle=int.TryParse((string)root.Attribute("iconHoverStyle"),out value)&&value>=0&&value<=3?(IconHoverStyle)value:IconHoverStyle.Sweep;
 }
 void StoreIconHoverStyle(XElement root){
  root.SetAttributeValue("iconHoverStyle",iconHoverStyle==IconHoverStyle.Sweep?null:(object)(int)iconHoverStyle);
 }
 void TestIconHoverStyles(string file){
  var previous=iconHoverStyle;var priorMotion=motionStyle;
  try{
   var old=new XElement("lens",new XAttribute("motionStyle","2"));
   LoadMotionStyle(old);iconHoverStyle=IconHoverStyle.Off;LoadIconHoverStyle(old);
   Check(iconHoverStyle==IconHoverStyle.Sweep&&motionStyle==WingMotionStyle.Fan,"old profile uses circular hover independent of reveal animation");
   LoadIconHoverStyle(new XElement("lens",new XAttribute("iconHoverStyle","9")));
   Check(iconHoverStyle==IconHoverStyle.Sweep,"unknown saved hover style safely defaults");
   SwitchSettings(true);items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   ClickCascade(SettingPage.View,7);ClickCascade(SettingPage.Reveal,7);
   Check(settingsPage==SettingPage.HoverStyle&&cascade[cascade.Count-1].Nodes.Length==4,"separate hover animation submenu");
   for(int i=0;i<4;i++){
    ClickCascade(SettingPage.HoverStyle,i);
    Check((int)iconHoverStyle==i&&motionStyle==WingMotionStyle.Fan,"hover selection independent of opening effect");
    Check(SettingNameFor(SettingPage.HoverStyle,i).StartsWith("✓ "),"selected hover choice is marked");
    var backed=BackupCodec.Stamp(StateDoc());LoadIconHoverStyle(backed);
    Check((int)iconHoverStyle==i,"icon hover style survives backup");
    foreach(var invalid in new[]{"9","-1","bad","01"," "}) {
     var x=new XElement(backed);x.SetAttributeValue("iconHoverStyle",invalid);
     bool rejected=false;try{BackupCodec.Stamp(x);}catch(InvalidDataException){rejected=true;}
     Check(rejected,"invalid hover style rejected by backup");
    }
   }
   SettingsBack();Check(settingsPage==SettingPage.Reveal,"back from hover style returns to Reveal");
   ClickCascade(SettingPage.Reveal,5);Check(settingsPage==SettingPage.MotionStyle&&cascade[cascade.Count-1].Nodes.Length==4,"existing opening effects unchanged");
   File.WriteAllText(file+"-hover-settings.txt","PASS: 4 actual settings choices, independent reveal animation, migration/default, strict backup input, round-trip.");
  }finally{SwitchSettings(false);Collapse();iconHoverStyle=previous;motionStyle=priorMotion;ClearShortcutHovers();}
 }
}
}
