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
  public static void Edit(Form owner){
   try{
    Directory.CreateDirectory(Folder);
    if(!File.Exists(CopyPath))File.WriteAllLines(CopyPath,Defaults());
    Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+CopyPath+"\"");
   }catch(Exception e){MessageBox.Show(owner,e.Message,"Harekaze");}
  }
  public static void Prepare(Harekaze app){
   if(app.prefs.IntroMode==2||app.prefs.IntroMode==0&&File.Exists(Seen))return;
   var intro=new Intro(app);
   app.Shown+=delegate{
    if(intro.IsDisposed)return;
    intro.Play();
    try{Directory.CreateDirectory(Folder);File.WriteAllText(Seen,"1");}
    catch(IOException){}catch(UnauthorizedAccessException){}
   };
  }
  readonly string[] words=ReadWords();
  readonly Stopwatch clock=new Stopwatch();
  readonly Timer pulse=new Timer{Interval=16};
  readonly Form owner;
  readonly Font letters=new Font("Segoe UI",30,FontStyle.Bold,GraphicsUnit.Pixel);
  readonly Font copy=new Font("Segoe UI",20,FontStyle.Regular,GraphicsUnit.Pixel);
  readonly Font small=new Font("Consolas",12,FontStyle.Regular,GraphicsUnit.Pixel);
  readonly Font kanji=new Font("Yu Gothic UI",19,FontStyle.Regular,GraphicsUnit.Pixel);
  public Intro(Form form){
   owner=form;DoubleBuffered=true;ResizeRedraw=true;TabStop=false;
   SetStyle(ControlStyles.Opaque,true);
   Dock=DockStyle.Fill;form.Controls.Add(this);BringToFront();
   MouseDown+=delegate{Dispose();};
   form.KeyDown+=Skip;form.VisibleChanged+=Visibility;
   pulse.Tick+=delegate{
    if(clock.ElapsedMilliseconds>=2300||owner.WindowState==FormWindowState.Minimized){Dispose();return;}
    Invalidate();
   };
  }
  void Visibility(object sender,EventArgs e){if(!owner.Visible)Dispose();}
  void Skip(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Dispose();}}
  public static void Check(Harekaze app){
   if(!Valid(Defaults())||Valid(new[]{"Incomplete"}))throw new Exception("Startup wording");
   bool keys=app.KeyPreview;
   using(var demo=new Intro(app)){
    demo.Play();
    if(app.Controls.GetChildIndex(demo)!=0||demo.Size!=app.ClientSize)throw new Exception("Startup layout");
    using(var sample=new Bitmap(780,470))
    using(var canvas=Graphics.FromImage(sample))demo.Render(canvas,sample.Size,.95f);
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
  protected override void OnPaint(PaintEventArgs e){Render(e.Graphics,ClientSize,(float)clock.Elapsed.TotalSeconds);}
  void Render(Graphics g,Size size,float t){
   g.Clear(bg);
   float k=Math.Min(size.Width/780f,size.Height/470f);
   if(k<=0)return;
   g.TranslateTransform(size.Width/2f,size.Height/2f);g.ScaleTransform(k,k);
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   float travel=Ease((t-1.08f)/.48f),finish=Ease((t-1.55f)/.38f);
   float span=320*Ease(t/.28f);
   using(var rule=new Pen(Color.FromArgb(75,mint),1)){
    foreach(int y in new[]{-181,181}){
     g.DrawLine(rule,-span,y,span,y);
     for(int i=-10;i<=10;i++)if(Math.Abs(i*30)<span)g.DrawLine(rule,30*i,y,30*i,y-Math.Sign(y)*(i%5==0?7:3));
    }
   }
   if(glass){
    float x=-660+540*t;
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
    float age=t-.06f-i*.065f;
    if(age<=0)continue;
    float y=(i-3.5f)*39;
    float x=-133+((i-3.5f)*47+133)*travel;
    Label(g,Nameplate[i].ToString(),letters,Fade(mint,age*10),x,y*(1-travel),true);
    if(travel<1){
     string suffix=words[i].Substring(1);
     int count=(int)(suffix.Length*Ease(age/.19f));
     string line=suffix.Substring(0,count);
     if(count<suffix.Length)line+="  "+((int)(age*95)+i*13).ToString("X2");
     Label(g,line,copy,Fade(textInk,Math.Min(age*10,1-travel*2)),-118,y+2,false);
    }
   }
   if(travel>.5f){
    var state=g.Save();g.TranslateTransform(-36,-119);g.ScaleTransform(1.5f,1.5f);
    using(var pen=new Pen(mint,1.6f)){
     pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
     g.DrawArc(pen,4,4,40,40,-65,310*Ease((t-1.34f)/.4f));
     pen.Color=Fade(mint,(t-1.55f)*5);
     g.DrawLines(pen,new[]{new Point(10,31),new Point(35,12),new Point(24,37),new Point(21,26),new Point(10,31)});
    }
    g.Restore(state);
    Label(g,"晴  風",kanji,Fade(textInk,finish),0,48,true);
    Label(g,"SYSTEM INITIALISED",small,Fade(mint,finish),0,101,true);
   }
   using(var progress=new Pen(mint,2))g.DrawLine(progress,-320,181,-320+640*Ease(t/2.2f),181);
  }
 }
}