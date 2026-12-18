using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
partial class Harekaze {
 bool measuring;
 class Game {
  public string Name;public int Id;
  public override string ToString(){return Name+"   ("+Id+")";}
 }
 class FrameData {
  Dictionary<string,List<double>> chains=new Dictionary<string,List<double>>();
  int interval=-1,chain=-1;
  public void Parse(string line){
   var fields=line.Split(',');
   if(interval<0){
    interval=Array.FindIndex(fields,x=>x.Trim(' ','"')=="MsBetweenPresents");
    chain=Array.FindIndex(fields,x=>x.Trim(' ','"')=="SwapChainAddress");
    return;
   }
   if(fields.Length<=Math.Max(interval,chain))return;
   double ms;
   if(!double.TryParse(fields[interval],NumberStyles.Float,CultureInfo.InvariantCulture,out ms)||!(ms>0)||double.IsInfinity(ms))return;
   var key=chain<0?"default":fields[chain];
   if(!chains.ContainsKey(key))chains[key]=new List<double>();
   chains[key].Add(ms);
  }
  public double[] Data(){return chains.Values.OrderByDescending(x=>x.Count).Select(x=>x.ToArray()).FirstOrDefault()??new double[0];}
  public static double Low(double[] ms){return 1000/ms.OrderByDescending(x=>x).Take((int)Math.Ceiling(ms.Length*.01)).Average();}
 }
 static string PresentMonPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"NVIDIA Corporation\FrameViewSDK\bin\PresentMon_x64.exe");
 static double[] CaptureFrames(int pid){
  var data=new FrameData();
  var info=new ProcessStartInfo(PresentMonPath,"--process_id "+pid+" --session_name Harekaze"+Guid.NewGuid().ToString("N")+" --output_stdout --no_console_stats --v1_metrics --timed 60 --terminate_after_timed --terminate_on_proc_exit"){
   UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true
  };
  using(var p=Process.Start(info)){
   var error=p.StandardError.ReadToEndAsync();
   string line;while((line=p.StandardOutput.ReadLine())!=null)data.Parse(line);
   p.WaitForExit();
   var ms=data.Data();
   if(ms.Length<100)throw new InvalidOperationException("PresentMon collected fewer than 100 usable frames. Keep the game rendering during the test. Windows may restrict trace access. Exit code "+p.ExitCode+".\n"+error.Result.Substring(0,Math.Min(240,error.Result.Length)));
   return ms;
  }
 }
 async void ChooseGame(){
  if(measuring){MessageBox.Show(UiStrings.Get("A frame test is already running."));return;}
  if(!File.Exists(PresentMonPath)){MessageBox.Show(UiStrings.Get("NVIDIA FrameView SDK PresentMon was not found."));return;}
  Game chosen;
  using(var d=new DialogFrame{Text="Harekaze   /   Select a running game",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(Px(480),Px(170)),BackColor=bg,ForeColor=textInk,Font=Font}){
   var pick=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Sorted=true};
   int self;using(var current=Process.GetCurrentProcess())self=current.Id;
   foreach(var p in Process.GetProcesses())using(p){
    try{if(p.MainWindowHandle!=IntPtr.Zero&&p.Id!=self)pick.Items.Add(new Game{Name=p.ProcessName,Id=p.Id});}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   }
   Place(d,pick,18,15,440,35);
   Place(d,new UiLabel{Text="Switch back to your game after starting. Results appear here after 60 seconds. No recording is saved."},18,58,445,54);
   var start=new SoftButton{DialogResult=DialogResult.OK,Enabled=false};StyleButton(start,"Start test",mint);Place(d,start,319,117,140,36);
   pick.SelectedIndexChanged+=delegate{start.Enabled=true;};
   if(d.ShowDialog(this)!=DialogResult.OK||pick.SelectedItem==null)return;
   chosen=(Game)pick.SelectedItem;
  }
  measuring=true;options.Text="Test…";
  try{
   var ms=await Task.Run(()=>CaptureFrames(chosen.Id));
   if(!IsDisposed)ShowFrames(chosen.Name,ms);
  }catch(Exception e){if(!IsDisposed)MessageBox.Show(this,e.Message,UiStrings.Get("Frame test unavailable"));}
  finally{measuring=false;if(!IsDisposed)options.Text="Menu";}
 }
 void ShowFrames(string name,double[] ms){
  var result=new DialogFrame{Text="Harekaze   /   "+name,ClientSize=new Size(Px(700),Px(340)),BackColor=bg,ForeColor=textInk,Font=Font,StartPosition=FormStartPosition.CenterScreen};
  Place(result,new UiLabel{Text=String.Format(UiStrings.Get("Average  {0:F1} FPS       1% low  {1:F1} FPS       {2:N0} frames"),1000/ms.Average(),FrameData.Low(ms),ms.Length),Font=new Font("Segoe UI Semibold",14)},20,20,655,42);
  double max=Math.Max(20,Math.Ceiling(ms.Max()));
  Place(result,new UiLabel{Text="Frame time   /   0–"+max+" ms   ·   peak per column   ·   oldest to newest",ForeColor=muted},20,65,660,35);
  var chart=new Surface{BackColor=panel};Place(result,chart,20,102,660,210);
  chart.Paint+=(o,a)=>{
   if(daylight)DayCard(a.Graphics,new Rectangle(1,1,chart.Width-3,chart.Height-3),false,false);
   else if(glass)Pane(a.Graphics,new Rectangle(1,1,chart.Width-3,chart.Height-3),panel,true);
   using(var pen=new Pen(mint)){
    for(int x=0;x<chart.Width;x++){
     int i=(int)((long)x*ms.Length/chart.Width),end=(int)((long)(x+1)*ms.Length/chart.Width);
     double peak=ms[i];for(int j=i+1;j<end;j++)peak=Math.Max(peak,ms[j]);
     a.Graphics.DrawLine(pen,x,chart.Height-1,x,(float)((1-peak/max)*chart.Height));
    }
   }
  };
  result.Show(this);
 }
 void TestFrames(){
  var data=new FrameData();data.Parse("Application,SwapChainAddress,MsBetweenPresents");
  for(int i=0;i<99;i++)data.Parse("test,0,10");
  data.Parse("test,0,50");data.Parse("test,1,100");data.Parse("test,0,NA");
  var ms=data.Data();
  if(ms.Length!=100||FrameData.Low(ms)!=20||ms.Average()!=10.4)throw new Exception("Frame math");
 }
}
