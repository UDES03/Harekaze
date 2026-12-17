using System;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;
using System.Diagnostics;
using System.Collections.Generic;

public class PowerSession {
 public string Game,Profile,Card;
 public DateTime Start;
 public double Seconds,Joules,Peak,PeakTemp=-1,Fps;
 public int Gaps;
 public double Mean {get{return Seconds>0?Joules/Seconds:0;}}
 public void Interval(double from,double to,double dt){
  if(dt<=0||dt>6||from<0||to<0){Gaps++;return;}
  Joules+=dt*(from+to)/2;Seconds+=dt;Peak=Math.Max(Peak,Math.Max(from,to));
 }
}
partial class Harekaze {
 bool recording;
 Form energy;
 PowerSession current;
 Stopwatch elapsed=new Stopwatch();
 double prevSeconds,prevWatts;
 Button record;
 Label totals,insight;
 TextBox workload,profile;
 NumericUpDown fps;
 DataGridView sessions;
 static XmlSerializer energyXml=new XmlSerializer(typeof(PowerSession));
 string SessionDir {get{return Path.Combine(home,"Power");}}
 void OpenEnergy(){
  if(energy!=null&&!energy.IsDisposed){energy.Show();energy.WindowState=FormWindowState.Normal;energy.Activate();return;}
  energy=new DialogFrame{Text="Harekaze   /   GPU efficiency",Font=Font,BackColor=bg,ForeColor=textInk,ClientSize=new Size(Px(940),Px(516)),FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false,StartPosition=FormStartPosition.CenterParent};
  Place(energy,new UiLabel{Text="GPU efficiency",Font=new Font("Segoe UI Semibold",19)},22,14,420,46);
  Place(energy,new UiLabel{Text="Use the same scene, resolution and FPS cap for each run. Apply profiles yourself.",ForeColor=muted},24,65,890,30);
  Place(energy,new UiLabel{Text="Game / test scene"},24,104,245,27);
  Place(energy,new UiLabel{Text="Active profile"},288,104,192,27);
  Place(energy,new UiLabel{Text="Average FPS (0 skips)"},504,104,202,27);
  workload=new TextBox{MaxLength=70,BackColor=panel,ForeColor=textInk};
  profile=new TextBox{Text="Stock",MaxLength=48,BackColor=panel,ForeColor=textInk};
  fps=new NumericUpDown{Maximum=3000,DecimalPlaces=1,BackColor=panel,ForeColor=textInk};
  Place(energy,workload,24,130,245,30);Place(energy,profile,288,130,195,30);Place(energy,fps,504,130,176,30);
  record=new SoftButton();StyleButton(record,"Start session",mint);Place(energy,record,713,116,199,44);
  totals=new UiLabel{Text="Ready    /    Board power uses your sensor interval",BackColor=panel,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(Px(12),0,0,0)};
  Place(energy,totals,24,183,888,48);
  insight=new UiLabel{ForeColor=mint,Text="Enter the measured average FPS before stopping to calculate FPS per watt."};
  Place(energy,insight,24,244,888,35);
  sessions=new DataGridView{ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,BackgroundColor=bg,GridColor=bg,BorderStyle=BorderStyle.None,EnableHeadersVisualStyles=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
  sessions.CellPainting+=PaintGlassTable;
  sessions.ColumnHeadersDefaultCellStyle.BackColor=panel;sessions.ColumnHeadersDefaultCellStyle.ForeColor=muted;
  sessions.DefaultCellStyle.BackColor=panel;sessions.DefaultCellStyle.SelectionBackColor=Tint(panel,mint,24);
  sessions.ColumnHeadersHeight=Px(32);sessions.RowTemplate.Height=Px(30);
  int[] sizes={125,140,110,75,80,80,80,85,65,80};
  foreach(var name in new[]{"Started","Scene","Profile","Time","Avg W","Peak W","Max °C","Wh","FPS","FPS/W"}){
   var col=sessions.Columns[sessions.Columns.Add(name,name)];col.FillWeight=sizes[col.Index];col.SortMode=DataGridViewColumnSortMode.NotSortable;
  }
  Place(energy,sessions,24,280,888,215);
  record.Click+=delegate{if(recording)FinishEnergy();else StartEnergy();};
  energy.FormClosing+=delegate(object o,FormClosingEventArgs a){if(recording&&a.CloseReason==CloseReason.UserClosing){a.Cancel=true;energy.Hide();}};
  if(testing){energy.StartPosition=FormStartPosition.Manual;energy.Location=new Point(-25000,-25000);energy.ShowInTaskbar=false;}
  energy.Show(this);LoadEnergy();
 }
 void StartEnergy(){
  if(workload.Text.Trim()==""||profile.Text.Trim()==""){insight.Text="Enter a test scene and profile name.";return;}
  current=new PowerSession{Game=workload.Text.Trim(),Profile=profile.Text.Trim(),Start=DateTime.Now};
  recording=true;prevSeconds=-1;elapsed.Restart();pause.Enabled=profile.Enabled=workload.Enabled=false;
  tray.Text="Harekaze  /  Recording GPU power";record.Text="Stop and save";totals.Text="Waiting for GPU power readings…";insight.Text="Recording    /    Minimise while playing. Reopen via Menu to stop before exiting Harekaze.";
  if(!running)Sampling(true);else SyncSensors();
 }
 void AddEnergy(Reading r){
  double t=elapsed.Elapsed.TotalSeconds;
  if(prevSeconds>=0)current.Interval(prevWatts,r.Watts,t-prevSeconds);
  current.Card=r.Card;current.PeakTemp=Math.Max(current.PeakTemp,r.Temp);
  prevSeconds=t;prevWatts=r.Watts;
  totals.Text=r.Watts<0?"Board power unavailable. Check NVIDIA driver support.":string.Format("{0:0} s sampled     /     {1:0.0} W average     /     {2:0} W peak     /     {3:0.000} Wh     /     {4} intervals skipped",current.Seconds,current.Mean,current.Peak,current.Joules/3600,current.Gaps);
 }
 void FinishEnergy(){
  recording=false;tray.Text="Harekaze";elapsed.Stop();pause.Enabled=profile.Enabled=workload.Enabled=true;record.Text="Start session";
  if(!hardwareActive&&!hud.Visible)Sampling(false);else SyncSensors();
  current.Fps=(double)fps.Value;fps.Value=0;
  if(current.Seconds<5||current.Mean<=0){insight.Text="No session saved. Allow at least 10 seconds with available GPU power.";return;}
  try{
   Directory.CreateDirectory(SessionDir);
   var file=Path.Combine(SessionDir,Guid.NewGuid()+".xml");
   using(var f=File.Create(file+".tmp"))energyXml.Serialize(f,current);
   File.Move(file+".tmp",file);
   insight.Text="Session saved locally. Compare against Stock using the same test scene.";
   LoadEnergy();
  }catch(Exception ex){insight.Text="Save failed. "+ex.Message;}
 }
 void LoadEnergy(){
  sessions.Rows.Clear();if(!Directory.Exists(SessionDir))return;
  var list=new List<PowerSession>();
  try{
   foreach(var file in Directory.GetFiles(SessionDir,"*.xml")){
    try{using(var f=File.OpenRead(file))list.Add((PowerSession)energyXml.Deserialize(f));}catch(InvalidOperationException){}
   }
   foreach(var s in list.OrderByDescending(x=>x.Start)){
    int i=sessions.Rows.Add(s.Start.ToString("dd MMM HH:mm"),s.Game,s.Profile,s.Seconds.ToString("0")+" s",s.Mean.ToString("0.0"),s.Peak.ToString("0"),Value(s.PeakTemp,""),(s.Joules/3600).ToString("0.00"),s.Fps>0?s.Fps.ToString("0.#"):"—",s.Fps>0&&s.Mean>0?(s.Fps/s.Mean).ToString("0.00"):"—");
    sessions.Rows[i].Cells[0].ToolTipText=s.Card+" / "+s.Gaps+" skipped intervals";
   }
   var latest=list.OrderByDescending(x=>x.Start).FirstOrDefault();
   if(latest==null||latest.Profile.Equals("Stock",StringComparison.OrdinalIgnoreCase))return;
   var stock=list.Where(x=>x.Profile.Equals("Stock",StringComparison.OrdinalIgnoreCase)&&x.Game==latest.Game&&x.Card==latest.Card&&x.Mean>0).OrderByDescending(x=>x.Start).FirstOrDefault();
   if(stock!=null)insight.Text="Latest vs Stock    /    Mean power "+(latest.Mean/stock.Mean-1).ToString("+0.0%;-0.0%;0%")+(latest.Fps>0&&stock.Fps>0?"    /    FPS per watt "+(latest.Fps*stock.Mean/(stock.Fps*latest.Mean)-1).ToString("+0.0%;-0.0%;0%"):"");
  }catch(Exception ex){insight.Text="History unavailable. "+ex.Message;}
 }
 void TestEnergy(){
  var model=new PowerSession();model.Interval(80,120,2);model.Interval(120,100,20);
  if(model.Mean!=100||model.Joules!=200||model.Gaps!=1)throw new Exception("Power integration");
  OpenEnergy();workload.Text="Demo";StartEnergy();
  var watch=Stopwatch.StartNew();
  while(current.Seconds<5&&watch.Elapsed.TotalSeconds<12){Application.DoEvents();System.Threading.Thread.Sleep(40);}
  FinishEnergy();if(sessions.Rows.Count!=1)throw new Exception("GPU session: "+insight.Text);
  using(var bmp=new Bitmap(energy.Width,energy.Height)){energy.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));bmp.Save("test-data/energy.png");}
  energy.Close();
 }
}
