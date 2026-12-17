using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Serialization;

public class Preferences {
 public int CloseAction,Accent,Seconds=2,Opacity=94;
 public bool Light,Aero,Black,Compact,AutoBattery,AutoOverlay;
 public void Validate(){
  if(CloseAction<0||CloseAction>2)CloseAction=0;
  if(Light)Black=Aero=false;
  if(Accent<0||Accent>=4)Accent=0;
  if(Seconds<1||Seconds>3)Seconds=2;
  Opacity=Math.Max(40,Math.Min(100,Opacity));
 }
}
partial class Harekaze {
 static readonly Color[] accents={Color.FromArgb(65,222,245),Color.FromArgb(172,151,255),Color.FromArgb(93,233,182),Color.FromArgb(255,157,127)};
 static readonly XmlSerializer prefsXml=new XmlSerializer(typeof(Preferences));
 static string ConfigPath{get{return Path.Combine(home,"Preferences","display.xml");}}
 Preferences prefs=new Preferences();
 static Preferences ReadPrefs(){
  try{if(File.Exists(ConfigPath))using(var file=File.OpenRead(ConfigPath)){
   var value=(Preferences)prefsXml.Deserialize(file);value.Validate();return value;
  }}catch(InvalidOperationException){}catch(IOException){}catch(UnauthorizedAccessException){}
  return new Preferences();
 }
 static void WritePrefs(Preferences v){
  v.Validate();Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
  using(var f=File.Create(ConfigPath+".tmp"))prefsXml.Serialize(f,v);
  if(File.Exists(ConfigPath))File.Replace(ConfigPath+".tmp",ConfigPath,null);else File.Move(ConfigPath+".tmp",ConfigPath);
 }
 static readonly Color[] glassAccents={Color.FromArgb(114,211,255),Color.FromArgb(199,175,255),Color.FromArgb(112,226,193),Color.FromArgb(255,169,151)};
 static readonly Color[] glassBases={Color.FromArgb(7,19,33),Color.FromArgb(20,16,36),Color.FromArgb(6,22,24),Color.FromArgb(31,16,23)};
 static readonly Color[] glassPanels={Color.FromArgb(23,51,76),Color.FromArgb(48,40,74),Color.FromArgb(18,56,56),Color.FromArgb(69,37,47)};
 static bool daylight;
 static Color textInk=Color.White;
 static readonly Color[] dayAccents={Color.FromArgb(0,98,144),Color.FromArgb(99,68,161),Color.FromArgb(0,106,88),Color.FromArgb(166,51,77)};
 static readonly Color dayBase=Color.FromArgb(231,243,251);
 static void Palette(Preferences p){
  daylight=p.Light;glass=p.Aero;
  textInk=daylight?Color.FromArgb(24,41,64):Color.White;
  amber=daylight?Color.FromArgb(168,62,48):Color.FromArgb(255,184,103);
  if(daylight){bg=dayBase;panel=Color.FromArgb(255,254,253);mint=dayAccents[p.Accent];return;}
  bg=p.Aero?glassBases[p.Accent]:p.Black?Color.Black:Color.FromArgb(12,21,35);
  panel=p.Aero?glassPanels[p.Accent]:p.Black?Color.FromArgb(22,24,29):Color.FromArgb(23,39,60);
  mint=(glass?glassAccents:accents)[p.Accent];
 }
 static Color ReplaceTone(Color c,Color[] old){
  if(c==old[3])return textInk;if(c==old[4])return daylight?Color.FromArgb(68,90,113):Color.FromArgb(151,184,207);if(c==old[5])return amber;if(c==old[0])return bg;if(c==old[1])return panel;if(c==old[2])return mint;return c;
 }
 static void RepaintTheme(Control c,Color[] old){
  if(c.IsDisposed)return;
  c.BackColor=ReplaceTone(c.BackColor,old);c.ForeColor=ReplaceTone(c.ForeColor,old);
  var gridView=c as DataGridView;
  if(gridView!=null){
   gridView.GridColor=gridView.BackgroundColor=bg;
   gridView.DefaultCellStyle.ForeColor=gridView.DefaultCellStyle.SelectionForeColor=textInk;gridView.DefaultCellStyle.BackColor=panel;
   gridView.DefaultCellStyle.SelectionBackColor=Tint(panel,mint,24);
   gridView.ColumnHeadersDefaultCellStyle.BackColor=ReplaceTone(gridView.ColumnHeadersDefaultCellStyle.BackColor,old);
   gridView.ColumnHeadersDefaultCellStyle.ForeColor=ReplaceTone(gridView.ColumnHeadersDefaultCellStyle.ForeColor,old);
  }
  foreach(Control child in c.Controls)RepaintTheme(child,old);
  if(c is Form&&c.IsHandleCreated){int dark=daylight?0:1;DwmSetWindowAttribute(c.Handle,20,ref dark,4);int color=ColorTranslator.ToWin32(bg);DwmSetWindowAttribute(c.Handle,35,ref color,4);}
  c.Invalidate();
 }
 void EnableBattery(){
  if(deviceTimer.Enabled||testing)return;
  LoadSamples();deviceTimer.Start();ScanDevices();
 }
 void SetPreferences(Preferences p){
  p.Validate();prefs=p;
  Color[] old={bg,panel,mint,textInk,muted,amber};Palette(p);muted=ReplaceTone(muted,old);
  if(!glass)FreeGlass();
  RepaintTheme(this,old);RepaintTheme(hud,old);
  foreach(var f in OwnedForms)if(!(f is OptionsWindow))RepaintTheme(f,old);
  trayMenu.BackColor=positions.BackColor=panel;
  timer.Interval=p.Seconds*1000;hud.Opacity=p.Opacity/100d;hud.Compact=p.Compact;hud.Seconds=p.Seconds;
  hud.ClientSize=new Size(Px(320),Px(p.Compact?53:100));
  if(hud.Visible)PositionHud(false);
  map.Invalidate();
  if(deviceList!=null&&!deviceList.IsDisposed)foreach(DataGridViewRow row in deviceList.Rows){
   var star=row.Cells[5];star.Style.ForeColor=star.Style.SelectionForeColor=pins.Contains((string)row.Tag)?mint:muted;
  }
  foreach(DataGridViewRow row in grid.Rows){
   var cell=row.Cells[3];
   if(cell.HasStyle)cell.Style.ForeColor=ReplaceTone(cell.Style.ForeColor,old);
  }
  UpdateStrip();RefreshDisplay();if(launcher!=null)launcher.RefreshSkin();
 }
 void SetupPreferences(){
  if(!testing)SetPreferences(ReadPrefs());
  trayMenu.Items.Add("Settings",null,delegate{RestoreWindow();ShowOptions();});
  if(!testing)Shown+=delegate{if(prefs.AutoBattery)EnableBattery();};
 }
 void ShowOptions(){
  using(var dialog=new OptionsWindow(this)){
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   var value=dialog.Value();
   try{
    if(dialog.login.Checked!=dialog.initialLogin)SetLogin(dialog.login.Checked);
    WritePrefs(value);
    if(dialog.minimise.Checked!=toTray.Checked){
     if(dialog.minimise.Checked)File.WriteAllText(pref,"enabled");else File.Delete(pref);
     toTray.Checked=dialog.minimise.Checked;
    }
   }catch(Exception e){MessageBox.Show(this,e.Message,"Could not save preferences");return;}
   SetPreferences(value);
   if(value.AutoBattery)EnableBattery();
   else if(deviceTimer.Enabled&&pins.Count==0&&(peripheralWindow==null||peripheralWindow.IsDisposed)){
    deviceTimer.Stop();devices.Clear();recent.Clear();peripheralMenu.Text="Peripherals…";
   }
   if(book.Enabled!=dialog.track.Checked&&!bookLocked)SetTracking(dialog.track.Checked);
   UpdateGameWatch();
  }
 }
 class OptionsWindow:DialogFrame {
  Harekaze app;
  int accent;
  Button[] tones=new Button[4];
  CheckBox aero=new CheckBox(),day=new CheckBox(); public bool initialLogin;public CheckBox login=new CheckBox();
  ComboBox closingChoice=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
  CheckBox automatic=new CheckBox();
  CheckBox black=new CheckBox(),compact=new CheckBox(),battery=new CheckBox();
  public CheckBox minimise=new CheckBox(),track=new CheckBox();
  NumericUpDown speed=new NumericUpDown(),alpha=new NumericUpDown();
  Surface preview=new Surface();
  void TextAt(string text,int x,int y,int w,bool title=false){
   Place(this,new Label{Text=text,ForeColor=title?textInk:app.muted,Font=title?new Font("Segoe UI Semibold",13):Font},x,y,w,34);
  }
  void Toggle(CheckBox c,string name,int x,int y,bool initial){
   c.Text=name;c.Checked=initial;c.AutoSize=false;c.Cursor=Cursors.Hand;
   Place(this,c,x,y,376,32);c.CheckedChanged+=delegate{preview.Invalidate();};
  }
  void Number(NumericUpDown n,int x,int y,int min,int max,int initial){
   n.Minimum=min;n.Maximum=max;n.Value=initial;n.BackColor=panel;n.ForeColor=textInk;
   Place(this,n,x,y,80,31);n.ValueChanged+=delegate{preview.Invalidate();};
  }
  void SelectTone(int i){
   var colors=day.Checked?dayAccents:aero.Checked?glassAccents:accents;accent=i;for(int j=0;j<4;j++){
    tones[j].BackColor=i==j?colors[j]:panel;tones[j].ForeColor=i==j?bg:colors[j];
   }
   preview.Invalidate();
  }
  public OptionsWindow(Harekaze a){
   app=a;var p=a.prefs;
   Text="Harekaze   /   Settings";BackColor=bg;ForeColor=textInk;Font=a.Font;
   StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
   ClientSize=new Size(Px(820),Px(608));
   Place(this,new Label{Text="Settings",Font=new Font("Segoe UI Semibold",21)},26,16,378,50);
   TextAt("Appearance",28,82,320,true);
   for(int j=0;j<4;j++){
    int i=j;var b=tones[j]=new SoftButton();
    app.StyleButton(b,new[]{"Cyan","Lilac","Mint","Coral"}[j],panel);
    Place(this,b,28+j*91,124,84,38);b.Click+=delegate{SelectTone(i);};
   }
   Toggle(black,"OLED black background",28,167,p.Black);
   Toggle(aero,"Aero Glass  ·  Preview",28,197,p.Aero);
   black.Width=Px(226);
   Toggle(day,"Light",268,167,p.Light);day.Width=Px(115);
   day.CheckedChanged+=delegate{if(day.Checked){aero.Checked=false;black.Checked=false;}SelectTone(accent);};
   black.CheckedChanged+=delegate{if(black.Checked)day.Checked=false;};
   aero.CheckedChanged+=delegate{if(aero.Checked)day.Checked=false;};
   black.Checked=p.Black&&!p.Aero;

   black.CheckedChanged+=delegate{if(black.Checked&&aero.Checked)aero.Checked=false;};
   aero.CheckedChanged+=delegate{if(aero.Checked){black.Checked=false;SelectTone(1);}else {SelectTone(accent);}preview.Invalidate();};
   TextAt("Gaming overlay",28,231,330,true);
   Toggle(compact,"Compact layout",28,272,p.Compact);
   TextAt("Overlay opacity (%)",28,320,255);Number(alpha,301,317,40,100,p.Opacity);
   TextAt("Sensor interval (seconds)",28,369,270);Number(speed,301,366,1,3,p.Seconds);
   TextAt("Preview",423,82,340,true);
   preview.BackColor=Color.Transparent;Place(this,preview,423,124,369,153);preview.Paint+=DrawPreview;
   TextAt("Background activity",423,296,378,true);
   Toggle(minimise,"Minimise to the system tray",423,330,a.toTray.Checked);
   Toggle(battery,"Start battery monitoring on launch",423,362,p.AutoBattery);
   Toggle(track,"Track listed games automatically",423,394,a.book.Enabled);track.Enabled=!a.bookLocked;
   Toggle(login,"Start in tray at Windows sign-in",423,426,initialLogin=!a.testing&&LoginEnabled());
   TextAt("When closing",423,467,158);
   closingChoice.Items.AddRange(new[]{"Ask every time","Minimise to tray","Exit Harekaze"});
   closingChoice.SelectedIndex=p.CloseAction;
   Place(this,closingChoice,583,463,205,32);
   Toggle(automatic,"Show overlay when a listed game starts",28,414,p.AutoOverlay);
   TextAt("Game detection works without session logging.",28,464,393);
   var reset=new SoftButton();app.StyleButton(reset,"Reset appearance",panel);Place(this,reset,28,540,192,42);
   reset.Click+=delegate{day.Checked=false;aero.Checked=false;SelectTone(0);black.Checked=false;compact.Checked=false;alpha.Value=94;};
   var cancel=new SoftButton{DialogResult=DialogResult.Cancel};app.StyleButton(cancel,"Cancel",panel);Place(this,cancel,512,540,118,42);
   var save=new SoftButton{DialogResult=DialogResult.OK};app.StyleButton(save,"Save settings",mint);Place(this,save,642,540,150,42);
   AcceptButton=save;CancelButton=cancel;SelectTone(p.Accent);
   if(a.testing){StartPosition=FormStartPosition.Manual;Location=new Point(-26000,-26000);ShowInTaskbar=false;}
  }
  void DrawPreview(object sender,PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   var tone=(day.Checked?dayAccents:aero.Checked?glassAccents:accents)[accent];var r=app.points.LastOrDefault()??new Reading();
   if(!aero.Checked&&!day.Checked)using(var fill=new SolidBrush(black.Checked?Color.FromArgb(30,31,38):Color.FromArgb(34,54,78)))Card(g,fill,preview.ClientRectangle,Px(12));
   int y=compact.Checked?48:20;
   if(aero.Checked)using(var baseFill=new SolidBrush(Color.FromArgb((int)(alpha.Value*255/100),glassBases[accent])))Card(g,baseFill,new Rectangle(Px(16),Px(y),Px(337),Px(compact.Checked?57:112)),Px(9));
   else
   using(var fill=new SolidBrush(Color.FromArgb((int)(alpha.Value*255/100),day.Checked?Color.White:black.Checked?Color.Black:Color.FromArgb(12,21,35))))Card(g,fill,new Rectangle(Px(16),Px(y),Px(337),Px(compact.Checked?57:112)),Px(9));
   using(var f=new Font("Consolas",10,FontStyle.Bold)){
    Action<string,int,Color> row=(s,dy,c)=>TextRenderer.DrawText(g,s,f,new Point(Px(30),Px(y+dy)),c==textInk?(day.Checked?Color.FromArgb(24,41,64):Color.White):c,TextFormatFlags.NoPadding);
    row("H A R E K A Z E            "+speed.Value+" s",8,tone);
    row("GPU   "+Harekaze.Value(r.Gpu,"%")+"    "+Harekaze.Value(r.Temp," °C")+"    "+Harekaze.Value(r.Watts," W"),31,textInk);
    if(!compact.Checked){
     row("CPU   "+Harekaze.Value(r.Cpu,"%")+"    RAM   "+Harekaze.Value(r.Ram," GiB"),57,textInk);
     row("VRAM  "+Harekaze.Value(r.Vram," GiB")+"    "+Harekaze.Value(r.Clock," MHz"),83,textInk);
    }
   }
  }
  public Preferences Value(){return new Preferences{CloseAction=closingChoice.SelectedIndex,Light=day.Checked,Aero=aero.Checked,Accent=accent,Black=black.Checked,Compact=compact.Checked,Seconds=(int)speed.Value,Opacity=(int)alpha.Value,AutoBattery=battery.Checked,AutoOverlay=automatic.Checked};}
 }
 void TestSettings(){
  var saved=prefs;
  using(var dialog=new OptionsWindow(this)){
   dialog.Show(this);
   using(var img=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(img,new Rectangle(0,0,img.Width,img.Height));img.Save("test-data/settings.png");}
  }
  var custom=new Preferences{CloseAction=1,Black=true,Compact=true,Opacity=70,Seconds=1,Accent=1,AutoOverlay=true};
  WritePrefs(custom);SetPreferences(ReadPrefs());
  if(prefs.CloseAction!=1||!prefs.AutoOverlay||bg!=Color.Black||timer.Interval!=1000||hud.Height!=Px(53)||mint!=accents[1])throw new Exception("Preferences");
  CheckHeader();
  using(var img=new Bitmap(Width,Height)){DrawToBitmap(img,new Rectangle(0,0,Width,Height));img.Save("test-data/oled.png");}
  WritePrefs(saved);SetPreferences(ReadPrefs());CheckHeader();
  if(timer.Interval!=2000||hud.Height!=Px(100)||mint!=accents[0])throw new Exception("Preference restore");
 }
}
