using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml.Linq;

namespace FrostLineLens {
sealed partial class LensWindow {
 internal const int FavoriteLimit=6;
 const string FavoriteStar="M12 3 L14.7 8.6 21 9.5 16.5 14 17.5 20.3 12 17.2 6.5 20.3 7.5 14 3 9.5 9.3 8.6 Z";
 readonly List<string> favoriteTargets=new List<string>();
 Border favoriteBar;
 StackPanel favoriteStrip;
 static readonly StringComparer FavoriteComparer=StringComparer.OrdinalIgnoreCase;
 int FavoriteIndex(string target){return favoriteTargets.FindIndex(x=>FavoriteComparer.Equals(x,target));}
 bool FavoriteLabel(string target,out string name){
  name=null;if(string.IsNullOrEmpty(target)||IsVirtualTarget(target))return false;
  for(int n=0;n<targets.Count;n++){
   if(FavoriteComparer.Equals(targets[n],target)){name=labels[n];return true;}
   if(n>=branches.Count)continue;
   foreach(var child in branches[n]){
    if(FavoriteComparer.Equals(child.Target,target)){name=child.Name;return true;}
    foreach(var leaf in child.Children)if(FavoriteComparer.Equals(leaf.Target,target)){name=leaf.Name;return true;}
   }
  }
  return false;
 }
 string FavoriteAction(string target){
  return FavoriteIndex(target)>=0?L10n.T("Убрать из избранного","Remove from favorites"):L10n.T("В избранное","Add to favorites");
 }
 void ToggleFavorite(string target){
  string label;if(!FavoriteLabel(target,out label))return;
  favoriteTargets.RemoveAll(x=>{string name;return !FavoriteLabel(x,out name);});
  int i=FavoriteIndex(target);
  if(i<0&&favoriteTargets.Count>=FavoriteLimit){
   if(!testMode)GraphiteTheme.Notice(this,L10n.T("Избранное","Favorites"),L10n.T("Можно закрепить до шести ярлыков. Сначала убери один из избранного.","You can pin up to six shortcuts. Remove one from favorites first."));
   return;
  }
  RememberShortcutEdit();
  if(i>=0)favoriteTargets.RemoveAt(i);else favoriteTargets.Add(target);
  SaveSettings();
 }
 void RetargetFavorite(string prior,string next){
  if(FavoriteComparer.Equals(prior,next))return;
  int i=FavoriteIndex(prior);string name;
  if(i<0||FavoriteLabel(prior,out name))return; // When a duplicate remains, it still resolves the same favorite.
  if(FavoriteIndex(next)>=0)favoriteTargets.RemoveAt(i);else favoriteTargets[i]=next;
 }
 void LoadFavoriteTargets(XElement root){
  favoriteTargets.Clear();
  var saved=root.Element("favorites");if(saved==null)return;
  foreach(var entry in saved.Elements("favorite").Take(FavoriteLimit)){
   string target=(string)entry.Attribute("path"),name;
   if(string.IsNullOrWhiteSpace(target))continue;
   // Check before migration to avoid archiving on-disk files unrelated to actual shortcuts.
   if(!FavoriteLabel(target,out name)){
    var basename=target.Substring(Math.Max(target.LastIndexOf('\\'),target.LastIndexOf('/'))+1);
    if(string.IsNullOrEmpty(ShortcutArchiveFolder)||!System.Text.RegularExpressions.Regex.IsMatch(basename,@"\A[0-9A-Fa-f]{64}\.(?:lnk|url)\z",System.Text.RegularExpressions.RegexOptions.IgnoreCase))continue;
    var candidate=System.IO.Path.Combine(ShortcutArchiveFolder,basename);
    if(!FavoriteLabel(candidate,out name))continue;
    target=candidate;
   }
   if(FavoriteIndex(target)<0)favoriteTargets.Add(target);
  }
 }
 void StoreFavoriteTargets(XElement root){
  var saved=new XElement("favorites");
  foreach(var target in favoriteTargets.Take(FavoriteLimit)){
   string name;
   if(FavoriteLabel(target,out name))saved.Add(new XElement("favorite",new XAttribute("path",target)));
  }
  if(saved.HasElements)root.Add(saved);
 }
 void CreateFavoritesBar(){
  favoriteStrip=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
  favoriteBar=new Border{Child=favoriteStrip,Background=BrushFrom("#E71E2228"),BorderBrush=BrushFrom("#666E7886"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14),Visibility=Visibility.Collapsed};
  var header=L10n.T("Избранное","Favorites");
  System.Windows.Automation.AutomationProperties.SetName(favoriteBar,header);
  Place(favoriteBar,0,0,1,29);
  Canvas.SetZIndex(favoriteBar,8);
  favoriteBar.MouseLeave+=(s,e)=>Schedule();
 }
 void RefreshFavorites(){
  if(favoriteBar==null)return;
  favoriteStrip.Children.Clear();
  favoriteBar.Visibility=Visibility.Collapsed;
  if(!open||settingMode)return;
  var star=new System.Windows.Shapes.Path{Data=Geometry.Parse(FavoriteStar),Stroke=BrushFrom("#C9D0DA"),StrokeThickness=1.5,Width=13,Height=13,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,0,4,0)};
  favoriteStrip.Children.Add(star);
  foreach(var target in favoriteTargets){
   string name;if(!FavoriteLabel(target,out name))continue;
   var text=name;
   var b=RoundButton(25,false,FallbackGlyph(target));b.Tag=target;SetArt(b,target,CustomForTarget(target));
   var art=(Image)((Grid)b.Content).Children[2];art.Width=art.Height=16;
   b.ToolTip=text;System.Windows.Automation.AutomationProperties.SetName(b,text);
   b.Click+=(s,e)=>RunShortcut(target,text);
   var menu=new ContextMenu();
   var remove=new MenuItem{Header=FavoriteAction(target)};remove.Click+=(s,e)=>ToggleFavorite(target);menu.Items.Add(remove);
   HookPopupDismiss(menu);menu.Opened+=(s,e)=>{menuOpen=true;};menu.Closed+=(s,e)=>{menuOpen=false;Schedule();};b.ContextMenu=menu;
   favoriteStrip.Children.Add(b);
  }
  if(favoriteStrip.Children.Count<=1)return;
  favoriteBar.Width=4+23+25*(favoriteStrip.Children.Count-1);
  favoriteBar.Visibility=Visibility.Visible;
  PlaceFavorites();
  QueueMask();
 }
 void PlaceFavorites(){
  if(favoriteBar==null||favoriteBar.Visibility!=Visibility.Visible)return;
  double left=LayoutCenter.X-favoriteBar.Width/2, bottom=QuickRowBottom()+5;
  double top=LayoutCenter.Y-orb.Height/2-favoriteBar.Height-9;
  var area=CascadeBounds();
  var preferred=new Rect(left,bottom,favoriteBar.Width,favoriteBar.Height);
  var alternate=new Rect(left,top,favoriteBar.Width,favoriteBar.Height);
  Func<Rect,bool> fits=r=>{
   if(!area.IsEmpty&&!area.Contains(r))return false;
   for(int i=0;i<RevealedCount;i++){
    var at=centers[i];double radius=items[i].Width/2+2;
    var rect=new Rect(at.X-radius,at.Y-radius,2*radius,2*radius);
    if(rect.IntersectsWith(r))return false;
   }
   return true;
  };
  if(!fits(preferred)&&fits(alternate))preferred=alternate;
  Canvas.SetLeft(favoriteBar,preferred.Left);Canvas.SetTop(favoriteBar,preferred.Top);
 }
 bool InFavorites(Point p){
  if(favoriteBar==null||favoriteBar.Visibility!=Visibility.Visible)return false;
  return new Rect(Canvas.GetLeft(favoriteBar)-6,Canvas.GetTop(favoriteBar)-6,favoriteBar.Width+12,favoriteBar.Height+12).Contains(p);
 }
 void TestFavorites(string file){
  string original=targets[0];
  try{
   SetOpen(true);
   ToggleFavorite(original);
   Check(FavoriteIndex(original)==0&&favoriteBar.Visibility==Visibility.Visible&&favoriteStrip.Children.Count==2,"favoriting an existing launch target leaves one visible quick button without moving its source");
   Check(ApplyNativeMask()&&InFavorites(new Point(Canvas.GetLeft(favoriteBar)+5,Canvas.GetTop(favoriteBar)+5))&&NativeIncludes(new Point(Canvas.GetLeft(favoriteBar)+5,Canvas.GetTop(favoriteBar)+5)),"favorites strip has active native hit region");
   var stamp=BackupCodec.Stamp(StateDoc());favoriteTargets.Clear();LoadFavoriteTargets(stamp);
   Check(FavoriteIndex(original)==0&&targets[0]==original,"favorite persists in a validated backup without changing original shortcut");
   var invalid=new XElement(stamp);invalid.Element("favorites").Element("favorite").SetAttributeValue("path","not-a-member.exe");
   bool rejected=false;try{BackupCodec.Stamp(invalid);}catch(System.IO.InvalidDataException){rejected=true;}Check(rejected,"backup rejects favorites that are not references to an existing shortcut");
   ToggleFavorite(original);
   Check(favoriteBar.Visibility==Visibility.Collapsed&&FavoriteIndex(original)<0&&UndoShortcutEdit()&&FavoriteIndex(original)==0,"favorite toggle is undoable without removing source");
   SetOpen(false);
   Check(favoriteBar.Visibility==Visibility.Collapsed,"favorites follows open/close state");
  }finally{favoriteTargets.Clear();ClearShortcutUndo();Collapse();RefreshFavorites();}
 }
}}
