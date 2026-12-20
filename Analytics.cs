using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Globalization;

partial class Harekaze {
 class Daily {
  public DateTime Day;
  public double Seconds,Wh,Duration,Peak=-1,Sum;
  public int Count,Loads,Shared;
  public void Add(GameRun r,bool overlap){
   Count++;Seconds+=r.Duration;Peak=Math.Max(Peak,r.PeakTemp);
   Loads+=r.Loads;Sum+=r.LoadSum;
   if(overlap){Shared++;return;}
   if(r.Measured>0){Duration+=r.Measured;Wh+=r.Joules/3600;}
  }
  public double Metric(int m){
   switch(m){
    case 0:return Seconds/3600;
    case 1:return Duration>0?Wh:-1;
    case 2:return Duration>0?Wh*3600/Duration:-1;
    case 3:return Peak;
    default:return Loads>0?Sum/Loads:-1;
   }
  }
 }
 static HashSet<GameRun> SharedRuns(IEnumerable<GameRun> history){
  var shared=new HashSet<GameRun>();GameRun farthest=null;DateTime until=DateTime.MinValue;
  foreach(var r in history.Where(x=>x.Duration>0).OrderBy(x=>x.Started)){
   if(r.Started<until){shared.Add(r);shared.Add(farthest);}
   var end=r.Started.AddSeconds(r.Duration);
   if(end>until){until=end;farthest=r;}
  }
  return shared;
 }
 static string Price(double wh,decimal cents){
  if(cents<=0)return "Set rate";
  double cost=wh*(double)cents/100000;
  return cost>0&&cost<.01?"< A$0.01":"A$"+cost.ToString("0.00");
 }
 class StatsView:DialogFrame {
  readonly Harekaze owner;
  readonly Picker games=new Picker(),range=new Picker(),metric=new Picker();
  readonly NumericUpDown rate=new NumericUpDown();
  readonly StatCard[] totals=new StatCard[4];
  readonly Surface chart=new Surface();
  readonly Label hint=new UiLabel(),notice=new UiLabel(),tableTitle=new UiLabel();
  readonly DataGridView table=new DataGridView();

  readonly Timer refresh=new Timer{Interval=15000};
  readonly string[] units={"h","Wh","W","°C","%"};
  readonly string tariff=Path.Combine(home,"Sessions","rate.txt");
  Daily[] days=new Daily[0];int hover=-1;
  bool loading;

