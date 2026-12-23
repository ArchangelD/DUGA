using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace FrostLineLens {
// Public Windows desktop-personalization API. Only wallpaper source images are opened.
// No desktop or HWND pixel capture. The cache is process-local, bounded and never serialized.
static class WallpaperLight {
 [StructLayout(LayoutKind.Sequential)] struct R { public int l,t,r,b; public Rect Rect { get {return new Rect(l,t,r-l,b-t);} } }
 [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IWallpaper {
  void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)]string id,[MarshalAs(UnmanagedType.LPWStr)]string path);
  void GetWallpaper([MarshalAs(UnmanagedType.LPWStr)]string id,[MarshalAs(UnmanagedType.LPWStr)]out string path);
  void GetMonitorDevicePathAt(uint i,[MarshalAs(UnmanagedType.LPWStr)]out string id);
  void GetMonitorDevicePathCount(out uint count);
  void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)]string id,out R r);
  void SetBackgroundColor(uint color);void GetBackgroundColor(out uint color);
  void SetPosition(int pos);void GetPosition(out int pos);
 }
 internal sealed class Tile {
  internal int W,H,OriginalW,OriginalH;internal byte[] Pixels;
  internal Color At(double x,double y){
   int px=Math.Max(0,Math.Min(W-1,(int)(x*W))),py=Math.Max(0,Math.Min(H-1,(int)(y*H))),i=(py*W+px)*4;
   return Color.FromRgb(Pixels[i+2],Pixels[i+1],Pixels[i]);
  }
 }
 internal sealed class Display {internal Rect Area;internal Tile Texture;internal bool Solid;}
 internal sealed class Map {
  internal readonly List<Display> Screens=new List<Display>();internal Rect Desktop=Rect.Empty;internal int Mode;internal Color Border;
  internal void Add(Display d){Screens.Add(d);Desktop.Union(d.Area);}
  internal bool Sample(Point at,out Color c){
   c=Border;Display s=null;
   foreach(var d in Screens)if(at.X>=d.Area.Left&&at.X<d.Area.Right&&at.Y>=d.Area.Top&&at.Y<d.Area.Bottom){s=d;break;}
   if(s==null)return false;if(s.Texture==null)return s.Solid;
   Rect box=Mode==5?Desktop:s.Area;Tile tex=s.Texture;
   double x=at.X-box.X,y=at.Y-box.Y,w=tex.OriginalW,h=tex.OriginalH;
   if(Mode==1){x=at.X/w;y=at.Y/h;c=tex.At(x-Math.Floor(x),y-Math.Floor(y));return true;}
   if(Mode==2){c=tex.At(x/box.Width,y/box.Height);return true;}
   double k=Mode==0?1:Mode==3?Math.Min(box.Width/w,box.Height/h):Math.Max(box.Width/w,box.Height/h);
   x=(x-(box.Width-w*k)/2)/(w*k);y=(y-(box.Height-h*k)/2)/(h*k);
   if(x>=0&&x<1&&y>=0&&y<1)c=tex.At(x,y);return true;
  }
  internal Color Neighborhood(Point point,double radius,Color def){
   double r=0,g=0,b=0,sum=0;
   for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++){
    Color c;if(!Sample(point+new Vector(x*radius/2,y*radius/2),out c))continue;
    int high=Math.Max(c.R,Math.Max(c.G,c.B)),low=Math.Min(c.R,Math.Min(c.G,c.B));
    // Weight visible local color rather than washing it out with black space.
    double weight=(1+.016*(high-low)+.004*high)/(1+.18*(x*x+y*y));
    sum+=weight;r+=weight*c.R;g+=weight*c.G;b+=weight*c.B;
   }
   if(sum==0)return def;return Color.FromRgb((byte)(r/sum),(byte)(g/sum),(byte)(b/sum));
  }
  internal bool Palette(Point p,double radius,out Color a,out Color b){
   a=b=Colors.Black;Color center;if(!Sample(p,out center))return false;
   a=Neighborhood(p+new Vector(-radius*.67,-radius*.57),radius*.88,center);
   b=Neighborhood(p+new Vector(radius*.72,radius*.57),radius*.93,center);return true;
  }
 }
 sealed class Record {internal string Key;internal Tile Value;}
 static readonly Dictionary<string,Record> images=new Dictionary<string,Record>(StringComparer.OrdinalIgnoreCase);
 static Tile LoadFile(string path){
  try{
   if(string.IsNullOrEmpty(path)||path.Length<3||path[1]!=':'||path[2]!='\\'||new DriveInfo(path.Substring(0,3)).DriveType==DriveType.Network)return null;
   var f=new FileInfo(path);if(!f.Exists)return null;
   string key=f.LastWriteTimeUtc.Ticks+":"+f.Length;Record old;if(images.TryGetValue(path,out old)&&old.Key==key)return old.Value;
   int ow,oh;using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
    var dec=BitmapDecoder.Create(file,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);ow=dec.Frames[0].PixelWidth;oh=dec.Frames[0].PixelHeight;
   }
   if(ow<=0||oh<=0||ow>100000||oh>100000||f.Length>256L*1024*1024)return null;
   var image=new BitmapImage();
   using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
    image.BeginInit();image.StreamSource=file;image.CacheOption=BitmapCacheOption.OnLoad;
    if(ow>=oh)image.DecodePixelWidth=Math.Min(ow,320);else image.DecodePixelHeight=Math.Min(oh,320);
    image.EndInit();image.Freeze();
   }
   var pixels=new FormatConvertedBitmap(image,PixelFormats.Bgr32,null,0);
   var tile=new Tile{W=pixels.PixelWidth,H=pixels.PixelHeight,OriginalW=ow,OriginalH=oh};
   tile.Pixels=new byte[tile.W*tile.H*4];pixels.CopyPixels(tile.Pixels,tile.W*4,0);
   if(images.Count>=12)images.Clear();images[path]=new Record{Key=key,Value=tile};return tile;
  }catch(Exception){return null;}
 }
 internal static Tile ReadSampleFile(string path){return LoadFile(path);}
 static Map Read(){
  object com=null;
  try{
   com=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")));
   var w=(IWallpaper)com;uint count,background;int mode;w.GetMonitorDevicePathCount(out count);w.GetPosition(out mode);w.GetBackgroundColor(out background);
   var m=new Map{Mode=mode,Border=Color.FromRgb((byte)background,(byte)(background>>8),(byte)(background>>16))};
   for(uint i=0;i<Math.Min(count,32);i++){
    try{string id,path;R r;w.GetMonitorDevicePathAt(i,out id);w.GetMonitorRECT(id,out r);if(r.r<=r.l||r.b<=r.t)continue;
     w.GetWallpaper(id,out path);m.Add(new Display{Area=r.Rect,Texture=LoadFile(path),Solid=string.IsNullOrEmpty(path)});
    }catch(Exception){}
   }
   return m;
  }catch(Exception){return null;}finally{if(com!=null&&Marshal.IsComObject(com))Marshal.ReleaseComObject(com);}
 }
 internal static void VerifyWindowsSource(string output){
  var m=Read();int sampled=0,photos=0;Color a,b;
  if(m!=null)foreach(var d in m.Screens){if(d.Texture!=null)photos++;if(m.Palette(new Point(d.Area.X+d.Area.Width*.5,d.Area.Y+d.Area.Height*.5),96,out a,out b))sampled++;}
  File.WriteAllText(output,"IDesktopWallpaper: "+(m==null?"not available":"available")+"; attached maps="+(m==null?0:m.Screens.Count)+"; decoded pictures="+photos+"; sampled="+sampled+"; fit mode="+(m==null?-1:m.Mode)+". No paths, samples, or image data written.");
 }
 static bool busy;static DateTime refreshed;static Map latest;
 // Called from the common WPF dispatcher; all file IO and COM work occurs off the UI thread.
 internal static void Refresh(Dispatcher dispatcher,bool force){
  if(busy||(!force&&(DateTime.UtcNow-refreshed).TotalSeconds<8))return;busy=true;
  var th=new Thread(delegate(){Map m=Read();if(!dispatcher.HasShutdownStarted)dispatcher.BeginInvoke(new Action(delegate(){
   busy=false;refreshed=DateTime.UtcNow;latest=m;var h=Changed;if(h!=null)h();
  }));});th.IsBackground=true;th.SetApartmentState(ApartmentState.STA);th.Start();
 }
 internal static Map Latest {get{return latest;}} internal static event Action Changed;
}
}