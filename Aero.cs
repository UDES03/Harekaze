using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

partial class Harekaze {
 static bool glass;
 Bitmap glassLayer;
 Color glassTone,glassBase;
 static LinearGradientBrush Vertical(Rectangle r,float[] stops,params Color[] shades){
  var brush=new LinearGradientBrush(r,shades[0],shades[shades.Length-1],90f);
  brush.InterpolationColors=new ColorBlend(shades.Length){Colors=shades,Positions=stops};
  return brush;
 }
 static void GlassFace(Graphics g,Rectangle r,Color tone,bool small,bool bright,bool reflection=true){
  int radius=small?Px(7):10;
  Color baseTone=bright?Tint(tone,Color.White,8):Tint(bg,tone,18);
  using(var outline=Curve(r,radius)){
   using(var fill=Vertical(r,new[]{0f,.47f,.49f,.87f,1f},
    Tint(baseTone,Color.White,bright?64:18),Tint(baseTone,Color.White,bright?21:6),
    Tint(baseTone,Color.Black,bright?2:28),Tint(baseTone,tone,bright?12:5),Tint(baseTone,Color.White,bright?44:10)))
    g.FillPath(fill,outline);
   using(var rim=Vertical(r,new[]{0f,.54f,1f},Color.FromArgb(212,Color.White),Color.FromArgb(117,tone),Color.FromArgb(178,tone)))
   using(var p=new Pen(rim,1))g.DrawPath(p,outline);
   if(!small){
    using(var inner=Curve(Rectangle.Inflate(r,-1,-1),radius-1))
    using(var edge=new Pen(Color.FromArgb(128,3,5,16)))g.DrawPath(edge,inner);
    if(!reflection)return;
    var saved=g.Save();g.SetClip(outline);
    using(var flare=new SolidBrush(Color.FromArgb(12,Color.White)))
     g.FillPolygon(flare,new[]{new Point(r.Right-80,r.Top),new Point(r.Right-23,r.Top),new Point(r.Right-98,r.Bottom),new Point(r.Right-119,r.Bottom)});
    g.Restore(saved);
   }
  }
 }
 static void Shine(Graphics g,Rectangle r,Color color){
  if(r.Width<1)return;
  using(var b=Vertical(r,new[]{0f,.38f,.46f,1f},Color.White,Tint(color,Color.White,22),Tint(color,Color.Black,21),color))Card(g,b,r,4);
 }
 void FreeGlass(){
  if(glassLayer!=null){glassLayer.Dispose();glassLayer=null;}
 }
 void PaintGlass(Graphics target,int w,int h,int cell){
  if(glassLayer==null||glassLayer.Size!=monitor.Size||glassTone!=mint||glassBase!=bg){
   FreeGlass();glassTone=mint;glassBase=bg;
   glassLayer=new Bitmap(monitor.Width,monitor.Height,PixelFormat.Format32bppPArgb);
   using(var g=Graphics.FromImage(glassLayer)){
    g.Clear(bg);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
    for(int j=0;j<4;j++){
     int x=j*(cell+12);
     Color tone=j<2?mint:Tint(mint,Color.FromArgb(255,182,131),28);
     GlassFace(g,new Rectangle(x+1,44,cell-2,134),tone,false,false);
     GlassFace(g,new Rectangle(x+1,h-74,cell-2,72),tone,false,false,false);
     var trough=new Rectangle(x+15,158,cell-30,10);
     using(var t=new LinearGradientBrush(trough,Color.FromArgb(6,7,15),Color.FromArgb(43,44,62),90f))Card(g,t,trough,5);
     using(var path=Curve(trough,5))using(var p=new Pen(Color.FromArgb(100,Color.White)))g.DrawPath(p,path);
    }
    var r=new Rectangle(1,190,w-2,h-274);
    using(var path=Curve(r,11)){
     using(var b=Vertical(r,new[]{0f,.15f,.67f,1f},Tint(bg,mint,27),Tint(bg,mint,8),Tint(bg,mint,3),Tint(bg,mint,15)))g.FillPath(b,path);
     var saved=g.Save();g.SetClip(path);
     using(var beam=new LinearGradientBrush(r,Color.FromArgb(24,Color.White),Color.FromArgb(0,Color.White),45f)){
      g.FillPolygon(beam,new[]{new Point(0,190),new Point(w/2,190),new Point(w/3,r.Bottom),new Point(0,r.Bottom)});
     }
     using(var gloss=new LinearGradientBrush(new Rectangle(0,190,w,40),Color.FromArgb(37,Color.White),Color.FromArgb(0,Color.White),90f))g.FillRectangle(gloss,0,190,w,39);
     for(int k=0;k<9;k++){
      using(var p=new Pen(Color.FromArgb(30-k*3,mint),k==0?1.3f:1f)){
       g.DrawBezier(p,0,r.Bottom-22-k*4,w*.32f,r.Bottom+22,w*.69f,r.Bottom-102+k*8,w,r.Bottom-38+k*4);
      }
     }
     using(var fine=new Pen(Color.FromArgb(19,mint))){
      for(int j=0;j<=16;j++){int x=58+(w-74)*j/16;g.DrawLine(fine,x,244,x,h-123);}
     }
     g.Restore(saved);
     using(var rim=new Pen(Color.FromArgb(146,Tint(mint,Color.White,37))))g.DrawPath(rim,path);
    }
    using(var p=new Pen(Color.FromArgb(112,mint)))g.DrawLine(p,0,33,w,33);
   }
  }
  var state=target.Save();target.ResetTransform();target.DrawImageUnscaled(glassLayer,0,0);target.Restore(state);
 }
 void TestAero(){LightShot("hardware");
  var previous=prefs;
  var appearance=new Preferences{Aero=true,Accent=1};
  WritePrefs(appearance);SetPreferences(ReadPrefs());
  if(!glass||mint!=glassAccents[1])throw new Exception("Aero preference");
  CheckHeader();

  for(int i=0;i<4;i++){
   SetPreferences(new Preferences{Aero=true,Accent=i});
   if(i==0)using(var modal=new OptionsWindow(this))modal.CheckNavigation();
   if(mint!=glassAccents[i]||bg!=glassBases[i]||panel!=glassPanels[i])throw new Exception("Glass palette");
   using(var dialog=new OptionsWindow(this)){
    dialog.Show(this);using(var shot=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(shot,new Rectangle(0,0,shot.Width,shot.Height));shot.Save("test-data/glass-settings-"+i+".png");}
  }
  }
  SetPreferences(appearance);

  using(var bmp=new Bitmap(Width,Height)){
   DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));var cache=glassLayer;
   DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));
   if(cache==null||cache!=glassLayer)throw new Exception("Glass cache");
   bmp.Save("test-data/aero.png");
   using(var report=new System.IO.StreamWriter("test-data/theme-timing.txt")){
    foreach(var mode in new[]{appearance,previous}){
     SetPreferences(mode);
     var bounds=new Rectangle(Point.Empty,bmp.Size);
     DrawToBitmap(bmp,bounds);
     var watch=System.Diagnostics.Stopwatch.StartNew();
     for(int i=0;i<40;i++)DrawToBitmap(bmp,bounds);
     watch.Stop();
     using(var process=System.Diagnostics.Process.GetCurrentProcess())
      report.WriteLine("{0} {1:F2} ms/redraw, {2:F1} MiB test working set",glass?"Aero":"Classic",watch.Elapsed.TotalMilliseconds/40,process.WorkingSet64/1048576d);
    }
   }
  }
  SetPreferences(previous);WritePrefs(previous);
  if(glass||glassLayer!=null)throw new Exception("Classic restore");
 }
}
