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
 static readonly Color[] accents={Color.FromArgb(65,222,245),Color.FromArgb(193,170,255),Color.FromArgb(93,233,182),Color.FromArgb(255,152,157)};
 static readonly Lazy<XmlSerializer> prefsXmlCache=new Lazy<XmlSerializer>(()=>new XmlSerializer(typeof(Preferences)));
 static XmlSerializer prefsXml {get{return prefsXmlCache.Value;}}
 const string DisplayVersion="1.1 RC17";
 static string ConfigPath{get{return Path.Combine(home,"Preferences","display.xml");}}
 Preferences prefs=new Preferences();
 static Preferences TryPrefs(string path){
  try{if(File.Exists(path))using(var file=File.OpenRead(path)){
   var value=(Preferences)prefsXml.Deserialize(file);if(value!=null)value.Validate();return value;
  }}catch(InvalidOperationException){}catch(IOException){}catch(UnauthorizedAccessException){}
  return null;
 }
 static Preferences ReadPrefs(){
  return TryPrefs(ConfigPath)??TryPrefs(ConfigPath+".bak")??new Preferences();
 }
 static void WritePrefs(Preferences v){
  v.Validate();Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
  using(var f=File.Create(ConfigPath+".tmp"))prefsXml.Serialize(f,v);
  if(File.Exists(ConfigPath))File.Replace(ConfigPath+".tmp",ConfigPath,TryPrefs(ConfigPath)==null?null:ConfigPath+".bak");
  else File.Move(ConfigPath+".tmp",ConfigPath);
 }
 static void TestUpgrade(){
  var dir=home;home=Path.Combine(dir,"Upgrade");
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
   File.WriteAllText(ConfigPath,"<Preferences><Accent>2</Accent><Aero>true</Aero><AutoBattery>true</AutoBattery></Preferences>");
   var old=ReadPrefs();
   if(old.Accent!=2||!old.Aero||!old.AutoBattery||old.Seconds!=2||old.Opacity!=94)throw new Exception("Legacy preferences");
   old.CloseAction=1;WritePrefs(old);WritePrefs(new Preferences());
   File.WriteAllText(ConfigPath,"<damaged");
   var restored=ReadPrefs();
   if(restored.CloseAction!=1||restored.Accent!=2)throw new Exception("Preference backup");
   WritePrefs(restored);
   if(TryPrefs(ConfigPath+".bak")==null||TryPrefs(ConfigPath)==null)throw new Exception("Preference repair");
  }finally{home=dir;}
 }
 static readonly Color[] glassAccents={Color.FromArgb(137,221,255),Color.FromArgb(213,195,255),Color.FromArgb(135,236,209),Color.FromArgb(255,190,185)};
 static readonly Color[] glassBases={Color.FromArgb(7,19,33),Color.FromArgb(20,16,36),Color.FromArgb(6,22,24),Color.FromArgb(31,16,23)};
 static readonly Color[] glassPanels={Color.FromArgb(23,51,76),Color.FromArgb(48,40,74),Color.FromArgb(18,56,56),Color.FromArgb(69,37,47)};
 static bool daylight;
 static Color textInk=Color.White;
 static readonly Color[] dayAccents={Color.FromArgb(0,82,128),Color.FromArgb(90,55,150),Color.FromArgb(0,92,76),Color.FromArgb(111,48,66)};
 static readonly Color[] oledAccents={Color.FromArgb(82,211,255),Color.FromArgb(186,167,255),Color.FromArgb(85,226,192),Color.FromArgb(255,146,182)};
 static readonly string[][] toneNames={
  new[]{"Cyan","Lilac","Mint","Coral"},
  new[]{"Ice","Violet","Jade","Rose"},
  new[]{"Sky","Wisteria","Seafoam","Blush"},
  new[]{"Ocean","Iris","Pine","Rosewood"}
 };
 static Color[] Tones(int style){
  return style==3?dayAccents:style==2?glassAccents:style==1?oledAccents:accents;
 }
 static readonly Color dayBase=Color.FromArgb(231,243,251);
 struct OverlayStyle {
  public Color Base,Panel,Accent,Ink,Warning;
  public bool Glass,Light;
  public OverlayStyle(Preferences p){
   Glass=p.Aero;Light=p.Light;
   Ink=Light?Color.FromArgb(24,41,64):Color.White;
   Warning=Light?Color.FromArgb(190,36,105):Color.FromArgb(255,184,103);
   Base=Light?dayBase:Glass?glassBases[p.Accent]:p.Black?Color.Black:Color.FromArgb(12,21,35);
   Panel=Light?Color.FromArgb(255,254,253):Glass?glassPanels[p.Accent]:p.Black?Color.FromArgb(22,24,29):Color.FromArgb(23,39,60);
   Accent=Tones(Light?3:Glass?2:p.Black?1:0)[p.Accent];
  }
  public void Background(Graphics g,Size size,int radius){
   g.Clear(Base);
   if(Light)DayCard(g,new Rectangle(0,0,size.Width,size.Height),false,size.Height>=Px(50),Px(radius),true);
   else if(Glass)PaintPane(g,new Rectangle(1,1,size.Width-3,size.Height-3),Panel,true,Px(radius),Base,Accent);
  }
 }
 static OverlayStyle appliedStyle=new OverlayStyle(new Preferences());
 static void Palette(Preferences p){
  appliedStyle=new OverlayStyle(p);
  daylight=appliedStyle.Light;glass=appliedStyle.Glass;
  textInk=appliedStyle.Ink;amber=appliedStyle.Warning;
  bg=appliedStyle.Base;panel=appliedStyle.Panel;mint=appliedStyle.Accent;
 }
 static Color ReplaceTone(Color c,Color[] old){
  if(c==old[3])return textInk;if(c==old[4])return daylight?Color.FromArgb(50,72,94):Color.FromArgb(194,209,227);if(c==old[5])return amber;if(c==old[0])return bg;if(c==old[1])return panel;if(c==old[2])return mint;return c;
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
  if(wall!=null)wall.SyncColors();
  if(!glass)FreeGlass();
  RepaintTheme(this,old);RepaintTheme(hud,old);if(!daylight)ClearSakura();Invalidate();
  foreach(var f in OwnedForms)if(!(f is OptionsWindow))RepaintTheme(f,old);
  trayMenu.BackColor=positions.BackColor=panel;
  timer.Interval=p.Seconds*1000;hud.Opacity=p.Opacity/100d;hud.Compact=p.Compact;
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
  if(testing||Visible||hiddenInTray)UpdateStrip();
  RefreshDisplay();if(launcher!=null)launcher.RefreshSkin();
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
   SetPreferences(value);dialog.ApplyModules();
   if(value.AutoBattery)EnableBattery();
   else if(deviceTimer.Enabled&&pins.Count==0&&(peripheralWindow==null||peripheralWindow.IsDisposed)){
    deviceTimer.Stop();devices.Clear();recent.Clear();peripheralMenu.Text="Peripherals…";
   }
   if(book.Enabled!=dialog.track.Checked&&!bookLocked)SetTracking(dialog.track.Checked);
   UpdateGameWatch();
  }
 }
 // The preview palette can be the opposite brightness to the open dialog.
 sealed class ToneButton:SoftButton {
  public Color Sample;
  public bool Chosen;
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;
   var state=g.Save();
   g.TranslateTransform(-Left,-Top);
   using(var args=new PaintEventArgs(g,Bounds))InvokePaintBackground(Parent,args);
   g.Restore(state);
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   var box=new Rectangle(1,1,Width-3,Height-3);
   using(var fill=new SolidBrush(Chosen?Sample:panel))Card(g,fill,box,Px(8));
   if(!Chosen&&glass)Pane(g,box,panel);
   if(!Chosen&&daylight)DayCard(g,box,false,false,Px(8));
   int x=Px(16),y=Height/2,r=Px(6);
   if(Chosen){
    using(var pen=new Pen(ForeColor,2*scale))g.DrawLines(pen,new[]{new Point(x-r,y),new Point(x-1,y+Px(4)),new Point(x+r,y-Px(4))});
   }else{
    using(var dot=new SolidBrush(Sample))g.FillEllipse(dot,x-r,y-r,2*r,2*r);
    using(var rim=new Pen(Color.FromArgb(125,textInk)))g.DrawEllipse(rim,x-r,y-r,2*r,2*r);
   }
   HighlightFace(g,Px(8),Chosen);
   DrawCaption(g,Text,new Rectangle(Px(25),0,Width-Px(30),Height),ForeColor,ContentAlignment.MiddleCenter);
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(box,-3,-3),ForeColor,Chosen?Sample:panel);
  }
 }
 class OptionsWindow:DialogFrame {
  Harekaze app;
  int accent;
  Button[] tones=new Button[4];
  readonly Picker appearance=new Picker();
  bool BlackStyle{get{return appearance.SelectedIndex==1;}}
  bool GlassStyle{get{return appearance.SelectedIndex==2;}}
  bool LightStyle{get{return appearance.SelectedIndex==3;}}
  public bool initialLogin;public CheckBox login=new UiCheck();
  readonly Picker closingChoice=new Picker{AccessibleName="When closing"};
  CheckBox automatic=new UiCheck();
  CheckBox compact=new UiCheck(),battery=new UiCheck();
  public CheckBox minimise=new UiCheck(),track=new UiCheck();
  NumericUpDown speed=new NumericUpDown(),alpha=new NumericUpDown();
  Surface preview=new Surface();
  void TextAt(string text,int x,int y,int w,bool title=false){
   Place(this,new UiLabel{Text=text,ForeColor=title?textInk:app.muted,Font=title?new Font("Segoe UI Semibold",13):Font},x,y,w,34);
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
   int style=appearance.SelectedIndex;var colors=Tones(style);accent=i;for(int j=0;j<4;j++){
    tones[j].Text=toneNames[style][j];
    var swatch=(ToneButton)tones[j];
    swatch.Sample=colors[j];swatch.Chosen=i==j;
    swatch.ForeColor=i==j?(LightStyle?Color.White:Color.FromArgb(12,21,35)):textInk;
    swatch.AccessibleName=swatch.Text+(i==j?", selected":"");swatch.Invalidate();
   }
   preview.Invalidate();
  }
  readonly string[] pages={"General","Appearance","Monitoring","Gaming overlay","Dock","Backup","About"};
  readonly Button[] navigation=new Button[7];
  readonly System.Collections.Generic.Dictionary<Control,int> sections=new System.Collections.Generic.Dictionary<Control,int>();
  readonly Picker netMode=new Picker(),dockMode=new Picker(),dockPosition=new Picker(),companion=new Picker(),petSize=new Picker();
  readonly CheckBox scheduled=new UiCheck(),dockOn=new UiCheck(),reactions=new UiCheck();
  int building=-1;
  void Page(int page){
   SuspendLayout();
   foreach(var pair in sections)pair.Key.Visible=pair.Value==page;
   for(int i=0;i<pages.Length;i++)app.StyleButton(navigation[i],pages[i],i==page?mint:panel);
   ResumeLayout();Invalidate(true);
  }
  void Field(Picker field,string label,int y,string[] options,int index){
   TextAt(label,246,y+4,220);field.AccessibleName=label;field.Items.AddRange(options);
   field.SelectedIndex=index;Place(this,field,476,y,275,34);
  }
  public void ApplyModules(){
   if(app.daily.Checked!=scheduled.Checked)app.daily.Checked=scheduled.Checked;
   if(app.healthMode!=netMode.SelectedIndex)app.policy.SelectedIndex=netMode.SelectedIndex;
   app.launcher.ApplyOptions(dockOn.Checked,dockMode.SelectedIndex,dockPosition.SelectedIndex,companion.SelectedIndex,petSize.SelectedIndex,reactions.Checked);
  }
  public OptionsWindow(Harekaze a){
   app=a;var p=a.prefs;
   Text="Harekaze   /   Settings";BackColor=bg;ForeColor=textInk;Font=a.Font;
   StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
   ClientSize=new Size(Px(806),Px(542));
   Place(this,new UiLabel{Text="Settings",Font=new Font("Segoe UI Semibold",20)},22,26,182,50);
   for(int j=0;j<pages.Length;j++){
    int index=j;var b=navigation[j]=new SoftButton();Place(this,b,20,95+54*j,176,43);
    b.Click+=delegate{Page(index);};
   }
   ControlAdded+=delegate(object sender,ControlEventArgs e){if(building>=0)sections[e.Control]=building;};
   building=0;
   TextAt("Startup and window",246,45,500,true);
   Toggle(login,"Start in tray at Windows sign-in",246,111,initialLogin=!a.testing&&LoginEnabled());
   Toggle(minimise,"Minimise to the system tray",246,161,a.toTray.Checked);
   Field(closingChoice,"When closing",223,new[]{"Ask every time","Minimise to tray","Exit Harekaze"},p.CloseAction);
   building=1;
   TextAt("Appearance",246,40,340,true);
   for(int j=0;j<4;j++){
    int i=j;var b=tones[j]=new ToneButton();
    app.StyleButton(b,toneNames[0][j],panel);
    Place(this,b,246+j*129,177,118,40);b.Click+=delegate{SelectTone(i);};
   }
   Field(appearance,"Style",105,new[]{"Modern Metro","OLED Black","Aero Glass","Sakura Light"},p.Light?3:p.Aero?2:p.Black?1:0);
   appearance.SelectedIndexChanged+=delegate{SelectTone(accent);};
   TextAt("Overlay preview",246,232,250);
   preview.BackColor=Color.Transparent;Place(this,preview,246,265,506,182);preview.Paint+=DrawPreview;
   var reset=new SoftButton();app.StyleButton(reset,"Reset style",panel);Place(this,reset,618,37,133,39);
   reset.Click+=delegate{appearance.SelectedIndex=0;SelectTone(0);};
   building=2;
   TextAt("Monitoring",246,45,500,true);
   TextAt("Refresh interval (s)",246,108,320);Number(speed,671,105,1,3,p.Seconds);
   Field(netMode,"Connection checks",164,new[]{"Games + Connection tab","Always","Off"},a.healthMode);
   Toggle(battery,"Monitor batteries at startup",246,223,p.AutoBattery);
   Toggle(scheduled,"Daily folder scan",246,282,a.daily.Checked);
   building=3;
   TextAt("Gaming overlay",246,45,500,true);
   Toggle(track,"Track listed games automatically",246,101,a.book.Enabled);track.Enabled=!a.bookLocked;
   Toggle(automatic,"Show overlay for tracked games",246,145,p.AutoOverlay);
   Toggle(compact,"Compact layout",246,189,p.Compact);
   TextAt("Opacity (%)",246,246,300);Number(alpha,671,241,40,100,p.Opacity);
   building=4;
   TextAt("Floating dock",246,45,500,true);
   Toggle(dockOn,"Enable dock",246,102,a.DockEnabled);
   Field(dockMode,"Behaviour",164,new[]{"Edge hover","Always floating","Companion mode"},a.launcher.ModeIndex);
   var placements=new[]{"Top centre","Bottom centre","Left edge","Right edge","Custom position"};
   Field(dockPosition,"Position",223,placements.Take(a.launcher.PlaceIndex==4?5:4).ToArray(),a.launcher.PlaceIndex);
   Field(companion,"Companion",278,new[]{"Automatic","Harekaze","Chibi","Chibi - Full Body"},a.launcher.AppearanceIndex);
   Field(petSize,"Companion size",328,new[]{"Small","Medium","Large"},a.launcher.SizeIndex);
   Toggle(reactions,"Animate chibi expressions",246,374,a.launcher.Animated);

   building=5;
   TextAt("Backup and restore",246,45,510,true);
   var export=new SoftButton();var restore=new SoftButton();
   app.StyleButton(export,"Export backup",mint);
   app.StyleButton(restore,Backup.Queued?"Cancel restore":"Restore backup",panel);
   Place(this,export,246,111,231,43);Place(this,restore,492,111,245,43);
   export.Click+=delegate{Backup.Export(this);};
   restore.Click+=delegate{Backup.Restore(this);app.StyleButton(restore,Backup.Queued?"Cancel restore":"Restore backup",panel);};
   TextAt("Includes saved preferences and dock shortcuts.",246,177,530);
   TextAt("Restores on next launch after saving a recovery copy.",246,211,536);
   building=6;
   TextAt("Harekaze   /   晴風",246,45,510,true);
   TextAt("Version "+DisplayVersion+"    ·    Windows x64",246,97,337);
   var copy=new SoftButton();app.StyleButton(copy,"Copy version",panel);Place(this,copy,603,94,148,39);
   copy.Click+=delegate{
    try{Clipboard.SetText("Harekaze "+DisplayVersion+" (Windows x64)");copy.Text="Copied";}
    catch(System.Runtime.InteropServices.ExternalException){copy.Text="Try again";}
   };
   TextAt("Shortcuts",246,183,510,true);
   string[] actions={"Show or hide dock","Toggle overlay","Next overlay corner","Move companion","Sensor Wall / fullscreen"};
   string[] keys={"Ctrl + Alt + F9","Ctrl + Alt + F10","Ctrl + Alt + F11","Shift + drag","F11"};
   for(int i=0;i<keys.Length;i++){TextAt(actions[i],246,240+43*i,270);TextAt(keys[i],555,240+43*i,210);}
   building=-1;
   var cancel=new SoftButton{DialogResult=DialogResult.Cancel};app.StyleButton(cancel,"Cancel",panel);Place(this,cancel,484,478,118,42);
   var save=new SoftButton{DialogResult=DialogResult.OK};app.StyleButton(save,"Save settings",mint);Place(this,save,614,478,170,42);
   AcceptButton=save;CancelButton=cancel;SelectTone(p.Accent);Page(0);
   if(a.testing){StartPosition=FormStartPosition.Manual;Location=new Point(-26000,-26000);ShowInTaskbar=false;}
  }
  void PreviewLayer(Graphics target,Size size,int y,int radius,float opacity,Action<Graphics> paint){
   using(var image=new Bitmap(size.Width,size.Height,System.Drawing.Imaging.PixelFormat.Format24bppRgb))
   using(var attr=new System.Drawing.Imaging.ImageAttributes()){
    using(var layer=Graphics.FromImage(image))paint(layer);
    float ratio=Math.Min(1f,(preview.Width-Px(24))/(float)size.Width);
    var dest=new Rectangle(Px(12),y,(int)(size.Width*ratio),(int)(size.Height*ratio));
    var state=target.Save();
    using(var shape=Curve(dest,Px(radius)))target.SetClip(shape,System.Drawing.Drawing2D.CombineMode.Intersect);
    attr.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix{Matrix33=opacity});
    target.DrawImage(image,dest,0,0,size.Width,size.Height,GraphicsUnit.Pixel,attr);
    target.Restore(state);
   }
  }
  void DrawPreview(object sender,PaintEventArgs e){
   var settings=Value();var style=new OverlayStyle(settings);
   var size=new Size(Px(320),Px(settings.Compact?53:100));
   bool demo=app.pins.Count==0;
   var labels=demo?new[]{"Mouse","Keyboard","Headset"}:app.pins.Select(app.PinName).ToArray();
   var levels=demo?new[]{68,100,42}:app.pins.Select(k=>app.devices.ContainsKey(k)?app.devices[k].Level:-1).ToArray();
   var widths=Strip.MeasureLabels(labels);
   var stripSize=new Size(widths.Sum(),Px(26));
   int pad=Px(12),labelY=pad+size.Height+Px(5),stripY=labelY+Px(23);
   int width=Math.Min(preview.Width,Math.Max(size.Width,stripSize.Width)+2*pad);
   var area=new Rectangle(0,0,width-1,stripY+stripSize.Height+pad);
   var g=e.Graphics;
   var state=g.Save();
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var clip=Curve(area,Px(12)))
   using(var wash=new System.Drawing.Drawing2D.LinearGradientBrush(area,Color.FromArgb(85,112,139),Color.FromArgb(64,65,99),24f)){
    g.FillPath(wash,clip);
    g.SetClip(clip,System.Drawing.Drawing2D.CombineMode.Intersect);
    using(var light=new SolidBrush(Color.FromArgb(17,Color.White)))
     g.FillPolygon(light,new[]{new Point(0,0),new Point(width*3/4,0),new Point(width/3,area.Height),new Point(0,area.Height)});
   }
   g.Restore(state);
   PreviewLayer(g,size,pad,9,settings.Opacity/100f,layer=>Hud.PaintReadings(layer,size,style,app.points.LastOrDefault(),app.running,settings.Compact));
   DrawCaption(g,demo?"Battery strip (sample)":"Battery strip",new Rectangle(pad,labelY,width-pad*2,Px(22)),Color.White,ContentAlignment.MiddleLeft);
   PreviewLayer(g,stripSize,stripY,7,.97f,layer=>Strip.PaintLevels(layer,stripSize,style,labels,levels,widths,app.threshold));
  }
  static double Luminance(Color c){
   Func<double,double> linear=n=>n<=.04045?n/12.92:Math.Pow((n+.055)/1.055,2.4);
   return .2126*linear(c.R/255d)+.7152*linear(c.G/255d)+.0722*linear(c.B/255d);
  }
  static double Contrast(Color a,Color b){
   double x=Luminance(a),y=Luminance(b);
   return (Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);
  }
  public void CheckPalette(){
   Page(1);
   int start=appearance.SelectedIndex,chosen=accent;
   using(var sheet=new Bitmap(Px(4*344),Px(4*192)))
   using(var g=Graphics.FromImage(sheet))
   using(var log=new StreamWriter("test-data/contrast.txt")){
    for(int i=0;i<4;i++){
     appearance.SelectedIndex=i;
     for(int j=0;j<4;j++){
      tones[j].PerformClick();
      var style=new OverlayStyle(Value());
      var b=(ToneButton)tones[j];
      if(!b.Chosen||style.Accent!=b.Sample||b.Text!=toneNames[i][j])throw new Exception("Swatch mismatch");
      double ratio=new[]{Contrast(style.Accent,style.Base),Contrast(style.Accent,style.Panel),
       Contrast(style.Accent,Tint(style.Panel,style.Accent,24)),Contrast(b.ForeColor,b.Sample)}.Min();
      log.WriteLine("{0} {1} {2:F2}",appearance.Text,b.Text,ratio);
      if(ratio<4.5)throw new Exception("Accent contrast "+b.Text);
      int x=j*Px(344),y=i*Px(192);
      using(var tile=new Bitmap(Px(344),Px(192)))
      using(var canvas=Graphics.FromImage(tile)){
       canvas.Clear(style.Base);
       DrawCaption(canvas,b.Text,new Rectangle(Px(12),0,Px(320),Px(32)),style.Accent,ContentAlignment.MiddleLeft);
       var size=new Size(Px(320),Px(100));
       using(var hudImage=new Bitmap(size.Width,size.Height))
       using(var stripImage=new Bitmap(size.Width,Px(26))){
        using(var layer=Graphics.FromImage(hudImage))Hud.PaintReadings(layer,size,style,app.points.LastOrDefault(),true,false);
        using(var layer=Graphics.FromImage(stripImage))Strip.PaintLevels(layer,stripImage.Size,style,new[]{"Mouse","Keyboard","Headset"},new[]{68,12,42},new[]{Px(98),Px(118),Px(104)},15);
        canvas.DrawImageUnscaled(hudImage,Px(12),Px(36));
        canvas.DrawImageUnscaled(stripImage,Px(12),Px(148));
       }
       g.DrawImageUnscaled(tile,x,y);
      }
     }
    }
    sheet.Save("test-data/palettes.png");
   }
   appearance.SelectedIndex=start;SelectTone(chosen);
  }
  public void CheckNavigation(){
   Exception failure=null;
   Shown+=delegate{
    try{
     foreach(int page in new[]{0,1,2,3,4,5,6,4,1,0}){
      navigation[page].PerformClick();
      Update();
      foreach(var check in Controls.OfType<UiCheck>().Where(c=>c.Visible))check.CheckRepaint();
      if(sections.Any(p=>p.Key.Visible!=(p.Value==page)))throw new Exception("Wrong settings page "+page);
      using(var shot=new Bitmap(Width,Height)){
       DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));
       shot.Save("test-data/aero-page-"+page+".png");
      }
     }
    }catch(Exception error){failure=error;}
    finally{DialogResult=DialogResult.Cancel;}
   };
   ShowDialog(app);
   if(failure!=null)throw failure;
  }
  public void CheckStyles(){
   for(int page=0;page<pages.Length;page++){Page(page);
    foreach(var check in Controls.OfType<UiCheck>().Where(c=>c.Visible))check.CheckRepaint();
    foreach(var b in Controls.OfType<Button>().Where(b=>b.Visible&&(b.Text=="Reset style"||b.Text=="Copy version")))
     foreach(int x in new[]{b.Left+Px(8),b.Left+b.Width/2,b.Right-Px(8)})
      if(GetChildAtPoint(new Point(x,b.Top+b.Height/2),GetChildAtPointSkip.Invisible)!=b)throw new Exception("Blocked "+b.Text);
    if(app.prefs.Black&&(page==1||page==6))using(var shot=new Bitmap(Width,Height)){DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));shot.Save("test-data/oled-settings-"+page+".png");}
    if(sections.Any(pair=>pair.Key.Visible!=(pair.Value==page)))throw new Exception("Settings navigation");using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));if(!app.prefs.Black)bmp.Save("test-data/settings-"+page+".png");}}
   if(app.prefs.Black)return;
   if(app.prefs.Light){
    Page(1);
    using(var shot=new Bitmap(Width,Height)){
     DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));
     shot.Save("test-data/rosewood.png");
    }
    return;
   }
   Page(1);
   var before=app.launcher.PlaceIndex;
   bool enabled=app.DockEnabled;
   dockOn.Checked=!enabled;dockPosition.SelectedIndex=before==0?1:0;
   Page(4);Page(1);
   if(app.DockEnabled!=enabled||app.launcher.PlaceIndex!=before)throw new Exception("Unsaved dock settings");
   dockOn.Checked=enabled;dockPosition.SelectedIndex=before;
   for(int i=0;i<4;i++){
    appearance.SelectedIndex=i;var p=Value();
    foreach(bool small in new[]{false,true}){
     compact.Checked=small;
     using(var bmp=new Bitmap(preview.Width,preview.Height)){
      preview.DrawToBitmap(bmp,preview.ClientRectangle);
      if(bmp.GetPixel(Px(6),Px(25))==bmp.GetPixel(Px(35),Px(25)))throw new Exception("Missing preview canvas");
      bmp.Save("test-data/overlay-preview-"+i+(small?"-compact":"")+".png");
     }
    }
    if(p.Black!=(i==1)||p.Aero!=(i==2)||p.Light!=(i==3)||p.Accent!=app.prefs.Accent)throw new Exception("Appearance selection");
   }
  }
  public Preferences Value(){return new Preferences{CloseAction=closingChoice.SelectedIndex,Light=LightStyle,Aero=GlassStyle,Accent=accent,Black=BlackStyle,Compact=compact.Checked,Seconds=(int)speed.Value,Opacity=(int)alpha.Value,AutoBattery=battery.Checked,AutoOverlay=automatic.Checked};}
 }
 void TestSettings(){
  NumberField.Check();Backup.Test();
  var saved=prefs;
  using(var dialog=new OptionsWindow(this)){
   dialog.Show(this);
   using(var img=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(img,new Rectangle(0,0,img.Width,img.Height));img.Save("test-data/settings.png");}dialog.CheckPalette();dialog.CheckStyles();
  }
  foreach(var theme in new[]{new Preferences(),new Preferences{Black=true},new Preferences{Aero=true},new Preferences{Light=true}}){
   SetPreferences(theme);
   using(var probe=new HoverProbe()){
    foreach(string role in new[]{"menu","tab","position","toggle","button"}){
     probe.Check(role,false);probe.Check(role,true);
    }
   }
  }
  var custom=new Preferences{CloseAction=1,Black=true,Compact=true,Opacity=70,Seconds=1,Accent=1,AutoOverlay=true};
  WritePrefs(custom);SetPreferences(ReadPrefs());
  if(prefs.CloseAction!=1||!prefs.AutoOverlay||bg!=Color.Black||timer.Interval!=1000||hud.Height!=Px(53)||mint!=oledAccents[1])throw new Exception("Preferences");
  CheckHeader();
  using(var img=new Bitmap(Width,Height)){DrawToBitmap(img,new Rectangle(0,0,Width,Height));img.Save("test-data/oled.png");}
  using(var dialog=new OptionsWindow(this)){dialog.Show(this);dialog.CheckStyles();}
  SetPreferences(new Preferences{Light=true,Accent=3});
  using(var dialog=new OptionsWindow(this)){dialog.Show(this);dialog.CheckStyles();}
  WritePrefs(saved);SetPreferences(ReadPrefs());CheckHeader();
  if(timer.Interval!=2000||hud.Height!=Px(100)||mint!=accents[0])throw new Exception("Preference restore");
 }
}