  string message="";
  void Caption(string text,int x,int y,int w){
   Place(this,new UiLabel{Text=text,ForeColor=owner.muted},x,y,w,24);
  }
  void Choice(Picker box,int x,int y,int width,params string[] labels){
   box.AccessibleName=UiStrings.Get(box==games?"All games":box==metric?"Daily trends":"Playtime");
   box.Items.AddRange(labels);box.SelectedIndex=0;Place(this,box,x,y,width,32);
   box.SelectedIndexChanged+=delegate{Render();};
  }
  public StatsView(Harekaze app){
   owner=app;table.CellPainting+=app.PaintGlassTable;Text="Harekaze   /   Analytics";Font=owner.Font;BackColor=bg;ForeColor=textInk;
   StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
   ClientSize=new Size(Px(1040),Px(700));
   Place(this,new UiLabel{Text="Gaming analytics",Font=new Font("Segoe UI Semibold",20)},24,16,355,49);
   Choice(games,386,25,248,"All games");Choice(range,648,25,154,"Last 7 days","Last 30 days","Last 90 days");
   Caption("c/kWh",935,28,85);
   rate.Maximum=1000;rate.DecimalPlaces=2;rate.Increment=.5m;rate.BackColor=panel;rate.ForeColor=textInk;
   Place(this,rate,826,25,102,33);
   try{
    decimal v;
    if(File.Exists(tariff)&&decimal.TryParse(File.ReadAllText(tariff),NumberStyles.Number,CultureInfo.InvariantCulture,out v)&&v>=0&&v<=rate.Maximum)rate.Value=v;
   }catch(Exception){message="Could not read tariff.";}
   rate.ValueChanged+=delegate{
    try{Directory.CreateDirectory(Path.GetDirectoryName(tariff));File.WriteAllText(tariff,rate.Value.ToString(CultureInfo.InvariantCulture));}
    catch(Exception){message="Could not save tariff.";}
    Render();
   };
   string[] names={"Playtime","GPU energy","Estimated GPU cost","Peak GPU temperature"};
   for(int i=0;i<4;i++){
    Caption(names[i],26+251*i,83,235);
    totals[i]=new StatCard{Font=new Font("Segoe UI Semibold",18),BackColor=panel};
    Place(this,totals[i],24+i*251,111,238,58);
   }
   Place(this,new UiLabel{Text="Daily trends",Font=new Font("Segoe UI Semibold",14)},24,192,200,36);
   Choice(metric,766,190,249,"Playtime","GPU energy","Average board power","Peak GPU temperature","Average GPU load");
   Place(this,chart,24,233,991,157);chart.Paint+=DrawDays;
   chart.MouseMove+=delegate(object sender,MouseEventArgs e){
    if(days.Length==0)return;
    int i=(int)Math.Floor((e.X-Px(75))*days.Length/(double)(chart.Width-Px(92)));
    SetHover(i>=0&&i<days.Length?i:-1);
   };
   chart.MouseLeave+=delegate{SetHover(-1);};
   hint.ForeColor=mint;Place(this,hint,26,400,990,27);
   Caption("By game",24,440,250);
   tableTitle.ForeColor=owner.muted;tableTitle.TextAlign=ContentAlignment.MiddleRight;Place(this,tableTitle,290,440,723,30);

   table.BackgroundColor=bg;table.ReadOnly=true;table.AllowUserToAddRows=false;table.AllowUserToDeleteRows=false;table.RowHeadersVisible=false;
   table.MultiSelect=false;table.SelectionMode=DataGridViewSelectionMode.FullRowSelect;table.BorderStyle=BorderStyle.None;table.GridColor=bg;
   table.DefaultCellStyle.BackColor=panel;table.DefaultCellStyle.SelectionBackColor=Tint(panel,mint,24);
   table.EnableHeadersVisualStyles=false;table.ColumnHeadersDefaultCellStyle.BackColor=bg;table.ColumnHeadersDefaultCellStyle.ForeColor=owner.muted;
   table.ColumnHeadersHeight=Px(30);table.RowTemplate.Height=Px(32);table.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
   Place(this,table,24,481,991,146);notice.ForeColor=owner.muted;Place(this,notice,26,643,986,54);
   refresh.Tick+=delegate{if(Visible&&WindowState!=FormWindowState.Minimized&&owner.WindowState!=FormWindowState.Minimized&&!games.DroppedDown&&!range.DroppedDown&&!metric.DroppedDown)Reload();};
   Activated+=delegate{if(!owner.testing)Reload();};
   Disposed+=delegate{refresh.Dispose();};
   if(app.testing){StartPosition=FormStartPosition.Manual;Location=new Point(-25000,-25000);ShowInTaskbar=false;}
   else refresh.Start();
   Reload();
  }
  public void Reload(){RefreshGames();}

