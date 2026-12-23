using System;
using System.Windows;

namespace FrostLineLens {
sealed partial class LensWindow {
 static string[] PositionNames {get{return new[]{ L10n.T("В угол","To corner"),L10n.T("По центру","Center") };}}
 const string CenterGlyph="M12 3 L12 8 M12 16 L12 21 M3 12 L8 12 M16 12 L21 12 M12 9 A3 3 0 1 1 11.99 9";
 static Point DisplayCenter(System.Drawing.Rectangle b){return new Point(b.Left+b.Width/2.0,b.Top+b.Height/2.0);}
 void MoveWidget(bool center){
  GoToSettingsPage(SettingPage.Root);
  if(testMode)return;
  var current=canvas.PointToScreen(LayoutCenter);
  var screen=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)current.X,(int)current.Y));
  var transform=PresentationSource.FromVisual(canvas).CompositionTarget.TransformFromDevice;
  var work=screen.WorkingArea;
  var target=center?DisplayCenter(screen.Bounds):new Point(
   Math.Max(work.Left+work.Width/2.0,work.Right-(W/2+MarginSpace+36)/transform.M11),
   Math.Max(work.Top+work.Height/2.0,work.Bottom-(H/2+MarginSpace+30)/transform.M22));
  var shift=transform.Transform(target-current);
  Left+=shift.X;Top+=shift.Y;
  RefitOpenedSettings(true);QueueMask();CaptureWidgetPlacement();SaveSettings();
 }
}
}
