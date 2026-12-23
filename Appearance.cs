using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
namespace FrostLineLens {
sealed partial class LensWindow {
 const int SettingCount=8;
 enum IconLook { Windows=0, Outline=1, Mono=2 }
 IconLook iconLook;
 Color? orbTint,iconTint,iconDraft;
 bool iconBackground=true;
 // A zero-alpha pixel in a layered HWND can send mouse clicks to the desktop.
 // Keep a negligible alpha only inside intended shortcut hit areas.
 static readonly SolidColorBrush ShortcutHitFill=BrushFrom("#03000000");
 static readonly Color LightGlyph=Color.FromRgb(216,227,239),DarkGlyph=Color.FromRgb(38,45,54), GrayGlyph=Color.FromRgb(152,152,152);
 enum WallpaperContrast { Custom=0, LightInk=1, DarkInk=2, BrightWhite=3 }
 WallpaperContrast wallpaperContrast;
 readonly SolidColorBrush rootArcTone=BrushFrom("#C0C0CE"), rootTipTone=BrushFrom("#DEDEE8"),
  branchArcTone=BrushFrom("#BEC3CFDE"), branchTipTone=BrushFrom("#B9D2D9E5"),
  wingArcTone=BrushFrom("#9AC0CBDD"), captionTone=BrushFrom("#E1E3E9");
 static readonly Color InkDark=Color.FromRgb(21,23,28);
 bool BrightWhiteActive {get{return wallpaperContrast==WallpaperContrast.BrightWhite;}}
 Color? EffectiveIconColor {get{return iconDraft??((wallpaperContrast==WallpaperContrast.LightInk||BrightWhiteActive)?Colors.White:wallpaperContrast==WallpaperContrast.DarkInk?InkDark:iconTint);}}
 void UpdateWallpaperBrushes(){
  bool dark=wallpaperContrast==WallpaperContrast.DarkInk, light=(wallpaperContrast==WallpaperContrast.LightInk||BrightWhiteActive);
  rootArcTone.Color=dark?InkDark:light?Colors.White:Color.FromRgb(192,192,206);
  rootTipTone.Color=dark?InkDark:light?Colors.White:Color.FromRgb(222,222,232);
  branchArcTone.Color=dark?InkDark:light?Colors.White:Color.FromArgb(190,195,207,222);
  branchTipTone.Color=dark?InkDark:light?Colors.White:Color.FromArgb(185,210,217,229);
  wingArcTone.Color=dark?InkDark:light?Colors.White:Color.FromArgb(154,192,203,221);
  captionTone.Color=dark?InkDark:light?Colors.White:Color.FromRgb(225,227,233);
 }
 void ApplyWallpaperContrast(WallpaperContrast contrast){
  wallpaperContrast=contrast;UpdateWallpaperBrushes();RefreshIconTint();RefreshCascade();RenderMotion(phase,extraPhase);
  foreach(var layer in ShownSettings())RenderCascadeOpen(layer,layer.MotionTime);
 }
 void PaintGlyph(Button button){
  var grid=button.Content as Grid;
  if(grid==null||grid.Children.Count!=3)return;
  var glyph=grid.Children[1] as System.Windows.Shapes.Path;
  var plate=grid.Children[0] as System.Windows.Shapes.Ellipse;
  if(glyph==null||plate==null||plate.StrokeThickness==0)return;
  grid.Opacity=BrightWhiteActive?1:glassOpacity;
  var tint=EffectiveIconColor;
  bool dark=tint.HasValue&&(54*tint.Value.R+183*tint.Value.G+19*tint.Value.B)<256*86;
  var image=(Image)grid.Children[2];
  bool colorWindows=image.Visibility==Visibility.Visible&&(iconLook==IconLook.Windows||(image.Tag is IconArtState&&((IconArtState)image.Tag).Custom!=null));
  plate.Fill=iconBackground?(dark&&!colorWindows?BrushFrom("#90CCD6E0"):BrushFrom("#241D1E21")):ShortcutHitFill;
  plate.Stroke=!iconBackground?Brushes.Transparent:grid is IconPlateGrid?Linear("#19434447","#293A3C41"):button.IsMouseOver||button.IsKeyboardFocused?(Brush)BrushFrom("#8A8B92"):Linear("#19434447","#293A3C41");
  var smooth=grid as IconPlateGrid;if(smooth!=null){smooth.HoverColor=dark?Color.FromRgb(57,65,76):Color.FromRgb(194,213,233);smooth.Refresh();}
  glyph.Stroke=tint.HasValue?(Brush)new SolidColorBrush(tint.Value):BrushFrom(button.IsMouseOver||button.IsKeyboardFocused?"#F2FAFF":"#CBD3E2");
 }
 void SetIconBackground(bool value){
  iconBackground=value;
  foreach(var item in items)if(item!=null)PaintGlyph(item);
  foreach(var layer in ShownSettings())foreach(var n in layer.Nodes)PaintGlyph(n.Button);
  foreach(var visual in ShownWingVisuals()){var b=visual as Button;if(b!=null)PaintGlyph(b);}
  QueueMask();SaveSettings();
 }
 void RefreshIconTint(){
  outlineIcons.Clear();grayIcons.Clear();
  foreach(var item in items)if(item!=null){PaintGlyph(item);UpdateIcon(Array.IndexOf(items,item));}
  foreach(var layer in ShownSettings())foreach(var n in layer.Nodes)PaintGlyph(n.Button);
  foreach(var visual in ShownWingVisuals()){var b=visual as Button;if(b!=null){var s=ButtonIconState(b);SetArt(b,b.Tag as string,s==null?null:s.Custom,s==null?null:s.BranchLink);}}
 }
 readonly Dictionary<ImageSource,ImageSource> grayIcons=new Dictionary<ImageSource,ImageSource>();
 readonly Dictionary<ImageSource,ImageSource> outlineIcons=new Dictionary<ImageSource,ImageSource>();
 static string[] IconLookNames {get{return new[]{ L10n.T("Значки Windows","Windows icons"),L10n.T("Контуры","Outline icons"),L10n.T("Монохром","Monochrome") };}}
 string AppearanceLabel {get{return IconLookNames[(int)iconLook];}}
 void LoadAppearance(XElement root){
  focusBackdrop=(string)root.Attribute("focusBackdrop")=="1";focusBackdropSuppressed=focusBackdropUnavailable=false;
  parallelArcs=(string)root.Attribute("parallelArcs")=="1";
  iconBackground=(string)root.Attribute("iconBackground")!="0";
  int contrast;wallpaperContrast=int.TryParse((string)root.Attribute("wallpaperContrast"),out contrast)&&contrast>=0&&contrast<=3?(WallpaperContrast)contrast:WallpaperContrast.Custom;
  UpdateWallpaperBrushes();
  LoadOrbStyle(root);LoadRevealMode(root);LoadMotionStyle(root);LoadIconHoverStyle(root);
  LoadLayoutDimensions(root);
  int value;iconLook=int.TryParse((string)root.Attribute("iconLook"),out value)&&value>=0&&value<=2?(IconLook)value:IconLook.Windows;
  iconTint=null;iconDraft=null;Color parsed;
  if(OrbColorDialog.TryHex((string)root.Attribute("iconColor"),out parsed))iconTint=parsed;
  outlineIcons.Clear();grayIcons.Clear();
  orbTint=null;string raw=(string)root.Attribute("orbColor");
  if(string.IsNullOrWhiteSpace(raw)||raw.Length!=7||raw[0]!='#')return;
  try {orbTint=(Color)ColorConverter.ConvertFromString(raw);}catch(FormatException){}
 }
 void StoreAppearance(XElement root){
  if(focusBackdrop)root.SetAttributeValue("focusBackdrop","1");
  if(parallelArcs)root.SetAttributeValue("parallelArcs","1");
  root.SetAttributeValue("iconBackground",iconBackground?"1":"0");
  StoreOrbStyle(root);StoreRevealMode(root);StoreMotionStyle(root);StoreIconHoverStyle(root);
  StoreLayoutDimensions(root);
  root.SetAttributeValue("iconLook",(int)iconLook);
  if(wallpaperContrast!=WallpaperContrast.Custom)root.SetAttributeValue("wallpaperContrast",(int)wallpaperContrast);
  if(orbTint.HasValue)root.SetAttributeValue("orbColor",Hex(orbTint.Value));
  if(iconTint.HasValue)root.SetAttributeValue("iconColor",Hex(iconTint.Value));
 }
 static string Hex(Color c){return string.Format("#{0:X2}{1:X2}{2:X2}",c.R,c.G,c.B);}
 ImageSource PickIconArt(string target){return PickIconArt(target,iconLook);}
 ImageSource PickIconArt(string target,IconLook look,int pixelBucket=64){
  if(target==null)return null;
  string key=target+"\u001f"+pixelBucket.ToString(System.Globalization.CultureInfo.InvariantCulture);
  ImageSource source;
  if(!iconCache.TryGetValue(key,out source)){
   if(iconCache.Count>=96){iconCache.Clear();grayIcons.Clear();outlineIcons.Clear();}
   source=ShortcutIcon.Load(target,pixelBucket);iconCache[key]=source;
  }
  if(source==null||look==IconLook.Windows)return source;
  if(look==IconLook.Outline){
   ImageSource outlines;
   if(!outlineIcons.TryGetValue(source,out outlines)){outlines=OutlineIcon(source as BitmapSource,EffectiveIconColor,BrightWhiteActive);outlineIcons[source]=outlines;}
   return outlines;
  }
  ImageSource gray;
  if(!grayIcons.TryGetValue(source,out gray)){gray=Desaturate(source as BitmapSource,EffectiveIconColor,BrightWhiteActive);grayIcons[source]=gray;}
  return gray;
 }
 // Request a good original frame for the actual physical art size. Bucket changes
 // are rare; animation does not change layout Width/Height and never re-extracts icons.
 sealed class IconArtState{internal string Target,Custom;internal Branch BranchLink;internal IconLook Look;internal int Bucket;}
 static int ArtBucket(Image art){
  var dpi=VisualTreeHelper.GetDpi(art);
  double w=double.IsNaN(art.Width)?Math.Max(22,art.ActualWidth):art.Width;
  double h=double.IsNaN(art.Height)?Math.Max(22,art.ActualHeight):art.Height;
  return ShortcutIcon.Bucket((int)Math.Ceiling(Math.Max(w*dpi.DpiScaleX,h*dpi.DpiScaleY)*1.25));
 }
 ImageSource SelectIconArt(Image art,string target,IconLook look){
  var state=art.Tag as IconArtState;
  if(state==null){
   state=new IconArtState();art.Tag=state;
   RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.HighQuality);
   art.Loaded+=(sender,args)=>RefreshIconArt(art);
   art.SizeChanged+=(sender,args)=>RefreshIconArt(art);
  }
  state.Target=target;state.Look=look;state.Bucket=ArtBucket(art);
  return PickIconArt(target,look,state.Bucket);
 }
 void RefreshIconArt(Image art){
  var state=art.Tag as IconArtState;if(state==null||state.Target==null)return;
  int bucket=ArtBucket(art);if(bucket==state.Bucket)return;
  state.Bucket=bucket;var image=PickIconArt(state.Target,state.Look,bucket);
  art.Source=image;art.Visibility=image==null?Visibility.Collapsed:Visibility.Visible;
  var grid=art.Parent as Grid;if(grid!=null&&grid.Children.Count==3)
   grid.Children[1].Visibility=image==null?Visibility.Visible:Visibility.Collapsed;
 }
 void RefreshVisibleIconResolution(){
  foreach(var button in canvas.Children.OfType<Button>()){
   var grid=button.Content as Grid;if(grid!=null&&grid.Children.Count==3&&grid.Children[2] is Image){RefreshIconArt((Image)grid.Children[2]);RefreshIconPlate(grid);}
  }
  if(favoriteStrip!=null)foreach(var button in favoriteStrip.Children.OfType<Button>()){
   var grid=button.Content as Grid;if(grid!=null&&grid.Children.Count==3&&grid.Children[2] is Image){RefreshIconArt((Image)grid.Children[2]);RefreshIconPlate(grid);}
  }
 }
 static BitmapSource OutlineIcon(BitmapSource b,Color? tint=null,bool bright=false){
  if(b==null)return null;
  var raw=b.Format==PixelFormats.Bgra32?b:new FormatConvertedBitmap(b,PixelFormats.Bgra32,null,0);
  int w=raw.PixelWidth,h=raw.PixelHeight,stride=w*4;
  if(w<2||h<2)return null;
  byte[] input=new byte[stride*h],result=new byte[stride*h];raw.CopyPixels(input,stride,0);
  int r=Math.Max(1,(int)Math.Round(Math.Min(w,h)/40.0));int[] dx={-r,r,0,0},dy={0,0,-r,r};var c=tint??LightGlyph;
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){
   int i=y*stride+x*4,a=input[i+3];if(a<28)continue;
   int edge=0,detail=0;
   for(int k=0;k<4;k++){
    int u=x+dx[k],v=y+dy[k];
    if(u<0||u>=w||v<0||v>=h){edge=a;continue;}
    int j=v*stride+u*4,other=input[j+3];
    edge=Math.Max(edge,a-other);
    if(k%2==1&&other>160&&a>160)
     detail=Math.Max(detail,Math.Max(Math.Abs(input[i]-input[j]),Math.Max(Math.Abs(input[i+1]-input[j+1]),Math.Abs(input[i+2]-input[j+2]))));
   }
   int alpha=Math.Min(a,Math.Max(Math.Max(0,edge-24)*2,Math.Max(0,detail-48)*11/10));
   if(alpha==0)continue;
   if(bright)alpha=Math.Min(a,alpha*3/2);
   result[i]=c.B;result[i+1]=c.G;result[i+2]=c.R;result[i+3]=(byte)alpha;
  }
  var image=BitmapSource.Create(w,h,raw.DpiX,raw.DpiY,PixelFormats.Bgra32,null,result,stride);
  image.Freeze();return image;
 }
 string FallbackGlyph(string target){
  if(target.StartsWith("ms-settings:",StringComparison.OrdinalIgnoreCase))return paths[4];
  Uri uri;
  if(Uri.TryCreate(target,UriKind.Absolute,out uri)&&(uri.Scheme=="http"||uri.Scheme=="https"))return paths[1];
  switch(System.IO.Path.GetExtension(target).ToLowerInvariant()){
   case ".url":return paths[1];
   case ".exe":case ".lnk":case ".appref-ms":return "M4 5 L20 5 20 19 4 19 Z M4 9 L20 9 M7 7 L8 7";
   case ".mp3":case ".wav":case ".flac":case ".m4a":return paths[2];
   default:return ShortcutIcon.IsLocalDirectory(target)?FolderGlyph:FileGlyph;
  }
 }
 static BitmapSource Desaturate(BitmapSource b,Color? tint=null,bool bright=false){
  if(b==null)return null;
  var raw=b.Format==PixelFormats.Bgra32?b:new FormatConvertedBitmap(b,PixelFormats.Bgra32,null,0);
  int stride=raw.PixelWidth*4;var bytes=new byte[stride*raw.PixelHeight];raw.CopyPixels(bytes,stride,0);
  for(int i=0;i<bytes.Length;i+=4){
   int l=(54*bytes[i+2]+183*bytes[i+1]+19*bytes[i])>>8;
      byte gray=(byte)((l*4+255)/5);
   if(!tint.HasValue){bytes[i]=bytes[i+1]=bytes[i+2]=gray;}
   else{
    var c=tint.Value;
    // Keep source luminance as a shade of the chosen color, leaving alpha intact.
    var weight=bright?.90+.10*l/255:.62+.38*l/255;
    bytes[i]=(byte)(c.B*weight);bytes[i+1]=(byte)(c.G*weight);bytes[i+2]=(byte)(c.R*weight);
   }
  }
  var result=BitmapSource.Create(raw.PixelWidth,raw.PixelHeight,raw.DpiX,raw.DpiY,PixelFormats.Bgra32,null,bytes,stride);
  result.Freeze();return result;
 }
 static string Tint(string hex,Color? tint,double mix){
  if(!tint.HasValue)return hex;
  var dark=(Color)ColorConverter.ConvertFromString(hex);var c=tint.Value;
  return Hex(Color.FromRgb((byte)(dark.R*(1-mix)+c.R*mix),(byte)(dark.G*(1-mix)+c.G*mix),(byte)(dark.B*(1-mix)+c.B*mix)));
 }
 Brush Material(Color? tint){
  return Shade(.50,.96,.80,Tint("#3B3B40",tint,.57),0.0,Tint("#303035",tint,.46),.37,
   Tint("#1C1C20",tint,.29),.64,Tint("#121214",tint,.16),.94);
 }
 void SetOrbTint(Color? color){
  orbTint=color;PaintOrbTint(color);
 }
 void PaintOrbTint(Color? color){
  foreach(var button in new[]{orb,settingDisk}){
   if(button==null)continue;var grid=(Grid)button.Content;
   ApplyOrbSurface(grid,color);
  }
  SyncLight();
 }
 public void ExportAppIcon(string file){
  var art=(Grid)RoundButton(54,true,"M12 12").Content;
  art.Opacity=1;
  art.Measure(new Size(54,54));art.Arrange(new Rect(0,0,54,54));art.UpdateLayout();
  var render=new DrawingVisual();
  using(var dc=render.RenderOpen())dc.DrawRectangle(new VisualBrush(art),null,new Rect(3,3,58,58));
  var sizes=new[]{16,20,24,32,40,48,64,96,128,256};
  var frames=new List<byte[]>();
  foreach(int size in sizes){
   var bmp=new RenderTargetBitmap(size,size,size*1.5,size*1.5,PixelFormats.Pbgra32);
   bmp.Render(render);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
   using(var buffer=new System.IO.MemoryStream()){png.Save(buffer);frames.Add(buffer.ToArray());}
   if(size==256)System.IO.File.WriteAllBytes(System.IO.Path.ChangeExtension(file,"png"),frames[frames.Count-1]);
  }
  using(var writer=new System.IO.BinaryWriter(System.IO.File.Create(file))){
   writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)sizes.Length);
   int offset=6+16*sizes.Length;
   for(int i=0;i<sizes.Length;i++){
    writer.Write((byte)(sizes[i]%256));writer.Write((byte)(sizes[i]%256));
    writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)32);
    writer.Write(frames[i].Length);writer.Write(offset);
    offset+=frames[i].Length;
   }
   foreach(var frameData in frames)writer.Write(frameData);
  }
 }
 void TestAppearance(){
  Color parsed;Check(OrbColorDialog.TryHex("#01A0FF",out parsed)&&parsed.R==1&&parsed.G==160&&parsed.B==255&&!OrbColorDialog.TryHex("#GGGGGG",out parsed),"RGB hex parsing");var keep=iconLook;var color=orbTint;var keepIcon=iconTint;iconTint=null;RefreshIconTint();
  iconLook=IconLook.Windows;
  var live=PickIconArt("explorer.exe") as BitmapSource;Check(live!=null&&live.PixelWidth>0,"real icon style");
    iconLook=IconLook.Outline;
  var outline=PickIconArt("explorer.exe") as BitmapSource;
  Check(outline!=null&&outline.IsFrozen&&!Object.ReferenceEquals(outline,live)&&Object.ReferenceEquals(outline,PickIconArt("explorer.exe")),"actual Windows icon outlined and cached");
  var sample=new byte[9*9*4];
  for(int y=2;y<7;y++)for(int x=2;x<7;x++)sample[(y*9+x)*4+3]=255;
  var test=OutlineIcon(BitmapSource.Create(9,9,96,96,PixelFormats.Bgra32,null,sample,36));
  test.CopyPixels(sample,36,0);
  Check(sample[(4*9+2)*4+3]>0&&sample[(4*9+4)*4+3]==0&&sample[3]==0,"bright true edges with transparent interior/background");
  Check(FallbackGlyph(@"C:\Missing\AlanWake.exe")!=FolderGlyph,"missing executable never gets a folder fallback");
  iconLook=IconLook.Mono;var gray=PickIconArt("explorer.exe") as BitmapSource;
  Check(gray!=null&&!Object.ReferenceEquals(live,gray)&&gray.IsFrozen,"mono real-icon variant");
  var pix=new byte[gray.PixelWidth*gray.PixelHeight*4];gray.CopyPixels(pix,gray.PixelWidth*4,0);
  bool found=false;for(int i=0;i<pix.Length;i+=4){if(pix[i+3]==0)continue;found=true;Check(pix[i]==pix[i+1]&&pix[i+1]==pix[i+2],"mono color channels");}
  Check(found,"mono image alpha");
  var original=((System.Windows.Shapes.Ellipse)((Grid)orb.Content).Children[2]).Fill;
  SetOrbTint(Color.FromRgb(52,137,231));Check(!Object.ReferenceEquals(original,((System.Windows.Shapes.Ellipse)((Grid)orb.Content).Children[2]).Fill),"selected RGB recolors lens");
  var root=new XElement("lens");StoreAppearance(root);
  LoadAppearance(XElement.Parse(root.ToString()));Check(iconLook==IconLook.Mono&&orbTint.HasValue&&Hex(orbTint.Value)=="#3489E7","appearance XML roundtrip");
  LoadAppearance(new XElement("lens"));Check(iconLook==IconLook.Windows&&!orbTint.HasValue,"earlier profile defaults");
  iconLook=keep;SetOrbTint(color);iconTint=keepIcon;RefreshIconTint();
 }
}}
