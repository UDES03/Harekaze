using System;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Xml.Serialization;

public class RouteRun {
 public string Game,Host,Address,Route,Gateway;
 public DateTime Started;
 public List<int> Remote=new List<int>(),Local=new List<int>();
}
partial class Harekaze {
 static Color amber=Color.FromArgb(255,184,103);
 static readonly Lazy<XmlSerializer> runXmlCache=new Lazy<XmlSerializer>(()=>new XmlSerializer(typeof(RouteRun)));
 static XmlSerializer runXml {get{return runXmlCache.Value;}}
 string RunsDir {get{return Path.Combine(home,"Network");}}
 Panel network=new Panel();
 Button netButton=new SoftButton(),probe=new SoftButton();
 Picker game=new Picker(true),destination=new Picker(true),route=new Picker(true),gateway=new Picker();
 Label note=new UiLabel(),comparison=new UiLabel(),netTitle=new UiLabel();
 Label[] stats=new Label[4];
 Surface plot=new Surface();
 DataGridView runs=new DataGridView();
 RouteRun shownRun;
 List<RouteRun> logs=new List<RouteRun>();
 bool probing,stopRequested,updating,loadedRuns;
 const int Samples=60;
 void NetLabel(string title,int x,int y,int w){
  Place(network,new UiLabel{Text=title,ForeColor=muted},x,y,w,24);
 }
 void NetField(Picker box,string title,int x,int w,params string[] values){
  NetLabel(title,x,0,w);
  box.AccessibleName=title;
  box.Items.AddRange(values);if(values.Length>0)box.SelectedIndex=0;
  Place(network,box,x,25,w,30);
 }
 void SetupNetwork(){
  Place(this,netButton,485,13,123,52);
  netButton.Click+=delegate{OpenHealth();};
  network.Visible=false;
 }
 void BuildNetworkWindow(){
  network.Visible=true;
  networkWindow=new DialogFrame{Text="Harekaze   /   Network tests",Font=Font,BackColor=bg,ForeColor=textInk,
   StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(Px(1056),Px(656)),MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedSingle};
  AddOwnedForm(networkWindow);
  Place(networkWindow,network,24,20,1008,616);
  networkWindow.FormClosing+=delegate(object sender,FormClosingEventArgs e){
   if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;stopRequested=true;networkWindow.Hide();}
  };

  NetField(game,"Game / region",0,195,"General","Genshin Asia","Delta Force CN","Apex Sydney","War Thunder","Star Rail Asia");
  NetField(destination,"Ping target",205,208,"In-game readings","1.1.1.1","8.8.8.8");
  NetField(route,"Active connection",423,172,"Direct","Mudfish","UU","VeryKuai","SoftEther");
  NetField(gateway,"Router IP (optional)",605,192,"Off");
  
