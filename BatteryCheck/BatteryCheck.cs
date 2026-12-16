using System;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.IO;
using System.Threading.Tasks;
using System.Diagnostics;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Drawing.Imaging;

#if !HAREKAZE
[assembly:DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
#endif
class BatteryCheck:Form {
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Rectangle rect);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 static string Percent(string s){
  var matches=Regex.Matches(s,@"(?<!\d)(100|[1-9]?\d)\s*[%％]");
  return matches.Count==1?matches[0].Groups[1].Value+"%":"no unique percentage";
 }
 internal static async Task<string> Recognise(Bitmap source){
  int x1=source.Width,y1=source.Height,x2=0,y2=0;
  for(int y=0;y<source.Height;y++)for(int x=0;x<source.Width;x++){
   if(source.GetPixel(x,y).G<130)continue;
   x1=Math.Min(x,x1);x2=Math.Max(x,x2);y1=Math.Min(y,y1);y2=Math.Max(y,y2);
  }
  if(x2<=x1||y2<=y1)return "display unavailable";
  int width=(x2-x1+1)*30/(y2-y1+1);
  if(width<25||width>240)return "display layout not recognised";
  using(var image=new Bitmap(600,160)){
   using(var g=Graphics.FromImage(image))using(var f=new Font("Segoe UI",30)){
    g.Clear(Color.White);g.DrawString("Battery",f,Brushes.Black,100,30);
    g.DrawImage(source,new Rectangle(253,43,width,30),new Rectangle(x1,y1,x2-x1+1,y2-y1+1),GraphicsUnit.Pixel);
   }
   for(int y=43;y<73;y++)for(int x=253;x<253+width;x++){int v=255-image.GetPixel(x,y).G;image.SetPixel(x,y,Color.FromArgb(v,v,v));}
   var first=await ReadText(image);
   if(first.EndsWith("%"))return first;
   using(var bigger=new Bitmap(image,750,200))return await ReadText(bigger);
  }
 }
 static async Task<string> ReadText(Bitmap image){
  var engine=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"))??OcrEngine.TryCreateFromUserProfileLanguages();
  if(engine==null)return "OCR language unavailable";
  using(var b=new SoftwareBitmap(BitmapPixelFormat.Bgra8,image.Width,image.Height,BitmapAlphaMode.Ignore)){
   var data=image.LockBits(new Rectangle(Point.Empty,image.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
   var bytes=new byte[image.Width*image.Height*4];
   try{Marshal.Copy(data.Scan0,bytes,0,bytes.Length);}finally{image.UnlockBits(data);}
   using(var writer=new Windows.Storage.Streams.DataWriter()){writer.WriteBytes(bytes);b.CopyFromBuffer(writer.DetachBuffer());}
   var op=engine.RecognizeAsync(b);while(op.Status==Windows.Foundation.AsyncStatus.Started)await Task.Delay(20);var result=op.GetResults();
   return Percent(result.Text);
  }
 }
 static async Task<string> WindowBattery(){
  foreach(var p in Process.GetProcessesByName("WLmouse"))using(p){
   IntPtr h=p.MainWindowHandle;Rectangle rect;
   if(h==IntPtr.Zero||IsIconic(h)||!GetClientRect(h,out rect))continue;
   int w=rect.Width,height=rect.Height;
   if(w<400||height<240||w>6000||height>4000)continue;
   using(var window=new Bitmap(w,height)){
    using(var g=Graphics.FromImage(window)){
     var dc=g.GetHdc();
     try{if(!PrintWindow(h,dc,3))return "window did not respond";}finally{g.ReleaseHdc(dc);}
    }
    using(var strip=new Bitmap(w*7/100,height*6/100)){
     using(var g=Graphics.FromImage(strip)){
      g.DrawImage(window,new Rectangle(0,0,strip.Width,strip.Height),new Rectangle(w*56/100,height*93/100,w*7/100,height*6/100),GraphicsUnit.Pixel);
     }
     return await Recognise(strip);
    }
   }
  }
  return "open WLmouse and leave its main window restored";
 }
 Button run=new Button(),save=new Button();
 CheckBox ocr=new CheckBox();
 TextBox result=new TextBox();
 Label status=new Label();
 string report;
 BatteryCheck(){
  AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  Text="Harekaze   /   Battery check";Font=new Font("Segoe UI",10);
  ClientSize=new Size(725,510);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(7,18,33);ForeColor=Color.White;
  var cyan=Color.FromArgb(65,222,245);
  var title=new Label{Text="H A R E K A Z E     /     Battery check",ForeColor=cyan,Font=new Font("Segoe UI Semibold",16)};
  title.SetBounds(22,17,670,43);
  var tip=new Label{Text="Wake the mouse and leave WLmouse open. This check never changes device settings."};
  tip.SetBounds(24,65,680,29);
  ocr.Text="Read the WLmouse battery display locally if available (no image saved)";ocr.Checked=true;
  ocr.SetBounds(24,97,675,32);
  result.SetBounds(24,143,675,245);result.ReadOnly=true;result.Multiline=true;result.ScrollBars=ScrollBars.Vertical;
  result.Font=new Font("Consolas",10);result.BackColor=Color.FromArgb(15,35,55);result.ForeColor=Color.White;
  result.Text="Ready. Checks connected WLmouse and ASUS devices only.";
  run.Text="Run check";save.Text="Save report…";save.Enabled=false;
  run.SetBounds(24,404,144,42);save.SetBounds(180,404,160,42);
  foreach(var b in new[]{run,save}){b.FlatStyle=FlatStyle.Flat;b.BackColor=cyan;b.ForeColor=BackColor;}
  status.SetBounds(24,458,675,44);status.Text="No device serial numbers, raw input or images are included.";
  Controls.AddRange(new Control[]{title,tip,ocr,result,run,save,status});
  run.Click+=async delegate{
   run.Enabled=save.Enabled=ocr.Enabled=false;status.Text="Checking devices…";result.Text="Reading Windows HID capabilities…";
   try{
    bool read=ocr.Checked;
    var scan=Task.Run(()=>Devices.Scan());
    var view=read?Task.Run(()=>WindowBattery()):Task.FromResult("disabled");
    var text=await Task.WhenAny(scan,Task.Delay(15000))==scan?await scan:"HID check timed out.";
    string window="window timed out";
    try{if(await Task.WhenAny(view,Task.Delay(4000))==view)window=await view;}catch(Exception e){window="unavailable ("+e.GetType().Name+")";}
    if(IsDisposed)return;
    report="Harekaze Battery Check 1.0\r\nWLmouse display (OCR, verify visually): "+window+"\r\n"+text;
    result.Text=report;result.SelectionStart=0;result.ScrollToCaret();save.Enabled=true;
    status.Text="Check complete. Save the text report and attach it in chat.";
   }catch(Exception e){status.Text="Check failed: "+e.GetType().Name;}
   finally{if(!IsDisposed)run.Enabled=ocr.Enabled=true;}
  };
  save.Click+=delegate{
   using(var d=new SaveFileDialog{FileName="Harekaze-battery.txt",Filter="Text report|*.txt",OverwritePrompt=true}){
    if(d.ShowDialog()!=DialogResult.OK)return;
    try{File.WriteAllText(d.FileName,report,Encoding.UTF8);status.Text="Saved. Attach Harekaze-battery.txt in chat.";}catch(Exception){status.Text="Could not save. Choose another folder.";}
   }
  };
 }
 [STAThread]static void Main(string[] args){
  SetProcessDPIAware();Application.EnableVisualStyles();
  if(args.Length>0&&args[0]=="--test"){
   try{
    if(Percent("84%")!="84%"||Percent("110%")=="10%"||Percent("10% 14%")=="10%")throw new Exception("Parser");
    using(var app=new BatteryCheck()){app.CreateControl();}
    var text=Devices.Scan();
    foreach(var sample in new[]{"73%","84%","19%","100%"})using(var img=new Bitmap(300,160)){
     using(var g=Graphics.FromImage(img))using(var f=new Font("Segoe UI",30)){g.Clear(Color.Black);g.DrawString(sample,f,Brushes.White,100,30);}
     try{text+="OCR fixture "+sample+" read "+Task.Run(()=>Recognise(img)).GetAwaiter().GetResult()+Environment.NewLine;}catch(Exception ex){text+=ex.GetType().Name;}
    }
    File.WriteAllText("check-test.txt",text);
   }catch(Exception ex){File.WriteAllText("check-test.txt",ex.ToString());Environment.ExitCode=1;}
   return;
  }
  Application.Run(new BatteryCheck());
 }
}
