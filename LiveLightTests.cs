using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml.Linq;
namespace FrostLineLens {
sealed partial class LensWindow {
 static void PumpLights(int ms){
  var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
  timer.Tick+=(s,e)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);
 }
 internal void LiveLightTest(string prefix,bool preview=false){
  var q=new LensWindow(true);try{
   q.SwitchSettings(true);q.items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));q.ClickCascade(SettingPage.View,4);
   q.ClickCascade(SettingPage.OrbStyle,(int)OrbStyle.SoftLight);
   Check(!q.liveReflections,"legacy/default live lighting off");
   q.ClickCascade(SettingPage.OrbStyle,PatternIndex+1);Check(q.liveReflections,"real new radial toggle turns live mode on");
   var stamp=BackupCodec.Stamp(q.StateDoc());Check((string)stamp.Attribute("liveReflections")=="1","validated per-widget backup includes live mode");
   q.LoadOrbStyle(new XElement("lens"));Check(!q.liveReflections,"legacy profile remains quiet");q.LoadOrbStyle(stamp);q.PaintOrbTint(null);
   Check(q.liveReflections&&q.wallpaperReflections&&q.orbStyle==OrbStyle.SoftLight,"restore leaves material, pattern and wallpaper flags independent");
   q.SwitchSettings(false,true);q.StopSphereMorph();
   var g=(Grid)q.orb.Content;g.Width=g.Height=180;UpdateOrbSample(g,true);var layer=(LightLayer)g.Children[5];
   var map=new WallpaperLight.Map{Mode=2,Border=Colors.Black};map.Add(new WallpaperLight.Display{Area=new Rect(0,0,800,400),Texture=MakeTestTile(Color.FromRgb(32,85,157),Color.FromRgb(32,85,157))});
   var pt=new Point(150,160);q.lastLightPoint=null;q.lightReady=false;long idle=q.idleDue;
   q.AdvanceLight(map,pt,60,.04,true);var rest=ActualLightFrame(g,180);var material=layer.Original;var neutral=layer.Neutral;
   for(int i=1;i<=75;i++)Check(q.AdvanceLight(map,pt,60,.04,true),"stationary ambient stays armed");
   Check(PixelDifference(rest,ActualLightFrame(g,180))>25000&&Object.ReferenceEquals(material,layer.Original)&&Object.ReferenceEquals(neutral,layer.Neutral)&&q.idleDue==idle,"stationary highlights move on fixed wallpaper, same cached material; no idle deadline reset");
   q.AdvanceLight(map,pt,60,.04,false);var reduce=ActualLightFrame(g,180);int quiet=layer.Changes;
   Check(!q.AdvanceLight(map,pt,60,.04,false)&&PixelDifference(reduce,ActualLightFrame(g,180))==0&&quiet==layer.Changes,"reduced motion stops frames");
   q.liveReflections=false;q.AdvanceLight(map,new Point(200,158),60,.04,true);
   var drag=ActualLightFrame(g,180);
   for(int i=0;i<60;i++)q.AdvanceLight(map,new Point(200,158),60,.04,true);
   Check(PixelDifference(drag,ActualLightFrame(g,180))>25000&&!q.AdvanceLight(map,new Point(200,158),60,.04,true),"with live off, drag still moves catchlights, then stops");
   q.wallpaperReflections=false;q.liveReflections=true;q.lastLightPoint=null;
   for(int i=0;i<40;i++)q.AdvanceLight(null,pt,60,.04,true);
   rest=ActualLightFrame(g,180);double strength=layer.NeutralStrength;
   for(int i=0;i<50;i++)q.AdvanceLight(null,pt,60,.04,true);
   Check(!layer.LocalColors&&(string)BackupCodec.Stamp(q.StateDoc()).Attribute("wallpaperReflections")=="0"&&Object.ReferenceEquals(layer.Original,layer.Surface.Source)&&Math.Abs(layer.NeutralStrength-strength)<.01&&PixelDifference(rest,ActualLightFrame(g,180))>6000,"live animation without wallpaper retains native material and stable neutral light");
   q.liveReflections=false;for(int i=0;i<60;i++)q.AdvanceLight(null,pt,60,.04,true);
   Check(layer.Visibility==Visibility.Collapsed&&!q.AdvanceLight(null,pt,60,.04,true),"native surface fully restored after neutral idle off");
   if(preview){
    q.wallpaperReflections=true;q.liveReflections=true;q.livePhase=0;q.ambientOffset=new Vector();q.glintOffset=new Vector();q.lastLightPoint=null;q.lightReady=false;
    for(int i=0;i<=100;i++){q.AdvanceLight(map,pt,60,.04,true);if(i%2==0)SaveLightFrame(ActualLightFrame(g,180),prefix+"-live-"+(i/2).ToString("D2")+".png");}
    q.liveReflections=false;q.livePhase=0;q.ambientOffset=new Vector();q.glintOffset=new Vector();q.lastLightPoint=null;q.lightReady=false;
    for(int i=0;i<=100;i++){double x=200+74*Math.Sin(i*.085);q.AdvanceLight(map,new Point(x,155),60,.04,true);if(i%2==0)SaveLightFrame(ActualLightFrame(g,180),prefix+"-drag-"+(i/2).ToString("D2")+".png");}
   }
   q.wallpaperReflections=false;q.liveReflections=true;q.Left=-23000;q.Top=-17000;q.Opacity=0;q.HookWallpaperLight();q.Show();PumpLights(210);
   Check(q.lightTimer.IsEnabled==q.motionAllowed&&!q.wallpaperCheck.IsEnabled,"real Dispatcher animates only if accessibility permits without wallpaper lookup");
   q.Hide();Check(!q.lightTimer.IsEnabled,"hiding to tray stops the live clock immediately");double hold=q.livePhase;PumpLights(100);Check(q.livePhase==hold,"paused phase does not jump while hidden");
   q.Show();PumpLights(170);Check(!q.motionAllowed||q.livePhase>hold,"resume advances only current visible time");
   q.orbStyle=OrbStyle.Graphite;q.SyncLight();Check(!q.lightTimer.IsEnabled,"nonreflective material stops clock");
   File.WriteAllText(prefix+"-summary.txt","PASS: actual local WPF light layer, native visibility + optional 25 Hz dispatcher, radial setting and backup, legacy off, moving/wallpaper-free/idle/reduced modes, fixed color and texture, independent collapse timer.");
  }finally{q.Close();}
 }
}
}