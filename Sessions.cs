using System;
using System.Linq;
using System.IO;
using System.Xml.Serialization;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

public class GameRun {
 public string Title;
 public DateTime Started;
 public double Duration,LoadSum,PeakTemp=-1,PeakWatts=-1,Joules,Measured;
 public int Loads;
 public string State="Playing";
 [XmlIgnore]public double Previous=-1;
 [XmlIgnore]public long LastSample;
 public void Sample(double load,double temp,double watts,long stamp){
  if(load>=0){Loads++;LoadSum+=load;}
  PeakTemp=Math.Max(PeakTemp,temp);PeakWatts=Math.Max(PeakWatts,watts);
  double dt=(stamp-LastSample)/1000d;
  if(watts>=0&&Previous>=0&&dt>0&&dt<=6){Measured+=dt;Joules+=(Previous+watts)*dt/2;}
  Previous=watts;LastSample=stamp;
 }
}
public class SessionBook {
 public bool Enabled;
 public List<string> Extras=new List<string>();
 public List<GameRun> History=new List<GameRun>();
}
partial class Harekaze {
 static readonly Dictionary<string,string> titles=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
  {"cs2","Counter-Strike 2"},{"helldivers2","Helldivers 2"},{"re4","Resident Evil 4"},
  {"aces","War Thunder"},{"aces-min-cpu","War Thunder"},{"StarRail","Honkai Star Rail"},
  {"DeltaForceClient-Win64-Shipping","Delta Force"},{"BHDClient-Win64-Shipping","Delta Force"},
  {"Arknights","Arknights"},{"SilverPalaceClient-Win64-Shipping","Silver Palace"},
  {"GenshinImpact","Genshin Impact"},{"YuanShen","Genshin Impact"},{"Cyberpunk2077","Cyberpunk 2077"},
  {"r5apex","Apex Legends"},{"r5apex_dx12","Apex Legends"},{"BF2042","Battlefield 2042"},
  {"RainbowSix","Rainbow Six Siege"},{"RainbowSix_DX11","Rainbow Six Siege"},
  {"left4dead2","Left 4 Dead 2"},{"Lethal Company","Lethal Company"}
 };
 SessionBook book=new SessionBook();
 readonly Dictionary<string,GameRun> playing=new Dictionary<string,GameRun>(StringComparer.OrdinalIgnoreCase);
 readonly Timer sessionTimer=new Timer{Interval=5000};
 readonly Stopwatch gameClock=Stopwatch.StartNew();
 long lastSeen=-1,lastSaved;
 bool checking,closingSession,bookLocked;
 int watchGeneration;
 string sessionNotice="";
 string bookPath{get{return Path.Combine(home,"Sessions","games.xml");}}
 static readonly Lazy<XmlSerializer> bookXmlCache=new Lazy<XmlSerializer>(()=>new XmlSerializer(typeof(SessionBook)));
 static XmlSerializer bookXml {get{return bookXmlCache.Value;}}
 Form journal;
 DataGridView gameRows;
 Label sessionInfo,sessionHint;
 Label[] cards=new Label[3];
 Picker period;
 Button watch;
 ToolStripMenuItem sessionMenu=new ToolStripMenuItem("Game sessions");
 static HashSet<string> MatchedGames(IEnumerable<string> names,IEnumerable<string> custom){
  Dictionary<string,string> extras=null;
  foreach(var exe in custom){
   if(extras==null)extras=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   if(!extras.ContainsKey(exe))extras[exe]=exe;
  }
  var matches=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(string name in names){
   string title;
   if(titles.TryGetValue(name,out title)||extras!=null&&extras.TryGetValue(name,out title))matches.Add(title);
  }
  return matches;
 }
 static IEnumerable<string> Processes(uint foregroundId=0,Action<string> foregroundName=null){
  foreach(var p in Process.GetProcesses())using(p){
   string name=null;
   try{name=p.ProcessName;}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   if(name!=null){
    if(foregroundName!=null&&foregroundId!=0&&p.Id==foregroundId)foregroundName(name);
    yield return name;
   }
  }
 }
 bool fromBackup;
 SessionBook ReadBook(string path){
  using(var f=File.OpenRead(path)){
   var data=(SessionBook)bookXml.Deserialize(f);
   if(data==null||data.History==null||data.Extras==null||data.History.Any(x=>x==null||x.Duration<0||double.IsNaN(x.Duration)||double.IsInfinity(x.Duration)||x.Duration>=(DateTime.MaxValue-x.Started).TotalSeconds))throw new InvalidDataException();
   foreach(var entry in data.History.Where(x=>x.State=="Playing"))entry.State="Interrupted";
   return data;
  }
 }
 void LoadBook(){
  bookLocked=false;fromBackup=false;
  if(!File.Exists(bookPath)&&!File.Exists(bookPath+".bak"))return;
  try{book=ReadBook(bookPath);}
  catch(Exception){
   try{
    book=ReadBook(bookPath+".bak");fromBackup=true;
    book.Enabled=false;sessionNotice="Previous checkpoint recovered. Review history and enable tracking when ready.";
   }catch(Exception){bookLocked=true;book=new SessionBook();sessionNotice="Could not read game history or backup. Tracking disabled to preserve both files.";}
  }
 }
 void SaveBook(){
  if(bookLocked)return;
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(bookPath));
   using(var f=File.Create(bookPath+".tmp"))bookXml.Serialize(f,book);
   if(File.Exists(bookPath))File.Replace(bookPath+".tmp",bookPath,fromBackup?bookPath+".damaged-"+DateTime.UtcNow.Ticks:bookPath+".bak");else File.Move(bookPath+".tmp",bookPath);
   fromBackup=false;
   lastSaved=gameClock.ElapsedMilliseconds;sessionNotice="";
  }catch(Exception){sessionNotice="Could not save session history. Changes are in memory only.";}
 }
 void SetupSessions(){
  trayMenu.Items.Add(sessionMenu);
  sessionMenu.Click+=delegate{RestoreWindow();OpenJournal();};
  sessionTimer.Tick+=delegate{DetectGames();};
  if(!testing){
   Shown+=delegate{LoadBook();UpdateGameWatch();};
   FormClosed+=delegate{closingSession=true;sessionTimer.Stop();if(book.Enabled)AdvanceGames(new HashSet<string>(),gameClock.ElapsedMilliseconds,"App closed");};
  }
  Disposed+=delegate{sessionTimer.Dispose();};
 }
 async void DetectGames(){
  if(checking||!NeedsGameWatch||closingSession)return;
  checking=true;
  int epoch=watchGeneration;
  try{
   var extras=book.Extras.ToArray();
   var foreground=GetForegroundWindow();
   uint pid=0;
   if(foreground!=IntPtr.Zero)GetWindowThreadProcessId(foreground,out pid);
   string activeName=null;
   var found=await Task.Run(()=>MatchedGames(Processes(pid,name=>activeName=name),extras));
   if(IsDisposed||closingSession||epoch!=watchGeneration)return;
   bool playingHere=activeName!=null&&(titles.ContainsKey(activeName)||extras.Contains(activeName,StringComparer.OrdinalIgnoreCase));
   GameDisplay(playingHere&&GetForegroundWindow()==foreground?foreground:IntPtr.Zero,found.Count>0);
   if(DockEnabled)launcher.Game(found.Count>0);
   SyncGameOverlay(found.Count>0);HealthGames(found);
   if(playingHere)CheckHudOrder();
   if(book.Enabled)AdvanceGames(found,gameClock.ElapsedMilliseconds,"Ended");
  }catch(Exception){sessionNotice="Could not check running games. Retrying in five seconds.";}
  finally{checking=false;}
 }
 void AdvanceGames(HashSet<string> found,long now,string reason){
  long gap=lastSeen<0?0:now-lastSeen;
  lastSeen=now;
  bool changed=false;
  foreach(var title in playing.Keys.ToArray()){
   var row=playing[title];
   if(gap>=0&&gap<=15000)row.Duration+=gap/1000d;
   if(!found.Contains(title)||gap>15000){
    row.State=gap>15000?"Interrupted":reason;playing.Remove(title);changed=true;
   }
  }
  foreach(var title in found){
   if(playing.ContainsKey(title))continue;
   var row=new GameRun{Title=title,Started=DateTime.Now};
   playing[title]=row;book.History.Insert(0,row);changed=true;
  }
  if(changed||playing.Count>0&&now-lastSaved>=30000||sessionNotice!=""&&!bookLocked)SaveBook();
  if(closingSession)return;
  SyncSensors();
  sessionMenu.Text=playing.Count==0?"Game sessions":"Playing   /   "+String.Join(", ",playing.Keys).Replace("&","&&");
  if(journal!=null&&!journal.IsDisposed&&journal.Visible&&journal.WindowState!=FormWindowState.Minimized&&(changed||playing.Count>0||sessionNotice!=""))RenderJournal();
 }
 static string PlayTime(double secs){
  var t=TimeSpan.FromSeconds(Math.Max(0,secs));
  return t.TotalHours>=1?((int)t.TotalHours)+"h "+t.Minutes+"m":t.Minutes+"m "+t.Seconds+"s";
 }
 void SetTracking(bool enabled){
  book.Enabled=enabled;watchGeneration++;
  if(book.Enabled){lastSeen=-1;sessionTimer.Start();DetectGames();}
  else{sessionTimer.Enabled=NeedsGameWatch;AdvanceGames(new HashSet<string>(),gameClock.ElapsedMilliseconds,"Stopped");}
  SaveBook();if(journal!=null&&!journal.IsDisposed)RenderJournal();
 }
 void OpenJournal(){
  if(journal!=null&&!journal.IsDisposed){journal.WindowState=FormWindowState.Normal;journal.Activate();return;}
  var f=journal=new DialogFrame{Text="Harekaze   /   Game sessions",ClientSize=new Size(Px(1000),Px(600)),Font=Font,ForeColor=textInk,BackColor=bg,FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false,StartPosition=FormStartPosition.CenterParent};
  Place(f,new UiLabel{Text="Game sessions",Font=new Font("Segoe UI Semibold",20)},24,17,340,50);
  period=new Picker{AccessibleName=UiStrings.Get("Playtime")};
  period.Items.AddRange(new[]{"Last 7 days","Last 30 days","All time"});period.SelectedIndex=0;Place(f,period,438,25,156,32);
  var manage=new SoftButton();StyleButton(manage,"Game list",panel);Place(f,manage,612,19,142,39);
  watch=new SoftButton();Place(f,watch,767,19,209,39);watch.Enabled=!bookLocked;
  sessionInfo=new UiLabel{ForeColor=mint,AutoEllipsis=true};Place(f,sessionInfo,26,78,950,29);
  for(int i=0;i<3;i++){
   Place(f,new UiLabel{Text=new[]{"Playtime","Sessions","Peak GPU temperature"}[i],ForeColor=muted},26+i*322,119,300,26);
   cards[i]=new StatCard{BackColor=panel,Font=new Font("Segoe UI Semibold",18)};
   Place(f,cards[i],24+i*322,150,308,60);
  }
  gameRows=new DataGridView{BackgroundColor=bg,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,ColumnHeadersHeight=Px(36),RowHeadersVisible=false,MultiSelect=false,GridColor=bg,BorderStyle=BorderStyle.None,EnableHeadersVisualStyles=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
  gameRows.CellPainting+=PaintGlassTable;
  gameRows.DefaultCellStyle.BackColor=panel;gameRows.DefaultCellStyle.SelectionBackColor=Tint(panel,mint,24);
  gameRows.ColumnHeadersDefaultCellStyle.BackColor=bg;gameRows.ColumnHeadersDefaultCellStyle.ForeColor=muted;gameRows.RowTemplate.Height=Px(36);
  int[] widths={190,135,100,97,96,86,82,118};
  foreach(var n in new[]{"Game","Started","Duration","GPU load","Peak °C","Avg W","Wh","Status"}){
   var c=gameRows.Columns[gameRows.Columns.Add(n,UiStrings.Get(n))];c.FillWeight=widths[c.Index];c.SortMode=DataGridViewColumnSortMode.NotSortable;
  }
  Place(f,gameRows,24,232,952,277);
  sessionHint=new UiLabel{ForeColor=muted};Place(f,sessionHint,26,523,946,64);
  period.SelectedIndexChanged+=delegate{RenderJournal();};
  manage.Click+=delegate{ManageTitles();};
  watch.Click+=delegate{SetTracking(!book.Enabled);};
  if(testing){f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-25000,-25000);}
  f.Activated+=delegate{RenderJournal();};f.Show(this);RenderJournal();
 }
 void RenderJournal(){
  StyleButton(watch,book.Enabled?"Stop tracking":"Enable tracking",book.Enabled?panel:mint);
  sessionInfo.Text=!book.Enabled?"Tracking off    /    Enable to detect listed games while Harekaze is running.":playing.Count==0?"Tracking on    /    Waiting for a listed game":"Playing    /    "+String.Join("  +  ",playing.Keys);
  var cutoff=period.SelectedIndex==2?DateTime.MinValue:DateTime.Today.AddDays(period.SelectedIndex==0?-6:-29);
  var rows=book.History.Where(x=>x.Started>=cutoff||x.State=="Playing").ToList();
  cards[0].Text=PlayTime(rows.Sum(x=>x.Duration));cards[1].Text=rows.Count.ToString();cards[2].Text=Value(rows.Select(x=>x.PeakTemp).DefaultIfEmpty(-1).Max()," °C");
  var selected=gameRows.CurrentRow==null?null:gameRows.CurrentRow.Tag;
  int first=gameRows.FirstDisplayedScrollingRowIndex;
  gameRows.Rows.Clear();
  foreach(var r in rows){
   int i=gameRows.Rows.Add(r.Title,r.Started.ToString(UiStrings.DatePattern),PlayTime(r.Duration),r.Loads>0?Value(r.LoadSum/r.Loads,"%"):"—",Value(r.PeakTemp,""),r.Measured>0?Value(r.Joules/r.Measured,""):"—",r.Measured>0?(r.Joules/3600).ToString("0.00"):"—",UiStrings.Get(r.State));
   var row=gameRows.Rows[i];row.Tag=r;
   if(r.State=="Playing")row.DefaultCellStyle.ForeColor=mint;
   row.Cells[5].ToolTipText="Measured for "+PlayTime(r.Measured)+"   /   Peak "+Value(r.PeakWatts," W");
   if(selected==r)gameRows.CurrentCell=row.Cells[0];
  }
  if(first>0&&first<rows.Count)gameRows.FirstDisplayedScrollingRowIndex=first;
  sessionHint.Text=sessionNotice!=""?sessionNotice:"Playtime includes background sessions. GPU readings are shared across running games.";
 }
 void ManageTitles(){
  using(var f=new DialogFrame{Text="Tracked game executables",ClientSize=new Size(Px(580),Px(490)),Font=Font,BackColor=bg,ForeColor=textInk,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedSingle}){
   var list=new ListBox{Font=Font,ForeColor=textInk,BackColor=panel,BorderStyle=BorderStyle.None,HorizontalScrollbar=true};
   Place(f,list,18,20,544,345);
   Action refresh=delegate{
    list.Items.Clear();foreach(var name in book.Extras)list.Items.Add("Custom    /    "+name+".exe");
    foreach(var item in titles.OrderBy(x=>x.Value))list.Items.Add(item.Value+"    /    "+item.Key+".exe");
   };refresh();
   Place(f,new UiLabel{Text="Only executable names are saved.",ForeColor=muted},18,366,545,48);
   var add=new SoftButton();StyleButton(add,"Add game…",mint);Place(f,add,18,430,150,40);
   var remove=new SoftButton();StyleButton(remove,"Remove custom game",panel);Place(f,remove,333,430,228,40);remove.Enabled=false;
   list.SelectedIndexChanged+=delegate{remove.Enabled=list.SelectedIndex>=0&&list.SelectedIndex<book.Extras.Count;};
   add.Click+=delegate{
    using(var picker=new OpenFileDialog{Filter="Game executable|*.exe",CheckFileExists=true}){
     if(picker.ShowDialog(f)!=DialogResult.OK)return;
     var name=Path.GetFileNameWithoutExtension(picker.FileName);
     if(titles.ContainsKey(name)||book.Extras.Contains(name,StringComparer.OrdinalIgnoreCase)){MessageBox.Show(f,UiStrings.Get("Already listed."));return;}
     book.Extras.Add(name);SaveBook();refresh();
    }
   };
   remove.Click+=delegate{if(list.SelectedIndex>=0&&list.SelectedIndex<book.Extras.Count){book.Extras.RemoveAt(list.SelectedIndex);SaveBook();refresh();}};
   add.Enabled=!bookLocked;f.ShowDialog(journal);
  }
 }
 void TestSessions(){
  var found=MatchedGames(new[]{"CS2","steam","aces","aces-min-cpu","my.game"},new[]{"my.game"});
  if(found.Count!=3||found.Contains("steam"))throw new Exception("Game matching");
  var aliases=MatchedGames(new[]{"cs2","MY.GAME","my.game"},new[]{"CS2","my.game","MY.GAME"});
  if(aliases.Count!=2||!aliases.Contains("Counter-Strike 2")||!aliases.Contains("my.game"))throw new Exception("Game aliases");
  var real=MatchedGames(Processes(),new[]{"Harekaze"});
  if(!real.Contains("Harekaze"))throw new Exception("Process enumeration");
  book.Enabled=true;AdvanceGames(found,0,"Ended");
  foreach(var row in playing.Values){row.Sample(40,51,100,0);row.Sample(60,60,140,2000);row.Sample(50,53,100,11000);}
  AdvanceGames(found,5000,"Ended");
  AdvanceGames(new HashSet<string>(),10000,"Ended");
  book=new SessionBook();LoadBook();
  if(book.History.Count!=3||book.History.Any(r=>r.Joules!=240||r.Duration!=10||r.PeakTemp!=60||r.State!="Ended"))throw new Exception("Game history");
  AdvanceGames(found,20000,"Ended");AdvanceGames(found,60000,"Ended");
  if(book.History.Count(x=>x.State=="Interrupted")!=3)throw new Exception("Sleep gap");
  AdvanceGames(new HashSet<string>(),65000,"Stopped");
  book.History.Clear();
  foreach(var name in new[]{"Delta Force","War Thunder","Counter-Strike 2","Helldivers 2"}){
   var n=book.History.Count;
   book.History.Add(new GameRun{Title=name,Started=DateTime.Now.AddHours(-2-15*n),Duration=3900-531*n,PeakTemp=63+n,Loads=1,LoadSum=88-n*6,Measured=3800-531*n,Joules=(3800-531*n)*(201-16*n),State="Ended"});
  }
  OpenJournal();
  using(var bmp=new Bitmap(journal.Width,journal.Height)){journal.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));bmp.Save("test-data/sessions.png");}
  journal.Close();book=new SessionBook();
 }
}
