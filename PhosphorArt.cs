using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace FrostLineLens {
 // Phosphor Icons 2.1.1, MIT; original copyright and complete license are
 // embedded in the asset pack and as DUGA.Phosphor.License.txt.
 // All paths are upstream artwork, lazily parsed to frozen WPF geometries.
 // Only the visible gallery/selected shortcuts occupy the bounded art cache.
 static class PhosphorArt {
  sealed class Layer { internal byte Alpha,Rule; internal string Data; }
  sealed class Entry {
   internal string Name,Alias,NameKey,AliasKey,Tags,Categories,RussianDirect,RussianName,RussianTags,RussianCategories;
   internal Layer[][] Styles;
  }
  sealed class Catalogue {
   internal string License,Version;
   internal string[] Names;
   internal readonly Dictionary<string,Entry> Entries=new Dictionary<string,Entry>(StringComparer.OrdinalIgnoreCase);
  }
  static readonly Lazy<Catalogue> Data=new Lazy<Catalogue>(ReadCatalogue);
  static readonly object CacheLock=new object();
  static readonly Dictionary<string,Geometry[]> geometries=new Dictionary<string,Geometry[]>(StringComparer.Ordinal);
  static readonly Queue<string> geometryOrder=new Queue<string>();
  static readonly Dictionary<string,DrawingImage> images=new Dictionary<string,DrawingImage>(StringComparer.Ordinal);
  static readonly Queue<string> imageOrder=new Queue<string>();
  static readonly GeometryDrawing ViewBox=MakeViewBox();
  const int ImageLimit=640,GeometryLimit=768;
  public static string[] Names {get{return Data.Value.Names;}}
  public static string LicenseText {get{return Data.Value.License;}}
  public static string Version {get{return Data.Value.Version;}}
  public static bool HasIcon(string name){return !string.IsNullOrEmpty(name)&&Data.Value.Entries.ContainsKey(name);}
  public static string CanonicalName(string name){Entry e;return name!=null&&Data.Value.Entries.TryGetValue(name,out e)?e.Name:null;}
  static GeometryDrawing MakeViewBox(){
   var rect=new RectangleGeometry(new Rect(0,0,256,256));rect.Freeze();
   var d=new GeometryDrawing(Brushes.Transparent,null,rect);d.Freeze();return d;
  }
  static Stream Resource(string name){return typeof(PhosphorArt).Assembly.GetManifestResourceStream(name);}
  static string Normalize(string value){
   if(string.IsNullOrWhiteSpace(value))return "";var sb=new StringBuilder(value.Length);bool space=false;
   foreach(char raw in value){char ch=char.ToLowerInvariant(raw);if(ch=='ё')ch='е';
    if(char.IsLetterOrDigit(ch)){if(space&&sb.Length>0)sb.Append(' ');space=false;sb.Append(ch);}else space=true;
   }return sb.ToString();
  }
  static Dictionary<string,string> ReadRussian(){
   var terms=new Dictionary<string,string>(StringComparer.Ordinal);var stream=Resource("DUGA.Phosphor.ru");if(stream==null)return terms;
   using(stream)using(var r=new StreamReader(stream,Encoding.UTF8,true)){
    string line;while((line=r.ReadLine())!=null){if(line.Length==0||line[0]=='#')continue;int tab=line.IndexOf('\t');if(tab<1)continue;
     string key=Normalize(line.Substring(0,tab)),value=Normalize(line.Substring(tab+1));if(key.Length==0||value.Length==0)continue;
     string previous;terms[key]=terms.TryGetValue(key,out previous)?previous+" "+value:value;
    }
   }return terms;
  }
  static string RussianTerms(Dictionary<string,string> terms,IEnumerable<string> keys){
   var found=new List<string>();foreach(string key in keys.Select(Normalize).Where(k=>k.Length>0).Distinct()){string value;if(terms.TryGetValue(key,out value))found.Add(value);}
   return string.Join(" ",found.Distinct());
  }
  static bool WordOrPhrase(string haystack,string needle){return (" "+haystack+" ").IndexOf(" "+needle+" ",StringComparison.Ordinal)>=0;}
  static Catalogue ReadCatalogue(){
   var result=new Catalogue();var russian=ReadRussian();var stream=Resource("DUGA.Phosphor.pack");
   if(stream==null)throw new InvalidOperationException("Missing embedded Phosphor artwork pack.");
   using(stream)using(var gz=new GZipStream(stream,CompressionMode.Decompress))using(var reader=new BinaryReader(gz,Encoding.UTF8)){
    if(Encoding.ASCII.GetString(reader.ReadBytes(4))!="PHOS"||reader.ReadInt32()!=1)throw new InvalidDataException("Invalid Phosphor asset format.");
    int count=reader.ReadInt32();if(count!=1512)throw new InvalidDataException("Incomplete Phosphor asset catalogue.");
    result.License=reader.ReadString();result.Version=reader.ReadString();
    var names=new List<string>(count);
    for(int i=0;i<count;i++){
     var entry=new Entry{Name=reader.ReadString(),Alias=reader.ReadString()};
     var tags=reader.ReadString().Split('|');var cats=reader.ReadString().Split('|');var categoryKeys=reader.ReadString().Split('|');
     entry.NameKey=Normalize(entry.Name);entry.AliasKey=Normalize(entry.Alias);entry.Tags=Normalize(string.Join(" ",tags));entry.Categories=Normalize(string.Join(" ",cats.Concat(categoryKeys)));
     entry.RussianDirect=RussianTerms(russian,new[]{entry.Name,entry.Alias});
     entry.RussianName=RussianTerms(russian,entry.NameKey.Split(' ').Concat(entry.AliasKey.Split(' ')));
     entry.RussianTags=RussianTerms(russian,tags.Concat(tags.SelectMany(tag=>Normalize(tag).Split(' '))));
     entry.RussianCategories=RussianTerms(russian,cats.Concat(categoryKeys));entry.Styles=new Layer[6][];
     for(int style=0;style<6;style++){
      int layers=reader.ReadByte();if(layers<1)throw new InvalidDataException("Empty Phosphor path.");var arr=new Layer[layers];
      for(int k=0;k<layers;k++)arr[k]=new Layer{Alpha=reader.ReadByte(),Rule=reader.ReadByte(),Data=reader.ReadString()};
      entry.Styles[style]=arr;
     }
     names.Add(entry.Name);result.Entries.Add(entry.Name,entry);
    }
    foreach(var entry in result.Entries.Values.ToArray())if(entry.Alias.Length>0&&!result.Entries.ContainsKey(entry.Alias))result.Entries.Add(entry.Alias,entry);
    result.Names=names.OrderBy(n=>n,StringComparer.Ordinal).ToArray();
   }return result;
  }
  static Color ReadColor(string text,Color fallback){
   uint raw;if(text!=null&&text.Length==7&&text[0]=='#'&&uint.TryParse(text.Substring(1),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out raw))return Color.FromRgb((byte)(raw>>16),(byte)(raw>>8),(byte)raw);return fallback;
  }
  static SolidColorBrush Solid(Color color,double opacity=1){var b=new SolidColorBrush(color){Opacity=opacity};b.Freeze();return b;}
  static Geometry[] PathGeometry(Entry entry,int baseStyle){
   string key=entry.Name+":"+baseStyle.ToString(CultureInfo.InvariantCulture);Geometry[] result;
   if(geometries.TryGetValue(key,out result))return result;
   var layers=entry.Styles[baseStyle];result=new Geometry[layers.Length];
   for(int i=0;i<layers.Length;i++){var layer=layers[i];var geometry=Geometry.Parse((layer.Rule==0?"F0 ":"F1 ")+layer.Data);geometry.Freeze();result[i]=geometry;}
   while(geometries.Count>=GeometryLimit)geometries.Remove(geometryOrder.Dequeue());geometries.Add(key,result);geometryOrder.Enqueue(key);return result;
  }
  static int BaseStyle(int style){switch(style){case 6:return 2;case 7:return 4;case 8:return 5;case 9:return 4;case 10:return 3;default:return style;}}
  public static ImageSource Icon(string name,int style,string primary,string secondary){
   Entry entry;if(string.IsNullOrEmpty(name)||style<0||style>10||!Data.Value.Entries.TryGetValue(name,out entry))return null;
   Color a=ReadColor(primary,Color.FromRgb(215,223,234)),b=ReadColor(secondary,Color.FromRgb(126,141,161));
   string key=entry.Name+":"+style.ToString(CultureInfo.InvariantCulture)+":"+a.ToString()+":"+(style==8||style==9?b.ToString():"");
   lock(CacheLock){
    DrawingImage saved;if(images.TryGetValue(key,out saved))return saved;
    int baseStyle=BaseStyle(style);var paths=PathGeometry(entry,baseStyle);var layers=entry.Styles[baseStyle];
    var group=new DrawingGroup{ClipGeometry=ViewBox.Geometry};group.Children.Add(ViewBox);
    Brush main=Solid(a),faded=Solid(a,.2),dual=Solid(b,.75),gradient=null;
    if(style==9){var g=new LinearGradientBrush(a,b,65);g.Freeze();gradient=g;}
    for(int i=0;i<paths.Length;i++){
     Brush paint=main;
     if(style==9)paint=gradient;
     else if(style==8&&layers[i].Alpha<255)paint=dual;
     else if(style<=5&&layers[i].Alpha<255)paint=faded;
     var drawing=new GeometryDrawing(paint,null,paths[i]);drawing.Freeze();group.Children.Add(drawing);
    }
    group.Freeze();saved=new DrawingImage(group);saved.Freeze();
    while(images.Count>=ImageLimit)images.Remove(imageOrder.Dequeue());images.Add(key,saved);imageOrder.Enqueue(key);return saved;
   }
  }
  static int SearchScore(Entry e,string query,string[] tokens){
   if(e.NameKey==query)return 10000;if(e.AliasKey==query)return 9800;if(e.RussianDirect==query||e.RussianDirect.StartsWith(query+" ",StringComparison.Ordinal))return 9200-e.Name.Length;if(WordOrPhrase(e.RussianDirect,query))return 9000-e.Name.Length;
   int score=e.NameKey.StartsWith(query,StringComparison.Ordinal)?400:0;
   foreach(string t in tokens){
    if(e.NameKey.IndexOf(t,StringComparison.Ordinal)>=0)score+=100;
    else if(e.AliasKey.IndexOf(t,StringComparison.Ordinal)>=0)score+=85;
    else if(e.Tags.IndexOf(t,StringComparison.Ordinal)>=0)score+=60;
    else if(e.RussianDirect.IndexOf(t,StringComparison.Ordinal)>=0)score+=95;
    else if(e.RussianName.IndexOf(t,StringComparison.Ordinal)>=0)score+=80;
    else if(e.RussianTags.IndexOf(t,StringComparison.Ordinal)>=0)score+=45;
    else if(e.RussianCategories.IndexOf(t,StringComparison.Ordinal)>=0)score+=20;
    else if(e.Categories.IndexOf(t,StringComparison.Ordinal)>=0)score+=25;
    else return -1;
   }return score;
  }
  public static string[] Search(string query){
   var all=Data.Value;query=Normalize(query);if(query.Length==0)return (string[])all.Names.Clone();
   var tokens=query.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
   return all.Names.Select(n=>new{ Name=n,Score=SearchScore(all.Entries[n],query,tokens)}).Where(x=>x.Score>=0).OrderByDescending(x=>x.Score).ThenBy(x=>x.Name,StringComparer.Ordinal).Select(x=>x.Name).ToArray();
  }
 }
}