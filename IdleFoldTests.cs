using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Xml.Linq;
namespace FrostLineLens {
sealed partial class LensWindow {
 void TestIdleFold(string file){
  var keep=autoFold;var mode=revealMode;var parallel=parallelArcs;var point=idlePointer;
  var marker=new Branch("Idle A","notepad.exe");var other=new Branch("Idle B","explorer.exe");
  marker.Children.Add(new Branch("Idle nested","notepad.exe"));
  var second=new LensWindow(true);
  try{
   Collapse();idleFixtureTime=1000;LoadIdle(new XElement("lens"));Check(autoFold,"legacy profiles turn on the 30-second option");
   SwitchSettings(true);items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));ClickCascade(SettingPage.View,7);
   ClickCascade(SettingPage.Reveal,6);Check(!autoFold&&(string)BackupCodec.Stamp(StateDoc()).Attribute("autoFold")=="0","visible toggle is disabled in backup");
   second.LoadIdle(StateDoc());Check(!second.autoFold&&second.idleDue<0,"a second widget restores its independent choice");
   ClickCascade(SettingPage.Reveal,6);Check(autoFold&&second.autoFold==false,"first widget toggle leaves second widget unchanged");
   idleFixtureTime=90000;IdleTick();Check(settingMode&&open&&idleDue<0,"editing settings never auto-collapses");
   SwitchSettings(false,true);StopSphereMorph();Collapse();idleFixtureTime=200000;
   revealMode=LensRevealMode.Click;RevealOrbClicked();Check(open&&pinned&&idleDue==230000,"click-pinned launcher starts exactly one deadline");
   idleFixtureTime=229999;IdleTick();Check(open,"still open at 29.999 seconds");
   var pos=new ScreenPoint{X=452,Y=326};IdleMove(pos);Check(idleDue==259999,"real movement over launcher restarts clock");
   idleFixtureTime=236000;IdleMove(pos);Check(idleDue==259999,"stationary synthetic MouseMove does not reset timeout");
   orb.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice,0,120){RoutedEvent=Mouse.PreviewMouseWheelEvent});
   Check(idleDue==266000,"wheel route restarts deadline even when child handles scrolling");
   page=0;RefreshPage();parallelArcs=true;Links(0).Insert(0,marker);Links(1).Insert(0,other);
   idleFixtureTime=250000;ShowWing(1);ShowWing(0);ShowThirdWing(0,marker);
   Check(open&&activeWing==0&&parkedWings.ContainsKey(1)&&thirdStrip!=null&&idleDue==280000,"opening nested rings resets: "+open+" / wing "+activeWing+" / parked "+parkedWings.ContainsKey(1)+" / third "+(thirdStrip!=null)+" / due "+idleDue);
   autoFold=false;IdleState(false);second.autoFold=true;second.idleFixtureTime=250000;second.SetOpen(true);
   idleFixtureTime=280500;IdleTick();Check(open&&parkedWings.Count==1,"disabled fold leaves multiple rings open");
   autoFold=true;IdleState(true);menuOpen=true;idleFixtureTime=400000;IdleTick();Check(open&&idleDue<0,"popup or owned dialog pauses instead of stealing the interface");
   menuOpen=false;Check(idleDue==430000,"closing menu starts full fresh timeout");
   idleFixtureTime=430000;idleMoveLoop=true;IdleTick();Check(open,"active drag is protected");idleMoveLoop=false;
   idleFixtureTime=430610;IdleState(true);idleFixtureTime=460609;IdleTick();Check(open,"release grants a full new timeout");
   idleFixtureTime=460610;var keptLeft=Left;var keptTop=Top;IdleTick();
   Check(!open&&!pinned&&parkedWings.Count==0&&activeWing<0&&thirdStrip==null&&idleDue<0&&Left==keptLeft&&Top==keptTop&&orb.Visibility==Visibility.Visible,"deadline closes the complete tree, retaining orb and location");
   Check(second.open&&second.idleDue==280000,"another open widget's time is independent");
   second.idleFixtureTime=280000;second.IdleTick();Check(!second.open,"other widget folds on its own deadline");
   revealMode=LensRevealMode.Hover;idleFixtureTime=500000;SetOpen(true);idleFixtureTime=530000;IdleTick();
   if(idleHoverAnchor.HasValue){var anchor=idleHoverAnchor.Value;idlePointer=anchor;IdleMove(anchor);Check(!open&&idleHoverAnchor.HasValue,"stationary pointer cannot reopen folded hover menu");IdleMove(new ScreenPoint{X=anchor.X+1,Y=anchor.Y});Check(!idleHoverAnchor.HasValue,"new pointer position releases hover latch");}
   File.WriteAllText(file+"-idle.txt","PASS: 29,999/30,000ms, actual movement vs stationary mouse, wheel, nested/parallel rings, drag/menu/settings, default/backup, independent clocks and hover latch.");
  }finally{second.Close();Links(0).Remove(marker);Links(1).Remove(other);parallelArcs=parallel;idleFixtureTime=null;autoFold=keep;revealMode=mode;idlePointer=point;idleHoverAnchor=null;Collapse();}
 }
 public void LiveIdleTest(string file){
  idleNativeTest=true;autoFold=true;revealMode=LensRevealMode.Click;Opacity=0;Left=-10000;Top=-10000;
  var loop=new DispatcherFrame();var end=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(31400)};
  try{
   Show();UpdateLayout();RevealOrbClicked();long start=IdleNow;double x=Left,y=Top;
   end.Tick+=(s,e)=>{end.Stop();loop.Continue=false;};end.Start();Dispatcher.PushFrame(loop);
   Check(!open&&!pinned&&!idleTimer.IsEnabled&&IsVisible&&Left==x&&Top==y&&phase==0,"actual dispatcher idle timer closes live offscreen native launcher after 30 seconds; orb remains visible");
   File.WriteAllText(file,"PASS: real DispatcherTimer, no injected inputs; after "+(IdleNow-start)+" ms native window still visible, orb stationary, all launcher rays folded.");
  }finally{end.Stop();Close();}
 }
}
}