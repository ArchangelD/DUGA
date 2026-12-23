using System;
using System.Linq;
using System.Reflection;
using System.Windows.Media.Imaging;

namespace FrostLineLens {
static class DugaBrand {
 static BitmapFrame[] frames;
 static BitmapFrame[] Frames(){
  if(frames!=null)return frames;
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("DUGA.Brand.ico")){
   if(stream==null)return frames=new BitmapFrame[0]; // test harnesses may omit app resources
   var codec=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
   frames=codec.Frames.ToArray();
   foreach(var frame in frames)if(frame.CanFreeze)frame.Freeze();
   return frames;
  }
 }
 internal static BitmapFrame AtSize(int size){
  return Frames().OrderBy(f=>f.PixelWidth<size?1:0).ThenBy(f=>Math.Abs(f.PixelWidth-size)).FirstOrDefault();
 }
}
}
