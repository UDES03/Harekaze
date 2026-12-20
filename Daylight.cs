using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;

partial class Harekaze {
 const string runKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string LoginCommand(){return "\""+Application.ExecutablePath+"\" --tray";}
 static bool LoginEnabled(){
  using(var key=Registry.CurrentUser.OpenSubKey(runKey))
   return key!=null&&string.Equals(key.GetValue("Harekaze") as string,LoginCommand(),StringComparison.OrdinalIgnoreCase);
 }
 static void SetLogin(bool enabled){
  using(var key=Registry.CurrentUser.CreateSubKey(runKey)){
   if(enabled)key.SetValue("Harekaze",LoginCommand());
   else if(LoginEnabled())key.DeleteValue("Harekaze",false);
  }
 }
 static void DayCard(Graphics g,Rectangle r,bool backdrop=false,bool flower=true,int radius=12,bool edgeToEdge=false){
  if(r.Width<4||r.Height<4)return;
  var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var path=Curve(r,edgeToEdge?0:radius))
  using(var wash=new LinearGradientBrush(r,Color.FromArgb(255,244,246),Color.FromArgb(241,252,255),26f))
  using(var border=new Pen(Color.FromArgb(193,214,227))){
   wash.InterpolationColors=new ColorBlend{Positions=new[]{0f,.36f,1f},Colors=new[]{Color.FromArgb(255,239,243),Color.White,Color.FromArgb(212,239,255)}};
   if(backdrop)using(var veil=new LinearGradientBrush(r,Color.FromArgb(175,255,255,255),Color.FromArgb(55,255,255,255),0f))g.FillPath(veil,path);
   else g.FillPath(wash,path);
   if(!edgeToEdge)g.DrawPath(border,path);
   if(flower&&r.Width>=62&&r.Height>=32)using(var blossom=new SolidBrush(Color.FromArgb(142,231,112,157))){
    float petal=Math.Min(1.45f,Math.Min(r.Width/155f,r.Height/66f));
    g.TranslateTransform(r.Right-19*petal,r.Top+18*petal);g.ScaleTransform(petal,petal);
    for(int j=0;j<5;j++){g.RotateTransform(72);g.FillEllipse(blossom,-2.5f,-9,5,8);}
   }
  }
  g.Restore(state);
 }
 Bitmap sakuraBackdrop;
 void ClearSakura(){
  if(sakuraBackdrop!=null){sakuraBackdrop.Dispose();sakuraBackdrop=null;}
 }
 void PaintSakura(Graphics target,int dx,int dy){
  if(!daylight)return;
  int top=Px(70),h=ClientSize.Height-(Px(720)-Px(86)-Px(537))-top;
  if(sakuraBackdrop!=null&&sakuraBackdrop.Height!=h)ClearSakura();
  if(h<=0)return;
  if(sakuraBackdrop==null){
   int w=Math.Min(Px(500),(int)(h*.86));
   if(w<=0)return;
   sakuraBackdrop=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
   using(var stream=typeof(Harekaze).Assembly.GetManifestResourceStream("Sakura.png"))
   using(var source=Image.FromStream(stream))
   using(var g=Graphics.FromImage(sakuraBackdrop)){
    g.Clear(bg);
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    int height=Math.Min(Px(738),(int)(h*1.25));
    int offset=Px(105)-(int)(height*.215);
    g.DrawImage(source,new Rectangle(0,offset,(int)(height*source.Width/(double)source.Height),height));
    var bounds=new Rectangle(0,0,w,Math.Min(h,height+offset));
    using(var wash=new LinearGradientBrush(bounds,Color.White,Color.Black,0f)){
     wash.InterpolationColors=new ColorBlend{Positions=new[]{0f,.65f,1f},Colors=new[]{Color.FromArgb(46,bg),Color.FromArgb(46,bg),bg}};
     g.FillRectangle(wash,bounds);
    }
    using(var fade=new LinearGradientBrush(bounds,Color.White,Color.Black,90f)){
     fade.InterpolationColors=new ColorBlend{Positions=new[]{0f,.09f,.74f,1f},Colors=new[]{bg,Color.FromArgb(0,bg),Color.FromArgb(0,bg),bg}};
     g.FillRectangle(fade,bounds);
    }
   }
  }
  var dest=new Rectangle(-dx,top-dy,sakuraBackdrop.Width,sakuraBackdrop.Height);
  var visible=Rectangle.Intersect(dest,Rectangle.Ceiling(target.VisibleClipBounds));
  if(visible.Width<=0||visible.Height<=0)return;
  target.DrawImage(sakuraBackdrop,visible,visible.X-dest.X,visible.Y-dest.Y,visible.Width,visible.Height,GraphicsUnit.Pixel);
  if(!monitor.Visible)using(var wash=new SolidBrush(Color.FromArgb(78,bg)))target.FillRectangle(wash,visible);
 }
 // Child controls sample a single window-space portrait, including when scrolled.
 static bool SakuraSurface(Control c,Graphics g,Rectangle clip,int veil=0){
  if(!daylight||c.Parent==null)return false;
  int x=0,y=0;
  Control host=c;
  while(host!=null&&!(host is Form)){x+=host.Left;y+=host.Top;host=host.Parent;}
  var app=host as Harekaze;
  if(app==null||x+clip.Left>=Px(500)||y+clip.Bottom<=Px(70))return false;
  var state=g.Save();
  g.SetClip(clip,CombineMode.Intersect);
  app.PaintSakura(g,x,y);
  if(veil>0)using(var wash=new SolidBrush(Color.FromArgb(veil,panel)))g.FillRectangle(wash,clip);
  g.Restore(state);
  return true;
 }
 sealed class SakuraGrid:DataGridView {
  public SakuraGrid(){DoubleBuffered=true;}
  protected override void PaintBackground(Graphics g,Rectangle clip,Rectangle bounds){
   base.PaintBackground(g,clip,bounds);
   SakuraSurface(this,g,Rectangle.Intersect(clip,bounds));
  }
 }
 void PaintPage(object sender,PaintEventArgs e){
  var page=(Control)sender;SakuraSurface(page,e.Graphics,page.ClientRectangle);
 }
 void LightShot(string name){
  var previous=prefs;
  var originalMonitor=monitor.Bounds;var originalSummary=overview.Bounds;
  try{
   SetPreferences(new Preferences{Light=true});
   PerformLayout();Refresh();
   CheckHeader();
   using(var image=new Bitmap(Width,Height)){
    DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));
    if(name=="hardware"||name=="storage"||name=="connection"||name=="peripherals"||name=="wide-connection"||name=="wide-devices"){
     if(sakuraBackdrop==null||sakuraBackdrop.Height!=ClientSize.Height-(Px(720)-Px(86)-Px(537))-Px(70))
      throw new Exception("Sakura backdrop size on "+name);
     var origin=PointToScreen(Point.Empty);origin.Offset(-Left,-Top);
     using(var probe=new Bitmap(Px(22),Px(240))){
      using(var paint=Graphics.FromImage(probe))PaintSakura(paint,0,0);
      int matches=0;
      for(int y=Px(120);y<Px(230);y+=3){
       var pixel=probe.GetPixel(Px(12),y);
       if(pixel.ToArgb()!=bg.ToArgb()&&pixel.ToArgb()==image.GetPixel(origin.X+Px(12),origin.Y+y).ToArgb())matches++;
      }
      if(matches<10)throw new Exception("Sakura position on "+name);
     }
    }
    if(name=="hardware"){
     if(monitor.Bounds!=originalMonitor||overview.Bounds!=originalSummary||sakuraBackdrop==null)throw new Exception("Sakura layout");
     var origin=PointToClient(monitor.PointToScreen(Point.Empty));
     int cell=(monitor.Width-Px(36))/4;
     for(int i=0;i<4;i++){
      int dark=0;
      for(int y=Px(80);y<Px(128);y+=2)
       for(int x=Px(12);x<cell-Px(12);x+=2)
        if(image.GetPixel(origin.X+i*(cell+Px(12))+x,origin.Y+y).GetBrightness()<.45f)dark++;
      if(dark<3)throw new Exception("Missing hardware value "+i);
     }
    }
    image.Save("test-data/light-"+name+".png");
   }
   if(name=="hardware"){
    var saved=Size;
    try{
     foreach(var size in new[]{MinimumSize,new Size(Px(1500),Px(820))}){
      Size=size;
      if(monitor.Left!=originalMonitor.Left||overview.Left!=monitor.Left||monitor.Width!=overview.Width||Math.Abs(ClientSize.Width-monitor.Right-Px(28))>1)
       throw new Exception("Sakura resize "+ClientSize+" monitor "+monitor.Bounds+" overview "+overview.Bounds+" original "+originalMonitor);
     }
    }finally{Size=saved;}
   }
   if(name=="hardware")using(var d=new OptionsWindow(this)){
    d.Show(this);
    if(!d.Value().Light)throw new Exception("Light preference");
    using(var image=new Bitmap(d.Width,d.Height)){
     d.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save("test-data/light-settings.png");
    }
   }
  }finally{SetPreferences(previous);}
 }
}
