using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;

namespace FrostLineLens {
sealed partial class LensWindow {
 const string VirtualPrefix="duga-group:";
 static string VirtualTitle {get{return L10n.T("Виртуальный ярлык","Virtual shortcut");}}
 const string VirtualGlyph="M3 3 L10 3 10 10 3 10 Z M14 3 L21 3 21 10 14 10 Z M3 14 L10 14 10 21 3 21 Z M14 14 L21 14 21 21 14 21 Z";
 static readonly string[] VirtualKeys={"group","star","work","music","game","photo","tools","bookmark"};
 static string[] VirtualNames {get{return new[]{ L10n.T("Группа","Group"),L10n.T("Избранное","Favorites"),L10n.T("Работа","Work"),L10n.T("Музыка","Music"),L10n.T("Игры","Games"),L10n.T("Фото","Photos"),L10n.T("Инструменты","Tools"),L10n.T("Закладка","Bookmark") };}}
 static readonly string[] VirtualIcons={
  "M4 4 H10 V10 H4 Z M14 4 H20 V10 H14 Z M4 14 H10 V20 H4 Z M14 14 H20 V20 H14 Z",
  "M12 3.2 L14.7 8.6 L20.7 9.5 L16.35 13.75 L17.35 19.7 L12 16.9 L6.65 19.7 L7.65 13.75 L3.3 9.5 L9.3 8.6 Z",
  "M4.6 7.5 H19.4 Q21 7.5 21 9.1 V18.5 Q21 20 19.4 20 H4.6 Q3 20 3 18.5 V9.1 Q3 7.5 4.6 7.5 Z M8.75 7.5 V5.1 Q8.75 4 9.85 4 H14.15 Q15.25 4 15.25 5.1 V7.5 M3.1 12.5 H10 M14 12.5 H20.9 M10.3 11.6 H13.7 V14.7 H10.3 Z",
  "M8.2 17.35 V6.25 L20 3.7 V14.9 M8.2 10 L20 7.45 M8.2 17.35 C8.2 18.7 6.85 19.8 5.15 19.8 C3.45 19.8 2.4 19.1 2.4 17.95 C2.4 16.6 3.75 15.5 5.45 15.5 C7.15 15.5 8.2 16.2 8.2 17.35 Z M20 14.9 C20 16.25 18.65 17.35 16.95 17.35 C15.25 17.35 14.2 16.65 14.2 15.5 C14.2 14.15 15.55 13.05 17.25 13.05 C18.95 13.05 20 13.75 20 14.9 Z",
  "M7.1 6.4 H16.9 C19.4 6.4 20.25 7.9 21.05 10.1 L22 14.6 C22.45 16.8 21.65 18 20.25 18 C19.1 18 18.4 17.2 16.55 15.3 H7.45 C5.6 17.2 4.9 18 3.75 18 C2.35 18 1.55 16.8 2 14.6 L2.95 10.1 C3.75 7.9 4.6 6.4 7.1 6.4 Z M7.25 9.25 V13 M5.4 11.125 H9.1 M16.2 10.1 V10.25 M18.55 12.15 V12.3",
  "M4.65 7.5 H7.25 L9.1 5 H14.9 L16.75 7.5 H19.35 Q21 7.5 21 9.15 V17.65 Q21 19.3 19.35 19.3 H4.65 Q3 19.3 3 17.65 V9.15 Q3 7.5 4.65 7.5 Z M15.2 13.15 A3.2 3.2 0 0 1 8.8 13.15 A3.2 3.2 0 0 1 15.2 13.15 Z",
  "M20.65 8.1 L17.15 11.6 L14.15 10.8 L13.35 7.8 L16.85 4.3 C14.2 3.6 11.5 4.7 10.35 7.2 C9.7 8.6 9.7 10 10.15 11.25 L4.05 17.35 C3.25 18.15 3.25 19.5 4.05 20.3 C4.85 21.1 6.2 21.1 7 20.3 L13.1 14.2 C14.35 14.65 15.75 14.65 17.15 14 C19.65 12.85 21.35 10.7 20.65 8.1 Z",
  "M7.35 3.25 H16.65 Q18 3.25 18 4.6 V20.5 L12 16.55 L6 20.5 V4.6 Q6 3.25 7.35 3.25 Z"};
 static void StylizeVirtualGlyph(System.Windows.Shapes.Path glyph){
  glyph.StrokeLineJoin=PenLineJoin.Round;
  glyph.StrokeThickness=Math.Max(1.42,Math.Min(3.2,glyph.Width*.078));
 }  internal static bool IsVirtualTarget(string target){return target!=null&&target.StartsWith(VirtualPrefix,StringComparison.OrdinalIgnoreCase);}
 internal static int VirtualIconIndex(string target){
  return IsVirtualTarget(target)?Array.IndexOf(VirtualKeys,target.Substring(VirtualPrefix.Length)):-1;
 }
 internal static bool ValidVirtualName(string name){
  return name!=null&&name.Length<=64&&name==name.Trim()&&!name.Any(char.IsControl);
 }
 static string VirtualTarget(int icon){return VirtualPrefix+VirtualKeys[icon];}
 string RootDisplayName(int slot){
  if(slot<0||slot>=labels.Count)return "";
  return labels[slot].Length==0&&IsVirtualTarget(targets[slot])?VirtualTitle:labels[slot];
 }
 bool ApplyVirtualShortcut(int slot,int icon,string name,string customIcon=null){
  name=(name??"").Trim();
  if(!ValidVirtualName(name)||icon<0||icon>=VirtualIcons.Length||!ValidCustomIcon(customIcon))return false;
  string target=VirtualTarget(icon);
  if(slot<0){
   if(labels.Count>=64)return false;
   AppendRootShortcut(target,name,customIcon);
  }else{
   if(slot>=labels.Count)return false;
   if(labels[slot]==name&&targets[slot]==target&&RootIcon(slot)==customIcon)return true;RememberShortcutEdit();labels[slot]=name;targets[slot]=target;SetRootIcon(slot,customIcon);RefreshPage();SaveSettings();
  }
  return true;
 }
 void EditVirtualShortcut(int slot=-1){
  if(testMode)return;
  if(slot<0&&labels.Count>=64){GraphiteTheme.Notice(this,L10n.T("Лимит ярлыков","Shortcut limit"),L10n.T("В виджет помещается до 64 основных ярлыков.","DUGA can hold up to 64 top-level shortcuts."));return;}
  if(slot>=labels.Count)return;
  int initial=slot<0?0:Math.Max(0,VirtualIconIndex(targets[slot]));
  string name=slot<0?"":labels[slot];
  bool wasMenu=menuOpen;menuOpen=true;closeTimer.Stop();hint.Visibility=Visibility.Collapsed;
  try{
   TextBox input;
   Func<string> choice;
   string selected=slot<0?VirtualTarget(initial):RootIcon(slot)??VirtualTarget(initial);
   var dialog=BuildIconPicker(selected,name,slot<0,false,out input,out choice);
   dialog.Owner=this;
   if(dialog.ShowDialog()==true){
    string selectedIcon=choice();int preset=VirtualIconIndex(selectedIcon);
    if(preset>=0)ApplyVirtualShortcut(slot,preset,input.Text);
    else if(ValidCustomIcon(selectedIcon)&&selectedIcon!=null)ApplyVirtualShortcut(slot,initial,input.Text,selectedIcon);
   }
  }finally{menuOpen=wasMenu;outsideSince=-1;Schedule();QueueMask();}
 }
 Window BuildVirtualEditor(int initial,string name,bool adding,out TextBox nameBox,out Func<int> choice){
  string label=adding?VirtualTitle:L10n.T("Название и значок","Name and icon");
  bool high=SystemParameters.HighContrast;
  var ink=high?SystemColors.WindowTextBrush:BrushFrom("#E9EDF4");
  var muted=high?SystemColors.WindowTextBrush:BrushFrom("#AAB1BF");
  var accent=high?SystemColors.HighlightBrush:BrushFrom("#97ADC8");
  var stroke=high?SystemColors.WindowTextBrush:BrushFrom("#4A4E58");
  var w=new Window{Icon=DugaBrand.AtSize(32),Title=label,Width=356,SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
   AllowsTransparency=true,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterOwner,
   Background=Brushes.Transparent,Foreground=ink,Topmost=Topmost,FontFamily=new FontFamily("Segoe UI"),FontSize=13};
  var body=new StackPanel();
  w.Content=new Border{Child=body,Padding=new Thickness(19),CornerRadius=new CornerRadius(14),BorderBrush=stroke,BorderThickness=new Thickness(1),
   Background=high?SystemColors.WindowBrush:BrushFrom("#22242A")};
  var header=new TextBlock{Text=label,FontSize=19,FontWeight=FontWeights.SemiBold};
  header.MouseLeftButtonDown+=(s,e)=>{if(e.ButtonState==MouseButtonState.Pressed)try{w.DragMove();}catch(InvalidOperationException){}};
  body.Children.Add(header);
  body.Children.Add(new TextBlock{Text=L10n.T("Не связан с файлом или папкой","Not linked to a file or folder"),Foreground=muted,Margin=new Thickness(0,3,0,13)});
  var caption=new TextBlock{Text=L10n.T("Значок","Icon"),Foreground=muted};body.Children.Add(caption);
  var options=new UniformGrid{Columns=4,Margin=new Thickness(0,3,0,9)};body.Children.Add(options);
  var rims=new Border[VirtualIcons.Length];
  int selected=initial;
  Action redraw=()=>{
   for(int i=0;i<rims.Length;i++){
    rims[i].BorderBrush=i==selected?accent:stroke;
    rims[i].Background=high?SystemColors.WindowBrush:BrushFrom(i==selected?"#354251":"#292C33");
   }
   caption.Text=L10n.T("Значок: ","Icon: ")+VirtualNames[selected];
  };
  for(int j=0;j<VirtualIcons.Length;j++){
   int i=j;var button=RoundButton(40,false,VirtualIcons[i]);button.ToolTip=VirtualNames[i];
   button.HorizontalAlignment=HorizontalAlignment.Center;
   System.Windows.Automation.AutomationProperties.SetName(button,VirtualNames[i]);
   var glyph=(System.Windows.Shapes.Path)((Grid)button.Content).Children[1];
   glyph.Width=glyph.Height=24;StylizeVirtualGlyph(glyph);
   button.Click+=(s,e)=>{selected=i;redraw();};
   var rim=new Border{Child=button,Width=56,Height=48,Margin=new Thickness(0,4,0,0),CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),HorizontalAlignment=HorizontalAlignment.Center,
    Background=high?SystemColors.WindowBrush:BrushFrom("#292C33")};
   rims[i]=rim;options.Children.Add(rim);
  }
  redraw();choice=()=>selected;
  body.Children.Add(new TextBlock{Text=L10n.T("Название (необязательно)","Name (optional)"),Foreground=muted,Margin=new Thickness(0,2,0,5)});
  var input=new TextBox{Text=name,MaxLength=64,Padding=new Thickness(8,5,8,5),Background=high?SystemColors.WindowBrush:BrushFrom("#30333B"),Foreground=ink,BorderBrush=stroke};
  System.Windows.Automation.AutomationProperties.SetName(input,L10n.T("Название виртуального ярлыка","Virtual shortcut name"));
  body.Children.Add(input);nameBox=input;
  var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,14,0,0)};
  body.Children.Add(footer);
  var cancel=OrbColorDialog.ButtonFor(L10n.T("Отмена","Cancel"));cancel.IsCancel=true;footer.Children.Add(cancel);
  var ok=OrbColorDialog.ButtonFor(adding?L10n.T("Создать","Create"):L10n.T("Сохранить","Save"),true);ok.IsDefault=true;ok.IsEnabled=ValidVirtualName(input.Text.Trim());footer.Children.Add(ok);
  input.TextChanged+=(s,e)=>ok.IsEnabled=ValidVirtualName(input.Text.Trim());
  ok.Click+=(s,e)=>{if(ValidVirtualName(input.Text.Trim()))w.DialogResult=true;};
  w.Loaded+=(s,e)=>{input.Focus();input.SelectAll();};
  return w;
 }
 void TestVirtualShortcuts(string file){
  Collapse();
  var camera=PathGeometry.CreateFromGeometry(Geometry.Parse(VirtualIcons[5]));
  Check(camera.Figures.Count==2,"camera has a body and one centered lens");
  var lens=new PathGeometry(new[]{camera.Figures[1].Clone()}).Bounds;
  var body=new PathGeometry(new[]{camera.Figures[0].Clone()}).Bounds;
  Check(Math.Abs(lens.Left+lens.Width/2-(body.Left+body.Width/2))<.001&&Math.Abs(lens.Width-lens.Height)<.01,"camera lens is concentric and horizontally centered");
  foreach(string sketch in VirtualIcons){
   var box=Geometry.Parse(sketch).Bounds;
   Check(box.Left>=1&&box.Top>=1&&box.Right<=23&&box.Bottom<=23,"each preset fits the same optical grid");
  }
  int original=labels.Count,oldPage=page;
  try{
   Check(ApplyVirtualShortcut(-1,1," ")&&labels.Count==original+1&&labels[original]==""&&targets[original]==VirtualTarget(1),"anonymous virtual shortcut does not need a file");
   int id=original%8;
   var grid=(Grid)items[id].Content;var glyph=(System.Windows.Shapes.Path)grid.Children[1];
   double originalWidth=glyph.Width,strokeAtDefault=glyph.StrokeThickness;
   glyph.Width=40;StylizeVirtualGlyph(glyph);
   Check(glyph.StrokeThickness>strokeAtDefault&&glyph.StrokeLineJoin==PenLineJoin.Round,"vector strokes follow the actual icon size");
   glyph.Width=originalWidth;StylizeVirtualGlyph(glyph);
   Check(((Image)grid.Children[2]).Source==null&&glyph.Data.ToString()==Geometry.Parse(VirtualIcons[1]).ToString(),"selected preset renders without Windows file icon");
   ShowHint(labels[original],centers[id]);Check(hint.Visibility==Visibility.Collapsed,"no tooltip for an unnamed virtual shortcut");
   var stamp=BackupCodec.Stamp(StateDoc());var leaf=stamp.Elements("slot").Last();
   Check((string)leaf.Attribute("name")==""&&(string)leaf.Attribute("path")==VirtualTarget(1),"no-name group round-trips through backup validation");
   leaf.SetAttributeValue("path","duga-group:unknown");
   bool invalid=false;try{BackupCodec.Stamp(stamp);}catch(InvalidDataException){invalid=true;}
   Check(invalid,"unknown virtual IDs are rejected");
   items[id].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(open&&activeWing<0,"empty virtual shortcut does not launch a target or collapse the launcher");
   Links(original).Add(new Branch("Demo","notepad.exe"));
   items[id].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(activeWing==id&&wingCenters.Count==1,"virtual shortcut opens its existing nested arc");
   Check(ApplyVirtualShortcut(original,3," Музыка ")&&labels[original]=="Музыка"&&VirtualIconIndex(targets[original])==3&&Links(original).Count==1,"edit preserves nested shortcuts");
   Check(!CanTransfer(new MoveRef(original),new MoveRef(0),true),"virtual groups stay in the top-level ring");
   TextBox input;Func<int> getIcon;
   var editor=BuildVirtualEditor(3,"Музыка",false,out input,out getIcon);
   var panel=(StackPanel)((Border)editor.Content).Child;var options=(UniformGrid)panel.Children[3];
   ((Button)((Border)options.Children[6]).Child).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(options.Children.Count==8&&getIcon()==6&&input.Text=="Музыка","picker offers eight actionable icons with editable name");
   var root=(FrameworkElement)editor.Content;root.Measure(new Size(356,400));root.Arrange(new Rect(0,0,356,root.DesiredSize.Height));root.UpdateLayout();
   var bmp=new RenderTargetBitmap(712,(int)Math.Ceiling(root.DesiredSize.Height*2),192,192,PixelFormats.Pbgra32);
   bmp.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
   using(var outFile=File.Create(Path.ChangeExtension(file,null)+"-Virtual.png"))png.Save(outFile);
   editor.Close();
  }finally{
   if(labels.Count>original){labels.RemoveAt(original);targets.RemoveAt(original);if(branches.Count>original)branches.RemoveAt(original);}
   page=oldPage;Collapse();RefreshPage();
  }
 }
}}
