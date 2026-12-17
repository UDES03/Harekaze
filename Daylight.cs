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
 static void DayCard(Graphics g,Rectangle r){
  if(r.Width<4||r.Height<4)return;
  var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var path=Curve(r,12))
  using(var wash=new LinearGradientBrush(r,Color.FromArgb(255,244,246),Color.FromArgb(241,252,255),26f))
  using(var border=new Pen(Color.FromArgb(193,214,227))){
   wash.InterpolationColors=new ColorBlend{Positions=new[]{0f,.36f,1f},Colors=new[]{Color.FromArgb(255,239,243),Color.White,Color.FromArgb(231,249,255)}};
   g.FillPath(wash,path);g.DrawPath(border,path);
   using(var blossom=new SolidBrush(Color.FromArgb(110,226,133,159))){
    g.TranslateTransform(r.Right-21,r.Top+19);
    for(int j=0;j<5;j++){g.RotateTransform(72);g.FillEllipse(blossom,-2.5f,-9,5,8);}
   }
  }
  g.Restore(state);
 }
 readonly Surface sakura=new Surface{Visible=false};
 Bitmap portrait;
 void LayoutSakura(){
  if(sakura.Parent==null||IsDisposed||Disposing||WindowState==FormWindowState.Minimized)return;
  int width=ClientSize.Width-2*Px(28),height=overview.Bottom-monitor.Top;
  int inset=daylight?Math.Min(width-Px(808),Math.Min(width/4,(int)(height*.51)+Px(16))):0;
  if(inset<Px(160))inset=0;
  foreach(Control c in new Control[]{monitor,overview})
   if(c.Left!=Px(28)+inset||c.Width!=width-inset)c.SetBounds(Px(28)+inset,c.Top,width-inset,c.Height);
  if(inset==0||!monitor.Visible||height<1){sakura.Visible=false;return;}
  if(portrait==null){
   using(var stream=typeof(Harekaze).Assembly.GetManifestResourceStream("Sakura.png"))
   using(var source=Image.FromStream(stream))
    portrait=new Bitmap(source);
   sakura.Disposed+=delegate{portrait.Dispose();};
   sakura.Paint+=delegate(object sender,PaintEventArgs e){
    var g=e.Graphics;
    int h=Math.Min(sakura.Height-Px(44),(int)(sakura.Width/.42));
    var rect=new Rectangle(0,sakura.Height-h,sakura.Width,h);
    using(var path=Curve(rect,Px(14))){
     g.SetClip(path,CombineMode.Intersect);
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.DrawImage(portrait,new Rectangle(0,rect.Y,(int)Math.Round(h*portrait.Width/(double)portrait.Height),h));
    }
   };
  }
  sakura.SetBounds(Px(28),monitor.Top,inset-Px(16),height);
  sakura.Visible=true;
 }
 void LightShot(string name){
  var previous=prefs;
  try{
   SetPreferences(new Preferences{Light=true});
   CheckHeader();
   using(var image=new Bitmap(Width,Height)){
    DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));if(name=="hardware"){
     if(!sakura.Visible||sakura.Right>=monitor.Left||overview.Left!=monitor.Left)throw new Exception("Sakura layout");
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
      if(!sakura.Visible||sakura.Right>=monitor.Left||overview.Left!=monitor.Left||monitor.Width<Px(808)||monitor.Right>ClientSize.Width)
       throw new Exception("Sakura resize");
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
