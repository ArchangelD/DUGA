using System.Windows;
using System.Windows.Media;

namespace FrostLineLens {
sealed partial class LensWindow {
 // These materials use the same isolated surface/cache as the launcher and settings orb.
 // No desktop capture, wallpaper substitution or redraw timer is needed.
 static Brush Field(double x,double y,double rx,double ry,params object[] stops){
  var g=new RadialGradientBrush{Center=new Point(x,y),GradientOrigin=new Point(x,y),RadiusX=rx,RadiusY=ry};
  for(int i=0;i<stops.Length;i+=2)g.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString((string)stops[i]),(double)stops[i+1]));
  g.Freeze();return g;
 }
 static void DrawOrbFinish(DrawingContext dc,double w,double h,GlossySurface material,bool noMeniscus=false){
  if(material.Style==OrbStyle.Glossy){DrawGlossyGlass(dc,w,h,material.Tint);return;}
  dc.PushTransform(new ScaleTransform(w/1000,h/1000));
  var c=new Point(500,500);var from=new Point(.08,.08);var to=new Point(.92,.92);
  var tint=material.Tint;
  if(material.Style==OrbStyle.BlackOpal||material.Style==OrbStyle.SoftLight){
   dc.DrawEllipse(OrbGradient(new Point(.15,0),new Point(.79,1),"#889099",0.0,"#2A333C",.16,"#101217",.49,"#352E3A",.80,"#524C57",1.0),null,c,498,498);
   dc.DrawEllipse(OrbGradient(from,to,"#131821",0.0,"#06080C",.29,"#06070A",.63,"#18101D",1.0),null,c,493,493);
   dc.DrawEllipse(OrbGradient(from,to,Tint("#090D13",tint,.04),0.0,"#040607",.36,"#030405",.58,Tint("#090910",tint,.03),1.0),null,c,477,477);
   dc.PushClip(new EllipseGeometry(c,477,477));
   // Broad soft studio light centred on the top polar cap, not a diagonal wash.
   dc.DrawEllipse(Field(.5,-.035,.40,.32,"#CE878593",0.0,"#B3686777",.27,"#693E3E4B",.53,"#24232330",.78,"#000C0F14",1.0),null,c,477,477);
   dc.DrawEllipse(GlassReflection(.105,.26,.055,.23,"#AB007C92",0.0,"#7E006779",.36,"#31004353",.70,"#00002630",1.0),null,c,477,477);
   // The lower polish carries two nested crescents. Their cyan/violet hues trail
   // along the tangent instead of spilling across the dark central face.
   if(!noMeniscus&&material.Style!=OrbStyle.SoftLight){
   var arcHue=OrbGradient(new Point(0,.5),new Point(1,.5),"#034457",0.0,"#07566C",.19,"#132F42",.46,"#30354C",.62,"#624270",.87,"#371D42",1.0);
   dc.PushOpacityMask(OrbGradient(new Point(.5,.2),new Point(.5,.93),"#00000000",0.0,"#3B000000",.41,"#C8000000",.78,"#FF000000",1.0));
   dc.PushOpacityMask(Field(.49,.46,.52,.59,"#00000000",0.0,"#00000000",.65,"#17000000",.75,"#68000000",.84,"#BB000000",.90,"#58000000",.94,"#09000000",1.0));
   dc.DrawEllipse(arcHue,null,c,477,477);dc.Pop();dc.Pop();
   dc.PushOpacityMask(OrbGradient(new Point(.5,.2),new Point(.5,1.0),"#00000000",0.0,"#20000000",.23,"#A8000000",.64,"#D0000000",1.0));
   dc.PushOpacityMask(Field(.50,.28,.52,.55,"#00000000",0.0,"#00000000",.73,"#08000000",.82,"#30000000",.94,"#86000000",.981,"#00000000",1.0));
   dc.DrawEllipse(arcHue,null,c,477,477);dc.Pop();dc.Pop();
   }
   dc.Pop();
   dc.DrawEllipse(null,new Pen(OrbGradient(new Point(.25,0),new Point(.71,1),"#A9CCCACA",0.0,"#484D5760",.19,"#14101820",.51,"#43372D44",.82,"#86867792",1.0),1.8),c,495,495);
   if(material.Style==OrbStyle.SoftLight&&!noMeniscus){
    dc.PushClip(new EllipseGeometry(c,477,477));
    PaintPattern(dc,new Rect(0,0,1000,1000),Brushes.White,LightPattern.Spots,Color.FromRgb(57,65,68),Color.FromRgb(58,62,70),new Vector());
    dc.Pop();
   }
  }else if(material.Style==OrbStyle.SmokedGlass){
   // The center is truly translucent. The meniscus is lighting, not a counterfeit backdrop.
   dc.DrawEllipse(Shade(.5,.5,.5,"#20131B20",0.0,"#24131B20",.75,"#38152228",.91,"#34374650",.975,"#47222932",1.0),null,c,496,496);
   if(tint.HasValue){var q=tint.Value;dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(22,q.R,q.G,q.B)),null,c,490,490);}
   dc.DrawEllipse(GlassReflection(.31,.09,.09,.33,"#6669797C",0.0,"#2A727F82",.35,"#0052636A",1.0),null,c,491,491);
   dc.DrawEllipse(null,new Pen(OrbGradient(from,to,"#DAE6EEEE",0.0,"#86849399",.19,"#4255676B",.32,"#18465760",.53,"#3D5A6167",.76,"#D88DCED5",1.0),3.7),c,495,495);
   dc.DrawEllipse(null,new Pen(OrbGradient(from,to,"#9DBDC8CA",0.0,"#3B56656D",.20,"#07152228",.49,"#23647278",.77,"#B984C6CE",1.0),2.6),c,487,487);
   dc.DrawGeometry(OrbGradient(new Point(.18,.8),new Point(.82,.05),"#007A949A",0.0,"#626F858C",.24,"#DBCEE3E5",.55,"#45768A90",.80,"#00597582",1.0),null,
    Geometry.Parse("M 82,282 C 128,174 241,71 375,36 C 278,73 166,130 93,265 Q 81,288 82,282 Z"));
   dc.DrawGeometry(OrbGradient(new Point(.1,.94),new Point(.9,.06),"#006A868B",0.0,"#947DBFC4",.41,"#A4B5DBDA",.60,"#00577579",1.0),null,
    Geometry.Parse("M 657,957 Q 865,885 950,681 Q 886,887 657,957 Z"));
  }else{
   // In a Windows layered window zero-alpha pixels can route the mouse through to the desktop.
   // Alpha 2/255 is visually clear and remains nonzero after the minimum 70% window opacity.
   dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(2,0,0,0)),null,c,497,497);
   var rim=OrbGradient(from,to,Tint("#CFD9DA",tint,.12),0.0,"#82CBDB",.10,"#495356",.24,"#514F54",.51,"#655D67",.70,Tint("#CC9CD2",tint,.12),.91,"#B9A5C3",1.0);
   dc.DrawEllipse(null,new Pen(OrbGradient(from,to,"#70406165",0.0,"#27141B23",.31,"#321B1823",.65,"#77534861",1.0),7.4),c,492,492);
   dc.DrawEllipse(null,new Pen(rim,4.6),c,493,493);
   dc.DrawEllipse(null,new Pen(OrbGradient(from,to,"#9FD0F2EF",0.0,"#00526F75",.29,"#004E4855",.70,"#BDBBA3C1",1.0),1.6),c,489,489);
  }
  dc.Pop();
 }
}}