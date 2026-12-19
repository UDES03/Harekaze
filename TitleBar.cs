using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Harekaze {
 // Suppressing non-client paint alone does not stop Windows from restoring
 // a caption when a modal dialog disables its owner. Keep the sizing styles.
 const int CaptionStyle=0x00C00000;
 protected override CreateParams CreateParams{
  get{
   var cp=base.CreateParams;
   cp.Style&=~CaptionStyle;
   return cp;
  }
 }
 const int HeaderHeight=64;
 const int HTCLIENT=1,HTCAPTION=2,HTMAXBUTTON=9;
 readonly CaptionKey minimiseKey=new CaptionKey(0),sizeKey=new CaptionKey(1),closeKey=new CaptionKey(2);
 readonly Font brandFont=new Font("Segoe UI",13,FontStyle.Bold);
 bool sizePressed;
 [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr hwnd);
 [StructLayout(LayoutKind.Sequential)]struct MouseTracking{public int Size,Flags;public IntPtr Window;public int Time;}
 [DllImport("user32.dll")]static extern bool TrackMouseEvent(ref MouseTracking tracking);
 sealed class CaptionKey:InteractiveButton {
  readonly int kind;
  public bool Restored;
  public CaptionKey(int index){
   kind=index;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
   TabStop=false;AccessibleRole=AccessibleRole.PushButton;
  }
  public void State(bool over,bool held){
   if(hover==over&&pressed==held)return;
   hover=over;pressed=held;Invalidate();
  }
  protected override void WndProc(ref Message m){
   // Let the top level HWND report HTMAXBUTTON to the Windows shell.
   if(kind==1&&m.Msg==0x84){m.Result=(IntPtr)(-1);return;}
   base.WndProc(ref m);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(bg);g.SmoothingMode=SmoothingMode.AntiAlias;
   bool hot=hover||pressed||Focused&&ShowFocusCues;
   var box=new Rectangle(1,1,Width-3,Height-3);
   bool close=kind==2;
   Color ink=textInk;
   if(glass){
    Color tone=close?(hot?Color.FromArgb(248,49,31):Color.FromArgb(178,41,40)):mint;
    GlassFace(g,box,tone,true,close||hot);
    ink=close?Color.White:hot?bg:textInk;
   }else if(hot){
    var fill=close?(daylight?Color.FromArgb(198,45,99):Color.FromArgb(194,43,57)):Tint(bg,mint,daylight?15:22);
    using(var b=new SolidBrush(pressed?Tint(fill,bg,22):fill))Card(g,b,box,Px(daylight?9:5));
    if(close)ink=Color.White;
   }
   int d=Px(11),x=(Width-d)/2,y=(Height-d)/2;
   using(var pen=new Pen(ink,Math.Max(1f,1.3f*scale))){
    if(kind==0)g.DrawLine(pen,x,y+d/2,x+d,y+d/2);
    else if(kind==1){
     if(!Restored)g.DrawRectangle(pen,x,y,d,d);
     else{
      int o=Px(3);
      g.DrawLines(pen,new[]{new Point(x+o,y+o),new Point(x+o,y),new Point(x+d,y),new Point(x+d,y+d-o),new Point(x+d-o,y+d-o)});
      g.DrawRectangle(pen,x,y+o,d-o,d-o);
     }
    }else{
     g.DrawLine(pen,x,y,x+d,y+d);g.DrawLine(pen,x+d,y,x,y+d);
    }
   }
  }
 }
 bool restoringFrame;
 protected override void SetBoundsCore(int x,int y,int width,int height,BoundsSpecified specified){
  // Windows already restored the outer bounds. WinForms can apply the system
  // caption margins again when it converts saved client dimensions.
  if(restoringFrame&&WindowState==FormWindowState.Normal&&x==Left&&y==Top&&
     base.SizeFromClientSize(ClientSize)==new Size(width,height)){
   width=ClientSize.Width;height=ClientSize.Height;
  }
  base.SetBoundsCore(x,y,width,height,specified);
 }
 protected override void SetClientSizeCore(int width,int height){
  // The native sizing calculation includes a caption even when NCCALCSIZE removes it.
  if(IsHandleCreated&&WindowState==FormWindowState.Normal)Size=new Size(width,height);
  else base.SetClientSizeCore(width,height);
 }
 void TestTitleBar(){
  var before=Bounds;
  if((WindowStyle(Handle,-16)&CaptionStyle)!=0||Size!=ClientSize||HeaderHit(new Point(Px(45),Px(33)))!=HTCAPTION||
     HeaderHit(new Point(1,1))!=13||HeaderHit(new Point(ClientSize.Width-1,ClientSize.Height-1))!=17)
   throw new Exception("Dashboard frame");
  var middle=new Point(sizeKey.Left+sizeKey.Width/2,sizeKey.Top+sizeKey.Height/2);
  var screen=PointToScreen(middle);
  var packed=(IntPtr)((screen.Y<<16)|(screen.X&65535));
  var hit=Message.Create(Handle,0x84,IntPtr.Zero,packed);
  WndProc(ref hit);
  if(hit.Result!=(IntPtr)HTMAXBUTTON||HeaderHit(new Point(live.Left+2,live.Top+2))!=HTCLIENT)
   throw new Exception("Title bar hit test");
  var initial=Opacity;
  try{
   Opacity=0;
   sizeKey.PerformClick();
   if(WindowState!=FormWindowState.Maximized||!sizeKey.Restored)throw new Exception("Maximise");
   sizeKey.PerformClick();
   if(WindowState!=FormWindowState.Normal||sizeKey.Restored||Size!=before.Size)throw new Exception("Restore "+Bounds+" expected "+before);
  }finally{WindowState=FormWindowState.Normal;Bounds=before;Opacity=initial;}
  Size=MinimumSize;
  CheckHeader();
  if(gear.Right>overlayCaption.Left||options.Right>=minimiseKey.Left)throw new Exception("Header spacing");
  Size=before.Size;
 }
 void SetupTitleBar(){
  var anchor=AnchorStyles.Top|AnchorStyles.Right;
  Place(this,minimiseKey,998,15,36,34,anchor);
  Place(this,sizeKey,1036,15,36,34,anchor);
  Place(this,closeKey,1074,15,36,34,anchor);
  minimiseKey.Click+=delegate{WindowState=FormWindowState.Minimized;};
  sizeKey.Click+=delegate{WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;};
  closeKey.Click+=delegate{Close();};
  Resize+=delegate{UpdateCaptionKeys();};
  Disposed+=delegate{brandFont.Dispose();};
  Paint+=DrawHeader;
  UpdateCaptionKeys();
 }
 void UpdateCaptionKeys(){
  if(sizeKey.Parent!=this||Disposing||IsDisposed)return;
  bool maximised=WindowState==FormWindowState.Maximized;
  if(sizeKey.Restored!=maximised){sizeKey.Restored=maximised;sizeKey.Invalidate();}
  minimiseKey.AccessibleName=UiStrings.Get("Minimise");
  sizeKey.AccessibleName=UiStrings.Get(maximised?"Restore window":"Maximise");
  closeKey.AccessibleName=UiStrings.Get("Close");
 }
 void DrawHeader(object sender,PaintEventArgs e){
  if(wall!=null)return;
  var g=e.Graphics;
  using(var rule=new Pen(Tint(bg,textInk,16))){
   g.DrawLine(rule,Px(28),Px(HeaderHeight),ClientSize.Width-Px(28),Px(HeaderHeight));
   int x=minimiseKey.Left-Px(9);g.DrawLine(rule,x,Px(20),x,Px(44));
  }
  var state=g.Save();
  g.TranslateTransform(Px(24),Px(11));g.ScaleTransform(scale*.85f,scale*.85f);g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=new Pen(mint,2)){
   g.DrawArc(p,4,4,40,40,-65,310);
   g.DrawLines(p,new[]{new Point(10,31),new Point(35,12),new Point(24,37),new Point(21,26),new Point(10,31)});
  }
  g.Restore(state);
  TextRenderer.DrawText(g,"H A R E K A Z E",brandFont,new Rectangle(Px(74),0,Px(133),Px(HeaderHeight)),textInk,
   TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
 }
 int HeaderHit(Point p){
  if(!ClientRectangle.Contains(p))return 0;
  if(WindowState==FormWindowState.Normal){
   int edge=Px(5);
   bool left=p.X<edge,right=p.X>=ClientSize.Width-edge;
   if(p.Y<edge)return left?13:right?14:12;
   if(p.Y>=ClientSize.Height-edge)return left?16:right?17:15;
   if(left||right)return left?10:11;
  }
  if(p.Y>=Px(HeaderHeight))return HTCLIENT;
  if(sizeKey.Bounds.Contains(p))return HTMAXBUTTON;
  if(minimiseKey.Bounds.Contains(p)||closeKey.Bounds.Contains(p)||options.Bounds.Contains(p)||
     overlayCaption.Bounds.Contains(p)||overlayButton.Bounds.Contains(p)||positionButton.Bounds.Contains(p)||
     live.Bounds.Contains(p)||storage.Bounds.Contains(p)||netButton.Bounds.Contains(p)||gear.Bounds.Contains(p))return HTCLIENT;
  return HTCAPTION;
 }
 bool TitleMessage(ref Message m){
  // Preserve the native resizable window styles and system commands. Consume
  // the caption area but keep the invisible resize margins offscreen when maximised.
  if(m.Msg==0x83&&m.LParam!=IntPtr.Zero){
   if(IsZoomed(m.HWnd)){
    int top=Marshal.ReadInt32(m.LParam,4),bottom=Marshal.ReadInt32(m.LParam,12);
    base.WndProc(ref m);
    Marshal.WriteInt32(m.LParam,4,top+Math.Max(0,bottom-Marshal.ReadInt32(m.LParam,12)));
   }
   m.Result=IntPtr.Zero;return true;
  }
  if(m.Msg==0x47||m.Msg==5){
   bool previous=restoringFrame;
   restoringFrame=true;
   try{base.WndProc(ref m);}finally{restoringFrame=previous;}
   return true;
  }
  if(m.Msg==0xAE||m.Msg==0xAF){m.Result=IntPtr.Zero;return true;}
  if(m.Msg==0x85){m.Result=IntPtr.Zero;return true;}
  if(m.Msg==0x86)m.LParam=(IntPtr)(-1);
  if(m.Msg==0x317)m.LParam=(IntPtr)(m.LParam.ToInt64()&~2L);
  if(sizeKey==null||sizeKey.Parent!=this||wall!=null)return false;
  switch(m.Msg){
   case 0x84:
    int hit=HeaderHit(PointToClient(new Point(unchecked((int)m.LParam.ToInt64()))));
    if(hit==0)return false;
    m.Result=(IntPtr)hit;return true;
   case 0xA0:
    bool over=m.WParam==(IntPtr)HTMAXBUTTON;
    sizeKey.State(over,false);
    if(over){
     var tracking=new MouseTracking{Size=Marshal.SizeOf(typeof(MouseTracking)),Flags=0x12,Window=m.HWnd};
     TrackMouseEvent(ref tracking);
    }
    break;
   case 0x2A2:sizeKey.State(false,false);break;
   case 0xA1:case 0xA3:
    if(m.WParam!=(IntPtr)HTMAXBUTTON)return false;
    sizePressed=true;Capture=true;sizeKey.State(true,true);return true;
   case 0x200:case 0x202:
    if(!sizePressed)return false;
    bool inside=sizeKey.Bounds.Contains(new Point(unchecked((int)m.LParam.ToInt64())));
    if(m.Msg==0x200)sizeKey.State(inside,inside);
    else{
     sizePressed=false;Capture=false;sizeKey.State(false,false);
     if(inside)sizeKey.PerformClick();
    }
    return true;
   case 0x215:case 0x1F:
    if(sizePressed){sizePressed=false;sizeKey.State(false,false);}
    break;
  }
  return false;
 }
}
