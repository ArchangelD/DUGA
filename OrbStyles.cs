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
 enum OrbStyle { Graphite, Eclipse, Frosted, Glossy, BlackOpal, SmokedGlass, ChromaticHalo, SoftLight }
 OrbStyle orbStyle;
 const int ReflectionIndex=(int)OrbStyle.SoftLight+1;
 string[] OrbStyleNames {get{return new[]{ L10n.T("Графит","Graphite"),L10n.T("Затмение","Eclipse"),L10n.T("Матовое стекло","Frosted glass"),L10n.T("Глянцевое стекло","Glossy glass"),L10n.T("Чёрный опал","Black opal"),L10n.T("Дымчатое жидкое стекло","Smoked liquid glass"),L10n.T("Хроматический ореол","Chromatic halo"),L10n.T("Мягкий свет","Soft light"),(wallpaperReflections?L10n.T("Блики от обоев: вкл.","Wallpaper reflections: on"):L10n.T("Блики от обоев: выкл.","Wallpaper reflections: off")),L10n.T("Рисунок бликов","Reflection pattern"),(liveReflections?L10n.T("Живые отражения: вкл.","Live reflections: on"):L10n.T("Живые отражения: выкл.","Live reflections: off")),L10n.T("Сбросить цвет","Reset color") };}}
 const string OrbStyleGlyph="M12 3 A9 9 0 1 1 11.99 3 M12 3 A9 9 0 0 0 5 17";
 void LoadOrbStyle(XElement root){
  ReadPattern(root);liveReflections=(string)root.Attribute("liveReflections")=="1";wallpaperReflections=(string)root.Attribute("wallpaperReflections")!="0";
  int value;orbStyle=int.TryParse((string)root.Attribute("orbStyle"),out value)&&value>=0&&value<=(int)OrbStyle.SoftLight?(OrbStyle)value:OrbStyle.Graphite;
 }
 void StoreOrbStyle(XElement root){
  StorePattern(root);if(liveReflections)root.SetAttributeValue("liveReflections","1");if(!wallpaperReflections)root.SetAttributeValue("wallpaperReflections","0");
  if(orbStyle!=OrbStyle.Graphite)root.SetAttributeValue("orbStyle",(int)orbStyle);
 }
 void SelectOrbStyle(int index){
  if(index<0||index>=OrbStyleNames.Length)return;
  if(index==PatternIndex){GoToSettingsPage(settingsPage==SettingPage.ReflectionPattern?SettingPage.OrbStyle:SettingPage.ReflectionPattern);return;}
  if(index==PatternIndex+1){liveReflections=!liveReflections;SyncLight();}
  else if(index==ReflectionIndex){wallpaperReflections=!wallpaperReflections;SyncLight();}
  else if(index==OrbStyleNames.Length-1){SetOrbTint(null);}
  else SelectMaterial((OrbStyle)index);
  SyncLight();RefreshCascade();SaveSettings();
 }
 static Brush OrbGradient(Point from,Point to,params object[] stops){
  var g=new LinearGradientBrush{StartPoint=from,EndPoint=to};
  for(int i=0;i<stops.Length;i+=2)g.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString((string)stops[i]),(double)stops[i+1]));
  g.Freeze();return g;
 }
 void ApplyOrbSurface(Grid grid,Color? tint){
  var body=(Ellipse)grid.Children[0];var frame=(Ellipse)grid.Children[1];var face=(Ellipse)grid.Children[2];var light=(Ellipse)grid.Children[3];
  grid.Tag=(int)orbStyle>=(int)OrbStyle.Glossy?new GlossySurface(orbStyle,tint):null;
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
  var reflection=(LightLayer)grid.Children[5];reflection.ManualTint=tint.HasValue;reflection.BaseTint=tint;reflection.Finish=orbStyle;
  if(!Reflective||!wallpaperReflections)reflection.Paint(false,Colors.Black,Colors.Black,new Vector());
  UpdateOrbSample(grid,true);
 }
 // Native vector glass: same 3x sample cache as all other styles, independent of display DPI.
 sealed class GlossySurface{
  internal readonly Color? Tint;
  internal readonly OrbStyle Style;
  internal GlossySurface(OrbStyle style,Color? tint){Style=style;Tint=tint;}
 }
 static Brush GlassReflection(double x,double y,double rx,double ry,params object[] stops){
  var g=new RadialGradientBrush{Center=new Point(x,y),GradientOrigin=new Point(x,y),RadiusX=rx,RadiusY=ry,RelativeTransform=new RotateTransform(45,x,y)};
  for(int i=0;i<stops.Length;i+=2)g.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString((string)stops[i]),(double)stops[i+1]));
  g.Freeze();return g;
 }
 static void DrawGlossyGlass(DrawingContext dc,double w,double h,Color? tint){
  dc.PushTransform(new ScaleTransform(w/1000,h/1000));
  var c=new Point(500,500);var a=new Point(.02,.04);var b=new Point(.98,.96);
  dc.DrawEllipse(OrbGradient(a,b,"#6F879D",0.0,"#CADFF7",.18,"#3B4958",.40,"#26303D",.61,"#95B5D2",.89,"#D8E9FC",1.0),null,c,498,498);
  dc.DrawEllipse(OrbGradient(a,b,"#ECF7FF",0.0,"#9DB9D8",.18,"#354554",.38,"#1A222D",.6,"#536C85",.81,"#D0E6FA",1.0),null,c,495,495);
  dc.DrawEllipse(OrbGradient(a,b,"#273B50",0.0,"#141D2A",.31,"#080B11",.62,"#293B4D",1.0),null,c,486,486);
  dc.DrawEllipse(OrbGradient(a,b,Tint("#3D5067",tint,.38),0.0,Tint("#263346",tint,.32),.25,Tint("#111722",tint,.2),.53,"#07090D",.76,Tint("#17222F",tint,.25),1.0),null,c,474,474);
  dc.PushClip(new EllipseGeometry(c,474,474));
  dc.DrawEllipse(Shade(.24,.22,.85,"#454F6B90",0.0,"#233D526E",.48,"#0031445A",1.0),null,c,474,474);
  // Soft lower-right studio reflection, not a second glossy button or animation.
  dc.DrawEllipse(GlassReflection(.83,.82,.13,.34,"#CC9BBDE1",0.0,"#8C6D92B7",.27,"#38516D8A",.58,"#00212F43",1.0),null,c,474,474);
  // A shaped glass reflection follows the curvature of the dome; the smooth fade leaves the center dark.
  var shine=Geometry.Parse("M 58,555 C 14,420 57,233 196,112 C 312,10 477,9 552,33 C 613,52 625,95 594,129 C 556,169 422,187 311,275 C 221,346 137,455 92,555 C 80,578 65,577 58,555 Z");
  dc.DrawGeometry(OrbGradient(new Point(.15,.06),new Point(.75,.94),"#90A7C9F0",0.0,"#526E92B9",.31,"#213E516E",.66,"#00212F43",1.0),null,shine);
  dc.DrawGeometry(GlassReflection(.32,.26,.23,.57,"#FFFFFCF8",0.0,"#E4E2F8FF",.14,"#A6B4DFFF",.33,"#597FAAD6",.60,"#007FAAD6",1.0),null,shine);
  dc.Pop();
  dc.DrawEllipse(null,new Pen(OrbGradient(a,b,"#D0FFFFFF",0.0,"#F0E9F7FF",.18,"#435A7794",.41,"#15435668",.62,"#A5C6E0FB",.84,"#F0EFFFFF",1.0),2.8),c,495,495);
  dc.DrawEllipse(null,new Pen(OrbGradient(a,b,"#8CD4E7FD",0.0,"#21354A64",.33,"#53000000",.58,"#86BDD5EE",1.0),2),c,487,487);
  dc.Pop();
 }
 const int OrbSamples=3;
 // Prefer 4x for normal/large UI; cap the expensive cached source at 2.25 M samples.
 static int OrbSampleDensity(double physicalW,double physicalH){
  double area=Math.Max(1,physicalW*physicalH);
  for(int n=4;n>1;n--)if(area*n*n<=2250000)return n;
  return 1;
 }
 // Dither at the physical pixel scale so the supersampling reduction does not erase it.
 // Smooth only neighboring levels of the same opacity; preserve the specular edge, rim and transparency.
 static uint OrbNoise(int x,int y){
  unchecked{
   uint h=(uint)x*0x9E3779B9u+(uint)y*0x85EBCA6Bu+0xC2B2AE35u;
   h^=h>>16;h*=0x7FEB352Du;h^=h>>15;h*=0x846CA68Bu;return h^(h>>16);
  }
 }
 static bool NearOrbColor(byte[] pixels,int i,int j){
  return pixels[i+3]==pixels[j+3]&&Math.Abs(pixels[i]-pixels[j])<=4&&
   Math.Abs(pixels[i+1]-pixels[j+1])<=4&&Math.Abs(pixels[i+2]-pixels[j+2])<=4;
 }
 static byte[] DebandOrbPixels(byte[] source,int width,int height,int density=OrbSamples){
  int stride=width*4,reach=density*2;
  var result=(byte[])source.Clone();
  // Cache physical-pixel dither values; no hashing or fractional division per subpixel.
  int dw=(width+density-1)/density,dh=(height+density-1)/density;
  var grainMap=new double[dw*dh];
  for(int v=0;v<dh;v++)for(int u=0;u<dw;u++){uint n=OrbNoise(u,v);grainMap[v*dw+u]=(((n&255)+((n>>8)&255))/255.0-1.0)*2.8/255.0;}
  for(int y=0;y<height;y++)for(int x=0;x<width;x++){
   int i=y*stride+x*4,alpha=source[i+3];
   if(alpha==0)continue;
   double grain=grainMap[(y/density)*dw+x/density]*alpha;
   int b=source[i]*4,g=source[i+1]*4,r=source[i+2]*4,n=4;
   if(x>=reach&&NearOrbColor(source,i,i-reach*4)){int j=i-reach*4;b+=source[j];g+=source[j+1];r+=source[j+2];n++;}
   if(x+reach<width&&NearOrbColor(source,i,i+reach*4)){int j=i+reach*4;b+=source[j];g+=source[j+1];r+=source[j+2];n++;}
   if(y>=reach&&NearOrbColor(source,i,i-reach*stride)){int j=i-reach*stride;b+=source[j];g+=source[j+1];r+=source[j+2];n++;}
   if(y+reach<height&&NearOrbColor(source,i,i+reach*stride)){int j=i+reach*stride;b+=source[j];g+=source[j+1];r+=source[j+2];n++;}
   result[i]=(byte)Math.Max(0,Math.Min(alpha,(int)Math.Round(b/(double)n+grain)));
   result[i+1]=(byte)Math.Max(0,Math.Min(alpha,(int)Math.Round(g/(double)n+grain)));
   result[i+2]=(byte)Math.Max(0,Math.Min(alpha,(int)Math.Round(r/(double)n+grain)));
  }
  return result;
 }
 static BitmapSource DebandOrb(BitmapSource bitmap,bool legacyEdge=false,int density=OrbSamples){
  int w=bitmap.PixelWidth,h=bitmap.PixelHeight,stride=w*4;
  var input=new byte[stride*h];bitmap.CopyPixels(input,stride,0);
  var pixels=DebandOrbPixels(input,w,h,density);if(!legacyEdge)pixels=OrbContour(pixels,w,h,density);
  var output=BitmapSource.Create(w,h,bitmap.DpiX,bitmap.DpiY,PixelFormats.Pbgra32,null,pixels,stride);
  output.Freeze();return output;
 }
 void TestOrbDebanding(){
  const int w=90,h=90;var source=new byte[w*h*4];
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){
   int i=(y*w+x)*4;
   if(x<3)continue;
   source[i]=source[i+1]=source[i+2]=(byte)(42+x/30);
   source[i+3]=255;
  }
  var a=DebandOrbPixels(source,w,h);var b=DebandOrbPixels(source,w,h);
  int changed=0,levels=0;
  for(int i=0;i<a.Length;i+=4){
   Check(a[i]==b[i]&&a[i+3]==source[i+3]&&a[i]==a[i+1]&&a[i]==a[i+2],"static achromatic dither preserves alpha and does not flicker");
   Check(Math.Abs(a[i]-source[i])<=4&&a[i]<=a[i+3],"debanding does not disturb the original color or alpha limits");
   if(a[i]!=source[i])changed++;
  }
  var unique=new System.Collections.Generic.HashSet<byte>();
  for(int y=15;y<75;y+=OrbSamples)for(int x=9;x<24;x+=OrbSamples)unique.Add(a[(y*w+x)*4]);
  levels=unique.Count;
  Check(changed>w*h/4&&levels>=4,"large flat 8-bit bands are dispersed at physical pixel spacing");
 }
 sealed class OrbSampleSize{
  internal double Width,Height,ScaleX,ScaleY;
 }
 static void UpdateOrbSample(Grid grid,bool refreshMaterial=false,bool legacyEdge=false){
  var surface=(Image)grid.Children[4];
  double width=grid.Width,height=grid.Height;
  if(width<=0||height<=0||double.IsNaN(width)||double.IsNaN(height))return;
  var dpi=VisualTreeHelper.GetDpi(grid);
  int density=legacyEdge?OrbSamples:OrbSampleDensity(width*dpi.DpiScaleX,height*dpi.DpiScaleY);
  double sx=dpi.DpiScaleX*density,sy=dpi.DpiScaleY*density;
  var previous=surface.Tag as OrbSampleSize;
  if(!refreshMaterial&&previous!=null&&previous.Width==width&&previous.Height==height&&previous.ScaleX==sx&&previous.ScaleY==sy)return;
  var visual=new DrawingVisual();
  using(var dc=visual.RenderOpen()){
   var glossy=grid.Tag as GlossySurface;
   if(glossy!=null)DrawOrbFinish(dc,width,height,glossy);
   for(int i=0;i<4;i++){
    var layer=(Ellipse)grid.Children[i];
    if(glossy!=null){layer.Opacity=0;continue;}
    var margin=layer.Margin;
    double stroke=layer.Stroke==null?0:layer.StrokeThickness;
    double rx=(width-margin.Left-margin.Right-stroke)/2;
    double ry=(height-margin.Top-margin.Bottom-stroke)/2;
    if(rx<=0||ry<=0)continue;
    var pen=stroke==0?null:new Pen(layer.Stroke,stroke);
    dc.DrawEllipse(layer.Fill,pen,new Point(margin.Left+stroke/2+rx,margin.Top+stroke/2+ry),rx,ry);
    // Keep the vector layer available for styling, and display only the supersampled surface.
    layer.Opacity=0;
   }
  }
  var bitmap=new RenderTargetBitmap((int)Math.Ceiling(width*sx),(int)Math.Ceiling(height*sy),96*sx,96*sy,PixelFormats.Pbgra32);
  bitmap.Render(visual);bitmap.Freeze();
  ((LightLayer)grid.Children[5]).SetOriginal(DebandOrb(bitmap,legacyEdge,density),density);
  surface.Tag=new OrbSampleSize{Width=width,Height=height,ScaleX=sx,ScaleY=sy};
 }
 void TestOrbSurfaceSampling(){
  TestOrbDebanding();
  foreach(var button in new[]{orb,settingDisk}){
   var grid=(Grid)button.Content;var image=(Image)grid.Children[4];
   var dpi=VisualTreeHelper.GetDpi(grid);var sample=(BitmapSource)image.Source;
   Check(sample.PixelWidth==(int)Math.Ceiling(grid.Width*dpi.DpiScaleX*OrbSampleDensity(grid.Width*dpi.DpiScaleX,grid.Height*dpi.DpiScaleY)),"orb surface renders at adaptive device pixel density");
   var rgba=new byte[4];
   sample.CopyPixels(new Int32Rect(0,0,1,1),rgba,4,0);
   Check(rgba[3]==0,"supersampled sphere leaves its corners transparent");
   UpdateOrbSample(grid);
   Check(Object.ReferenceEquals(sample,image.Source),"unchanged orb geometry reuses the rendered texture");
   UpdateOrbSample(grid,true);
   Check(!Object.ReferenceEquals(sample,image.Source),"material changes refresh the orb texture");
  }
 }
 void TestOrbStyles(string file){
  TestOrbSurfaceSampling();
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
  ClickCascade(SettingPage.OrbStyle,3);
  Check(orbStyle==OrbStyle.Glossy&&((Grid)orb.Content).Tag is GlossySurface&&((Grid)settingDisk.Content).Tag is GlossySurface,"glossy glass applies to both rendered orb surfaces");
  var gloss=BackupCodec.Stamp(StateDoc());Check((string)gloss.Attribute("orbStyle")=="3","glossy style exported");
  LoadOrbStyle(gloss);Check(orbStyle==OrbStyle.Glossy,"glossy style reloads");
  TestOrbSurfaceSampling();
  var grid=(Grid)orb.Content;var raw=grid.Width;grid.Width=grid.Height=240;UpdateOrbSample(grid,true);
  var image=(BitmapSource)((Image)grid.Children[4]).Source;
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
  using(var stream=File.Create(file+"-GlossyOrb.png"))encoder.Save(stream);
  grid.Width=grid.Height=raw;UpdateOrbSample(grid,true);
  SaveSettingsPreview(file,"-Glossy",new Rect(FrameX+W/2-270,FrameY+H/2-235,540,470));
  ClickCascade(SettingPage.OrbStyle,OrbStyleNames.Length-1);Check(orbStyle==OrbStyle.Glossy&&!orbTint.HasValue,"reset color leaves glossy style selected");
  foreach(var style in new[]{OrbStyle.BlackOpal,OrbStyle.SmokedGlass,OrbStyle.ChromaticHalo}){
   ClickCascade(SettingPage.OrbStyle,(int)style);
   Check(orbStyle==style&&((GlossySurface)((Grid)settingDisk.Content).Tag).Style==style,"material selection reaches the live settings disk");
   var saved=BackupCodec.Stamp(StateDoc());LoadOrbStyle(new XElement("lens"));LoadOrbStyle(saved);PaintOrbTint(orbTint);
   Check(orbStyle==style,"material survives validated backup and reload");
   grid.Width=grid.Height=240;UpdateOrbSample(grid,true);
   var bitmap=(BitmapSource)((Image)grid.Children[4]).Source;var px=new byte[4];
   bitmap.CopyPixels(new Int32Rect(bitmap.PixelWidth/2,bitmap.PixelHeight/2,1,1),px,4,0);
   Check(style==OrbStyle.BlackOpal?px[3]>245:style==OrbStyle.SmokedGlass?px[3]>12&&px[3]<100:px[3]==2,"material center alpha and layered-window hit safety");
   Check(((Ellipse)grid.Children[0]).IsHitTestVisible&&orb.IsHitTestVisible&&settingDisk.IsHitTestVisible,"launcher and settings disk keep their full center target");
   var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bitmap));
   using(var stream=File.Create(file+"-"+style+".png"))enc.Save(stream);
   grid.Width=grid.Height=raw;UpdateOrbSample(grid,true);
  }
  ClickCascade(SettingPage.OrbStyle,OrbStyleNames.Length-1);Check(orbStyle==OrbStyle.ChromaticHalo,"reset retains the last new material");
  LoadOrbStyle(snap);PaintOrbTint(orbTint);
  SwitchSettings(false,true);RenderSphereMorph(80);
  Check(sphereMorphDisk==orb&&((SolidColorBrush)((Ellipse)((Grid)orb.Content).Children[0]).Fill).Color.A<100,"launcher morph retains Frosted surface");
  StopSphereMorph();orbStyle=old;SetOrbTint(oldTint);Collapse();
 }
}}
