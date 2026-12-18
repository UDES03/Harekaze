using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Harekaze {
 // The original control keeps its scrolling range, keyboard handling and mouse wheel.
 // Sibling rails cover the reserved strips. Clip native grid bars so SetScrollInfo cannot flash through.
 sealed class ScrollSkin:NativeWindow {
  [StructLayout(LayoutKind.Sequential)]
  struct Info {public uint size,mask; public int min,max,page,pos,track;}
  [DllImport("user32.dll")]static extern bool GetScrollInfo(IntPtr h,int bar,ref Info info);
  [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
  readonly Control owner;
  readonly DataGridView table;
  readonly Rail vertical,horizontal;
  readonly Panel corner=new Panel{Visible=false,TabStop=false};
  bool syncing;
  public ScrollSkin(Control c){
   owner=c;table=c as DataGridView;
   vertical=new Rail(this,true);
   horizontal=new Rail(this,false);
   foreach(Control part in new Control[]{vertical,horizontal,corner}){
    var rail=part as Rail;
    var parent=c.Parent;
    if(rail!=null&&rail.Bar!=null)rail.Bar.Region=new Region(Rectangle.Empty);
    parent.Controls.Add(part);part.BringToFront();
   }
   c.LocationChanged+=Changed;c.SizeChanged+=Changed;c.VisibleChanged+=Changed;
   c.HandleCreated+=delegate{Attach();};c.HandleDestroyed+=delegate{if(Handle!=IntPtr.Zero)ReleaseHandle();};
   c.Disposed+=delegate{vertical.Dispose();horizontal.Dispose();corner.Dispose();};
   if(table!=null){
    table.Scroll+=delegate{Sync();};table.RowsAdded+=delegate{Sync();};table.RowsRemoved+=delegate{Sync();};
    foreach(var bar in table.Controls.OfType<ScrollBar>()){
     bar.LocationChanged+=Changed;bar.VisibleChanged+=Changed;bar.SizeChanged+=Changed;bar.ValueChanged+=Changed;
    }
   }
   if(c.IsHandleCreated)Attach();
  }
  void Changed(object sender,EventArgs e){Sync();}
  public static void TestControls(){
   using(var view=new DialogFrame{BackColor=bg,ClientSize=new Size(Px(530),Px(510)),StartPosition=FormStartPosition.Manual,Location=new Point(-26000,-26000),ShowInTaskbar=false}){
    var list=new ListBox{HorizontalScrollbar=true,BackColor=panel,ForeColor=textInk,BorderStyle=BorderStyle.None};
    var log=new TextBox{BorderStyle=BorderStyle.None,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,ForeColor=textInk,BackColor=panel};
    var rows=new Panel{AutoScroll=true};
    Place(view,list,12,12,506,150);Place(view,log,12,178,506,150);Place(view,rows,12,348,506,150);
    for(int i=0;i<24;i++){
     list.Items.Add("Game "+i);
     log.AppendText("Log "+i+" "+new string('x',130)+Environment.NewLine);
     Place(rows,new UiLabel{Text="Volume "+i},5,i*31,320,28);
    }
    view.Show();view.Update();
    foreach(var c in new Control[]{list,log,rows})Check(c);
    Check(log,false);
    using(var shot=new Bitmap(view.Width,view.Height)){
     view.DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));shot.Save("test-data/scrollbars.png");
    }
   }
  }
  public static void Check(Control c,bool verticalAxis=true){
   var parents=new[]{c.Parent};
   var rail=parents.SelectMany(p=>p.Controls.OfType<Rail>()).Single(r=>r.Vertical==verticalAxis&&r.Target==c);
   rail.Exercise();
  }
  void Attach(){if(Handle==IntPtr.Zero)AssignHandle(owner.Handle);Sync();}
  protected override void WndProc(ref Message m){
   // The list, mixer and log delegate the non-client scroll strips to sibling rails.
   // Exclude those strips from Windows' native non-client repaint and print paths.
   if(table==null&&m.Msg==0x317)m.LParam=(IntPtr)(m.LParam.ToInt64()&~2L);
   if(table==null&&m.Msg==0x85&&owner.Visible&&owner.IsHandleCreated){
    Sync();
    if(vertical.Visible||horizontal.Visible){m.Result=IntPtr.Zero;return;}
   }
   base.WndProc(ref m);
   // WM_PRINT ignores native window regions. Composite the themed strips last.
   if(table!=null&&m.Msg==0x317&&m.WParam!=IntPtr.Zero){
    using(var g=Graphics.FromHdc(m.WParam)){
     foreach(var rail in new[]{vertical,horizontal})if(rail.Visible){
      var state=g.Save();
      g.TranslateTransform(rail.Left-table.Left,rail.Top-table.Top);
      g.SetClip(rail.ClientRectangle,CombineMode.Intersect);
      rail.DrawRail(g);g.Restore(state);
     }
    }
   }
   switch(m.Msg){
    case 15:case 0x85:case 0x114:case 0x115:case 0x20a:case 0x20e:case 0x101:case 0x202:Sync();break;
   }
  }
  void Sync(){
   if(syncing||owner.IsDisposed||owner.Disposing||vertical.IsDisposed||owner.Parent==null)return;
   syncing=true;
   try{
    UpdateBar(vertical);UpdateBar(horizontal);
    bool both=vertical.Visible&&horizontal.Visible;
    if(both){
     corner.BackColor=panel;
     corner.Bounds=table==null?new Rectangle(vertical.Left,horizontal.Top,vertical.Width,horizontal.Height):
      new Rectangle(table.Left+vertical.Bar.Left,table.Top+horizontal.Bar.Top,vertical.Width,horizontal.Height);
    }
    corner.Visible=both;
   }finally{syncing=false;}
  }
  void UpdateBar(Rail rail){
   if(!owner.Visible||!owner.IsHandleCreated){rail.Visible=false;return;}
   bool v=rail.Vertical;
   Rectangle rect;int page,max,pos;
   if(table!=null){
    ScrollBar bar=rail.Bar;
    if(bar==null||!bar.Visible){rail.Visible=false;return;}
    rect=bar.Bounds;
    if(v){
     page=Math.Max(1,table.DisplayedRowCount(false));
     max=Math.Max(0,table.Rows.Count-page);
     pos=Math.Max(0,table.FirstDisplayedScrollingRowIndex);
    }else{
     page=bar.LargeChange;max=Math.Max(0,bar.Maximum-page+1);pos=table.HorizontalScrollingOffset;
    }
   }else{
    int style=WindowStyle(owner.Handle,-16);
    if((style&(v?0x200000:0x100000))==0){rail.Visible=false;return;}
    var client=owner.ClientSize;
    rect=v?new Rectangle(client.Width,0,owner.Width-client.Width,client.Height):
     new Rectangle(0,client.Height,client.Width,owner.Height-client.Height);
    var info=new Info{size=(uint)Marshal.SizeOf(typeof(Info)),mask=7};
    if(!GetScrollInfo(owner.Handle,v?1:0,ref info)){rail.Visible=false;return;}
    page=Math.Max(1,info.page);max=Math.Max(0,info.max-info.min-page+1);pos=info.pos-info.min;
   }
   if(rect.Width<1||rect.Height<1){rail.Visible=false;return;}
   rect.Offset(owner.Location);
   if(table!=null&&rail.Bounds!=rect){
    using(var path=Curve(table.ClientRectangle,Px(7))){
     var region=new Region(path);
     region.Translate(table.Left-rect.Left,table.Top-rect.Top);
     rail.Region=region;
    }
   }
   rail.Bounds=rect;rail.Range(pos,max,page);if(!rail.Visible){rail.BringToFront();rail.Visible=true;}
  }
  void Move(bool v,int value){
   if(!owner.IsHandleCreated)return;
   if(table!=null){
    if(v){
     if(value<table.Rows.Count&&table.Rows[value].Visible)table.FirstDisplayedScrollingRowIndex=value;
    }else table.HorizontalScrollingOffset=value;
   }else if(owner is Panel){
    var panelControl=(Panel)owner;
    var p=panelControl.AutoScrollPosition;
    panelControl.AutoScrollPosition=new Point(v?-p.X:value,v?value:-p.Y);
   }else if(v&&owner is ListBox)((ListBox)owner).TopIndex=value;
   else if(v&&owner is TextBox){
    int first=SendMessage(owner.Handle,0xCE,IntPtr.Zero,IntPtr.Zero).ToInt32();
    SendMessage(owner.Handle,0xB6,IntPtr.Zero,(IntPtr)(value-first));
   }else SendMessage(owner.Handle,v?0x115:0x114,(IntPtr)((value<<16)|4),IntPtr.Zero);
   Sync();
  }
  sealed class Rail:Control {
   readonly ScrollSkin skin;
   public readonly bool Vertical;
   public readonly ScrollBar Bar;
   int pos,max,page,grab;
   bool hot;
   public Rail(ScrollSkin parent,bool v){
    skin=parent;Vertical=v;
    if(parent.table!=null)Bar=parent.table.Controls.OfType<ScrollBar>().FirstOrDefault(b=>v?b is VScrollBar:b is HScrollBar);
    Visible=false;TabStop=false;DoubleBuffered=true;ResizeRedraw=true;SetStyle(ControlStyles.Opaque,true);
    SetStyle(ControlStyles.Selectable,false);
    AccessibleRole=AccessibleRole.ScrollBar;
   }
   public void Range(int current,int limit,int visible){
    if(max==limit&&pos==current&&page==visible)return;
    max=limit;pos=current;page=visible;Invalidate();
   }
   public Control Target{get{return skin.owner;}}
   public void Exercise(){
    skin.Sync();
    if(Bar!=null&&(Bounds!=new Rectangle(Target.Left+Bar.Left,Target.Top+Bar.Top,Bar.Width,Bar.Height)||Bar.Region==null||Bar.Region.IsVisible(1,1)))throw new Exception("Grid scroll strip");
    if(pos>0){skin.Move(Vertical,0);skin.Sync();}
    if(!Visible||max<=0||Parent.GetChildAtPoint(new Point(Left+Width/2,Top+Height/2),GetChildAtPointSkip.Invisible)!=this)
     throw new Exception("Scroll hit target "+Target.GetType().Name+" "+Bounds+" "+max);
    OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,Vertical?Width/2:Offset+1,Vertical?Offset+1:Height/2,0));
    OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,Width-2,Height-2,0));
    OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,Width-2,Height-2,0));
    skin.Sync();
    if(pos<=0)throw new Exception("Scroll drag "+Target.GetType().Name+" "+max+"/"+page);
    if(Bar!=null){
     for(int i=0;i<16;i++)skin.Move(Vertical,i%2==0?0:max);
     using(var shot=new Bitmap(Target.Width,Target.Height)){
      Target.DrawToBitmap(shot,Target.ClientRectangle);
      if(shot.GetPixel(Bar.Left+Width/2,Bar.Top+Height/2).GetBrightness()>.93f&&!daylight)throw new Exception("Native scroll paint");
     }
    }
    skin.Move(Vertical,0);skin.Sync();
    if(pos!=0)throw new Exception("Scroll reset "+Target.GetType().Name);
   }
   int Length{get{return Math.Max(1,(Vertical?Height:Width)-Px(6));}}
   int ThumbSize{get{return Math.Min(Length,Math.Max(Px(22),(int)(Length*(double)page/Math.Max(1,max+page))));}}
   int Offset{get{return Px(3)+(int)Math.Round((Length-ThumbSize)*(double)Math.Min(max,pos)/Math.Max(1,max));}}
   int Axis(Point p){return Vertical?p.Y:p.X;}
   protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
   protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=false;Invalidate();}
   protected override void OnMouseDown(MouseEventArgs e){
    base.OnMouseDown(e);
    if(e.Button!=MouseButtons.Left||max<=0)return;
    int x=Axis(e.Location);
    if(x<Offset||x>=Offset+ThumbSize){
     Capture=false;
     skin.Move(Vertical,Math.Max(0,Math.Min(max,pos+(x<Offset?-page:page))));
    }else{grab=x-Offset;Capture=true;Invalidate();}
   }
   protected override void OnMouseMove(MouseEventArgs e){
    base.OnMouseMove(e);
    if(!Capture||e.Button!=MouseButtons.Left||max<=0)return;
    double ratio=(Axis(e.Location)-Px(3)-grab)/(double)Math.Max(1,Length-ThumbSize);
    skin.Move(Vertical,(int)Math.Round(max*Math.Min(1,Math.Max(0,ratio))));
   }
   protected override void OnMouseUp(MouseEventArgs e){Capture=false;Invalidate();base.OnMouseUp(e);}
   protected override void OnMouseWheel(MouseEventArgs e){
    if(skin.owner.IsHandleCreated){
     var p=PointToScreen(e.Location);
     SendMessage(skin.owner.Handle,0x20a,(IntPtr)(e.Delta<<16),(IntPtr)((p.Y<<16)|(p.X&65535)));
    }
   }
   protected override void OnPaint(PaintEventArgs e){
    DrawRail(e.Graphics);
   }
   public void DrawRail(Graphics g){
    using(var track=new SolidBrush(Tint(panel,bg,45)))g.FillRectangle(track,ClientRectangle);
    g.SmoothingMode=SmoothingMode.AntiAlias;
    if(max<=0)return;
    int cross=Vertical?Width:Height;
    int thickness=Math.Min(cross-2,Px(hot||Capture?9:6));
    if(thickness<2)return;
    if((cross-thickness)%2!=0)thickness++;
    int inset=(cross-thickness)/2;
    var r=Vertical?new Rectangle(inset,Offset,thickness,ThumbSize):new Rectangle(Offset,inset,ThumbSize,thickness);
    using(var fill=new SolidBrush(hot||Capture?mint:Tint(panel,mint,daylight?62:54)))Card(g,fill,r,thickness/2);
    if(glass)using(var light=new SolidBrush(Color.FromArgb(90,Color.White)))
     Card(g,light,Vertical?new Rectangle(r.X+1,r.Y+2,Math.Max(1,thickness/3),r.Height-4):new Rectangle(r.X+2,r.Y+1,r.Width-4,Math.Max(1,thickness/3)),2);
   }
  }
 }
}
