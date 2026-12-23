using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Globalization;
namespace FrostLineLens{
sealed partial class LensWindow{
 // Only the icon plate is sampled. The vector glyph, shortcut artwork, hit
 // target, centre sphere and existing animations retain their original visuals.
 sealed class IconPlateGrid:Grid{
  BitmapSource baseInk,hoverInk;
  ImageBrush sweepMask;RadialGradientBrush sweepBrush;
  Brush lastFill,lastStroke;
  double lastThickness,lastWidth,lastHeight,lastDx,lastDy;
  Color lastHover;
  internal Color HoverColor=Color.FromRgb(194,213,233);
  double ink;
  internal void SetHover(double value){value=Limit(value,0,1);if(Math.Abs(ink-value)<.0001)return;ink=value;InvalidateVisual();}
  internal double HoverValue{get{return ink;}}
  internal BitmapSource BaseTexture{get{return baseInk;}}
  internal BitmapSource HoverTexture{get{return hoverInk;}}
  internal void Refresh(){InvalidateVisual();}
  protected override void OnRender(DrawingContext dc){
   base.OnRender(dc);
   if(Children.Count==0)return;
   var model=Children[0] as Ellipse;
   double w=ActualWidth,h=ActualHeight;
   if(model==null||w<1||h<1||model.StrokeThickness<=0)return;
   var dpi=VisualTreeHelper.GetDpi(this);
   bool size=baseInk==null||lastWidth!=w||lastHeight!=h||lastDx!=dpi.DpiScaleX||lastDy!=dpi.DpiScaleY;
   if(size||lastFill!=model.Fill||lastStroke!=model.Stroke||lastThickness!=model.StrokeThickness){
    baseInk=GetPlate(w,h,dpi,model.Fill,model.Stroke,model.StrokeThickness,false);
    lastFill=model.Fill;lastStroke=model.Stroke;lastThickness=model.StrokeThickness;
   }
   if(size||lastHover!=HoverColor){hoverInk=null;sweepMask=null;sweepBrush=null;lastHover=HoverColor;}
   lastWidth=w;lastHeight=h;lastDx=dpi.DpiScaleX;lastDy=dpi.DpiScaleY;
   var box=new Rect(0,0,w,h);dc.DrawImage(baseInk,box);
   if(ink>.0001){
    if(hoverInk==null){
     var brush=new SolidColorBrush(Color.FromArgb(224,HoverColor.R,HoverColor.G,HoverColor.B));brush.Freeze();
     hoverInk=GetPlate(w,h,dpi,Brushes.Transparent,brush,1.08,true);
     sweepMask=new ImageBrush(hoverInk){Stretch=Stretch.Fill};sweepMask.Freeze();
     sweepBrush=new RadialGradientBrush{RadiusX=.34,RadiusY=.34};
     sweepBrush.GradientStops.Add(new GradientStop(Color.FromArgb(255,HoverColor.R,HoverColor.G,HoverColor.B),0));
     sweepBrush.GradientStops.Add(new GradientStop(Color.FromArgb(130,HoverColor.R,HoverColor.G,HoverColor.B),.42));
     sweepBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0,HoverColor.R,HoverColor.G,HoverColor.B),1));
    }
    // Static soft ring + a small moving spot through the very same analytic alpha
    // mask. A single mutable brush tracks enter/leave; no texture recreation.
    dc.PushOpacity(ink*.60);dc.DrawImage(hoverInk,box);dc.Pop();
    double angle=(-145+84*ink)*Math.PI/180;
    var at=new Point(.5+.47*Math.Cos(angle),.5+.47*Math.Sin(angle));
    sweepBrush.Center=sweepBrush.GradientOrigin=at;sweepBrush.Opacity=ink*.68;
    dc.PushOpacityMask(sweepMask);dc.DrawRectangle(sweepBrush,null,box);dc.Pop();
   }
  }
 }
 struct PlateColor{
  public double A,R,G,B;
  internal PlateColor(Color c,double o){A=c.A*o/255;R=c.R/255d;G=c.G/255d;B=c.B/255d;}
  internal static PlateColor Mix(PlateColor a,PlateColor b,double t){return new PlateColor{A=a.A+(b.A-a.A)*t,R=a.R+(b.R-a.R)*t,G=a.G+(b.G-a.G)*t,B=a.B+(b.B-a.B)*t};}
 }
 sealed class PlatePaint{
  internal readonly PlateColor Flat;
  internal readonly GradientStop[] Stops;
  internal readonly Point Start,End;
  internal readonly double Opacity;
  internal readonly string Key;
  internal PlatePaint(Brush brush){
   if(brush==null){Key="null";return;}
   Opacity=brush.Opacity;var solid=brush as SolidColorBrush;
   if(solid!=null){Flat=new PlateColor(solid.Color,Opacity);Key=solid.Color.ToString()+":"+Opacity.ToString("R",CultureInfo.InvariantCulture);return;}
   var gradient=brush as LinearGradientBrush;
   if(gradient!=null){
    Stops=gradient.GradientStops.OrderBy(g=>g.Offset).ToArray();Start=gradient.StartPoint;End=gradient.EndPoint;
    Key=Start.ToString(CultureInfo.InvariantCulture)+":"+End.ToString(CultureInfo.InvariantCulture)+":"+Opacity.ToString("R",CultureInfo.InvariantCulture)+":"+string.Join(",",Stops.Select(g=>g.Color.ToString()+"@"+g.Offset.ToString("R",CultureInfo.InvariantCulture)));return;
   }
   Key="unsupported";
  }
  internal PlateColor At(double x,double y){
   if(Stops==null||Stops.Length==0)return Flat;
   var d=End-Start;double span=d.LengthSquared,t=span<1e-10?0:Limit(Vector.Multiply(new Point(x,y)-Start,d)/span,0,1);
   if(t<=Stops[0].Offset)return new PlateColor(Stops[0].Color,Opacity);
   for(int i=1;i<Stops.Length;i++)if(t<=Stops[i].Offset){
    double range=Stops[i].Offset-Stops[i-1].Offset;
    return PlateColor.Mix(new PlateColor(Stops[i-1].Color,Opacity),new PlateColor(Stops[i].Color,Opacity),range<1e-9?1:(t-Stops[i-1].Offset)/range);
   }
   return new PlateColor(Stops[Stops.Length-1].Color,Opacity);
  }
 }
 static readonly Dictionary<string,BitmapSource> plateCache=new Dictionary<string,BitmapSource>();
 static double PlateCoverage(double radius,double distance){
  // Continuous circle coverage over roughly 1.5 physical pixels. No hard
  // integer clipping or giant blur; both edges of the fine ring are smoothed.
  double x=Limit((radius-distance+.75)/1.50,0,1);return x*x*(3-2*x);
 }
 static BitmapSource GetPlate(double width,double height,DpiScale dpi,Brush fill,Brush stroke,double thickness,bool hover){
  int w=Math.Max(1,(int)Math.Round(width*dpi.DpiScaleX)),h=Math.Max(1,(int)Math.Round(height*dpi.DpiScaleY));
  double f=Math.Min(1,768.0/Math.Max(w,h));w=Math.Max(1,(int)Math.Round(w*f));h=Math.Max(1,(int)Math.Round(h*f));
  double physicalStroke=thickness*Math.Min(w/width,h/height);
  var a=new PlatePaint(fill);var b=new PlatePaint(stroke);
  string key=w+"x"+h+":"+physicalStroke.ToString("F4",CultureInfo.InvariantCulture)+":"+a.Key+":"+b.Key+":"+hover;
  BitmapSource saved;if(plateCache.TryGetValue(key,out saved))return saved;
  // Premultiplied analytic coverage. No scaling a low-res screenshot and no
  // ring texture rebuild during the hover interpolation.
  byte[] pixels=new byte[w*h*4];double r=w*.5,ry=h*.5,aspect=r/ry;
  double inner=r-physicalStroke,centre=r-physicalStroke*.5;
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){
   double dx=x+.5-r,dy=(y+.5-ry)*aspect,d=Math.Sqrt(dx*dx+dy*dy);
   double outside=PlateCoverage(r,d);if(outside<=0)continue;
   double cover=PlateCoverage(centre,d),rim=Math.Max(0,outside-PlateCoverage(inner,d));
   var c=a.At((x+.5)/w,(y+.5)/h);var q=b.At((x+.5)/w,(y+.5)/h);
   double under=c.A*cover,over=q.A*rim,alpha=over+under*(1-over);
   int i=(y*w+x)*4;
   pixels[i]=(byte)Limit(Math.Round(255*(q.B*over+c.B*under*(1-over))),0,255);
   pixels[i+1]=(byte)Limit(Math.Round(255*(q.G*over+c.G*under*(1-over))),0,255);
   pixels[i+2]=(byte)Limit(Math.Round(255*(q.R*over+c.R*under*(1-over))),0,255);
   pixels[i+3]=(byte)Limit(Math.Round(255*alpha),0,255);
  }
  var result=BitmapSource.Create(w,h,96*w/width,96*h/height,PixelFormats.Pbgra32,null,pixels,w*4);result.Freeze();
  if(plateCache.Count>=96)plateCache.Clear();plateCache[key]=result;return result;
 }
 void SetIconHoverInk(Button b,double level){if(b!=null){var plate=b.Content as IconPlateGrid;if(plate!=null)plate.SetHover(level);}}
 static void RefreshIconPlate(Grid grid){var plate=grid as IconPlateGrid;if(plate!=null)plate.Refresh();}
}
}
