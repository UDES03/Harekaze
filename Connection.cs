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
 readonly DataGridView checks=new SakuraGrid();
 readonly List<RouteRun> windows=new List<RouteRun>();
 static readonly Lazy<XmlSerializer> healthXmlCache=new Lazy<XmlSerializer>(()=>new XmlSerializer(typeof(List<RouteRun>)));
 static XmlSerializer healthXml {get{return healthXmlCache.Value;}}
 static readonly IPAddress defaultTarget=IPAddress.Parse("1.1.1.1");
 IPAddress publicTarget=defaultTarget;
 string targetPath{get{return Path.Combine(RunsDir,"Health","target.txt");}}
 static bool ParseTarget(string raw,out IPAddress address){
  address=null;
  if(!IPAddress.TryParse(raw,out address)||address.AddressFamily!=AddressFamily.InterNetwork||address.ToString()!=raw)return false;
  byte first=address.GetAddressBytes()[0];
  return first>0&&first<224&&!IPAddress.IsLoopback(address);
 }
 void PickTarget(){
  using(var form=new DialogFrame{Text=UiStrings.Get("Ping target"),ClientSize=new Size(Px(416),Px(204)),StartPosition=FormStartPosition.CenterParent,BackColor=bg,ForeColor=textInk,Font=Font,MaximizeBox=false,MinimizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
   var input=new TextBox{Text=publicTarget.ToString(),MaxLength=15,BackColor=panel,ForeColor=textInk};
   Place(form,input,20,20,376,32);
   int x=20;
   foreach(string ip in new[]{"1.1.1.1","8.8.8.8","9.9.9.9"}){
    string choice=ip;
    var b=new SoftButton();StyleButton(b,choice,panel);Place(form,b,x,62,120,36);x+=128;
    b.Click+=delegate{input.Text=choice;};
   }
   var note=new UiLabel{Text="Some servers ignore ping.",ForeColor=muted};
   Place(form,note,20,106,376,28);
   var ok=new SoftButton();StyleButton(ok,"Save",mint);Place(form,ok,276,146,120,39);
   var cancel=new SoftButton{DialogResult=DialogResult.Cancel};StyleButton(cancel,"Cancel",panel);Place(form,cancel,144,146,120,39);
   form.AcceptButton=ok;form.CancelButton=cancel;
   ok.Click+=delegate{
    IPAddress next;
    if(!ParseTarget(input.Text.Trim(),out next)){note.Text="Enter a valid IPv4 destination.";input.Focus();return;}
    if(!testing)try{Directory.CreateDirectory(Path.GetDirectoryName(targetPath));File.WriteAllText(targetPath,next.ToString());}
    catch(Exception){note.Text="Could not save ping target.";return;}
    ChangeTarget(next);form.Close();
   };
   form.ShowDialog(this);
  }
 }
 void ChangeTarget(IPAddress next){
  if(next.Equals(publicTarget))return;
  epoch++;FinishWindow();lastLink=null;publicTarget=next;
  SyncHealth();UpdateOverview();
 }
 string healthPath{get{return Path.Combine(RunsDir,"Health","recent.xml");}}
 string modePath{get{return Path.Combine(RunsDir,"Health","mode.txt");}}
 int healthMode,epoch;
 bool busyPing,readyHealth,healthClosing;
 string detected="";
 RouteRun currentWindow;
 LinkSnapshot lastLink;
 bool WatchConnection{get{return healthMode==0;}}
 bool ShouldCheck{
  get{
   bool visible=WindowState!=FormWindowState.Minimized;
   bool wallPing=wall!=null&&(prefs.WallRows&4)!=0&&(wall.Expanded||visible);
   return healthMode==1||WatchConnection&&(detected!=""||wallPing||health.Visible&&visible);
  }
 }
 static void DrawLegendKey(Graphics g,string label,Color color,int x,int y,int height,Color ink){
  using(var brush=new SolidBrush(color))g.FillRectangle(brush,x,y+(height-Px(7))/2,Px(9),Px(7));
  DrawCaption(g,label,new Rectangle(x+Px(16),y,Px(90),height),ink,ContentAlignment.MiddleLeft);
 }
 static bool WidePage(int width){return width>=Px(1280);}
 // Derive both pages from the current client rectangle, including on first show
 // after resizing another tab. Keep one margin and one breakpoint for both.
 Action FitPage(Panel page,Action<int,int,bool> layout){
  Action fit=delegate{
   if(page.IsDisposed||WindowState==FormWindowState.Minimized)return;
   int x=Px(28),top=Px(86),w=ClientSize.Width-2*x,h=ClientSize.Height-top-Px(23);
   if(w<Px(700)||h<Px(360))return;
   page.SuspendLayout();
   try{
    page.SetBounds(x,top,w,h);
    layout(w,h,WidePage(w));
   }finally{page.ResumeLayout(false);}
  };
  ClientSizeChanged+=delegate{if(page.Visible)fit();};
  page.VisibleChanged+=delegate{if(page.Visible)fit();};
  fit();return fit;
 }
 void SetupHealth(bool test){


  health.Paint+=PaintPage;Controls.Add(health);
  health.Visible=false;
  Place(health,new UiLabel{Text="Connection health",Font=new Font("Segoe UI Semibold",19)},0,0,362,49);
  var modeLabel=new UiLabel{Text="Monitor",ForeColor=muted,TextAlign=ContentAlignment.MiddleRight};
  Place(health,modeLabel,648,6,116,33);
  policy.Items.AddRange(new[]{"Games + tab + Wall","Always","Off"});policy.AccessibleName="Connection monitoring";
  Place(health,policy,778,6,228,33);
  Place(health,statusLine,0,52,1015,28);statusLine.ForeColor=textInk;statusLine.AutoEllipsis=true;
  var targetButton=new SoftButton();StyleButton(targetButton,"Ping target",panel);Place(health,targetButton,846,49,160,32);
  targetButton.Click+=delegate{PickTarget();};
  var titles=new UiLabel[4];
  for(int i=0;i<4;i++){
   titles[i]=new UiLabel{Text=new[]{"Internet ping","Jitter","No reply","Router ping"}[i],ForeColor=muted};
   Place(health,titles[i],i*255,98,229,25);
   meters[i]=new StatCard{MetricIndex=i,Font=new Font("Segoe UI Semibold",19),BackColor=panel};
   Place(health,meters[i],i*255,124,241,56);
  }
  var legend=new Surface{AccessibleName="Internet, router, timeout, error"};
  Place(health,legend,0,197,1006,26);
  string[] series={"Internet","Router","Timeout","Error"};
  legend.Paint+=PaintPage;legend.Paint+=delegate(object sender,PaintEventArgs e){
   var colors=new[]{mint,amber,Color.Salmon,Color.Gray};
   for(int i=0;i<series.Length;i++){
    int x=Px(107*i);
    DrawLegendKey(e.Graphics,series[i],colors[i],x,0,legend.Height,muted);

   }
  };
  Place(health,timeline,0,227,1006,144);timeline.Paint+=delegate(object sender,PaintEventArgs e){
   if(currentWindow!=null&&currentWindow.Remote.Count>0)PaintLatency(e.Graphics,timeline,currentWindow);
   else{
    PaintPlotSurface(e.Graphics,timeline);
    TextRenderer.DrawText(e.Graphics,UiStrings.Get(healthMode==2?"Monitoring is off":"Waiting for the first probe"),Font,timeline.ClientRectangle,muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
   }
  };
  Place(health,linkLine,0,384,1010,28);linkLine.ForeColor=muted;
  summaryLine.Font=new Font("Segoe UI Semibold",12);Place(health,summaryLine,0,424,1006,32);summaryLine.Text="Recent checks";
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
  FitPage(health,delegate(int w,int h,bool wide){
   int gap=Px(14);
   policy.Left=w-policy.Width;modeLabel.Left=policy.Left-gap-modeLabel.Width;
   targetButton.Left=w-targetButton.Width;statusLine.Width=targetButton.Left-gap;
   int columns=wide?2:4;
   int cardWidth=wide?Math.Min(Px(620),w*37/100):w;
   int top=Px(84),label=Px(27);
   int cardHeight=wide?Math.Max(Px(64),Math.Min(Px(130),(h-Px(240))/5)):Px(56);
   for(int j=0;j<4;j++){
    int col=j%columns,left=col*(cardWidth+gap)/columns,right=(col+1)*(cardWidth+gap)/columns-gap;
    int y=top+j/columns*(cardHeight+gap+label);
    titles[j].SetBounds(left,y,right-left,label);
    meters[j].SetBounds(left,y+label,right-left,cardHeight);
   }
   int graphX=wide?cardWidth+Px(24):0;
   legend.SetBounds(graphX,wide?top:meters[3].Bottom+Px(10),w-graphX,label);
   int graphHeight=wide?meters[3].Bottom-legend.Bottom:Math.Max(Px(90),(h-legend.Bottom-Px(80))*46/100);
   timeline.SetBounds(graphX,legend.Bottom,w-graphX,graphHeight);
   linkLine.SetBounds(0,timeline.Bottom+Px(9),w,Px(28));
   summaryLine.SetBounds(0,linkLine.Bottom+Px(6),w,Px(32));
   int tableY=summaryLine.Bottom+Px(2);
   checks.SetBounds(0,tableY,w,Math.Max(Px(64),h-tableY));
  });
  if(!test){
   try{IPAddress saved;if(File.Exists(targetPath)&&ParseTarget(File.ReadAllText(targetPath).Trim(),out saved))publicTarget=saved;}
   catch(IOException){}catch(UnauthorizedAccessException){}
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
   catch(Exception){MessageBox.Show(this,UiStrings.Get("Could not save connection monitoring mode. This choice applies until restart."));}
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
  if(games.Count>0&&autoScan!=null)autoScan.Cancel();
  if(games.Count==0&&detected=="")return;
  string next=string.Join(", ",games.OrderBy(s=>s));
  if(next==detected)return;
  detected=next;SyncHealth();UpdateOverview();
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
 static LinkSnapshot Link(IPAddress target=null){
  var result=new LinkSnapshot();
  try{
   uint index;if(GetBestInterface(BitConverter.ToUInt32((target??defaultTarget).GetAddressBytes(),0),out index)!=0)return result;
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
  return b.Kind+"     /     Download  "+((b.Down-a.Down)*8e-6/seconds).ToString("0.00")+" Mbps     /     Upload  "+((b.Up-a.Up)*8e-6/seconds).ToString("0.00")+" Mbps     |     All apps";
 }
 async void Measure(){
  if(busyPing||!pulse.Enabled||testing||healthClosing)return;
  int id=epoch;var destination=publicTarget;busyPing=true;
  try{
   var link=await Task.Run(()=>Link(destination));
   if(id!=epoch||healthClosing||IsDisposed)return;
   var pair=await Task.WhenAll(PingOne(destination),PingOne(link.Router));
   if(id!=epoch||healthClosing||IsDisposed)return;
   if(!ShouldCheck)return;
   if(currentWindow!=null&&(lastLink==null||lastLink.Id!=link.Id||!Equals(lastLink.Router,link.Router)||
      (link.Time-lastLink.Time)/(double)Stopwatch.Frequency>10))FinishWindow();
   if(currentWindow==null)currentWindow=new RouteRun{Started=DateTime.Now,Game=detected==""?"Desktop":detected,Address=destination.ToString(),Route=link.Kind};
   if(wall!=null)wall.RecordPing(pair[0],destination.ToString());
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
  if(remote.All(v=>v<0))return "No public replies | ICMP may be filtered";
  if(remote.Count<5)return "Collecting samples";
  if(remote.Any(v=>v==-2))return "Some probes failed | excluded from the no-reply rate";
  if(local.Count>=5&&local.Count(v=>v>=0)>=3){
   bool routerSpikes=Jitter(local)>10;
   if(routerSpikes&&(Jitter(remote)>10||remote.Contains(-1)))return "Router and internet latency vary";
   if(local.All(v=>v>=0)&&Jitter(local)<=5){
    if(remote.Contains(-1))return "Router stable | Internet replies missing";
    if(Jitter(remote)>10||Percentile(remote,.95)-Percentile(remote,.5)>30)return "Router stable | Internet latency varies";
   }
  }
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
  statusLine.Text=healthMode==2?"Off":UiStrings.Get(Verdict(data,r.Local))+"    |    "+publicTarget;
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
  foreach(var r in windows){int index=checks.Rows.Add(r.Started.ToString(UiStrings.DatePattern),r.Game,r.Remote.Count,Ms(Percentile(r.Remote,.5)),Ms(Percentile(r.Remote,.95)),Ms(Jitter(r.Remote)),NoReply(r.Remote),Ms(Percentile(r.Local,.95)));
   foreach(DataGridViewCell cell in checks.Rows[index].Cells)cell.ToolTipText=r.Address??"";
  }
  checks.ClearSelection();
 }
 void TestHealth(){
  IPAddress ip;
  if(ParseTarget("127.0.0.1",out ip)||ParseTarget("224.1.1.1",out ip)||ParseTarget("1.2",out ip)||ParseTarget("::1",out ip)||!ParseTarget("8.8.8.8",out ip))throw new Exception("Ping destination");
  ChangeTarget(ip);RenderHealth();
  if(!statusLine.Text.Contains("8.8.8.8"))throw new Exception("Target change");
  ChangeTarget(defaultTarget);
  var smooth=new List<int>{1,2,1,1,2};
  var spikes=new List<int>{14,90,12,75,11};
  if(Verdict(spikes,smooth)!="Router stable | Internet latency varies"||Verdict(spikes,spikes)!="Router and internet latency vary"||
   Verdict(spikes,new List<int>())!="Internet latency varies"||Verdict(new List<int>{1,2,1,-1,2},smooth)!="Router stable | Internet replies missing")throw new Exception("Latency comparison");
  OpenHealth();CheckHeader();
  if(!health.Visible||!ShouldCheck||NoReply(new List<int>{-2,-1,7})!="50%"||NoReply(new List<int>{-2})!="—")throw new Exception("Connection metrics");
  for(int j=0;j<22;j++){
   currentWindow=new RouteRun{Started=DateTime.Now.AddMinutes((j-21)*2),Game="Demo",Address="1.1.1.1"};
   for(int i=0;i<54;i++){currentWindow.Remote.Add(22+i%5+(i%17==9?38:0));currentWindow.Local.Add(1+i%3);}
   if(j!=21)FinishWindow();
  }
  linkLine.Text="Ethernet     /     Download  5.12 Mbps     /     Upload  0.82 Mbps     |     All apps";
  RenderHealth();
  if(windows.Count!=20||!statusLine.Text.Contains("varies"))throw new Exception("Connection history");
  ScrollSkin.Check(checks);checks.Rows[1].Selected=true;GlassShot("connection-glass");
  var saved=Size;
  foreach(var size in new[]{MinimumSize,new Size(Px(1420),Px(850)),saved}){
   Size=size;
   if(health.Width!=ClientSize.Width-2*Px(28)||checks.Right!=health.ClientSize.Width||meters.Any(m=>m.Bounds.IntersectsWith(timeline.Bounds))||policy.Right!=checks.Right||timeline.Right!=checks.Right||checks.Bottom!=health.ClientSize.Height||checks.Height<Px(90))throw new Exception("Connection resize");
   if(size.Width>saved.Width)GlassShot("wide-connection-glass");
  }
  int split=Px(1280)+2*Px(28);
  foreach(int width in new[]{split-1,split,split+1,Px(2048),split-1}){
   ClientSize=new Size(width,Px(680));
   if((timeline.Left>0)!=(width>=split)||timeline.Right!=health.Width||checks.Bottom!=health.Height)throw new Exception("Connection breakpoint "+width);
  }
  Switch(true,true);ClientSize=new Size(split,Px(720));OpenHealth();
  if(timeline.Left==0||checks.Right!=health.Width)throw new Exception("Connection after hidden resize");
  Size=saved;
  if(!Verdict(new List<int>{-2,-2},new List<int>()).Contains("errors")||!Verdict(new List<int>{-1,-1},new List<int>()).Contains("filtered"))throw new Exception("Probe failures");
  currentWindow=null;health.Visible=false;
  if(ShouldCheck)throw new Exception("Idle probing");
  detected="Demo";if(!ShouldCheck)throw new Exception("Game probing");
  healthMode=2;if(ShouldCheck)throw new Exception("Disabled probing");
  detected="";healthMode=0;
 }
}
