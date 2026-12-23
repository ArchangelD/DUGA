using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FrostLineLens {
static class OrbColorDialog {
 static SolidColorBrush B(string s){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));}
 static Color Sample(double hue,double saturation){
  double k=(hue%1)*6;int i=(int)k;double f=k-i,p=1-saturation,q=1-saturation*f,t=1-saturation*(1-f);
  double[] rgb=i==0?new[]{1.0,t,p}:i==1?new[]{q,1.0,p}:i==2?new[]{p,1.0,t}:i==3?new[]{p,q,1.0}:i==4?new[]{t,p,1.0}:new[]{1.0,p,q};
  return Color.FromRgb((byte)Math.Round(rgb[0]*255),(byte)Math.Round(rgb[1]*255),(byte)Math.Round(rgb[2]*255));
 }
 public static bool TryHex(string raw,out Color color){
  string t=(raw??"").Trim();if(t.StartsWith("#"))t=t.Substring(1);
  int n;color=Colors.Transparent;
  if(t.Length!=6||!int.TryParse(t,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out n))return false;
  color=Color.FromRgb((byte)(n>>16),(byte)((n>>8)&255),(byte)(n&255));return true;
 }
 internal static Button ButtonFor(string title, bool primary=false){
  var b=new Button{Content=title,Margin=new Thickness(4,0,0,0),Padding=new Thickness(12,6,12,6),Foreground=B("#F2F1F6"),
   Background=B(primary?"#47556A":"#33353D"),BorderBrush=B("#5D6370"),BorderThickness=new Thickness(1)};
  var rim=new FrameworkElementFactory(typeof(Border));rim.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
  rim.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
  rim.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
  rim.SetValue(Border.BorderThicknessProperty,new Thickness(1));
  var label=new FrameworkElementFactory(typeof(ContentPresenter));
  label.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
  label.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
  label.SetValue(FrameworkElement.MarginProperty,new TemplateBindingExtension(Control.PaddingProperty));rim.AppendChild(label);
  b.Template=new ControlTemplate(typeof(Button)){VisualTree=rim};
  Action accent=()=>b.BorderBrush=B(b.IsMouseOver||b.IsKeyboardFocused?"#A4B5CB":"#5D6370");
  b.MouseEnter+=(s,e)=>accent();b.MouseLeave+=(s,e)=>accent();b.GotKeyboardFocus+=(s,e)=>accent();b.LostKeyboardFocus+=(s,e)=>accent();
  return b;
 }
 public static Color? Pick(Window owner,Color initial,Action<Color> livePreview,string titleOverride=null){
  var w=new Window{Icon=DugaBrand.AtSize(32),Title=titleOverride??L10n.T("Цвет шара","Orb color"),Width=386,SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.None,
   ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,ShowInTaskbar=false,WindowStartupLocation=owner==null?WindowStartupLocation.CenterScreen:WindowStartupLocation.CenterOwner,
   Background=Brushes.Transparent,Foreground=B("#EEEDF2"),FontFamily=new FontFamily("Segoe UI"),FontSize=13};
  if(owner!=null)w.Owner=owner;
  var body=new StackPanel();
  w.Content=new Border{Child=body,Padding=new Thickness(18),CornerRadius=new CornerRadius(13),BorderBrush=B("#626672"),BorderThickness=new Thickness(1),Background=B("#212227")};
  var title=new TextBlock{Text=titleOverride??L10n.T("Цвет шара","Orb color"),FontSize=20,FontWeight=FontWeights.SemiBold,Padding=new Thickness(0,0,0,4)};
  title.MouseLeftButtonDown+=(s,e)=>{if(e.ButtonState==MouseButtonState.Pressed)try{w.DragMove();}catch(InvalidOperationException){} };
  body.Children.Add(title);
  var top=new DockPanel{Margin=new Thickness(0,9,0,10)};body.Children.Add(top);
  var swatch=new Border{Width=42,Height=30,CornerRadius=new CornerRadius(9),Margin=new Thickness(0,0,10,0),BorderBrush=B("#77808C"),BorderThickness=new Thickness(1)};
  top.Children.Add(swatch);
  top.Children.Add(new TextBlock{Text="HEX",Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Center,Foreground=B("#BCC4D3")});
  var hex=new TextBox{MaxLength=7,Padding=new Thickness(8,4,8,4),Foreground=w.Foreground,Background=B("#2C2F36"),ToolTip=L10n.T("Цвет в формате #RRGGBB","Color in #RRGGBB format")};
  top.Children.Add(hex);
  var spectrum=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
  var colors=new[]{Colors.Red,Colors.Yellow,Colors.Lime,Colors.Cyan,Colors.Blue,Colors.Magenta,Colors.Red};
  for(int i=0;i<colors.Length;i++)spectrum.GradientStops.Add(new GradientStop(colors[i],i/6.0));
  var area=new Grid{Height=66,ClipToBounds=true,Background=spectrum,Cursor=Cursors.Cross,ToolTip=L10n.T("По горизонтали — оттенок, по вертикали — насыщенность","Horizontal: hue. Vertical: saturation.")};
  area.Children.Add(new Border{Background=new LinearGradientBrush(Colors.White,Color.FromArgb(0,255,255,255),90),IsHitTestVisible=false});
  body.Children.Add(area);
  var bars=new Slider[3];var numbers=new TextBlock[3];
  for(int j=0;j<3;j++){
   var row=new DockPanel{Margin=new Thickness(0,8,0,0)};body.Children.Add(row);
   row.Children.Add(new TextBlock{Text="RGB"[j].ToString(),Width=23,VerticalAlignment=VerticalAlignment.Center});
   numbers[j]=new TextBlock{Width=31,TextAlignment=TextAlignment.Right,VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(numbers[j],Dock.Right);row.Children.Add(numbers[j]);
   bars[j]=new Slider{Minimum=0,Maximum=255,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true};
   System.Windows.Automation.AutomationProperties.SetName(bars[j],"RGB"[j].ToString());row.Children.Add(bars[j]);
  }
  var presets=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,14,0,0)};body.Children.Add(presets);
  var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,16,0,0)};body.Children.Add(footer);
  var cancel=ButtonFor(L10n.T("Отмена","Cancel"));cancel.IsCancel=true;footer.Children.Add(cancel);
  var ok=ButtonFor(L10n.T("Применить","Apply"),true);ok.IsDefault=true;footer.Children.Add(ok);
  Color selected=initial;bool busy=false;
  Action<Color,bool,bool> set=(c,write,preview)=>{
   busy=true;
   try{
    selected=c;int[] values={c.R,c.G,c.B};
    for(int j=0;j<3;j++){bars[j].Value=values[j];numbers[j].Text=values[j].ToString();}
    swatch.Background=new SolidColorBrush(c);
    if(write)hex.Text=string.Format("#{0:X2}{1:X2}{2:X2}",c.R,c.G,c.B);
    hex.BorderBrush=B("#6B7382");ok.IsEnabled=true;
   }finally{busy=false;}
   if(preview&&livePreview!=null)livePreview(c);
  };
  foreach(var slider in bars)slider.ValueChanged+=(s,e)=>{if(!busy)set(Color.FromRgb((byte)bars[0].Value,(byte)bars[1].Value,(byte)bars[2].Value),true,true);};
  hex.TextChanged+=(s,e)=>{if(busy)return;Color c;if(TryHex(hex.Text,out c))set(c,false,true);else{ok.IsEnabled=false;hex.BorderBrush=B("#D48076");}};
  Action<Point> pick=p=>{if(area.ActualWidth>0&&area.ActualHeight>0)set(Sample(Math.Max(0,Math.Min(1,p.X/area.ActualWidth)),Math.Max(0,Math.Min(1,p.Y/area.ActualHeight))),true,true);};
  area.MouseLeftButtonDown+=(s,e)=>{area.CaptureMouse();pick(e.GetPosition(area));};
  area.MouseMove+=(s,e)=>{if(area.IsMouseCaptured)pick(e.GetPosition(area));};
  area.MouseLeftButtonUp+=(s,e)=>area.ReleaseMouseCapture();
  var palette=new[]{B("#A0A0A8"),B("#50ADAA"),B("#7498D6"),B("#A186CE"),B("#C59864")};
  var names=new[]{L10n.T("Серый","Gray"),L10n.T("Лагуна","Lagoon"),L10n.T("Лёд","Ice"),L10n.T("Аметист","Amethyst"),L10n.T("Янтарь","Amber")};
  for(int i=0;i<palette.Length;i++){
   var brush=palette[i];var b=ButtonFor(names[i]);b.Padding=new Thickness(7,5,7,5);b.ToolTip=names[i];
   b.Content=new Border{Width=27,Height=16,CornerRadius=new CornerRadius(5),Background=brush};System.Windows.Automation.AutomationProperties.SetName(b,names[i]);
   b.Click+=(s,e)=>set(brush.Color,true,true);presets.Children.Add(b);
  }
  ok.Click+=(s,e)=>w.DialogResult=true;
  set(initial,true,false);w.Loaded+=(s,e)=>hex.Focus();
  return w.ShowDialog()==true?selected:(Color?)null;
 }
}}
