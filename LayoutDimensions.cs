using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;

namespace FrostLineLens {
sealed partial class LensWindow {
 static readonly int[] GeometryMin={40,30,55,12,1},GeometryMax={150,225,270,225,100},GeometryDefaults={54,40,67,14,50};
 static readonly string[] GeometryKeys={"orbSize","buttonSize","arcRadius","rayLength","wingGap"};
 static string[] GeometryNames {get{return new[]{ L10n.T("Размер шара","Orb size"),L10n.T("Размер ярлыков","Shortcut size"),L10n.T("Размах дуг","Arc spread"),L10n.T("Длина лучей","Ray length"),L10n.T("Отступ дуги","Nested arc gap"),L10n.T("Сбросить размеры","Reset sizes") };}}
 static readonly string[] GeometryGlyphs={
  "M12 3 A9 9 0 1 1 11.99 3", "M4 4 L11 4 11 11 4 11 Z M14 14 L20 14 20 20 14 20 Z",
  "M4 17 A9 9 0 0 1 20 17 M4 17 L3 13 M20 17 L21 13",
  "M4 17 L20 7 M16 6 L20 7 19 11 M8 18 L4 17 5 13","M3 9 A6 6 0 0 1 3 15 M21 9 A6 6 0 0 0 21 15 M6 12 L18 12 M8 10 L6 12 8 14 M16 10 L18 12 16 14","M20 11 A8 8 0 1 1 17 6 M21 4 L21 10 15 10"};
 readonly int[] layoutSize=(int[])GeometryDefaults.Clone();
 int orbDiameter {get{return layoutSize[0];}}
 readonly Point[] standardCenters={new Point(132,8.4),new Point(255.6,132),new Point(132,255.6),new Point(8.4,132),new Point(44.5147,44.5147),new Point(219.4853,44.5147),new Point(219.4853,219.4853),new Point(44.5147,219.4853)};
 Slider sizeSlider;
 readonly System.Windows.Threading.DispatcherTimer sizeSaveTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(240)};
 int sizeSelection=-1;
 bool sharedRayLength;
 bool updatingSizeSlider;
 static readonly Point LayoutCenter=new Point(W/2,H/2);
 static int SizePercent(int index,int value){
  return 1+(int)Math.Round(99.0*(value-GeometryMin[index])/(GeometryMax[index]-GeometryMin[index]));
 }
 static int SizeFromPercent(int index,int percent){
  return GeometryMin[index]+(int)Math.Round((percent-1.0)*(GeometryMax[index]-GeometryMin[index])/99);
 }
 int GetDimension(int i){return SizePercent(i,layoutSize[i]);}
 static bool ValidSize(int index,int value){return value>=GeometryMin[index]&&value<=GeometryMax[index];}
 internal static bool ValidLayoutDimensions(XElement root){
  var shared=(string)root.Attribute("sharedRayLength");if(shared!=null&&shared!="0"&&shared!="1")return false;
  for(int i=0;i<GeometryKeys.Length;i++){
   var raw=root.Attribute(GeometryKeys[i]);int value;
   if(raw!=null&&(!int.TryParse(raw.Value,out value)||!ValidSize(i,value)))return false;
  }
  return true;
 }
 void LoadLayoutDimensions(XElement root){
  sharedRayLength=(string)root.Attribute("sharedRayLength")=="1";
  for(int i=0;i<GeometryKeys.Length;i++){
   int val;layoutSize[i]=int.TryParse((string)root.Attribute(GeometryKeys[i]),out val)&&ValidSize(i,val)?val:GeometryDefaults[i];
  }
 }
 void StoreLayoutDimensions(XElement root){
  root.SetAttributeValue("sharedRayLength",sharedRayLength?"1":null);
  for(int i=0;i<GeometryKeys.Length;i++)root.SetAttributeValue(GeometryKeys[i],layoutSize[i]);
 }
 void InitSizeControls(){
  sizeSaveTimer.Tick+=(s,e)=>{sizeSaveTimer.Stop();SaveSettings();};
  sizeSlider=new Slider{Visibility=Visibility.Collapsed,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Background=Brushes.Transparent};
  Place(sizeSlider,87,122,90,20);Canvas.SetZIndex(sizeSlider,3);
  sizeSlider.ValueChanged+=(s,e)=>{if(!updatingSizeSlider&&sizeSelection>=0)CommitDimension(SizeFromPercent(sizeSelection,(int)sizeSlider.Value));};
  sizeSlider.PreviewMouseWheel+=(s,e)=>{if(sizeSelection>=0){sizeSlider.Value+=e.Delta>0?1:-1;e.Handled=true;}};
 }
 void UpdateSizeSlider(){
  if(sizeSlider==null)return;
  bool active=settingMode&&settingsPage==SettingPage.Geometry&&sizeSelection>=0;
  sizeSlider.Visibility=active?Visibility.Visible:Visibility.Collapsed;
  updatingSizeSlider=true;
  if(active){
   sizeSlider.Minimum=1;sizeSlider.Maximum=100;sizeSlider.Value=GetDimension(sizeSelection);
   sizeSlider.ToolTip=GeometryNames[sizeSelection]+": "+GetDimension(sizeSelection);
   System.Windows.Automation.AutomationProperties.SetName(sizeSlider,GeometryNames[sizeSelection]);
  }
  updatingSizeSlider=false;
 }
 void RefitSizeBranch(){
  if(!settingMode||settingsPage!=SettingPage.Geometry||cascade.Count==0)return;
  var layer=cascade[cascade.Count-1];
  if(layer.Page!=SettingPage.Geometry)return;
  TrimCascade(cascade.Count-1,false);
  AddCascadeLayer(SettingPage.Geometry,RevealDuration);
 }
 void HideSizeSlider(){if(sizeSlider!=null)sizeSlider.Visibility=Visibility.Collapsed;}
 void SelectDimension(int i){
  if(i>=layoutSize.Length){
   
   Array.Copy(GeometryDefaults,layoutSize,layoutSize.Length);ApplyLayoutDimensions();RefitSizeBranch();ReflowParkedSettings();RefitOpenedSettings(false);SaveSettings();
   sizeSelection=-1;RefreshCascade();
  }else sizeSelection=sizeSelection==i?-1:i;
  UpdateSizeSlider();QueueMask();
 }
 void CommitDimension(int value){
  if(!ValidSize(sizeSelection,value)||value==layoutSize[sizeSelection])return;
  if(sizeSelection==3)sharedRayLength=true;
  layoutSize[sizeSelection]=value;ApplyLayoutDimensions();RefitSizeBranch();ReflowParkedSettings();RefitOpenedSettings(false);RefreshCascade();sizeSlider.ToolTip=GeometryNames[sizeSelection]+": "+GetDimension(sizeSelection);QueueMask();
  if(!testMode){sizeSaveTimer.Stop();sizeSaveTimer.Start();}
 }
 static void SizeButton(Button button,Point point,double size){
  button.Width=button.Height=size;
  var grid=(Grid)button.Content;grid.Width=grid.Height=size;
  Canvas.SetLeft(button,point.X-size/2);Canvas.SetTop(button,point.Y-size/2);
 }
 static readonly Vector[] MainArcStarts={
  new Vector(-1,0), new Vector(1/Math.Sqrt(2),-1/Math.Sqrt(2)),
  new Vector(1,0), new Vector(-1/Math.Sqrt(2),1/Math.Sqrt(2))};
 PathGeometry LauncherLine(int i,double radius,double halfButton,out Point dot){
  int slot=SettingsRootSlot(i);
  var ray=standardCenters[slot]-LayoutCenter;ray.Normalize();
  var junction=LayoutCenter+ray*radius;
  dot=centers[i]-ray*(halfButton+3);
  var path=new StreamGeometry();
  using(var pen=path.Open()){
   if(slot<4){
    pen.BeginFigure(LayoutCenter+MainArcStarts[slot]*radius,false,false);
    pen.ArcTo(junction,new Size(radius,radius),0,false,SweepDirection.Clockwise,true,false);
    pen.LineTo(dot,true,false);
   }else{
    // Begin precisely on the circle. The outward control points cannot dip back inside.
    pen.BeginFigure(junction,false,false);
    var run=dot-junction;var normal=new Vector(-ray.Y,ray.X);
    double bend=(slot==4||slot==6?1:-1)*Math.Min(2.4,run.Length/10);
    pen.BezierTo(junction+run*.33+normal*bend,junction+run*.67+normal*bend,dot,true,false);
   }
  }
  return PathGeometry.CreateFromGeometry(path);
 }
 void ApplyLayoutDimensions(){
  if(orb==null||items[0]==null)return;
  SizeButton(orb,LayoutCenter,orbDiameter);
  bool preview=settingMode&&settingsPage==SettingPage.Geometry;
  SizeButton(settingDisk,LayoutCenter,orbDiameter+42);
  var previousAnchor=centers[7];
  int reach=layoutSize[3];
  var area=CascadeBounds();double size,radius;EffectiveRootGeometry(area,out size,out radius);
  double downward=Math.Max(0,orb.Width-54)/2;
  Canvas.SetTop(addQuick,162+downward);
  Canvas.SetTop(backQuick,189+(settingDisk.Width-96)/2);
  // A 45-degree step leaves enough room even when button size is large and rays are short.
  double minDistance=(size+8)/(2*Math.Sin(Math.PI/8));
  for(int i=0;i<items.Length;i++){
   var p=AdaptiveRootPoint(i,radius,size,settingMode?settingsEdgeFactor:launcherEdgeFactor,area);
   centers[i]=p;SizeButton(items[i],p,size);
   if(i<settingCaptions.Length&&settingCaptions[i]!=null){Canvas.SetLeft(settingCaptions[i],p.X-63);Canvas.SetTop(settingCaptions[i],p.Y+(i==0?-Math.Max(40,size/2+20):size/2+2));}
   var art=(Image)((Grid)items[i].Content).Children[2];
   art.Width=art.Height=22*size/40;
   var glyph=(System.Windows.Shapes.Path)((Grid)items[i].Content).Children[1];
   glyph.Width=glyph.Height=16*size/40;if(glyph.Tag is bool&&(bool)glyph.Tag)StylizeVirtualGlyph(glyph);
   Point dot;
   var geo=LauncherLine(i,radius,size/2,out dot);
   Point prev,tangent,at;geo.GetPointAtFractionLength(0,out prev,out tangent);
   double len=0;
   for(int k=1;k<=64;k++){geo.GetPointAtFractionLength(k/64.0,out at,out tangent);len+=(at-prev).Length;prev=at;}
   spans[i]=len/wires[i].StrokeThickness;
   geo.Transform=new TranslateTransform(FrameX,FrameY);
   wires[i].Width=FullW;wires[i].Height=FullH;Canvas.SetLeft(wires[i],-FrameX);Canvas.SetTop(wires[i],-FrameY);
   geo.Freeze();wires[i].Data=geo;
   wires[i].StrokeDashArray=new DoubleCollection{spans[i],spans[i]+2};
   Canvas.SetLeft(tips[i],dot.X-1.6);Canvas.SetTop(tips[i],dot.Y-1.6);
  }
   PlaceFavorites();
  if(preview)MoveSizeControls(centers[7]-previousAnchor);
  RenderMotion(phase,extraPhase);
 }
 static void TranslateSizeVisual(FrameworkElement el,Vector delta){
  if(el==null)return;
  Canvas.SetLeft(el,Canvas.GetLeft(el)+delta.X);Canvas.SetTop(el,Canvas.GetTop(el)+delta.Y);
 }
 void MoveSizeControls(Vector delta){
  if(delta.LengthSquared<.0001)return;
  var layer=cascade.Find(x=>x.Page==SettingPage.Geometry);
  if(layer==null)return;
  layer.Hub+=delta;
  foreach(var rail in layer.Rails)TranslateSizeVisual(rail.Path,delta);
  foreach(var n in layer.Nodes){
   n.Center+=delta;TranslateSizeVisual(n.Button,delta);TranslateSizeVisual(n.Label,delta);
   TranslateSizeVisual(n.Tip,delta);TranslateSizeVisual(n.Stem.Path,delta);
  }
 }
 void TestLiveArcGap(){
  var saved=(int[])layoutSize.Clone();var oldParallel=parallelArcs;
  try{
   Collapse();edgeTestArea=new Rect(-1000,-1000,2200,2200);parallelArcs=false;
   layoutSize[0]=SizeFromPercent(0,14);layoutSize[1]=SizeFromPercent(1,6);layoutSize[2]=SizeFromPercent(2,7);layoutSize[3]=SizeFromPercent(3,38);
   SwitchSettings(true);items[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   ClickCascade(SettingPage.Geometry,4);
   sizeSlider.Value=1;
   var near=cascade[0];var origin=centers[7];var axis=near.Axis;
   var a=((PathGeometry)near.Rails[0].Path.Data).Figures[0].StartPoint;
   sizeSlider.Value=100;
   var far=cascade[0];var b=((PathGeometry)far.Rails[0].Path.Data).Figures[0].StartPoint;
   Check(Vector.Multiply(b-a,axis)>55&&(centers[7]-origin).Length<.01&&(far.Axis-axis).Length<.001,"real gap slider moves the visible settings rail outward without moving its parent");
   AssertExteriorOnly(far);AssertVisibleGroupsClear();
   sizeSlider.Value=50;
   Check(Math.Abs((cascade[0].Hub-origin).Length-BranchOffset)<.01,"50 percent resets the original branch offset");
   sizeSlider.Value=100;GoToSettingsPage(SettingPage.View);
   ClickCascade(SettingPage.View,4);
   Check(Vector.Multiply(cascade[1].Hub-BranchParentForGapTest(cascade[0]),cascade[1].Axis)>=BranchOffset,"deep setting layer follows gap");
   AssertVisibleGroupsClear();
   }finally{SwitchSettings(false);Collapse();edgeTestArea=null;parallelArcs=oldParallel;Array.Copy(saved,layoutSize,saved.Length);ApplyLayoutDimensions();RefreshPage();}
 }
 Point BranchParentForGapTest(SettingLayer layer){return layer.Nodes[4].Center;}
 void TestLayoutDimensions(){
  TestLiveArcGap();
  layoutSize[0]=100;layoutSize[1]=150;layoutSize[2]=180;layoutSize[3]=150;ApplyLayoutDimensions();
  for(int i=0;i<centers.Length;i++)for(int j=0;j<i;j++)
   Check((centers[i]-centers[j]).Length>items[i].Width+20,"all eight maximum-size shortcuts have room at the new upper spread");
  Check(orb.Width==100&&items[0].Width==150&&centers[0].Y<0&&Canvas.GetTop(wires[0])==-FrameY,"launcher sizes change actual hit targets and leave room for the longer ray");
  Check(wires[0].Data.Bounds.Height>MainArcRadius,"radius and reach expand the rendered path");
  TestFlushLauncher(MainArcRadius+180-67);
  Check(ApplyNativeMask()&&NativeIncludes(new Point(W/2+48,H/2)),"enlarged sphere has an accurate Windows hit region");
  var sample=new XElement("lens");StoreLayoutDimensions(sample);
  Check(ValidLayoutDimensions(sample)&&(int)sample.Attribute("rayLength")==150&&(int)sample.Attribute("arcRadius")==180,"geometry stored and validated in a backup");
  sample.SetAttributeValue("arcRadius","999");
  Check(!ValidLayoutDimensions(sample),"invalid geometry is rejected");
  layoutSize[2]=55;layoutSize[3]=12;ApplyLayoutDimensions();
  for(int i=0;i<centers.Length;i++)for(int j=0;j<i;j++)
   Check((centers[i]-centers[j]).Length>=158-.01,"150-size shortcuts do not overlap at minimum spread or ray length");
  Check(Canvas.GetTop(addQuick)>LayoutCenter.Y+orb.Width/2,"large sphere does not overlap quick controls");
  Check(!ValidSize(0,151)&&!ValidSize(1,226)&&!ValidSize(3,226)&&ValidSize(2,270)&&!ValidSize(2,271),"maxima validated");
  var tall=FitWingArc(centers[0],0,1,CascadeBounds());
  Check(tall.IconSize==150,"one nested icon reaches 150 when room exists");
  var dense=FitWingArc(centers[0],0,15,new Rect(0,-300,900,760));
  for(int i=1;i<15;i++)Check((dense.Icon(i)-dense.Icon(i-1)).Length>=dense.IconSize+8-.01,"large nested icons have spacing even on dense arcs");
  // Drive the same controls the user uses and verify the actual launcher after closing settings.
  SwitchSettings(true);
  items[3].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(cascade.Count==1&&settingsPage==SettingPage.Position&&cascade[0].Nodes.Length==2,"position exposes corner and center");
  ClickCascade(SettingPage.Position,1);
  Check(settingsPage==SettingPage.Root&&DisplayCenter(new System.Drawing.Rectangle(-1920,-120,1920,1080))==new Point(-960,420),"center uses the active display, including negative origins");
  items[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  ClickCascade(SettingPage.Geometry,0);CommitDimension(90);
  Check(settingDisk.Width==132&&orb.Width==90&&((Grid)orb.Content).Width==90,"slider changes both sphere visuals live");
  ClickCascade(SettingPage.Geometry,1);Check(sizeSlider.Maximum==100,"shortcut maximum");CommitDimension(142);
  ClickCascade(SettingPage.Geometry,2);Check(sizeSlider.Maximum==100,"arc maximum");CommitDimension(170);
  ClickCascade(SettingPage.Geometry,3);Check(sizeSlider.Maximum==100,"ray maximum");CommitDimension(145);
  ClickCascade(SettingPage.Geometry,4);Check(sizeSelection==4&&sizeSlider.Maximum==100,"arc gap slider is available in Sizes");CommitDimension(77);Check(GetDimension(4)==77,"arc gap slider accepts a percentage");
  var previewTop=centers[0].Y;
  SettingsBack();Check(settingDisk.Width==132&&items[0].Width==142&&centers[0].Y==previewTop,"settings root retains the chosen dimensions");
  SettingsBack();SetOpen(true);
  frame.Measure(new Size(FullW,FullH));frame.Arrange(new Rect(0,0,FullW,FullH));frame.UpdateLayout();
  Check(!settingMode&&orb.Visibility==Visibility.Visible&&settingDisk.Visibility==Visibility.Collapsed&&Math.Abs(((Grid)orb.Content).RenderSize.Width-90)<.01&&items[0].Width==142,"real launcher sphere and shortcut render at chosen size");
  Check(ApplyNativeMask()&&NativeIncludes(new Point(W/2+43,H/2))&&NativeIncludes(centers[0]),"launcher mask follows live geometry after leaving settings");
  var persisted=new XElement("lens");StoreLayoutDimensions(persisted);Array.Copy(GeometryDefaults,layoutSize,layoutSize.Length);LoadLayoutDimensions(XElement.Parse(persisted.ToString()));ApplyLayoutDimensions();
  Check(orb.Width==90&&items[0].Width==142&&layoutSize[2]==170&&layoutSize[3]==145,"all four dimensions survive a saved XML round trip");
  TestLargeSizeSliders();
  SetOpen(false);
  LoadLayoutDimensions(new XElement("lens"));ApplyLayoutDimensions();
  Check(items[0].Width==40&&orb.Width==54&&centers[0]==standardCenters[0],"default exact geometry is restored");
  TestFlushLauncher(MainArcRadius);
 }
 void TestLargeSizeSliders(){
  SwitchSettings(true);items[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  var old=new[]{100,150,180,150};
  for(int i=0;i<4;i++){
   ClickCascade(SettingPage.Geometry,i);
   Check(sizeSlider.Minimum==1&&sizeSlider.Maximum==100&&SizeFromPercent(i,1)==GeometryMin[i],"all four sliders use 1–100 with the existing minimum");
   sizeSlider.Value=100;
   Check(layoutSize[i]==old[i]*3/2&&GetDimension(i)==100,"100 really increases the previous maximum by half");
  }
  Check(orb.Width==150&&settingDisk.Width==192&&items[0].Width==225,"maximum really changes all live window controls");
  for(int i=0;i<centers.Length;i++)for(int j=0;j<i;j++)
   Check((centers[i]-centers[j]).Length>=233-.01,"large shortcuts remain separated on all eight rays");
  TestFlushLauncher(MainArcRadius+270-67);
  var max=new XElement("lens");StoreLayoutDimensions(max);
  Check(ValidLayoutDimensions(max)&&(int)max.Attribute("arcRadius")==270&&(int)max.Attribute("rayLength")==225,"maximum saves with exact internal geometry");
  SettingsBack();SettingsBack();SetOpen(true);
  Check(orb.Width==150&&items[0].Width==225&&ApplyNativeMask()&&NativeIncludes(new Point(W/2+68,H/2)),"maximum survives transition back to main launcher and native hit region");
 }
 void TestLauncherRayLength(string file){
  var keep=(int[])layoutSize.Clone();
  bool oldBackground=iconBackground;
  // This is the size combination from the reported screenshot, not a copied user profile.
  layoutSize[0]=60;layoutSize[1]=49;layoutSize[2]=111;layoutSize[3]=14;
  ApplyLayoutDimensions();
  double radius=MainArcRadius+111-67;
  for(int i=0;i<8;i++){
   var path=(PathGeometry)wires[i].Data;Point end,tangent;
   path.GetPointAtFractionLength(1,out end,out tangent);
   end-=new Vector(FrameX,FrameY);
   var endpoint=(end-LayoutCenter).Length;var ray=centers[i]-LayoutCenter;ray.Normalize();
   Check(Math.Abs(endpoint-radius-34)<.2,"full outside ray length kept in screenshot setup: "+i);
   Check((end-(centers[i]-ray*(items[i].Width/2+3))).Length<.05,"ray endpoint follows its icon: "+i);
   if(i<4){
    var join=path.Figures[0].Segments[0] as ArcSegment;
    // The path geometry is transformed separately; here the segment endpoint is in canvas coords.
    Check(join!=null&&(join.Point-(LayoutCenter+ray*radius)).Length<.05,"cardinal ray starts exactly at the arc joint: "+i);
   }
  }
  TestFlushLauncher(radius);
  SetOpen(true);SetIconBackground(false);
  SaveSettingsPreview(file,"-RayLength",new Rect(FrameX+W/2-245,FrameY+H/2-235,490,470));
  SetIconBackground(oldBackground);Collapse();Array.Copy(keep,layoutSize,keep.Length);ApplyLayoutDimensions();
 }
 void TestFlushLauncher(double radius){
  for(int i=4;i<8;i++){
   for(int j=0;j<=32;j++){
    Point at,tangent;((PathGeometry)wires[i].Data).GetPointAtFractionLength(j/32.0,out at,out tangent);
    if(wires[i].Width==FullW)at-=new Vector(FrameX,FrameY);
    double distance=(at-LayoutCenter).Length;
    Check(j==0?Math.Abs(distance-radius)<.05:distance>=radius-.05,"diagonal ray meets the ring without an inward tail");
   }
  }
 }
}}
