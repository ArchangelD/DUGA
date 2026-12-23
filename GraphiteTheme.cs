using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Markup;
namespace FrostLineLens {
static class GraphiteTheme {
 public static void Apply(Application app){
  if(!SystemParameters.HighContrast)app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(@"<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
 <SolidColorBrush x:Key=""MenuSurface"" Color=""#FC212225""/>
 <SolidColorBrush x:Key=""MenuStroke"" Color=""#565961""/>
 <SolidColorBrush x:Key=""MenuInk"" Color=""#F0F0F4""/>
 <SolidColorBrush x:Key=""MenuMute"" Color=""#ADB1BA""/>
 <Style TargetType=""Slider"">
  <Setter Property=""Focusable"" Value=""True""/>
  <Setter Property=""FocusVisualStyle"" Value=""{x:Null}""/>
  <Setter Property=""Template""><Setter.Value>
   <ControlTemplate TargetType=""Slider"">
    <Grid Background=""Transparent"" SnapsToDevicePixels=""True"">
     <Border x:Name=""Rail"" Height=""3"" Margin=""6,0"" VerticalAlignment=""Center"" Background=""#88969FAC"" CornerRadius=""1.5""/>
     <Track x:Name=""PART_Track"" Minimum=""{TemplateBinding Minimum}"" Maximum=""{TemplateBinding Maximum}"" Value=""{Binding Value, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}"">
      <Track.DecreaseRepeatButton><RepeatButton Command=""Slider.DecreaseLarge"" Focusable=""False""><RepeatButton.Template><ControlTemplate TargetType=""RepeatButton""><Border Height=""3"" Margin=""6,0,0,0"" VerticalAlignment=""Center"" Background=""#C4D5DF"" CornerRadius=""1.5""/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
      <Track.IncreaseRepeatButton><RepeatButton Command=""Slider.IncreaseLarge"" Focusable=""False""><RepeatButton.Template><ControlTemplate TargetType=""RepeatButton""><Grid Background=""Transparent""/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>
      <Track.Thumb><Thumb Width=""14""><Thumb.Template><ControlTemplate TargetType=""Thumb"">
       <Grid Background=""Transparent""><Ellipse x:Name=""Knob"" Width=""10"" Height=""10"" Fill=""#ECF4F9"" Stroke=""#53626E"" StrokeThickness=""1"" HorizontalAlignment=""Center"" VerticalAlignment=""Center""/></Grid>
       <ControlTemplate.Triggers><Trigger Property=""IsMouseOver"" Value=""True""><Setter TargetName=""Knob"" Property=""Fill"" Value=""#FFFFFF""/></Trigger><Trigger Property=""IsDragging"" Value=""True""><Setter TargetName=""Knob"" Property=""Stroke"" Value=""#718D9D""/></Trigger></ControlTemplate.Triggers>
      </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
     </Track>
    </Grid>
    <ControlTemplate.Triggers><Trigger Property=""IsKeyboardFocused"" Value=""True""><Setter TargetName=""Rail"" Property=""Background"" Value=""#A8C6D5E0""/></Trigger></ControlTemplate.Triggers>
   </ControlTemplate>
  </Setter.Value></Setter>
 </Style>
 <Style TargetType=""ContextMenu"">
  <Setter Property=""OverridesDefaultStyle"" Value=""True""/><Setter Property=""HasDropShadow"" Value=""False""/>
  <Setter Property=""Foreground"" Value=""{StaticResource MenuInk}""/><Setter Property=""FontFamily"" Value=""Segoe UI""/><Setter Property=""FontSize"" Value=""13""/>
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""ContextMenu"">
   <Border Background=""{StaticResource MenuSurface}"" BorderBrush=""{StaticResource MenuStroke}"" BorderThickness=""1"" CornerRadius=""11"" Padding=""5"">
    <ItemsPresenter KeyboardNavigation.DirectionalNavigation=""Cycle""/>
   </Border>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType=""MenuItem"">
  <Setter Property=""OverridesDefaultStyle"" Value=""True""/><Setter Property=""Foreground"" Value=""{StaticResource MenuInk}""/>
  <Setter Property=""FontFamily"" Value=""Segoe UI""/><Setter Property=""FontSize"" Value=""13""/>
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""MenuItem"">
   <Grid SnapsToDevicePixels=""True"">
    <Border x:Name=""Row"" Background=""Transparent"" BorderBrush=""Transparent"" BorderThickness=""1"" CornerRadius=""6"" Padding=""7,5"">
     <Grid MinWidth=""100"" MinHeight=""18"">
      <Grid.ColumnDefinitions><ColumnDefinition Width=""20""/><ColumnDefinition/><ColumnDefinition Width=""15""/></Grid.ColumnDefinitions>
      <TextBlock x:Name=""Mark"" Text=""✓"" Foreground=""#C0C9D3"" HorizontalAlignment=""Left"" VerticalAlignment=""Center"" Visibility=""Hidden""/>
      <ContentPresenter Grid.Column=""1"" ContentSource=""Header"" RecognizesAccessKey=""True"" VerticalAlignment=""Center""/>
      <TextBlock x:Name=""Arrow"" Grid.Column=""2"" Text=""›"" Foreground=""{StaticResource MenuMute}"" VerticalAlignment=""Center"" HorizontalAlignment=""Right"" FontSize=""16"" Visibility=""Hidden""/>
     </Grid>
    </Border>
    <Popup x:Name=""PART_Popup"" Placement=""Right"" PlacementTarget=""{Binding RelativeSource={RelativeSource TemplatedParent}}"" HorizontalOffset=""2"" AllowsTransparency=""True"" Focusable=""False"" PopupAnimation=""None"" IsOpen=""{TemplateBinding IsSubmenuOpen}"">
     <Border Background=""{StaticResource MenuSurface}"" BorderBrush=""{StaticResource MenuStroke}"" BorderThickness=""1"" CornerRadius=""10"" Padding=""5"">
      <ItemsPresenter KeyboardNavigation.DirectionalNavigation=""Cycle""/>
     </Border>
    </Popup>
   </Grid>
   <ControlTemplate.Triggers>
    <Trigger Property=""IsChecked"" Value=""True""><Setter TargetName=""Mark"" Property=""Visibility"" Value=""Visible""/></Trigger>
    <Trigger Property=""HasItems"" Value=""True""><Setter TargetName=""Arrow"" Property=""Visibility"" Value=""Visible""/></Trigger>
    <Trigger Property=""IsHighlighted"" Value=""True""><Setter TargetName=""Row"" Property=""Background"" Value=""#36383D""/></Trigger>
    <Trigger Property=""IsSubmenuOpen"" Value=""True""><Setter TargetName=""Row"" Property=""Background"" Value=""#36383D""/></Trigger>
    <Trigger Property=""IsKeyboardFocused"" Value=""True""><Setter TargetName=""Row"" Property=""BorderBrush"" Value=""#818592""/></Trigger>
    <Trigger Property=""IsEnabled"" Value=""False""><Setter Property=""Foreground"" Value=""#777A83""/></Trigger>
   </ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType=""Separator"">
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""Separator"">
   <Border Height=""1"" Background=""#45474D"" Margin=""9,4""/>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType=""ToolTip"">
  <Setter Property=""OverridesDefaultStyle"" Value=""True""/><Setter Property=""HasDropShadow"" Value=""False""/>
  <Setter Property=""Foreground"" Value=""{StaticResource MenuInk}""/>
  <Setter Property=""FontFamily"" Value=""Segoe UI""/><Setter Property=""FontSize"" Value=""12""/>
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""ToolTip"">
   <Border Background=""{StaticResource MenuSurface}"" BorderBrush=""{StaticResource MenuStroke}"" BorderThickness=""1"" CornerRadius=""7"" Padding=""9,5"">
    <ContentPresenter/>
   </Border>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
</ResourceDictionary>"));
 }
 static SolidColorBrush B(string s){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));}
 public static void Notice(Window owner,string title,string message){
  if(SystemParameters.HighContrast){MessageBox.Show(owner,message,title);return;}
  var w=new Window{Icon=DugaBrand.AtSize(32),Owner=owner,Title=title,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=340,
    SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
    AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,FontFamily=new FontFamily("Segoe UI")};
  var body=new StackPanel();
  body.Children.Add(new TextBlock{Text=title,Foreground=B("#F0F0F4"),FontWeight=FontWeights.SemiBold,FontSize=16,TextWrapping=TextWrapping.Wrap});
  body.Children.Add(new TextBlock{Text=message,Foreground=B("#C6C9D0"),FontSize=13,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,15)});
  var ok=new Button{Content=L10n.T("ОК","OK"),IsDefault=true,IsCancel=true,Padding=new Thickness(15,5,15,5),MinWidth=56,HorizontalAlignment=HorizontalAlignment.Right,
    Foreground=B("#F0F0F4"),Background=B("#35373E"),BorderBrush=B("#676A76"),BorderThickness=new Thickness(1)};
  var frame=new FrameworkElementFactory(typeof(Border));frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));
  frame.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
  frame.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
  frame.SetValue(Border.BorderThicknessProperty,new Thickness(1));
  var text=new FrameworkElementFactory(typeof(ContentPresenter));text.SetValue(FrameworkElement.MarginProperty,new TemplateBindingExtension(Control.PaddingProperty));
  text.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);frame.AppendChild(text);
  ok.Template=new ControlTemplate(typeof(Button)){VisualTree=frame};
  ok.MouseEnter+=(s,e)=>ok.Background=B("#464850");ok.MouseLeave+=(s,e)=>ok.Background=B("#35373E");
  ok.Click+=(s,e)=>w.Close();body.Children.Add(ok);
  w.Content=new Border{Child=body,Padding=new Thickness(17),CornerRadius=new CornerRadius(12),Background=B("#FC212225"),BorderBrush=B("#565961"),BorderThickness=new Thickness(1)};
  w.Loaded+=(s,e)=>ok.Focus();
  w.ShowDialog();
 }
}}
