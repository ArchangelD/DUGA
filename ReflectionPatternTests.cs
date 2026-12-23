using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
namespace FrostLineLens {
sealed partial class LensWindow {
 void TestPatterns(string file){
  var keepStyle=orbStyle;var keepPattern=reflectionPattern;var keepFlag=wallpaperReflections;var keepTint=orbTint;
  var grid=(Grid)orb.Content;var width=grid.Width;var layer=(LightLayer)grid.Children[5];
  ReadPattern(new XElement("lens"));Check(reflectionPattern==LightPattern.Arc,"2.64 profile defaults to its original arc");
  SwitchSettings(true);items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));ClickCascade(SettingPage.View,4);
  ClickCascade(SettingPage.OrbStyle,(int)OrbStyle.BlackOpal);
  ClickCascade(SettingPage.OrbStyle,PatternIndex);
  Check(settingsPage==SettingPage.ReflectionPattern&&cascade.Count==3&&cascade[2].Nodes.Length==5,"Appearance > Orb style > Reflection pattern opens five choices");
  var tile=MakeTestTile(Color.FromRgb(20,103,196),Color.FromRgb(222,94,33));
  var map=new WallpaperLight.Map{Mode=2,Border=Colors.Black};
  map.Add(new WallpaperLight.Display{Area=new Rect(0,0,800,400),Texture=tile});
  grid.Width=grid.Height=240;UpdateOrbSample(grid,true);
  BitmapSource[] patterns=new BitmapSource[5];
  for(int i=0;i<PatternChoices.Length;i++){
   ClickCascade(SettingPage.ReflectionPattern,i);Check(reflectionPattern==PatternChoices[i],"picker chooses correct pattern");
   var saved=BackupCodec.Stamp(StateDoc());ReadPattern(new XElement("lens"));ReadPattern(saved);
   Check(reflectionPattern==PatternChoices[i]&&((string)saved.Attribute("reflectionPattern")==(i==0?null:((int)PatternChoices[i]).ToString())),"validated pattern backup matches selection");
   lastLightPoint=null;lightReady=false;glintOffset=new Vector();AdvanceLight(map,new Point(125,170),60,.025);
   var frame=ActualLightFrame(grid,240);patterns[i]=frame;SaveLightFrame(frame,file+"-Pattern-"+i+".png");
   if(i!=0)Check(layer.Unlined!=null&&!Object.ReferenceEquals(layer.Original,layer.Unlined)&&PixelDifference(layer.Unlined,layer.Original)>200000,"alternate opal uses a real clean substrate without its old lower line");
   AdvanceLight(map,new Point(190,170),60,.025);var drifted=ActualLightFrame(grid,240);
   Check(layer.Drift.X>.2&&PixelDifference(frame,drifted)>1000,"moving on a uniform patch visibly shifts chosen shape "+i);
   for(int t=0;t<45;t++)AdvanceLight(map,new Point(690,170),60,.025);
   Check(layer.A.R>layer.A.B&&PixelDifference(frame,ActualLightFrame(grid,240))>25000,"chosen shape changes with wallpaper hue "+i);
   int records=layer.Changes;Check(!AdvanceLight(map,new Point(690,170),60,.025)&&records==layer.Changes,"no idle frames for pattern "+i);
   for(int j=0;j<i;j++)Check(PixelDifference(frame,patterns[j])>50000,"different patterns look different in actual render "+i+"/"+j);
  }
  ReadPattern(new XElement("lens",new XAttribute("reflectionPattern","3")));Check(reflectionPattern==LightPattern.Spots,"2.65 stored Spots stays Spots after adding Side");
  ClickCascade(SettingPage.OrbStyle,ReflectionIndex);
  if(settingsPage!=SettingPage.ReflectionPattern)ClickCascade(SettingPage.OrbStyle,PatternIndex);
  ClickCascade(SettingPage.ReflectionPattern,2);
  Check(!wallpaperReflections&&reflectionPattern==LightPattern.Twin&&layer.Visibility==Visibility.Collapsed,"changing pattern with wallpaper reflections off does not enable them");
  var backup=BackupCodec.Stamp(StateDoc());Check((string)backup.Attribute("reflectionPattern")=="2"&&(string)backup.Attribute("wallpaperReflections")=="0","disabled state and pattern are independent");
  var separate=new LensWindow(true);try{Check(separate.reflectionPattern==LightPattern.Arc,"another widget defaults independently");separate.LoadOrbStyle(backup);Check(separate.reflectionPattern==LightPattern.Twin&&!separate.wallpaperReflections,"per-widget profile restores pattern and enable independently");}finally{separate.Close();}
  wallpaperReflections=true;
  foreach(var st in new[]{OrbStyle.ChromaticHalo,OrbStyle.SmokedGlass}){
   orbStyle=st;PaintOrbTint(null);grid.Width=grid.Height=240;UpdateOrbSample(grid,true);
   foreach(LightPattern p in Enum.GetValues(typeof(LightPattern))){reflectionPattern=p;AdvanceLight(map,new Point(690,170),60,.025);
    var raw=ActualLightFrame(grid,240);var pix=new byte[4];raw.CopyPixels(new Int32Rect(115,120,1,1),pix,4,0);
    Check(orb.IsHitTestVisible&&(st==OrbStyle.ChromaticHalo?pix[3]>0&&pix[3]<5:pix[3]>10&&pix[3]<120),"shape preserves transparent, clickable surface");
   }
  }
  grid.Width=grid.Height=width;PaintLight(false);reflectionPattern=keepPattern;wallpaperReflections=keepFlag;lightReady=false;lastLightPoint=null;glintOffset=new Vector();orbStyle=keepStyle;SetOrbTint(keepTint);SwitchSettings(false,true);Collapse();
 }
}
}