  void RefreshGames(){
   loading=true;var selected=games.Text;
   games.Items.Clear();games.Items.Add("All games");
   foreach(var name in owner.book.History.Select(x=>x.Title).Where(x=>!String.IsNullOrEmpty(x)).Distinct().OrderBy(x=>x))games.Items.Add(name);
   games.SelectedIndex=Math.Max(0,games.Items.IndexOf(selected));loading=false;Render();
  }
  void Columns(string[] labels,int[] widths){
   table.Rows.Clear();table.Columns.Clear();
   for(int i=0;i<labels.Length;i++){
    var c=table.Columns[table.Columns.Add(labels[i],UiStrings.Get(labels[i]))];c.FillWeight=widths[i];c.SortMode=DataGridViewColumnSortMode.NotSortable;
   }
  }
  void Render(){
   if(loading||totals[3]==null)return;
   int length=new[]{7,30,90}[Math.Max(0,range.SelectedIndex)];
   var start=DateTime.Today.AddDays(1-length);
   days=Enumerable.Range(0,length).Select(i=>new Daily{Day=start.AddDays(i)}).ToArray();
   var shared=SharedRuns(owner.book.History);
   var sum=new Daily();var byTitle=new Dictionary<string,Daily>();
   foreach(var r in owner.book.History){
    int index=(r.Started.Date-start).Days;
    if(index<0||index>=length||String.IsNullOrEmpty(r.Title)||(games.SelectedIndex>0&&r.Title!=games.Text))continue;
    if(!byTitle.ContainsKey(r.Title))byTitle.Add(r.Title,new Daily());
    foreach(var bucket in new[]{sum,days[index],byTitle[r.Title]})bucket.Add(r,shared.Contains(r));
   }
   totals[0].Text=PlayTime(sum.Seconds);totals[1].Text=sum.Duration>0?(sum.Wh/1000).ToString("0.000")+" kWh":"—";
   totals[2].Text=rate.Value==0?"Set rate":sum.Duration>0?Price(sum.Wh,rate.Value):"—";totals[3].Text=Value(sum.Peak," °C");

   int first=table.FirstDisplayedScrollingRowIndex;

    tableTitle.Text=sum.Count+" sessions   /   "+PlayTime(sum.Duration)+" of board power samples";
    Columns(new[]{"Game","Sessions","Playtime","GPU load","Avg W","Peak °C","Energy","GPU cost"},new[]{206,87,115,92,74,88,106,100});
    foreach(var pair in byTitle.OrderByDescending(x=>x.Value.Seconds)){
     var a=pair.Value;
     table.Rows.Add(pair.Key,a.Count,PlayTime(a.Seconds),Value(a.Metric(4),"%"),Value(a.Metric(2),""),Value(a.Peak,""),a.Duration>0?a.Wh.ToString("0.0")+" Wh":"—",a.Duration>0&&rate.Value>0?Price(a.Wh,rate.Value):"—");
    }

   if(first>0&&first<table.Rows.Count)table.FirstDisplayedScrollingRowIndex=first;
   notice.Text=message!=""?message:"GPU board power only. "+(sum.Shared>0?sum.Shared+" overlapping sessions excluded from energy and cost.":"");

   hover=-2;SetHover(-1);
  }

