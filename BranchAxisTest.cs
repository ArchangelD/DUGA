using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
namespace FrostLineLens {
sealed partial class LensWindow{
 internal void BranchAxisTest(string prefix,bool legacy=false){
  var old=(int[])layoutSize.Clone();var left=Left;var top=Top;
  try{
   Collapse();edgeTestArea=new Rect(-800,-610,1800,1200);testSidewaysSettings=true;
   SwitchSettings(true);items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   ClickCascade(SettingPage.View,4);ClickCascade(SettingPage.OrbStyle,PatternIndex);
   Check(cascade.Count==3,"View, Orb style and Reflection pattern open through clicking parent buttons");
   var report=new System.Collections.Generic.List<string>();var anchor=centers[4];var org=LayoutCenter;
   for(int i=0;i<cascade.Count;i++){
    var layer=cascade[i];var want=anchor-org;var actual=layer.Hub-anchor;
    Vector bisector=new Vector(0,0);foreach(var n in layer.Nodes){var ray=n.Center-layer.Hub;ray.Normalize();bisector+=ray;}double gap=Math.Abs(Vector.AngleBetween(want,bisector));report.Add(layer.Page+"  parent = "+want+"  measured deviation = "+gap.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+" deg");
    if(!legacy)Check(gap<.01&&Math.Abs(Vector.AngleBetween(want,actual))<.01,"ray continuation in actual landscape: "+layer.Page+" "+gap);
    if(i<2){org=layer.Hub;anchor=layer.Nodes[i==0?4:PatternIndex].Center;}
    RenderCascadeOpen(layer,RevealDuration);
   }
   RefreshCascade();ProtectLineGroups();AssertVisibleGroupsClear();Check(Left==left&&Top==top,"orb remains fixed");
   var nodes=cascade.SelectMany(l=>l.Nodes).Select(n=>n.Center).Concat(new[]{LayoutCenter}).ToArray();
   double x=nodes.Min(n=>n.X)-108,y=nodes.Min(n=>n.Y)-60,x2=nodes.Max(n=>n.X)+110,y2=nodes.Max(n=>n.Y)+62;
   var crop=new Rect(FrameX+x,FrameY+y,x2-x,y2-y);SaveSettingsPreview(prefix,"-angles",crop);
   if(!legacy)foreach(var bounds in new[]{new Rect(-700,-290,1600,790),new Rect(-330,-310,1100,820),new Rect(-310,-205,1100,720)}){
    GoToSettingsPage(SettingPage.Root);edgeTestArea=bounds;items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));ClickCascade(SettingPage.View,4);ClickCascade(SettingPage.OrbStyle,PatternIndex);
    var outside=cascade.SelectMany(l=>l.Nodes).Count(n=>!bounds.Contains(NodeBox(n.Center,16)));
    Check(outside==0,"all descendants fit even close to dual edges");
    report.Add("work area "+bounds+" out-of-bounds icons: "+outside+"; reach "+settingsEdgeFactor);
    ProtectLineGroups();AssertVisibleGroupsClear();
   }
   File.WriteAllLines(prefix+"-angles.txt",report);
  }finally{testSidewaysSettings=false;edgeTestArea=null;SwitchSettings(false);Collapse();Array.Copy(old,layoutSize,old.Length);}
 }
}
}