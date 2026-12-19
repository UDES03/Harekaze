using System;
using System.Linq;
using System.IO;

using System.Net;
using System.Net.NetworkInformation;

using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;


public class RouteRun {
 public string Game,Address,Route;
 public DateTime Started;
 public List<int> Remote=new List<int>(),Local=new List<int>();
}
partial class Harekaze {
 static Color amber=Color.FromArgb(255,184,103);
 string RunsDir {get{return Path.Combine(home,"Network");}}
 Button netButton=new SoftButton();
 const int Samples=60;
 void SetupNetwork(){
  Place(this,netButton,430,10,118,44);
  netButton.Click+=delegate{OpenHealth();};
 }
 static int Percentile(List<int> data,double fraction){
  var valid=data.Where(n=>n>=0).OrderBy(n=>n).ToArray();
  if(valid.Length==0)return -1;
  if(fraction==.5)return (int)Math.Round((valid[(valid.Length-1)/2]+(double)valid[valid.Length/2])/2);
  return valid[(int)Math.Ceiling(valid.Length*fraction)-1];
 }
 static double Jitter(List<int> data){
  var gaps=data.Zip(data.Skip(1),(a,b)=>a<0||b<0?-1:Math.Abs(a-b)).Where(x=>x>=0);
  return gaps.DefaultIfEmpty(-1).Average();
 }
 static string Ms(double n){return n<0?"—":n.ToString("0.#")+" ms";}
 void PaintPlotSurface(Graphics g,Surface plot){
  g.Clear(bg);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  if(daylight)DayCard(g,new Rectangle(1,1,plot.Width-3,plot.Height-3),SakuraSurface(plot,g,plot.ClientRectangle,110),false);
  else if(glass)Pane(g,new Rectangle(1,1,plot.Width-3,plot.Height-3),panel,true);
  else SurfaceFrame(g,plot.ClientRectangle,PlotSurface,Px(7));
 }
 void PaintLatency(Graphics g,Surface plot,RouteRun shownRun){
  PaintPlotSurface(g,plot);
  int top=Math.Max(10,shownRun.Remote.Concat(shownRun.Local).DefaultIfEmpty(0).Max());
  int left=Px(88),w=plot.Width-left-Px(10),height=plot.Height-Px(24);
  TextRenderer.DrawText(g,top+" ms",Font,new Point(4,2),muted);TextRenderer.DrawText(g,"0 ms",Font,new Point(4,height),muted);
  using(var pen=new Pen(glass||daylight?Color.FromArgb(48,mint):Tint(PlotSurface,textInk,12)))for(int j=0;j<=4;j++)g.DrawLine(pen,left,Px(12)+j*height/4,left+w,Px(12)+j*height/4);
  foreach(var data in new[]{shownRun.Local,shownRun.Remote}){
   bool remote=data==shownRun.Remote;Point? prev=null;
   using(var pen=new Pen(remote?mint:amber,Px(2))){
    for(int i=0;i<data.Count;i++){
     int x=left+i*w/(Samples-1);
     if(data[i]<0){prev=null;if(remote)g.FillRectangle(data[i]==-2?Brushes.Gray:Brushes.Salmon,x-2,2,4,9);continue;}
     var p=new Point(x,Px(12)+height-(int)(height*(double)data[i]/top));
     if(prev.HasValue)g.DrawLine(pen,prev.Value,p);else g.DrawEllipse(pen,p.X-1,p.Y-1,2,2);
     prev=p;
     if(i==data.Count-1)using(var dot=new SolidBrush(pen.Color))g.FillEllipse(dot,x-Px(3),p.Y-Px(3),2*Px(3),2*Px(3));
    }
   }
  }
 }
 static async Task<int> PingOne(IPAddress ip){
  if(ip==null)return -1;
  try{using(var p=new Ping()){
   var reply=await p.SendPingAsync(ip,850);
   return reply.Status==IPStatus.Success?(int)reply.RoundtripTime:reply.Status==IPStatus.TimedOut?-1:-2;
  }}catch(PingException){return -2;}catch(System.Security.SecurityException){return -2;}catch(UnauthorizedAccessException){return -2;}
 }
}
