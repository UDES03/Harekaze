using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

public class BatterySample {
 public string Key,Source;
 public DateTime When;
 public int Level;
}
partial class Harekaze {
 class Peripheral {
  public string Key,Name,Status;
  public int Count,Level=-1;
  public bool Readable; public DateTime ReadAt;
 }
 readonly Dictionary<string,Peripheral> devices=new Dictionary<string,Peripheral>();
 readonly List<BatterySample> recent=new List<BatterySample>();
 readonly HashSet<string> warned=new HashSet<string>();
 readonly Timer deviceTimer=new Timer{Interval=60000};
 readonly ToolStripMenuItem peripheralMenu=new ToolStripMenuItem("Peripherals…");
 const string Beast="VID_36A7&PID_A887";
 Panel peripheralWindow;
 bool sideTools;
 DataGridView deviceList;
 Label help,batteryLog;
 Button readScreen;
 NumericUpDown manual;
 bool scanning,refreshPending;
 Label scanNote;
 string lastCheck="";
 void ScanNote(string text){
  lastCheck=text;
  if(scanNote!=null&&!scanNote.IsDisposed)scanNote.Text=text;
 }
 string deviceFolder {get{return Path.Combine(home,"Peripherals");}}
 string samplesFile {get{return Path.Combine(deviceFolder,"history.xml");}}
 static readonly Lazy<XmlSerializer> batteryXmlCache=new Lazy<XmlSerializer>(()=>new XmlSerializer(typeof(List<BatterySample>)));
 static XmlSerializer batteryXml {get{return batteryXmlCache.Value;}}
 readonly Dictionary<string,string> names=new Dictionary<string,string>();
 int threshold=15;
 bool hideEmpty=true;
 const string HarpeName="ROG Harpe Ace Mini",HarpeShort="Harpe Ace";
 static bool HarpeChannel(string key){return key.StartsWith("VID_0B05&PID_1ACE/31D2",StringComparison.OrdinalIgnoreCase);}
 string pretty(Peripheral d){string n;return names.TryGetValue(d.Key,out n)?n:HarpeChannel(d.Key)&&d.Name.StartsWith("Omni mouse")?HarpeName:d.Name;}
 string prefsFile{get{return Path.Combine(deviceFolder,"preferences.txt");}}
 void SavePreferences(){
  if(testing)return;
  try{
   Directory.CreateDirectory(deviceFolder);
   File.WriteAllLines(prefsFile,new[]{threshold.ToString(),hideEmpty.ToString()}.Concat(names.Select(n=>n.Key+"="+n.Value)));
  }catch(Exception){if(help!=null&&!help.IsDisposed)help.Text="Could not save preferences.";}
 }
 void RenameDevice(){
  var key=SelectedKey();if(key==null||!devices.ContainsKey(key))return;
  using(var form=new DialogFrame{Text="Device name",ClientSize=new Size(Px(408),Px(135)),StartPosition=FormStartPosition.CenterParent,BackColor=bg,ForeColor=textInk,Font=Font,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
   var input=new TextBox{Text=pretty(devices[key]),MaxLength=32,BackColor=panel,ForeColor=textInk};
   Place(form,input,20,22,366,32);
   var ok=new SoftButton{DialogResult=DialogResult.OK};StyleButton(ok,"Save",mint);Place(form,ok,264,73,120,39);
   form.AcceptButton=ok;
   if(form.ShowDialog(this)!=DialogResult.OK)return;
   if(input.Text.Trim()=="")names.Remove(key);else names[key]=input.Text.Trim();
   SavePreferences();RenderDevices(key);
  }
 }
 void SetupPeripherals(){
  if(!testing&&File.Exists(prefsFile))try{
   var lines=File.ReadAllLines(prefsFile);int n;bool b;
   if(lines.Length>=2&&int.TryParse(lines[0],out n)&&n>=0&&n<=100&&bool.TryParse(lines[1],out b)){
    threshold=n;hideEmpty=b;
    foreach(var line in lines.Skip(2)){int i=line.IndexOf("=");if(i>0)names[line.Substring(0,i)]=line.Substring(i+1);}
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
  SetupPins();
  deviceTimer.Tick+=delegate{ScanDevices();};
  Disposed+=delegate{deviceTimer.Dispose();};
 }
 void OpenPeripherals(){
  foreach(var c in diskControls)c.Visible=false;
  health.Visible=false;monitor.Visible=pause.Visible=reset.Visible=false;hardwareActive=false;
  if(!hud.Visible&&running)Sampling(false);
  StyleButton(netButton,"Connection",panel);StyleButton(live,"Overview",panel);StyleButton(storage,"Storage",panel);StyleButton(gear,"Devices",mint);
  if(peripheralWindow!=null&&!peripheralWindow.IsDisposed){
   peripheralWindow.Show();if(!deviceTimer.Enabled)EnableBattery();else ScanDevices();RenderDevices(SelectedKey());return;
  }
  var f=peripheralWindow=new Panel{BackColor=bg,ForeColor=textInk,AutoScroll=false};
  f.Paint+=PaintPage;Controls.Add(f);
  Place(f,new UiLabel{Text="Devices",Font=new Font("Segoe UI Semibold",19)},0,0,300,49);
  var refresh=new SoftButton();StyleButton(refresh,"Refresh",panel);Place(f,refresh,870,20,136,38);
  scanNote=new UiLabel{Text=lastCheck,ForeColor=muted,TextAlign=ContentAlignment.MiddleRight};
  Place(f,scanNote,322,20,253,38);
  refresh.Click+=delegate{ScanDevices(true);};
  var hide=new UiCheck{Text="Hide empty Omni channels",Checked=hideEmpty};Place(f,hide,593,20,270,38);
  hide.CheckedChanged+=delegate{hideEmpty=hide.Checked;SavePreferences();RenderDevices(SelectedKey());};
  deviceList=new SakuraGrid{ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,BackgroundColor=bg,GridColor=bg,BorderStyle=BorderStyle.None,EnableHeadersVisualStyles=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false};
  deviceList.Name="DevicesTable";deviceList.DefaultCellStyle.BackColor=panel;deviceList.DefaultCellStyle.SelectionBackColor=Tint(panel,mint,16);deviceList.DefaultCellStyle.SelectionForeColor=textInk;
  deviceList.ColumnHeadersDefaultCellStyle.BackColor=panel;deviceList.ColumnHeadersDefaultCellStyle.ForeColor=mint;
  deviceList.ColumnHeadersHeight=Px(31);deviceList.RowTemplate.Height=Px(34);
  int[] widths={275,125,135,165,120,116};
  foreach(var col in new[]{"Device / receiver","USB ID","Battery","Source","Updated","Taskbar"}){
   var c=deviceList.Columns[deviceList.Columns.Add(col,UiStrings.Get(col))];c.Width=Px(widths[c.Index]);c.SortMode=DataGridViewColumnSortMode.NotSortable;
  }
  Place(f,deviceList,24,73,982,281);
  deviceList.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
  foreach(DataGridViewColumn col in deviceList.Columns)col.FillWeight=widths[col.Index];
  deviceList.CellClick+=(sender,e)=>{if(e.RowIndex>=0&&e.ColumnIndex==5)TogglePin((string)deviceList.Rows[e.RowIndex].Tag);};
  deviceList.KeyDown+=(sender,e)=>{if(e.KeyCode==Keys.Space&&SelectedKey()!=null){e.SuppressKeyPress=true;TogglePin(SelectedKey());}};
  deviceList.CellMouseEnter+=(sender,e)=>{deviceList.Cursor=e.ColumnIndex==5&&e.RowIndex>=0?Cursors.Hand:Cursors.Default;};
  batteryLog=new UiLabel{ForeColor=mint,AutoEllipsis=true};Place(f,batteryLog,24,368,875,30);
  deviceList.CellFormatting+=delegate(object sender,DataGridViewCellFormattingEventArgs e){
   if(e.ColumnIndex==3||e.ColumnIndex==5)e.Value=UiStrings.Get(e.Value as string);
   if(e.ColumnIndex==2&&UiStrings.Active!="en-AU"&&e.Value is string)e.Value=((string)e.Value).Replace("(saved)",UiStrings.Active=="ja-JP"?"(前回)":"(上次)");
  };
  deviceList.CellPainting+=PaintGlassTable;
  deviceList.SelectionChanged+=delegate{UpdateLog();};
  manual=new NumericUpDown{Minimum=0,Maximum=100,Value=50,BackColor=panel,ForeColor=textInk};
  Place(f,manual,24,566,84,33);
  var add=new SoftButton();StyleButton(add,"Save reading",panel);Place(f,add,119,565,178,40);
  add.Click+=delegate{var key=SelectedKey();if(key!=null){Remember(key,(int)manual.Value,"Manual");RenderDevices(key);}};
  var rename=new SoftButton();StyleButton(rename,"Rename",panel);Place(f,rename,24,405,116,40);rename.Click+=delegate{RenameDevice();};
  readScreen=new SoftButton();StyleButton(readScreen,"Read WLmouse display",mint);Place(f,readScreen,312,565,277,40);
  readScreen.Click+=async delegate{await ReadDisplay();};
  help=new UiLabel{ForeColor=muted,Text="WLmouse capture reads the visible battery percentage after 5 seconds."};
  string instructions=help.Text;help.Text="";
  Place(f,help,24,513,976,42);
  var advanced=new SoftButton();StyleButton(advanced,"Troubleshooting",panel);Place(f,advanced,165,405,215,40);
  bool extra=false;
  var manualField=manual.Parent.Parent;
  manualField.Visible=add.Visible=readScreen.Visible=false;
  Action arrange=null;
  advanced.Click+=delegate{
   extra=!extra;manualField.Visible=add.Visible=readScreen.Visible=extra;
   advanced.Text=extra?"Hide troubleshooting":"Troubleshooting";
   help.Text=extra?instructions:"";
   arrange();
  };
  var lowLabel=new UiLabel{Text="Low battery (%)",ForeColor=muted};
  var gapLabel=new UiLabel{Text="Tray gap (px)",ForeColor=muted};
  var historyTitle=new UiLabel{Text="Recent readings",ForeColor=muted};
  f.Controls.AddRange(new Control[]{lowLabel,gapLabel,historyTitle});
  var limit=new NumericUpDown{Minimum=0,Maximum=100,Value=threshold,BackColor=panel,ForeColor=textInk};
  Place(f,limit,0,0,80,34);
  limit.ValueChanged+=delegate{threshold=(int)limit.Value;warned.Clear();SavePreferences();deviceList.Invalidate();UpdateStrip();};
  var gap=new NumericUpDown{Minimum=0,Maximum=900,Value=trayGap,BackColor=panel,ForeColor=textInk};
  Place(f,gap,0,0,94,34);
  gap.ValueChanged+=delegate{trayGap=(int)gap.Value;SavePins();UpdateStrip();};
  var lowField=limit.Parent.Parent;var gapField=gap.Parent.Parent;
  hints.SetToolTip(lowLabel,"Set to 0 to disable alerts");
  var clear=new SoftButton();StyleButton(clear,"Clear pins",panel);f.Controls.Add(clear);
  clear.Click+=delegate{pins.Clear();SavePins();RenderDevices(SelectedKey());};
  arrange=FitPage(f,delegate(int w,int h,bool wide){
   int space=Px(12),button=Px(38),number=Px(34),top=Px(61);
   int rail=wide?Math.Min(Px(420),Math.Max(Px(328),w/4)):0;
   int left=w-rail,tableWidth=wide?left-Px(22):w;
   refresh.SetBounds(w-Px(136),Px(6),Px(136),button);
   hide.SetBounds(refresh.Left-Px(257),Px(6),Px(245),button);
   scanNote.SetBounds(Px(300),Px(6),hide.Left-Px(316),button);
   if(wide){
    deviceList.SetBounds(0,top,tableWidth,h-top);
    historyTitle.SetBounds(left,top,rail,Px(27));
    batteryLog.SetBounds(left,historyTitle.Bottom+Px(4),rail,extra?Math.Max(Px(24),Math.Min(Px(99),h-Px(461))):Px(99));
    batteryLog.AutoEllipsis=false;
    int half=(rail-space)/2,y=batteryLog.Bottom+Px(8);
    rename.SetBounds(left,y,half,button);
    clear.SetBounds(left+half+space,y,rail-half-space,button);
    y+=button+Px(15);
    lowLabel.SetBounds(left,y,rail-Px(112),number);
    lowField.SetBounds(w-Px(96),y,Px(96),number);
    y+=number+space;
    gapLabel.SetBounds(left,y,rail-Px(112),number);
    gapField.SetBounds(w-Px(96),y,Px(96),number);
    y+=number+Px(16);
    advanced.SetBounds(left,y,rail,button);
    y+=button+space;
    manualField.SetBounds(left,y,Px(84),number);
    add.SetBounds(left+Px(96),y,rail-Px(96),number);
    readScreen.SetBounds(left,add.Bottom+space,rail,button);
    int helpTop=(extra?readScreen.Bottom:advanced.Bottom)+Px(7);
    help.SetBounds(left,helpTop,rail,Math.Max(Px(46),h-helpTop));
   }else{
    int footer=h-Px(extra?176:126);
    deviceList.SetBounds(0,top,w,footer-top-Px(9));
    historyTitle.SetBounds(0,footer,Px(139),Px(29));
    batteryLog.AutoEllipsis=true;
    batteryLog.SetBounds(Px(145),footer,w-Px(145),Px(29));
    int y=footer+Px(37);
    rename.SetBounds(0,y,Px(110),button);
    advanced.SetBounds(Px(122),y,Px(195),button);
    clear.SetBounds(w-Px(135),y,Px(135),button);
    int mid=(advanced.Right+clear.Left-Px(466))/2;
    lowLabel.SetBounds(mid,y,Px(129),button);
    lowField.SetBounds(mid+Px(133),y+Px(2),Px(80),number);
    gapLabel.SetBounds(mid+Px(242),y,Px(118),button);
    gapField.SetBounds(mid+Px(364),y+Px(2),Px(94),number);
    help.SetBounds(0,y+button+Px(6),w,Px(40));
    int last=h-button;
    manualField.SetBounds(0,last+Px(2),Px(84),number);
    add.SetBounds(Px(96),last,Px(160),button);
    readScreen.SetBounds(Px(268),last,Px(250),button);
   }
   sideTools=wide;UpdateLog();
  });
  if(!testing){if(!deviceTimer.Enabled)EnableBattery();else ScanDevices();RenderDevices(null);}
 }
 void LoadSamples(){
  if(!File.Exists(samplesFile))return;
  try{using(var file=File.OpenRead(samplesFile))recent.AddRange((List<BatterySample>)batteryXml.Deserialize(file));}
  catch(Exception){if(help!=null&&!help.IsDisposed)help.Text="Could not read local battery history.";}
 }
 void Remember(string key,int level,string source){
  if(level<0||level>100)return;
  var old=recent.LastOrDefault(x=>x.Key==key);
  if(source=="Live HID"&&old!=null&&old.Source==source&&old.Level==level&&(DateTime.Now-old.When).TotalMinutes<30)return;
  recent.Add(new BatterySample{Key=key,Level=level,When=DateTime.Now,Source=source});
  if(recent.Count>500)recent.RemoveRange(0,recent.Count-500);
  try{
   Directory.CreateDirectory(deviceFolder);
   using(var file=File.Create(samplesFile+".tmp"))batteryXml.Serialize(file,recent);
   if(File.Exists(samplesFile))File.Replace(samplesFile+".tmp",samplesFile,null);else File.Move(samplesFile+".tmp",samplesFile);
  }catch(Exception){if(help!=null&&!help.IsDisposed)help.Text="Could not save local history.";}
 }
 static void Observe(Dictionary<string,Peripheral> found,string key,string title,string info){
  Peripheral d;
  if(!found.TryGetValue(key,out d)){
   d=new Peripheral{Key=key,Name=key==Beast?"WLmouse Beast X 4K":key.Contains("0B05")?"ASUS device":"WLmouse device"};
   found[key]=d;
  }
  d.Count++;
  if(title.Length>0&&key!=Beast)d.Name=title;
  if(info.StartsWith("usage"))d.Readable=true;
  var m=Regex.Match(info,@"Battery (\d{1,3})%");
  if(m.Success&&int.Parse(m.Groups[1].Value)<=100)d.Level=int.Parse(m.Groups[1].Value);
 }
 static Dictionary<string,List<Tuple<string,string>>> ListInterfaces(){
  var groups=new Dictionary<string,List<Tuple<string,string>>>();
  string report=Devices.Scan(null,null,(id,path)=>{
   string key=id.Substring(0,17);
   if(key=="VID_0B05&PID_1ACE"&&(id.EndsWith("&MI_02&COL02")||id.EndsWith("&MI_02&COL03")))key+="/"+Devices.ReceiverKey(path);
   List<Tuple<string,string>> group;
   if(!groups.TryGetValue(key,out group))groups[key]=group=new List<Tuple<string,string>>();
   group.Add(Tuple.Create(id,path));
  });
  if(!report.Contains("HID interfaces:"))throw new IOException();
  if(groups.Keys.Any(k=>k.StartsWith("VID_0B05&PID_1ACE/")))groups.Remove("VID_0B05&PID_1ACE");
  return groups;
 }
 Task<Dictionary<string,List<Tuple<string,string>>>> listing;
 readonly Dictionary<string,Task<Peripheral>> readers=new Dictionary<string,Task<Peripheral>>();
 Peripheral Pending(string key,string message){
  return new Peripheral{Key=key,Name=HarpeChannel(key)?HarpeName:PinName(key),Status=message};
 }
 void SeedPins(){
  foreach(var key in pins)if(!devices.ContainsKey(key))devices[key]=Pending(key,"Checking");
 }
 async Task<Peripheral> ReadGroup(string key,List<Tuple<string,string>> group){
  return await BoundedRead(key,()=>Probe(key,group),3500);
 }
 async Task<Peripheral> BoundedRead(string key,Func<Peripheral> read,int timeout){
  Task<Peripheral> work;
  if(readers.TryGetValue(key,out work)&&!work.IsCompleted)return Pending(key,"Timed out");
  // A stalled native call owns only its own results. Never queue a second call behind it.
  work=Task.Run(()=>{try{return read();}catch(Exception){return null;}});
  readers[key]=work;
  if(await Task.WhenAny(work,Task.Delay(timeout))!=work){
   TraceRun("Battery timeout "+key.Substring(0,Math.Min(17,key.Length))+(HarpeChannel(key)?" Harpe":""));
   return Pending(key,"Timed out");
  }
  readers.Remove(key);
  return await work??Pending(key,"Read failed");
 }
 static Peripheral Probe(string target,List<Tuple<string,string>> group){
  var found=new Dictionary<string,Peripheral>();
  string required=target==Beast?"&MI_00&COL05":target=="VID_0B05&PID_1A83"?"&MI_01":target=="VID_0B05&PID_1AFA"?"&MI_03&COL04":null;
  bool narrow=required!=null&&group.Any(x=>x.Item1.EndsWith(required));
  foreach(var item in group){
   if(narrow&&!item.Item1.EndsWith(required))continue;
   try{
    Devices.InspectOne(item.Item2,item.Item1,(k,t,i)=>Observe(found,k,t,i),(id,path,title,info)=>{
    if(id=="VID_36A7&PID_A887&MI_00&COL05"){
     string result;
     int value=Devices.ReadBeast(path,out result);
     var mouse=found[Beast];
     mouse.Status=result;
     if(value>=0){mouse.Level=value;mouse.ReadAt=DateTime.Now;}
     return;
    }
    var channel=Devices.MatchChannel(id,info);
    if(channel==null){
     if(id=="VID_0B05&PID_1ACE&MI_02&COL03"){
      string k=id.Substring(0,17)+"/"+Devices.ReceiverKey(path);
      if(HarpeChannel(k))found[k]=new Peripheral{Key=k,Name=HarpeName,Status=info.StartsWith("metadata unavailable")?"Access limited":"HID mismatch"};
     }
     return;
    }
    string key=id.Substring(0,17),state;
    int pct=Devices.QueryBattery(path,channel,out state);
    if(channel.Id==2||channel.Id==3){
     string token=Devices.ReceiverKey(path);
     key+="/"+token;
     found[key]=new Peripheral{Key=key,Name=channel.Name+"  ·  "+token.Substring(0,4),Count=1,Readable=true};
    }
    if(HarpeChannel(key)&&pct<0){
     System.Threading.Thread.Sleep(180);
     pct=Devices.QueryBattery(path,channel,out state);
    }
    var device=found[key];device.Status=state;
    if(pct>0)device.ReadAt=DateTime.Now;
    if(channel.Id!=2&&channel.Id!=3)device.Name=channel.Name;
    if(pct>0)device.Level=pct;
    });
   }catch(Exception){continue;}
  }
  Peripheral deviceResult;
  return found.TryGetValue(target,out deviceResult)?deviceResult:null;
 }
 async void ScanDevices(bool manualRefresh=false){
  if(testing||IsDisposed)return;
  if(scanning){
   if(manualRefresh){refreshPending=true;ScanNote("Scanning · refresh queued");}
   return;
  }
  scanning=true;ScanNote("Checking batteries…");
  try{
   SeedPins();RenderDevices(SelectedKey());
   if(listing==null||listing.IsCompleted)listing=Task.Run(()=>ListInterfaces());
   if(await Task.WhenAny(listing,Task.Delay(2500))!=listing)throw new TimeoutException();
   var groups=await listing;
   if(IsDisposed||!deviceTimer.Enabled)return;
   foreach(var key in devices.Keys.Except(groups.Keys).ToArray()){
    if(pins.Contains(key)){devices[key].Level=-1;devices[key].Status="Not detected";}
    else devices.Remove(key);
   }
   foreach(var key in groups.Keys)if(!devices.ContainsKey(key))devices[key]=Pending(key,"Checking");
   RenderDevices(SelectedKey());
   var jobs=groups.Select(g=>ReadGroup(g.Key,g.Value)).ToList();
   int missed=0;
   while(jobs.Count>0){
    var done=await Task.WhenAny(jobs);jobs.Remove(done);
    var d=await done;
    if(IsDisposed||!deviceTimer.Enabled)return;
    devices[d.Key]=d;
    if(d.Status=="Timed out"||d.Status=="Read failed")missed++;
    if(d.Level>=0){
     if(d.ReadAt==default(DateTime))d.ReadAt=DateTime.Now;
     Remember(d.Key,d.Level,"Live HID");
     if(d.Level>threshold+5)warned.Remove(d.Key);
     if(threshold>0&&d.Level<=threshold&&tray.Visible&&warned.Add(d.Key))tray.ShowBalloonTip(5000,"Low battery",pretty(d)+"   "+d.Level+"%",ToolTipIcon.Warning);
    }
    RenderDevices(SelectedKey());
   }
   ScanNote((missed>0?missed+" incomplete · ":"Checked ")+DateTime.Now.ToString("HH:mm:ss"));
  }catch(Exception e){
   if(!IsDisposed){
    TraceRun("Battery scan failed: "+e.GetType().Name);
    ScanNote("Scan failed · retry");
    foreach(var d in devices.Values){d.Level=-1;d.Status="Scan failed";}
    RenderDevices(SelectedKey());
   }
  }
 finally{
   scanning=false;
   if(refreshPending&&!IsDisposed){refreshPending=false;ScanDevices();}
  }
 }
 string SelectedKey(){return deviceList==null||deviceList.IsDisposed||deviceList.CurrentRow==null?null:deviceList.CurrentRow.Tag as string;}
 void UpdateLog(){
  var key=SelectedKey();
  var items=recent.Where(x=>x.Key==key).Reverse().Take(4).Select(x=>x.When.ToString(UiStrings.DatePattern)+"  "+x.Level+"% ("+UiStrings.Get(x.Source)+")");
  batteryLog.Text=items.Any()?String.Join(sideTools?Environment.NewLine:"    •    ",items):"No readings yet";
 }
 void RenderDevices(string select){
  var visible=devices.Values.Where(d=>!hideEmpty||!d.Key.Contains("/")||d.Level>=0||pins.Contains(d.Key)||names.ContainsKey(d.Key)||recent.Any(r=>r.Key==d.Key)).ToList();
  peripheralMenu.Text="Peripherals   /   "+visible.Count+" listed";
  UpdateStrip();
  if(peripheralWindow==null||peripheralWindow.IsDisposed)return;
  deviceList.Rows.Clear();
  foreach(var d in visible.OrderByDescending(x=>x.Key==Beast).ThenBy(x=>x.Name)){
   var last=recent.LastOrDefault(x=>x.Key==d.Key);
   string value=d.Level>=0?d.Level+"%":last==null?"—":last.Level+"% (saved)";
   int i=deviceList.Rows.Add(pretty(d),d.Key.Substring(4,4)+":"+d.Key.Substring(13,4),value,d.Level>=0?(d.Status=="ROG live"?"ROG live":"Live HID"):last==null?(d.Status??(d.Readable?"Not reported":"Access limited")):last.Source+" · saved",d.Level>=0?d.ReadAt.ToString("HH:mm:ss"):last==null?"—":last.When.ToString("dd/MM HH:mm"));
   if(d.Status!=null&&(d.Level<0||d.Key==Beast||HarpeChannel(d.Key)))deviceList.Rows[i].Cells[3].Value=d.Status;
   var star=deviceList.Rows[i].Cells[5];star.Value=pins.Contains(d.Key)?"★  Pinned":"☆  Pin";
   star.Style.SelectionForeColor=textInk;star.Style.ForeColor=pins.Contains(d.Key)?mint:muted;
   deviceList.Rows[i].Tag=d.Key;deviceList.Rows[i].Cells[0].ToolTipText=d.Count+" HID interfaces";
   if(d.Key==select)deviceList.CurrentCell=deviceList.Rows[i].Cells[0];
  }

  UpdateLog();
 }
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Rectangle rect);
 [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr h,ref Point p);
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
 [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,uint flag);
 async Task ReadDisplay(){
  if(!devices.ContainsKey(Beast)){help.Text="Connect the Beast X 4K receiver and refresh first.";return;}
  if(MessageBox.Show(this,UiStrings.Get("Bring the WLmouse main window to the front immediately after clicking OK. In 5 seconds Harekaze will read its battery area locally. No image is saved."),UiStrings.Get("WLmouse display check"),MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
  var owner=peripheralWindow;readScreen.Enabled=false;
  try{
   await Task.Delay(5000);if(owner.IsDisposed)return;
   var hwnd=GetForegroundWindow();bool valid=false;
   foreach(var p in Process.GetProcessesByName("WLmouse"))using(p){if(hwnd!=IntPtr.Zero&&p.MainWindowHandle==hwnd)valid=true;}
   Rectangle rect;Point origin=Point.Empty;
   if(!valid||!GetClientRect(hwnd,out rect)||!ClientToScreen(hwnd,ref origin))throw new InvalidOperationException();
   var crop=new Rectangle(origin.X+rect.Width*56/100,origin.Y+rect.Height*93/100,rect.Width*7/100,rect.Height*6/100);
   if(crop.Width<20||crop.Width>500||crop.Height<10||crop.Height>250)throw new InvalidOperationException();
   foreach(int x in new[]{crop.Left,crop.Left+crop.Width/2,crop.Right-1})foreach(int y in new[]{crop.Top,crop.Bottom-1})
    if(GetAncestor(WindowFromPoint(new Point(x,y)),2)!=hwnd)throw new InvalidOperationException();
   using(var img=new Bitmap(crop.Width,crop.Height)){
    using(var g=Graphics.FromImage(img))g.CopyFromScreen(crop.Location,Point.Empty,crop.Size);
    var text=await BatteryCheck.Recognise(img);
    if(owner.IsDisposed)return;
    if(!text.EndsWith("%")){help.Text="No clear percentage. Use the manual entry for the selected mouse.";return;}
    if(MessageBox.Show(this,string.Format(UiStrings.Get("Read {0}. Does this match the WLmouse display?"),text),UiStrings.Get("Confirm before saving"),MessageBoxButtons.YesNo)==DialogResult.Yes){
     Remember(Beast,int.Parse(text.TrimEnd('%')),"Display");RenderDevices(Beast);
    }
   }
  }catch(Exception){if(!owner.IsDisposed)help.Text="Could not read WLmouse. Keep its main window in front and unobstructed, or enter the percentage manually.";}
  finally{if(!owner.IsDisposed)readScreen.Enabled=true;}
 }
 static void TestRog(){
  Devices.TestBeast();
  foreach(var item in new[]{"1A83&MI_01","1AFA&MI_03&COL04","1ACE&MI_02&COL02","1ACE&MI_02&COL03"}){
   bool mouse=item.EndsWith("COL03");
   var ch=Devices.MatchChannel("VID_0B05&PID_"+item,"usage "+(mouse?"FF01":"FF00")+"/0001  input "+(item.StartsWith("1A83")?"65":"64")+"  feature 0");
   if(ch==null)throw new Exception("ROG detection");
   var reply=ch.Request();reply[mouse?5:6]=73;
   if(ch.Parse(reply,reply.Length)!=73||ch.Parse(reply,4)!=-1)throw new Exception("ROG battery");
   reply[5]=255;reply[6]=170;if(ch.Parse(reply,reply.Length)!=-1)throw new Exception("ROG refusal");
   reply[5]=reply[6]=73;reply[2]=9;if(ch.Parse(reply,reply.Length)!=-1)throw new Exception("ROG echo");
  }
  if(Devices.MatchChannel("VID_0B05&PID_1ACE&MI_02&COL01","usage FF01/0001  input 64  feature 0")!=null)throw new Exception("Wrong collection");
 }
 void TestBoundedBattery(){
  using(var gate=new System.Threading.ManualResetEventSlim(false)){
   var slow=BoundedRead("slow",()=>{gate.Wait(5000);return new Peripheral{Level=8};},100);
   var fast=BoundedRead("fast",()=>new Peripheral{Level=61},2000);
   var clock=Stopwatch.StartNew();
   while((!fast.IsCompleted||!slow.IsCompleted)&&clock.ElapsedMilliseconds<3000){
    Application.DoEvents();System.Threading.Thread.Sleep(5);
   }
   try{
    if(!fast.IsCompleted||fast.Result.Level!=61||!slow.IsCompleted||slow.Result.Status!="Timed out")throw new Exception("Battery isolation");
    var retry=BoundedRead("slow",()=>new Peripheral(),100);
    if(!retry.IsCompleted||retry.Result.Status!="Timed out")throw new Exception("Duplicate scan");
   }finally{gate.Set();readers["slow"].Wait(2000);readers.Remove("slow");}
  }
 }
 void TestPeripherals(){
  TestBoundedBattery();
  TestRog();
  Switch(true,true);summary[2].PerformClick();if(peripheralWindow==null||overview.Visible)throw new Exception("Devices shortcut");
  Observe(devices,Beast,"","usage FF1C");Observe(devices,Beast,"","metadata unavailable");
  Observe(devices,"VID_0B05&PID_0000","ASUS test","usage 0006 Battery 37%");
  Remember(Beast,81,"Manual");recent.Clear();LoadSamples();RenderDevices(Beast);
  if(devices.Count!=2||devices[Beast].Level!=-1||recent.Count!=1||devices["VID_0B05&PID_0000"].Level!=37)throw new Exception("Peripheral sources");
  devices[Beast].Level=71;devices[Beast].Status="Beast X live";RenderDevices(Beast);
  var beastRow=deviceList.Rows.Cast<DataGridViewRow>().Single(row=>(string)row.Tag==Beast);
  if((string)beastRow.Cells[2].Value!="71%"||(string)beastRow.Cells[3].Value!="Beast X live")throw new Exception("Beast X display");
  const string harpe="VID_0B05&PID_1ACE/31D2E527";
  Remember(harpe,62,"Live HID");
  var h=devices[harpe]=new Peripheral{Key=harpe,Name=HarpeName,Status="No valid reply"};
  RenderDevices(harpe);
  Func<DataGridViewRow> rowForMouse=()=>deviceList.Rows.Cast<DataGridViewRow>().Single(row=>(string)row.Tag==harpe);
  if((string)rowForMouse().Cells[2].Value!="62% (saved)"||(string)rowForMouse().Cells[3].Value!="No valid reply")throw new Exception("Saved mouse status");
  h.Status="ROG live";h.Level=61;h.ReadAt=DateTime.Today.AddHours(15).AddMinutes(47);
  RenderDevices(harpe);
  if((string)rowForMouse().Cells[2].Value!="61%"||(string)rowForMouse().Cells[4].Value!="15:47:00")throw new Exception("Live mouse timestamp");
  devices.Remove(harpe);recent.RemoveAll(x=>x.Key==harpe);RenderDevices(Beast);
  TestPins();HidePeripherals();devices.Clear();
 }
}
