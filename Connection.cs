using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Serialization;

partial class Harekaze {
 readonly Panel health=new Panel();
 readonly Surface timeline=new Surface();
 readonly Picker policy=new Picker();
 readonly Timer pulse=new Timer{Interval=2000};
 readonly Label statusLine=new UiLabel(),linkLine=new UiLabel(),summaryLine=new UiLabel();
 readonly StatCard[] meters=new StatCard[4];
 readonly DataGridView checks=new DataGridView();
 readonly List<RouteRun> windows=new List<RouteRun>();
 static readonly Lazy<XmlSerializer> healthXmlCache=new Lazy<XmlSerializer>(()=>new XmlSerializer(typeof(List<RouteRun>)));
 static XmlSerializer healthXml {get{return healthXmlCache.Value;}}
 static readonly IPAddress publicTarget=IPAddress.Parse("1.1.1.1");
 string healthPath{get{return Path.Combine(RunsDir,"Health","recent.xml");}}
 string modePath{get{return Path.Combine(RunsDir,"Health","mode.txt");}}
 int healthMode,epoch;
 bool busyPing,readyHealth,healthClosing;
 string detected="";
 RouteRun currentWindow;
 LinkSnapshot lastLink;
 bool WatchConnection{get{return healthMode==0;}}
 bool ShouldCheck{get{return healthMode==1||WatchConnection&&(detected!=""||health.Visible&&WindowState!=FormWindowState.Minimized);}}
 void SetupHealth(bool test){


  Place(this,health,28,86,1064,616,AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Bottom|AnchorStyles.Right);
  health.Visible=false;
  Place(health,new UiLabel{Text="Connection health",Font=new Font("Segoe UI Semibold",19)},0,0,362,49);
  var modeLabel=new UiLabel{Text="Monitor",ForeColor=muted,TextAlign=ContentAlignment.MiddleRight};
  Place(health,modeLabel,648,6,116,33);
  policy.Items.AddRange(new[]{"Games + this tab","Always","Off"});policy.AccessibleName="Connection monitoring";
  Place(health,policy,778,6,228,33);
  Place(health,statusLine,0,52,1015,28);statusLine.ForeColor=textInk;statusLine.AutoEllipsis=true;
  var titles=new UiLabel[4];
  for(int i=0;i<4;i++){
   titles[i]=new UiLabel{Text=new[]{"Internet ping","Jitter","No reply","Router ping"}[i],ForeColor=muted};
   Place(health,titles[i],i*255,98,229,25);
   meters[i]=new StatCard{Font=new Font("Segoe UI Semibold",18),BackColor=panel};
   Place(health,meters[i],i*255,124,241,56);
  }
  var legend=new Surface{AccessibleName="Internet, router, timeout, error"};
  Place(health,legend,0,197,1006,26);
  string[] series={"Internet","Router","Timeout","Error"};
  legend.Paint+=delegate(object sender,PaintEventArgs e){
   var colors=new[]{mint,amber,Color.Salmon,Color.Gray};
   for(int i=0;i<series.Length;i++){
    int x=Px(107*i);
    using(var brush=new SolidBrush(colors[i]))e.Graphics.FillRectangle(brush,x,Px(10),Px(9),Px(7));
    DrawCaption(e.Graphics,series[i],new Rectangle(x+Px(16),0,Px(90),legend.Height),muted,ContentAlignment.MiddleLeft);
   }
  };
  Place(health,timeline,0,227,1006,144);timeline.Paint+=delegate(object sender,PaintEventArgs e){
   if(currentWindow!=null&&currentWindow.Remote.Count>0)PaintLatency(e.Graphics,timeline,currentWindow);
   else{
    e.Graphics.Clear(panel);
    TextRenderer.DrawText(e.Graphics,healthMode==2?"Monitoring is off":"Waiting for the first probe",Font,timeline.ClientRectangle,muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
   }
  };
  Place(health,linkLine,0,384,1010,28);linkLine.ForeColor=muted;
  Place(health,summaryLine,0,424,1006,32);summaryLine.Text="Recent checks";
  checks.ReadOnly=true;checks.AllowUserToAddRows=checks.AllowUserToDeleteRows=checks.RowHeadersVisible=false;
  checks.BackgroundColor=checks.GridColor=bg;checks.BorderStyle=BorderStyle.None;checks.MultiSelect=false;
  checks.EnableHeadersVisualStyles=false;checks.ColumnHeadersHeight=Px(30);checks.RowTemplate.Height=Px(32);
  checks.DefaultCellStyle.BackColor=checks.ColumnHeadersDefaultCellStyle.BackColor=panel;
  checks.DefaultCellStyle.SelectionBackColor=Tint(panel,mint,24);checks.DefaultCellStyle.SelectionForeColor=textInk;
  checks.ColumnHeadersDefaultCellStyle.ForeColor=mint;checks.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
  checks.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
  foreach(string title in new[]{"Started","Activity","Samples","Median","P95","Jitter","No reply","Router P95"}){
   var col=checks.Columns[checks.Columns.Add(title,title)];col.SortMode=DataGridViewColumnSortMode.NotSortable;
   col.FillWeight=title=="Activity"?190:title=="Started"?136:93;
  }
  checks.CellPainting+=PaintGlassTable;
  Place(health,checks,0,458,1006,147);
  Action arrange=delegate{
   int w=health.ClientSize.Width,h=health.ClientSize.Height,gap=Px(14);
   if(w<Px(400)||h<Px(300))return;
   health.SuspendLayout();
   policy.Left=w-policy.Width;modeLabel.Left=policy.Left-gap-modeLabel.Width;
   statusLine.Width=legend.Width=timeline.Width=linkLine.Width=summaryLine.Width=w;
   for(int j=0;j<4;j++){
    int left=j*(w+gap)/4,right=(j+1)*(w+gap)/4-gap;
    titles[j].Left=meters[j].Left=left;
    titles[j].Width=meters[j].Width=right-left;
   }
   timeline.Height=Math.Max(Px(85),Px(144)+(h-Px(616))*2/5);
   linkLine.Top=timeline.Bottom+Px(13);summaryLine.Top=linkLine.Bottom+Px(12);
   int y=summaryLine.Bottom+Px(2);
   checks.SetBounds(0,y,w,Math.Max(Px(62),h-y-Px(5)));
   health.ResumeLayout(false);
  };
  health.ClientSizeChanged+=delegate{arrange();};arrange();
  if(!test){
   try{int n;if(File.Exists(modePath)&&int.TryParse(File.ReadAllText(modePath),out n)&&n>=0&&n<=2)healthMode=n;}
   catch(Exception){healthMode=2;}
   Shown+=delegate{
   try{if(File.Exists(healthPath))using(var f=File.OpenRead(healthPath))
    windows.AddRange(((List<RouteRun>)healthXml.Deserialize(f)).Where(r=>r!=null&&r.Remote!=null&&r.Local!=null&&r.Remote.Count>0&&r.Remote.Count<=Samples).Take(20));}
   catch(Exception){TraceRun("Connection history unavailable");}
   FillChecks();UpdateOverview();
   };
  }
  policy.SelectedIndex=healthMode;
  policy.SelectedIndexChanged+=delegate{
   if(policy.SelectedIndex<0||healthMode==policy.SelectedIndex)return;
   healthMode=policy.SelectedIndex;
   if(!test)try{Directory.CreateDirectory(Path.GetDirectoryName(modePath));File.WriteAllText(modePath,healthMode.ToString());}
   catch(Exception){MessageBox.Show(this,"Could not save connection monitoring mode. This choice applies until restart.");}
   if(!WatchConnection&&!book.Enabled&&!prefs.AutoOverlay&&!DockEnabled)detected="";
   UpdateGameWatch();SyncHealth();
  };
  health.VisibleChanged+=delegate{SyncHealth();};
  Resize+=delegate{SyncHealth();};
  pulse.Tick+=delegate{Measure();};
  Shown+=delegate{readyHealth=!test;SyncHealth();};
  FormClosed+=delegate{healthClosing=true;pulse.Stop();epoch++;FinishWindow();};
  Disposed+=delegate{pulse.Dispose();};
  FillChecks();RenderHealth();
 }
 void OpenHealth(){
  HidePeripherals();
  foreach(var c in diskControls)c.Visible=false;
  monitor.Visible=pause.Visible=reset.Visible=false;hardwareActive=false;
  if(!hud.Visible&&running)Sampling(false);
  StyleButton(netButton,"Connection",mint);StyleButton(live,"Overview",panel);StyleButton(storage,"Storage",panel);
  health.Visible=true;RenderHealth();
 }
 void HealthGames(HashSet<string> games){
  detected=string.Join(", ",games.OrderBy(s=>s));if(detected!=""&&autoScan!=null)autoScan.Cancel();SyncHealth();UpdateOverview();
 }
 void SyncHealth(){
  if(!readyHealth||healthClosing||IsDisposed)return;
  string label=detected==""?"Desktop":detected;
  if(!ShouldCheck||currentWindow!=null&&currentWindow.Game!=label){
   epoch++;FinishWindow();lastLink=null;
  }
  pulse.Enabled=ShouldCheck;
  if(pulse.Enabled&&currentWindow==null)Measure();
  if(health.Visible)RenderHealth();
 }
 class LinkSnapshot{
  public string Id="",Kind="Adapter unavailable";
  public IPAddress Router;
  public long Down,Up,Time=Stopwatch.GetTimestamp();
 }
 [DllImport("iphlpapi.dll")]static extern int GetBestInterface(uint target,out uint index);
 static LinkSnapshot Link(){
  var result=new LinkSnapshot();
  try{
   uint index;if(GetBestInterface(BitConverter.ToUInt32(publicTarget.GetAddressBytes(),0),out index)!=0)return result;
   foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
    if(nic.OperationalStatus!=OperationalStatus.Up||!nic.Supports(NetworkInterfaceComponent.IPv4))continue;
    var props=nic.GetIPProperties();var ipv4=props.GetIPv4Properties();if(ipv4==null||ipv4.Index!=index)continue;
    result.Id=nic.Id;result.Kind=nic.NetworkInterfaceType==NetworkInterfaceType.Wireless80211?"Wi-Fi":nic.NetworkInterfaceType.ToString();
    var gateways=props.GatewayAddresses.Select(a=>a.Address).Where(ip=>ip.AddressFamily==AddressFamily.InterNetwork&&!ip.Equals(IPAddress.Any)).ToArray();
    if(gateways.Length==1)result.Router=gateways[0];
    var stats=nic.GetIPv4Statistics();result.Down=stats.BytesReceived;result.Up=stats.BytesSent;
    break;
   }
  }catch(Exception){return new LinkSnapshot();}
  return result;
 }
 static string LinkText(LinkSnapshot a,LinkSnapshot b){
  if(b==null)return "";
  double seconds=a==null?0:(b.Time-a.Time)/(double)Stopwatch.Frequency;
  if(seconds<=0||seconds>10||b.Id==""||a.Id!=b.Id||a.Down>b.Down||a.Up>b.Up)return b.Kind;
  return b.Kind+"     /     Download  "+((b.Down-a.Down)*8e-6/seconds).ToString("0.00")+" Mbps     /     Upload  "+((b.Up-a.Up)*8e-6/seconds).ToString("0.00")+" Mbps     ·     All apps";
 }
 async void Measure(){
  if(busyPing||!pulse.Enabled||testing||healthClosing)return;
  int id=epoch;busyPing=true;
  try{
   var link=await Task.Run(()=>Link());
   if(id!=epoch||healthClosing||IsDisposed)return;
   var pair=await Task.WhenAll(PingOne(publicTarget),PingOne(link.Router));
   if(id!=epoch||healthClosing||IsDisposed)return;
   if(!ShouldCheck)return;
   if(currentWindow!=null&&(lastLink==null||lastLink.Id!=link.Id||!Equals(lastLink.Router,link.Router)||
      (link.Time-lastLink.Time)/(double)Stopwatch.Frequency>10))FinishWindow();
   if(currentWindow==null)currentWindow=new RouteRun{Started=DateTime.Now,Game=detected==""?"Desktop":detected,Address="1.1.1.1",Route=link.Kind};
   currentWindow.Remote.Add(pair[0]);if(link.Router!=null)currentWindow.Local.Add(pair[1]);
   linkLine.Text=LinkText(lastLink,link);lastLink=link;
   if(health.Visible)RenderHealth();
   UpdateOverview();
   if(currentWindow.Remote.Count>=Samples)FinishWindow();
  }catch(Exception){if(!IsDisposed&&!healthClosing)statusLine.Text="Probe unavailable. Retrying automatically.";}
  finally{busyPing=false;}
 }
 static string NoReply(List<int> points){
  int sent=points.Count(v=>v>=-1);
  return sent==0?"—":(100d*points.Count(v=>v==-1)/sent).ToString("0.#")+"%";
 }
 static string Verdict(List<int> remote,List<int> local){
  if(remote.Count==0)return "Collecting samples";
  if(remote.All(v=>v==-2))return "Probe errors";
  if(remote.All(v=>v<0))return "No public replies · ICMP may be filtered";
  if(remote.Count<5)return "Collecting samples";
  if(remote.Any(v=>v==-2))return "Some probes failed · excluded from the no-reply rate";
  if(remote.Any(v=>v==-1))return "Missed replies";
  if(Jitter(local)>10)return "Router latency varies";
  if(Jitter(remote)>10||Percentile(remote,.95)-Percentile(remote,.5)>30)return "Internet latency varies";
  return "Stable latency";
 }
 void RenderHealth(){
  var r=currentWindow??new RouteRun();
  var data=r.Remote;
  meters[0].Text=data.Count==0?"—":Ms(data.Last());
  meters[1].Text=Ms(Jitter(data));meters[2].Text=NoReply(data);
  meters[3].Text=r.Local.Count==0?"—":Ms(r.Local.Last());
  statusLine.Text=healthMode==2?"Off":Verdict(data,r.Local)+"    ·    1.1.1.1";
  if(currentWindow==null)linkLine.Text=healthMode==2?"":"Checking the active network adapter…";
  timeline.Invalidate();
 }
 void FinishWindow(){
  var r=currentWindow;currentWindow=null;
  if(r==null||r.Remote.Count==0)return;
  windows.Insert(0,r);if(windows.Count>20)windows.RemoveRange(20,windows.Count-20);
  if(!healthClosing)FillChecks();
  if(testing)return;
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(healthPath));
   using(var f=File.Create(healthPath+".tmp"))healthXml.Serialize(f,windows);
   if(File.Exists(healthPath))File.Replace(healthPath+".tmp",healthPath,null);else File.Move(healthPath+".tmp",healthPath);
  }catch(Exception){TraceRun("Connection history save failed");}
 }
 void FillChecks(){
  checks.Rows.Clear();
  foreach(var r in windows)checks.Rows.Add(r.Started.ToString("dd MMM HH:mm"),r.Game,r.Remote.Count,Ms(Percentile(r.Remote,.5)),Ms(Percentile(r.Remote,.95)),Ms(Jitter(r.Remote)),NoReply(r.Remote),Ms(Percentile(r.Local,.95)));
  checks.ClearSelection();
 }
 void TestHealth(){
  OpenHealth();CheckHeader();
  if(!health.Visible||network.Visible||!ShouldCheck||NoReply(new List<int>{-2,-1,7})!="50%"||NoReply(new List<int>{-2})!="—")throw new Exception("Connection metrics");
  for(int j=0;j<22;j++){
   currentWindow=new RouteRun{Started=DateTime.Now.AddMinutes((j-21)*2),Game="Demo",Address="1.1.1.1"};
   for(int i=0;i<54;i++){currentWindow.Remote.Add(22+i%5+(i%17==9?38:0));currentWindow.Local.Add(1+i%3);}
   if(j!=21)FinishWindow();
  }
  linkLine.Text="Ethernet     /     Download  5.12 Mbps     /     Upload  0.82 Mbps     ·     All apps";
  RenderHealth();
  if(windows.Count!=20||!statusLine.Text.Contains("varies"))throw new Exception("Connection history");
  GlassShot("connection-glass");
  var saved=Size;
  foreach(var size in new[]{MinimumSize,new Size(Px(1420),Px(850)),saved}){
   Size=size;
   if(checks.Right!=health.ClientSize.Width||meters[3].Right!=checks.Right||policy.Right!=checks.Right||timeline.Right!=checks.Right||checks.Bottom>health.ClientSize.Height)throw new Exception("Connection resize");
   if(size.Width>saved.Width)GlassShot("wide-connection-glass");
  }
  if(!Verdict(new List<int>{-2,-2},new List<int>()).Contains("errors")||!Verdict(new List<int>{-1,-1},new List<int>()).Contains("filtered"))throw new Exception("Probe failures");
  currentWindow=null;health.Visible=false;
  if(ShouldCheck)throw new Exception("Idle probing");
  detected="Demo";if(!ShouldCheck)throw new Exception("Game probing");
  healthMode=2;if(ShouldCheck)throw new Exception("Disabled probing");
  detected="";healthMode=0;
 }
}
