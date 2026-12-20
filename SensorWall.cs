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
  public double ReadOps=-1,WriteOps=-1;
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
  IntPtr query,read,write,freq,reads,writes;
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
  uint priorReads,priorWrites;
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
    d.ReadOps=d.WriteOps=d.Read=d.Write=-1;
    if(stamp!=0&&now>stamp){
     double factor=Stopwatch.Frequency/1048576d/(now-stamp);
     d.Read=(reads-readTotal)*factor;d.Write=(writes-writeTotal)*factor;
    }
    if(bytes>=40){
     uint rc=BitConverter.ToUInt32(io,32),wc=BitConverter.ToUInt32(io,36);
     if(stamp!=0&&now>stamp){
      double rate=Stopwatch.Frequency/(double)(now-stamp);
      d.ReadOps=unchecked(rc-priorReads)*rate;d.WriteOps=unchecked(wc-priorWrites)*rate;
     }
     priorReads=rc;priorWrites=wc;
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
       reads=Add(@"\PhysicalDisk(_Total)\Disk Reads/sec");
       writes=Add(@"\PhysicalDisk(_Total)\Disk Writes/sec");
       read=Add(@"\PhysicalDisk(_Total)\Disk Read Bytes/sec");
       write=Add(@"\PhysicalDisk(_Total)\Disk Write Bytes/sec");
       freq=Add(@"\Processor Information(_Total)\Processor Frequency");
       threads=Enumerable.Range(0,Math.Min(Environment.ProcessorCount,64)).Select(n=>Add(@"\Processor("+n+@")\% Processor Time")).ToArray();
      }
     }
     if(query!=IntPtr.Zero&&threads!=null&&PdhCollectQueryData(query)==0){
      data.ReadOps=Get(reads);data.WriteOps=Get(writes);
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
  hints.SetToolTip(wallButton,"F11   |   Right-click for fullscreen on another display");
  StyleButton(wallButton,"Sensor Wall",panel);
  wallButton.Click+=delegate{OpenWall();};
  wallButton.MouseUp+=delegate(object sender,MouseEventArgs e){
   if(e.Button!=MouseButtons.Right)return;
   var menu=new ContextMenuStrip();ThemeMenu(menu);
   foreach(var screen in Screen.AllScreens){
    var target=screen;
    menu.Items.Add(UiStrings.Get("Fullscreen on ")+screen.DeviceName.Split('\\').Last()+(screen.Primary?"   |   "+UiStrings.Get("Primary"):""),null,delegate{OpenWall();wall.ExpandTo(target.Bounds);});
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
   SuspendLayout();
   foreach(var c in shown)if(!c.IsDisposed)c.Visible=true;
   ResumeLayout(true);
   if(!Visible)Show();
   Activate();wallButton.Focus();
   Refresh();
   SyncHealth();if(paused)Sampling(false);else SyncSensors();
  };
  SuspendLayout();
  foreach(var c in shown)c.Visible=false;
  Controls.Add(view);view.BringToFront();view.Show();
  ResumeLayout(true);view.Focus();SyncHealth();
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
   public bool IsBack,Inward,IsLayout;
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
     if(IsLayout){
      for(int i=0;i<3;i++){
       int y=12+i*8,x=i==1?24:16;
       g.DrawLine(pen,10,y,x-3,y);g.DrawLine(pen,x+3,y,30,y);
       g.DrawEllipse(pen,x-3,y-3,6,6);
      }
     }else if(IsBack){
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
    var wall=Parent as SensorWall;
    if(wall!=null&&wall.dimmed){g.ResetTransform();Shade(g,ClientRectangle);}
   }
  }
  readonly WallAction layout=new WallAction{IsLayout=true};
  readonly ContextMenuStrip menu=new ContextMenuStrip();
  readonly Stopwatch idle=Stopwatch.StartNew();
  Point shift;
  bool dimmed;
  static readonly string[] groups={"CPU and memory","GPU and cooling","VRAM and latency","Storage and network"};
  static readonly Point[] path={Point.Empty,new Point(2,-2),new Point(-1,-3),new Point(-3,1),new Point(1,3),new Point(3,1),new Point(-2,2)};
  void Wake(){
   idle.Restart();
   if(dimmed){dimmed=false;Invalidate(true);}
  }
  void RefreshProtection(){ApplyProtection(idle.Elapsed.TotalMinutes,DateTime.UtcNow.Ticks/TimeSpan.TicksPerMinute/2);}
  void ApplyProtection(double inactive,long phase){
   var p=app.prefs;
   bool dim=p.WallDimMinutes>0&&!menu.Visible&&inactive>=p.WallDimMinutes;
   var offset=p.WallShift?path[phase%path.Length]:Point.Empty;
   if(shift!=offset){shift=offset;Fit();}
   if(dimmed!=dim){dimmed=dim;Invalidate(true);}
  }
  static void Shade(Graphics g,Rectangle area){
   using(var shade=new SolidBrush(Color.FromArgb(115,Color.Black)))g.FillRectangle(shade,area);
  }
  void SaveWall(Action<Preferences> change){
   var p=app.prefs;
   int rows=p.WallRows,minutes=p.WallDimMinutes;
   bool hide=p.HideThreads,move=p.WallShift;
   change(p);
   try{if(!app.testing)WritePrefs(p);}
   catch(Exception){
    p.WallRows=rows;p.WallDimMinutes=minutes;p.HideThreads=hide;p.WallShift=move;
    MessageBox.Show(this,UiStrings.Get("Could not save preferences"),"Harekaze");
   }
   if(((rows^p.WallRows)&4)!=0)app.SyncHealth();
   Wake();RefreshProtection();Invalidate(true);
  }
  ToolStripMenuItem Choice(string name,bool selected,Action<Preferences> change){
   var item=new ToolStripMenuItem(UiStrings.Get(name)){Checked=selected};
   item.Click+=delegate{SaveWall(change);};
   menu.Items.Add(item);return item;
  }
  void BuildLayoutMenu(){
   while(menu.Items.Count>0)menu.Items[0].Dispose();
   var p=app.prefs;
   Choice("Full dashboard",p.WallRows==15&&!p.HideThreads,v=>{v.WallRows=15;v.HideThreads=false;});
   Choice("Gaming focus",p.WallRows==6&&p.HideThreads,v=>{v.WallRows=6;v.HideThreads=true;});
   Choice("Storage and network focus",p.WallRows==12&&p.HideThreads,v=>{v.WallRows=12;v.HideThreads=true;});
   menu.Items.Add(new ToolStripSeparator());
   Choice("CPU threads",!p.HideThreads,v=>v.HideThreads=!v.HideThreads);
   for(int i=0;i<groups.Length;i++){
    int bit=1<<i;
    Choice(groups[i],(p.WallRows&bit)!=0,v=>v.WallRows^=bit).Enabled=p.WallRows!=bit;
   }
   menu.Items.Add(new ToolStripSeparator());
   Choice("Pixel shift",p.WallShift,v=>v.WallShift=!v.WallShift);
   Choice("Dim after 5 minutes",p.WallDimMinutes==5,v=>v.WallDimMinutes=v.WallDimMinutes==5?0:5);
   Choice("Dim after 15 minutes",p.WallDimMinutes==15,v=>v.WallDimMinutes=v.WallDimMinutes==15?0:15);
  }
  public void CheckLayouts(){
   var p=app.prefs;
   int rows=p.WallRows,delay=p.WallDimMinutes;
   bool hide=p.HideThreads,move=p.WallShift;
   try{
    BuildLayoutMenu();
    menu.Items[1].PerformClick();
    if(p.WallRows!=6||!p.HideThreads)throw new Exception("Gaming layout");
    p.WallDimMinutes=5;p.WallShift=true;
    ApplyProtection(4.9,1);
    if(dimmed||shift==Point.Empty)throw new Exception("Wall movement");
    using(var shot=new Bitmap(Width,Height)){
     DrawToBitmap(shot,ClientRectangle);shot.Save("test-data/wall-gaming.png");
    }
    ApplyProtection(5,2);
    if(!dimmed)throw new Exception("Wall dim");
    Wake();
    if(dimmed)throw new Exception("Wall wake");
    menu.Items[2].PerformClick();
    if(p.WallRows!=12)throw new Exception("I/O layout");
    menu.Items[0].PerformClick();
    if(p.WallRows!=15||p.HideThreads)throw new Exception("Full layout");
    for(int mask=1;mask<=15;mask++){
     p.WallRows=mask;
     using(var shot=new Bitmap(Width,Height))DrawToBitmap(shot,ClientRectangle);
    }
   }finally{
    p.WallRows=rows;p.HideThreads=hide;p.WallShift=move;p.WallDimMinutes=delay;
    Wake();RefreshProtection();
   }
  }
  void SetupLayout(){
   ThemeMenu(menu);
   Controls.Add(layout);
   actions.SetToolTip(layout,layout.AccessibleName=UiStrings.Get("Wall layout"));
   layout.Click+=delegate{
    Wake();BuildLayoutMenu();menu.Show(layout,new Point(layout.Width,layout.Height),ToolStripDropDownDirection.BelowLeft);
   };
   menu.Closed+=delegate{Wake();};
   MouseMove+=delegate{Wake();};MouseDown+=delegate{Wake();};
   foreach(Control c in Controls)c.MouseMove+=delegate{Wake();};
   Disposed+=delegate{menu.Dispose();};
  }
  public SensorWall(Harekaze owner){
   app=owner;BackColor=bg;DoubleBuffered=true;ResizeRedraw=true;
   TopLevel=false;FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;Dock=DockStyle.Fill;
   back.IsBack=true;back.AccessibleName=UiStrings.Get("Back to Overview");
   actions.SetToolTip(back,back.AccessibleName);
   back.Click+=delegate{Close();};expand.Click+=delegate{ToggleSize();};
   Controls.Add(back);Controls.Add(expand);SetupLayout();SetAction();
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
   expand.SetBounds(ClientSize.Width-size-gap*2+shift.X,gap+shift.Y,size,size);
   back.SetBounds(expand.Left-size-gap,expand.Top,size,size);
   layout.SetBounds(back.Left-size-gap,expand.Top,size,size);
  }
  public int DragHeight{get{return back.Bottom+4;}}
  protected override void WndProc(ref Message m){
   if(m.Msg==0x84&&!Expanded&&back!=null&&expand!=null){
    var p=PointToClient(new Point(unchecked((int)m.LParam.ToInt64())));
    if(app!=null&&app.WallHit(p)!=0&&!layout.Bounds.Contains(p)&&!back.Bounds.Contains(p)&&!expand.Bounds.Contains(p)){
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
   RefreshProtection();
   Invalidate();
   if(disabled||pending)return;
   pending=true;
   var result=await Task.Run(()=>Package.Read());
   pending=false;
   if(IsDisposed)return;
   package=result;disabled=result.Temp<0&&result.Watts<0;Invalidate();
  }
  int ping=-2;
  string destination;
  long received;
  public void RecordPing(int ms,string address){
   ping=ms;destination=address;received=Stopwatch.GetTimestamp();
  }
  public string Latency(){
   if(app.healthMode==2)return UiStrings.Get("Off");
   if(destination!=app.publicTarget.ToString()||Stopwatch.GetTimestamp()-received>6*Stopwatch.Frequency)return "—";
   return ping>=0?ping+" ms":UiStrings.Get(ping==-1?"Timeout":"Error");
  }
  static string Num(double v,string unit,int decimals=0){
   if(v<0||double.IsNaN(v)||double.IsInfinity(v))return "—";
   return v.ToString("F"+decimals)+unit;
  }
  static void LabelAt(Graphics g,string s,Font f,Color ink,Rectangle rect,bool right=false){
   TextRenderer.DrawText(g,UiStrings.Get(s),f,rect,ink,TextFormatFlags.PreserveGraphicsTranslateTransform|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|(right?TextFormatFlags.Right:0));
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
  static void Centre(Graphics g,string s,Font face,Color color,Rectangle r){
   TextRenderer.DrawText(g,s,face,r,color,TextFormatFlags.PreserveGraphicsTranslateTransform|TextFormatFlags.NoPadding|TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter);
  }
  public static void Meter(Graphics g,Rectangle box,double value,double maximum,Color tone){
   if(maximum<=0||value<0)return;
   int steps=Math.Min(36,box.Width/6);
   using(var on=new SolidBrush(tone))
   using(var off=new SolidBrush(Tint(panel,tone,18))){
    for(int n=0;n<steps;n++){
     int x=box.Left+n*box.Width/steps;
     g.FillRectangle(n<Math.Round(steps*value/maximum)?on:off,x,box.Top,Math.Max(1,box.Left+(n+1)*box.Width/steps-x-2),box.Height);
    }
   }
  }
  void Instrument(Graphics g,Rectangle rect,bool cpu,Reading latest,Color tone,Font caption,Font digits,int gap){
   int diameter=Math.Min(rect.Height-4*gap,rect.Width*30/100);
   int cx=rect.Left+rect.Width/5,cy=rect.Top+rect.Height/2;
   double load=cpu?latest.Cpu:latest.Gpu;
   var dial=new Rectangle(cx-diameter/2,cy-diameter/2,diameter,diameter);
   float stroke=Math.Max(3,diameter*.047f);
   if(glass){
    // Recessed glass dial with a metal edge and a reflection under the scale.
    var bezel=Rectangle.Inflate(dial,(int)stroke,(int)stroke);
    using(var metal=new LinearGradientBrush(bezel,Color.FromArgb(165,Color.White),Color.FromArgb(100,tone),90f))
    using(var rim=new Pen(metal,Math.Max(1,stroke*.22f)))
    using(var lens=new LinearGradientBrush(bezel,Tint(bg,tone,18),Tint(bg,Color.Black,36),90f)){
     g.FillEllipse(lens,bezel);g.DrawEllipse(rim,bezel);
     var clip=g.Save();
     using(var circle=new GraphicsPath()){
      circle.AddEllipse(bezel);g.SetClip(circle,CombineMode.Intersect);
      using(var reflection=new LinearGradientBrush(bezel,Color.FromArgb(66,Color.White),Color.Transparent,90f))
       g.FillEllipse(reflection,bezel.Left-bezel.Width/4,bezel.Top-bezel.Height*2/3,bezel.Width*3/2,bezel.Height);
     }
     g.Restore(clip);
    }
   }
   using(var ring=new Pen(Tint(panel,tone,19),stroke)){
    g.DrawArc(ring,dial,135,270);
    ring.Color=tone;
    // Avoid near-zero GDI+ arcs during idle sampling.
    float sweep=(float)Math.Min(270,load*2.7);
    if(sweep>=1f)g.DrawArc(ring,dial,135,sweep);
    for(int tick=0;tick<=40;tick++){
     double a=(135+tick*6.75)*Math.PI/180;
     float u=(float)Math.Cos(a),v=(float)Math.Sin(a),radius=diameter*.5f+stroke;
     float len=stroke*(tick%4==0?1f:.45f);
     ring.Width=Math.Max(1,stroke*.19f);
     ring.Color=tick*2.5<=load?tone:Tint(panel,tone,38);
     g.DrawLine(ring,cx+u*radius,cy+v*radius,cx+u*(radius+len),cy+v*(radius+len));
    }
   }
   Centre(g,Num(load,"%"),digits,textInk,dial);
   Centre(g,cpu?"CPU":"GPU",caption,tone,new Rectangle(dial.Left,cy+diameter/5,diameter,diameter/4));
   int left=rect.Left+rect.Width*39/100,right=rect.Right-gap*2;
   int width=right-left;
   string model=UiStrings.Get(cpu?app.processor:latest.Card);
   var label=new Rectangle(left,rect.Top+gap/2,width-(daylight?gap:0),rect.Height/5);
   int needed=TextRenderer.MeasureText(model,caption).Width;
   if(needed>label.Width){
    using(var smaller=Face(caption.Size*label.Width/needed))LabelAt(g,model,smaller,textInk,label);
   }else LabelAt(g,model,caption,textInk,label);
   int bottom=rect.Bottom-rect.Height/4,depth=rect.Height*46/100;
   using(var rule=new Pen(Color.FromArgb(40,app.muted))){
    for(int j=0;j<5;j++)g.DrawLine(rule,left,bottom-depth*j/4,right,bottom-depth*j/4);
    for(int j=0;j<=6;j++)g.DrawLine(rule,left+width*j/6,bottom-depth,left+width*j/6,bottom);
   }
   double peak=-1,total=0;int count=0;
   using(var line=new Pen(tone,Math.Max(1.4f,rect.Height/100f)))
   using(var shade=new LinearGradientBrush(new Rectangle(left,bottom-depth,width,depth+1),Color.FromArgb(93,tone),Color.FromArgb(6,tone),90f))
   using(var dot=new SolidBrush(tone)){
    PointF? last=null;
    foreach(var sample in app.points){
     double age=(latest.Time-sample.Time).TotalSeconds;
     if(age>120||age<0)continue;
     double value=cpu?sample.Cpu:sample.Gpu;
     if(value<0){last=null;continue;}
     peak=Math.Max(peak,value);total+=value;count++;
     var p=new PointF(right-width*(float)(age/120),bottom-depth*(float)Math.Min(1,value/100));
     if(last.HasValue){
      g.FillPolygon(shade,new[]{last.Value,p,new PointF(p.X,bottom),new PointF(last.Value.X,bottom)});
      g.DrawLine(line,last.Value,p);
     }
     last=p;
    }
    if(last.HasValue)g.FillEllipse(dot,last.Value.X-stroke*.4f,last.Value.Y-stroke*.4f,stroke*.8f,stroke*.8f);
   }
   var footer=new Rectangle(left,bottom,width,rect.Height/5);
   LabelAt(g,UiStrings.Get("Avg")+"  "+Num(count==0?-1:total/count,"%"),caption,app.muted,footer);
   LabelAt(g,UiStrings.Get("Peak")+"  "+Num(peak,"%"),caption,tone,footer,true);
  }
  readonly WallTile graphs=new WallTile(),threads=new WallTile(),tiles=new WallTile();
  static Font Face(float size){return new Font("Segoe UI Semibold",Math.Max(10,size),FontStyle.Regular,GraphicsUnit.Pixel);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(bg);g.SmoothingMode=SmoothingMode.AntiAlias;
   int w=ClientSize.Width,h=ClientSize.Height;if(w<360||h<360)return;
   bool tall=w<h;
   int cols=tall?2:4,gap=Math.Max(6,Math.Min(w,h)/70),x=gap*2,wide=w-4*gap;
   var prefs=app.prefs;
   int groupsShown=0;
   for(int n=0;n<4;n++)if((prefs.WallRows&(1<<n))!=0)groupsShown++;
   int top=Math.Max(back.Bottom-shift.Y+4,gap*4);
   int hero=(int)(h*(tall?.15+.02*(4-groupsShown):.265+.045*(4-groupsShown)));
   int band=prefs.HideThreads?-gap:Math.Max(42,h/11);
   int start=top+hero+band+gap*2,rows=groupsShown*4/cols;
   int cell=(wide-(cols-1)*gap)/cols,row=(h-start-(rows+1)*gap)/rows;
   g.TranslateTransform(shift.X,shift.Y);
   var r=app.points.LastOrDefault()??new Reading();var d=r.Extra??new WallData();
   float unit=Math.Min(w/(tall?820f:1480f),h/(tall?1260f:900f));
   using(var caption=Face(16*unit))using(var title=Face(19*unit))
   using(var large=new Font("Consolas",Math.Max(12,Math.Min(44*unit,hero*.208f)),FontStyle.Bold,GraphicsUnit.Pixel))using(var number=new Font("Consolas",Math.Max(11,Math.Min(36*unit*Math.Min(1.2f,4f/groupsShown),row*.36f)),FontStyle.Bold,GraphicsUnit.Pixel))
   using(var fill=new SolidBrush(panel)){
    LabelAt(g,"H A R E K A Z E",title,mint,new Rectangle(x,0,wide/2,top));
    if(w>750)Centre(g,UiStrings.Get("Sensor Wall").ToUpperInvariant()+"   /   120 s",caption,app.muted,new Rectangle(x,0,wide,top));
    LabelAt(g,r.Time.ToString("HH:mm:ss"),title,app.muted,new Rectangle(w/2,0,layout.Left-shift.X-w/2-gap,top),true);
    for(int i=0;i<2;i++){
     int width=(wide-gap)/2,left=x+i*(width+gap);
     var tone=i==0?mint:amber;
     graphs.Draw(g,fill,new Rectangle(left,top,width,hero),gap,true);
     Instrument(g,new Rectangle(left,top,width,hero),i==0,r,tone,caption,large,gap);
    }
    if(!prefs.HideThreads){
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
    }
    string[] names={"CPU clock","Memory used","Memory available","System commit",
     "GPU temperature","Board power","Graphics clock","Fan speed",
     "Video memory","Memory clock","Memory controller","Internet ping",
     d.SystemIo?"System I/O read":"Disk read",d.SystemIo?"System I/O write":"Disk write","Download","Upload"};
    string[] values={Num(d.MHz," MHz"),Num(r.Ram," GiB",1),Num(r.Total>0&&r.Ram>=0?r.Total-r.Ram:-1," GiB",1),Num(d.Commit," GiB",1),
     Num(r.Temp," °C"),Num(r.Watts," W",1),Num(r.Clock," MHz"),Num(r.Fan,"%"),
     Num(r.Vram," GiB",1),Num(d.MemoryClock," MHz"),Num(d.Controller,"%"),Latency(),
     Num(d.Read," MiB/s",1),Num(d.Write," MiB/s",1),Num(d.Down," Mbps",2),Num(d.Up," Mbps",2)};
    if(package.Temp>=0){names[2]="CPU temperature";values[2]=Num(package.Temp," °C");}
    if(package.Watts>=0){names[3]="CPU package";values[3]=Num(package.Watts," W",1);}
    int slotIndex=0;
    for(int i=0;i<16;i++){
     if((prefs.WallRows&(1<<(i/4)))==0)continue;
     int left=x+slotIndex%cols*(cell+gap),ty=start+slotIndex/cols*(row+gap);
     slotIndex++;
     tiles.Draw(g,fill,new Rectangle(left,ty,cell,row),gap,false);
     Color tone=i>=4&&i<=10?amber:mint;
     int pad=gap+gap/3,inner=cell-2*pad;
     var header=new Rectangle(left+pad,ty+row/16,inner,row/4);
     LabelAt(g,names[i],caption,app.muted,header);
     string note="";
     if(i==11&&app.healthMode!=2)note=app.publicTarget.ToString();
     if(i==12||i==13){
      double ops=i==12?d.ReadOps:d.WriteOps;
      if(ops>=0)note=Num(ops,d.SystemIo?" ops/s":" IOPS");
     }
     if(note!=""&&TextRenderer.MeasureText(note+"  "+UiStrings.Get(names[i]),caption).Width<inner)
      LabelAt(g,note,caption,tone,header,true);
     var reading=new Rectangle(left+pad,ty+row*29/100,inner,row/2);
     Color ink=i>=11?tone:textInk;
     if(i==4&&r.Temp>=85)ink=amber;
     LabelAt(g,values[i],number,ink,reading);
     var strip=new Rectangle(left+pad,ty+row*83/100,inner,Math.Max(3,row/22));
     if(i==1)Meter(g,strip,r.Ram,r.Total,tone);
     else if(i==8)Meter(g,strip,r.Vram,r.Capacity,tone);
     else if(i==5&&r.Limit>0)Meter(g,strip,r.Watts,r.Limit,tone);
     else if(i==7||i==10)Meter(g,strip,i==7?r.Fan:d.Controller,100,tone);
     else if(i==11){
      var run=app.currentWindow;
      if(run!=null&&run.Remote.Count>1&&app.healthMode!=2)
       LabelAt(g,UiStrings.Get("Jitter")+"  "+Ms(Jitter(run.Remote)),caption,app.muted,new Rectangle(left+pad,ty+row*71/100,inner,row/4));
     }else if(i>=12||i==0||i==6||i==9||i==4){
      Trend(g,i,new Rectangle(strip.Left,strip.Top-row/12,inner,row/8),tone);
     }
    }
   }
   if(dimmed){g.ResetTransform();Shade(g,ClientRectangle);}
  }
  public void SyncColors(){BackColor=layout.BackColor=back.BackColor=expand.BackColor=bg;Invalidate();}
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
  if(FormBorderStyle!=FormBorderStyle.Sizable||ClientSize!=Size||WallHit(new Point(40,15))!=2||WallHit(new Point(1,1))!=13)throw new Exception("Wall caption still visible");
  wall.ClickSize();
  if(Visible||!wall.Visible||!timer.Enabled||wall.FormBorderStyle!=FormBorderStyle.None)throw new Exception("Wall entry");
  var watch=Stopwatch.StartNew();
  while(watch.ElapsedMilliseconds<11000&&(points.Last().Extra==null||points.Last().Extra.Threads.Length==0||points.Last().Extra.Threads[0]<0)){
   Application.DoEvents();System.Threading.Thread.Sleep(25);
  }
  var d=points.Last().Extra;
  int policyBeforeWall=healthMode;
  wall.RecordPing(14,publicTarget.ToString());
  healthMode=1;
  if(wall.Latency()!="14 ms")throw new Exception("Wall latency");
  wall.RecordPing(-1,publicTarget.ToString());
  if(wall.Latency()!=UiStrings.Get("Timeout"))throw new Exception("Wall timeout");
  wall.RecordPing(-2,"");
  healthMode=2;
  if(ShouldCheck||wall.Latency()!=UiStrings.Get("Off"))throw new Exception("Wall ignored disabled network monitoring");
  healthMode=0;
  if(!ShouldCheck)throw new Exception("Missing wall network monitoring");
  healthMode=policyBeforeWall;
  if(d==null||d.Commit<0||d.Threads.Any(t=>t>100))throw new Exception("Wall sample");
  System.IO.File.WriteAllText("test-data/wall-data.txt",string.Join(" ",d.Threads)+" MHz "+d.MHz+" commit "+d.Commit+" disk "+d.Read+" ops "+d.ReadOps+"/"+d.WriteOps+" network "+d.Down+" mem clock "+d.MemoryClock);
  foreach(var size in new[]{new Size(1920,1080),new Size(1080,1920),new Size(2560,1440),new Size(1280,720)}){
   wall.Parent.ClientSize=size;
   using(var img=new Bitmap(size.Width,size.Height)){
    wall.DrawToBitmap(img,new Rectangle(Point.Empty,size));
    img.Save("test-data/wall-"+size.Width+".png");
   }
  }
  // Exercise full plots with deterministic samples without sending probes or writing history.
  var savedPoints=points;var savedRun=currentWindow;
  try{
   points=new System.Collections.Generic.List<Reading>();
   currentWindow=new RouteRun();
   var end=DateTime.Now;var random=new Random(27);
   for(int n=0;n<=60;n++){
    double cpu=31+12*Math.Sin(n*.23)+random.Next(20);
    double gpu=72+13*Math.Cos(n*.27)+random.Next(11);
    if(n>23&&n<32){cpu+=14;gpu-=42;}
    currentWindow.Remote.Add(11+random.Next(4));
    points.Add(new Reading{Card=savedPoints.Last().Card,Time=end.AddSeconds(2*n-120),Cpu=cpu,Gpu=gpu,
     Ram=17+n*.03,Total=31.2,Temp=60+gpu*.1,Watts=gpu*2.8,Limit=285,Clock=2500+random.Next(6)*15,
     Fan=44,Vram=9.2,Capacity=16,Extra=new WallData{Threads=d.Threads,MHz=4550+random.Next(12)*25,
     Commit=23.4,MemoryClock=10501,Controller=42,Read=random.Next(180),Write=random.Next(35),
     ReadOps=random.Next(2500),WriteOps=random.Next(900),Down=random.Next(120)*.5,Up=random.Next(42)*.1}});
   }
   wall.RecordPing(currentWindow.Remote.Last(),publicTarget.ToString());
   var latest=points.Last();
   double originalLoad=latest.Cpu;
   using(var idleFrame=new Bitmap(wall.Width,wall.Height)){
    foreach(double idleLoad in new[]{-1d,0d,.001,.01,.1,.37,.38,100d}){
     latest.Cpu=idleLoad;wall.DrawToBitmap(idleFrame,wall.ClientRectangle);
    }
   }
   latest.Cpu=originalLoad;
   wall.Parent.ClientSize=new Size(1440,900);
   using(var image=new Bitmap(1440,900)){
    wall.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));
    image.Save("test-data/wall-demo.png");
    wall.CheckLayouts();
   }
  }finally{points=savedPoints;currentWindow=savedRun;wall.RecordPing(-2,"");wall.Parent.ClientSize=new Size(1280,720);}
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
  if(FormBorderStyle!=FormBorderStyle.Sizable||ClientSize!=originalClient||wall!=null||!Visible||!monitor.Visible||!overview.Visible||!wallButton.Visible||Bounds!=before||!running)throw new Exception("Wall return");
  Sampling(false);
  OpenWall();
  wall.ToggleSize();
  if(!running||!timer.Enabled)throw new Exception("Wall from pause");
  TestWallReturn();
  if(running||!Visible||Bounds!=before)throw new Exception("Wall pause restore");
  Sampling(true);
 }
}
