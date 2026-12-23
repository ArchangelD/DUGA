using System;
using System.Globalization;
using System.Text.RegularExpressions;
namespace FrostLineLens {
static class PhosphorChoice {
 static readonly Regex Token=new Regex(@"\Aph:([a-z0-9][a-z0-9-]{0,80}):([0-9]|10):([0-9A-F]{6}):([0-9A-F]{6})\z",RegexOptions.CultureInvariant);
 internal static string Encode(string name,int style,string primary,string secondary){
  name=PhosphorArt.CanonicalName(name);
  var value="ph:"+name+":"+style.ToString(CultureInfo.InvariantCulture)+":"+((primary??"").TrimStart('#').ToUpperInvariant())+":"+((secondary??"").TrimStart('#').ToUpperInvariant());
  string n,a,b;int i;if(!TryRead(value,out n,out i,out a,out b))return null;return value;
 }
 internal static bool TryRead(string value,out string name,out int style,out string primary,out string secondary){
  name=primary=secondary=null;style=0;
  if(string.IsNullOrEmpty(value)||value.Length>110)return false;
  var m=Token.Match(value);if(!m.Success||!PhosphorArt.HasIcon(m.Groups[1].Value))return false;
  name=m.Groups[1].Value;style=int.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture);
  primary="#"+m.Groups[3].Value;secondary="#"+m.Groups[4].Value;return true;
 }
}
}
