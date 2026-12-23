using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Xml.Linq;

namespace FrostLineLens {
sealed partial class LensWindow {
 enum WingMotionStyle { Standard, Wave, Fan, Glass }
 WingMotionStyle motionStyle;
 static string[] MotionStyleNames {get{return new[]{
  L10n.T("Стандартная","Standard"),L10n.T("Световая волна","Light wave"),
  L10n.T("Веер","Fan"),L10n.T("Матовое раскрытие","Frosted reveal")};}}
 bool UseCustomWingMotion {get{return motionStyle!=WingMotionStyle.Standard&&!testMode&&SystemParameters.ClientAreaAnimation;}}
 void LoadMotionStyle(XElement root){
  int value;motionStyle=int.TryParse((string)root.Attribute("motionStyle"),out value)&&value>=0&&value<=3?(WingMotionStyle)value:WingMotionStyle.Standard;
 }
 void StoreMotionStyle(XElement root){if(motionStyle!=WingMotionStyle.Standard)root.SetAttributeValue("motionStyle",(int)motionStyle);}
 sealed class WingOpening {
  public WingStrip Strip;public Point Parent;public WingMotionStyle Style;
  public readonly Stopwatch Clock=Stopwatch.StartNew();
 }
 readonly List<WingOpening> wingOpenings=new List<WingOpening>();
 void StartWingOpening(WingStrip strip,Point parent){
  var state=new WingOpening{Strip=strip,Parent=parent,Style=motionStyle};
  if(wingOpenings.Count==0)CompositionTarget.Rendering+=OnWingOpening;
  wingOpenings.Add(state);RenderWingOpening(strip,state.Style,parent,0);QueueMask();
 }
 void OnWingOpening(object sender,EventArgs e){
  for(int i=wingOpenings.Count-1;i>=0;i--){
   var state=wingOpenings[i];
   double time=state.Style==WingMotionStyle.Wave?350:state.Style==WingMotionStyle.Fan?320:260;
   double p=Clamp(state.Clock.Elapsed.TotalMilliseconds/time);
   RenderWingOpening(state.Strip,state.Style,state.Parent,p);
   if(p>=1)wingOpenings.RemoveAt(i);
  }
  if(wingOpenings.Count==0)CompositionTarget.Rendering-=OnWingOpening;
  QueueMask();
 }
 void FinishWingOpening(WingStrip strip){
  if(strip==null)return;
  for(int i=wingOpenings.Count-1;i>=0;i--){
   var state=wingOpenings[i];if(state.Strip!=strip)continue;
   RenderWingOpening(strip,state.Style,state.Parent,1);wingOpenings.RemoveAt(i);
  }
  if(wingOpenings.Count==0)CompositionTarget.Rendering-=OnWingOpening;
 }
 void StopAllWingOpenings(bool settle=true){
  if(settle)foreach(var state in wingOpenings)RenderWingOpening(state.Strip,state.Style,state.Parent,1);
  wingOpenings.Clear();CompositionTarget.Rendering-=OnWingOpening;
 }
 static double MotionAngle(Vector axis,Vector ray){
  return Math.Atan2(Vector.CrossProduct(axis,ray),Vector.Multiply(axis,ray))*180/Math.PI;
 }
 void RenderWingOpening(WingStrip strip,WingMotionStyle style,Point parent,double p){
  if(strip==null||strip.Rails==null||style==WingMotionStyle.Standard)return;
  var arc=strip.Arc;bool fan=style==WingMotionStyle.Fan,wave=style==WingMotionStyle.Wave,glass=style==WingMotionStyle.Glass;
  double q=Ease(Clamp(p)),s=glass?.82+.18*q:fan?.84+.16*q:1;
  Point center=glass?parent+(arc.Center-parent)*s:arc.Center;
  double radius=arc.Radius*s,orbit=glass?arc.Orbit*s:fan?radius+(arc.Orbit-arc.Radius)*(.80+.20*q):arc.Orbit;
  double left=MotionAngle(arc.Axis,arc.Start-arc.Center),right=MotionAngle(arc.Axis,arc.End-arc.Center);
  double span=Math.Max(1,Math.Max(Math.Abs(left),Math.Abs(right)));
  double sweep=wave?Ease(Clamp(p/.56)):fan?q:1;
  for(int i=0;i<strip.Rails.Length;i++){
   var rail=strip.Rails[i];double angle=(i==0?left:right)*sweep;
   var from=center+arc.Axis*radius;var to=center+Rotate(arc.Axis,angle)*radius;
   var fig=new PathFigure{StartPoint=from};
   fig.Segments.Add(new ArcSegment(to,new Size(radius,radius),0,false,i==0?SweepDirection.Counterclockwise:SweepDirection.Clockwise,true));
   rail.Path.Data=new PathGeometry(new[]{fig}){Transform=new TranslateTransform(FrameX,FrameY)};
   rail.Path.StrokeDashOffset=0;
   rail.Path.Opacity=rail.Level*(glass?q:Clamp(p*9));
  }
  foreach(var pair in strip.Cells){
   var cell=pair.Value;double local=pair.Key-strip.Offset;
   var finalRay=arc.Ray(local);
   double angle=MotionAngle(arc.Axis,finalRay);
   var ray=fan?Rotate(arc.Axis,angle*q):finalRay;
   double arrival=Math.Abs(angle)/span;
   double atRail=.56*(1-Math.Pow(Math.Max(0,1-arrival),1/2.4));
   double lit=wave?Ease(Clamp((p-atRail-.20)/.20)):glass?Clamp(p*1.25):Ease(Clamp((p-.05-.12*arrival)/.83));
   double stem=wave?Ease(Clamp((p-atRail)/.23)):1;
   double size=arc.IconSize,edge=Clamp(1-Math.Max(-local,local-(arc.Count-1))/.74);
   Point start=center+ray*radius,at=center+ray*orbit;
   double tipRadius=Math.Max(radius,orbit-size/2*(glass?s:1)-1);
   Point end=center+ray*(radius+(tipRadius-radius)*stem);
   cell.Figure.StartPoint=start;cell.Segment.Point=end;
   cell.Stem.StrokeDashOffset=0;cell.Stem.Opacity=cell.Ink*edge*(wave?Clamp(stem*3):q);
   Canvas.SetLeft(cell.Button,at.X-size/2);Canvas.SetTop(cell.Button,at.Y-size/2);
   Canvas.SetLeft(cell.Tip,end.X-1.6);Canvas.SetTop(cell.Tip,end.Y-1.6);
   cell.Button.Opacity=edge*lit;cell.Tip.Opacity=edge*(wave?Clamp((stem-.78)/.22):lit);
   cell.Button.IsHitTestVisible=p>=1&&edge>.74;cell.Button.IsTabStop=cell.Button.IsHitTestVisible;
   if(glass&&p<1){
    var blur=cell.Button.Effect as BlurEffect;
    if(blur==null){blur=new BlurEffect{RenderingBias=RenderingBias.Performance};cell.Button.Effect=blur;}
    blur.Radius=3.0*(1-q);
    cell.Button.RenderTransformOrigin=new Point(.5,.5);
    var scale=cell.Button.RenderTransform as ScaleTransform;
    if(scale==null){scale=new ScaleTransform();cell.Button.RenderTransform=scale;}
    scale.ScaleX=scale.ScaleY=s;
   }else if(p>=1){
    cell.Button.Effect=null;cell.Button.RenderTransform=Transform.Identity;cell.Opening=false;
   }
  }
 }
 void TestMotionStyles(string file){
  var prior=motionStyle;var priorParallel=parallelArcs;
  var list=Links(0);var saved=list.ToArray();
  try{
   LoadMotionStyle(new XElement("lens"));Check(motionStyle==WingMotionStyle.Standard,"old profiles keep the standard animation");
   LoadMotionStyle(new XElement("lens",new XAttribute("motionStyle","9")));Check(motionStyle==WingMotionStyle.Standard,"invalid style falls back to standard");
   SwitchSettings(true);items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   ClickCascade(SettingPage.View,7);ClickCascade(SettingPage.Reveal,5);
   Check(settingsPage==SettingPage.MotionStyle&&cascade[cascade.Count-1].Nodes.Length==4,"four motion choices appear under Reveal");
   for(int i=0;i<4;i++){
    ClickCascade(SettingPage.MotionStyle,i);
    Check((int)motionStyle==i,"selected animation style changes");
    var x=BackupCodec.Stamp(StateDoc());LoadMotionStyle(x);
    Check((int)motionStyle==i,"motion style round-trips through backup");
   }
   var viewport=new Rect(LayoutCenter.X-220,LayoutCenter.Y-220,440,440);
   foreach(var layer in ShownSettings())foreach(var n in layer.Nodes)viewport.Union(BranchNodeBounds(n.Center,n.Center-layer.Hub,17,true));
   viewport.Inflate(14,14);viewport.Offset(FrameX,FrameY);SaveSettingsPreview(file,"-MotionStyles",viewport);
   SettingsBack();Check(settingsPage==SettingPage.Reveal,"back returns from animation to reveal");SettingsBack();Check(settingsPage==SettingPage.View,"back returns from reveal to appearance");
   SwitchSettings(false);Collapse();SetOpen(true);parallelArcs=false;
   list.Clear();var branch=new Branch("Camera","notepad.exe");
   for(int i=0;i<16;i++)branch.Children.Add(new Branch("Nested "+i,"notepad.exe"));
   list.Add(branch);for(int i=0;i<15;i++)list.Add(new Branch("Motion sample "+i,"explorer.exe"));
   ShowWing(0);var strip=wingStrip;
   ShowThirdWing(0,branch);var third=thirdStrip;
   Check(third!=null,"third ring fixture is open");
   foreach(var target in new[]{strip,third}){
    var cell=target.Cells[0].Button;double left=Canvas.GetLeft(cell),top=Canvas.GetTop(cell);
    for(int i=1;i<=3;i++){
     var style=(WingMotionStyle)i;var anchor=target==strip?centers[0]:thirdAnchor;
     RenderWingOpening(target,style,anchor,0);
     Check(cell.Opacity==0&&!cell.IsHitTestVisible,"no early icon or invisible click");
     RenderWingOpening(target,style,anchor,.42);
     if(style==WingMotionStyle.Fan)Check(Math.Abs(Canvas.GetLeft(cell)-left)+Math.Abs(Canvas.GetTop(cell)-top)>1,"fan moves the icon visibly");
     if(style==WingMotionStyle.Glass)Check(cell.Effect is BlurEffect,"glass uses temporary blur");
     RenderWingOpening(target,style,anchor,1);
     Check(Math.Abs(Canvas.GetLeft(cell)-left)+Math.Abs(Canvas.GetTop(cell)-top)<.01&&cell.Opacity==1&&cell.Effect==null&&cell.IsHitTestVisible,"all styles settle precisely at final position");
     Check(ApplyNativeMask(),"final native window region remains valid");
    }
   }
   Check(wingOpenings.Count==0,"no lingering custom motion");
   var report=new System.Text.StringBuilder();
   report.AppendLine("CPU geometry + native input region; synthetic shortcuts, not GPU rendering FPS.");
   report.AppendLine("Second ring="+strip.Cells.Count+" Third ring="+third.Cells.Count);
   for(int mode=1;mode<=3;mode++){
    var watch=Stopwatch.StartNew();double peak=0;
    for(int frame=0;frame<24;frame++){
     double start=watch.Elapsed.TotalMilliseconds,pct=frame/23.0;
     RenderWingOpening(strip,(WingMotionStyle)mode,centers[0],pct);
     RenderWingOpening(third,(WingMotionStyle)mode,thirdAnchor,pct);
     Check(ApplyNativeMask(),"animated native region valid");
     peak=Math.Max(peak,watch.Elapsed.TotalMilliseconds-start);
    }
    report.AppendLine(((WingMotionStyle)mode)+" average ms "+(watch.Elapsed.TotalMilliseconds/24).ToString("F2")+" max ms "+peak.ToString("F2"));
   }
   System.IO.File.WriteAllText(file+"-motion-timing.txt",report.ToString());
  }finally{Collapse();list.Clear();list.AddRange(saved);parallelArcs=priorParallel;motionStyle=prior;RefreshPage();}
 }
}}
