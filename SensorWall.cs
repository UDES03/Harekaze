using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Linq;
using System.Management;
using System.Threading.Tasks;
using System.Diagnostics;

partial class Harekaze {
 sealed class WallData {
  public bool SystemIo;
  public double[] Threads=new double[0];
  public double MHz=-1,Read=-1,Write=-1,Down=-1,Up=-1,Commit=-1,MemoryClock=-1,Controller=-1;
 }
 sealed class WallSampler:IDisposable {
  [StructLayout(LayoutKind.Explicit,Size=16)]struct Result {
   [FieldOffset(0)]public uint status;
   [FieldOffset(8)]public double value;
  }
  [DllImport("pdh.dll")]static extern uint PdhOpenQueryW(IntPtr path,IntPtr user,out IntPtr query);
  [DllImport("pdh.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern uint PdhAddEnglishCounterW(IntPtr query,string path,IntPtr user,out IntPtr counter);
  [DllImport("pdh.dll")]static extern uint PdhCollectQueryData(IntPtr query);
  [DllImport("pdh.dll")]static extern uint PdhGetFormattedCounterValue(IntPtr counter,uint format,IntPtr type,out Result value);
  [DllImport("pdh.dll")]static extern uint PdhCloseQuery(IntPtr query);
  IntPtr query,read,write,freq;
  IntPtr[] threads;
  LinkSnapshot last;
  readonly object gate=new object();
  bool closed,initialized;
  IntPtr Add(string path){
   IntPtr c;return PdhAddEnglishCounterW(query,path,IntPtr.Zero,out c)==0?c:IntPtr.Zero;
  }
  static double Get(IntPtr c){
   Result r;
   return c!=IntPtr.Zero&&PdhGetFormattedCounterValue(c,0x200,IntPtr.Zero,out r)==0&&r.status<=1&&r.value>=0?r.value:-1;
  }

  // Win64: system processor times, system I/O totals and processor power information.
  [DllImport("ntdll.dll")]static extern int NtQuerySystemInformation(int info,[Out] byte[] buffer,int size,out int returned);
  [DllImport("powrprof.dll")]static extern int CallNtPowerInformation(int level,IntPtr input,int inputSize,[Out] uint[] output,int outputSize);
  readonly byte[] times=new byte[48*256],io=new byte[4096];
  long[] previous;
  long readTotal,writeTotal,stamp;
  void Fallback(WallData d){
   int bytes;
   if((d.Threads.Length==0||d.Threads.All(t=>t<0))&&NtQuerySystemInformation(8,times,times.Length,out bytes)==0&&bytes>0&&bytes<=times.Length&&bytes%48==0){
    int count=bytes/48;
    var next=new long[count*2];d.Threads=new double[count];
    for(int n=0;n<count;n++){
     int offset=n*48;
     long idle=next[2*n]=BitConverter.ToInt64(times,offset);
     long total=next[2*n+1]=BitConverter.ToInt64(times,offset+8)+BitConverter.ToInt64(times,offset+16);
     d.Threads[n]=-1;
     if(previous!=null&&previous.Length==next.Length&&total>previous[2*n+1])
      d.Threads[n]=Math.Max(0,Math.Min(100,100-100d*(idle-previous[2*n])/(total-previous[2*n+1])));
    }
    previous=next;
   }
   if(d.MHz<=0){
    var clocks=new uint[6*Environment.ProcessorCount];
    if(CallNtPowerInformation(11,IntPtr.Zero,0,clocks,clocks.Length*4)==0&&clocks[2]>0)d.MHz=clocks[2];
   }
   if((d.Read<0||d.Write<0)&&NtQuerySystemInformation(2,io,io.Length,out bytes)==0&&bytes>=32){
    long now=Stopwatch.GetTimestamp(),reads=BitConverter.ToInt64(io,8),writes=BitConverter.ToInt64(io,16);
    d.SystemIo=true;
    if(stamp!=0&&now>stamp){
     double factor=Stopwatch.Frequency/1048576d/(now-stamp);
     d.Read=(reads-readTotal)*factor;d.Write=(writes-writeTotal)*factor;
    }
    readTotal=reads;writeTotal=writes;stamp=now;
   }
  }
  public void Sample(WallData data){
   lock(gate){
    if(closed)return;
    try{
     if(!initialized){
      initialized=true;
      if(PdhOpenQueryW(IntPtr.Zero,IntPtr.Zero,out query)==0){
       read=Add(@"\PhysicalDisk(_Total)\Disk Read Bytes/sec");
       write=Add(@"\PhysicalDisk(_Total)\Disk Write Bytes/sec");
       freq=Add(@"\Processor Information(_Total)\Processor Frequency");
       threads=Enumerable.Range(0,Math.Min(Environment.ProcessorCount,64)).Select(n=>Add(@"\Processor("+n+@")\% Processor Time")).ToArray();
      }
     }
     if(query!=IntPtr.Zero&&threads!=null&&PdhCollectQueryData(query)==0){
      data.Read=Get(read)/1048576;data.Write=Get(write)/1048576;data.MHz=Get(freq);
      data.Threads=threads.Select(Get).ToArray();
     }
    }catch(EntryPointNotFoundException){}catch(DllNotFoundException){}
    try{Fallback(data);}catch(EntryPointNotFoundException){}catch(DllNotFoundException){}
    var link=Link();
    if(last!=null&&last.Id!=""&&last.Id==link.Id&&link.Time>last.Time){
     double factor=8d*Stopwatch.Frequency/(link.Time-last.Time)/1000000;
     data.Down=(link.Down-last.Down)*factor;data.Up=(link.Up-last.Up)*factor;
    }
    last=link;
   }
  }
  public void Dispose(){lock(gate){closed=true;if(query!=IntPtr.Zero)PdhCloseQuery(query);query=IntPtr.Zero;}}
 }
 sealed class Package {
  public double Watts=-1,Temp=-1;
  public static Package Read(){
   var p=new Package();
   try{
    using(var q=new ManagementObjectSearcher(@"root\LibreHardwareMonitor","SELECT Identifier,Name,Value,SensorType FROM Sensor WHERE SensorType='Temperature' OR SensorType='Power'")){
     q.Options.Timeout=TimeSpan.FromSeconds(2);
     using(var rows=q.Get())foreach(ManagementObject row in rows)using(row){
      string id=Convert.ToString(row["Identifier"]),name=Convert.ToString(row["Name"]);
      if(!id.StartsWith("/amdcpu/0/")&&!id.StartsWith("/intelcpu/0/"))continue;
      if(row["Value"]==null)continue;
      if(name!="Package"&&name!="CPU Package"&&name!="Core (Tctl/Tdie)"&&name!="CPU (Tctl/Tdie)")continue;
      if((string)row["SensorType"]=="Power")p.Watts=Convert.ToDouble(row["Value"]);
      else p.Temp=Convert.ToDouble(row["Value"]);
     }
    }
   }catch(Exception){return new Package();}
   return p;
  }
 }
 SensorWall wall;
 FormBorderStyle overviewFrame;
 void RefitWallFrame(){
  var outer=Bounds;
  if(wall!=null)overviewFrame=FormBorderStyle;
  FormBorderStyle=wall==null?overviewFrame:FormBorderStyle.None;
  if(WindowState==FormWindowState.Normal)Bounds=outer;
 }
 int WallHit(Point p){
  if(wall==null||wall.Expanded||!ClientRectangle.Contains(p))return 0;
  if(WindowState==FormWindowState.Normal){
   int edge=Px(5);
   bool left=p.X<edge,right=p.X>=ClientSize.Width-edge;
   if(p.Y<edge)return left?13:right?14:12;
   if(p.Y>=ClientSize.Height-edge)return left?16:right?17:15;
   if(left||right)return left?10:11;
  }
  return p.Y<wall.DragHeight?2:0;
 }
 bool WallFrameMessage(ref Message m){
  // WINDOWPOS.flags follows two handles and four 32-bit coordinates.
  // Preserve pixels on plain moves, never across a client resize or caption change.
  if(m.Msg==0x46&&m.LParam!=IntPtr.Zero){
   int offset=2*IntPtr.Size+16;
   int flags=Marshal.ReadInt32(m.LParam,offset);
   const int noSize=1,frameChanged=0x20,noCopyBits=0x100;
   if((flags&frameChanged)!=0||(flags&noSize)==0)
    Marshal.WriteInt32(m.LParam,offset,flags|noCopyBits);
  }
  if(m.Msg!=0x84||wall==null)return false;
  int hit=WallHit(PointToClient(new Point(unchecked((int)m.LParam.ToInt64()))));
  if(hit==0)return false;
  m.Result=(IntPtr)hit;return true;
 }
 readonly Button wallButton=new SoftButton();
 void SetupWall(){
  Place(monitor,wallButton,720,197,115,32,AnchorStyles.Right|AnchorStyles.Top);
  hints.SetToolTip(wallButton,"F11   ·   Right-click for fullscreen on another display");
  StyleButton(wallButton,"Sensor Wall",panel);
  wallButton.Click+=delegate{OpenWall();};
  wallButton.MouseUp+=delegate(object sender,MouseEventArgs e){
   if(e.Button!=MouseButtons.Right)return;
   var menu=new ContextMenuStrip();ThemeMenu(menu);
   foreach(var screen in Screen.AllScreens){
    var target=screen;
    menu.Items.Add(UiStrings.Get("Fullscreen on ")+screen.DeviceName.Split('\\').Last()+(screen.Primary?"   ·   "+UiStrings.Get("Primary"):""),null,delegate{OpenWall();wall.ExpandTo(target.Bounds);});
   }
   menu.Closed+=delegate{BeginInvoke((Action)menu.Dispose);};
   menu.Show(wallButton,0,wallButton.Height);
  };
  Disposed+=delegate{if(wall!=null)wall.Dispose();};
 }
 void OpenWall(){
  if(wall!=null)return;
  bool paused=!running;
  var view=new SensorWall(this);
  var shown=Controls.Cast<Control>().Where(c=>c.Visible).ToArray();
  wall=view;
  view.FormClosed+=delegate{
   wall=null;
   if(IsDisposed||Disposing)return;
   RefitWallFrame();
   SuspendLayout();
   foreach(var c in shown)if(!c.IsDisposed)c.Visible=true;
   ResumeLayout(true);
   if(!Visible)Show();
   Activate();wallButton.Focus();
   Refresh();
   if(paused)Sampling(false);else SyncSensors();
  };
  RefitWallFrame();
  SuspendLayout();
  foreach(var c in shown)c.Visible=false;
  Controls.Add(view);view.BringToFront();view.Show();
  ResumeLayout(true);view.Focus();
  if(paused)Sampling(true);else{SyncSensors();if(!busy)Poll();}
 }
 sealed class SensorWall:Form {
  readonly Harekaze app;
  public readonly WallSampler sampler=new WallSampler();
  readonly WallAction back=new WallAction(),expand=new WallAction();
  readonly ToolTip actions=new ToolTip();
  Form screenHost;
  public bool Expanded{get{return screenHost!=null;}}
  Package package=new Package();
  bool pending,disabled;
  sealed class WallAction:InteractiveButton {
   public bool IsBack,Inward;
   public WallAction(){
    FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
    Cursor=Cursors.Hand;DoubleBuffered=true;
   }
   protected override void OnPaint(PaintEventArgs e){
    var g=e.Graphics;g.Clear(bg);g.SmoothingMode=SmoothingMode.AntiAlias;
    bool hot=hover||Focused&&ShowFocusCues;
    var area=new Rectangle(1,1,Width-3,Height-3);
    int radius=daylight?Width/3:Width/5;
    if(glass)GlassFace(g,area,mint,true,hot);
    else if(daylight)DayCard(g,area,false,false,radius);
    else using(var fill=new SolidBrush(panel))Card(g,fill,area,radius);
    HighlightFace(g,radius);
    g.ScaleTransform(Width/40f,Height/40f);

    using(var pen=new Pen(glass&&hot?bg:hot?textInk:mint,daylight?2.6f:2.2f)){
     pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
     if(IsBack){
      g.DrawLines(pen,new[]{new Point(18,11),new Point(9,20),new Point(18,29)});
      g.DrawLine(pen,10,20,30,20);
     }else{
      g.TranslateTransform(20,20);
      for(int i=0;i<4;i++){
       int a=Inward?4:10,b=Inward?11:3;
       g.DrawLines(pen,new[]{new Point(a,-b),new Point(a,-a),new Point(b,-a)});
       g.DrawLine(pen,Inward?5:9,Inward?-5:-9,Inward?11:4,Inward?-11:-4);
       g.RotateTransform(90);
      }
     }
    }
   }
  }
  public SensorWall(Harekaze owner){
   app=owner;BackColor=bg;DoubleBuffered=true;ResizeRedraw=true;
   TopLevel=false;FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;Dock=DockStyle.Fill;
   back.IsBack=true;back.AccessibleName=UiStrings.Get("Back to Overview");
   actions.SetToolTip(back,back.AccessibleName);
   back.Click+=delegate{Close();};expand.Click+=delegate{ToggleSize();};
   Controls.Add(back);Controls.Add(expand);SetAction();
   Resize+=delegate{Fit();};Fit();
   Disposed+=delegate{actions.Dispose();graphs.Dispose();threads.Dispose();tiles.Dispose();Task.Run(()=>sampler.Dispose());};
  }
  void SetAction(){
   expand.Inward=Expanded;
   expand.AccessibleName=UiStrings.Get(Expanded?"Restore window":"Fullscreen");
   actions.SetToolTip(expand,expand.AccessibleName+"   F"+app.prefs.WallFn);expand.Invalidate();
  }
  void Fit(){
   int size=Math.Max(26,Math.Min(Px(30),ClientSize.Height/20));
   int gap=Math.Max(6,size/5);
   expand.SetBounds(ClientSize.Width-size-gap*2,gap,size,size);
   back.SetBounds(expand.Left-size-gap,gap,size,size);
  }
  public int DragHeight{get{return back.Bottom+4;}}
  protected override void WndProc(ref Message m){
   if(m.Msg==0x84&&!Expanded&&back!=null&&expand!=null){
    var p=PointToClient(new Point(unchecked((int)m.LParam.ToInt64())));
    if(app!=null&&app.WallHit(p)!=0&&!back.Bounds.Contains(p)&&!expand.Bounds.Contains(p)){
     m.Result=(IntPtr)(-1);return;
    }
   }
   base.WndProc(ref m);
  }
  public void ToggleSize(){
   if(Expanded)RestoreSize();
   else ExpandTo(app.testing?new Rectangle(-30000,-30000,1920,1080):Screen.FromControl(app).Bounds);
  }
  public void ExpandTo(Rectangle bounds){
   if(Expanded)return;
   var host=screenHost=new Form{Text="Harekaze",Icon=app.Icon,BackColor=bg,FormBorderStyle=FormBorderStyle.None,
    StartPosition=FormStartPosition.Manual,AutoScaleMode=AutoScaleMode.None,ShowInTaskbar=!app.testing,Bounds=bounds,KeyPreview=true};
   host.KeyDown+=delegate(object sender,KeyEventArgs e){
    if(e.KeyData==FunctionKey(app.prefs.WallFn)||e.KeyData==Keys.Escape){e.SuppressKeyPress=true;RestoreSize();}
   };
   host.FormClosing+=delegate(object sender,FormClosingEventArgs e){
    if(host==screenHost&&e.CloseReason==CloseReason.UserClosing){
     e.Cancel=true;host.BeginInvoke((Action)RestoreSize);
    }
   };
   host.Controls.Add(this);SetAction();host.Show();app.Hide();Focus();
  }
  public void RestoreSize(){
   if(!Expanded)return;
   var host=screenHost;screenHost=null;
   app.Controls.Add(this);BringToFront();SetAction();app.Show();host.Dispose();app.Activate();Focus();
  }
  public void DisplayChanged(){
   if(Expanded)screenHost.Bounds=Screen.FromRectangle(screenHost.Bounds).Bounds;
  }
  protected override void OnFormClosing(FormClosingEventArgs e){
   if(Expanded)RestoreSize();
   base.OnFormClosing(e);
  }
  protected override bool ProcessCmdKey(ref Message m,Keys k){
   if(k==FunctionKey(app.prefs.WallFn)){ToggleSize();return true;}
   if(k==Keys.Escape){if(Expanded)RestoreSize();else Close();return true;}
   return base.ProcessCmdKey(ref m,k);
  }
  public async void UpdateReadings(){
   Invalidate();
   if(disabled||pending)return;
   pending=true;
   var result=await Task.Run(()=>Package.Read());
   pending=false;
   if(IsDisposed)return;
   package=result;disabled=result.Temp<0&&result.Watts<0;Invalidate();
  }
  static string Num(double v,string unit,int decimals=0){
   if(v<0||double.IsNaN(v)||double.IsInfinity(v))return "—";
   return v.ToString("F"+decimals)+unit;
  }
  static void LabelAt(Graphics g,string s,Font f,Color ink,Rectangle rect,bool right=false){
   TextRenderer.DrawText(g,UiStrings.Get(s),f,rect,ink,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|(right?TextFormatFlags.Right:0));
  }

  static double Metric(Reading r,int i){
   switch(i){
    case 1:return r.Ram;
    case 4:return r.Temp;
    case 5:return r.Watts;
    case 6:return r.Clock;
    case 7:return r.Fan;
    case 8:return r.Vram;
   }
   var d=r.Extra;if(d==null)return -1;
   switch(i){
    case 0:return d.MHz;
    case 9:return d.MemoryClock;
    case 10:return d.Controller;
    case 12:return d.Read;
    case 13:return d.Write;
    case 14:return d.Down;
    case 15:return d.Up;
    default:return -1;
   }
  }
  void Trend(Graphics g,int i,Rectangle box,Color tone){
   var samples=app.points;
   int end=samples.Count-1;
   if(end<1||Metric(samples[end],i)<0)return;
   int first=end;double high=1;
   for(;first>=0&&end-first<32;first--){
    double v=Metric(samples[first],i);
    if(v<0||(i==12||i==13)&&samples[first].Extra.SystemIo!=samples[end].Extra.SystemIo)break;
    high=Math.Max(high,v);
   }
   first++;
   if(first==end)return;
   using(var line=new Pen(Tint(panel,tone,76),Math.Max(1.4f,box.Height/23f))){
    PointF prior=PointF.Empty;
    for(int n=first;n<=end;n++){
     var pos=new PointF(box.X+box.Width*(n-first)/(float)(end-first),box.Bottom-(float)(Metric(samples[n],i)/high)*box.Height);
     if(n>first)g.DrawLine(line,prior,pos);
     prior=pos;
    }
   }
  }
  // Reuse one background per tile size across readings.
  sealed class WallTile:IDisposable{
   Bitmap image;
   Color baseTone,accent;
   int curve;
   public void Draw(Graphics g,Brush fill,Rectangle r,int radius,bool flower){
    if(!glass&&!daylight){Card(g,fill,r,radius);return;}
    if(image==null||image.Size!=r.Size||baseTone!=bg||accent!=mint||curve!=radius){
     Dispose();
     image=new Bitmap(r.Width,r.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
     baseTone=bg;accent=mint;curve=radius;
     using(var canvas=Graphics.FromImage(image)){
      var bounds=new Rectangle(1,1,r.Width-3,r.Height-3);
      if(glass)Pane(canvas,bounds,panel,false,radius);
      else DayCard(canvas,bounds,false,flower,radius);
     }
    }
    g.DrawImageUnscaled(image,r.Location);
   }
   public void Dispose(){if(image!=null)image.Dispose();image=null;}
  }
  readonly WallTile graphs=new WallTile(),threads=new WallTile(),tiles=new WallTile();
  static Font Face(float size){return new Font("Segoe UI Semibold",Math.Max(10,size),FontStyle.Regular,GraphicsUnit.Pixel);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(bg);g.SmoothingMode=SmoothingMode.AntiAlias;
   int w=ClientSize.Width,h=ClientSize.Height;if(w<360||h<360)return;
   bool tall=w<h;
   int cols=tall?2:4,gap=Math.Max(6,Math.Min(w,h)/70),x=gap*2,wide=w-4*gap;
   int top=Math.Max(back.Bottom+4,gap*4),hero=(int)(h*(tall?.135:.235)),band=Math.Max(42,h/11);
   int start=top+hero+band+gap*2,rows=16/cols;
   int cell=(wide-(cols-1)*gap)/cols,row=(h-start-(rows+1)*gap)/rows;
   var r=app.points.LastOrDefault()??new Reading();var d=r.Extra??new WallData();
   float unit=Math.Min(w/(tall?820f:1480f),h/(tall?1260f:900f));
   using(var caption=Face(16*unit))using(var title=Face(19*unit))
   using(var large=Face(Math.Min(55*unit,hero*.33f)))using(var number=Face(Math.Min(36*unit,row*.37f)))
   using(var fill=new SolidBrush(panel)){
    LabelAt(g,"H A R E K A Z E",title,mint,new Rectangle(x,0,wide/2,top));
    LabelAt(g,r.Time.ToString("HH:mm:ss"),title,app.muted,new Rectangle(w/2,0,back.Left-w/2-gap,top),true);
    for(int i=0;i<2;i++){
     int width=(wide-gap)/2,left=x+i*(width+gap);
     var tone=i==0?mint:amber;
     graphs.Draw(g,fill,new Rectangle(left,top,width,hero),gap,true);
     LabelAt(g,i==0?app.processor:r.Card,caption,app.muted,new Rectangle(left+gap,top+gap/2,width-gap*2-(daylight?40:0),hero/5));
     LabelAt(g,(i==0?"CPU   ":"GPU   ")+Num(i==0?r.Cpu:r.Gpu,"%"),large,tone,new Rectangle(left+gap,top+hero/4,width-gap*2,hero/3));
     int floor=top+hero-gap;
     using(var pen=new Pen(tone,Math.Max(1.6f,unit*2)))using(var under=new SolidBrush(Color.FromArgb(27,tone))){
      PointF? last=null;
      double seconds=Math.Max(1,app.points.Count==0?0:(r.Time-app.points[0].Time).TotalSeconds);
      foreach(var sample in app.points){
       double value=i==0?sample.Cpu:sample.Gpu;if(value<0){last=null;continue;}
       float px=left+width-gap-(float)((r.Time-sample.Time).TotalSeconds/seconds*(width-2*gap));
       var p=new PointF(px,floor-(float)value*hero*.0033f);
       if(last.HasValue){
        g.FillPolygon(under,new[]{last.Value,p,new PointF(p.X,floor),new PointF(last.Value.X,floor)});
        g.DrawLine(pen,last.Value,p);
       }else g.DrawEllipse(pen,p.X-1,p.Y-1,2,2);
       last=p;
      }
     }
    }
    int y=top+hero+gap;
    threads.Draw(g,fill,new Rectangle(x,y,wide,band),gap,false);
    int count=d.Threads.Length;
    if(count==0)LabelAt(g,"CPU threads   —",caption,app.muted,new Rectangle(x+gap,y,wide-gap*2,band));
    for(int i=0;i<count;i++){
     int slot=(wide-gap*2)/count,left=x+gap+slot*i;
     double v=d.Threads[i];
     if(slot>caption.Size*3.7)LabelAt(g,"T"+(i+1),caption,app.muted,new Rectangle(left,y,slot,band*2/3));
     if(slot>caption.Size*5.1)LabelAt(g,Num(v,"%"),caption,textInk,new Rectangle(left,y,slot-gap,band*2/3),true);
     int bw=Math.Max(1,slot-Math.Min(slot/4,gap));
     int by=y+band*2/3,bh=Math.Max(4,band/10);
     if(slot<=caption.Size*3.7){
      int height=band*2/3;by=y+band/6;
      using(var track=new SolidBrush(Tint(panel,mint,14)))g.FillRectangle(track,left,by,bw,height);
      int level=(int)(height*Math.Max(0,Math.Min(1,v/100)));
      using(var ink=new SolidBrush(mint))g.FillRectangle(ink,left,by+height-level,bw,level);
      continue;
     }
     using(var track=new SolidBrush(Tint(panel,mint,16)))g.FillRectangle(track,left,by,bw,bh);
     if(v>0)using(var b=new SolidBrush(mint))g.FillRectangle(b,left,by,(float)(bw*Math.Min(v,100)/100),bh);
    }
    string[] names={"CPU clock","Memory used","Memory available","System commit",
     "GPU temperature","Board power","Graphics clock","Fan speed",
     "Video memory","Memory clock","Memory controller","Power limit",
     d.SystemIo?"System I/O read":"Disk read",d.SystemIo?"System I/O write":"Disk write","Download","Upload"};
    string[] values={Num(d.MHz," MHz"),Num(r.Ram," GiB",1),Num(r.Total>0?r.Total-r.Ram:-1," GiB",1),Num(d.Commit," GiB",1),
     Num(r.Temp," °C"),Num(r.Watts," W",1),Num(r.Clock," MHz"),Num(r.Fan,"%"),
     Num(r.Vram," GiB",1),Num(d.MemoryClock," MHz"),Num(d.Controller,"%"),Num(r.Limit," W"),
     Num(d.Read," MiB/s",1),Num(d.Write," MiB/s",1),Num(d.Down," Mbps",2),Num(d.Up," Mbps",2)};
    if(package.Temp>=0){names[2]="CPU temperature";values[2]=Num(package.Temp," °C");}
    if(package.Watts>=0){names[3]="CPU package";values[3]=Num(package.Watts," W",1);}
    for(int i=0;i<16;i++){
     int left=x+i%cols*(cell+gap),ty=start+i/cols*(row+gap);
     tiles.Draw(g,fill,new Rectangle(left,ty,cell,row),gap,true);
     LabelAt(g,names[i],caption,app.muted,new Rectangle(left+gap,ty+row/12,cell-gap*2-(daylight?32:0),row/3));
     Color ink=values[i]=="—"?app.muted:i==4&&r.Temp>=85?amber:i>=12?mint:textInk;
     LabelAt(g,values[i],number,ink,new Rectangle(left+gap,ty+row*4/10,cell-gap*2,row/2));
     if(TextRenderer.MeasureText(values[i],number).Width+2*gap<cell*.68)
      Trend(g,i,new Rectangle(left+cell*7/10,ty+row*56/100,cell*3/10-gap,row/4),i>=4&&i<12?amber:mint);
    }
   }
  }
  public void SyncColors(){BackColor=back.BackColor=expand.BackColor=bg;Invalidate();}
  public void Return(){back.PerformClick();}
  public void ClickSize(){expand.PerformClick();}
 }

 void TestWallReturn(){
  // Offscreen windows may receive no WM_PAINT. Verify invalidation and render explicitly.
  bool requested=false;
  InvalidateEventHandler probe=delegate(object sender,InvalidateEventArgs e){
   if(wall==null&&e.InvalidRect.Contains(new Rectangle(0,0,ClientSize.Width,Px(70))))requested=true;
  };
  Invalidated+=probe;
  try{wall.Return();}finally{Invalidated-=probe;}
  CheckHeader();
  if(!requested)throw new Exception("Missing header invalidation on return");
  using(var shot=new Bitmap(Width,Height)){
   DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));
   var origin=PointToScreen(Point.Empty);origin.Offset(-Left,-Top);
   for(int y=0;y<Px(10);y++)for(int x=Px(28);x<ClientSize.Width-Px(28);x++)
    if(shot.GetPixel(origin.X+x,origin.Y+y).ToArgb()!=bg.ToArgb())throw new Exception("Unexpected header pixel "+x+","+y);
   shot.Save("test-data/restored-header.png");
  }
 }
 void TestWall(){
  var before=Bounds;var originalClient=ClientSize;
  if(monitor.GetChildAtPoint(new Point(wallButton.Left+5,wallButton.Top+5))!=wallButton)throw new Exception("Wall button");
  if(wallButton.Right>=reset.Left||wallButton.Top!=reset.Top||wallButton.Height!=reset.Height)throw new Exception("Chart toolbar layout");
  wallButton.PerformClick();
  if(!Visible||wall==null||wall.Parent!=this||wall.ClientSize!=ClientSize||Bounds!=before)throw new Exception("Windowed entry");
  if(FormBorderStyle!=FormBorderStyle.None||ClientSize!=Size||WallHit(new Point(40,15))!=2||WallHit(new Point(1,1))!=13)throw new Exception("Wall caption still visible");
  wall.ClickSize();
  if(Visible||!wall.Visible||!timer.Enabled||wall.FormBorderStyle!=FormBorderStyle.None)throw new Exception("Wall entry");
  var watch=Stopwatch.StartNew();
  while(watch.ElapsedMilliseconds<11000&&(points.Last().Extra==null||points.Last().Extra.Threads.Length==0||points.Last().Extra.Threads[0]<0)){
   Application.DoEvents();System.Threading.Thread.Sleep(25);
  }
  var d=points.Last().Extra;
  if(d==null||d.Commit<0||d.Threads.Any(t=>t>100))throw new Exception("Wall sample");
  System.IO.File.WriteAllText("test-data/wall-data.txt",string.Join(" ",d.Threads)+" MHz "+d.MHz+" commit "+d.Commit+" disk "+d.Read+" network "+d.Down+" mem clock "+d.MemoryClock);
  foreach(var size in new[]{new Size(1920,1080),new Size(1080,1920),new Size(2560,1440),new Size(1280,720)}){
   wall.Parent.ClientSize=size;
   using(var img=new Bitmap(size.Width,size.Height)){
    wall.DrawToBitmap(img,new Rectangle(Point.Empty,size));
    img.Save("test-data/wall-"+size.Width+".png");
   }
  }
  var savedStyle=prefs;
  try{
   foreach(bool light in new[]{true,false})for(int i=0;i<4;i++){
    SetPreferences(new Preferences{Light=light,Aero=!light,Accent=i});
    wall.SyncColors();
    if(light&&amber!=Color.FromArgb(190,36,105))throw new Exception("Sakura secondary colour");
    using(var img=new Bitmap(wall.Width,wall.Height)){
     wall.DrawToBitmap(img,new Rectangle(Point.Empty,img.Size));
     if(img.GetPixel(105,94)==img.GetPixel(105,170))throw new Exception("Flat wall");
     img.Save("test-data/wall-"+(light?"sakura":"aero")+i+".png");
    }
   }
  }finally{SetPreferences(savedStyle);}
  wall.ClickSize();
  if(!Visible||wall.Parent!=this||wall.ClientSize!=ClientSize||Bounds!=before)throw new Exception("Wall restore");
  using(var img=new Bitmap(Width,Height)){
   DrawToBitmap(img,new Rectangle(Point.Empty,img.Size));
   img.Save("test-data/wall-window.png");
  }
  TestWallReturn();
  if(FormBorderStyle!=overviewFrame||ClientSize!=originalClient||wall!=null||!Visible||!monitor.Visible||!overview.Visible||!wallButton.Visible||Bounds!=before||!running)throw new Exception("Wall return");
  Sampling(false);
  OpenWall();
  wall.ToggleSize();
  if(!running||!timer.Enabled)throw new Exception("Wall from pause");
  TestWallReturn();
  if(running||!Visible||Bounds!=before)throw new Exception("Wall pause restore");
  Sampling(true);
 }
}
