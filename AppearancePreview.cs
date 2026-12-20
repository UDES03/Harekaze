using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

partial class Harekaze {
 partial class OptionsWindow {
  static readonly Color PreviewBacking=Color.FromArgb(69,83,106);
  void PreviewLayer(Graphics target,OverlayStyle style,Size size,int width,int y,int radius,float opacity,Action<Graphics> paint){
   using(var image=new Bitmap(size.Width,size.Height,System.Drawing.Imaging.PixelFormat.Format24bppRgb))
   using(var attr=new System.Drawing.Imaging.ImageAttributes()){
    using(var layer=Graphics.FromImage(image))paint(layer);
    float ratio=width/(float)size.Width;
    var dest=new Rectangle(Px(12),y,width,Math.Max(1,(int)Math.Round(size.Height*ratio)));
    attr.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix{Matrix33=opacity});
    attr.SetWrapMode(WrapMode.TileFlipXY);
    using(var shape=Curve(dest,Math.Max(1,(int)Math.Round(Px(radius)*ratio))))
    using(var texture=new TextureBrush(image,new Rectangle(Point.Empty,size),attr)){
     texture.TranslateTransform(dest.X,dest.Y);
     texture.ScaleTransform(ratio,dest.Height/(float)size.Height);
     target.FillPath(texture,shape);
    }
    // Draw one glass rim after scaling, inset half a pixel on every side.
    if(style.Glass){
     var saved=target.Save();
     target.TranslateTransform(.5f,.5f);
     var bounds=new Rectangle(dest.Left,dest.Top,dest.Width-1,dest.Height-1);
     using(var edge=Curve(bounds,Math.Max(1,(int)Math.Round(Px(radius)*ratio))))
     using(var glow=Vertical(bounds,new[]{0f,.6f,1f},Color.FromArgb((int)(160*opacity),Color.White),Color.FromArgb((int)(65*opacity),style.Accent),Color.FromArgb((int)(126*opacity),style.Accent)))
     using(var rim=new Pen(glow,1))target.DrawPath(rim,edge);
     target.Restore(saved);
    }
   }
  }
  void DrawPreview(object sender,PaintEventArgs e){
   var settings=Value();var style=new OverlayStyle(settings,true);
   int mask=settings.Compact?settings.CompactFields:settings.StandardFields;var size=Hud.Measure(mask,settings.Compact);
   bool demo=app.pins.Count==0;
   var labels=demo?new[]{UiStrings.Get("Mouse"),UiStrings.Get("Keyboard"),UiStrings.Get("Headset")}:app.pins.Select(app.PinName).ToArray();
   var levels=demo?new[]{68,100,42}:app.pins.Select(k=>app.devices.ContainsKey(k)?app.devices[k].Level:-1).ToArray();
   var widths=Strip.MeasureLabels(labels);
   int pad=Px(12),available=preview.Width-2*pad;
   if(available<=0)return;
   int naturalStrip=widths.Sum(),content=Math.Min(available,Math.Max(size.Width,naturalStrip));
   // Pad shorter previews without changing the live windows or stretching text.
   size.Width=Math.Max(size.Width,content);
   int extra=Math.Max(0,content-naturalStrip);
   for(int i=0;i<widths.Length;i++)widths[i]+=(i+1)*extra/widths.Length-i*extra/widths.Length;
   var stripSize=new Size(widths.Sum(),Px(26));
   int labelY=pad+(int)Math.Round(size.Height*(double)content/size.Width)+Px(5),stripY=labelY+Px(23);
   int width=content+2*pad;
   var area=new Rectangle(0,0,width,stripY+(int)Math.Round(stripSize.Height*(double)content/stripSize.Width)+pad);
   var g=e.Graphics;
   var state=g.Save();
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   g.PixelOffsetMode=PixelOffsetMode.Half;
   // Keep the canvas edges flat. Only the four corners need antialiasing.
   using(var backing=new SolidBrush(PreviewBacking)){
    int radius=Px(12);
    g.FillRectangle(backing,radius,0,area.Width-2*radius,area.Height);
    g.FillRectangle(backing,0,radius,area.Width,area.Height-2*radius);
    foreach(int left in new[]{0,area.Width-2*radius})
     foreach(int top in new[]{0,area.Height-2*radius})
      g.FillEllipse(backing,left,top,2*radius,2*radius);
   }
   PreviewLayer(g,style,size,content,pad,9,settings.Opacity/100f,layer=>Hud.PaintReadings(layer,size,style,app.points.LastOrDefault(),app.running,settings.Compact,mask));
   DrawCaption(g,UiStrings.Get(demo?"Battery strip (sample)":"Battery strip"),new Rectangle(pad,labelY,width-pad*2,Px(22)),Color.White,ContentAlignment.MiddleLeft);
   PreviewLayer(g,style,stripSize,content,stripY,7,.97f,layer=>Strip.PaintLevels(layer,stripSize,style,labels,levels,widths,app.threshold));
   g.Restore(state);
  }
 }
}
