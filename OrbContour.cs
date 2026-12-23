using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace FrostLineLens {
sealed partial class LensWindow {
 // Subpixel reconstruction in premultiplied color, once per cached material.
 // Filter only within two output pixels of the visible silhouette; never soften the body or a clear center.
 static byte[] OrbContour(byte[] px,int w,int h,int density=OrbSamples){
  if(w<8||h<8)return px;
  byte[] dst=(byte[])px.Clone();int side=(int)Math.Round(density*1.15),inner=Math.Max(1,(int)Math.Round(density*.63));int[] offsets={-side,-inner,0,inner,side},weights={1,4,6,4,1};
  double cx=w*.5,cy=h*.5,aspect=cx/cy,band=density*2+.006*w;
  double low=Math.Max(0,cx-band),high=cx+density*1.25,lo=low*low,hi=high*high;
  for(int y=0;y<h;y++){
   double dy=(y+.5-cy)*aspect,dy2=dy*dy;
   for(int x=0;x<w;x++){
    double dx=x+.5-cx,d=dx*dx+dy2;if(d<lo||d>hi)continue;
    int a=0,b=0,g=0,r=0;
    for(int q=0;q<5;q++){int v=y+offsets[q];if(v<0||v>=h)continue;
     int row=v*w;
     for(int k=0;k<5;k++){int u=x+offsets[k];if(u<0||u>=w)continue;
      int ix=(row+u)*4,s=weights[q]*weights[k];
      b+=px[ix]*s;g+=px[ix+1]*s;r+=px[ix+2]*s;a+=px[ix+3]*s;
     }
    }
    int i=(y*w+x)*4;dst[i]=(byte)((b+128)>>8);dst[i+1]=(byte)((g+128)>>8);dst[i+2]=(byte)((r+128)>>8);dst[i+3]=(byte)((a+128)>>8);
   }
  }return dst;
 }
 internal void TestContour(string file){
  var probe=new LensWindow(true){Opacity=0,Left=-26000,Top=-20000};
  try{probe.Show();probe.orbStyle=OrbStyle.SoftLight;probe.wallpaperReflections=false;probe.PaintOrbTint(null);
   foreach(bool settings in new[]{false,true}){
    probe.SwitchSettings(settings,true);probe.StopSphereMorph();probe.UpdateLayout();probe.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));
    var g=(Grid)(settings?probe.settingDisk:probe.orb).Content;string name=settings?"settings":"launcher";
    // Same loaded WPF control, DPI, state and material. Only change the cached edge reconstruction.
    var dpi=VisualTreeHelper.GetDpi(g);var width=(int)Math.Round(g.ActualWidth*dpi.DpiScaleX);var height=(int)Math.Round(g.ActualHeight*dpi.DpiScaleY);
    Check(width>20&&height>20,"visible orb is arranged");
    foreach(bool legacy in new[]{true,false}){
     UpdateOrbSample(g,true,legacy);
     probe.UpdateLayout();g.InvalidateVisual();probe.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));
     SaveLightFrame((BitmapSource)((Image)g.Children[4]).Source,file+"-source-"+name+"-"+(legacy?"before":"after")+".png");
     var shot=new RenderTargetBitmap(width,height,96*dpi.DpiScaleX,96*dpi.DpiScaleY,PixelFormats.Pbgra32);
     shot.Render(g);SaveLightFrame(shot,file+"-"+name+"-"+(legacy?"before":"after")+".png");
    }
   }
  }finally{probe.Close();}
 }
}
}