  try{
   foreach(var card in NetworkInterface.GetAllNetworkInterfaces().Where(c=>c.OperationalStatus==OperationalStatus.Up)){
    foreach(var g in card.GetIPProperties().GatewayAddresses){
     string ip=g.Address.ToString();
     if(g.Address.AddressFamily==AddressFamily.InterNetwork&&ip!="0.0.0.0"&&!gateway.Items.Contains(ip))gateway.Items.Add(ip);
    }
   }
   if(gateway.Items.Count==2)gateway.SelectedIndex=1;
  }catch(NetworkInformationException){}catch(System.Security.SecurityException){}
  StyleButton(probe,"Start 60 s test",mint);Place(network,probe,812,15,172,40);
  destination.TextChanged+=delegate{if(!probing)UpdateMode();};
  probe.Click+=async delegate{if(probing){stopRequested=true;probe.Enabled=false;}else await Probe();};
  Place(network,note,0,68,1000,27);note.ForeColor=muted;
  for(int j=0;j<4;j++){
   int x=j*250;
   NetLabel(new[]{"Median ping","95th percentile","Jitter","No reply"}[j],x,111,239);
   stats[j]=new StatCard{Font=new Font("Segoe UI Semibold",18),BackColor=panel,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(Px(9),0,0,0)};
   Place(network,stats[j],x,135,235,54);
  }
  Place(network,netTitle,0,201,980,25);netTitle.ForeColor=mint;
  Place(network,plot,0,229,985,118);ClipEdges(plot,9);plot.BackColor=panel;plot.Paint+=DrawPings;
  Place(network,comparison,0,359,1000,28);comparison.ForeColor=amber;
  Place(network,runs,0,392,985,211,AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Bottom);
  runs.BackgroundColor=bg;runs.ReadOnly=true;runs.RowHeadersVisible=false;runs.AllowUserToAddRows=false;runs.AllowUserToDeleteRows=false;
  runs.MultiSelect=false;runs.SelectionMode=DataGridViewSelectionMode.FullRowSelect;runs.BorderStyle=BorderStyle.None;
  runs.GridColor=bg;runs.DefaultCellStyle.BackColor=panel;runs.DefaultCellStyle.SelectionBackColor=Tint(panel,mint,24);
  runs.EnableHeadersVisualStyles=false;runs.ColumnHeadersDefaultCellStyle.BackColor=bg;runs.ColumnHeadersDefaultCellStyle.ForeColor=muted;
  runs.ColumnHeadersHeight=Px(30);runs.RowTemplate.Height=Px(32);runs.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
  int[] weights={160,165,155,110,105,90,90,100};
  foreach(string col in new[]{"Test time","Game / region","Source","Route","Median","P95","Jitter","No reply"}){
   var c=runs.Columns[runs.Columns.Add(col,UiStrings.Get(col))];c.FillWeight=weights[c.Index];c.SortMode=DataGridViewColumnSortMode.NotSortable;
  }
  runs.CellPainting+=PaintGlassTable;
  runs.SelectionChanged+=delegate{if(!updating&&!probing&&runs.CurrentRow!=null)DisplayRun(runs.CurrentRow.Tag as RouteRun);};
  DisplayRun(null);
 }
 DialogFrame networkWindow;
 void OpenNetwork(){
  if(networkWindow==null)BuildNetworkWindow();
  if(!networkWindow.Visible){
   if(testing){networkWindow.StartPosition=FormStartPosition.Manual;networkWindow.Location=new Point(-30000,-30000);networkWindow.ShowInTaskbar=false;}
   networkWindow.Show(this);
  }
  networkWindow.WindowState=FormWindowState.Normal;
  networkWindow.Activate();
  if(!loadedRuns){LoadRuns();loadedRuns=true;}if(!probing)UpdateMode();
 }
 bool Manual {get{return destination.Text.Trim()=="In-game readings";}}
 void UpdateMode(){
  gateway.Enabled=!Manual;probe.Text=Manual?"Enter readings":"Start 60 s test";
  note.Text=Manual?"Switch routes yourself. Enter 10–60 ping values from the same game and region, or choose an IP for an automatic test.":"Switch accelerators manually. Public ping targets may bypass a game-only accelerator.";
 }
 static int[] ParseReadings(string input){
  var tokens=Regex.Split(input.Trim(),@"[\s,;，]+");
  if(tokens.Length<10||tokens.Length>60)return null;
  int[] vals=new int[tokens.Length];
  for(int i=0;i<tokens.Length;i++)if(!int.TryParse(tokens[i],out vals[i])||vals[i]<0||vals[i]>60000)return null;
  return vals;
 }
 void RecordGame(RouteRun r){
  using(var dialog=new DialogFrame{Text="Game ping   /   "+r.Game+"   /   "+r.Route,BackColor=bg,ForeColor=textInk,Font=Font,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(Px(550),Px(260))}){
   var input=new TextBox{Multiline=true,BackColor=panel,ForeColor=textInk,ScrollBars=ScrollBars.Vertical,MaxLength=500};
   Place(dialog,new UiLabel{Text="Read ping at regular intervals during play. Type 10–60 whole milliseconds separated by spaces or commas. Use the same server for each route."},16,18,515,65);
   Place(dialog,input,16,86,516,105);
   var save=new SoftButton{DialogResult=DialogResult.OK,Enabled=false};StyleButton(save,"Save readings",mint);Place(dialog,save,364,204,168,38);
   var count=new UiLabel{Text="Waiting for 10 readings",ForeColor=muted};Place(dialog,count,16,212,340,34);
   input.TextChanged+=delegate{var data=ParseReadings(input.Text);save.Enabled=data!=null;count.Text=data==null?"Enter 10–60 valid numbers":data.Length+" readings";};
   if(dialog.ShowDialog(networkWindow)!=DialogResult.OK)return;
   r.Address="In-game";r.Gateway="Off";r.Remote.AddRange(ParseReadings(input.Text));
   try{SaveRun(r);LoadRuns();UpdateMode();}catch(Exception ex){note.Text=ex.Message;}
  }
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
 static string Missing(List<int> data){return data.Count==0?"—":(100d*data.Count(x=>x<0)/data.Count).ToString("0.#")+"%";}
 static string Ms(double n){return n<0?"—":n.ToString("0.#")+" ms";}
 void DisplayRun(RouteRun r){
  shownRun=r;var list=r==null?new List<int>():r.Remote;
  stats[0].Text=Ms(Percentile(list,.5));stats[1].Text=Ms(Percentile(list,.95));stats[2].Text=Ms(Jitter(list));stats[3].Text=Missing(list);
  netTitle.Text=r==null?"Latency history":r.Game+"   /   "+r.Route+"   /   "+r.Address+"    ·    "+list.Count+" samples     /     Target    ·    Router    ·    Missed reply";
  note.Text="Public targets may bypass game accelerators.";
  if(Manual)UpdateMode();
  if(r!=null&&r.Address=="In-game"){stats[3].Text="N/A";netTitle.Text=r.Game+"    /    "+r.Route+"    ·    "+list.Count+" in-game readings    /    milliseconds in entry order";}
  comparison.Text="No matching Direct baseline.";
  if(r!=null){
   var baseline=logs.FirstOrDefault(x=>x.Route=="Direct"&&x.Game==r.Game&&x.Address==r.Address&&(x.Address=="In-game"||x.Remote.Count==Samples&&x.Remote.Count(n=>n>=0)>=54));
   if(r.Route!="Direct"&&baseline!=null&&(r.Address=="In-game"||list.Count(n=>n>=0)>=54)){
    var diff=Percentile(list,.5)-Percentile(baseline.Remote,.5);
    comparison.Text="vs Direct ("+baseline.Started.ToString("g")+")    ·    Median "+(diff==0?"unchanged":Ms(Math.Abs(diff))+(diff<0?" lower":" higher"))+"    ·    Direct P95 "+Ms(Percentile(baseline.Remote,.95))+(r.Address=="In-game"?"":"    ·    Direct no reply "+Missing(baseline.Remote));
   }else if(r.Route=="Direct")comparison.Text="Direct baseline";
   if(list.Count>0&&list.All(n=>n<0))comparison.Text="No target replies. ICMP may be blocked. This alone cannot establish a game outage.";
   else if(r.Address=="In-game"&&r.Route=="Direct")comparison.Text="In-game baseline";
   else if(r.Local.Count>0)comparison.Text+="    ·    Router P95 "+Ms(Percentile(r.Local,.95));
  }
  plot.Invalidate();
 }
 void DrawPings(object sender,PaintEventArgs e){
  PaintLatency(e.Graphics,plot,shownRun);
 }
 void PaintLatency(Graphics g,Surface plot,RouteRun shownRun){
  g.Clear(bg);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  if(daylight)DayCard(g,new Rectangle(1,1,plot.Width-3,plot.Height-3),SakuraSurface(plot,g,plot.ClientRectangle,110),false);
  else if(glass)Pane(g,new Rectangle(1,1,plot.Width-3,plot.Height-3),panel,true);
  else using(var fill=new SolidBrush(panel))Card(g,fill,new Rectangle(0,0,plot.Width-1,plot.Height-1),Px(10));
  if(shownRun==null){TextRenderer.DrawText(g,UiStrings.Get("Start a test or select a saved run"),Font,plot.ClientRectangle,muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
  int top=Math.Max(10,shownRun.Remote.Concat(shownRun.Local).DefaultIfEmpty(0).Max());
  int left=Px(88),w=plot.Width-left-Px(10),height=plot.Height-Px(24);
  TextRenderer.DrawText(g,top+" ms",Font,new Point(4,2),muted);TextRenderer.DrawText(g,"0 ms",Font,new Point(4,height),muted);
  using(var pen=new Pen(glass||daylight?Color.FromArgb(48,mint):Color.FromArgb(40,67,89)))for(int j=0;j<=4;j++)g.DrawLine(pen,left,Px(12)+j*height/4,left+w,Px(12)+j*height/4);
  foreach(var data in new[]{shownRun.Local,shownRun.Remote}){
   bool remote=data==shownRun.Remote;Point? prev=null;
   using(var pen=new Pen(remote?mint:amber,Px(2))){
    for(int i=0;i<data.Count;i++){
     int x=left+i*w/(shownRun.Address=="In-game"?Math.Max(1,data.Count-1):Samples-1);
     if(data[i]<0){prev=null;if(remote)g.FillRectangle(data[i]==-2?Brushes.Gray:Brushes.Salmon,x-2,2,4,9);continue;}
     var p=new Point(x,Px(12)+height-(int)(height*(double)data[i]/top));
     if(prev.HasValue)g.DrawLine(pen,prev.Value,p);else g.DrawEllipse(pen,p.X-1,p.Y-1,2,2);
     prev=p;
    }
   }
  }
 }
 void SaveRun(RouteRun r){
  Directory.CreateDirectory(RunsDir);var path=Path.Combine(RunsDir,Guid.NewGuid()+".xml");
  using(var f=File.Create(path+".tmp"))runXml.Serialize(f,r);
  File.Move(path+".tmp",path);
 }
 void LoadRuns(){
  logs.Clear();updating=true;runs.Rows.Clear();
  try{
   if(Directory.Exists(RunsDir))foreach(string path in Directory.GetFiles(RunsDir,"*.xml")){
    try{using(var f=File.OpenRead(path)){
     var r=(RouteRun)runXml.Deserialize(f);
     if(r.Remote.Count==Samples||r.Address=="In-game"&&r.Remote.Count>=10)logs.Add(r);
    }}catch(InvalidOperationException){}catch(IOException){}
   }
   logs=logs.OrderByDescending(r=>r.Started).ToList();
   foreach(var r in logs){
    int i=runs.Rows.Add(r.Started.ToString("dd MMM HH:mm:ss"),r.Game,r.Address,r.Route,Ms(Percentile(r.Remote,.5)),Ms(Percentile(r.Remote,.95)),Ms(Jitter(r.Remote)),r.Address=="In-game"?"N/A":Missing(r.Remote));
    runs.Rows[i].Tag=r;
    if(!game.Items.Contains(r.Game))game.Items.Add(r.Game);
    if(!destination.Items.Contains(r.Host))destination.Items.Add(r.Host);
    if(!route.Items.Contains(r.Route))route.Items.Add(r.Route);
   }
   DisplayRun(logs.FirstOrDefault());
  }catch(Exception ex){note.Text="Cannot read history. "+ex.Message;}
  finally{updating=false;}
 }
 static async Task<int> PingOne(IPAddress ip){
  if(ip==null)return -1;
  try{using(var p=new Ping()){
   var reply=await p.SendPingAsync(ip,850);
   return reply.Status==IPStatus.Success?(int)reply.RoundtripTime:reply.Status==IPStatus.TimedOut?-1:-2;
  }}catch(PingException){return -2;}catch(System.Security.SecurityException){return -2;}catch(UnauthorizedAccessException){return -2;}
 }
 async Task Probe(){
  var r=new RouteRun{Started=DateTime.Now,Game=game.Text.Trim(),Route=route.Text.Trim(),Gateway=gateway.Text,Host=destination.Text.Trim()};
  if(r.Game==""||r.Route==""||r.Host==""){note.Text="Enter a game label, connection name and one host or IP.";return;}
  if(Manual){RecordGame(r);return;}
  probing=true;stopRequested=false;probe.Text="Stop test";runs.Enabled=game.Enabled=destination.Enabled=route.Enabled=gateway.Enabled=false;
  try{
   note.Text="Resolving target…";
   IPAddress ip,router;
   if(!IPAddress.TryParse(r.Host,out ip))ip=(await Dns.GetHostAddressesAsync(r.Host)).FirstOrDefault(x=>x.AddressFamily==AddressFamily.InterNetwork);
   if(ip==null||ip.AddressFamily!=AddressFamily.InterNetwork||ip.GetAddressBytes()[0]>=224||ip.Equals(IPAddress.Any)){note.Text="Choose one IPv4 host or address.";return;}
   r.Address=ip.ToString();IPAddress.TryParse(r.Gateway,out router);
   for(int i=0;i<Samples;i++){
    if(IsDisposed||stopRequested)break;
    var delay=Task.Delay(1000);
    var pair=await Task.WhenAll(PingOne(ip),PingOne(router));
    if(IsDisposed||stopRequested)break;
    r.Remote.Add(pair[0]);if(router!=null)r.Local.Add(pair[1]);
    DisplayRun(r);probe.Text="Stop   "+(i+1)+" / "+Samples;
    if(i>=2&&r.Remote.All(x=>x==-2)){note.Text="Windows could not send or deliver the probes. Check your network or test another target.";return;}
    if(i+1<Samples)await delay;
   }
   if(IsDisposed)return;
   if(stopRequested){note.Text="Stopped. Partial results were not saved.";return;}
   SaveRun(r);LoadRuns();
  }catch(Exception ex){if(!IsDisposed)note.Text="Test error. "+ex.Message;}
  finally{
   probing=false;
   if(!IsDisposed){probe.Text="Start 60 s test";probe.Enabled=runs.Enabled=game.Enabled=destination.Enabled=route.Enabled=gateway.Enabled=true;}
  }
 }
 void TestNetwork(){
  TestHealth();Switch(true,true);OpenNetwork();if(!networkWindow.Visible||!monitor.Visible||!overview.Visible)throw new Exception("Network window replaced dashboard");
  if(ParseReadings("1 2 3")!=null||ParseReadings("11 12 13 14 15 16 17 18 19 20").Length!=10)throw new Exception("Manual input");
  game.Text="Demo";route.Text="Mudfish";destination.Text="192.0.2.1";gateway.SelectedIndex=0;
  var a=new List<int>{10,12,-1,20,24};
  if(Percentile(a,.5)!=16||Percentile(a,.95)!=24||Jitter(a)!=3||Missing(a)!="20%")throw new Exception("Latency statistics");
  foreach(var label in new[]{"Direct","Mudfish"}){
   var r=new RouteRun{Started=DateTime.Now,Host="192.0.2.1",Address="192.0.2.1",Game="Demo",Route=label,Gateway="Off"};
   for(int j=0;j<Samples;j++){r.Remote.Add((label=="Direct"?130:110)+j%7+(j%17==0?30:0));r.Local.Add(j%3+1);}
   SaveRun(r);
  }
  LoadRuns();DisplayRun(logs.First(x=>x.Route=="Mudfish"));
  if(!comparison.Text.Contains("20 ms lower")||runs.Rows.Count!=2)throw new Exception("Route comparison");
  using(var bmp=new Bitmap(networkWindow.Width,networkWindow.Height)){networkWindow.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));bmp.Save("test-data/network.png");}
  Switch(false,true);if(!networkWindow.Visible||!grid.Visible)throw new Exception("Network tab isolation");
  shownRun.Address="192.0.2.2";DisplayRun(shownRun);
  if(comparison.Text.Contains("lower"))throw new Exception("Cross-target comparison");
  destination.SelectedIndex=0;
  var manual=new RouteRun{Started=DateTime.Now,Host="In-game readings",Address="In-game",Game="Demo",Route="Mudfish",Remote=Enumerable.Repeat(50,10).ToList()};
  SaveRun(manual);LoadRuns();DisplayRun(manual);
  if(stats[3].Text!="N/A"||comparison.Text.Contains("lower"))throw new Exception("Manual source isolation");
  networkWindow.Close();OpenNetwork();if(!networkWindow.Visible)throw new Exception("Reopen network tests");networkWindow.Close();
  var test=Task.Run(()=>PingOne(IPAddress.Loopback));test.Wait(2500);
  File.WriteAllText("test-data/loopback.txt",test.IsCompleted?test.Result.ToString():"Timeout");
 }
}
