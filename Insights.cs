using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading.Tasks;

partial class Harekaze {
 const long GiB=1073741824L;
 readonly Timer capacityTimer=new Timer{Interval=300000};
 readonly Timer schedule=new Timer{Interval=60000};
 readonly CheckBox daily=new UiCheck{Text="Daily folder scan",Cursor=Cursors.Hand};
 readonly Label growth=new UiLabel{AutoEllipsis=true};
 readonly Panel overview=new Panel();
 readonly SummaryButton[] summary=new SummaryButton[3];
 System.Threading.CancellationTokenSource autoScan;
 bool readingSpace,scanningDisk,loadingHistory,checkingSchedule;
 DateTime? latestScan;
 DateTime retryAfter;
 string manualOnly{get{return Path.Combine(home,"manual-storage.flag");}}
 string spaceText="Checking free space";
 bool lowSpace;
 class SummaryButton:InteractiveButton{
  public string Caption,Value;
  public bool Warning;
  public SummaryButton(){
   SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
   Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(bg);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   var rect=new Rectangle(1,1,Width-3,Height-3);
   Color tone=Warning?amber:mint;
   if(daylight)DayCard(g,rect);
   else if(glass)Pane(g,rect,panel,true);
   else SurfaceFrame(g,rect,panel,Px(6));
   HighlightFace(g,Px(FlatStyleActive?6:10));if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(rect,-3,-3),textInk,bg);

