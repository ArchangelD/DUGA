using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Automation;
using System.Windows.Interop;

namespace FrostLineLens {
sealed partial class LensWindow {
 static string[] PickerStyles {get{return new[]{
  L10n.T("Тонкие","Thin"),L10n.T("Лёгкие","Light"),L10n.T("Контурные","Regular"),
  L10n.T("Жирные","Bold"),L10n.T("Заливка","Fill"),L10n.T("Двухтоновые","Duotone"),
  L10n.T("Пастельный контур","Pastel outline"),L10n.T("Цветная заливка","Colored fill"),
  L10n.T("Двухцветные","Two colors"),L10n.T("Градиентные","Gradient"),L10n.T("Яркие контуры","Vivid outlines")};}}
 // The five colored variants use the exact sample palette from the approved
 // preview. Other glyphs choose from that palette by a stable name hash.
 static readonly string[] PickerPaletteNames={"folder","star","briefcase","music-notes","game-controller","camera","wrench","bookmark","file-text","globe"};
 static readonly string[] PickerPastel={"#F6C969","#F2A75B","#8DAFF1","#EF99D2","#B7A7FF","#7DCFE0","#A6D8D4","#F6A2A5","#83DBB3","#89AFFB"};
 static readonly string[] PickerContrast={"#CE8336","#E56D7A","#5062BF","#9565E2","#7450E2","#157CA9","#358D89","#C35E8A","#218E7B","#3658C4"};
 static readonly string[] PickerVivid={"#FFC137","#FF8F42","#4E96FF","#FF69C9","#AA7CFF","#3EE4F6","#53E8CB","#FF6F8F","#37E5A0","#3C8BFF"};
 static string PickerAutoColor(string name,int style,int channel){
  int i=Array.IndexOf(PickerPaletteNames,name);
  if(i<0){i=0;foreach(char c in name??"")i=(i*31+c)%PickerPaletteNames.Length;}
  if(channel!=0)return style==8||style==9?PickerContrast[i]:"#7498D6";
  return style==10?PickerVivid[i]:style>=6?PickerPastel[i]:"#D7DFEA";
 }
 static void PickerId(DependencyObject target,string id,string name=null){
  AutomationProperties.SetAutomationId(target,id);
  if(name!=null)AutomationProperties.SetName(target,name);
 }
 Window BuildIconPicker(string initialIcon,string name,bool adding,bool shellAvailable,out TextBox nameBox,out Func<string> choice,ImageSource originalArt=null){
  bool high=SystemParameters.HighContrast;
  Brush ink=high?SystemColors.WindowTextBrush:BrushFrom("#E9EDF4"),mute=high?SystemColors.WindowTextBrush:BrushFrom("#ABB7C7"),
   surface=high?SystemColors.WindowBrush:BrushFrom("#20232B"),panel=high?SystemColors.WindowBrush:BrushFrom("#292D36"),
   line=high?SystemColors.WindowTextBrush:BrushFrom("#535E6B"),selectedBg=high?SystemColors.HighlightBrush:BrushFrom("#3C5268");
  string title=adding?VirtualTitle:L10n.T("Название и значок","Name and icon");
  Rect work=SystemParameters.WorkArea;System.Drawing.Rectangle pixels=System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
  try{
   if(IsVisible&&PresentationSource.FromVisual(canvas)!=null){
    var screenPoint=canvas.PointToScreen(LayoutCenter);pixels=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)screenPoint.X,(int)screenPoint.Y)).WorkingArea;
    var dpi=VisualTreeHelper.GetDpi(canvas);work=new Rect(pixels.X/dpi.DpiScaleX,pixels.Y/dpi.DpiScaleY,pixels.Width/dpi.DpiScaleX,pixels.Height/dpi.DpiScaleY);
   }
  }catch(InvalidOperationException){}
  double width=Math.Max(390,Math.Min(796,work.Width-24)),height=Math.Max(320,Math.Min(646,work.Height-24));
  var w=new Window{Icon=DugaBrand.AtSize(32),Title=title,Width=width,Height=height,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
   AllowsTransparency=true,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Brushes.Transparent,
   Foreground=ink,Topmost=Topmost,FontFamily=new FontFamily("Segoe UI"),FontSize=12,UseLayoutRounding=true};
  OrganizerTheme.Apply(w);
  var body=new Grid();foreach(var h in new[]{GridLength.Auto,GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto})body.RowDefinitions.Add(new RowDefinition{Height=h});
  w.Content=new Border{Child=body,Padding=new Thickness(width<600?12:18),CornerRadius=new CornerRadius(14),BorderBrush=line,BorderThickness=new Thickness(1),Background=surface};
  var header=new TextBlock{Text=title,FontSize=20,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,10)};
  header.MouseLeftButtonDown+=(s,e)=>{if(e.ButtonState==MouseButtonState.Pressed)try{w.DragMove();}catch(InvalidOperationException){}};body.Children.Add(header);
  Func<string,TextBlock> small=t=>new TextBlock{Text=t,Foreground=mute,Margin=new Thickness(0,0,0,4)};
  var nameRow=new DockPanel{LastChildFill=true,Margin=new Thickness(0,0,0,10)};Grid.SetRow(nameRow,1);body.Children.Add(nameRow);
  var label=small(L10n.T("Название","Name"));label.VerticalAlignment=VerticalAlignment.Center;label.Margin=new Thickness(0,0,10,0);nameRow.Children.Add(label);
  var input=new TextBox{Text=name??"",MaxLength=shellAvailable?255:64,Padding=new Thickness(8,5,8,5),Background=panel,Foreground=ink,CaretBrush=ink,BorderBrush=line};
  Func<bool> validName=()=>shellAvailable?input.Text.Trim().Length<=255&&!input.Text.Trim().Any(char.IsControl):ValidVirtualName(input.Text.Trim());
  PickerId(input,"NameInput",L10n.T("Название ярлыка","Shortcut name"));nameRow.Children.Add(input);nameBox=input;
  var main=new Grid();main.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});main.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(width<625?172:210)});Grid.SetRow(main,2);body.Children.Add(main);
  var library=new Grid{Margin=new Thickness(0,0,10,0)};foreach(var h in new[]{GridLength.Auto,GridLength.Auto,GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto})library.RowDefinitions.Add(new RowDefinition{Height=h});main.Children.Add(library);
  var search=new TextBox{Padding=new Thickness(8,6,8,6),Background=panel,Foreground=ink,CaretBrush=ink,BorderBrush=line,Margin=new Thickness(0,0,0,6)};
  PickerId(search,"IconSearch",L10n.T("Поиск значков","Search icons"));search.ToolTip=L10n.T("Поиск по названию (русский или английский)","Search by name (Russian or English)");
  var finder=new DockPanel{LastChildFill=true};var searchLabel=small(L10n.T("Поиск","Search"));searchLabel.VerticalAlignment=VerticalAlignment.Center;searchLabel.Margin=new Thickness(0,0,6,6);finder.Children.Add(searchLabel);finder.Children.Add(search);library.Children.Add(finder);
  var quick=new WrapPanel{Margin=new Thickness(0,0,0,3)};FrameworkElement quickView=quick;
  if(width<625)quickView=new ScrollViewer{Content=quick,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
  Grid.SetRow(quickView,1);library.Children.Add(quickView);
  var status=small("");status.Margin=new Thickness(0,0,0,4);PickerId(status,"IconCount");Grid.SetRow(status,2);library.Children.Add(status);
  var gallery=new WrapPanel{Margin=new Thickness(0,0,4,0)};var galleryScroll=new ScrollViewer{Content=gallery,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,CanContentScroll=false};PickerId(galleryScroll,"IconGrid");Grid.SetRow(galleryScroll,3);library.Children.Add(galleryScroll);
  var navigation=new DockPanel{LastChildFill=true,Margin=new Thickness(0,6,0,0)};Grid.SetRow(navigation,4);library.Children.Add(navigation);
  var prev=OrbColorDialog.ButtonFor("‹");var next=OrbColorDialog.ButtonFor("›");prev.Padding=next.Padding=new Thickness(12,3,12,3);
  PickerId(prev,"IconPrevious",L10n.T("Предыдущая страница","Previous page"));PickerId(next,"IconNext",L10n.T("Следующая страница","Next page"));DockPanel.SetDock(prev,Dock.Left);DockPanel.SetDock(next,Dock.Right);navigation.Children.Add(prev);navigation.Children.Add(next);
  var pageLabel=small("");pageLabel.VerticalAlignment=VerticalAlignment.Center;pageLabel.TextAlignment=TextAlignment.Center;PickerId(pageLabel,"IconPage");navigation.Children.Add(pageLabel);
  var sideFrame=new Border{BorderBrush=line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(10),Background=panel};Grid.SetColumn(sideFrame,1);main.Children.Add(sideFrame);
  var side=new StackPanel();sideFrame.Child=new ScrollViewer{Content=side,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  side.Children.Add(small(L10n.T("Предпросмотр","Preview")));
  var preview=new ContentControl{Height=93,HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center};PickerId(preview,"IconPreview");side.Children.Add(preview);
  var picked=new TextBlock{Foreground=ink,TextAlignment=TextAlignment.Center,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,2,0,12)};side.Children.Add(picked);
  side.Children.Add(small(L10n.T("Стиль","Style")));
  var styles=new ComboBox{ItemsSource=PickerStyles,Foreground=ink,Background=surface,BorderBrush=line,Padding=new Thickness(4),MinHeight=28,Margin=new Thickness(0,0,0,10)};

  PickerId(styles,"IconStyle",L10n.T("Стиль значка","Icon style"));side.Children.Add(styles);
  var colors=new Button[2];var swatches=new Border[2];var colorTexts=new TextBlock[2];var paletteRows=new WrapPanel[2];
  string[] palette={"#D7DFEA","#90C9FF","#72DFC4","#BBA5EE","#F4B17B","#FF799D"};
  for(int n=0;n<2;n++){
   side.Children.Add(small(n==0?L10n.T("Основной цвет","Primary color"):L10n.T("Второй цвет","Secondary color")));
   colors[n]=OrbColorDialog.ButtonFor("");colors[n].Margin=new Thickness(0,0,0,5);colors[n].Padding=new Thickness(6,5,6,5);colors[n].HorizontalAlignment=HorizontalAlignment.Stretch;
   PickerId(colors[n],n==0?"PrimaryColor":"SecondaryColor",n==0?L10n.T("Выбрать основной цвет","Choose primary color"):L10n.T("Выбрать второй цвет","Choose secondary color"));
   var swatchRow=new StackPanel{Orientation=Orientation.Horizontal};swatches[n]=new Border{Width=22,Height=16,CornerRadius=new CornerRadius(4),BorderBrush=line,BorderThickness=new Thickness(1),Margin=new Thickness(0,0,7,0)};swatchRow.Children.Add(swatches[n]);
   colorTexts[n]=new TextBlock{VerticalAlignment=VerticalAlignment.Center};swatchRow.Children.Add(colorTexts[n]);colors[n].Content=swatchRow;side.Children.Add(colors[n]);paletteRows[n]=new WrapPanel{Margin=new Thickness(0,0,0,8)};side.Children.Add(paletteRows[n]);
  }
  var autoPalette=OrbColorDialog.ButtonFor(L10n.T("Автопалитра","Auto palette"));autoPalette.Margin=new Thickness(0,0,0,7);autoPalette.Padding=new Thickness(5,3,5,3);PickerId(autoPalette,"IconAutoPalette");autoPalette.ToolTip=L10n.T("Вернуть цвета выбранного стиля","Restore style defaults");side.Children.Add(autoPalette);
  var help=new TextBlock{Text=L10n.T("Выбранные вручную цвета сохраняются при смене стиля. Второй цвет: двухцветные и градиентные.","Manual colors remain when switching styles. Secondary: Two colors and Gradient."),TextWrapping=TextWrapping.Wrap,Foreground=mute,FontSize=11};side.Children.Add(help);
  var footer=new DockPanel{LastChildFill=true,Margin=new Thickness(0,12,0,0)};Grid.SetRow(footer,3);body.Children.Add(footer);
  var keep=OrbColorDialog.ButtonFor(L10n.T("Вернуть значок","Keep current icon"));keep.Margin=new Thickness(0);PickerId(keep,"IconKeepCurrent");DockPanel.SetDock(keep,Dock.Left);footer.Children.Add(keep);
  var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};footer.Children.Add(actions);
  var cancel=OrbColorDialog.ButtonFor(L10n.T("Отмена","Cancel"));cancel.IsCancel=true;PickerId(cancel,"IconCancel");actions.Children.Add(cancel);
  var ok=OrbColorDialog.ButtonFor(adding?L10n.T("Создать","Create"):L10n.T("Применить","Apply"),true);ok.IsDefault=true;PickerId(ok,"IconApply");actions.Children.Add(ok);
  int style=2,indexPage=0;string primary="#D7DFEA",secondary="#7498D6",active=null,phosphorName=null;
  bool manualPrimary=false,manualSecondary=false;
  var quickButtons=new Dictionary<string,Button>();var cells=new Dictionary<string,Button>();bool refreshing=false;const int pageSize=42;
  string[] results=PhosphorArt.Names??new string[0];
  Func<string,int,FrameworkElement> art=(key,size)=>{
   if(key==null){
    if(originalArt!=null)return new Image{Source=originalArt,Width=size,Height=size,Stretch=Stretch.Uniform};
    return new TextBlock{Text="↗",FontSize=size*.72,Foreground=mute,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
   }
   int i=VirtualIconIndex(key);
   if(i>=0){
    var glyph=new System.Windows.Shapes.Path{Data=Geometry.Parse(VirtualIcons[i]),Width=size,Height=size,Stretch=Stretch.Uniform,Stroke=ink,Fill=Brushes.Transparent};
    StylizeVirtualGlyph(glyph);return glyph;
   }
   string nm,a,b;int st;if(PhosphorChoice.TryRead(key,out nm,out st,out a,out b)){
    var image=PhosphorArt.Icon(nm,st,a,b);return new Image{Source=image,Width=size,Height=size,Stretch=Stretch.Uniform};
   }
   return new TextBlock{Text="?",FontSize=size*.65,Foreground=mute};
  };
  Func<string> encoded=()=>phosphorName!=null?PhosphorChoice.Encode(phosphorName,style,primary,secondary):active;
  Action redraw=null,renderPage=null,selectSaved=null;
  Action autoColors=()=>{
   if(!manualPrimary)primary=PickerAutoColor(phosphorName,style,0);
   if(!manualSecondary)secondary=PickerAutoColor(phosphorName,style,1);
  };
  redraw=()=>{
   refreshing=true;
   preview.Content=art(encoded(),72);int builtin=VirtualIconIndex(active);
   picked.Text=phosphorName!=null?phosphorName.Replace('-',' '):builtin>=0?VirtualNames[builtin]:L10n.T("Исходный значок","Original icon");
   styles.SelectedIndex=style;styles.IsEnabled=autoPalette.IsEnabled=phosphorName!=null;
   for(int n=0;n<2;n++){var color=n==0?primary:secondary;swatches[n].Background=BrushFrom(color);colorTexts[n].Text=color;colors[n].IsEnabled=paletteRows[n].IsEnabled=phosphorName!=null&&(n==0||style==8||style==9);paletteRows[n].Opacity=colors[n].IsEnabled?1:.45;}
   foreach(var pair in quickButtons)pair.Value.Background=phosphorName==null&&pair.Key==(active??"")?selectedBg:surface;
   foreach(var pair in cells)pair.Value.Background=pair.Key==phosphorName?selectedBg:surface;
   ok.IsEnabled=validName();
   refreshing=false;
  };
  Action<string> quickPick=key=>{active=key;phosphorName=null;redraw();};
  Action<string,string,string> addQuick=(key,caption,id)=>{
   var b=OrbColorDialog.ButtonFor("");b.Background=surface;b.Padding=new Thickness(7,4,7,4);b.Margin=new Thickness(0,0,3,3);b.Width=width<600?31:39;b.Height=31;b.Content=art(key,19);
   b.ToolTip=caption;PickerId(b,id,caption);b.Click+=(s,e)=>quickPick(key);quick.Children.Add(b);quickButtons[key??""]=b;
  };
  if(shellAvailable)addQuick(null,L10n.T("Исходный значок","Original icon"),"OriginalIcon");
  for(int i=0;i<VirtualKeys.Length;i++)addQuick(VirtualTarget(i),VirtualNames[i],"BuiltIn_"+VirtualKeys[i]);
  renderPage=()=>{
   gallery.Children.Clear();cells.Clear();int pages=Math.Max(1,(results.Length+pageSize-1)/pageSize);indexPage=Math.Max(0,Math.Min(indexPage,pages-1));
   status.Text=results.Length==0?L10n.T("Ничего не найдено","No icons found"):L10n.T("Значков: ","Icons: ")+results.Length+" / "+PhosphorArt.Names.Length;
   pageLabel.Text=(indexPage+1)+" / "+pages;prev.IsEnabled=indexPage>0;next.IsEnabled=indexPage+1<pages;
   foreach(var nm in results.Skip(indexPage*pageSize).Take(pageSize)){
    string current=nm;var b=OrbColorDialog.ButtonFor("");b.Background=current==phosphorName?selectedBg:surface;b.Padding=new Thickness(3);b.Width=width<600?55:70;b.Height=59;b.Margin=new Thickness(0,0,4,4);
    var tile=new StackPanel{Width=b.Width-8};
    tile.Children.Add(new Image{Width=28,Height=28,Source=PhosphorArt.Icon(current,style,manualPrimary?primary:PickerAutoColor(current,style,0),manualSecondary?secondary:PickerAutoColor(current,style,1)),Stretch=Stretch.Uniform});
    tile.Children.Add(new TextBlock{Text=current.Replace('-',' '),Foreground=ink,FontSize=10,TextTrimming=TextTrimming.CharacterEllipsis,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,3,0,0)});
    b.Content=tile;b.ToolTip=current.Replace('-',' ');PickerId(b,"Icon_"+current,current.Replace('-',' '));b.Click+=(s,e)=>{phosphorName=current;active=null;autoColors();redraw();};gallery.Children.Add(b);cells[current]=b;
   }
   galleryScroll.ScrollToTop();
  };
  selectSaved=()=>{
   string nm,a,b;int st;phosphorName=null;active=initialIcon;style=2;primary="#D7DFEA";secondary="#7498D6";manualPrimary=manualSecondary=false;
   if(PhosphorChoice.TryRead(initialIcon,out nm,out st,out a,out b)){
    phosphorName=nm;active=null;style=st;primary=a;secondary=b;manualPrimary=!string.Equals(a,PickerAutoColor(nm,st,0),StringComparison.OrdinalIgnoreCase);manualSecondary=!string.Equals(b,PickerAutoColor(nm,st,1),StringComparison.OrdinalIgnoreCase);
   }else if(VirtualIconIndex(initialIcon)<0)active=shellAvailable?null:VirtualTarget(0);
   search.Text="";results=PhosphorArt.Names;int first=Array.IndexOf(results,phosphorName);indexPage=first<0?0:first/pageSize;renderPage();redraw();
  };
  var debounce=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(120)};
  debounce.Tick+=(s,e)=>{debounce.Stop();results=PhosphorArt.Search(search.Text)??new string[0];indexPage=0;renderPage();};
  search.TextChanged+=(s,e)=>{debounce.Stop();debounce.Start();};w.Closed+=(s,e)=>debounce.Stop();
  prev.Click+=(s,e)=>{indexPage--;renderPage();};next.Click+=(s,e)=>{indexPage++;renderPage();};
  styles.SelectionChanged+=(s,e)=>{if(refreshing||styles.SelectedIndex<0)return;style=styles.SelectedIndex;autoColors();renderPage();redraw();};
  autoPalette.Click+=(s,e)=>{manualPrimary=manualSecondary=false;autoColors();renderPage();redraw();};
  Action<int,string,bool,bool> setColor=(n,c,full,manual)=>{if(n==0){primary=c;if(manual)manualPrimary=true;}else{secondary=c;if(manual)manualSecondary=true;}if(full)renderPage();redraw();};
  for(int n=0;n<2;n++){
   int channel=n;
   colors[n].Click+=(s,e)=>{
    string old=channel==0?primary:secondary;
    var chosen=OrbColorDialog.Pick(w,(Color)ColorConverter.ConvertFromString(old),c=>setColor(channel,string.Format("#{0:X2}{1:X2}{2:X2}",c.R,c.G,c.B),false,false),channel==0?L10n.T("Основной цвет значка","Primary icon color"):L10n.T("Второй цвет значка","Secondary icon color"));
    setColor(channel,chosen.HasValue?string.Format("#{0:X2}{1:X2}{2:X2}",chosen.Value.R,chosen.Value.G,chosen.Value.B):old,true,chosen.HasValue);
   };
   for(int j=0;j<palette.Length;j++){
    string value=palette[j];var b=OrbColorDialog.ButtonFor("");b.Padding=new Thickness(1);b.Margin=new Thickness(0,0,3,3);b.Width=22;b.Height=20;b.Content=new Border{Width=14,Height=12,CornerRadius=new CornerRadius(3),Background=BrushFrom(value)};
    b.ToolTip=value;PickerId(b,(channel==0?"PrimaryPreset":"SecondaryPreset")+j,value);b.Click+=(s,e)=>setColor(channel,value,true,true);paletteRows[n].Children.Add(b);
   }
  }
  keep.Click+=(s,e)=>{debounce.Stop();selectSaved();debounce.Stop();};
  input.TextChanged+=(s,e)=>ok.IsEnabled=validName();ok.Click+=(s,e)=>{if(validName())w.DialogResult=true;};
  choice=encoded;selectSaved();debounce.Stop();
  if(!testMode)w.SourceInitialized+=(s,e)=>{
   var hwnd=new WindowInteropHelper(w).Handle;
   var source=PresentationSource.FromVisual(w);if(source==null||source.CompositionTarget==null)return;
   var transform=source.CompositionTarget.TransformToDevice;
   int pw=(int)Math.Min(pixels.Width-8,Math.Round(w.Width*transform.M11)),ph=(int)Math.Min(pixels.Height-8,Math.Round(w.Height*transform.M22));
   SetWindowPos(hwnd,IntPtr.Zero,pixels.Left+(pixels.Width-pw)/2,pixels.Top+(pixels.Height-ph)/2,pw,ph,0x214);
  };
  w.Loaded+=(s,e)=>{input.Focus();input.SelectAll();};
  return w;
 }
}}
