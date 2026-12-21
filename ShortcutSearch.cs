using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace FrostLineLens {
sealed partial class LensWindow {
 const int ShortcutSearchHotkeyId=0x4653;
 const uint ShortcutSearchVirtualKey=0x79; // VK_F10
 const string ShortcutSearchKeys="Ctrl+Shift+F10";
 IntPtr shortcutSearchWindow;
 Window shortcutSearchDialog;

 void RegisterShortcutSearch(){
  if(shortcutSearchWindow!=IntPtr.Zero)return;
  var hwnd=new WindowInteropHelper(this).Handle;
  if(hwnd!=IntPtr.Zero&&RegisterHotKey(hwnd,ShortcutSearchHotkeyId,RevealModifiers,ShortcutSearchVirtualKey))
   shortcutSearchWindow=hwnd;
 }
 void UnregisterShortcutSearch(){
  if(shortcutSearchWindow==IntPtr.Zero)return;
  UnregisterHotKey(shortcutSearchWindow,ShortcutSearchHotkeyId);shortcutSearchWindow=IntPtr.Zero;
 }

 sealed class SearchResult{
  public int Slot,Child=-1,Grandchild=-1;
  public string Label,Parent,Target,Keywords;
  public bool Group,Expandable;
 }
 static string NormalizeSearch(string s){return (s??"").Replace('ё','е').Replace('Ё','Е');}
 List<SearchResult> FindShortcutResults(string filter){
  var words=NormalizeSearch(filter).Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
  var result=new List<SearchResult>();
  Action<SearchResult> add=r=>{
   var hay=NormalizeSearch(r.Label+" "+r.Parent+" "+r.Keywords);
   if(words.All(term=>hay.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)>=0))result.Add(r);
  };
  for(int i=0;i<labels.Count;i++){
   bool virtualGroup=IsVirtualTarget(targets[i]);
   int preset=VirtualIconIndex(targets[i]);
   string parent=RootDisplayName(i);
   if(virtualGroup&&labels[i].Length==0&&preset>=0)parent=parent+" · "+VirtualNames[preset];
   add(new SearchResult{Slot=i,Label=parent,Target=targets[i],Group=virtualGroup,Keywords=preset>=0?VirtualNames[preset]:null});
   var children=Links(i);
   for(int j=0;j<children.Count;j++){
    var branch=children[j];add(new SearchResult{Slot=i,Child=j,Label=branch.Name,Parent=parent,Target=branch.Target,Expandable=branch.Children.Count>0});
    for(int k=0;k<branch.Children.Count;k++){
     var leaf=branch.Children[k];
     add(new SearchResult{Slot=i,Child=j,Grandchild=k,Label=leaf.Name,Parent=parent+" › "+branch.Name,Target=leaf.Target});
    }
   }
  }
  return result;
 }
 void ActivateShortcutResult(SearchResult item,bool showOnArc=false){
  if(item==null)return;
  if(settingMode)SwitchSettings(false);
  if(!item.Group&&!item.Expandable&&!showOnArc){RunShortcut(item.Target,item.Label);return;}
  if(item.Slot<0||item.Slot>=labels.Count)return;
  page=item.Slot/8;
  CloseShortcutCommands(false);
  RefreshPage();
  pinned=true;closeTimer.Stop();SetOpen(true);
  if(item.Slot%8>=4)SetMore(true);
  int requested=item.Child<0?0:WingOffsetForChild(item.Slot,item.Child);
  ShowWing(item.Slot%8,requested);
  if(item.Child>=0&&item.Child<Links(item.Slot).Count){
   if(item.Grandchild>=0||item.Expandable)ShowThirdWing(item.Slot%8,Links(item.Slot)[item.Child],item.Grandchild);
   else{int local=item.Child-requested;if(local>=0&&local<wingCenters.Count)ShowHint(item.Label,wingCenters[local]);}
  }
 }
 void ShowShortcutSearch(){
  if(exiting||testMode||menuOpen)return;
  if(shortcutSearchDialog!=null){shortcutSearchDialog.Activate();return;}
  CloseShortcutCommands(false);
  bool wasMenu=menuOpen;menuOpen=true;closeTimer.Stop();hint.Visibility=Visibility.Collapsed;
  SearchResult chosen=null;
  bool show=false;
  var window=BuildShortcutSearch((r,onArc)=>{chosen=r;show=onArc;});
  shortcutSearchDialog=window;
  try {window.ShowDialog();}
  finally{shortcutSearchDialog=null;menuOpen=wasMenu;outsideSince=-1;Schedule();QueueMask();}
  ActivateShortcutResult(chosen,show);
 }
 Window BuildShortcutSearch(Action<SearchResult,bool> choose){
  bool high=SystemParameters.HighContrast;
  var ink=high?SystemColors.WindowTextBrush:BrushFrom("#EBEEF5");
  var muted=high?SystemColors.WindowTextBrush:BrushFrom("#B9C1D0");
  var edge=high?SystemColors.WindowTextBrush:BrushFrom("#515865");
  var card=high?SystemColors.WindowBrush:BrushFrom("#24262D");
  var field=high?SystemColors.WindowBrush:BrushFrom("#30343D");
  var window=new Window{Owner=this,Title=L10n.T("Поиск ярлыков DUGA","Search DUGA shortcuts"),Width=420,SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.None,
   ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,ShowInTaskbar=false,AllowsTransparency=true,
   Background=System.Windows.Media.Brushes.Transparent,Foreground=ink,Topmost=Topmost,FontFamily=new System.Windows.Media.FontFamily("Segoe UI"),FontSize=13};
  var body=new StackPanel();
  window.Content=new Border{Child=body,Padding=new Thickness(16),CornerRadius=new CornerRadius(13),BorderThickness=new Thickness(1),BorderBrush=edge,Background=card};
  var heading=new TextBlock{Text=L10n.T("Поиск ярлыков","Search shortcuts"),FontSize=20,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,8)};
  body.Children.Add(heading);
  var input=new TextBox{Padding=new Thickness(8,5,8,5),MaxLength=128,Background=field,Foreground=ink,BorderBrush=edge};
  System.Windows.Automation.AutomationProperties.SetName(input,L10n.T("Название ярлыка","Shortcut name"));
  body.Children.Add(input);
  var list=new ListBox{Height=230,Margin=new Thickness(0,8,0,8),Padding=new Thickness(4),Foreground=ink,Background=field,BorderBrush=edge};
  System.Windows.Automation.AutomationProperties.SetName(list,L10n.T("Результаты поиска ярлыков","Shortcut search results"));
  body.Children.Add(list);
  var reveal=OrbColorDialog.ButtonFor(L10n.T("Показать на дуге","Show on arc"));
  reveal.HorizontalAlignment=HorizontalAlignment.Right;reveal.Margin=new Thickness(0,0,0,6);body.Children.Add(reveal);
  var status=new TextBlock{Foreground=muted};body.Children.Add(status);
  Action refill=()=>{
   list.Items.Clear();
   var matches=FindShortcutResults(input.Text);
   foreach(var result in matches){
    var row=new StackPanel{Margin=new Thickness(4,3,4,3)};
    row.Children.Add(new TextBlock{Text=result.Label,TextTrimming=TextTrimming.CharacterEllipsis});
    if(result.Group||!String.IsNullOrEmpty(result.Parent))
     row.Children.Add(new TextBlock{Text=result.Group?L10n.T("Виртуальная группа","Virtual group"):result.Parent,Foreground=muted,FontSize=11,TextTrimming=TextTrimming.CharacterEllipsis});
    list.Items.Add(new ListBoxItem{Content=row,Tag=result,HorizontalContentAlignment=HorizontalAlignment.Stretch});
   }
   if(list.Items.Count>0)list.SelectedIndex=0;
   status.Text=matches.Count==0?L10n.T("Ярлыки не найдены","No shortcuts found"):L10n.T("Найдено: ","Found: ")+matches.Count+L10n.T("   ·   ↑ ↓ выбор   ·   Enter открыть   ·   Esc закрыть","   ·   ↑ ↓ select   ·   Enter open   ·   Esc close");
  };
  Action<bool> accept=show=>{
   var row=list.SelectedItem as ListBoxItem;
   if(row==null)return;
   choose((SearchResult)row.Tag,show);window.Close();
  };
  list.SelectionChanged+=(s,e)=>{var row=list.SelectedItem as ListBoxItem;var item=row==null?null:(SearchResult)row.Tag;reveal.IsEnabled=item!=null&&(item.Group||item.Child>=0);};
  reveal.Click+=(s,e)=>accept(true);
  input.TextChanged+=(s,e)=>refill();
  list.MouseDoubleClick+=(s,e)=>{if(ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject)!=null)accept(false);};
  window.PreviewKeyDown+=(s,e)=>{
   if(e.Key==Key.Escape){e.Handled=true;window.Close();return;}
   if(e.Key==Key.Enter){e.Handled=true;bool ctrl=(Keyboard.Modifiers&ModifierKeys.Control)!=0;if(!ctrl||reveal.IsEnabled)accept(ctrl);return;}
   if((e.Key==Key.Up||e.Key==Key.Down)&&list.Items.Count>0){
    int step=e.Key==Key.Up?-1:1;
    list.SelectedIndex=Math.Max(0,Math.Min(list.Items.Count-1,list.SelectedIndex+step));
    list.ScrollIntoView(list.SelectedItem);e.Handled=true;
   }
  };
  window.Loaded+=(s,e)=>input.Focus();
  refill();
  return window;
 }
 void TestShortcutSearch(){
  int n=labels.Count;int formerPage=page;
  try{
   labels.Add("Проверка Ёлки");targets.Add(VirtualTarget(3));
   Links(n).Add(new Branch("Скрытый плейлист","notepad.exe"));
   var group=FindShortcutResults("елки "+VirtualNames[3]).Single();
   Check(group.Group&&group.Slot==n,"search finds virtual group by name and preset across е/ё");
   var child=FindShortcutResults("елки плейлист").Single();
   Check(!child.Group&&child.Parent=="Проверка Ёлки"&&child.Target=="notepad.exe","search finds nested shortcut together with group");
   Check(FindShortcutResults("Нет совпадения 9423").Count==0,"search excludes unrelated shortcuts");
   ActivateShortcutResult(group);
   Check(open&&activeWing==n%8&&page==n/8&&wingCenters.Count==1,"search selection reveals the indexed virtual group's own arc");
  }finally{
   labels.RemoveAt(n);targets.RemoveAt(n);if(branches.Count>n)branches.RemoveAt(n);page=formerPage;Collapse();RefreshPage();
  }
 }
}}
