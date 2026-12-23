using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
namespace FrostLineLens {
sealed partial class LensWindow{
 internal void BranchAxisTest(string prefix,bool legacy=false){
  var old=(int[])layoutSize.Clone();var left=Left;var top=Top;var oldShared=sharedRayLength;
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
    GoToSettingsPage(SettingPage.Root);edgeTestArea=bounds;ApplyLayoutDimensions();RefitOpenedSettings(true);RefreshCascade();items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));ClickCascade(SettingPage.View,4);ClickCascade(SettingPage.OrbStyle,PatternIndex);
    var outside=cascade.SelectMany(l=>l.Nodes).Count(n=>!bounds.Contains(NodeBox(n.Center,16)));
    Check(outside==0,"all descendants fit even close to dual edges");
    report.Add("work area "+bounds+" out-of-bounds icons: "+outside+"; reach "+settingsEdgeFactor);
    ProtectLineGroups();AssertVisibleGroupsClear();
   }
   if(!legacy){
    // Reproduce the large, independent-short-ray layout from the reported
    // Windows screenshot, with the work area constrained by the real frame.
    GoToSettingsPage(SettingPage.Root);
    layoutSize[0]=126;layoutSize[1]=94;layoutSize[2]=170;layoutSize[3]=122;layoutSize[4]=50;sharedRayLength=false;
    edgeTestArea=new Rect(-FrameX+6,-320,FullW-12,900);
    ApplyLayoutDimensions();RefitOpenedSettings(true);RefreshCascade();
    items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));ClickCascade(SettingPage.View,7);
    var parent=cascade.Last();var rootBefore=centers.ToArray();var prior=cascade.SelectMany(l=>l.Nodes).ToArray();var priorCenters=prior.Select(n=>n.Center).ToArray();
    ClickCascade(SettingPage.Reveal,5);
    var leaf=cascade.Last();var chosen=parent.Nodes[5].Center;var ray=chosen-parent.Hub;
    var bisector=new Vector(0,0);foreach(var n in leaf.Nodes){var v=n.Center-leaf.Hub;v.Normalize();bisector+=v;}
    double sector=Math.Abs(Vector.AngleBetween(ray,bisector)),hub=Math.Abs(Vector.AngleBetween(ray,leaf.Hub-chosen));
    Check(sector<.01&&hub<.01,"large outward diagonal follows actual parent stem without bending at artificial frame edge");
    foreach(var l in cascade)RenderCascadeOpen(l,RevealDuration);
    Check(leaf.Nodes.All(n=>n.Label.Visibility==Visibility.Visible&&n.Label.TextTrimming==TextTrimming.None),"large outward diagonal keeps all full captions");
    Check(rootBefore.SequenceEqual(centers)&&prior.Select(n=>n.Center).SequenceEqual(priorCenters),"large outward diagonal preserves existing root and ancestors");
    AssertVisibleGroupsClear();
    report.Add("large screenshot fixture sector/hub delta="+sector.ToString("F4")+"/"+hub.ToString("F4")+"; full captions="+leaf.Nodes.Length);
   }
   File.WriteAllLines(prefix+"-angles.txt",report);
  }finally{sharedRayLength=oldShared;testSidewaysSettings=false;edgeTestArea=null;SwitchSettings(false);Collapse();Array.Copy(old,layoutSize,old.Length);ApplyLayoutDimensions();}
 }
}
}