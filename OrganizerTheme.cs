using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Markup;

namespace FrostLineLens {
static class OrganizerTheme {
 [DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 public static void Apply(Window window){
  if(SystemParameters.HighContrast)return;
  window.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(@"<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
 <SolidColorBrush x:Key=""OrganizerSurface"" Color=""#24272E""/>
 <SolidColorBrush x:Key=""OrganizerRaised"" Color=""#30343D""/>
 <SolidColorBrush x:Key=""OrganizerHover"" Color=""#3B414E""/>
 <SolidColorBrush x:Key=""OrganizerStroke"" Color=""#515866""/>
 <SolidColorBrush x:Key=""OrganizerInk"" Color=""#EEF1F7""/>
 <SolidColorBrush x:Key=""OrganizerAccent"" Color=""#A9C3DA""/>
 <SolidColorBrush x:Key=""{x:Static SystemColors.HighlightBrushKey}"" Color=""#435670""/>
 <SolidColorBrush x:Key=""{x:Static SystemColors.HighlightTextBrushKey}"" Color=""#FFFFFF""/>
 <SolidColorBrush x:Key=""{x:Static SystemColors.InactiveSelectionHighlightBrushKey}"" Color=""#363F50""/>
 <SolidColorBrush x:Key=""{x:Static SystemColors.InactiveSelectionHighlightTextBrushKey}"" Color=""#EEF1F7""/>
 <Style TargetType=""TabControl"">
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""TabControl"">
   <DockPanel LastChildFill=""True"">
    <TabPanel IsItemsHost=""True"" DockPanel.Dock=""Top"" Margin=""0,0,0,7"" KeyboardNavigation.TabIndex=""1""/>
    <Border Background=""{StaticResource OrganizerSurface}"" BorderBrush=""{StaticResource OrganizerStroke}"" BorderThickness=""1"" CornerRadius=""10"">
     <ContentPresenter x:Name=""PART_SelectedContentHost"" ContentSource=""SelectedContent"" Margin=""{TemplateBinding Padding}""/>
    </Border>
   </DockPanel>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType=""TabItem"">
  <Setter Property=""Foreground"" Value=""{StaticResource OrganizerInk}""/>
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""TabItem"">
   <Border x:Name=""Chrome"" Padding=""12,7"" Margin=""0,0,5,0"" CornerRadius=""7"" Background=""{StaticResource OrganizerSurface}"" BorderBrush=""{StaticResource OrganizerStroke}"" BorderThickness=""1"">
    <ContentPresenter ContentSource=""Header"" RecognizesAccessKey=""True""/>
   </Border>
   <ControlTemplate.Triggers>
    <Trigger Property=""IsMouseOver"" Value=""True""><Setter TargetName=""Chrome"" Property=""Background"" Value=""{StaticResource OrganizerHover}""/></Trigger>
    <Trigger Property=""IsSelected"" Value=""True""><Setter TargetName=""Chrome"" Property=""Background"" Value=""{StaticResource OrganizerRaised}""/><Setter TargetName=""Chrome"" Property=""BorderBrush"" Value=""#7E93A9""/></Trigger>
    <Trigger Property=""IsKeyboardFocused"" Value=""True""><Setter TargetName=""Chrome"" Property=""BorderBrush"" Value=""{StaticResource OrganizerAccent}""/></Trigger>
   </ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType=""TextBox"">
  <Setter Property=""Foreground"" Value=""{StaticResource OrganizerInk}""/>
  <Setter Property=""CaretBrush"" Value=""{StaticResource OrganizerInk}""/>
  <Setter Property=""SelectionBrush"" Value=""{StaticResource OrganizerAccent}""/>
  <Setter Property=""Padding"" Value=""8,4""/>
  <Setter Property=""VerticalContentAlignment"" Value=""Center""/>
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""TextBox"">
   <Border x:Name=""Chrome"" Background=""{StaticResource OrganizerRaised}"" BorderBrush=""{StaticResource OrganizerStroke}"" BorderThickness=""1"" CornerRadius=""6"">
    <ScrollViewer x:Name=""PART_ContentHost"" Focusable=""False"" Margin=""{TemplateBinding Padding}"" VerticalAlignment=""{TemplateBinding VerticalContentAlignment}""/>
   </Border>
   <ControlTemplate.Triggers>
    <Trigger Property=""IsKeyboardFocusWithin"" Value=""True""><Setter TargetName=""Chrome"" Property=""BorderBrush"" Value=""{StaticResource OrganizerAccent}""/></Trigger>
   </ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType=""ComboBox"">
  <Setter Property=""Foreground"" Value=""{StaticResource OrganizerInk}""/>
  <Setter Property=""Padding"" Value=""8,3""/>
  <Setter Property=""VerticalContentAlignment"" Value=""Center""/>
  <Setter Property=""MaxDropDownHeight"" Value=""262""/>
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""ComboBox"">
   <Grid SnapsToDevicePixels=""True"">
    <Border x:Name=""Chrome"" Background=""{StaticResource OrganizerRaised}"" BorderBrush=""{StaticResource OrganizerStroke}"" BorderThickness=""1"" CornerRadius=""6""/>
    <ContentPresenter Content=""{TemplateBinding SelectionBoxItem}"" ContentTemplate=""{TemplateBinding SelectionBoxItemTemplate}""
                      ContentTemplateSelector=""{TemplateBinding ItemTemplateSelector}"" Margin=""9,0,28,0"" VerticalAlignment=""Center"" IsHitTestVisible=""False""/>
    <Path Data=""M 0 0 L 4 4 L 8 0"" Stroke=""{StaticResource OrganizerAccent}"" StrokeThickness=""1.3""
          HorizontalAlignment=""Right"" VerticalAlignment=""Center"" Margin=""0,0,10,0"" IsHitTestVisible=""False""/>
    <ToggleButton IsChecked=""{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}"" Focusable=""False"" ClickMode=""Press"">
     <ToggleButton.Template><ControlTemplate TargetType=""ToggleButton""><Border Background=""Transparent""/></ControlTemplate></ToggleButton.Template>
    </ToggleButton>
    <Popup x:Name=""PART_Popup"" IsOpen=""{TemplateBinding IsDropDownOpen}"" Placement=""Bottom"" VerticalOffset=""3""
           AllowsTransparency=""True"" Focusable=""False""
           PlacementTarget=""{Binding RelativeSource={RelativeSource TemplatedParent}}"">
     <Border Background=""{StaticResource OrganizerSurface}"" BorderBrush=""{StaticResource OrganizerStroke}"" BorderThickness=""1"" CornerRadius=""7"" Padding=""4""
             MinWidth=""{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}"" MaxHeight=""{TemplateBinding MaxDropDownHeight}"">
      <ScrollViewer VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
       <ItemsPresenter KeyboardNavigation.DirectionalNavigation=""Contained""/>
      </ScrollViewer>
     </Border>
    </Popup>
   </Grid>
   <ControlTemplate.Triggers>
    <Trigger Property=""IsMouseOver"" Value=""True""><Setter TargetName=""Chrome"" Property=""Background"" Value=""{StaticResource OrganizerHover}""/></Trigger>
    <Trigger Property=""IsKeyboardFocusWithin"" Value=""True""><Setter TargetName=""Chrome"" Property=""BorderBrush"" Value=""{StaticResource OrganizerAccent}""/></Trigger>
    <Trigger Property=""IsEnabled"" Value=""False""><Setter TargetName=""Chrome"" Property=""Opacity"" Value="".55""/><Setter Property=""Foreground"" Value=""#A7ADBA""/></Trigger>
   </ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType=""ComboBoxItem"">
  <Setter Property=""Foreground"" Value=""{StaticResource OrganizerInk}""/>
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""ComboBoxItem"">
   <Border x:Name=""Row"" Background=""Transparent"" Padding=""8,5"" CornerRadius=""5"">
    <ContentPresenter RecognizesAccessKey=""True""/>
   </Border>
   <ControlTemplate.Triggers>
    <Trigger Property=""IsSelected"" Value=""True""><Setter TargetName=""Row"" Property=""Background"" Value=""#364456""/></Trigger>
    <Trigger Property=""IsHighlighted"" Value=""True""><Setter TargetName=""Row"" Property=""Background"" Value=""#465A74""/></Trigger>
   </ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType=""CheckBox"">
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""CheckBox"">
   <Border x:Name=""Tile"" Width=""15"" Height=""15"" Margin=""3"" Background=""{StaticResource OrganizerRaised}"" BorderBrush=""{StaticResource OrganizerStroke}"" BorderThickness=""1"" CornerRadius=""4"">
    <Path x:Name=""Tick"" Data=""M 1 4 L 4 7 L 9 2"" Stroke=""{StaticResource OrganizerInk}"" StrokeThickness=""1.5"" StrokeStartLineCap=""Round"" StrokeEndLineCap=""Round"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" Visibility=""Hidden""/>
   </Border>
   <ControlTemplate.Triggers>
    <Trigger Property=""IsChecked"" Value=""True""><Setter TargetName=""Tick"" Property=""Visibility"" Value=""Visible""/><Setter TargetName=""Tile"" Property=""Background"" Value=""#435670""/></Trigger>
    <Trigger Property=""IsMouseOver"" Value=""True""><Setter TargetName=""Tile"" Property=""BorderBrush"" Value=""{StaticResource OrganizerAccent}""/></Trigger>
    <Trigger Property=""IsKeyboardFocused"" Value=""True""><Setter TargetName=""Tile"" Property=""BorderBrush"" Value=""{StaticResource OrganizerAccent}""/></Trigger>
    <Trigger Property=""IsEnabled"" Value=""False""><Setter TargetName=""Tile"" Property=""Opacity"" Value="".45""/></Trigger>
   </ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style x:Key=""OrganizerScrollPage"" TargetType=""RepeatButton"">
  <Setter Property=""Focusable"" Value=""False""/>
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""RepeatButton"">
   <Border Background=""Transparent""/>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType=""ScrollBar"">
  <Setter Property=""Focusable"" Value=""False""/>
  <Setter Property=""Stylus.IsPressAndHoldEnabled"" Value=""False""/>
  <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""ScrollBar"">
   <Grid x:Name=""ScrollArea"" Width=""11"" Background=""{StaticResource OrganizerSurface}"" SnapsToDevicePixels=""True"">
    <Track x:Name=""PART_Track"" IsDirectionReversed=""True"">
     <Track.DecreaseRepeatButton><RepeatButton x:Name=""Before"" Style=""{StaticResource OrganizerScrollPage}"" Command=""ScrollBar.PageUpCommand""/></Track.DecreaseRepeatButton>
     <Track.Thumb><Thumb x:Name=""ScrollThumb"" MinHeight=""16"">
      <Thumb.Template><ControlTemplate TargetType=""Thumb"">
       <Border Background=""Transparent"" Padding=""3,0"">
        <Border x:Name=""Grip"" Background=""#687487"" CornerRadius=""2.5""/>
       </Border>
       <ControlTemplate.Triggers>
        <Trigger Property=""IsMouseOver"" Value=""True""><Setter TargetName=""Grip"" Property=""Background"" Value=""{StaticResource OrganizerAccent}""/></Trigger>
        <Trigger Property=""IsDragging"" Value=""True""><Setter TargetName=""Grip"" Property=""Background"" Value=""{StaticResource OrganizerAccent}""/></Trigger>
       </ControlTemplate.Triggers>
      </ControlTemplate></Thumb.Template>
     </Thumb></Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton x:Name=""After"" Style=""{StaticResource OrganizerScrollPage}"" Command=""ScrollBar.PageDownCommand""/></Track.IncreaseRepeatButton>
    </Track>
   </Grid>
   <ControlTemplate.Triggers>
    <Trigger Property=""Orientation"" Value=""Horizontal"">
     <Setter TargetName=""ScrollArea"" Property=""Width"" Value=""Auto""/><Setter TargetName=""ScrollArea"" Property=""Height"" Value=""11""/>
     <Setter TargetName=""PART_Track"" Property=""IsDirectionReversed"" Value=""False""/>
     <Setter TargetName=""Before"" Property=""Command"" Value=""ScrollBar.PageLeftCommand""/><Setter TargetName=""After"" Property=""Command"" Value=""ScrollBar.PageRightCommand""/>
     <Setter TargetName=""ScrollThumb"" Property=""MinHeight"" Value=""0""/><Setter TargetName=""ScrollThumb"" Property=""MinWidth"" Value=""16""/>
     <Setter TargetName=""ScrollThumb"" Property=""Template""><Setter.Value><ControlTemplate TargetType=""Thumb"">
      <Border Background=""Transparent"" Padding=""0,3""><Border x:Name=""Grip"" Background=""#687487"" CornerRadius=""2.5""/></Border>
      <ControlTemplate.Triggers>
       <Trigger Property=""IsMouseOver"" Value=""True""><Setter TargetName=""Grip"" Property=""Background"" Value=""{StaticResource OrganizerAccent}""/></Trigger>
       <Trigger Property=""IsDragging"" Value=""True""><Setter TargetName=""Grip"" Property=""Background"" Value=""{StaticResource OrganizerAccent}""/></Trigger>
      </ControlTemplate.Triggers>
     </ControlTemplate></Setter.Value></Setter>
    </Trigger>
    <Trigger Property=""IsEnabled"" Value=""False""><Setter TargetName=""ScrollThumb"" Property=""Visibility"" Value=""Hidden""/></Trigger>
   </ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
</ResourceDictionary>"));
  window.SourceInitialized+=(s,e)=>{
   var hwnd=new WindowInteropHelper(window).Handle;
   int value=1;
   if(DwmSetWindowAttribute(hwnd,20,ref value,sizeof(int))!=0)DwmSetWindowAttribute(hwnd,19,ref value,sizeof(int));
   value=2;
   DwmSetWindowAttribute(hwnd,33,ref value,sizeof(int));
   value=0x665851; DwmSetWindowAttribute(hwnd,34,ref value,sizeof(int)); // #515866
   value=0x27201D; DwmSetWindowAttribute(hwnd,35,ref value,sizeof(int)); // #1D2027
   value=0xF7F1EE; DwmSetWindowAttribute(hwnd,36,ref value,sizeof(int)); // #EEF1F7
  };
 }
}
}