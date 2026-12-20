using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

partial class Harekaze {
 sealed class Intro:Control {
  static string Folder{get{return Path.Combine(home,"Preferences");}}
  static string CopyPath{get{return Path.Combine(Folder,"Intro.txt");}}
  static string Seen{get{return Path.Combine(Folder,"intro-seen.flag");}}
  const string Nameplate="HAREKAZE";
  static string[] Defaults(){
   using(var reader=new StreamReader(typeof(Harekaze).Assembly.GetManifestResourceStream("Intro.txt")))
    return reader.ReadToEnd().Trim().Replace("\r","").Split('\n');
  }
  static bool Valid(string[] words){
   if(words.Length!=Nameplate.Length)return false;
   for(int i=0;i<words.Length;i++){
    words[i]=words[i].Trim();
    if(words[i].Length<1||words[i].Length>32||char.ToUpperInvariant(words[i][0])!=Nameplate[i])return false;
   }
   return true;
  }
  static string[] ReadWords(){
   try{
    if(new FileInfo(CopyPath).Length<4096){
     var copy=File.ReadAllLines(CopyPath);
     if(Valid(copy))return copy;
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}
   return Defaults();
  }
  // Only timestamps and flags cross UI threads. Each window owns its controls and fonts.
  public sealed class Boot:IDisposable {
   readonly OverlayStyle style;
   readonly bool test;
   readonly System.Threading.Thread worker;
   volatile bool done,skipped,painted;
   // 0 = building, 1 = loading window, 2 = dashboard owns the intro.
   int stage;
   IntPtr dashboardHandle;
   [System.Runtime.InteropServices.DllImport("user32.dll")]
   static extern bool SetForegroundWindow(IntPtr window);
   long start;
   public bool Painted{get{return painted;}}
   public bool Running{get{return worker.IsAlive;}}
   public bool Finished{get{return done;}}
   public double Seconds{
    get{
     long tick=System.Threading.Interlocked.Read(ref start);
     return tick==0?0:(Stopwatch.GetTimestamp()-tick)/(double)Stopwatch.Frequency;
    }
   }
   public static bool Enabled(Preferences p,bool tray){
    return !tray&&!p.StartMinimised&&(p.IntroMode==1||p.IntroMode==0&&!File.Exists(Seen));
   }
   public Boot(Preferences p,bool testing=false){
    style=new OverlayStyle(p);test=testing;
    worker=new System.Threading.Thread(Run){IsBackground=true,Name="Harekaze startup"};
    worker.SetApartmentState(System.Threading.ApartmentState.STA);
    worker.Start();
   }
   void Run(){
    // A quick launch should create only one foreground window. Start the
    // temporary one only if the dashboard is still under construction.
    lock(this){
     if(stage==0&&!done)System.Threading.Monitor.Wait(this,300);
     if(done||System.Threading.Interlocked.CompareExchange(ref stage,1,0)!=0)return;
    }
    try{
     using(var shell=new Form{Text="Harekaze",BackColor=style.Base,FormBorderStyle=FormBorderStyle.None,
      StartPosition=FormStartPosition.CenterScreen,AutoScaleMode=AutoScaleMode.None,
      ShowInTaskbar=false,Size=new Size(Px(1120),Px(720))}){
      if(test){shell.StartPosition=FormStartPosition.Manual;shell.Location=new Point(-28000,-28000);}
      var intro=new Intro(shell,this,style);
      if(done||stage==2)return;
      shell.Shown+=delegate{
       if(done){shell.Close();return;}
       Begin();intro.Play();shell.Refresh();painted=true;
      };
      shell.FormClosing+=delegate{
       if(!done)skipped=true;
       else if(!test&&dashboardHandle!=IntPtr.Zero&&GetForegroundWindow()==shell.Handle)
        SetForegroundWindow(dashboardHandle);
      };
      Application.Run(shell);
     }
    }catch(Exception){/* The dashboard can still play the intro. */}
   }
   void Begin(){System.Threading.Interlocked.CompareExchange(ref start,Stopwatch.GetTimestamp(),0);}
   public void Skip(){skipped=true;}
   public bool Skipped{get{return skipped;}}
   public void Attach(Harekaze app){
    lock(this){System.Threading.Interlocked.Exchange(ref stage,2);System.Threading.Monitor.PulseAll(this);}
    app.Shown+=delegate{dashboardHandle=app.Handle;};
    if(!skipped&&Seconds<Duration){
     var intro=new Intro(app,this,style);
     app.Shown+=delegate{
      Begin();
      if(!intro.IsDisposed){
       if(skipped||Seconds>=Duration)intro.Dispose();
       else{intro.Play();intro.Refresh();}
      }
      done=true;
     };
    }else app.Shown+=delegate{done=true;};
    if(!test&&!File.Exists(Seen))app.Shown+=delegate{
     try{Directory.CreateDirectory(Folder);File.WriteAllText(Seen,"1");}
     catch(IOException){}catch(UnauthorizedAccessException){}
    };
   }
   public void Dispose(){lock(this){done=true;System.Threading.Monitor.PulseAll(this);}}
  }
  readonly Boot boot;
  readonly OverlayStyle theme;
  readonly bool early;
  double Elapsed{get{return boot==null?clock.Elapsed.TotalSeconds:boot.Seconds;}}
  void Dismiss(){
   if(boot!=null)boot.Skip();
   if(early)owner.Close();else Dispose();
  }
  readonly string[] words=ReadWords();
  const float WordInterval=.18f,CollapseAt=2.78f,Duration=CollapseAt+1.22f;
  readonly Stopwatch clock=new Stopwatch();
  readonly Timer pulse=new Timer{Interval=16};
  readonly Form owner;
  readonly Font letters=new Font("Segoe UI",30,FontStyle.Bold,GraphicsUnit.Pixel);
  readonly Font copy=new Font("Segoe UI",20,FontStyle.Regular,GraphicsUnit.Pixel);
  readonly Font small=new Font("Consolas",12,FontStyle.Regular,GraphicsUnit.Pixel);
  readonly Font kanji=new Font("Yu Gothic UI",19,FontStyle.Regular,GraphicsUnit.Pixel);
  public Intro(Form form):this(form,null,appliedStyle){}
  Intro(Form form,Boot launch,OverlayStyle palette){
   boot=launch;theme=palette;early=launch!=null&&!(form is Harekaze);
   owner=form;DoubleBuffered=true;ResizeRedraw=true;TabStop=false;
   SetStyle(ControlStyles.Opaque,true);
   Dock=DockStyle.Fill;form.Controls.Add(this);BringToFront();
   MouseDown+=delegate{Dismiss();};
   form.KeyDown+=Skip;form.VisibleChanged+=Visibility;
   pulse.Tick+=delegate{
    if(early){
     if(boot.Finished||boot.Skipped){owner.Close();return;}
    }else if(Elapsed>=Duration||owner.WindowState==FormWindowState.Minimized||boot!=null&&boot.Skipped){Dispose();return;}
    Invalidate();
   };
  }
  void Visibility(object sender,EventArgs e){if(!owner.Visible)Dispose();}
  void Skip(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Dismiss();}}
  public static void CheckBoot(){
   var p=new Preferences();
   if(!Boot.Enabled(p,false)||Boot.Enabled(p,true))throw new Exception("Intro launch policy");
   Directory.CreateDirectory(Folder);File.WriteAllText(Seen,"1");
   if(Boot.Enabled(p,false))throw new Exception("Intro replayed on second start");
   p.IntroMode=2;
   if(Boot.Enabled(p,false))throw new Exception("Disabled intro");
   p.IntroMode=1;p.StartMinimised=true;
   if(Boot.Enabled(p,false))throw new Exception("Minimised intro");
   p.StartMinimised=false;
   if(!Boot.Enabled(p,false))throw new Exception("Every launch intro");
   using(var dashboard=new Harekaze(true))
   using(var quick=new Boot(p,true)){
    dashboard.ShowInTaskbar=false;dashboard.StartPosition=FormStartPosition.Manual;
    dashboard.Location=new Point(-29000,-29000);
    quick.Attach(dashboard);dashboard.Show();Application.DoEvents();
    if(!dashboard.Visible||quick.Painted||!quick.Finished||!(dashboard.Controls[0] is Intro))
     throw new Exception("Single-window launch");
    dashboard.explicitExit=true;
    dashboard.Close();
    if(!dashboard.IsDisposed)throw new Exception("Dashboard exit");
   }
   foreach(bool skip in new[]{false,true}){
    using(var launch=new Boot(p,true)){
     var limit=Stopwatch.StartNew();
     while(!launch.Painted&&launch.Running&&limit.ElapsedMilliseconds<4000)System.Threading.Thread.Sleep(5);
     if(!launch.Painted)throw new Exception("Early window did not paint");
     // Block the calling UI thread to simulate a slow dashboard constructor.
     System.Threading.Thread.Sleep(350);
     if(skip)launch.Skip();
     using(var dashboard=new Harekaze(true)){
      dashboard.ShowInTaskbar=false;dashboard.StartPosition=FormStartPosition.Manual;
      dashboard.Location=new Point(-29000,-29000);
      launch.Attach(dashboard);dashboard.Show();
      while((!launch.Finished||launch.Running)&&limit.ElapsedMilliseconds<8000){
       Application.DoEvents();System.Threading.Thread.Sleep(5);
      }
      if(!launch.Finished||launch.Running)throw new Exception("Startup thread still running");
      Intro active=null;
      foreach(Control c in dashboard.Controls)if(c is Intro)active=(Intro)c;
      if(skip&&active!=null)throw new Exception("Skipped intro replayed");
      if(!skip){
       if(active==null||active.Elapsed<.35||active.Size!=dashboard.ClientSize)throw new Exception("Intro timeline reset");
       using(var frame=new Bitmap(active.Width,active.Height)){
        active.DrawToBitmap(frame,active.ClientRectangle);frame.Save("test-data/boot-handoff.png");
       }
       active.Dismiss();
      }
      File.AppendAllText("test-data/boot-check.txt",(skip?"skip":"handoff")+" completed at "+launch.Seconds+" s"+Environment.NewLine);
     }
    }
   }
  }
  public static void Check(Harekaze app){
   if(!Valid(Defaults())||Valid(new[]{"Incomplete"}))throw new Exception("Startup wording");
   bool keys=app.KeyPreview;
   using(var demo=new Intro(app)){
    demo.Play();
    if(app.Controls.GetChildIndex(demo)!=0||demo.Size!=app.ClientSize)throw new Exception("Startup layout");
    using(var sample=new Bitmap(780,470))
    using(var canvas=Graphics.FromImage(sample)){
     demo.Render(canvas,sample.Size,.95f);
     for(int ms=3018;ms<=3060;ms++){
      canvas.ResetTransform();
      demo.Render(canvas,sample.Size,ms/1000f);
     }
    }
    demo.Skip(app,new KeyEventArgs(Keys.Escape));
    if(!demo.IsDisposed||app.KeyPreview!=keys)throw new Exception("Startup skip");
   }
   using(var demo=new Intro(app)){
    demo.Play();demo.OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,20,20,0));
    if(!demo.IsDisposed)throw new Exception("Startup click");
   }
  }
  bool priorKeys;
  public void Play(){
   priorKeys=owner.KeyPreview;owner.KeyPreview=true;
   clock.Start();pulse.Start();
  }
  protected override void Dispose(bool disposing){
   if(disposing&&!IsDisposed){
    owner.KeyDown-=Skip;owner.VisibleChanged-=Visibility;
    if(clock.IsRunning)owner.KeyPreview=priorKeys;
    pulse.Dispose();letters.Dispose();copy.Dispose();small.Dispose();kanji.Dispose();
   }
   base.Dispose(disposing);
  }
  static float Ease(float v){
   v=Math.Max(0,Math.Min(1,v));return v*v*(3-2*v);
  }
  static Color Fade(Color c,float v){return Color.FromArgb((int)(255*Ease(v)),c);}
  static void Label(Graphics g,string value,Font font,Color colour,float x,float y,bool centre){
   using(var brush=new SolidBrush(colour))
   using(var fmt=new StringFormat(StringFormat.GenericTypographic)){
    fmt.Alignment=centre?StringAlignment.Center:StringAlignment.Near;
    fmt.LineAlignment=StringAlignment.Center;
    g.DrawString(value,font,brush,new PointF(x,y),fmt);
   }
  }
  protected override void OnPaint(PaintEventArgs e){Render(e.Graphics,ClientSize,(float)Elapsed);}
  void Render(Graphics g,Size size,float t){
   Color bg=theme.Base,mint=theme.Accent,textInk=theme.Ink;
   bool glass=theme.Glass,daylight=theme.Light;
   if(early)t=Math.Min(t,Duration-.12f);
   g.Clear(bg);
   float k=Math.Min(size.Width/780f,size.Height/470f);
   if(k<=0)return;
   g.TranslateTransform(size.Width/2f,size.Height/2f);g.ScaleTransform(k,k);
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   float travel=Ease((t-CollapseAt)/.48f),finish=Ease((t-CollapseAt-.47f)/.38f);
   float span=320*Ease(t/.28f);
   using(var rule=new Pen(Color.FromArgb(75,mint),1)){
    foreach(int y in new[]{-181,181}){
     g.DrawLine(rule,-span,y,span,y);
     for(int i=-10;i<=10;i++)if(Math.Abs(i*30)<span)g.DrawLine(rule,30*i,y,30*i,y-Math.Sign(y)*(i%5==0?7:3));
    }
   }
   if(glass){
    float x=-660+320*t;
    using(var sheen=new LinearGradientBrush(new RectangleF(x-130,-240,260,480),Color.Transparent,Color.Transparent,22f)){
     sheen.InterpolationColors=new ColorBlend{Positions=new[]{0f,.5f,1f},Colors=new[]{Color.Transparent,Color.FromArgb(28,mint),Color.Transparent}};
     g.FillRectangle(sheen,x-130,-240,260,480);
    }
   }
   if(daylight)using(var petal=new SolidBrush(Color.FromArgb(110,230,137,174))){
    for(int j=0;j<14;j++){
     float x=(j%2==0?-1:1)*(245+13*(j%7))+14*(float)Math.Sin(j+t*2);
     float y=(j*137+t*46)%460-230;
     var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(j*27+t*55);g.FillEllipse(petal,-3,-6,6,12);g.Restore(state);
    }
   }
   Label(g,"HK-01   /   SYSTEM INITIALISATION",small,Fade(mint,t*5),-320,-202,false);
   Label(g,"VER  "+DisplayVersion,small,Fade(textInk,t*5),225,-202,false);
   for(int i=0;i<8;i++){
    float age=t-.06f-i*WordInterval;
    if(age<=0)continue;
    float y=(i-3.5f)*39;
    float x=-133+((i-3.5f)*47+133)*travel;
    Label(g,Nameplate[i].ToString(),letters,Fade(mint,age*10),x,y*(1-travel),true);
    if(travel<1){
     string suffix=words[i].Substring(1);
     int count=(int)(suffix.Length*Ease(age/.26f));
     string line=suffix.Substring(0,count);
     if(count<suffix.Length)line+="  "+((int)(age*95)+i*13).ToString("X2");
     Label(g,line,copy,Fade(textInk,Math.Min(age*10,1-travel*2)),-118,y+2,false);
    }
   }
   if(travel>.5f){
    var state=g.Save();g.TranslateTransform(-36,-119);g.ScaleTransform(1.5f,1.5f);
    using(var pen=new Pen(mint,1.6f)){
     pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
     // GDI+ can report OutOfMemory for a near-zero arc with round caps.
     float sweep=310*Ease((t-CollapseAt-.26f)/.4f);
     if(sweep>=1f)g.DrawArc(pen,4,4,40,40,-65,sweep);
     pen.Color=Fade(mint,(t-CollapseAt-.47f)*5);
     g.DrawLines(pen,new[]{new Point(10,31),new Point(35,12),new Point(24,37),new Point(21,26),new Point(10,31)});
    }
    g.Restore(state);
    Label(g,"晴  風",kanji,Fade(textInk,finish),0,48,true);
    Label(g,early?"BUILDING DASHBOARD":"SYSTEM INITIALISED",small,Fade(mint,finish),0,101,true);
   }
   if(boot!=null){
    var dashboard=owner as Harekaze;
    Reading reading=dashboard==null||dashboard.points.Count==0?null:dashboard.points[dashboard.points.Count-1];
    string status=early?"DASHBOARD  /  LOADING":"DASHBOARD  /  READY";
    Label(g,status,small,mint,-245,205,true);
    Label(g,reading==null?"SENSORS  /  WAITING":reading.Cpu>=0||reading.Gpu>=0||reading.Ram>=0?"SENSORS  /  LIVE":"SENSORS  /  NO DATA",small,textInk,0,205,true);
    string devices=early?"DEVICES  /  WAITING":dashboard.scanning?"DEVICES  /  SCANNING":dashboard.devices.Count>0?"DEVICES  /  "+dashboard.devices.Count:"DEVICES  /  IDLE";
    Label(g,devices,small,textInk,245,205,true);
   }
   using(var progress=new Pen(mint,2))g.DrawLine(progress,-320,181,-320+640*Ease(t/(Duration-.1f)),181);
  }
 }
}