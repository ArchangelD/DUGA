using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

namespace FrostLineLens {
static class ShortcutIcon {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct ShellInfo {
  public IntPtr Icon; public int Index; public uint Attributes;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string Name;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)] public string Type;
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern IntPtr SHGetFileInfoW(string path,uint attributes,out ShellInfo info,uint size,uint flags);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern uint ExtractIconExW(string file,int index,out IntPtr large,IntPtr small,uint count);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern uint PrivateExtractIconsW(string file,int index,int cx,int cy,[Out] IntPtr[] icons,[Out] uint[] ids,uint count,uint flags);
 [DllImport("shlwapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int AssocQueryStringW(uint flags,uint kind,string assoc,string extra,StringBuilder buffer,ref uint length);
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
 [ComImport,Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ShellImageList {
  [PreserveSig]int Add(IntPtr image,IntPtr mask,out int index);
  [PreserveSig]int ReplaceIcon(int index,IntPtr icon,out int result);
  [PreserveSig]int SetOverlayImage(int image,int overlay);
  [PreserveSig]int Replace(int index,IntPtr image,IntPtr mask);
  [PreserveSig]int AddMasked(IntPtr image,int mask,out int index);
  [PreserveSig]int Draw(IntPtr parameters);
  [PreserveSig]int Remove(int index);
  [PreserveSig]int GetIcon(int index,uint flags,out IntPtr icon);
 }
 [DllImport("shell32.dll",ExactSpelling=true)] static extern int SHGetImageList(int kind,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out ShellImageList list);
 // Map PE resources as data, never execute a target, run an installer or load its code.
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr LoadLibraryExW(string file,IntPtr reserved,uint flags);
 [DllImport("kernel32.dll")]static extern bool FreeLibrary(IntPtr module);
 delegate bool EnumNames(IntPtr module,IntPtr type,IntPtr name,IntPtr param);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool EnumResourceNamesW(IntPtr module,IntPtr type,EnumNames callback,IntPtr param);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindResourceW(IntPtr module,IntPtr name,IntPtr type);
 [DllImport("kernel32.dll")]static extern uint SizeofResource(IntPtr module,IntPtr resource);
 [DllImport("kernel32.dll")]static extern IntPtr LoadResource(IntPtr module,IntPtr resource);
 [DllImport("kernel32.dll")]static extern IntPtr LockResource(IntPtr resource);

 public static int Bucket(int pixels){return pixels<=32?32:pixels<=64?64:pixels<=128?128:256;}
 static BitmapSource Take(IntPtr h){
  if(h==IntPtr.Zero)return null;
  try {var b=Imaging.CreateBitmapSourceFromHIcon(h,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());b.Freeze();return b;}
  finally {DestroyIcon(h);}
 }
 static string Local(string raw){
  string p=Environment.ExpandEnvironmentVariables((raw??"").Trim().Trim('"'));
  if(p.Length<3||!char.IsLetter(p[0])||p[1]!=':'||(p[2]!='\\'&&p[2]!='/')||p.IndexOf(':',2)>=0)return null;
  p=Path.GetFullPath(p);var t=new DriveInfo(Path.GetPathRoot(p)).DriveType;
  if(t!=DriveType.Fixed&&t!=DriveType.Removable&&t!=DriveType.Ram)return null;
  for(string q=p;q!=null;q=Path.GetDirectoryName(q))
    if((File.GetAttributes(q)&FileAttributes.ReparsePoint)!=0)return null;
  return p;
 }
 static string TryLocal(string raw){try{return Local(raw);}catch(Exception){return null;}}
 public static bool IsLocalDirectory(string target){try{var p=Local(target);return p!=null&&Directory.Exists(p);}catch(Exception){return false;}}

 static int SizeRank(int actual,int wanted){return actual>=wanted?actual-wanted:10000+wanted-actual;}
 static BitmapSource FromICO(string p,int desired){
  using(var stream=File.Open(p,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   if(stream.Length>32L*1024*1024)return null;
   var decoder=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
   BitmapSource best=null;int score=int.MaxValue,depth=-1;
   foreach(var frame in decoder.Frames){
    int w=frame.PixelWidth,h=frame.PixelHeight;if(w<1||h<1||w>512||h>512)continue;
    int rank=SizeRank(Math.Min(w,h),desired);
    if(rank<score||(rank==score&&frame.Format.BitsPerPixel>depth)){best=frame;score=rank;depth=frame.Format.BitsPerPixel;}
   }
   if(best!=null)best.Freeze();return best;
  }
 }
 static int ReadBE(byte[] b,int at){return b[at]<<24|b[at+1]<<16|b[at+2]<<8|b[at+3];}
 static BitmapSource FromPNG(string p,int desired){
  using(var stream=File.Open(p,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   if(stream.Length<24||stream.Length>32L*1024*1024)return null;
   var header=new byte[24];if(stream.Read(header,0,24)!=24||header[0]!=137||header[1]!=80||header[2]!=78||header[3]!=71)return null;
   int w=ReadBE(header,16),h=ReadBE(header,20);if(w<1||h<1||w>8192||h>8192)return null;stream.Position=0;
   var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=stream;
   if(Math.Max(w,h)>desired){if(w>=h)img.DecodePixelWidth=desired;else img.DecodePixelHeight=desired;}
   img.EndInit();img.Freeze();return img;
  }
 }
 static int EmbeddedIconSize(string p,int index,int desired){
  IntPtr module=LoadLibraryExW(p,IntPtr.Zero,0x22);
  if(module==IntPtr.Zero)return 0;
  try{
   var type=new IntPtr(14);IntPtr resource=IntPtr.Zero;
   if(index<0){if(index==int.MinValue||-index>65535)return 0;resource=FindResourceW(module,new IntPtr(-index),type);}
   else{
    int current=0;EnumNames callback=(m,t,n,unused)=>{if(current++!=index)return true;resource=FindResourceW(m,n,t);return false;};
    EnumResourceNamesW(module,type,callback,IntPtr.Zero);GC.KeepAlive(callback);
   }
   if(resource==IntPtr.Zero)return 0;
   uint bytes=SizeofResource(module,resource);var data=LockResource(LoadResource(module,resource));if(data==IntPtr.Zero||bytes<6)return 0;
   int count=(ushort)Marshal.ReadInt16(data,4);if(count<1||count>1024||bytes<6+14*count)return 0;
   int best=0,score=int.MaxValue,depth=-1;
   for(int i=0;i<count;i++){
    int at=6+i*14,w=Marshal.ReadByte(data,at),h=Marshal.ReadByte(data,at+1);if(w==0)w=256;if(h==0)h=256;
    int size=Math.Min(w,h),rank=SizeRank(size,desired),bpp=(ushort)Marshal.ReadInt16(data,at+6);
    if(rank<score||rank==score&&bpp>depth){best=size;score=rank;depth=bpp;}
   }
   return best;
  }finally{FreeLibrary(module);}
 }
 static BitmapSource Embedded(string p,int index,int desired){
  int size=EmbeddedIconSize(p,index,desired);if(size<1)return null;
  var icons=new IntPtr[1];var ids=new uint[1];
  uint result=PrivateExtractIconsW(p,index,size,size,icons,ids,1,0);
  if(result==1)return Take(icons[0]);if(icons[0]!=IntPtr.Zero)DestroyIcon(icons[0]);return null;
 }
 static BitmapSource ExtractSpecified(string p,int index,int desired){
  if(p==null)return null;
  try{
   var ext=Path.GetExtension(p);
   if(ext.Equals(".ico",StringComparison.OrdinalIgnoreCase))return FromICO(p,desired);
   if(ext.Equals(".png",StringComparison.OrdinalIgnoreCase))return FromPNG(p,desired);
   var actual=Embedded(p,index,desired);if(actual!=null)return actual;
   // Legacy extraction preserves explicit icon index on unfamiliar resource containers.
   IntPtr h;ExtractIconExW(p,index,out h,IntPtr.Zero,1);return Take(h);
  }catch(Exception){return null;}
 }
 static bool JumboPadded(BitmapSource b){
  if(b==null||b.PixelWidth<128||b.PixelHeight<128)return false;
  var raw=b.Format==PixelFormats.Bgra32?b:new FormatConvertedBitmap(b,PixelFormats.Bgra32,null,0);
  int w=raw.PixelWidth,h=raw.PixelHeight;var a=new byte[w*h*4];raw.CopyPixels(a,w*4,0);
  int loX=w,loY=h,hiX=-1,hiY=-1;
  for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(a[(y*w+x)*4+3]>16){loX=Math.Min(loX,x);loY=Math.Min(loY,y);hiX=Math.Max(hiX,x);hiY=Math.Max(hiY,y);}
  // Old shell providers put a small icon in the top-left of a transparent jumbo cell.
  return hiX<0||((hiX-loX+1)<w*.58&&(hiY-loY+1)<h*.58);
 }
 static BitmapSource FromShellList(int index,int listKind){
  ShellImageList list=null;
  try{var iid=typeof(ShellImageList).GUID;IntPtr h;
   if(SHGetImageList(listKind,ref iid,out list)!=0||list==null)return null;
   if(list.GetIcon(index,1,out h)!=0){if(h!=IntPtr.Zero)DestroyIcon(h);return null;}
   return Take(h);
  }catch(Exception){return null;}
  finally{if(list!=null&&Marshal.IsComObject(list))Marshal.ReleaseComObject(list);}
 }
 static BitmapSource FromFile(string p,int desired){
  if(p==null)return null;
  var ext=Path.GetExtension(p);
  try{
   if(ext.Equals(".ico",StringComparison.OrdinalIgnoreCase))return FromICO(p,desired);
   if(ext.Equals(".png",StringComparison.OrdinalIgnoreCase))return FromPNG(p,desired);
   if(ext.Equals(".exe",StringComparison.OrdinalIgnoreCase)||ext.Equals(".dll",StringComparison.OrdinalIgnoreCase)||ext.Equals(".icl",StringComparison.OrdinalIgnoreCase)){
    var embedded=Embedded(p,0,desired);if(embedded!=null)return embedded;
   }
  }catch(Exception){}
  ShellInfo s;
  if(SHGetFileInfoW(p,0,out s,(uint)Marshal.SizeOf(typeof(ShellInfo)),0x4000)!=IntPtr.Zero){
   if(desired>48){var jumbo=FromShellList(s.Index,4);if(jumbo!=null&&!JumboPadded(jumbo))return jumbo;}
   var larger=FromShellList(s.Index,desired>32?2:0);if(larger!=null)return larger;
  }
  SHGetFileInfoW(p,0,out s,(uint)Marshal.SizeOf(typeof(ShellInfo)),0x100);return Take(s.Icon);
 }
 static ImageSource Browser(string protocol,int desired){
  uint n=2048;var b=new StringBuilder((int)n);
  return AssocQueryStringW(0x1000,2,protocol,"open",b,ref n)==0?FromFile(TryLocal(b.ToString()),desired):null;
 }
 static string Prop(object o,string key){return Convert.ToString(o.GetType().InvokeMember(key,BindingFlags.GetProperty,null,o,null));}
 static ImageSource Link(string p,int desired){
  object w=null,l=null;
  try{
   w=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
   l=w.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,w,new object[]{p});
   string spec=Prop(l,"IconLocation");int comma=spec.LastIndexOf(','),index=0;
   string iconPath=comma>0&&int.TryParse(spec.Substring(comma+1),out index)?spec.Substring(0,comma):spec;
   var custom=ExtractSpecified(TryLocal(iconPath),index,desired);if(custom!=null)return custom;
   string dst=TryLocal(Prop(l,"TargetPath"));if(dst==null)return null;
   string ext=Path.GetExtension(dst);
   if(ext.Equals(".lnk",StringComparison.OrdinalIgnoreCase))return null;
   return ext.Equals(".url",StringComparison.OrdinalIgnoreCase)?UrlFile(dst,desired):FromFile(dst,desired);
  }finally{
   if(l!=null&&Marshal.IsComObject(l))Marshal.ReleaseComObject(l);
   if(w!=null&&Marshal.IsComObject(w))Marshal.ReleaseComObject(w);
  }
 }
 static ImageSource UrlFile(string p,int desired){
  try{
   if(new FileInfo(p).Length<=65536){string icon=null;int index=0;
    foreach(var line in File.ReadAllLines(p)){
     int at=line.IndexOf('=');if(at<1)continue;string key=line.Substring(0,at).Trim(),value=line.Substring(at+1).Trim();
     if(key.Equals("IconFile",StringComparison.OrdinalIgnoreCase))icon=value;
     else if(key.Equals("IconIndex",StringComparison.OrdinalIgnoreCase))int.TryParse(value,out index);
    }
    var custom=ExtractSpecified(TryLocal(icon),index,desired);if(custom!=null)return custom;
   }
  }catch(Exception){}
  return Browser("https",desired);
 }
 public static ImageSource Load(string target,int desiredPixels=64){
  try{
   int desired=Math.Max(16,Math.Min(256,desiredPixels));string t=(target??"").Trim().Trim('"');Uri u;
   if(Uri.TryCreate(t,UriKind.Absolute,out u)&&(u.Scheme=="http"||u.Scheme=="https"))return Browser(u.Scheme,desired);
   string win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
   if(t.StartsWith("ms-settings:",StringComparison.OrdinalIgnoreCase))t=Path.Combine(win,@"ImmersiveControlPanel\SystemSettings.exe");
   else if(t.Equals("explorer.exe",StringComparison.OrdinalIgnoreCase))t=Path.Combine(win,"explorer.exe");
   else if(t.Equals("notepad.exe",StringComparison.OrdinalIgnoreCase))t=Path.Combine(Environment.SystemDirectory,"notepad.exe");
   string p=Local(t);if(p==null)return null;
   string ext=Path.GetExtension(p);
   if(ext.Equals(".lnk",StringComparison.OrdinalIgnoreCase))return Link(p,desired);
   if(ext.Equals(".url",StringComparison.OrdinalIgnoreCase))return UrlFile(p,desired);
   return FromFile(p,desired);
  }catch(Exception){return null;}
 }
}}
