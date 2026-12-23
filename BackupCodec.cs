using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
namespace FrostLineLens {
static class BackupCodec {
 public const int MaxChildren=64; const int Cap=32*1024*1024;
 const string Format="FrostLineBackup";
 static void Require(bool good){if(!good)throw new InvalidDataException(L10n.T("Некорректный формат резервной копии DUGA.","Invalid DUGA backup format."));}
 static void Shape(XElement value,params string[] names){
  Require(value.Attributes().All(a=>a.Name.Namespace==XNamespace.None&&names.Contains(a.Name.LocalName)));
  Require(value.Nodes().All(n=>n is XElement||(n is XText&&string.IsNullOrWhiteSpace(((XText)n).Value))));
 }
 static double Number(XElement e,string key){
  double n;
  Require(double.TryParse((string)e.Attribute(key),NumberStyles.Float,CultureInfo.InvariantCulture,out n)&&!double.IsNaN(n)&&!double.IsInfinity(n));
  return n;
 }
 static void Target(XElement e){
  Require(LensWindow.ValidCustomIcon((string)e.Attribute("icon")));
  string label=(string)e.Attribute("name"),s=(string)e.Attribute("path");
    if(LensWindow.IsVirtualTarget(s)){
   Require(e.Name=="slot"&&LensWindow.VirtualIconIndex(s)>=0&&LensWindow.ValidVirtualName(label));return;
  }
  Require(!string.IsNullOrWhiteSpace(label)&&label.Length<=255&&!label.Any(char.IsControl));
  Require(!string.IsNullOrWhiteSpace(s)&&s.Length<=2048&&s==s.Trim()&&!s.Any(char.IsControl));
  if(Regex.IsMatch(s,@"\A(?:explorer\.exe|notepad\.exe|ms-settings:[a-z0-9-]*)\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))return;
  Uri url;
  if((s.StartsWith("https://",StringComparison.OrdinalIgnoreCase)||s.StartsWith("http://",StringComparison.OrdinalIgnoreCase))&&!s.Contains("\\")&&Uri.TryCreate(s,UriKind.Absolute,out url)&&!string.IsNullOrWhiteSpace(url.Host))return;
  var p=s.Replace('/','\\');
  Require(p.IndexOfAny(new[]{'"','*','?','<','>','|'})<0&&!p.StartsWith(@"\\.\",StringComparison.Ordinal));
  bool drive=Regex.IsMatch(p,@"\A[A-Za-z]:\\")&&p.IndexOf(':',2)<0;
  bool unc=Regex.IsMatch(p,@"\A\\\\[^\\:]+\\[^\\:]+(?:\\|\z)")&&p.IndexOf(':')<0;
  Require(drive||unc);
 }
 static void ValidateChildren(XElement parent,int depth,System.Collections.Generic.HashSet<string> allowedPaths){
  int count=0;
  foreach(var child in parent.Elements()){
   Require(depth<=2&&++count<=MaxChildren&&child.Name=="child");
   Shape(child,"name","path","icon");Target(child);allowedPaths.Add((string)child.Attribute("path"));
   ValidateChildren(child,depth+1,allowedPaths);
  }
 }
 static void Validate(XElement root){
  Require(root!=null&&root.Name=="lens");
  Shape(root,"format","version","x","y","top","opacity","iconLook","orbColor","orbStyle","softLightPattern","wallpaperReflections","liveReflections","reflectionPattern","iconColor","reveal","autoFold","orbSize","buttonSize","arcRadius","rayLength","wingGap","sharedRayLength","parallelArcs","focusBackdrop","wallpaperContrast","iconBackground","motionStyle","iconHoverStyle");
  Require((string)root.Attribute("format")==Format&&(string)root.Attribute("version")=="1");
  Require(Math.Abs(Number(root,"x"))<=10000000&&Math.Abs(Number(root,"y"))<=10000000);
  double o=Number(root,"opacity");Require(o>=.7&&o<=1);
  Require(new[]{"0","1"}.Contains((string)root.Attribute("top")));
  Require(new[]{null,"0","1","2"}.Contains((string)root.Attribute("iconLook")));
  Require(new[]{null,"0","1","2","3","4"}.Contains((string)root.Attribute("reflectionPattern")));
  Require(new[]{null,"0","1","2","3","4"}.Contains((string)root.Attribute("softLightPattern")));
  Require(new[]{null,"0","1"}.Contains((string)root.Attribute("wallpaperReflections")));
  Require(new[]{null,"0","1"}.Contains((string)root.Attribute("liveReflections")));
  Require(new[]{null,"0","1","2","3","4","5","6","7"}.Contains((string)root.Attribute("orbStyle")));
  Require(new[]{null,"0","1","2","3"}.Contains((string)root.Attribute("wallpaperContrast")));
  Require(new[]{null,"0","1","2"}.Contains((string)root.Attribute("reveal")));
  Require(new[]{null,"0","1"}.Contains((string)root.Attribute("autoFold")));
  Require(new[]{null,"0","1","2","3"}.Contains((string)root.Attribute("motionStyle")));
  Require(new[]{null,"0","1","2","3"}.Contains((string)root.Attribute("iconHoverStyle")));
    foreach(var key in new[]{"orbColor","iconColor"}){
   string color=(string)root.Attribute(key);Require(color==null||Regex.IsMatch(color,@"\A#[0-9A-Fa-f]{6}\z"));
  }
  int i=0;
  var allowedPaths=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var slot in root.Elements("slot")){
   Require(i<64&&slot.Name=="slot");Shape(slot,"index","name","path","icon");
   Require((string)slot.Attribute("index")==(i++).ToString(CultureInfo.InvariantCulture));Target(slot);if(!LensWindow.IsVirtualTarget((string)slot.Attribute("path")))allowedPaths.Add((string)slot.Attribute("path"));
   ValidateChildren(slot,1,allowedPaths);
  }
  var favorites=root.Elements("favorites").ToArray();
  Require(favorites.Length<=1&&root.Elements().All(x=>x.Name=="slot"||x.Name=="favorites"));
  foreach(var group in favorites){
   Shape(group);int count=0;
   foreach(var favorite in group.Elements()){
    Require(++count<=LensWindow.FavoriteLimit&&favorite.Name=="favorite"&&!favorite.HasElements);Shape(favorite,"path");
    Require(allowedPaths.Remove((string)favorite.Attribute("path")));
   }
  }
  Require(LensWindow.ValidLayoutDimensions(root));
  Require(new[]{null,"0","1"}.Contains((string)root.Attribute("focusBackdrop")));
  Require(new[]{null,"0","1"}.Contains((string)root.Attribute("parallelArcs")));
  Require(new[]{null,"0","1"}.Contains((string)root.Attribute("iconBackground")));
  Require(i>0);
 }
 public static XElement Stamp(XElement state){
  var x=new XElement(state);x.SetAttributeValue("format",Format);x.SetAttributeValue("version","1");Validate(x);return x;
 }
 static XmlReaderSettings ReaderOptions(){return new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=Cap,IgnoreWhitespace=true};}
 public static XElement ReadBackup(string path){
  using(var f=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
   Require(f.Length>0&&f.Length<=Cap);
   using(var r=XmlReader.Create(f,ReaderOptions()))while(r.Read())Require(r.Depth<=4&&r.NodeType!=XmlNodeType.ProcessingInstruction);
   f.Position=0;
   using(var r=XmlReader.Create(f,ReaderOptions())){
    var x=XDocument.Load(r).Root;Validate(x);x.SetAttributeValue("format",null);x.SetAttributeValue("version",null);return x;
   }
  }
 }
 public static void WriteAtomic(string path,XElement doc){
  string dest=Path.GetFullPath(path);
  string tmp=Path.Combine(Path.GetDirectoryName(dest),".frostline-"+Guid.NewGuid().ToString("N")+".tmp");
  bool owns=false;
  try{
   using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    owns=true;
    using(var w=XmlWriter.Create(f,new XmlWriterSettings{Encoding=new UTF8Encoding(false),Indent=true,CloseOutput=false}))doc.Save(w);
    f.Flush(true);
   }
   if(File.Exists(dest))File.Replace(tmp,dest,null);
   else File.Move(tmp,dest);
   owns=false;
  }finally{if(owns)try{File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
}}
