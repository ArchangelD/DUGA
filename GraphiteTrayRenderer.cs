using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FrostLineLens {
// Native tray menu keeps its keyboard, shortcut and submenu behavior.
sealed class GraphiteTrayRenderer : ToolStripProfessionalRenderer {
 static readonly Color Surface=Color.FromArgb(33,34,37), Stroke=Color.FromArgb(86,89,97),
  Ink=Color.FromArgb(240,240,244), Muted=Color.FromArgb(145,149,159), Hover=Color.FromArgb(54,56,61);
 public static void Apply(ToolStripDropDownMenu menu){
  if(SystemInformation.HighContrast)return;
  ApplyMenu(menu,new GraphiteTrayRenderer());
 }
 static void ApplyMenu(ToolStripDropDownMenu menu,GraphiteTrayRenderer renderer){
  bool first=!(menu.Renderer is GraphiteTrayRenderer);
  menu.Renderer=renderer;
  menu.BackColor=Surface;menu.ForeColor=Ink;
  menu.Padding=new Padding(5,5,5,5);
  if(first){menu.SizeChanged+=(s,e)=>Shape(menu);menu.Opening+=(s,e)=>Shape(menu);}
  Shape(menu);
  foreach(ToolStripItem item in menu.Items){
   item.ForeColor=Ink;
   var entry=item as ToolStripMenuItem;
   if(entry!=null&&entry.HasDropDownItems)ApplyMenu((ToolStripDropDownMenu)entry.DropDown,renderer);
  }
 }
 static int Radius(ToolStrip menu){return Math.Max(6,(int)Math.Round(menu.Font.Height*0.55));}
 static GraphicsPath Rounded(RectangleF r,float radius){
  var p=new GraphicsPath();
  float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));
  if(d<=0){p.AddRectangle(r);return p;}
  p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
  p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 static void Shape(ToolStrip menu){
  if(menu.Width<12||menu.Height<12)return;
  using(var path=Rounded(new RectangleF(0,0,menu.Width,menu.Height),Radius(menu)))menu.Region=new Region(path);
 }
 protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
  using(var b=new SolidBrush(Surface))e.Graphics.FillRectangle(b,e.AffectedBounds);
 }
 protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
 protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
  var strip=e.ToolStrip;
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=Rounded(new RectangleF(.5f,.5f,strip.Width-1,strip.Height-1),Radius(strip)))
  using(var pen=new Pen(Stroke))e.Graphics.DrawPath(pen,p);
 }
 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
  if(!e.Item.Enabled||(!e.Item.Selected&&!e.Item.Pressed))return;
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=Rounded(new RectangleF(2,1,e.Item.Width-4,e.Item.Height-2),5))
  using(var b=new SolidBrush(Hover))e.Graphics.FillPath(b,p);
 }
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
  e.TextColor=e.Item.Enabled?Ink:Muted;base.OnRenderItemText(e);
 }
 protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){
  e.ArrowColor=e.Item.Enabled?Ink:Muted;base.OnRenderArrow(e);
 }
 protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
  using(var pen=new Pen(Stroke))e.Graphics.DrawLine(pen,10,e.Item.Height/2,e.Item.Width-10,e.Item.Height/2);
 }
 protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){
  var r=e.ImageRectangle;float x=r.Left+r.Width/2f,y=r.Top+r.Height/2f;
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  using(var pen=new Pen(e.Item.Enabled?Ink:Muted,1.8f)){
   pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
   e.Graphics.DrawLines(pen,new[]{new PointF(x-5,y),new PointF(x-1,y+4),new PointF(x+5,y-4)});
  }
 }
}
}
