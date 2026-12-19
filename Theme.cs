using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

partial class Harekaze {
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int key,ref int value,int length);
 static void Frame(Form f){
  f.HandleCreated+=delegate{
   int dark=daylight?0:1,round=2,caption=ColorTranslator.ToWin32(bg);
   DwmSetWindowAttribute(f.Handle,20,ref dark,4);
   DwmSetWindowAttribute(f.Handle,33,ref round,4);
   DwmSetWindowAttribute(f.Handle,35,ref caption,4);
  };
 }
 class DialogFrame:Form{
  public DialogFrame(){Frame(this);Shown+=delegate{const string prefix="Harekaze   /   ";Text=Text.StartsWith(prefix)?prefix+UiStrings.Get(Text.Substring(prefix.Length)):UiStrings.Get(Text);};DoubleBuffered=true;ResizeRedraw=true;}
  protected override void OnControlAdded(ControlEventArgs e){
   if(e.Control is DataGridView)((DataGridView)e.Control).DefaultCellStyle.SelectionForeColor=textInk;
   base.OnControlAdded(e);
   var box=e.Control as ComboBox;
   if(box!=null&&box.DropDownStyle==ComboBoxStyle.DropDownList){
    box.BackColor=panel;box.ForeColor=textInk;box.FlatStyle=FlatStyle.Flat;
    box.DrawMode=DrawMode.OwnerDrawFixed;
    box.ItemHeight=Math.Max(box.Font.Height+Px(4),Px(22));
    box.DrawItem+=delegate(object sender,DrawItemEventArgs item){
     bool focus=(item.State&DrawItemState.Selected)!=0;
     if(!focus&&glass)Pane(item.Graphics,item.Bounds,panel);
     else if(!focus&&daylight)DayCard(item.Graphics,item.Bounds,false,false);
     else using(var fill=new SolidBrush(focus?Tint(panel,mint,25):panel))item.Graphics.FillRectangle(fill,item.Bounds);
     if(item.Index>=0&&item.Index<box.Items.Count)
      TextRenderer.DrawText(item.Graphics,box.GetItemText(box.Items[item.Index]),box.Font,item.Bounds,textInk,
       TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
     item.DrawFocusRectangle();
    };
   }
   if((e.Control is UiLabel||e.Control is CheckBox)&&e.Control.BackColor==BackColor)
    e.Control.BackColor=Color.Transparent;
  }
  protected override void OnPaintBackground(PaintEventArgs e){
   base.OnPaintBackground(e);
   if(FlatStyleActive){
    if(this is OptionsWindow){
     using(var rule=new Pen(Tint(bg,textInk,16))){
      e.Graphics.DrawLine(rule,Px(216),Px(25),Px(216),Px(458));
      e.Graphics.DrawLine(rule,Px(22),Px(467),ClientSize.Width-Px(22),Px(467));
     }
    }
    return;
   }
   int w=ClientSize.Width;
   if(this is OptionsWindow){
    var body=new Rectangle(Px(216),Px(20),Px(568),Px(439));
    if(daylight)DayCard(e.Graphics,body);else Pane(e.Graphics,body,panel,true);
   }else if(daylight){
    DayCard(e.Graphics,new Rectangle(1,1,w-3,Math.Min(Px(72),ClientSize.Height)-3),false,false);
   }else{
    int h=Math.Min(Px(72),ClientSize.Height);
    if(w<2||h<2)return;
    var r=new Rectangle(0,0,w,h);
    using(var wash=Vertical(r,new[]{0f,.45f,.48f,1f},Tint(panel,mint,26),Tint(panel,mint,10),panel,bg))
     e.Graphics.FillRectangle(wash,r);
    using(var line=new Pen(Color.FromArgb(95,mint)))e.Graphics.DrawLine(line,0,h-1,w,h-1);
   }
  }
 }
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
 static bool FlatStyleActive{get{return !glass&&!daylight;}}
 static Color PlotSurface{get{return bg==Color.Black?bg:Tint(bg,panel,40);}}
 static void SurfaceFrame(Graphics g,Rectangle r,Color fill,int radius){
  using(var path=Curve(new Rectangle(r.X+1,r.Y+1,r.Width-3,r.Height-3),radius))
  using(var wash=new SolidBrush(fill))
  using(var edge=new Pen(Tint(fill,textInk,bg==Color.Black?18:10))){
   g.FillPath(wash,path);g.DrawPath(edge,path);
  }
 }
 static void NavGlyph(Graphics g,string key,Rectangle box,Color ink){
  var state=g.Save();g.TranslateTransform(box.Left,box.Top);g.ScaleTransform(box.Width/20f,box.Height/20f);
  using(var p=new Pen(ink,1.55f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
   if(key=="Overview"){
    g.DrawLines(p,new[]{new Point(1,11),new Point(5,11),new Point(8,3),new Point(12,17),new Point(15,9),new Point(19,9)});
   }else if(key=="Storage"){
    g.DrawPolygon(p,new[]{new Point(2,11),new Point(5,4),new Point(15,4),new Point(18,11),new Point(18,16),new Point(2,16)});
    g.DrawLine(p,2,11,18,11);g.DrawLine(p,13,13.5f,15,13.5f);
   }else if(key=="Connection"){
    for(int j=0;j<4;j++)g.DrawLine(p,3+j*5,16,3+j*5,13-j*3);
   }else{
    using(var shape=Curve(new Rectangle(5,1,10,18),5))g.DrawPath(p,shape);
    g.DrawLine(p,10,5,10,8);
   }
  }
  g.Restore(state);
 }
 class StatCard:Label{
  public int MetricIndex=-1;
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(bg);g.SmoothingMode=SmoothingMode.AntiAlias;
   if(daylight)DayCard(g,new Rectangle(1,1,Width-3,Height-3),SakuraSurface(this,g,ClientRectangle,90));else if(glass)GlassFace(g,new Rectangle(1,1,Width-3,Height-3),mint,true,false);
   else SurfaceFrame(g,ClientRectangle,panel,Px(6));
   bool meter=MetricIndex>=0;
   if(meter){
    bool pending=Text=="-"||Text=="—"||string.IsNullOrEmpty(Text);
    Color marker=pending?Tint(panel,textInk,36):MetricIndex==3?amber:MetricIndex==2&&Text!="0%"?Color.Salmon:mint;
    using(var stripe=new SolidBrush(marker))
     Card(g,stripe,new Rectangle(Px(11),Height/4,Px(3),Height/2),Px(1));
   }
   int inset=Px(meter?24:13);
   TextRenderer.DrawText(g,UiStrings.Get(Text),Font,new Rectangle(inset,0,Width-inset-Px(3),Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
  }
 }
 sealed class TextField:UserControl {
  readonly TextBox input;
  public TextField(TextBox editor){
   input=editor;DoubleBuffered=true;ResizeRedraw=true;TabStop=false;BackColor=Color.Transparent;
   input.BorderStyle=BorderStyle.None;Controls.Add(input);
   input.GotFocus+=delegate{Invalidate();};input.LostFocus+=delegate{Invalidate();};
   MouseDown+=delegate{input.Focus();};
  }
  protected override void OnLayout(LayoutEventArgs e){
   base.OnLayout(e);
   if(input==null)return;
   input.SetBounds(Px(8),(Height-input.PreferredHeight)/2,Math.Max(1,Width-Px(16)),input.PreferredHeight);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   var r=new Rectangle(1,1,Width-3,Height-3);
   if(glass)Pane(g,r,panel,false,Px(7));
   else if(daylight)DayCard(g,r,false,false,Px(7));
   else using(var fill=new SolidBrush(panel))Card(g,fill,r,Px(7));
   using(var path=Curve(r,Px(7)))using(var pen=new Pen(ContainsFocus?mint:Tint(panel,textInk,22)))g.DrawPath(pen,path);
  }
 }
 sealed class NumberField:UserControl {
  readonly NumericUpDown input;
  readonly Panel viewport=new Panel();
  readonly Timer repeat=new Timer();
  int direction,hot;
  public NumberField(NumericUpDown field){
   input=field;DoubleBuffered=true;ResizeRedraw=true;TabStop=false;
   BackColor=Color.Transparent;
   input.BorderStyle=BorderStyle.None;
   viewport.BackColor=input.BackColor;
   viewport.Controls.Add(input);Controls.Add(viewport);
   input.GotFocus+=delegate{Invalidate();};input.LostFocus+=delegate{Invalidate();};
   repeat.Tick+=delegate{repeat.Interval=90;if(direction==hot)Step();};
  }
  protected override void OnLayout(LayoutEventArgs e){
   base.OnLayout(e);
   if(input==null||Width<Px(40))return;
   // Leave the native spinner outside the visible editor. Keep native typing and range validation.
   int inset=Px(8),width=Width-inset-Px(27);
   input.SetBounds(0,0,width+SystemInformation.VerticalScrollBarWidth+Px(6),input.PreferredHeight);
   viewport.SetBounds(inset,(Height-input.Height)/2,width,input.Height);
  }
  int Arrow(Point p){return !ClientRectangle.Contains(p)||p.X<Width-Px(25)?0:p.Y<Height/2?1:-1;}
  void Step(){if(direction>0)input.UpButton();else if(direction<0)input.DownButton();}
  protected override void OnMouseDown(MouseEventArgs e){
   base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
   input.Focus();direction=hot=Arrow(e.Location);
   if(direction!=0){Capture=true;Step();repeat.Interval=400;repeat.Start();Invalidate();}
  }
  protected override void OnMouseMove(MouseEventArgs e){
   base.OnMouseMove(e);int next=Arrow(e.Location);
   if(next!=hot){hot=next;Cursor=hot!=0?Cursors.Hand:Cursors.IBeam;Invalidate();}
  }
  protected override void OnMouseLeave(EventArgs e){hot=0;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseUp(MouseEventArgs e){
   direction=0;repeat.Stop();base.OnMouseUp(e);
  }
  public static void Check(){
   using(var field=new NumberField(new NumericUpDown{DecimalPlaces=2,Increment=.5m,Maximum=1000,Value=40})){
    field.Size=new Size(Px(102),Px(33));
    field.input.Text=42.25m.ToString("F2");
    if(field.input.Value!=42.25m)throw new Exception("Numeric editor");
    field.direction=field.Arrow(new Point(field.Width-Px(10),Px(6)));field.Step();
    if(field.input.Value!=42.75m)throw new Exception("Numeric increment");
    field.direction=field.Arrow(new Point(field.Width-Px(10),Px(25)));field.Step();
    if(field.input.Value!=42.25m)throw new Exception("Numeric decrement");
    field.input.Value=0;field.Step();if(field.input.Value!=0)throw new Exception("Numeric range");
   }
  }
  protected override void OnMouseCaptureChanged(EventArgs e){
   if(!Capture){direction=0;repeat.Stop();Invalidate();}
   base.OnMouseCaptureChanged(e);
  }
  protected override void Dispose(bool disposing){if(disposing)repeat.Dispose();base.Dispose(disposing);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var path=Curve(new Rectangle(1,1,Width-3,Height-3),Px(7)))
   using(var fill=new SolidBrush(panel))
   using(var rim=new Pen(ContainsFocus?mint:Tint(panel,textInk,22))){
    if(glass)Pane(g,new Rectangle(1,1,Width-3,Height-3),panel,false,Px(7));
    else if(daylight)DayCard(g,new Rectangle(1,1,Width-3,Height-3),false,false,Px(7));
    else g.FillPath(fill,path);
    g.DrawPath(rim,path);
   }
   int x=Width-Px(13);
   using(var pen=new Pen(Tint(panel,textInk,20)))g.DrawLine(pen,Width-Px(25),Px(6),Width-Px(25),Height-Px(6));
   foreach(int sign in new[]{1,-1}){
    int y=Height/2-sign*Px(5);
    using(var pen=new Pen(hot==sign?textInk:mint,1.4f*scale))
     g.DrawLines(pen,new[]{new Point(x-Px(3),y+sign*Px(1)),new Point(x,y-sign*Px(2)),new Point(x+Px(3),y+sign*Px(1))});
   }
  }
 }
 static RectangleF Thumb(Size size,bool on){
  float pad=(float)Math.Round(size.Height/7d);
  float d=size.Height-2*pad;
  return new RectangleF(on?size.Width-pad-d:pad,pad,d,d);
 }
 static void PaintSwitch(Graphics g,Size size,bool on,Color rail,Color knob){
  var state=g.Save();
  g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.Half;
  using(var outline=new GraphicsPath())
  using(var fill=new SolidBrush(rail))
  using(var dot=new SolidBrush(knob)){
   int h=size.Height;
   outline.AddArc(0,0,h,h,90,180);
   outline.AddArc(size.Width-h,0,h,h,270,180);
   outline.CloseFigure();g.FillPath(fill,outline);
   g.FillEllipse(dot,Thumb(size,on));
  }
  g.Restore(state);
 }
 static readonly Font interfaceFont=new Font("Segoe UI Semibold",10);
 static void DrawCaption(Graphics g,string text,Rectangle box,Color color,ContentAlignment align,bool wrap=false){
  if(string.IsNullOrEmpty(text)||box.Width<1||box.Height<1)return;
  var state=g.Save();
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  using(var brush=new SolidBrush(color))
  using(var fmt=new StringFormat(StringFormat.GenericTypographic)){
   fmt.FormatFlags=StringFormatFlags.LineLimit|(wrap?0:StringFormatFlags.NoWrap);
   fmt.Alignment=(align==ContentAlignment.MiddleRight||align==ContentAlignment.TopRight)?StringAlignment.Far:
    (align==ContentAlignment.MiddleCenter||align==ContentAlignment.TopCenter)?StringAlignment.Center:StringAlignment.Near;
   fmt.LineAlignment=wrap?StringAlignment.Near:StringAlignment.Center;
   fmt.Trimming=StringTrimming.EllipsisCharacter;
   g.DrawString(UiStrings.Get(text),interfaceFont,brush,box,fmt);
  }
  g.Restore(state);
 }
 sealed class UiCheck:CheckBox {
  public UiCheck(){
   SetStyle(ControlStyles.UserPaint|ControlStyles.Opaque|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
   AutoSize=false;Cursor=Cursors.Hand;
  }
  // ButtonBase can skip background painting. Never reuse pixels from its buffer.
  void PaintRow(Graphics g){
   var parent=Parent;
   g.Clear(BackColor.A==255?BackColor:parent!=null&&parent.BackColor.A==255?parent.BackColor:bg);
   if(parent==null||BackColor.A==255)return;
   var state=g.Save();
   try{
    g.TranslateTransform(-Left,-Top);
    using(var args=new PaintEventArgs(g,Bounds))InvokePaintBackground(parent,args);
   }finally{g.Restore(state);}
  }
  public void CheckRepaint(){
   using(var image=new Bitmap(Width,Height))
   using(var graphics=Graphics.FromImage(image)){
    foreach(var stale in new[]{Color.Magenta,Color.Lime}){
     graphics.Clear(stale);
     using(var args=new PaintEventArgs(graphics,ClientRectangle))OnPaint(args);
     for(int y=0;y<Height;y+=4)for(int x=0;x<Width;x+=4)
      if(image.GetPixel(x,y).ToArgb()==stale.ToArgb())throw new Exception("Stale checkbox pixels on "+Text);
    }
   }
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   PaintRow(g);
   int d=Px(14),x=Px(1),y=(Height-d)/2;
   Color ink=Enabled?textInk:Tint(bg,textInk,55);
   Color tone=Enabled?mint:ink;
   using(var path=Curve(new Rectangle(x,y,d,d),Px(3)))
   using(var fill=new SolidBrush(Checked?tone:panel))
   using(var rim=new Pen(Checked?Color.Transparent:Tint(ink,panel,40),Math.Max(1f,scale))){
    g.FillPath(fill,path);g.DrawPath(rim,path);
   }
   if(Checked)using(var pen=new Pen(daylight?Color.White:bg,1.8f*scale)){
    pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
    g.DrawLines(pen,new[]{new Point(x+Px(3),y+Px(7)),new Point(x+Px(6),y+Px(10)),new Point(x+Px(11),y+Px(4))});
   }
   DrawCaption(g,Text,new Rectangle(Px(22),0,Width-Px(22),Height),ink,ContentAlignment.MiddleLeft);
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,ink,bg);
  }
 }
 sealed class UiLabel:Label {
  protected override void OnPaint(PaintEventArgs e){
   if(glass&&Tag as string=="overlay-label")OverlayPane(e.Graphics,this);
   if(daylight&&BackColor==bg)SakuraSurface(this,e.Graphics,ClientRectangle);
   if(BackColor==panel&&(glass||daylight)){
    var r=new Rectangle(1,1,Width-3,Height-3);
    if(glass)Pane(e.Graphics,r,panel);else DayCard(e.Graphics,r);
   }
   if(Font.SizeInPoints>10.1f||!Enabled){
    var caption=UiStrings.Get(Text);
    if(caption==Text){base.OnPaint(e);return;}
    TextRenderer.DrawText(e.Graphics,caption,Font,ClientRectangle,ForeColor,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);return;
   }
   var box=new Rectangle(Padding.Left+Px(2),Padding.Top,Width-Padding.Horizontal-Px(4),Height-Padding.Vertical);
   if(Tag as string=="overlay-label")box.Y-=Px(1);
   DrawCaption(e.Graphics,Text,box,ForeColor,TextAlign,!AutoEllipsis&&Height>=Px(41));
  }
 }
 static void Highlight(Graphics g,Rectangle area,int radius,bool down=false,bool selected=false){
  Color tone=selected?textInk:mint;
  using(var shape=Curve(area,radius))
  using(var wash=new SolidBrush(Color.FromArgb(down?64:32,tone)))
  using(var edge=new Pen(Color.FromArgb(down?215:145,tone),Math.Max(1f,scale))){
   g.FillPath(wash,shape);g.DrawPath(edge,shape);
  }
 }
 abstract class InteractiveButton:Button {
  protected bool hover,pressed;
  protected InteractiveButton(){
   SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
  }
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=Enabled;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=pressed=false;Invalidate();}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=e.Button==MouseButtons.Left;Invalidate();}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
  protected override void OnEnabledChanged(EventArgs e){hover=pressed=false;base.OnEnabledChanged(e);Invalidate();}
  protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture&&pressed){pressed=false;Invalidate();}}
  protected void HeaderFocus(Graphics g,Rectangle area,Color ink){
   if(!Focused||!ShowFocusCues)return;
   using(var outline=Curve(Rectangle.Inflate(area,-Px(2),-Px(2)),Px(5)))
   using(var pen=new Pen(Color.FromArgb(150,ink)))g.DrawPath(pen,outline);
  }
  protected void HighlightFace(Graphics g,int radius,bool selected=false){
   if(Enabled&&(hover||pressed))Highlight(g,new Rectangle(1,1,Width-3,Height-3),radius,pressed,selected);
  }
 }
 sealed class HoverProbe:SoftButton {
  int Snapshot(){
   using(var bmp=new Bitmap(Width,Height)){
    DrawToBitmap(bmp,ClientRectangle);
    int hash=17;
    for(int x=0;x<Width;x+=3)for(int y=0;y<Height;y+=3)
     hash=unchecked(hash*31+bmp.GetPixel(x,y).ToArgb());
    return hash;
   }
  }
  public void Check(string role,bool active){
   Tag=role;Text=role=="tab"?"Devices":"Refresh";
   Size=role=="toggle"?new Size(Px(50),Px(26)):new Size(Px(112),Px(38));
   BackColor=active?mint:panel;ForeColor=active?bg:textInk;
   int idle=Snapshot();OnMouseEnter(EventArgs.Empty);int hot=Snapshot();
   OnMouseLeave(EventArgs.Empty);
   if(idle==hot||idle!=Snapshot())throw new Exception("Hover feedback "+role);
   Enabled=false;idle=Snapshot();OnMouseEnter(EventArgs.Empty);
   if(idle!=Snapshot())throw new Exception("Disabled hover "+role);
   OnMouseLeave(EventArgs.Empty);Enabled=true;
  }
 }
 class SoftButton:InteractiveButton {
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;
   var dashboard=Parent==null?null:Parent.Parent as Harekaze;
   if(dashboard!=null&&dashboard.monitor==Parent){
    if(glass&&dashboard.glassLayer!=null)g.DrawImageUnscaled(dashboard.glassLayer,-Left,-Top);
    else g.Clear(daylight?panel:PlotSurface);
   }else if((glass||daylight)&&Parent is DialogFrame){
    var state=g.Save();
    g.TranslateTransform(-Left,-Top);
    using(var args=new PaintEventArgs(g,Bounds))InvokePaintBackground(Parent,args);
    g.Restore(state);
   }else g.Clear(Parent==null?bg:Parent.BackColor);
   g.SmoothingMode=SmoothingMode.AntiAlias;
   bool tab=Text=="Overview"||Text=="Storage"||Text=="Connection"||Text=="Devices";
   bool accent=BackColor==mint;
   string role=Tag as string;
   if(glass&&(role=="toggle"||role=="position"))OverlayPane(g,this);
   if(tab||role=="toggle"||role=="position"||role=="menu"){

    var colour=Enabled&&(hover||pressed)?mint:textInk;
    if(tab){
     if(glass){
      var tabFace=new Rectangle(Px(3),Px(7),Width-Px(6),Height-Px(14));
      if(accent)GlassFace(g,tabFace,mint,true,true);else Pane(g,tabFace,panel);
      if(Enabled&&(hover||pressed))Highlight(g,tabFace,Px(8),pressed,accent);
      DrawCaption(g,Text,tabFace,accent?bg:colour,ContentAlignment.MiddleCenter);
      HeaderFocus(g,tabFace,accent?bg:textInk);
      return;
     }
     if(FlatStyleActive){
      var inkTab=accent||hover?mint:textInk;
      var zone=new Rectangle(Px(3),Px(9),Width-Px(6),Height-Px(18));
      if(hover||pressed)Highlight(g,zone,Px(5),pressed,accent);
      int glyph=Px(17),gap=Px(6);
      int tw=TextRenderer.MeasureText(UiStrings.Get(Text),interfaceFont,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width+Px(3);
      int start=(Width-tw-gap-glyph)/2;
      if(start>=Px(3)){
       NavGlyph(g,Text,new Rectangle(start,(Height-glyph)/2,glyph,glyph),inkTab);
       DrawCaption(g,Text,new Rectangle(start+glyph+gap,0,tw,Height),inkTab,ContentAlignment.MiddleCenter);
      }else DrawCaption(g,Text,ClientRectangle,inkTab,ContentAlignment.MiddleCenter);
      if(accent)using(var mark=new SolidBrush(mint))Card(g,mark,new Rectangle(Px(10),Height-Px(2),Width-Px(20),Px(2)),Px(1));
      HeaderFocus(g,zone,inkTab);
      return;
     }
     HighlightFace(g,Px(8));if(accent)using(var line=new SolidBrush(mint))Card(g,line,new Rectangle(Px(16),Height-Px(4),Width-Px(32),Px(3)),Px(2));
     DrawCaption(g,Text,ClientRectangle,accent?mint:colour,ContentAlignment.MiddleCenter);
    }else if(role=="toggle"){

     PaintSwitch(g,ClientSize,accent,accent?mint:Tint(bg,textInk,28),accent?bg:Color.White);HighlightFace(g,(Height-3)/2,accent);
    }else{
     if(role=="menu"){
      if(glass)Pane(g,new Rectangle(1,1,Width-3,Height-3),panel);
      else if(daylight)DayCard(g,new Rectangle(1,1,Width-3,Height-3),false,false);
      else SurfaceFrame(g,ClientRectangle,panel,Px(6));
      HighlightFace(g,Px(FlatStyleActive?6:10));DrawCaption(g,"Menu",new Rectangle(0,0,Width-Px(20),Height),colour,ContentAlignment.MiddleCenter);
     }
     if(role=="position"){
      HighlightFace(g,Px(8));
      float cx=(Width-1)*.5f,cy=(Height-1)*.5f,half=5*scale;
      using(var stroke=new Pen(colour,1.6f*scale)){
       stroke.LineJoin=LineJoin.Round;
       g.DrawLines(stroke,new[]{new PointF(cx-half,cy-half/2),new PointF(cx,cy+half/2),new PointF(cx+half,cy-half/2)});
      }
     }else{
     int x=Width-Px(21),y=Height/2;
     using(var pen=new Pen(colour,1.6f*scale))g.DrawLines(pen,new[]{new Point(x-Px(5),y-Px(2)),new Point(x,y+Px(3)),new Point(x+Px(5),y-Px(2))});
     }
    }
    HeaderFocus(g,ClientRectangle,textInk);
    return;
   }
   var face=daylight&&dashboard!=null&&dashboard.monitor==Parent&&!accent?Tint(panel,mint,10):BackColor;var ink=ForeColor;
   if(!Enabled){face=panel;ink=Color.SlateGray;}


   using(var path=Curve(new Rectangle(1,1,Width-2,Height-2),Px(FlatStyleActive?5:8)))
   using(var fill=new SolidBrush(face)){
    if(glass&&Enabled)GlassFace(g,new Rectangle(1,1,Width-3,Height-3),accent?mint:ForeColor==bg?BackColor:Tint(face,mint,33),true,(accent||ForeColor==bg));
    else if(daylight&&Enabled&&BackColor==panel){
     DayCard(g,new Rectangle(1,1,Width-3,Height-3),false,false,Px(8));

    }else{
     g.FillPath(fill,path);
     if(FlatStyleActive&&!accent)using(var outline=new Pen(Tint(face,textInk,15)))g.DrawPath(outline,path);
    }
    HighlightFace(g,Px(FlatStyleActive?5:8),accent||ForeColor==bg);if(Focused&&ShowFocusCues)using(var pen=new Pen(textInk,Px(2)))g.DrawPath(pen,path);
   }
   if(Enabled&&ink.GetBrightness()<.3f&&face.GetBrightness()>.45f){
    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    using(var textBrush=new SolidBrush(ink))
    using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
     g.DrawString(UiStrings.Get(Text),Font,textBrush,ClientRectangle,format);
    return;
   }
   if(FlatStyleActive&&Enabled&&!accent&&ink==mint&&!hover&&!pressed)ink=textInk;
   DrawCaption(g,Text,ClientRectangle,ink,ContentAlignment.MiddleCenter);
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
  menu.Padding=new Padding(Px(5),Px(6),Px(5),Px(6));
  // Use native rounded corners when available. Older systems need explicit clipping.
  menu.DropShadowEnabled=false;
  menu.HandleCreated+=delegate{
   int round=2;
   if(DwmSetWindowAttribute(menu.Handle,33,ref round,4)!=0&&menu.Region==null)ClipEdges(menu,8);
  };
  // WinForms measures menu rows from their labels even when MinimumSize widens the popup.
  bool fitting=false;
  menu.LayoutCompleted+=delegate{
   if(fitting||menu.IsDisposed||menu.Disposing||menu.ClientSize.Width<2)return;
   fitting=true;
   try{
    foreach(ToolStripItem item in menu.Items){
     if(!item.Available||!(item is ToolStripMenuItem)||item.Height<1||item.Padding.Top!=Px(7))continue;
     int width=menu.ClientSize.Width-item.Bounds.Left;
     if(width<=0||item.Width==width)continue;
     int height=item.Height;
     item.AutoSize=false;
     item.Size=new Size(width,height);
    }
   }finally{fitting=false;}
  };
  menu.Opening+=delegate{menu.BackColor=panel;};
  menu.ForeColor=textInk;menu.BackColor=panel;
  menu.ItemAdded+=(s,e)=>{e.Item.ForeColor=textInk;e.Item.Padding=new Padding(Px(5),Px(7),Px(9),Px(7));};
 }
}
