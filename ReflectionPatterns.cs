using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

namespace FrostLineLens {
sealed partial class LensWindow {
 enum LightPattern { Arc, Wave, Twin, Spots, Side }
 LightPattern reflectionPattern,softLightPattern=LightPattern.Spots;
 LightPattern ActiveLightPattern{get{return orbStyle==OrbStyle.SoftLight?softLightPattern:reflectionPattern;}}
 const int PatternIndex=ReflectionIndex+1;
 static readonly LightPattern[] PatternChoices={LightPattern.Arc,LightPattern.Wave,LightPattern.Twin,LightPattern.Side,LightPattern.Spots};
 static string[] PatternNames {get{return new[]{
  L10n.T("Дуга","Arc"),L10n.T("Диагональная волна","Diagonal wave"),
  L10n.T("Двойной перелив","Twin sweep"),L10n.T("Боковая дуга","Side arc"),L10n.T("Мягкие световые пятна","Soft light spots")};}}
 static readonly string[] PatternGlyphs={
  "M4 17 Q10 1 20 9", "M3 17 C9 18 11 6 16 7 Q19 8 21 5",
  "M3 8 Q9 21 20 12 M4 5 Q10 16 20 8","M16 3 C5 5 5 18 16 21","M5 8 A2 2 0 1 0 5.2 8 M17 6 A3 3 0 1 0 17.2 6 M13 16 A2.7 2.7 0 1 0 13.2 16"};
 void ReadPattern(XElement root){int v;reflectionPattern=int.TryParse((string)root.Attribute("reflectionPattern"),out v)&&v>=0&&v<=4?(LightPattern)v:LightPattern.Arc;softLightPattern=int.TryParse((string)root.Attribute("softLightPattern"),out v)&&v>=0&&v<=4?(LightPattern)v:LightPattern.Spots;}
 void StorePattern(XElement root){if(softLightPattern!=LightPattern.Spots)root.SetAttributeValue("softLightPattern",(int)softLightPattern);if(reflectionPattern!=LightPattern.Arc)root.SetAttributeValue("reflectionPattern",(int)reflectionPattern);}
 void SelectPattern(int i){
  if(i<0||i>=PatternChoices.Length)return;if(orbStyle==OrbStyle.SoftLight)softLightPattern=PatternChoices[i];else reflectionPattern=PatternChoices[i];
  PaintLight(wallpaperReflections&&Reflective&&lightReady);RefreshCascade();SaveSettings();
 }
 // Normalized, softly feathered optical patterns. Their alpha fields are built once and
 // shared between widgets. The small per-frame transform uses the existing 2.64 drag
 // state, and never modifies a desktop pixel or the underlying 3x material.
 static readonly BitmapSource[] lightAtlases=new BitmapSource[5];
 static double Bell(double n){return Math.Exp(-.5*n*n);}
 static double Spot(double x,double y,double cx,double cy,double rx,double ry,double angle){
  double ca=Math.Cos(angle),sa=Math.Sin(angle),dx=x-cx,dy=y-cy;
  return Bell((dx*ca+dy*sa)/rx)*Bell((dy*ca-dx*sa)/ry);
 }
 static double Weight(double x,double y,LightPattern pat){
  if(pat==LightPattern.Wave){
   // A single tapered, S-shaped softbox reflection, not a series of stripes.
   double z=2*(x-.5),center=.52-.35*z+.10*Math.Sin(3.7*z-.18);
   double slope=-.70+.74*Math.Cos(3.7*z-.18),d=(y-center)/Math.Sqrt(1+slope*slope);
   return (.35*Bell(d/.0105)+.23*Bell(d/(d<0?.016:.068))+.055*Bell(d/.135))*(.48+.52*Bell((x-.48)/.34));
  }
  if(pat==LightPattern.Twin){
   double dx=x-.32,dy=y-.13;
   double r1=Math.Sqrt(dx*dx/.278+dy*dy/.235);
   dx=x-.56;dy=y-.22;double r2=Math.Sqrt(dx*dx/.38+dy*dy/.469);
   double gate=Limit((y-.17)*3.1,0,1);gate=gate*gate*(3-2*gate);
   return gate*(.32*Bell((r1-1)/.024)+.17*Bell((r1-1)/(r1<1?.04:.10))+
    .34*Bell((r2-1)/.017)+.13*Bell((r2-1)/(r2<1?.03:.08)));
  }
  if(pat==LightPattern.Side){
   double z=y-.52,cx=.24+1.50*z*z+.063*z,d=(x-cx)/Math.Sqrt(1+(3*z+.063)*(3*z+.063));
   return (.36*Bell(d/.0095)+.21*Bell(d/(d<0?.065:.018))+.048*Bell(d/.125))*(.42+.58*Bell(z/.30));
  }
  return .52*Spot(x,y,.305,.278,.141,.077,-.46)+.40*Spot(x,y,.73,.495,.094,.132,.49)+.30*Spot(x,y,.395,.797,.123,.064,-.22);
 }
 static BitmapSource GetLightAtlas(LightPattern pat){
  int idx=(int)pat;var image=lightAtlases[idx];if(image!=null)return image;
  const int N=640;var pixels=new byte[N*N*4];
  for(int y=0;y<N;y++)for(int x=0;x<N;x++){
   double a=Weight(((x+.5)/N)*1.32-.16,((y+.5)/N)*1.32-.16,pat);
   // Fixed ordered grain breaks 8-bit bands without motion noise.
   double n=(OrbNoise(x,y)&255)/255.0-.5;
   pixels[(y*N+x)*4+3]=(byte)Limit(Math.Round(a*255+n*.65),0,255);
  }
  image=BitmapSource.Create(N,N,96,96,PixelFormats.Pbgra32,null,pixels,N*4);image.Freeze();lightAtlases[idx]=image;return image;
 }
 static void PaintPattern(DrawingContext dc,Rect rect,Brush eligible,LightPattern pat,Color a,Color b,Vector drift){
  var mask=new ImageBrush(GetLightAtlas(pat)){
   ViewportUnits=BrushMappingMode.RelativeToBoundingBox,Viewport=new Rect(-.16,-.16,1.32,1.32),Stretch=Stretch.Fill,TileMode=TileMode.None};
  var motion=new TransformGroup();
  motion.Children.Add(new RotateTransform(drift.X*19+drift.Y*10,.5,.5));
  motion.Children.Add(new TranslateTransform(drift.X*.108,drift.Y*.089));mask.RelativeTransform=motion;
  dc.PushOpacityMask(eligible);dc.PushOpacityMask(mask);
  var grad=new LinearGradientBrush{StartPoint=new Point(.02,.07),EndPoint=new Point(.94,.89)};
  grad.GradientStops.Add(new GradientStop(ColorStep(a,Colors.White,.24),0));
  grad.GradientStops.Add(new GradientStop(ColorStep(a,b,.30),.43));
  grad.GradientStops.Add(new GradientStop(ColorStep(b,Colors.White,.14),.88));
  dc.DrawRectangle(grad,null,rect);
  dc.Pop();dc.Pop();
 }
}
}