using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace FrostLineLens {
sealed partial class LensWindow {
 bool wallpaperReflections=true,reflectionHooked,reflectionAlive,lightReady;
 bool liveReflections;double livePhase,neutralStrength;Vector ambientOffset;
 bool motionAllowed{get{return SystemParameters.ClientAreaAnimation;}}
 Color lightA,lightB; Vector glintOffset; Point? lastLightPoint; DateTime lastStep;
 readonly DispatcherTimer lightTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
 readonly DispatcherTimer wallpaperCheck=new DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};
 HwndSource lightHwnd;
 bool Reflective {get{return orbStyle!=OrbStyle.Graphite&&orbStyle!=OrbStyle.Frosted;}}
 static double Limit(double n,double lo,double hi){return Math.Max(lo,Math.Min(hi,n));}
 static Color ColorStep(Color a,Color b,double t){
  Func<byte,byte,byte> f=(x,y)=>(byte)Math.Round(x*(1-t)+y*t);
  return Color.FromRgb(f(a.R,b.R),f(a.G,b.G),f(a.B,b.B));
 }
 static int ColorDist(Color a,Color b){return Math.Max(Math.Abs(a.R-b.R),Math.Max(Math.Abs(a.G-b.G),Math.Abs(a.B-b.B)));}
 static Color BoostReflection(Color c){
  int peak=Math.Max(c.R,Math.Max(c.G,c.B));
  if(peak<=4)return Color.FromRgb(52,54,57);
  double k=Math.Min(4.0,Math.Max(1.0,178.0/peak));
  return Color.FromRgb((byte)Math.Min(255,c.R*k+12),(byte)Math.Min(255,c.G*k+12),(byte)Math.Min(255,c.B*k+12));
 }
 // A cached alpha/lightness mask colors only the existing reflective regions. The grayscale
 // cache is derived once from the same 3x, dithered bitmap. Motion never resamples that bitmap.
 sealed class LightLayer:FrameworkElement {
  internal int SurfaceDensity=OrbSamples;internal Color? BaseTint;internal BitmapSource Original,Neutral,Unlined;internal Image Surface;internal bool ManualTint;internal OrbStyle Finish;
  ImageBrush mask,shapeArea;internal LightPattern Pattern;
  internal void ChangePattern(LightPattern p){
   if(p==Pattern)return;bool swap=(p==LightPattern.Arc)!=(Pattern==LightPattern.Arc);Pattern=p;
   if(swap&&(Finish==OrbStyle.BlackOpal||Finish==OrbStyle.SoftLight)){Neutral=null;mask=null;shapeArea=null;if(Visibility==Visibility.Visible)Prepare();}
   InvalidateVisual();
  }
  BitmapSource PatternBase(){
   if(Finish!=OrbStyle.SoftLight&&(Pattern==LightPattern.Arc||Finish!=OrbStyle.BlackOpal))return Original;
   if(Unlined!=null)return Unlined;
   var visual=new DrawingVisual();
   using(var dc=visual.RenderOpen())DrawOrbFinish(dc,Original.Width,Original.Height,new GlossySurface(Finish,BaseTint),true);
   var raw=new RenderTargetBitmap(Original.PixelWidth,Original.PixelHeight,Original.DpiX,Original.DpiY,PixelFormats.Pbgra32);
   raw.Render(visual);raw.Freeze();Unlined=DebandOrb(raw,false,SurfaceDensity);return Unlined;
  }
  ImageBrush ShapeArea {get{if(Finish==OrbStyle.ChromaticHalo)return mask;if(shapeArea==null){shapeArea=new ImageBrush(Original){Stretch=Stretch.Fill};shapeArea.Freeze();}return shapeArea;}}
 internal double NeutralStrength;internal bool LocalColors=true;internal Color A,B;internal Vector Drift;internal int Changes;
  internal LightLayer(Image image){Surface=image;IsHitTestVisible=false;Visibility=Visibility.Collapsed;}
  internal void SetOriginal(BitmapSource raw,int density=OrbSamples){
   SurfaceDensity=density;
   Original=raw;Unlined=null;Neutral=null;mask=null;shapeArea=null;Surface.Source=raw;
   if(Visibility==Visibility.Visible){Prepare();InvalidateVisual();}
  }
  void Prepare(){
   if(Original==null)return;
   if(Neutral==null){
    int w=Original.PixelWidth,h=Original.PixelHeight;byte[] px=new byte[w*h*4];PatternBase().CopyPixels(px,w*4,0);
    var m=new byte[px.Length];
    for(int i=0;i<px.Length;i+=4){
     int alpha=px[i+3];if(alpha<4)continue;
     int b=px[i],g=px[i+1],r=px[i+2];int y=(b*19+g*184+r*53)>>8;
     // Keep the underlying manually selected color; zero the preset's chromatic cast.
     double gray=ManualTint?.42:.98;
     px[i]=(byte)(b*(1-gray)+y*gray);px[i+1]=(byte)(g*(1-gray)+y*gray);px[i+2]=(byte)(r*(1-gray)+y*gray);
     int max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b));
     int strength=Math.Min(alpha,(int)(Math.Max(0,y-alpha*.021)*1.45+(max-min)*.90));
     if(Finish==OrbStyle.SmokedGlass)strength=(int)(strength*.80);
     m[i+3]=(byte)strength;
    }
    Neutral=BitmapSource.Create(w,h,Original.DpiX,Original.DpiY,PixelFormats.Pbgra32,null,px,w*4);Neutral.Freeze();
    var bits=BitmapSource.Create(w,h,Original.DpiX,Original.DpiY,PixelFormats.Pbgra32,null,m,w*4);bits.Freeze();
    mask=new ImageBrush(bits){Stretch=Stretch.Fill};mask.Freeze();
   }
   var s=LocalColors?Neutral:Original;if(!Object.ReferenceEquals(Surface.Source,s))Surface.Source=s;
  }
  internal void Paint(bool on,Color a,Color b,Vector v,bool local=true,double strength=0){
   if(!on){if(Visibility!=Visibility.Collapsed){Visibility=Visibility.Collapsed;Surface.Source=Original;}return;}
   if(Original==null)return;
   if(Visibility==Visibility.Visible&&LocalColors==local&&Math.Abs(NeutralStrength-strength)<.001&&A==a&&B==b&&(Drift-v).Length<.001&&Object.ReferenceEquals(Surface.Source,local?Neutral:Original))return;
   LocalColors=local;NeutralStrength=strength;A=a;B=b;Drift=v;Visibility=Visibility.Visible;Prepare();Changes++;InvalidateVisual();
  }
  static Brush Glint(Color color,Point p,double rx,double ry){
   var g=new RadialGradientBrush{Center=p,GradientOrigin=p,RadiusX=rx,RadiusY=ry};
   Color core=ColorStep(color,Colors.White,.55);
   g.GradientStops.Add(new GradientStop(core,0));g.GradientStops.Add(new GradientStop(Color.FromArgb(185,color.R,color.G,color.B),.38));
   g.GradientStops.Add(new GradientStop(Color.FromArgb(0,color.R,color.G,color.B),1));return g;
  }
  protected override void OnRender(DrawingContext dc){
   base.OnRender(dc);DrawLight(dc,ActualWidth,ActualHeight);
  }
  internal void DrawLight(DrawingContext dc,double width,double height){
   if(mask==null||width<=0||height<=0)return;
   var box=new Rect(0,0,width,height);
   if(!LocalColors){
    // Wallpaper off: leave the cached, manually chosen material intact. Only the moving catchlight is drawn.
    double amount=NeutralStrength;
    if(amount>.001){dc.PushOpacity(amount*.60);
     if(Pattern!=LightPattern.Arc)PaintPattern(dc,box,ShapeArea,Pattern,A,B,Drift);
     else{dc.PushOpacityMask(ShapeArea);dc.DrawRectangle(Glint(A,new Point(.32+Drift.X*.18,.21+Drift.Y*.15),.19,.13),null,box);dc.Pop();}
     dc.Pop();}return;
   }
   dc.PushOpacityMask(mask);
   // Suppress a fixed violet/cyan cast when the entire local wallpaper has another hue.
   Color a=BoostReflection(A),b=BoostReflection(B);
   var grad=new LinearGradientBrush(a,b,new Point(.18+Drift.X*.07,.10+Drift.Y*.07),new Point(.85+Drift.X*.08,.92+Drift.Y*.08));
   if(Pattern!=LightPattern.Arc){
    // Retain a restrained colored contour. Lay the selected optical shape over its
    // real substrate; a hollow halo admits paint only along its actual ring.
    dc.PushOpacity(.55);dc.DrawRectangle(grad,null,box);dc.Pop();dc.Pop();
    PaintPattern(dc,box,ShapeArea,Pattern,a,b,Drift);return;
   }
   dc.DrawRectangle(grad,null,box);
   double angle1=(-117+Drift.X*46+Drift.Y*22)*Math.PI/180,angle2=(55+Drift.X*34-Drift.Y*29)*Math.PI/180;
   var p=new Point(.5+.47*Math.Cos(angle1),.5+.47*Math.Sin(angle1));var q=new Point(.5+.46*Math.Cos(angle2),.5+.46*Math.Sin(angle2));
   dc.DrawRectangle(Glint(a,p,.19,.19),null,box);dc.DrawRectangle(Glint(b,q,.17,.19),null,box);
   dc.Pop();
  }
 }
 void HookWallpaperLight(){
  if(reflectionHooked)return;reflectionHooked=true;
  lightTimer.Tick+=(s,e)=>TickLight();wallpaperCheck.Tick+=(s,e)=>WallpaperLight.Refresh(Dispatcher,false);
  Loaded+=(s,e)=>{
   lightHwnd=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
   if(lightHwnd!=null)lightHwnd.AddHook(LightMessage);
   reflectionAlive=true;SystemParameters.StaticPropertyChanged+=LightAccessibilityChanged;WallpaperLight.Changed+=WallpaperRefreshed;SyncLight();
  };
  LocationChanged+=(s,e)=>{
   // DragMove runs a native nested loop: advance from the actual window-position events
   // too, rather than relying solely on DispatcherTimer delivery inside that loop.
   if(!reflectionAlive||!IsVisible||!Reflective)return;
   bool tick=lightTimer.IsEnabled&&(DateTime.UtcNow-lastStep).TotalMilliseconds>=39;
   WakeLight();if(tick)TickLight();
  };
  IsVisibleChanged+=(s,e)=>{if(reflectionAlive)SyncLight();};
  Closed+=(s,e)=>{reflectionAlive=false;SystemParameters.StaticPropertyChanged-=LightAccessibilityChanged;lightTimer.Stop();wallpaperCheck.Stop();WallpaperLight.Changed-=WallpaperRefreshed;
   if(lightHwnd!=null&&!lightHwnd.IsDisposed)lightHwnd.RemoveHook(LightMessage);};
 }
 IntPtr LightMessage(IntPtr hwnd,int message,IntPtr wp,IntPtr lp,ref bool handled){
  if(message==0x001A||message==0x007E||message==0x02E0){if(reflectionAlive&&IsVisible&&wallpaperReflections&&Reflective){WallpaperLight.Refresh(Dispatcher,true);WakeLight();}}
  return IntPtr.Zero;
 }
 void WallpaperRefreshed(){if(reflectionAlive&&Reflective&&wallpaperReflections&&IsVisible)WakeLight();}
 void LightAccessibilityChanged(object sender,System.ComponentModel.PropertyChangedEventArgs e){
  if(e.PropertyName=="ClientAreaAnimation"||String.IsNullOrEmpty(e.PropertyName))Dispatcher.BeginInvoke(new Action(SyncLight));
 }
 void SyncLight(){
  if(!reflectionAlive)return;
  if(!IsVisible||!Reflective){lightTimer.Stop();wallpaperCheck.Stop();lightReady=false;lastLightPoint=null;glintOffset=new Vector();PaintLight(false);return;}
  if(wallpaperReflections){if(!wallpaperCheck.IsEnabled)wallpaperCheck.Start();WallpaperLight.Refresh(Dispatcher,false);}
  else{wallpaperCheck.Stop();if(!liveReflections&&glintOffset.Length==0&&ambientOffset.Length==0)PaintLight(false);}
  WakeLight();
 }
 void WakeLight(){
  if(!reflectionAlive||!IsVisible||!Reflective)return;
  if(!lightTimer.IsEnabled){lastStep=DateTime.UtcNow;lightTimer.Start();}
 }
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
 struct LightScreenPoint { public int X,Y; }
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool LogicalToPhysicalPointForPerMonitorDPI(IntPtr hwnd,ref LightScreenPoint point);
 void TickLight(){
  if(!reflectionAlive||!IsVisible||!Reflective){SyncLight();return;}
  var map=wallpaperReflections?WallpaperLight.Latest:null;
  var now=DateTime.UtcNow;if((now-lastStep).TotalMilliseconds<32)return;double dt=Limit((now-lastStep).TotalSeconds,.012,.1);lastStep=now;
  var button=settingMode?settingDisk:orb;
  var pt=canvas.PointToScreen(LayoutCenter);
  double dpiRatio=1;
  if(lightHwnd!=null){
   // IDesktopWallpaper returns physical monitor rectangles. PointToScreen can be
   // virtualised on a mixed-DPI setup when the host uses system DPI awareness.
   var a=new LightScreenPoint{X=(int)Math.Round(pt.X),Y=(int)Math.Round(pt.Y)};
   var b=new LightScreenPoint{X=a.X+100,Y=a.Y};
   if(LogicalToPhysicalPointForPerMonitorDPI(lightHwnd.Handle,ref a)&&LogicalToPhysicalPointForPerMonitorDPI(lightHwnd.Handle,ref b)){
    pt=new Point(a.X,a.Y);dpiRatio=Limit((b.X-a.X)/100.0,.4,4);
   }
  }
  double radius=Math.Max(36,button.ActualWidth*VisualTreeHelper.GetDpi(canvas).DpiScaleX*dpiRatio*.60);
  if(!AdvanceLight(map,pt,radius,dt))lightTimer.Stop();
 }
 WallpaperLight.Map sampleMap;Point samplePoint;double sampleRadius;Color sampleA,sampleB;bool sampleValid,usingPalette;
 bool AdvanceLight(WallpaperLight.Map map,Point pt,double radius,double dt,bool? allowMotion=null){
  bool animate=allowMotion??motionAllowed;
  bool local=wallpaperReflections&&map!=null;
  if(local&&(!Object.ReferenceEquals(map,sampleMap)||samplePoint!=pt||sampleRadius!=radius)){
   sampleMap=map;samplePoint=pt;sampleRadius=radius;sampleValid=map.Palette(pt,radius,out sampleA,out sampleB);
  }
  local=local&&sampleValid;usingPalette=local;
  Color a=local?sampleA:orbTint??Color.FromRgb(155,164,179), b=local?sampleB:orbTint??Color.FromRgb(115,128,144);
  Vector delta=lastLightPoint.HasValue?pt-lastLightPoint.Value:new Vector();lastLightPoint=pt;
  // A highlight follows drag velocity across the spherical surface; it settles in place.
  Vector target=new Vector(Limit(delta.X/(dt*850),-1,1),Limit(delta.Y/(dt*850),-1,1));
  if(!animate)target=new Vector();
  double motionStep=1-Math.Exp(-dt/(delta.Length>.01?.05:.11)),colorStep=1-Math.Exp(-dt/.08);
  if(animate)glintOffset+=(target-glintOffset)*motionStep;else glintOffset=new Vector();
  if(liveReflections&&animate){
   livePhase=(livePhase+dt*2*Math.PI/12)%(2*Math.PI);
   ambientOffset=new Vector(.59*Math.Sin(livePhase),.43*Math.Sin(livePhase*2)*.75+.11*Math.Sin(livePhase));
  }else if(!animate)ambientOffset=new Vector();else{ambientOffset*=Math.Exp(-dt/.14);if(ambientOffset.Length<.003)ambientOffset=new Vector();}
  if(delta.Length<.01&&glintOffset.Length<.009)glintOffset=new Vector();
  lightA=lightReady&&ColorDist(lightA,a)>3?ColorStep(lightA,a,colorStep):a;
  lightB=lightReady&&ColorDist(lightB,b)>3?ColorStep(lightB,b,colorStep):b;
  double wanted=!local&&animate?(liveReflections?.61:Limit(glintOffset.Length*.88,0,.8)):0;
  if(!animate||local||Math.Abs(neutralStrength-wanted)<.004)neutralStrength=wanted;else neutralStrength+=(wanted-neutralStrength)*(1-Math.Exp(-dt/.14));
  lightReady=true;bool moving=neutralStrength>.001||glintOffset.Length>.001||ambientOffset.Length>.001;
  PaintLight(local||moving);
  return liveReflections&&animate||moving||(animate&&delta.Length>.01)||(local&&(lightA!=a||lightB!=b));
 }
 void PaintLight(bool use){
  foreach(var button in new[]{orb,settingDisk}){if(button==null)continue;var grid=button.Content as Grid;
   if(grid==null||grid.Children.Count<6)continue;var l=grid.Children[5] as LightLayer;if(l!=null){l.ChangePattern(ActiveLightPattern);l.Paint(use,lightA,lightB,glintOffset+ambientOffset,usingPalette,neutralStrength);}}
 }
}
}