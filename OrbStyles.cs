using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Xml.Linq;

namespace FrostLineLens {
sealed partial class LensWindow {
 enum OrbStyle { Graphite, Eclipse, Frosted }
 OrbStyle orbStyle;
 static string[] OrbStyleNames {get{return new[]{ L10n.T("Графит","Graphite"),L10n.T("Затмение","Eclipse"),L10n.T("Матовое стекло","Frosted glass"),L10n.T("Сбросить цвет","Reset color") };}}
 const string OrbStyleGlyph="M12 3 A9 9 0 1 1 11.99 3 M12 3 A9 9 0 0 0 5 17";
 void LoadOrbStyle(XElement root){
  int value;orbStyle=int.TryParse((string)root.Attribute("orbStyle"),out value)&&value>=0&&value<=2?(OrbStyle)value:OrbStyle.Graphite;
 }
 void StoreOrbStyle(XElement root){
  if(orbStyle!=OrbStyle.Graphite)root.SetAttributeValue("orbStyle",(int)orbStyle);
 }
 void SelectOrbStyle(int index){
  if(index<0||index>=OrbStyleNames.Length)return;
  if(index==3){SetOrbTint(null);}
  else {orbStyle=(OrbStyle)index;PaintOrbTint(orbTint);}
  RefreshCascade();SaveSettings();
 }
 static Brush OrbGradient(Point from,Point to,params object[] stops){
  var g=new LinearGradientBrush{StartPoint=from,EndPoint=to};
  for(int i=0;i<stops.Length;i+=2)g.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString((string)stops[i]),(double)stops[i+1]));
  g.Freeze();return g;
 }
 void ApplyOrbSurface(Grid grid,Color? tint){
  var body=(Ellipse)grid.Children[0];var frame=(Ellipse)grid.Children[1];var face=(Ellipse)grid.Children[2];var light=(Ellipse)grid.Children[3];
  body.StrokeThickness=1.2;frame.StrokeThickness=.75;
  var start=new Point(.05,.06);var end=new Point(.94,.94);
  if(orbStyle==OrbStyle.Eclipse){
   body.Fill=BrushFrom("#F50C1018");
   body.Stroke=OrbGradient(start,end,"#D0C3DEFE",0.0,"#6749709A",.28,"#26354658",.54,"#0E384859",1.0);
   frame.Fill=Brushes.Transparent;frame.Stroke=Brushes.Transparent;
   face.Fill=tint.HasValue?Material(Color.Multiply(tint.Value,.15f)):OrbGradient(start,end,"#FC101722",0.0,"#FC0A0D14",.73,"#FC11141E",1.0);
   light.Margin=new Thickness(.45);
   light.Fill=Shade(.14,.07,.63,"#6178BAFF",0.0,"#2560ACFF",.44,"#0060ACFF",.80);
   light.Stroke=OrbGradient(start,end,"#C5F1FCFF",0.0,"#DEF6FDFF",.19,"#617DC2FF",.34,"#0068A7FA",.56,"#0068A7FA",1.0);
   light.StrokeThickness=.85;
  }else if(orbStyle==OrbStyle.Frosted){
   body.Fill=BrushFrom("#17465158");
   body.Stroke=OrbGradient(start,end,"#EECEEFE5",0.0,"#8EA4D4C5",.24,"#668BA1B3",.54,"#C092C9D3",1.0);
   frame.Fill=Brushes.Transparent;frame.Stroke=OrbGradient(start,end,"#6399D7BB",0.0,"#006EA1A6",.45,"#8374C7DC",1.0);
   var a=tint.HasValue?tint.Value:Color.FromRgb(118,181,160);
   var b=tint.HasValue?Color.Multiply(tint.Value,.58f):Color.FromRgb(89,120,143);
   var g=new LinearGradientBrush{StartPoint=start,EndPoint=end};
   g.GradientStops.Add(new GradientStop(Color.FromArgb(146,a.R,a.G,a.B),0));
   g.GradientStops.Add(new GradientStop(Color.FromArgb(94,b.R,b.G,b.B),.54));
   g.GradientStops.Add(new GradientStop(Color.FromArgb(135,106,172,184),1));
   g.Freeze();face.Fill=g;
   light.Margin=new Thickness(1.7);
   light.Fill=Shade(.33,.04,.62,"#8FD7F8EE",0.0,"#36C5F9E2",.22,"#00A2FFE1",.74);
   light.Stroke=Brushes.Transparent;
  }else{
   body.Fill=BrushFrom("#09090B");body.Stroke=BrushFrom("#0A0A0C");
   frame.Fill=BrushFrom("#141417");frame.Stroke=Linear("#535358","#121214");
   face.Fill=Material(tint);
   light.Margin=new Thickness(3.2);
   light.Fill=Shade(.50,.015,.52,"#858B8B97",0.0,"#427A7B84",.19,"#1265666D",.42,"#0065666D",.67);
   light.Stroke=Brushes.Transparent;
  }
 }
 void TestOrbStyles(string file){
  var old=orbStyle;var oldTint=orbTint;
  SwitchSettings(true);items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  ClickCascade(SettingPage.View,4);
  Check(settingsPage==SettingPage.OrbStyle,"View button opens the orb style picker");
  ClickCascade(SettingPage.OrbStyle,1);
  Check(orbStyle==OrbStyle.Eclipse&&((Ellipse)((Grid)orb.Content).Children[3]).Stroke is GradientBrush&&Object.Equals(((Ellipse)((Grid)settingDisk.Content).Children[0]).Fill.ToString(),"#F50C1018"),"Eclipse applied consistently to both circles");
  SaveSettingsPreview(file,"-Eclipse",new Rect(FrameX+W/2-270,FrameY+H/2-235,540,470));
  ClickCascade(SettingPage.OrbStyle,2);
  Check(orbStyle==OrbStyle.Frosted&&((SolidColorBrush)((Ellipse)((Grid)orb.Content).Children[0]).Fill).Color.A<100,"frosted body is translucent");
  var snap=BackupCodec.Stamp(StateDoc());Check((string)snap.Attribute("orbStyle")=="2","frosted style exported in backup");
  LoadOrbStyle(new XElement("lens"));Check(orbStyle==OrbStyle.Graphite,"legacy profile remains Graphite");
  LoadOrbStyle(snap);PaintOrbTint(orbTint);Check(orbStyle==OrbStyle.Frosted,"orb style roundtrip");
  SaveSettingsPreview(file,"-Frosted",new Rect(FrameX+W/2-270,FrameY+H/2-235,540,470));
  SwitchSettings(false,true);RenderSphereMorph(80);
  Check(sphereMorphDisk==orb&&((SolidColorBrush)((Ellipse)((Grid)orb.Content).Children[0]).Fill).Color.A<100,"launcher morph retains Frosted surface");
  StopSphereMorph();orbStyle=old;SetOrbTint(oldTint);Collapse();
 }
}}
