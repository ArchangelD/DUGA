using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace FrostLineLens{
sealed partial class LensWindow{
 // Only an explicit material choice drives this transition. Resizing, tinting and startup
 // continue to use the normal material cache. The hand-off is premultiplied; no bright
 // flash or opaque middle frame appears when moving between hollow/transparent materials.
 const double LiquidDuration=450;
 bool liquidManualTest,liquidHooked;
 bool? liquidMotionOverride;
 bool LiquidMotionAllowed{get{return liquidMotionOverride??SystemParameters.ClientAreaAnimation;}}
 bool LiquidRunning{get{return liquidFrames.Count>0;}}
 readonly List<LiquidFrame> liquidFrames=new List<LiquidFrame>();
 readonly DispatcherTimer liquidTimer=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(33)};
 readonly Stopwatch liquidClock=new Stopwatch();

 sealed class LiquidFrame{
  internal Grid Grid;internal Image Overlay;internal WriteableBitmap Bitmap;
  internal int W,H;internal byte[] Before,After,Pixels;internal double[] Edge;
  internal BitmapSource OldSnapshot,TargetSource;internal int TargetChanges;
  internal Visibility TargetVisibility;internal LightPattern TargetPattern;
  internal double[] XGlint,YGlint;
 }

 Image LiquidOverlay(Grid grid){return grid.Children.Count>=8?grid.Children[6] as Image:null;}
 Image EnsureLiquidOverlay(Grid grid){
  var img=LiquidOverlay(grid);if(img!=null)return img;
  img=new Image{Stretch=Stretch.Fill,IsHitTestVisible=false,Visibility=Visibility.Collapsed};
  RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
  // Keep the focus cue (last child) above the animation; all existing material indices stay stable.
  grid.Children.Insert(6,img);return img;
 }
 static void LiquidSize(Grid grid,out int w,out int h){
  var dpi=VisualTreeHelper.GetDpi(grid);double x=Math.Max(1,grid.Width*dpi.DpiScaleX),y=Math.Max(1,grid.Height*dpi.DpiScaleY);
  double shrink=Math.Min(1,640/Math.Max(x,y));w=Math.Max(1,(int)Math.Round(x*shrink));h=Math.Max(1,(int)Math.Round(y*shrink));
 }
 static BitmapSource LiquidSnapshot(Grid grid,int w,int h,BitmapSource existing=null){
  if(existing!=null&&existing.PixelWidth==w&&existing.PixelHeight==h&&existing.Format==PixelFormats.Pbgra32){
   // WriteableBitmap from an in-flight transition is mutable; take a stable copy.
   var copy=new byte[w*h*4];existing.CopyPixels(copy,w*4,0);
   var frozen=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,copy,w*4);frozen.Freeze();return frozen;
  }
  var material=(Image)grid.Children[4];var light=(LightLayer)grid.Children[5];
  var drawing=new DrawingVisual();
  using(var dc=drawing.RenderOpen()){
   var source=existing??material.Source as BitmapSource;
   if(source!=null)dc.DrawImage(source,new Rect(0,0,w,h));
   if(existing==null&&light.Visibility==Visibility.Visible)light.DrawLight(dc,w,h);
  }
  var snap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);snap.Render(drawing);snap.Freeze();return snap;
 }
 void PrepareLiquidPixels(LiquidFrame f,int w,int h){
  f.W=w;f.H=h;int count=w*h*4;
  f.Before=new byte[count];f.After=new byte[count];f.Pixels=new byte[count];
  LiquidSnapshot(f.Grid,w,h,f.OldSnapshot).CopyPixels(f.Before,w*4,0);
  f.Bitmap=new WriteableBitmap(w,h,96,96,PixelFormats.Pbgra32,null);
  f.Edge=new double[w*h];f.XGlint=new double[w];f.YGlint=new double[h];
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){
   double a=(x+.5)/w-.5,b=(y+.5)/h-.5;
   f.Edge[y*w+x]=Limit((.477-Math.Sqrt(a*a+b*b))/.10,0,1);
  }
  f.TargetSource=null;f.TargetChanges=-1;
  f.Overlay.Source=f.Bitmap;
 }
 void RefreshLiquidTarget(LiquidFrame f){
  var src=((Image)f.Grid.Children[4]).Source as BitmapSource;var light=(LightLayer)f.Grid.Children[5];
  if(Object.ReferenceEquals(f.TargetSource,src)&&f.TargetChanges==light.Changes&&f.TargetVisibility==light.Visibility&&f.TargetPattern==light.Pattern)return;
  LiquidSnapshot(f.Grid,f.W,f.H).CopyPixels(f.After,f.W*4,0);
  f.TargetSource=src;f.TargetChanges=light.Changes;f.TargetVisibility=light.Visibility;f.TargetPattern=light.Pattern;
 }
 void HookLiquid(){
  if(liquidHooked)return;liquidHooked=true;
  liquidTimer.Tick+=(s,e)=>{if(!IsVisible||!LiquidMotionAllowed)StopLiquid();else RenderLiquidFrame(liquidClock.Elapsed.TotalMilliseconds);};
  IsVisibleChanged+=(s,e)=>{if(!IsVisible)StopLiquid();};
  SystemParameters.StaticPropertyChanged+=LiquidAccessibilityChanged;
  Closed+=(s,e)=>{SystemParameters.StaticPropertyChanged-=LiquidAccessibilityChanged;StopLiquid();};
 }
 void LiquidAccessibilityChanged(object sender,System.ComponentModel.PropertyChangedEventArgs e){
  if(e.PropertyName=="ClientAreaAnimation"||String.IsNullOrEmpty(e.PropertyName))
   Dispatcher.BeginInvoke(new Action(()=>{if(!LiquidMotionAllowed)StopLiquid();}));
 }
 void SelectMaterial(OrbStyle style){
  if(style==orbStyle)return;
  bool animate=LiquidMotionAllowed&&IsVisible&&(!testMode||liquidManualTest);
  if(!animate){StopLiquid();orbStyle=style;PaintOrbTint(orbTint);return;}
  HookLiquid();
  var replacement=new List<LiquidFrame>();
  // Capture the exact *currently presented* pixels, even if the previous material is mid-morph.
  foreach(var button in new[]{orb,settingDisk}){
   if(button==null)continue;var g=(Grid)button.Content;int w,h;LiquidSize(g,out w,out h);
   var existing=LiquidOverlay(g);
   var snapshot=LiquidSnapshot(g,w,h,existing!=null&&existing.Visibility==Visibility.Visible?existing.Source as BitmapSource:null);
   var f=new LiquidFrame{Grid=g,Overlay=EnsureLiquidOverlay(g),OldSnapshot=snapshot};
   replacement.Add(f);
  }
  liquidTimer.Stop();CompositionTarget.Rendering-=StartLiquidClock;liquidClock.Reset();liquidFrames.Clear();liquidFrames.AddRange(replacement);
  orbStyle=style;PaintOrbTint(orbTint);
  foreach(var f in liquidFrames){
   int w,h;LiquidSize(f.Grid,out w,out h);PrepareLiquidPixels(f,w,h);
   ((Image)f.Grid.Children[4]).Opacity=0;f.Grid.Children[5].Opacity=0;f.Overlay.Visibility=Visibility.Visible;
  }
  RenderLiquidFrame(0);
  if(!testMode)CompositionTarget.Rendering+=StartLiquidClock;
 }
 void StartLiquidClock(object sender,EventArgs e){
  CompositionTarget.Rendering-=StartLiquidClock;
  if(!LiquidRunning||!IsVisible||!LiquidMotionAllowed){StopLiquid();return;}
  // Count 450 ms from the first actual composed frame, not from expensive menu refresh/layout.
  liquidClock.Restart();liquidTimer.Start();
 }
 static int BlendByte(int a,int b,int mix){return (a*(256-mix)+b*mix+128)>>8;}
 void RenderLiquidFrame(double ms){
  if(!LiquidRunning)return;
  if(ms>=LiquidDuration||!LiquidMotionAllowed||!IsVisible){StopLiquid();return;}
  double t=Limit(ms/LiquidDuration,0,1),e=t*t*(3-2*t);
  int mix=(int)Math.Round(e*256);
  double angle=(144-87*e)*Math.PI/180,cx=.5+Math.Cos(angle)*.27,cy=.5-Math.Sin(angle)*.27;
  double glint=Math.Pow(Math.Sin(Math.PI*t),1.4)*.14;
  foreach(var f in liquidFrames){
   int w,h;LiquidSize(f.Grid,out w,out h);
   if(w!=f.W||h!=f.H)PrepareLiquidPixels(f,w,h);
   // Target cache refreshes only if its native lighting state actually changes.
   if(mix>0)RefreshLiquidTarget(f);
   if(mix==0)Buffer.BlockCopy(f.Before,0,f.Pixels,0,f.Before.Length);
   else{
    for(int x=0;x<w;x++){double u=((x+.5)/w-cx)/.16;f.XGlint[x]=Math.Exp(-.5*u*u);}
    for(int y=0;y<h;y++){double v=((y+.5)/h-cy)/.080;f.YGlint[y]=Math.Exp(-.5*v*v);}
    for(int i=0;i<w*h;i++){
     int p=i*4,alpha=BlendByte(f.Before[p+3],f.After[p+3],mix);
     // Tiny moving catchlight is confined to the actual blended optical alpha.
     int lum=(int)(alpha*glint*f.Edge[i]*f.XGlint[i%w]*f.YGlint[i/w]+.5);
     f.Pixels[p]=(byte)Math.Min(alpha,BlendByte(f.Before[p],f.After[p],mix)+lum);
     f.Pixels[p+1]=(byte)Math.Min(alpha,BlendByte(f.Before[p+1],f.After[p+1],mix)+(int)(lum*.80));
     f.Pixels[p+2]=(byte)Math.Min(alpha,BlendByte(f.Before[p+2],f.After[p+2],mix)+(int)(lum*.56));
     f.Pixels[p+3]=(byte)alpha;
    }
   }
   f.Bitmap.WritePixels(new Int32Rect(0,0,w,h),f.Pixels,w*4,0);
  }
 }
 void StopLiquid(){
  liquidTimer.Stop();CompositionTarget.Rendering-=StartLiquidClock;liquidClock.Stop();
  foreach(var f in liquidFrames){
   ((Image)f.Grid.Children[4]).Opacity=1;f.Grid.Children[5].Opacity=1;
   f.Overlay.Visibility=Visibility.Collapsed;f.Overlay.Source=null;
  }
  liquidFrames.Clear();
 }
}
}
