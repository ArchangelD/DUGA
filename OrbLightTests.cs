using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
namespace FrostLineLens {
sealed partial class LensWindow {
 static BitmapSource ActualLightFrame(Grid grid,int px){
  grid.Width=grid.Height=px;grid.Measure(new Size(px,px));grid.Arrange(new Rect(0,0,px,px));grid.UpdateLayout();
  var img=new RenderTargetBitmap(px,px,96,96,PixelFormats.Pbgra32);img.Render(grid);img.Freeze();return img;
 }
 static void SaveLightFrame(BitmapSource img,string output){var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));using(var f=File.Create(output))enc.Save(f);}
 internal static WallpaperLight.Tile MakeTestTile(Color left,Color right){
  var tile=new WallpaperLight.Tile{W=80,H=32,OriginalW=800,OriginalH=320,Pixels=new byte[80*32*4]};
  for(int y=0;y<32;y++)for(int x=0;x<80;x++){var c=x<40?left:right;int i=(y*80+x)*4;tile.Pixels[i]=c.B;tile.Pixels[i+1]=c.G;tile.Pixels[i+2]=c.R;tile.Pixels[i+3]=255;}return tile;
 }
 static int PixelDifference(BitmapSource one,BitmapSource two){
  int w=one.PixelWidth,h=one.PixelHeight;var a=new byte[w*h*4];var b=new byte[a.Length];one.CopyPixels(a,w*4,0);two.CopyPixels(b,w*4,0);
  int sum=0;for(int i=0;i<a.Length;i+=4)sum+=Math.Abs(a[i]-b[i])+Math.Abs(a[i+1]-b[i+1])+Math.Abs(a[i+2]-b[i+2]);return sum;
 }
 void TestWallpaperLight(string file){
  var previous=orbStyle;var flag=wallpaperReflections;var wasTint=orbTint;
  var tile=MakeTestTile(Color.FromRgb(8,78,208),Color.FromRgb(225,91,16));
  var map=new WallpaperLight.Map{Mode=2,Border=Colors.Black};
  map.Add(new WallpaperLight.Display{Area=new Rect(-800,0,800,320),Texture=tile});map.Add(new WallpaperLight.Display{Area=new Rect(0,0,800,320),Texture=tile});
  Color col;foreach(int mode in new[]{0,1,2,3,4,5}){map.Mode=mode;Check(map.Sample(new Point(-700,140),out col),"wallpaper mode covers negative-coordinate display");}
  map.Mode=5;map.Sample(new Point(-700,120),out col);Check(col.B>col.R,"span left side samples across union");
  map.Sample(new Point(730,120),out col);Check(col.R>col.B,"span right side samples across union");
  var boxed=new WallpaperLight.Map{Mode=3,Border=Colors.Green};boxed.Add(new WallpaperLight.Display{Area=new Rect(0,0,400,400),Texture=tile});
  boxed.Sample(new Point(200,2),out col);Check(col==Colors.Green,"Fit letterbox uses real desktop background color");
  boxed.Mode=0;boxed.Sample(new Point(200,2),out col);Check(col==Colors.Green,"center uses original image dimensions rather than thumbnail");
  boxed.Mode=1;boxed.Sample(new Point(200,2),out col);Check(col.B>col.R,"tile repeats original pixels");
  boxed.Mode=4;boxed.Sample(new Point(200,2),out col);Check(col!=Colors.Green,"Fill crops away letterbox");
  map.Mode=2;
  SwitchSettings(true);items[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));ClickCascade(SettingPage.View,4);ClickCascade(SettingPage.OrbStyle,(int)OrbStyle.BlackOpal);
  ClickCascade(SettingPage.OrbStyle,ReflectionIndex);Check(!wallpaperReflections&&(string)BackupCodec.Stamp(StateDoc()).Attribute("wallpaperReflections")=="0","visible menu toggles reflected wallpaper, persisted");
  ClickCascade(SettingPage.OrbStyle,ReflectionIndex);Check(wallpaperReflections,"reflection toggle re-enabled");
  var grid=(Grid)orb.Content;var oldSize=grid.Width;grid.Width=grid.Height=240;UpdateOrbSample(grid,true);lightReady=false;lastLightPoint=null;
  var layer=(LightLayer)grid.Children[5];
  AdvanceLight(map,new Point(130,160),70,.025);var blue=ActualLightFrame(grid,240);SaveLightFrame(blue,file+"-Blue.png");
  Check(layer.A.B>layer.A.R&&layer.B.B>layer.B.R,"reflection samples local blue instead of the monitor average");
  AdvanceLight(map,new Point(195,160),70,.025);var moving=ActualLightFrame(grid,240);
  Check(layer.Drift.X>.2&&PixelDifference(blue,moving)>1000,"moving on a uniform blue patch shifts a visible highlight, not just its hue");
  for(int i=0;i<36;i++){AdvanceLight(map,new Point(195,160),70,.025);if(i==2)SaveLightFrame(ActualLightFrame(grid,240),file+"-Glide.png");}
  Check(layer.Drift.Length==0,"drag reflection settles after stop");int count=layer.Changes;
  Check(!AdvanceLight(map,new Point(195,160),70,.025)&&layer.Changes==count,"idle material is not redrawn");
  for(int i=0;i<48;i++)AdvanceLight(map,new Point(690,160),70,.025);
  var warm=ActualLightFrame(grid,240);SaveLightFrame(warm,file+"-Amber.png");
  Check(layer.A.R>layer.A.B&&PixelDifference(blue,warm)>20000,"actual colored material follows local wallpaper");
  Check(Object.ReferenceEquals(((Image)grid.Children[4]).Source,layer.Neutral),"cached neutral reused during the drag");
  PaintLight(false);Check(Object.ReferenceEquals(((Image)grid.Children[4]).Source,layer.Original),"disabling reflections restores original 2.63 surface exactly");
  foreach(var st in new[]{OrbStyle.Glossy,OrbStyle.SmokedGlass,OrbStyle.ChromaticHalo,OrbStyle.Eclipse}){
   ClickCascade(SettingPage.OrbStyle,(int)st);grid.Width=grid.Height=240;UpdateOrbSample(grid,true);AdvanceLight(map,new Point(690,160),70,.025);
   var sample=ActualLightFrame(grid,240);var pixel=new byte[4];sample.CopyPixels(new Int32Rect(115,120,1,1),pixel,4,0);
   if(st==OrbStyle.ChromaticHalo)Check(pixel[3]>0&&pixel[3]<5,"halo center remains clear and hit-testable with wallpaper mode");
   if(st==OrbStyle.SmokedGlass)Check(pixel[3]>10&&pixel[3]<110,"smoked glass stays translucent with wallpaper mode");
  }
  grid.Width=grid.Height=oldSize;PaintLight(false);wallpaperReflections=flag;lightReady=false;lastLightPoint=null;glintOffset=new Vector();orbStyle=previous;SetOrbTint(wasTint);SwitchSettings(false,true);Collapse();
 }
 public void ExportWallpaperPreview(string input,string prefix,int pat=0,bool soft=false){
  if(pat<0||pat>=PatternChoices.Length)throw new ArgumentOutOfRangeException("pat");reflectionPattern=PatternChoices[pat];
  var tile=WallpaperLight.ReadSampleFile(input);if(tile==null)throw new IOException("Cannot decode preview input.");
  var map=new WallpaperLight.Map{Mode=2,Border=Colors.Black};map.Add(new WallpaperLight.Display{Area=new Rect(0,0,900,450),Texture=tile});
  orbStyle=soft?OrbStyle.SoftLight:OrbStyle.BlackOpal;if(soft)softLightPattern=PatternChoices[pat];PaintOrbTint(null);
  var grid=(Grid)orb.Content;grid.Width=grid.Height=240;UpdateOrbSample(grid,true);
  for(int i=0;i<=36;i++){
   double x=i<5?190:i<19?190+(i-4)*25:i<25?540+(i-18)*8:588;
   AdvanceLight(map,new Point(x,225),112,.04);SaveLightFrame(ActualLightFrame(grid,240),prefix+"-"+i.ToString("D2")+".png");
  }
 }
}
}