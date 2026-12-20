using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Harekaze {
 static void Pane(Graphics g,Rectangle rect,Color tone,bool chart=false,int radius=0){
  PaintPane(g,rect,tone,chart,radius,bg,mint);
 }
 static void PaintPane(Graphics g,Rectangle rect,Color tone,bool chart,int radius,Color bg,Color mint,bool fillOnly=false){
  if(rect.Width<6||rect.Height<6)return;
  var state=g.Save();
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var shape=Curve(rect,fillOnly?0:radius>0?radius:Px(8))){
   var baseColor=Tint(bg,tone,chart?43:70);
   using(var fill=Vertical(rect,new[]{0f,.22f,.75f,1f},Tint(baseColor,Color.White,chart?9:15),baseColor,Tint(baseColor,bg,45),Tint(baseColor,mint,12)))
    g.FillPath(fill,shape);
   g.SetClip(shape,CombineMode.Intersect);
   float x=rect.Left,y=rect.Top,w=rect.Width,h=rect.Height;
   using(var highlight=new GraphicsPath()){
    highlight.AddLine(x,y,x+w,y);highlight.AddLine(x+w,y,x+w,y+h*.31f);
    highlight.AddBezier(x+w,y+h*.31f,x+w*.7f,y+h*.46f,x+w*.22f,y+h*.31f,x,y+h*.57f);
    highlight.CloseFigure();
    using(var wash=new LinearGradientBrush(rect,Color.FromArgb(chart?18:31,Color.White),Color.FromArgb(0,Color.White),90f))g.FillPath(wash,highlight);
   }
   using(var light=new SolidBrush(Color.FromArgb(chart?8:15,Color.White)))
    g.FillPolygon(light,new[]{new PointF(x+.77f*w,y),new PointF(x+.92f*w,y),new PointF(x+.76f*w,y+h),new PointF(x+.68f*w,y+h)});
   g.Restore(state);
   if(fillOnly)return;
   using(var glow=Vertical(rect,new[]{0f,.6f,1f},Color.FromArgb(160,Color.White),Color.FromArgb(65,mint),Color.FromArgb(126,mint)))
   using(var border=new Pen(glow,1))g.DrawPath(border,shape);
  }
 }
 void PaintGlassTable(object sender,DataGridViewCellPaintingEventArgs e){
  if(e.ColumnIndex<0)return;
  var view=(DataGridView)sender;
  var r=e.CellBounds;
  if(r.Width<1||r.Height<1)return;
  bool selected=(e.State&DataGridViewElementStates.Selected)!=0;
  bool batteryCell=view==deviceList&&e.ColumnIndex==2&&e.RowIndex>=0;
  if(FlatStyleActive){
   var canvas=e.Graphics;
   bool heading=e.RowIndex<0;
   var surface=heading?Tint(panel,textInk,6):selected?e.CellStyle.SelectionBackColor:PlotSurface;
   using(var fill=new SolidBrush(surface))canvas.FillRectangle(fill,r);
   using(var rule=new Pen(Tint(surface,textInk,heading?14:7)))canvas.DrawLine(rule,r.Left,r.Bottom-1,r.Right-1,r.Bottom-1);
   if(heading){
    var box=Rectangle.Inflate(r,-Px(7),0);
    TextRenderer.DrawText(canvas,Convert.ToString(e.FormattedValue),interfaceFont,box,muted,
     TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
    e.Handled=true;return;
   }
   if(selected&&e.ColumnIndex==0)using(var mark=new SolidBrush(mint))canvas.FillRectangle(mark,r.Left,r.Top+1,Px(3),r.Height-2);
  }else if(e.RowIndex<0||selected){
   Color tone=Tint(panel,mint,selected?26:6);
   if(daylight&&e.RowIndex<0&&view is SakuraGrid){
    e.Graphics.FillRectangle(Brushes.White,r);
    SakuraSurface(view,e.Graphics,r);
    using(var tint=new LinearGradientBrush(r,Color.FromArgb(165,Color.White),Color.FromArgb(165,214,239,255),90f))e.Graphics.FillRectangle(tint,r);
   }else if(daylight&&selected&&view is SakuraGrid){
    e.Graphics.FillRectangle(Brushes.White,r);
    SakuraSurface(view,e.Graphics,r);
    using(var wash=new SolidBrush(Color.FromArgb(136,Tint(panel,mint,33))))e.Graphics.FillRectangle(wash,r);
   }else if(daylight){
    using(var fill=new LinearGradientBrush(r,selected?Tint(panel,mint,12):Color.White,selected?Tint(panel,mint,22):Color.FromArgb(214,239,255),90f))e.Graphics.FillRectangle(fill,r);
   }else using(var fill=Vertical(r,new[]{0f,.48f,.51f,1f},Tint(tone,Color.White,14),Tint(tone,Color.White,4),tone,Tint(tone,bg,22)))e.Graphics.FillRectangle(fill,r);
   using(var line=new Pen(Color.FromArgb(selected?160:98,mint)))e.Graphics.DrawLine(line,r.Left,r.Bottom-1,r.Right-1,r.Bottom-1);
   if(selected&&e.ColumnIndex==0)using(var mark=new SolidBrush(mint))e.Graphics.FillRectangle(mark,r.Left,r.Top,Px(3),r.Height);
   if(e.RowIndex<0){
    var textArea=Rectangle.Inflate(r,-Px(5),0);
    TextRenderer.DrawText(e.Graphics,Convert.ToString(e.FormattedValue),e.CellStyle.Font,textArea,daylight?mint:Color.White,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
    e.Handled=true;return;
   }
  }else{
   e.PaintBackground(e.ClipBounds,false);
   if(daylight&&view is SakuraGrid){
    var area=Rectangle.Intersect(e.ClipBounds,Rectangle.Inflate(r,0,-1));
    if(!area.IsEmpty)SakuraSurface(view,e.Graphics,area,125);
   }
  }
  if(batteryCell){
   var key=view.Rows[e.RowIndex].Tag as string;
   Peripheral d;
   if(key!=null&&devices.TryGetValue(key,out d)&&d.Level>=0&&r.Width>Px(100)){
    var state=e.Graphics.Save();e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
    var bar=new Rectangle(r.X+Px(50),r.Y+r.Height/2-Px(5),r.Width-Px(62),Px(10));
    using(var track=new SolidBrush(FlatStyleActive?Tint(panel,textInk,16):bg))Card(e.Graphics,track,bar,Px(5));
    var part=Rectangle.Inflate(bar,-1,-1);
    part.Width=(int)Math.Round(part.Width*Math.Min(100,d.Level)/100d);
    if(part.Width>0){
     var color=threshold>0&&d.Level<=threshold?amber:mint;
     if(glass)Shine(e.Graphics,part,color);
     else using(var fill=new SolidBrush(color))Card(e.Graphics,fill,part,Px(4));
    }
    e.Graphics.Restore(state);
   }
  }
  e.PaintContent(e.ClipBounds);e.Handled=true;
 }
 void GlassShot(string file){LightShot(file.Replace("-glass",""));
  var previous=prefs;
  try{
   foreach(bool black in new[]{false,true}){
    SetPreferences(new Preferences{Black=black});
    using(var shot=new Bitmap(Width,Height)){
     DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));
     shot.Save("test-data/"+file.Replace("-glass",black?"-oled":"-modern")+".png");
    }
   }
   SetPreferences(new Preferences{Accent=1,Aero=true});
   CheckHeader();
   using(var bmp=new Bitmap(Width,Height)){
    DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));
    var origin=new Point(overlayCaption.Left,positionButton.Top);
    for(int x=Px(10);x<overlayPaneImage.Width-Px(10);x++)
     if(bmp.GetPixel(origin.X+x,origin.Y+1)!=overlayPaneImage.GetPixel(x,1))
      throw new Exception("Aero overlay rim mismatch "+x);
    bmp.Save("test-data/"+file+".png");
   }
  }finally{SetPreferences(previous);}
 }
}
