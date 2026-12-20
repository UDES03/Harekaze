using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Xml.Serialization;

public class Entry {
 public string Path;
 public long Bytes;
 public int Skipped;
}
public class Snapshot {
 public DateTime Time;
 public List<Entry> Items = new List<Entry>();
}
partial class Harekaze : Form {
 static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Harekaze","Storage");
 static readonly Lazy<XmlSerializer> xmlCache=new Lazy<XmlSerializer>(()=>new XmlSerializer(typeof(Snapshot)));
 static XmlSerializer xml {get{return xmlCache.Value;}}
 static Color bg=Color.FromArgb(15,19,25), panel=Color.FromArgb(29,35,44), mint=Color.FromArgb(65,222,245);
 Label status=new UiLabel(), drives=new UiLabel();
 Button scan=new SoftButton();
 DataGridView grid=new SakuraGrid();
 static string FormatBytes(long n) {
  return Math.Abs(n)>=1073741824 ? (n/1073741824d).ToString("N2")+" GiB" : (n/1048576d).ToString("N2")+" MiB";
 }
 static void Measure(DirectoryInfo d, Entry e,System.Threading.CancellationToken token) {
  token.ThrowIfCancellationRequested();
  try {
   if((d.Attributes & FileAttributes.ReparsePoint)!=0){e.Skipped++;return;}
   foreach(var f in d.EnumerateFiles()){
    token.ThrowIfCancellationRequested();
    if((f.Attributes & FileAttributes.ReparsePoint)==0)e.Bytes+=f.Length;
    else e.Skipped++;
   }
   foreach(var sub in d.EnumerateDirectories()) Measure(sub,e,token);
  } catch(UnauthorizedAccessException){e.Skipped++;} catch(IOException){e.Skipped++;}
 }
 static Snapshot Collect(System.Threading.CancellationToken token=default(System.Threading.CancellationToken)) {
  var s=new Snapshot{Time=DateTime.Now};
  var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  foreach(var p in new[]{@"Temp",@"NVIDIA\DXCache",@"NVIDIA\GLCache","D3DSCache","CrashDumps",@"Google\Chrome\User Data\Default\Cache"})
   paths.Add(Path.Combine(local,p));
  foreach(var drive in new[]{@"C:\",@"D:\"}){
   foreach(var p in new[]{"GameVideos","Windows\\Temp",@"ProgramData\NVIDIA Corporation\Downloader"}) paths.Add(drive+p);
   foreach(var p in new[]{"WeGameApps","XboxGames","Hoyoverse","SilverPalaceGames","Star Rail Games","YostarGames",@"SteamLibrary\steamapps",@"Program Files (x86)\Steam\steamapps"}){
    var root=drive+p;
    if(!Directory.Exists(root))continue;
    try {
     if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)continue;
     foreach(var dir in Directory.GetDirectories(root)){
      if(((p.EndsWith("steamapps") && Path.GetFileName(dir)=="common") || (p=="WeGameApps" && Path.GetFileName(dir)=="rail_apps")) && (File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0)
       foreach(var game in Directory.GetDirectories(dir)) paths.Add(game);
      else paths.Add(dir);
     }
    }catch(IOException){s.Items.Add(new Entry{Path=root,Skipped=1});}
     catch(UnauthorizedAccessException){s.Items.Add(new Entry{Path=root,Skipped=1});}
   }
  }
  foreach(var custom in Extras()) if(!paths.Any(p=>Overlap(custom,p)))paths.Add(custom);
  foreach(var p in paths.Where(Directory.Exists)){
   var e=new Entry{Path=p};Measure(new DirectoryInfo(p),e,token);s.Items.Add(e);
  }
  return s;
 }
 static long? Delta(Entry e,Snapshot old){
  var prev=old.Items.FirstOrDefault(x=>String.Equals(x.Path,e.Path,StringComparison.OrdinalIgnoreCase));
  if(prev==null||prev.Skipped+e.Skipped>0)return null;
  return e.Bytes-prev.Bytes;
 }

 static string Config {get{return Path.Combine(home,"folders.txt");}}
 static string[] Extras(){return File.Exists(Config)?File.ReadAllLines(Config):new string[0];}
 static bool Overlap(string a,string b){
  a=a.TrimEnd('\\')+"\\";b=b.TrimEnd('\\')+"\\";
  return a.StartsWith(b,StringComparison.OrdinalIgnoreCase)||b.StartsWith(a,StringComparison.OrdinalIgnoreCase);
 }
 static void Save(Snapshot s){
  Directory.CreateDirectory(home);
  long stamp=DateTime.UtcNow.Ticks;
  string name;
  do {name=Path.Combine(home,(stamp++)+".xml");} while(File.Exists(name)||File.Exists(name+".tmp"));
  using(var f=File.Create(name+".tmp"))xml.Serialize(f,s);
  File.Move(name+".tmp",name);
 }
 static string TitleOf(Entry e){
  var n=Path.GetFileName(e.Path);
  if(n.StartsWith("RESIDENT EVIL 4"))return "Resident Evil 4";
  if(n.StartsWith("Arknights_"))return "Arknights";
  switch(n){
   case "StarRail_Data":return "Honkai Star Rail";
   case "RESIDENT EVIL 4 BIOHAZARD RE4":return "Resident Evil 4";
   case "DeltaForce(2001918)":return "Delta Force";
   case "Counter-Strike Global Offensive":return "Counter-Strike 2";
   case "DXCache":return "NVIDIA DirectX cache";
   case "GLCache":return "NVIDIA OpenGL cache";
   case "shadercache":return "Steam shader cache";
   case "D3DSCache":return "DirectX shader cache";
   case "Temp":return e.Path.Contains(@"Windows\Temp")?"Windows temp":"User temp";
  }
  return n.Length==0?e.Path:n;
 }
 class Surface:Panel{public Surface(){DoubleBuffered=true;ResizeRedraw=true;}}
 Surface map=new Surface();
 Picker baseline=new Picker(), filter=new Picker();
 Label detail=new UiLabel(),headline=new UiLabel();
 Button folders=new SoftButton(),openFolder=new SoftButton();
 List<Snapshot> history=new List<Snapshot>();
 List<Entry> rows=new List<Entry>();
 Dictionary<Entry,Rectangle> tiles=new Dictionary<Entry,Rectangle>();
 Entry selected;
 Color muted=Color.FromArgb(183,195,210);

 static void Place(Control parent,Control c,int x,int y,int w,int h,AnchorStyles anchor=AnchorStyles.Top|AnchorStyles.Left){
  if(c is TextBox&&!((TextBox)c).Multiline)c=new TextField((TextBox)c);
  if(c is NumericUpDown)c=new NumberField((NumericUpDown)c);
  c.SetBounds(Px(x),Px(y),Px(w),Px(h));c.Anchor=anchor;parent.Controls.Add(c);
  if(c is DataGridView||c is ListBox||c is TextBox&&((TextBox)c).Multiline||c is Panel&&((Panel)c).AutoScroll)new ScrollSkin(c);
  if(c is DataGridView){
   var table=(DataGridView)c;
   table.AllowUserToResizeRows=table.AllowUserToResizeColumns=false;
   table.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
   table.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
   table.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
   table.DefaultCellStyle.Padding=new Padding(Px(5),0,Px(3),0);
  }
  if(c is DataGridView||c is ComboBox||c is TextBox||(c is Label&&c.BackColor==panel))ClipEdges(c,7);
 }
 void StyleButton(Button b,string t,Color fill){
  b.Text=t;b.BackColor=fill;b.ForeColor=fill==mint?bg:mint;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.Cursor=Cursors.Hand;
 }
 Harekaze(bool test=false,Preferences initial=null){
  DoubleBuffered=true;ResizeRedraw=true;
  Frame(this);ThemeMenu(trayMenu);ThemeMenu(positions);
  Text="Harekaze";BackColor=bg;ForeColor=textInk;
  AutoScaleMode=AutoScaleMode.None;Font=new Font("Segoe UI",10);ClientSize=new Size(Px(1120),Px(720));MinimumSize=new Size(Px(1090),Px(640));
  StartPosition=FormStartPosition.CenterScreen;
  var right=AnchorStyles.Top|AnchorStyles.Right;
  var wide=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
  var bottom=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
  ResizeEnd+=delegate{RefreshHeader();};
  Activated+=delegate{RefreshHeader();};
  SetupTitleBar();
  StyleButton(scan,"Scan again",mint);StyleButton(folders,"Folders",panel);
  Place(this,scan,985,81,108,34,right);Place(this,folders,883,81,93,34,right);
  Place(this,drives,28,84,620,30,wide);drives.ForeColor=muted;
  headline.Font=new Font("Segoe UI Semibold",18);Place(this,headline,26,147,505,39);
  foreach(var box in new[]{baseline,filter}){
   box.BackColor=panel;box.ForeColor=textInk;
  }
  filter.Items.AddRange(new[]{"All drives","C:","D:"});filter.SelectedIndex=0;
  Place(this,filter,570,154,112,29,right);
  Place(this,new UiLabel{Text="Compare with",ForeColor=muted},702,156,111,28,right);
  Place(this,baseline,814,154,279,29,right);
  Place(this,map,26,198,1068,192,wide);map.Cursor=Cursors.Hand;
  map.Paint+=PaintPage;map.Paint+=PaintMap;grid.CellPainting+=PaintGlassTable;
  map.MouseClick+=(o,a)=>{if(a.Button==MouseButtons.Left)SelectTile(a.Location);};
  map.MouseDoubleClick+=(o,a)=>{if(a.Button==MouseButtons.Left&&SelectTile(a.Location))OpenSelectedFolder();};
  Place(this,grid,28,406,1064,216,wide|AnchorStyles.Bottom);
  grid.ReadOnly=true;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.RowHeadersVisible=false;
  grid.MultiSelect=false;grid.BackgroundColor=bg;grid.BorderStyle=BorderStyle.None;grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
  grid.GridColor=bg;grid.DefaultCellStyle.BackColor=panel;grid.DefaultCellStyle.SelectionBackColor=Tint(panel,mint,24);
  grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersDefaultCellStyle.BackColor=bg;grid.ColumnHeadersDefaultCellStyle.ForeColor=muted;
  grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;grid.ColumnHeadersHeight=Px(32);grid.RowTemplate.Height=Px(36);
  grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
  foreach(var n in new[]{"Game or folder","Drive","Size","Change","Coverage"})grid.Columns.Add(n,n);
  grid.Columns[0].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
  int[] widths={0,80,145,155,140};
  foreach(DataGridViewColumn c in grid.Columns){if(c.Index>0)c.Width=Px(widths[c.Index]);c.SortMode=DataGridViewColumnSortMode.NotSortable;}
  Place(this,detail,28,638,864,28,bottom);detail.ForeColor=textInk;detail.AutoEllipsis=true;
  Place(this,status,28,674,1064,31,bottom);status.ForeColor=muted;
  grid.CellFormatting+=delegate(object sender,DataGridViewCellFormattingEventArgs e){
   if(e.ColumnIndex==4&&e.Value is string)e.Value=UiStrings.Get((string)e.Value);
  };
  StyleButton(openFolder,"Open in Explorer",panel);
  Place(this,openFolder,904,634,188,36,AnchorStyles.Right|AnchorStyles.Bottom);
  openFolder.Enabled=false;openFolder.Click+=delegate{OpenSelectedFolder();};
  grid.CellMouseDoubleClick+=(sender,e)=>{
   if(e.Button!=MouseButtons.Left||e.RowIndex<0||e.ColumnIndex<0)return;
   grid.CurrentCell=grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
   OpenSelectedFolder();
  };
  grid.KeyDown+=(sender,e)=>{
   if(e.KeyData!=Keys.Enter||selected==null)return;
   e.SuppressKeyPress=true;OpenSelectedFolder();
  };
  grid.CurrentCellChanged+=delegate{SelectRow();};
  filter.SelectedIndexChanged+=delegate{Render();};baseline.SelectedIndexChanged+=delegate{Render();};
  scan.Click+=delegate{Run();};folders.Click+=delegate{Manage();};SetupMonitor(test);SetupDesktop(initial);
  if(!test)Switch(true,true);
  Size=new Size(Px(1120),Px(720));
 }
 protected override void OnShown(EventArgs e){
  if(!testing&&Opacity>0)Refresh();
  base.OnShown(e);
 }
 void Manage(){
  using(var dialog=new FolderBrowserDialog{Description=UiStrings.Get("Add a local folder, or select an existing custom folder to stop tracking it."),ShowNewFolderButton=false}){
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   var p=dialog.SelectedPath;
   var list=Extras().ToList();
   int i=list.FindIndex(x=>String.Equals(x,p,StringComparison.OrdinalIgnoreCase));
   if(i>=0){
    if(MessageBox.Show(string.Format(UiStrings.Get("Stop tracking {0}?"),p),UiStrings.Get("Folders"),MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    list.RemoveAt(i);
   }else{
    if(p.StartsWith(@"\\")||p.Length<=3||Overlap(p,home)||list.Any(x=>Overlap(x,p))||history.Take(1).SelectMany(s=>s.Items).Any(e=>Overlap(e.Path,p))){
     MessageBox.Show(UiStrings.Get("Choose a separate local folder outside tracked locations and scan history."));return;
    }
    list.Add(p);
   }
   Directory.CreateDirectory(home);File.WriteAllLines(Config,list);Run();
  }
 }
 void LayoutTiles(List<Entry> data,Rectangle r){
  if(data.Count==0||r.Width<4||r.Height<4)return;
  if(data.Count==1){tiles[data[0]]=Rectangle.Inflate(r,-2,-2);return;}
  double total=data.Sum(e=>(double)e.Bytes),sum=data[0].Bytes;int i=1;
  while(i<data.Count-1&&sum+data[i].Bytes*.5<total*.5)sum+=data[i++].Bytes;
  var left=r;var rest=r;
  if(r.Width>=r.Height){left.Width=(int)(r.Width*sum/total);rest.X+=left.Width;rest.Width-=left.Width;}
  else{left.Height=(int)(r.Height*sum/total);rest.Y+=left.Height;rest.Height-=left.Height;}
  LayoutTiles(data.Take(i).ToList(),left);LayoutTiles(data.Skip(i).ToList(),rest);
 }
 void PaintMap(object sender,PaintEventArgs a){
  a.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  tiles.Clear();LayoutTiles(rows.Where(e=>e.Bytes>0).OrderByDescending(e=>e.Bytes).Take(12).ToList(),map.ClientRectangle);
  int index=0;
  using(var bold=new Font("Segoe UI Semibold",12)){
   foreach(var pair in tiles){
    var r=pair.Value;var e=pair.Key;
    var tile=TileColor(index++);
    if(daylight)DayCard(a.Graphics,r,map.Left+r.Left<Px(500),r.Width>Px(130)&&r.Height>Px(56));
    else if(glass)Pane(a.Graphics,r,tile);
    else using(var brush=new SolidBrush(Tint(PlotSurface,tile,e==selected?92:66)))Card(a.Graphics,brush,r,Px(5));
    if(e==selected&&r.Width>4&&r.Height>4)using(var pen=new Pen(mint,Px(2)))using(var edge=Curve(Rectangle.Inflate(r,-1,-1),Px(FlatStyleActive?5:8)))a.Graphics.DrawPath(pen,edge);
    if(r.Width<Px(55)||r.Height<Px(23))continue;
    var flags=TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix;
    TextRenderer.DrawText(a.Graphics,TitleOf(e),r.Height>Px(56)&&r.Width>140?bold:Font,new Rectangle(r.X+6,r.Y+3,r.Width-12-(daylight&&r.Width>Px(130)&&r.Height>Px(56)?Px(27):0),Math.Min(Px(26),r.Height-3)),textInk,flags);
    if(r.Height>Px(56)&&r.Width>Px(90))TextRenderer.DrawText(a.Graphics,e.Path.Substring(0,2)+"   "+FormatBytes(e.Bytes),Font,new Rectangle(r.X+6,r.Y+Px(31),r.Width-12,Px(24)),Tint(textInk,mint,22),flags);
   }
  }
 }
 bool SelectTile(Point point){
  var hit=tiles.FirstOrDefault(t=>t.Value.Contains(point)).Key;
  int index=hit==null?-1:rows.IndexOf(hit);
  if(index<0||index>=grid.Rows.Count)return false;
  grid.CurrentCell=grid.Rows[index].Cells[0];
  return selected==hit;
 }
 static System.Diagnostics.ProcessStartInfo ExplorerFor(string path){
  // Snapshots can outlive folders. Pass only an existing local directory to Explorer.
  if(string.IsNullOrEmpty(path)||path.Length<3||!char.IsLetter(path[0])||path[1]!=':'||
     path[2]!='\\'||path.IndexOfAny(Path.GetInvalidPathChars())>=0||path.IndexOf(':',2)>=0)return null;
  string folder=Path.GetFullPath(path);
  if(!Directory.Exists(folder))return null;
  if(folder.EndsWith("\\"))folder+=".";
  return new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),
   "\""+folder+"\""){UseShellExecute=false};
 }
 void OpenSelectedFolder(){
  if(selected==null)return;
  try{
   var request=ExplorerFor(selected.Path);
   if(request!=null){using(System.Diagnostics.Process.Start(request)){}return;}
  }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(NotSupportedException){}catch(System.ComponentModel.Win32Exception){}
  MessageBox.Show(this,UiStrings.Get("This folder is unavailable. Check the drive or scan again."),"Harekaze",MessageBoxButtons.OK,MessageBoxIcon.Information);
 }
 void SelectRow(){
  selected=grid.CurrentRow==null?null:grid.CurrentRow.Tag as Entry;
  openFolder.Enabled=selected!=null;
  map.Invalidate();detail.Text="";
  if(selected==null)return;
  detail.Text=selected.Path;
  if(selected.Skipped==0&&selected.Bytes>1073741824L&&selected.Path.StartsWith("C:")&&
   (selected.Path.Contains(@"\WeGameApps\")||selected.Path.Contains(@"\steamapps\common\"))&&Directory.Exists(@"D:\")){
   var d=new DriveInfo("D");
   if(d.IsReady&&d.AvailableFreeSpace>=selected.Bytes)
    detail.Text+="    /    Moving via launcher could free ~"+FormatBytes(selected.Bytes)+" on C:    |    D: would have ~"+FormatBytes(d.AvailableFreeSpace-selected.Bytes)+" free";
  }
 }
 void Render(){
  if(history.Count==0||baseline.SelectedIndex<0)return;
  var old=history.Count>1?history[baseline.SelectedIndex+1]:new Snapshot();
  rows=history[0].Items.Where(e=>filter.SelectedIndex==0||e.Path.StartsWith(filter.Text,StringComparison.OrdinalIgnoreCase))
    .OrderByDescending(e=>Delta(e,old)??0).ThenByDescending(e=>e.Bytes).ToList();
  grid.Rows.Clear();int alerts=0;
  foreach(var e in rows){
   var diff=Delta(e,old);
   if(diff>=1073741824L)alerts++;
   var i=grid.Rows.Add(TitleOf(e),e.Path.Substring(0,2),FormatBytes(e.Bytes),diff.HasValue?(diff>0?"+":"")+FormatBytes(diff.Value):"—",e.Skipped==0?"Complete":e.Skipped+" skipped");
   grid.Rows[i].Tag=e;grid.Rows[i].Cells[0].ToolTipText=e.Path;
   if(diff!=null&&diff!=0)grid.Rows[i].Cells[3].Style.ForeColor=diff>0?amber:mint;
  }
  headline.Text="Largest folders";
  status.ForeColor=alerts>0?amber:muted;
  status.Text=history[0].Time.ToString(UiStrings.DatePattern)+"    /    "+rows.Count+" folders    |    "+FormatBytes(rows.Sum(e=>e.Bytes))+
    (history.Count<2?"    |    Baseline saved":alerts>0?"    |    "+alerts+" grew by at least 1 GiB":"")+(rows.Any(e=>e.Skipped>0)?"    |    "+rows.Count(e=>e.Skipped>0)+" partial":"");
  ShowGrowth(old);SelectRow();
 }
 static IEnumerable<Snapshot> ReadSnapshots(string folder){
  if(!Directory.Exists(folder))yield break;
  foreach(var path in Directory.GetFiles(folder,"*.xml").OrderByDescending(x=>x)){
   Snapshot snapshot;
   try{using(var f=File.OpenRead(path))snapshot=(Snapshot)xml.Deserialize(f);}
   catch(InvalidOperationException){continue;}catch(IOException){continue;}catch(UnauthorizedAccessException){continue;}
   if(snapshot!=null&&snapshot.Items!=null&&snapshot.Items.All(e=>e!=null&&!String.IsNullOrEmpty(e.Path)))yield return snapshot;
  }
 }
 static DateTime LatestScan(string folder){
  var saved=ReadSnapshots(folder).FirstOrDefault();
  return saved==null?DateTime.MinValue:saved.Time;
 }
 void LoadHistory(List<Snapshot> snapshots){
  history=snapshots;baseline.Items.Clear();baseline.SelectedIndex=-1;
  foreach(var s in history.Skip(1))baseline.Items.Add(s.Time.ToString(UiStrings.Active=="en-AU"?"dd MMM yyyy   HH:mm:ss":"yyyy/MM/dd   HH:mm:ss"));
  if(history.Count<2)baseline.Items.Add("First scan");
  baseline.Enabled=history.Count>1;baseline.SelectedIndex=0;
 }
 void RefreshHeader(){
  if(wall==null&&IsHandleCreated&&!Disposing&&!IsDisposed&&Visible&&WindowState!=FormWindowState.Minimized)
   Invalidate(new Rectangle(0,0,ClientSize.Width,Px(76)),true);
 }
 void CheckHeader(){
  foreach(var button in Controls.OfType<Button>().Where(b=>b.Visible&&b.Top<Px(70))){
   if(!button.Enabled)throw new Exception("Disabled header button "+button.Text);
   for(int x=button.Left;x<button.Right;x++)
    for(int y=button.Top;y<button.Bottom;y++){
     var point=new Point(x,y);
     var hit=GetChildAtPoint(point,GetChildAtPointSkip.Invisible);
     // A native hit query can return no child during the offscreen frame transition.
     // Recheck only missing hits. A different control always fails immediately.
     if(hit==null){Update();hit=GetChildAtPoint(point,GetChildAtPointSkip.Invisible);}
     if(hit!=button)
      throw new Exception("Hit "+hit+" blocked control: "+button.Text+" at "+x+","+y+" client "+ClientSize+" "+String.Join(" ",Controls.Cast<Control>().Where(k=>k.Visible&&k.Bounds.Contains(x,y)).Select(k=>k.Text+" "+k.Bounds)));
    }
  }
 }
 [STAThread] static void Main(string[] args){
  Application.EnableVisualStyles();
  Guid signalId;
  if(args.Length==2&&args[0]=="--signal-test"&&Guid.TryParseExact(args[1],"N",out signalId)){SignalTest(signalId.ToString("N"));return;}
  if(args.Contains("--test")){
   try{
    home=Path.Combine(Environment.CurrentDirectory,"test-data",Guid.NewGuid().ToString());
    Intro.CheckBoot();
    var s=Collect();Save(s);Save(s);Save(s);
    using(var app=new Harekaze(true)){app.ShowInTaskbar=false;app.StartPosition=FormStartPosition.Manual;app.Location=new Point(-30000,-30000);app.Show();
     ScrollSkin.TestControls();app.ApplySpace(Volumes());
     File.WriteAllText(Path.Combine(home,"z-incomplete.xml"),"<incomplete>");
     if(app.history.Count!=0||LatestScan(home)!=s.Time)throw new Exception("Deferred storage history");
     app.Switch(false,false);
     var historyWait=System.Diagnostics.Stopwatch.StartNew();
     while(app.loadingHistory&&historyWait.ElapsedMilliseconds<5000){Application.DoEvents();System.Threading.Thread.Sleep(5);}
     if(!app.started||app.loadingHistory||app.latestScan!=s.Time)throw new Exception("First Storage visit");
     if(app.history.Count!=3||app.grid.Rows.Count!=s.Items.Count)throw new Exception("History");
     app.baseline.SelectedIndex=1; if(app.baseline.Items.Count!=2)throw new Exception("Compare");
     var e=s.Items.First(x=>x.Skipped==0);var prior=app.history[1];
     e.Bytes+=2000000000;
     if(e.Skipped==0&&Delta(e,prior)!=2000000000)throw new Exception("Delta");
     e.Skipped=1;if(Delta(e,prior)!=null)throw new Exception("Partial");
     app.filter.SelectedIndex=1;
     if(app.rows.Any(x=>!x.Path.StartsWith("C:")))throw new Exception("Drive");
     app.filter.SelectedIndex=0;
     using(var bmp=new Bitmap(app.Width,app.Height)){
      app.DrawToBitmap(bmp,new Rectangle(0,0,app.Width,app.Height));bmp.Save("test-data/preview.png");
     }
     if(app.tiles.Count==0)throw new Exception("Map");
     var tile=app.tiles.OrderByDescending(t=>t.Value.Width).First();
     if(!app.SelectTile(new Point(tile.Value.Left+1,tile.Value.Top+1))||app.selected!=tile.Key||!app.openFolder.Enabled||app.detail.Right>=app.openFolder.Left)throw new Exception("Storage folder action");
     var folder=Directory.CreateDirectory(Path.Combine(home,"Folder with spaces 晴風")).FullName;
     var request=ExplorerFor(folder);
     if(request==null||request.Arguments!="\""+folder+"\""||ExplorerFor(Path.Combine(folder,"missing"))!=null||
        ExplorerFor(ConfigPath)!=null||ExplorerFor("https://example.org")!=null)throw new Exception("Explorer path handling");
     app.GlassShot("storage-glass");app.TestNavigation();app.TestMonitor();app.TestLanguages();app.TestReliability();app.launcher.Check();
     File.WriteAllText("test-report.txt","PASS recovery + second launch + backup + settings + sensor wall + analytics + sessions + peripherals + connection + monitor + "+app.rows.Count+" folders, "+app.tiles.Count+" tiles");
    }
   }catch(Exception ex){File.WriteAllText("test-report.txt",ex.ToString());Environment.ExitCode=1;}
   return;
  }
  Launch();
 }
}
