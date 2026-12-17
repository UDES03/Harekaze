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
 void LightShot(string name){
  var previous=prefs;
  try{
   SetPreferences(new Preferences{Light=true});
   CheckHeader();
   using(var image=new Bitmap(Width,Height)){
    DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));if(name=="hardware"){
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
