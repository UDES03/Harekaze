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
class Harekaze : Form {
 static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Harekaze","Storage");
 static XmlSerializer xml=new XmlSerializer(typeof(Snapshot));
 static Color bg=Color.FromArgb(16,23,34), panel=Color.FromArgb(28,40,56), mint=Color.FromArgb(100,231,202);
 Label status=new Label(), drives=new Label();
 Button scan=new Button();
 DataGridView grid=new DataGridView();
 static string FormatBytes(long n) {
  return Math.Abs(n)>=1073741824 ? (n/1073741824d).ToString("N2")+" GiB" : (n/1048576d).ToString("N2")+" MiB";
 }
 static void Measure(DirectoryInfo d, Entry e) {
  try {
   if((d.Attributes & FileAttributes.ReparsePoint)!=0){e.Skipped++;return;}
   foreach(var f in d.EnumerateFiles()){
    if((f.Attributes & FileAttributes.ReparsePoint)==0)e.Bytes+=f.Length;
    else e.Skipped++;
   }
   foreach(var sub in d.EnumerateDirectories()) Measure(sub,e);
  } catch(UnauthorizedAccessException){e.Skipped++;} catch(IOException){e.Skipped++;}
 }
 static Snapshot Collect() {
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
  foreach(var p in paths.Where(Directory.Exists)){
   var e=new Entry{Path=p};Measure(new DirectoryInfo(p),e);s.Items.Add(e);
  }
  return s;
 }
 static long? Delta(Entry e,Snapshot old){
  var prev=old.Items.FirstOrDefault(x=>String.Equals(x.Path,e.Path,StringComparison.OrdinalIgnoreCase));
  if(prev==null||prev.Skipped+e.Skipped>0)return null;
  return e.Bytes-prev.Bytes;
 }
 static Snapshot Save(Snapshot s){
  Directory.CreateDirectory(home);
  var last=Directory.GetFiles(home,"*.xml").OrderByDescending(x=>x).FirstOrDefault();
  var old=new Snapshot();
  if(last!=null)using(var f=File.OpenRead(last))old=(Snapshot)xml.Deserialize(f);
  string name=Path.Combine(home,DateTime.UtcNow.Ticks+".xml");
  using(var f=File.Create(name+".tmp"))xml.Serialize(f,s);
  File.Move(name+".tmp",name);
  return old;
 }
 Harekaze(){
  Text="Harekaze   /   Storage"; BackColor=bg; ForeColor=Color.White;
  Font=new Font("Segoe UI",10); ClientSize=new Size(960,620);MinimumSize=new Size(790,450);
  StartPosition=FormStartPosition.CenterScreen;
  var title=new Label{Text="HAREKAZE     /     STORAGE",ForeColor=mint,Font=new Font("Segoe UI",14,FontStyle.Bold)};
  title.SetBounds(24,20,470,36);
  drives.SetBounds(24,67,730,34);
  scan.SetBounds(768,19,166,40);scan.Anchor=AnchorStyles.Top|AnchorStyles.Right;
  scan.Text="Scan again";scan.FlatStyle=FlatStyle.Flat;scan.BackColor=mint;scan.ForeColor=bg;
  grid.SetBounds(24,110,910,454);grid.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
  grid.ReadOnly=true;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.RowHeadersVisible=false;
  grid.BackgroundColor=bg;grid.BorderStyle=BorderStyle.None;grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
  grid.GridColor=bg;grid.DefaultCellStyle.BackColor=panel;grid.DefaultCellStyle.SelectionBackColor=Color.DarkSlateGray;
  grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersDefaultCellStyle.BackColor=bg;grid.ColumnHeadersDefaultCellStyle.ForeColor=mint;
  grid.ColumnHeadersHeight=38;grid.RowTemplate.Height=34;grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
  grid.Columns.Add("folder","Tracked folder");grid.Columns[0].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
  grid.Columns.Add("size","Size");grid.Columns.Add("delta","Change");grid.Columns.Add("skip","Skipped");
  foreach(DataGridViewColumn c in grid.Columns)c.SortMode=DataGridViewColumnSortMode.NotSortable;
  grid.Columns[1].Width=125;grid.Columns[2].Width=135;grid.Columns[3].Width=86;
  status.SetBounds(24,578,910,34);status.Anchor=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
  Controls.AddRange(new Control[]{title,drives,scan,grid,status});
  scan.Click+=delegate{Run();};Shown+=delegate{Run();};
 }
 async void Run(){
  scan.Enabled=false;status.Text="Measuring game libraries and caches...";
  try{
   drives.Text=String.Join("          ",DriveInfo.GetDrives().Where(d=>(d.Name=="C:\\"||d.Name=="D:\\")&&d.IsReady).Select(d=>d.Name+"   "+FormatBytes(d.AvailableFreeSpace)+" free   /   "+(1-d.AvailableFreeSpace/(double)d.TotalSize).ToString("P0")+" used"));
   var s=await Task.Run(()=>Collect());if(IsDisposed)return;
   var old=Save(s);grid.Rows.Clear();
   foreach(var e in s.Items.OrderByDescending(x=>Delta(x,old)??0).ThenByDescending(x=>x.Bytes)){
    var diff=Delta(e,old);
    var i=grid.Rows.Add(e.Path,FormatBytes(e.Bytes),diff.HasValue?(diff>0?"+":"")+FormatBytes(diff.Value):"—",e.Skipped);
    if(diff!=null&&diff!=0)grid.Rows[i].Cells[2].Style.ForeColor=diff>0?Color.SandyBrown:mint;
   }
   status.Text=s.Items.Count+" folders   /   "+(old.Time==default(DateTime)?"Baseline saved": "Compared with "+old.Time.ToString("g"))+"   /   Skipped items indicate partial totals.";
  }catch(Exception ex){status.Text=ex.Message;}
  finally{if(!IsDisposed)scan.Enabled=true;}
 }
 [STAThread] static void Main(string[] args){
  if(args.Contains("--test")){
   var a=new Entry{Path="test",Bytes=45};var b=new Snapshot();b.Items.Add(new Entry{Path="test",Bytes=30});
   if(Delta(a,b)!=15)throw new Exception();a.Skipped=1;if(Delta(a,b)!=null)throw new Exception();
   home=Path.Combine(Environment.CurrentDirectory,"test-data",Guid.NewGuid().ToString());
   var s=Collect();Save(s);if(Save(s).Items.Count!=s.Items.Count)throw new Exception();
   using(var app=new Harekaze()){app.CreateControl();}
   File.WriteAllLines("test-report.txt",new[]{"Folders: "+s.Items.Count}.Concat(s.Items.Where(x=>x.Path.StartsWith("C:")).OrderByDescending(x=>x.Bytes).Take(6).Select(x=>x.Path+" "+FormatBytes(x.Bytes)+" skipped "+x.Skipped)));
   return;
  }
  Application.EnableVisualStyles();Application.Run(new Harekaze());
 }
}

