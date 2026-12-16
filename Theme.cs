using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

partial class Harekaze {
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int key,ref int value,int length);
 static void Frame(Form f){
  f.HandleCreated+=delegate{
   int dark=1,round=2,caption=ColorTranslator.ToWin32(bg);
   DwmSetWindowAttribute(f.Handle,20,ref dark,4);
   DwmSetWindowAttribute(f.Handle,33,ref round,4);
   DwmSetWindowAttribute(f.Handle,35,ref caption,4);
  };
 }
 class DialogFrame:Form{public DialogFrame(){Frame(this);}}
 static GraphicsPath Curve(Rectangle r,int radius){
  var p=new GraphicsPath();
  int d=Math.Min(Math.Min(r.Width,r.Height),radius*2);
  if(d<2){p.AddRectangle(r);return p;}
  p.AddArc(r.Left,r.Top,d,d,180,90);
  p.AddArc(r.Right-d,r.Top,d,d,270,90);
  p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
  p.AddArc(r.Left,r.Bottom-d,d,d,90,90);
  p.CloseFigure();return p;
 }
 static void Card(Graphics g,Brush fill,Rectangle bounds,int radius){
  if(bounds.Width<1||bounds.Height<1)return;
  using(var shape=Curve(bounds,radius))g.FillPath(fill,shape);
 }
 static void ClipEdges(Control c,int radius){
  EventHandler update=delegate{
   if(c.Width<2||c.Height<2)return;
   using(var path=Curve(c.ClientRectangle,Px(radius)))c.Region=new Region(path);
  };
  c.SizeChanged+=update;update(c,EventArgs.Empty);
 }
 class StatCard:Label{
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(bg);g.SmoothingMode=SmoothingMode.AntiAlias;
   if(glass)GlassFace(g,new Rectangle(1,1,Width-3,Height-3),mint,true,false);
   else using(var fill=new SolidBrush(panel))Card(g,fill,new Rectangle(0,0,Width-1,Height-1),Px(10));
   TextRenderer.DrawText(g,Text,Font,new Rectangle(Px(13),0,Width-Px(16),Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
  }
 }
 class SoftButton:Button {
  bool hover,pressed;
  public SoftButton(){
   SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
  }
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=pressed=false;Invalidate();}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=e.Button==MouseButtons.Left;Invalidate();}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(Parent==null?bg:Parent.BackColor);
   g.SmoothingMode=SmoothingMode.AntiAlias;
   bool tab=Text=="Hardware"||Text=="Storage"||Text=="Network"||Text=="Peripherals";
   bool accent=BackColor==mint;
   var face=tab?(accent?Color.FromArgb((panel.R*4+mint.R)/5,(panel.G*4+mint.G)/5,(panel.B*4+mint.B)/5):bg):BackColor;
   var ink=tab?(accent?mint:Color.FromArgb(182,201,221)):ForeColor;
   if(glass&&tab&&accent)ink=Tint(mint,Color.White,67);
   if(!Enabled){face=panel;ink=Color.SlateGray;}
   else if(pressed)face=ControlPaint.Dark(face,.12f);
   else if(hover)face=tab&&!accent?panel:ControlPaint.Light(face,.12f);
   using(var path=Curve(new Rectangle(1,1,Width-2,Height-2),Px(8)))
   using(var fill=new SolidBrush(face)){
    if(glass&&Enabled&&(!tab||accent||hover))GlassFace(g,new Rectangle(1,1,Width-3,Height-3),accent?mint:ForeColor==bg?BackColor:Tint(face,mint,33),true,(accent||ForeColor==bg)&&!tab);
    else g.FillPath(fill,path);
    if(Focused&&ShowFocusCues)using(var pen=new Pen(Color.White,Px(2)))g.DrawPath(pen,path);
   }
   if(Enabled&&!tab&&ink.GetBrightness()<.3f&&face.GetBrightness()>.45f){
    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    using(var textBrush=new SolidBrush(ink))
    using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
     g.DrawString(Text,Font,textBrush,ClientRectangle,format);
    return;
   }
   TextRenderer.DrawText(g,Text,Font,ClientRectangle,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis);
  }
 }
 class MenuPalette:ProfessionalColorTable{
  public override Color ToolStripDropDownBackground{get{return panel;}}
  public override Color MenuItemSelected{get{return Color.FromArgb(33,68,91);}}
  public override Color MenuItemBorder{get{return MenuItemSelected;}}
  public override Color MenuBorder{get{return Color.FromArgb(49,76,99);}}
  public override Color ImageMarginGradientBegin{get{return panel;}}
  public override Color ImageMarginGradientMiddle{get{return panel;}}
  public override Color ImageMarginGradientEnd{get{return panel;}}
 }
 static void ThemeMenu(ContextMenuStrip menu){
  menu.Renderer=new PopupRenderer();menu.Font=new Font("Segoe UI",10);menu.ShowImageMargin=false;menu.ShowCheckMargin=true;
  menu.Padding=new Padding(Px(5),Px(6),Px(5),Px(6));ClipEdges(menu,10);
  menu.Opening+=delegate{menu.BackColor=panel;};
  menu.ForeColor=Color.White;menu.BackColor=panel;
  menu.ItemAdded+=(s,e)=>{e.Item.ForeColor=Color.White;e.Item.Padding=new Padding(Px(5),Px(7),Px(9),Px(7));};
 }
}
