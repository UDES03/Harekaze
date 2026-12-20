using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly:DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
partial class Harekaze {
 class Reading {
  public WallData Extra;
  public string Card="NVIDIA GPU unavailable";
  public double MemoryClock=-1,Cpu=-1,Ram=-1,Total=-1,Gpu=-1,Temp=-1,Watts=-1,Limit=-1,Clock=-1,Fan=-1,Vram=-1,Capacity=-1;
  public DateTime Time=DateTime.Now;
 }
 static class Sensors {
  [StructLayout(LayoutKind.Sequential)] struct Memory {
   public uint size,load;
   public ulong total,free,page,pageFree,virt,virtFree,extended;
  }
  struct Usage { public uint gpu,memory; }
  struct Video { public ulong total,free,used; }
  [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
  [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Memory m);
  const string lib="nvml.dll";
  [DllImport(lib)] static extern int nvmlInit_v2();
  [DllImport(lib)] static extern int nvmlShutdown();
  [DllImport(lib)] static extern int nvmlDeviceGetHandleByIndex_v2(uint index,out IntPtr d);
  [DllImport(lib)] static extern int nvmlDeviceGetName(IntPtr d,StringBuilder name,uint length);
  [DllImport(lib)] static extern int nvmlDeviceGetUtilizationRates(IntPtr d,out Usage u);
  [DllImport(lib)] static extern int nvmlDeviceGetMemoryInfo(IntPtr d,out Video m);
  [DllImport(lib)] static extern int nvmlDeviceGetPowerUsage(IntPtr d,out uint value);
  [DllImport(lib)] static extern int nvmlDeviceGetPowerManagementLimit(IntPtr d,out uint value);
  [DllImport(lib)] static extern int nvmlDeviceGetFanSpeed(IntPtr d,out uint value);
  [DllImport(lib)] static extern int nvmlDeviceGetTemperature(IntPtr d,uint sensor,out uint value);
  [DllImport(lib)] static extern int nvmlDeviceGetClockInfo(IntPtr d,uint type,out uint value);
  static ulong lastIdle,lastTotal;
  static readonly object gate=new object();
  static bool connected;
  static IntPtr device;
  static string model;
  static DateTime retry;
  // Power limit is a configured ceiling, distinct from instantaneous power draw.
  static double cachedLimit=-1;
  static long refreshLimit;
  static double PowerLimit(IntPtr d){
   long now=System.Diagnostics.Stopwatch.GetTimestamp();
   if(now>=refreshLimit){
    uint n;
    cachedLimit=nvmlDeviceGetPowerManagementLimit(d,out n)==0?n/1000d:-1;
    refreshLimit=now+10L*System.Diagnostics.Stopwatch.Frequency;
   }
   return cachedLimit;
  }
  public static void Disconnect(){
   lock(gate){
    if(connected)try{nvmlShutdown();}catch(EntryPointNotFoundException){}
    refreshLimit=0;cachedLimit=-1;
    connected=false;device=IntPtr.Zero;model=null;retry=DateTime.UtcNow.AddSeconds(5);
   }
  }
  public static void Reset(){lastTotal=0;}
  // Bit positions match Settings.SensorNames and Hud.codes. Keep the order stable
  // for saved preferences. Overview needs the first nine, Sensor Wall all ten.
  public static Reading Read(bool detailed=false,int fields=511){lock(gate){return ReadLocked(detailed,detailed?1023:fields);}}
  static Reading ReadLocked(bool detailed,int fields){
   var r=new Reading();
   if(detailed)r.Extra=new WallData();
   if((fields&24)!=0){
    ulong i,k,u;
    if((fields&8)!=0&&GetSystemTimes(out i,out k,out u)){
     ulong t=k+u;
     if(lastTotal>0&&t>lastTotal&&i>=lastIdle)r.Cpu=Math.Max(0,100-100d*(i-lastIdle)/(t-lastTotal));
     lastIdle=i;lastTotal=t;
    }
    Memory m=new Memory{size=(uint)Marshal.SizeOf(typeof(Memory))};
    if((fields&16)!=0&&GlobalMemoryStatusEx(ref m)){if(detailed)r.Extra.Commit=(m.page-m.pageFree)/1073741824d;r.Total=m.total/1073741824d;r.Ram=(m.total-m.free)/1073741824d;}
   }
   try{
    if((fields&~24)==0)return r;
    if(!connected){
     if(DateTime.UtcNow<retry)return r;
     if(nvmlInit_v2()!=0){retry=DateTime.UtcNow.AddSeconds(10);return r;}
     connected=true;
     if(nvmlDeviceGetHandleByIndex_v2(0,out device)!=0){Disconnect();return r;}
     var name=new StringBuilder(128);
     if(nvmlDeviceGetName(device,name,128)==0)model=name.ToString();
    }
    if(model!=null)r.Card=model;
    var d=device;Usage usage;Video v;uint n;
    bool ok=false;
    if((fields&1)!=0&&nvmlDeviceGetUtilizationRates(d,out usage)==0){ok=true;r.Gpu=usage.gpu;if(detailed)r.Extra.Controller=usage.memory;}
    if((fields&2)!=0&&nvmlDeviceGetTemperature(d,0,out n)==0){ok=true;r.Temp=n;}
    if((fields&4)!=0&&nvmlDeviceGetPowerUsage(d,out n)==0){ok=true;r.Watts=n/1000d;}
    if((fields&32)!=0&&nvmlDeviceGetMemoryInfo(d,out v)==0){ok=true;r.Vram=v.used/1073741824d;r.Capacity=v.total/1073741824d;}
    if((fields&64)!=0&&nvmlDeviceGetClockInfo(d,0,out n)==0){ok=true;r.Clock=n;}
    if((fields&128)!=0&&nvmlDeviceGetFanSpeed(d,out n)==0){ok=true;r.Fan=n;}
    if((fields&256)!=0){r.Limit=PowerLimit(d);if(r.Limit>=0)ok=true;}
    if((fields&512)!=0&&nvmlDeviceGetClockInfo(d,2,out n)==0){ok=true;r.MemoryClock=n;if(detailed)r.Extra.MemoryClock=n;}
    if(!ok&&(fields&39)!=0)Disconnect();
   }catch(DllNotFoundException){Disconnect();}catch(EntryPointNotFoundException){Disconnect();}catch(BadImageFormatException){Disconnect();}
   return r;
  }
 }
 Surface monitor=new Surface();
 Button live=new SoftButton(),storage=new SoftButton(),pause=new SoftButton(),reset=new SoftButton();
 Timer timer=new Timer{Interval=2000};
 List<Reading> points=new List<Reading>();
 Control[] diskControls;
 bool running,busy,started;
 int generation;
 string processor="Processor";
 void SetupMonitor(bool test){
  SetupInsights(test);
  diskControls=Controls.Cast<Control>().Where(c=>c.Top>=80||c==scan||c==folders).ToArray();
  try{processor=((string)Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0","ProcessorNameString","Processor")).Trim().Replace(" 8-Core Processor","");}catch(System.Security.SecurityException){}
  Place(this,live,216,10,110,44);Place(this,storage,328,10,100,44);SetupNetwork();SetupHealth(test);
  var right=AnchorStyles.Right|AnchorStyles.Top;

  Place(this,monitor,28,86,1064,537,right|AnchorStyles.Bottom|AnchorStyles.Left);
  Place(monitor,pause,958,197,91,32,right);Place(monitor,reset,847,197,104,32,right);
  SetupOverview();SetupWall();
  Paint+=delegate(object sender,PaintEventArgs e){PaintSakura(e.Graphics,0,0);};
  monitor.VisibleChanged+=delegate{Invalidate();};
  ClientSizeChanged+=delegate{if(daylight&&WindowState!=FormWindowState.Minimized)Invalidate(true);};
  monitor.Disposed+=delegate{ClearSakura();};
  monitor.Paint+=DrawMonitor;
  monitor.Disposed+=delegate{FreeGlass();};
  StyleButton(reset,"Reset chart",panel);
  live.Click+=delegate{if(!monitor.Visible)Switch(true,false);};
  storage.Click+=delegate{if(!grid.Visible)Switch(false,false);};
  pause.Click+=delegate{Sampling(!running);};
  reset.Click+=delegate{points.Clear();RefreshDisplay();};
  timer.Tick+=delegate{Poll();};
  VisibleChanged+=delegate{SyncSensors();if(!Visible){FreeGlass();ClearSakura();}};Resize+=delegate{SyncSensors();};hud.VisibleChanged+=delegate{SyncSensors();};
  Disposed+=delegate{running=false;timer.Dispose();};
  SetupOverlay(test);
  if(!test)Shown+=delegate{if(hardwareActive)Sampling(true);};
 }
 void Switch(bool show,bool test){
  HidePeripherals();
  health.Visible=false;StyleButton(netButton,"Connection",panel);
  foreach(var c in diskControls)c.Visible=!show;
  monitor.Visible=pause.Visible=reset.Visible=show;
  StyleButton(live,"Overview",show?mint:panel);StyleButton(storage,"Storage",show?panel:mint);
  hardwareActive=show;
  if(!test && !hud.Visible)Sampling(show);
  if(!show&&!test&&!started)OpenStorage();
 }
 bool NeedsSensors(){
  return playing.Count>0||(running&&(wall!=null&&wall.Expanded||hud.Visible||(!hiddenInTray&&Visible&&WindowState!=FormWindowState.Minimized)));
 }
 void SyncSensors(){
  if(IsDisposed||Disposing)return;
  bool needed=NeedsSensors();
  if(timer.Enabled&&!needed)FreeGlass();
  timer.Enabled=needed;
 }
 void Sampling(bool on){

  generation++;running=on;SyncSensors();StyleButton(pause,on?"Pause":"Resume",on?panel:mint);
  if(on&&!busy){Sensors.Reset();Poll();}
  RefreshDisplay();
 }
 async void Poll(){
  if(busy||!NeedsSensors())return;
  busy=true;int id=generation;
  try{
   var target=wall;
   bool overviewVisible=monitor.Visible&&WindowState!=FormWindowState.Minimized&&!hiddenInTray;
   bool sessionOnly=target==null&&playing.Count>0&&(!running||!overviewVisible&&!hud.Visible);
   const int sessionFields=7,overviewFields=511;
   int fields=playing.Count>0?sessionFields:0;
   if(running&&hud.Visible)fields|=hud.Fields;
   if(running&&overviewVisible)fields|=overviewFields;
   var r=await Task.Run(()=>{
    var sample=Sensors.Read(target!=null,fields);
    if(target!=null)target.sampler.Sample(sample.Extra);
    return sample;
   });
   if(!IsDisposed)foreach(var session in playing.Values)session.Sample(r.Gpu,r.Temp,r.Watts,gameClock.ElapsedMilliseconds);
   if(!IsDisposed&&!sessionOnly&&running&&id==generation){points.Add(r);while(points.Count>1&&(r.Time-points[0].Time).TotalSeconds>120)points.RemoveAt(0);RefreshDisplay();}
  }finally{busy=false;}
 }
 static string Value(double x,string unit){return x<0?"—":x.ToString(unit==" GiB"?"0.0":"0")+unit;}
 void DrawMonitor(object sender,PaintEventArgs a){
  var g=a.Graphics;
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  PaintSakura(g,monitor.Left,monitor.Top);
  g.ScaleTransform(scale,scale);
  int w=(int)(monitor.Width/scale),h=(int)(monitor.Height/scale),cell=(w-36)/4;
  if(glass)PaintGlass(g,w,h,cell);
  var r=points.LastOrDefault()??new Reading{Card="Waiting for sample"};
  Color gold=amber;
  using(var large=new Font("Segoe UI Semibold",FlatStyleActive?24:21))
  using(var med=new Font("Segoe UI Semibold",13))
  using(var small=new Font("Segoe UI Semibold",10))
  using(var divider=new Pen(Tint(panel,textInk,14)))
  using(var line=new Pen(glass||daylight?Color.FromArgb(54,mint):Tint(PlotSurface,textInk,12))){
   Action<string,int,int,Font,Color> label=(t,x,y,f,c)=>TextRenderer.DrawText(g,UiStrings.Get(t),f,new Point(Px(x),Px(y)),glass&&c==muted?Color.FromArgb(210,216,235):c,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);
   if(FlatStyleActive){
    var surface=prefs.Black?bg:panel;
    for(int i=0;i<2;i++){
     int left=i*2*(cell+12),width=2*cell+12;
     SurfaceFrame(g,new Rectangle(left,0,width,178),surface,7);
     using(var tag=new SolidBrush(i==0?mint:gold))Card(g,tag,new Rectangle(left+16,15,3,18),1);
     TextRenderer.DrawText(g,i==0?processor:r.Card,med,new Rectangle(Px(left+29),Px(8),Px(width-45),Px(32)),textInk,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
     g.DrawLine(divider,left+16,46,left+width-16,46);
     g.DrawLine(divider,left+cell+6,62,left+cell+6,162);
    }
   }else{
    var flags=TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix;
    for(int i=0;i<2;i++)TextRenderer.DrawText(g,i==0?processor:r.Card,med,new Rectangle(Px(i*w/2),0,Px(w/2-8),Px(34)),textInk,flags);
   }
   string[] titles={"CPU LOAD","SYSTEM RAM","GPU LOAD","GPU TEMP"};
   string[] values={Value(r.Cpu,"%"),Value(r.Ram," GiB"),Value(r.Gpu,"%"),Value(r.Temp," °C")};
   double[] ratios={r.Cpu/100,r.Total>0?r.Ram/r.Total:0,r.Gpu/100,r.Temp/100};
   string[] foot={Environment.ProcessorCount+" logical processors","of "+Value(r.Total," GiB"),"Graphics engine","Scale  0–100 °C"};
   for(int j=0;j<4;j++){
    int x=j*(cell+12);
    if(daylight)DayCard(g,new Rectangle(x,44,cell,134),j==0,j!=0);
    label(titles[j],x+16,57,small,muted);label(values[j],x+15,81,large,textInk);label(foot[j],x+16,130,small,muted);
    if(glass){
     Shine(g,new Rectangle(x+16,159,(int)((cell-32)*Math.Min(1,Math.Max(0,ratios[j]))),8),j<2?mint:gold);
     continue;
    }
    using(var track=new SolidBrush(daylight?bg:Tint(panel,textInk,15)))Card(g,track,new Rectangle(x+16,161,cell-32,5),3);
    using(var brush=new SolidBrush(j<2?mint:gold))Card(g,brush,new Rectangle(x+16,161,(int)((cell-32)*Math.Min(1,Math.Max(0,ratios[j]))),5),3);
   }
   int top=244,low=h-123;
   if(FlatStyleActive){
    SurfaceFrame(g,new Rectangle(0,190,w,low-190+39),PlotSurface,7);
    for(int i=1;i<4;i++)g.DrawLine(divider,i*(cell+12)-6,h-64,i*(cell+12)-6,h-13);
   }else if(daylight)using(var chartFill=new SolidBrush(Color.FromArgb(177,panel)))Card(g,chartFill,new Rectangle(0,190,w,low-190+39),12);
   double span=points.Count==0?10:Math.Min(120,Math.Max(10,Math.Ceiling((r.Time-points[0].Time).TotalSeconds/10)*10));
   var legendState=g.Save();g.ResetTransform();
   TextRenderer.DrawText(g,UiStrings.Get(running?"Utilisation":"Utilisation | Paused"),med,
    new Rectangle(Px(16),reset.Top,Px(200),reset.Height),textInk,
    TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
   if(detected!="")TextRenderer.DrawText(g,detected,small,new Rectangle(Px(220),reset.Top,Math.Max(1,wallButton.Left-Px(410)),reset.Height),muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
   DrawLegendKey(g,"CPU",mint,wallButton.Left-Px(170),reset.Top,reset.Height,muted);
   DrawLegendKey(g,"GPU",gold,wallButton.Left-Px(90),reset.Top,reset.Height,muted);
   g.Restore(legendState);
   for(int j=0;j<=4;j++){
    int y=top+(low-top)*j/4;g.DrawLine(line,58,y,w-16,y);label((100-25*j)+"%",7,y-10,small,muted);
   }
   for(int j=0;j<2;j++){
    using(var pen=new Pen(j==0?mint:gold,2)){
     PointF? prior=null;
     foreach(var sample in points){
      double v=j==0?sample.Cpu:sample.Gpu;
      if(v<0){prior=null;continue;}
      float x=w-17-(float)(r.Time-sample.Time).TotalSeconds*(w-76)/(float)span;
      if(x<52)continue;
      var p=new PointF(x,low-(float)v*(low-top)/100);
      if(prior.HasValue&&x-prior.Value.X<(w-76)*6/span){
       if(glass)using(var halo=new Pen(Color.FromArgb(40,pen.Color),5))g.DrawLine(halo,prior.Value,p);
       g.DrawLine(pen,prior.Value,p);
      }
      else g.DrawEllipse(pen,p.X-2,p.Y-2,4,4);
      prior=p;
     }
     if(FlatStyleActive&&prior.HasValue&&(j==0?r.Cpu:r.Gpu)>=0)using(var dot=new SolidBrush(pen.Color))
      g.FillEllipse(dot,prior.Value.X-3,prior.Value.Y-3,6,6);
    }
   }
   label("−"+span+" s",52,low+8,small,muted);label("−"+span/2+" s",w/2,low+8,small,muted);
   label(points.Count==0?"Starting":r.Time.ToString("HH:mm:ss"),w-84,low+8,small,muted);
   string[] labels={"BOARD POWER","VIDEO MEMORY","GRAPHICS CLOCK","GPU FAN"};
   string[] metrics={Value(r.Watts," W"),Value(r.Vram," GiB")+" / "+Value(r.Capacity," GiB"),Value(r.Clock," MHz"),Value(r.Fan,"%")};
   for(int j=0;j<4;j++){
    int x=j*(cell+12);if(daylight)DayCard(g,new Rectangle(x,h-74,cell,72),j==0,false);
    label(labels[j],x+13,h-65,small,muted);label(metrics[j],x+13,h-42,med,textInk);
    var track=new Rectangle(x+13,h-12,cell-26,3);
    if(j==0)SensorWall.Meter(g,track,r.Watts,r.Limit,amber);
    if(j==1)SensorWall.Meter(g,track,r.Vram,r.Capacity,mint);
    if(j==2&&r.Clock>=0){
     double peak=0;
     foreach(var sample in points)peak=Math.Max(peak,sample.Clock);
     SensorWall.Meter(g,track,r.Clock,peak,amber);
    }
    if(j==3)SensorWall.Meter(g,track,r.Fan,100,mint);
   }
  }
 }
 void TestMonitor(){
  TestInsights();Switch(true,true);
  Sensors.Reset();
  Sampling(true);
  var watch=System.Diagnostics.Stopwatch.StartNew();
  while(points.Count<6 && watch.Elapsed.TotalSeconds<18){Application.DoEvents();System.Threading.Thread.Sleep(20);}
  if(points.Count<6)throw new Exception("Sampling timer");
  var r=points.Last();
  System.IO.File.WriteAllText("test-data/sensors.txt",processor+" "+r.Card+" "+r.Cpu+" "+r.Total+" "+r.Gpu+" "+r.Temp+" "+r.Watts+" "+r.Limit+" "+r.Fan);
  if(r.Cpu<0||r.Cpu>100||r.Total<=0)throw new Exception("Windows sensors");
  using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save("test-data/hardware.png");}
  var oldStyle=prefs;
  try{
   foreach(var style in new[]{new Preferences(),new Preferences{Black=true},new Preferences{Aero=true},new Preferences{Light=true}}){
    SetPreferences(style);CheckHeader();
    using(var shot=new Bitmap(Width,Height)){
     DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));
     shot.Save("test-data/overview-"+(style.Black?"oled":style.Light?"sakura":style.Aero?"aero":"modern")+".png");
    }
   }
  }finally{SetPreferences(oldStyle);}
  var ramOnly=Sensors.Read(false,16);
  if(ramOnly.Total<=0||ramOnly.Gpu!=-1||ramOnly.Cpu!=-1||ramOnly.Temp!=-1||ramOnly.Watts!=-1)throw new Exception("RAM sensor scope");
  var lean=Sensors.Read(false,7);
  if(lean.Total!=-1||lean.Ram!=-1||lean.Fan!=-1||lean.Clock!=-1||lean.Vram!=-1||lean.Limit!=-1||lean.Extra!=null)throw new Exception("Session sensor scope");
  System.IO.File.WriteAllText("test-data/session-sensors.txt",lean.Card+" "+lean.Gpu+" "+lean.Temp+" "+lean.Watts);
  TestWall();TestAero();TestSettings();TestOverlay();TestTray();
  pause.PerformClick();if(running||timer.Enabled)throw new Exception("Pause");
  reset.PerformClick();if(points.Count!=0)throw new Exception("Reset");
  if(monitor.GetChildAtPoint(new Point(pause.Left+2,pause.Top+2))!=pause||monitor.GetChildAtPoint(new Point(reset.Left+2,reset.Top+2))!=reset)throw new Exception("Chart actions");
  TestMixer();TestSessions();TestAnalytics();TestPeripherals();TestHealth();CheckHeader();Switch(false,true);CheckHeader();if(health.Visible||!grid.Visible||monitor.Visible)throw new Exception("Navigation");
  live.PerformClick();if(!monitor.Visible)throw new Exception("Hardware navigation");
  CheckHeader();var original=Size;Size=MinimumSize;CheckHeader();Size=original;
 }
}