  void SetHover(int index){
   if(index==hover)return;hover=index;chart.Invalidate();
   if(index<0){
    hint.Text=days.Any(d=>d.Count>0)?"":owner.book.Enabled?"No matching sessions.":"Game tracking is off.";
    return;
   }
   var a=days[index];
   hint.Text=a.Day.ToString(UiStrings.Active=="zh-CN"?"M月d日":"ddd d MMM")+"    /    "+(a.Count==0?UiStrings.Get("No sessions"):a.Count+(UiStrings.Active=="zh-CN"?" 次游戏":a.Count==1?" session":" sessions")+"    |    "+PlayTime(a.Seconds)+"    |    GPU "+Value(a.Metric(4),"%")+"    |    "+UiStrings.Get("Peak")+" "+Value(a.Peak," °C")+"    |    "+(a.Duration>0?a.Wh.ToString("0.0")+" Wh    |    "+Value(a.Metric(2)," W"):UiStrings.Get("Energy unavailable")));
  }
  void DrawDays(object sender,PaintEventArgs e){
   if(days.Length==0)return;
   var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   int m=metric.SelectedIndex;var values=days.Select(x=>x.Metric(m)).ToArray();
   double ceiling=Math.Max(1,Math.Ceiling(values.Max()));if(m==4)ceiling=100;
   int left=Px(75),bottom=chart.Height-Px(35),height=bottom-Px(19);
   double step=(chart.Width-left-Px(17))/(double)days.Length;
   if(daylight)DayCard(g,new Rectangle(1,1,chart.Width-3,chart.Height-3),false,false);
   else if(glass)Pane(g,new Rectangle(1,1,chart.Width-3,chart.Height-3),panel,true);
   else using(var brush=new SolidBrush(panel))Card(g,brush,new Rectangle(0,0,chart.Width-1,chart.Height-1),Px(12));
   using(var line=new Pen(daylight?Color.FromArgb(54,mint):Color.FromArgb(47,68,89)))for(int j=0;j<3;j++){
    int y=bottom-height*j/2;g.DrawLine(line,left,y,chart.Width-Px(17),y);
    TextRenderer.DrawText(g,(ceiling*j/2).ToString("0.#")+units[m],Font,new Rectangle(0,y-Px(10),left-Px(8),Px(22)),owner.muted,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
   }
   for(int i=0;i<days.Length;i++){
    int x=left+(int)((i+.5)*step),width=Math.Max(2,Math.Min(Px(54),(int)(step*.70)));
    if(values[i]>0){
     int h=Math.Max(2,(int)Math.Round(values[i]/ceiling*height));
     var tone=i==hover?textInk:m==3?amber:mint;
     if(glass)Shine(g,new Rectangle(x-width/2,bottom-h,width,h),tone);
     else using(var fill=new SolidBrush(tone))Card(g,fill,new Rectangle(x-width/2,bottom-h,width,h),Px(5));
    }
    if(i%(days.Length==7?1:days.Length/6)==0){
     TextRenderer.DrawText(g,days[i].Day.ToString(UiStrings.Active=="zh-CN"?"M/d":"d MMM"),Font,new Rectangle(x-Px(36),bottom+Px(4),Px(72),Px(24)),owner.muted,TextFormatFlags.HorizontalCenter);
    }
   }
  }
  public void Check(){
   if(Price(1000,40m)!="A$0.40"||Price(1000,0)!="Set rate")throw new Exception("Tariff calculation");
   GameRun a=new GameRun{Started=DateTime.Today,Duration=45},b=new GameRun{Started=DateTime.Today.AddSeconds(40),Duration=8};
   if(SharedRuns(new[]{a,b}).Count!=2)throw new Exception("Overlap detection");
   range.SelectedIndex=2;metric.SelectedIndex=3;games.SelectedIndex=1;
   if(days.Length!=90||table.Rows.Count!=1)throw new Exception("Analytics filter");
   range.SelectedIndex=0;metric.SelectedIndex=0;games.SelectedIndex=0;rate.Value=40;

   using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save("test-data/analytics.png");}
  }
 }
 StatsView statsWindow;
 void OpenAnalytics(){
  if(statsWindow!=null&&!statsWindow.IsDisposed){statsWindow.WindowState=FormWindowState.Normal;statsWindow.Reload();statsWindow.Activate();return;}
  statsWindow=new StatsView(this);statsWindow.Show(this);
 }
 void TestAnalytics(){
  var saved=book;var savedHome=home;
  home=Path.Combine(home,"Analytics");
  try{
  book=new SessionBook();
  for(int i=0;i<7;i++){
   double seconds=new[]{3600,2700,0,6900,5400,1800,4300}[i];
   if(seconds==0)continue;
   book.History.Add(new GameRun{Title=new[]{"Delta Force","War Thunder","Counter-Strike 2"}[i%3],Started=DateTime.Today.AddDays(-i),Duration=seconds,Measured=seconds,Joules=seconds*(195-i*6),PeakTemp=68-i,Loads=1,LoadSum=91-i*4,State="Ended"});
  }

  OpenAnalytics();statsWindow.Check();
  var original=prefs;
  try{
   SetPreferences(new Preferences{Accent=1,Aero=true});
   using(var bmp=new Bitmap(statsWindow.Width,statsWindow.Height)){
    statsWindow.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));bmp.Save("test-data/analytics-glass.png");
   }
   SetPreferences(new Preferences{Black=true});
   if(glass||statsWindow.BackColor!=Color.Black)throw new Exception("Analytics OLED restore");
  }finally{SetPreferences(original);statsWindow.Close();}
  }finally{book=saved;home=savedHome;}
 }
}