   DrawCaption(g,Caption,new Rectangle(Px(14),Px(6),Width-Px(44),Px(22)),tone,ContentAlignment.MiddleLeft);
   if(!daylight)using(var arrow=new Pen(tone,1.5f*scale)){
    int x=Width-Px(18),y=Height/2;
    g.DrawLines(arrow,new[]{new Point(x-Px(3),y-Px(4)),new Point(x+Px(1),y),new Point(x-Px(3),y+Px(4))});
   }
   DrawCaption(g,Value,new Rectangle(Px(14),Px(29),Width-Px(44),Px(24)),Warning?amber:textInk,ContentAlignment.MiddleLeft);
  }
 }
 void SetupOverview(){
  Place(this,overview,28,633,1064,64,AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom);
  for(int j=0;j<3;j++){
   var item=summary[j]=new SummaryButton{Caption=new[]{"Storage","Connection","Devices"}[j]};
   overview.Controls.Add(item);
  }
  summary[0].Click+=delegate{if(!grid.Visible)Switch(false,false);};
  summary[1].Click+=delegate{OpenHealth();};
  summary[2].Click+=delegate{OpenPeripherals();};
  Action layout=delegate{
   int step=(overview.Width+Px(12))/3;
   for(int i=0;i<3;i++)summary[i].SetBounds(step*i,0,step-Px(12),overview.Height);
  };
  overview.Resize+=delegate{layout();};layout();
  monitor.VisibleChanged+=delegate{overview.Visible=monitor.Visible;if(monitor.Visible)UpdateOverview();};
  UpdateOverview();
 }
 void Summary(int i,string value,bool warning=false){
  var c=summary[i];if(c.Value==value&&c.Warning==warning)return;
  c.Value=value;c.Warning=warning;c.AccessibleName=c.Caption+" "+value;hints.SetToolTip(c,value);c.Invalidate();
 }
 void UpdateOverview(){
  if(summary[2]==null||IsDisposed||Disposing)return;
  summary[0].Caption=lowSpace?"Storage   |   Low space":"Storage";
  Summary(0,spaceText,lowSpace);
  var r=currentWindow;
  if(healthMode==2)Summary(1,"Monitoring off");
  else if(r!=null&&r.Remote.Count>0){
   int last=r.Remote.Last();
   Summary(1,last<0?(last==-2?"Probe error":UiStrings.Get("No reply from 1.1.1.1").Replace("1.1.1.1",publicTarget.ToString())):Ms(last)+"   |   Jitter "+Ms(Jitter(r.Remote))+"   |   "+NoReply(r.Remote)+" missed",last<0||Jitter(r.Remote)>10);
  }else if(windows.Count>0&&windows[0].Address==publicTarget.ToString()){
   var prior=windows[0];Summary(1,"Last "+prior.Started.ToString(UiStrings.DatePattern)+"   |   Median "+Ms(Percentile(prior.Remote,.5)));
  }else Summary(1,pulse.Enabled?UiStrings.Get("Checking 1.1.1.1").Replace("1.1.1.1",publicTarget.ToString()):"Ready for games");
  var liveDevices=devices.Values.Where(x=>x.Level>=0).OrderBy(x=>x.Level).ToList();
  if(liveDevices.Count==0)Summary(2,deviceTimer.Enabled?(scanning?"Checking batteries":"No live batteries"):"Open to check batteries");
  else{
   var first=liveDevices[0];
   Summary(2,string.Join("   |   ",liveDevices.Select(x=>PinName(x.Key)+" "+x.Level+"%")),threshold>0&&first.Level<=threshold);
  }
 }
 class Volume{
  public string Name;public long Free,Total;
  public bool Low{get{return Total>0&&(Free<10*GiB||Free/(double)Total<.10);}}
 }
 static List<Volume> Volumes(){
  var result=new List<Volume>();
  foreach(string root in new[]{"C","D"})try{
   var d=new DriveInfo(root);
   if(d.DriveType==DriveType.Fixed&&d.IsReady&&d.TotalSize>0)result.Add(new Volume{Name=root,Free=d.AvailableFreeSpace,Total=d.TotalSize});
  }catch(IOException){}catch(UnauthorizedAccessException){}
  return result;
 }
 void ApplySpace(List<Volume> result){
   lowSpace=result.Any(d=>d.Low);
   drives.ForeColor=lowSpace?amber:muted;
   drives.Text=string.Join("        ",result.Select(d=>d.Name+"   "+FormatBytes(d.Free)+" free   /   "+(1-d.Free/(double)d.Total).ToString("P0")+" used"+(d.Low?"   |   Low space":"")));
   spaceText=string.Join("   |   ",result.OrderByDescending(d=>d.Low).Select(d=>d.Name+"   "+(d.Free/(double)GiB).ToString("0.#")+" GiB free"));
   if(result.Count==0)drives.Text=spaceText="Drive space unavailable";
   UpdateOverview();
 }
 async void ReadSpace(){
  if(readingSpace||IsDisposed)return;
  readingSpace=true;
  try{
   var result=await Task.Run(()=>Volumes());if(IsDisposed)return;
   ApplySpace(result);
  }catch(Exception){spaceText="Drive space unavailable";}
  finally{readingSpace=false;UpdateOverview();}
 }
 static string GrowthText(IEnumerable<Entry> items,Snapshot prior){
  if(prior.Time==default(DateTime))return "First snapshot saved. Changes will appear after the next scan.";
  var biggest=items.Select(x=>new{Folder=x,Change=Delta(x,prior)}).Where(x=>x.Change>=GiB).OrderByDescending(x=>x.Change).FirstOrDefault();
  string since=" since "+prior.Time.ToString(UiStrings.DatePattern);
  return biggest==null?"No measured folder growth of 1 GiB or more"+since:
   "Largest increase   /   "+TitleOf(biggest.Folder)+" grew by "+FormatBytes(biggest.Change.Value)+since;
 }
 void ShowGrowth(Snapshot prior){
  growth.Text=GrowthText(rows,prior);growth.ForeColor=muted;hints.SetToolTip(growth,growth.Text);
 }
 static bool Due(DateTime now,DateTime latest){return latest==default(DateTime)||now-latest>=TimeSpan.FromHours(24);}
 void SetupInsights(bool test){
  Place(this,daily,684,81,192,34,AnchorStyles.Top|AnchorStyles.Right);
  Place(this,growth,28,115,1055,28,AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right);
  daily.Checked=test||!File.Exists(manualOnly);
  if(test)return;
  daily.CheckedChanged+=delegate{
   if(!daily.Checked&&autoScan!=null)autoScan.Cancel();
   try{
    Directory.CreateDirectory(home);
    if(daily.Checked)File.Delete(manualOnly);else File.WriteAllText(manualOnly,"manual");
   }catch(Exception){status.Text="Unable to save daily scan preference.";}
  };
  capacityTimer.Tick+=delegate{ReadSpace();};
  schedule.Tick+=delegate{CheckSchedule();};
  Shown+=delegate{
   ReadSpace();capacityTimer.Start();schedule.Start();
  };
  Disposed+=delegate{if(autoScan!=null)autoScan.Cancel();capacityTimer.Dispose();schedule.Dispose();};
 }
 bool CanSchedule(){
  return !IsDisposed&&!Disposing&&daily.Checked&&!scanningDisk&&!loadingHistory&&DateTime.Now>=retryAfter&&detected==""&&playing.Count==0;
 }
 async void CheckSchedule(){
  if(checkingSchedule||!CanSchedule())return;
  checkingSchedule=true;
  try{
   if(!latestScan.HasValue){
    var folder=home;
    var latest=await Task.Run(()=>LatestScan(folder));
    if(!latestScan.HasValue)latestScan=latest;
   }
   if(CanSchedule()&&Due(DateTime.Now,latestScan.Value))Run(true);
  }catch(IOException){retryAfter=DateTime.Now.AddMinutes(5);}
   catch(UnauthorizedAccessException){retryAfter=DateTime.Now.AddMinutes(5);}
  finally{checkingSchedule=false;}
 }
 async void OpenStorage(bool scanIfEmpty=true){
  if(loadingHistory||scanningDisk||IsDisposed)return;
  loadingHistory=true;scan.Enabled=folders.Enabled=false;
  try{
   var folder=home;
   var snapshots=await Task.Run(()=>ReadSnapshots(folder).ToList());
   if(IsDisposed||Disposing)return;
   latestScan=snapshots.Count==0?DateTime.MinValue:snapshots[0].Time;
   LoadHistory(snapshots);started=true;
  }catch(IOException ex){if(!IsDisposed)status.Text=ex.Message;return;}
   catch(UnauthorizedAccessException ex){if(!IsDisposed)status.Text=ex.Message;return;}
  finally{loadingHistory=false;if(!IsDisposed)scan.Enabled=folders.Enabled=true;}
  if(history.Count==0){if(grid.Visible&&scanIfEmpty)Run();else started=false;}else ReadSpace();
 }
 async void Run(bool automatic=false){
  if(scanningDisk||loadingHistory||IsDisposed)return;
  scanningDisk=true;scan.Enabled=folders.Enabled=false;status.Text="Scanning game libraries and caches…";
  ReadSpace();
  try{
   if(automatic){
    autoScan=new System.Threading.CancellationTokenSource();
    var extras=book.Extras.ToArray();
    if(await Task.Run(()=>MatchedGames(Processes(),extras).Count>0)){
     status.Text="Daily scan deferred while gaming.";return;
    }
   }
   var token=automatic?autoScan.Token:System.Threading.CancellationToken.None;
   var snap=await Task.Run(()=>Collect(token));
   if(IsDisposed)return;token.ThrowIfCancellationRequested();
   Save(snap);latestScan=snap.Time;
   if(started){
    history.Insert(0,snap);LoadHistory(history);
   }
  }catch(OperationCanceledException){if(!IsDisposed)status.Text="Automatic scan paused.";}
  catch(Exception ex){retryAfter=DateTime.Now.AddMinutes(30);if(!IsDisposed)status.Text=ex.Message;}
  finally{
   if(autoScan!=null){autoScan.Dispose();autoScan=null;}
   scanningDisk=false;if(!IsDisposed){
    scan.Enabled=folders.Enabled=true;
    if(!started&&grid.Visible)OpenStorage(false);
   }
  }
 }
 void TestInsights(){
  var now=DateTime.Now;
  if(Due(now,now.AddHours(-23))||!Due(now,now.AddDays(-1)))throw new Exception("Storage schedule");
  if(!new Volume{Total=500*GiB,Free=40*GiB}.Low||new Volume{Total=100*GiB,Free=30*GiB}.Low)throw new Exception("Capacity");
  var a=new Snapshot{Time=now};a.Items.Add(new Entry{Path=@"C:\sample",Bytes=GiB});
  var b=new Entry{Path=@"C:\sample",Bytes=3*GiB};
  if(!GrowthText(new[]{b},a).Contains("sample grew"))throw new Exception("Growth insight");
  b.Skipped=1;if(GrowthText(new[]{b},a).Contains("sample grew"))throw new Exception("Partial growth");
  ApplySpace(Volumes());
  Switch(true,true);
  started=true;summary[0].PerformClick();
  if(!grid.Visible||overview.Visible)throw new Exception("Storage shortcut");
  Switch(true,true);summary[1].PerformClick();
  if(!health.Visible||overview.Visible)throw new Exception("Connection shortcut");
 }
}
