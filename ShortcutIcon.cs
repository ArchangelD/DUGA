using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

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
 [DllImport("shlwapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int AssocQueryStringW(uint flags,uint kind,string assoc,string extra,StringBuilder buffer,ref uint length);
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
 static ImageSource Take(IntPtr h){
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
 public static bool IsLocalDirectory(string target){try{var p=Local(target);return p!=null&&Directory.Exists(p);}catch(Exception){return false;}}
 static ImageSource FromFile(string p){
  if(p==null)return null;
  ShellInfo s;SHGetFileInfoW(p,0,out s,(uint)Marshal.SizeOf(typeof(ShellInfo)),0x100);return Take(s.Icon);
 }
 static ImageSource Browser(string protocol){
  uint n=2048;var b=new StringBuilder((int)n);
  return AssocQueryStringW(0x1000,2,protocol,"open",b,ref n)==0?FromFile(Local(b.ToString())):null;
 }
 static string Prop(object o,string key){return Convert.ToString(o.GetType().InvokeMember(key,BindingFlags.GetProperty,null,o,null));}
 static ImageSource Link(string p){
  object w=null,l=null;
  try{
   w=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
   l=w.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,w,new object[]{p});
   string dst=Local(Prop(l,"TargetPath"));
   if(dst==null)return null;
   string spec=Prop(l,"IconLocation");int comma=spec.LastIndexOf(','),index;
   if(comma>0&&int.TryParse(spec.Substring(comma+1),out index)){
    try{string f=Local(spec.Substring(0,comma));if(f!=null){IntPtr h;ExtractIconExW(f,index,out h,IntPtr.Zero,1);var actual=Take(h);if(actual!=null)return actual;}}
    catch(IOException){}catch(UnauthorizedAccessException){}
   }
   string ext=Path.GetExtension(dst);
   if(ext.Equals(".lnk",StringComparison.OrdinalIgnoreCase))return null;
   return ext.Equals(".url",StringComparison.OrdinalIgnoreCase)?Browser("https"):FromFile(dst);
  }finally{
   if(l!=null&&Marshal.IsComObject(l))Marshal.ReleaseComObject(l);
   if(w!=null&&Marshal.IsComObject(w))Marshal.ReleaseComObject(w);
  }
 }
 public static ImageSource Load(string target){
  try{
   string t=(target??"").Trim().Trim('"');Uri u;
   if(Uri.TryCreate(t,UriKind.Absolute,out u)&&(u.Scheme=="http"||u.Scheme=="https"))return Browser(u.Scheme);
   string win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
   if(t.StartsWith("ms-settings:",StringComparison.OrdinalIgnoreCase))t=Path.Combine(win,@"ImmersiveControlPanel\SystemSettings.exe");
   else if(t.Equals("explorer.exe",StringComparison.OrdinalIgnoreCase))t=Path.Combine(win,"explorer.exe");
   else if(t.Equals("notepad.exe",StringComparison.OrdinalIgnoreCase))t=Path.Combine(Environment.SystemDirectory,"notepad.exe");
   string p=Local(t);if(p==null)return null;
   string ext=Path.GetExtension(p);
   if(ext.Equals(".lnk",StringComparison.OrdinalIgnoreCase))return Link(p);
   if(ext.Equals(".url",StringComparison.OrdinalIgnoreCase))return Browser("https");
   return FromFile(p);
  }catch(Exception){return null;}
 }
}}
