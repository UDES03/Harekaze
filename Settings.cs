using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Serialization;

public class Preferences {
 public string Language="en-AU";
 public int StandardFields=127,CompactFields=7;
 public int DockFn=9,OverlayFn=10,CornerFn=11,WallFn=11,DragModifier=0;
 public int DockMod,OverlayMod,CornerMod;
 public int CloseAction,Accent,Seconds=2,Opacity=94;
 public bool Light,Aero,Black,Compact,AutoBattery,AutoOverlay,PixelShift,StartMinimised;
 public void Validate(){
  if(Language!="zh-CN"&&Language!="ja-JP")Language="en-AU";
  if(StandardFields<1||StandardFields>1023)StandardFields=127;
  if(CompactFields<1||CompactFields>1023)CompactFields=7;
  if(WallFn<1||WallFn>11)WallFn=11;
  if(DragModifier<0||DragModifier>2)DragModifier=0;
  if(new[]{DockMod,OverlayMod,CornerMod}.Any(i=>i<0||i>2)||new[]{DockFn,OverlayFn,CornerFn}.Any(i=>i<1||i>11)||
     new[]{DockMod*16+DockFn,OverlayMod*16+OverlayFn,CornerMod*16+CornerFn}.Distinct().Count()!=3){
   DockMod=OverlayMod=CornerMod=0;DockFn=9;OverlayFn=10;CornerFn=11;
  }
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
 const string DisplayVersion="1.2 Beta 7";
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
   if(old.StartMinimised||old.Accent!=2||!old.Aero||!old.AutoBattery||old.Seconds!=2||old.Opacity!=94)throw new Exception("Legacy preferences");
   if(old.StandardFields!=127||old.CompactFields!=7||old.DockFn!=9)throw new Exception("Overlay migration");
   old.Language="ja-JP";WritePrefs(old);if(ReadPrefs().Language!="ja-JP")throw new Exception("Japanese preference");
   old.Language="zh-CN";old.PixelShift=true;old.StandardFields=520;old.CompactFields=8;old.DockMod=1;old.DockFn=3;
   old.StartMinimised=true;old.CloseAction=1;WritePrefs(old);WritePrefs(new Preferences());
   File.WriteAllText(ConfigPath,"<damaged");
   var restored=ReadPrefs();
   if(!restored.StartMinimised||restored.Language!="zh-CN"||!restored.PixelShift||restored.StandardFields!=520||restored.CompactFields!=8||restored.DockMod!=1||restored.DockFn!=3||restored.CloseAction!=1||restored.Accent!=2)throw new Exception("Preference backup");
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
  readonly bool Preview;
  public OverlayStyle(Preferences p,bool preview=false){
   Preview=preview;Glass=p.Aero;Light=p.Light;
   Ink=Light?Color.FromArgb(24,41,64):Color.White;
   Warning=Light?Color.FromArgb(190,36,105):Color.FromArgb(255,184,103);
   Base=Light?dayBase:Glass?glassBases[p.Accent]:p.Black?Color.Black:Color.FromArgb(15,19,25);
   Panel=Light?Color.FromArgb(255,254,253):Glass?glassPanels[p.Accent]:p.Black?Color.FromArgb(22,24,29):Color.FromArgb(29,35,44);
   Accent=Tones(Light?3:Glass?2:p.Black?1:0)[p.Accent];
  }
  public void Background(Graphics g,Size size,int radius){
   g.Clear(Base);
   if(Light)DayCard(g,new Rectangle(0,0,size.Width,size.Height),false,size.Height>=Px(50),Px(radius),true);
   else if(Glass)PaintPane(g,Preview?new Rectangle(Point.Empty,size):new Rectangle(1,1,size.Width-3,size.Height-3),Panel,true,Px(radius),Base,Accent,Preview);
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
  if(c==old[3])return textInk;if(c==old[4])return daylight?Color.FromArgb(50,72,94):Color.FromArgb(183,195,210);if(c==old[5])return amber;if(c==old[0])return bg;if(c==old[1])return panel;if(c==old[2])return mint;return c;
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
  p.Validate();prefs=p;UiStrings.Active=p.Language;FitOverlayCaption();UpdateCaptionKeys();
  foreach(var table in new[]{grid,checks,deviceList})if(table!=null&&!table.IsDisposed)
   foreach(DataGridViewColumn column in table.Columns)column.HeaderText=UiStrings.Get(column.Name);
  Color[] old={bg,panel,mint,textInk,muted,amber};Palette(p);muted=ReplaceTone(muted,old);
  if(wall!=null)wall.SyncColors();
  if(!glass)FreeGlass();
  RepaintTheme(this,old);RepaintTheme(hud,old);if(!daylight)ClearSakura();Invalidate();
  foreach(var f in OwnedForms)if(!(f is OptionsWindow))RepaintTheme(f,old);
  trayMenu.BackColor=positions.BackColor=panel;
  timer.Interval=p.Seconds*1000;hud.Opacity=p.Opacity/100d;hud.Compact=p.Compact;
  hud.Fields=p.Compact?p.CompactFields:p.StandardFields;hud.ClientSize=Hud.Measure(hud.Fields,p.Compact);
  SyncPixelTimer();if(hud.Visible)PositionHud(false);
  map.Invalidate();
  if(deviceList!=null&&!deviceList.IsDisposed)foreach(DataGridViewRow row in deviceList.Rows){
   var star=row.Cells[5];star.Style.SelectionForeColor=textInk;star.Style.ForeColor=pins.Contains((string)row.Tag)?mint:muted;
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
   }catch(Exception e){MessageBox.Show(this,e.Message,UiStrings.Get("Could not save preferences"));return;}
   bool changed=prefs.DockFn!=value.DockFn||prefs.DockMod!=value.DockMod||prefs.OverlayFn!=value.OverlayFn||
    prefs.OverlayMod!=value.OverlayMod||prefs.CornerFn!=value.CornerFn||prefs.CornerMod!=value.CornerMod;
   bool languageChanged=prefs.Language!=value.Language;
   SetPreferences(value);dialog.ApplyModules();
   if(languageChanged){
    UpdateOverview();
    if(health.Visible)RenderHealth();
    if(deviceList!=null&&!deviceList.IsDisposed)UpdateLog();
    if(grid.Visible&&history.Count>0)Render();
   }
   if(changed)Rebind();else UpdateShortcutHints();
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
 static readonly string[] SensorNames={"GPU load","GPU temperature","GPU power","CPU load","RAM used","VRAM used","GPU clock","GPU fan","GPU power limit","VRAM clock"};
 sealed class SectionButton:InteractiveButton {
  public int Section;
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(bg);g.SmoothingMode=SmoothingMode.AntiAlias;
   bool active=BackColor==mint;
   var r=new Rectangle(1,1,Width-3,Height-3);
   var ink=active||hover?mint:textInk;
   if(glass){
    if(active){GlassFace(g,r,mint,true,true);ink=bg;}
    else Pane(g,r,panel);
   }else if(daylight&&active)DayCard(g,r,false,false,Px(7));
   else if(active)using(var brush=new SolidBrush(Tint(panel,mint,14)))Card(g,brush,r,Px(6));
   if(active&&!glass)using(var mark=new SolidBrush(mint))Card(g,mark,new Rectangle(Px(4),Height/4,Px(3),Height/2),Px(1));
   HighlightFace(g,Px(6),active);
   var icon=new Rectangle(Px(15),(Height-Px(18))/2,Px(18),Px(18));
   if(Section==2)NavGlyph(g,"Overview",icon,ink);
   else{
    var state=g.Save();g.TranslateTransform(icon.Left,icon.Top);g.ScaleTransform(icon.Width/20f,icon.Height/20f);
    using(var p=new Pen(ink,1.55f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
     switch(Section){
      case 0:
       for(int j=0;j<3;j++){
        int y=4+6*j,x=j==1?13:7;
        g.DrawLine(p,2,y,x-2,y);g.DrawLine(p,x+2,y,18,y);g.DrawEllipse(p,x-2,y-2,4,4);
       }break;
      case 1:
       g.DrawEllipse(p,2,2,16,16);
       using(var fill=new SolidBrush(ink))g.FillPie(fill,2,2,16,16,90,180);
       break;
      case 3:
       g.DrawRectangle(p,2,3,16,13);g.DrawRectangle(p,9,9,6,4);break;
      case 4:
       using(var path=Curve(new Rectangle(1,5,18,10),3))g.DrawPath(p,path);
       for(int j=0;j<3;j++)g.DrawLine(p,5+j*5,9,5+j*5,11);
       break;
      case 5:
       g.DrawArc(p,3,3,15,15,215,290);
       g.DrawLines(p,new[]{new Point(2,3),new Point(2,8),new Point(7,8)});
       g.DrawLines(p,new[]{new Point(10,6),new Point(10,11),new Point(13,13)});break;
      default:
       g.DrawEllipse(p,2,2,16,16);g.DrawLine(p,10,9,10,14);g.DrawLine(p,10,6,10,6.4f);break;
     }
    }
    g.Restore(state);
   }
   DrawCaption(g,Text,new Rectangle(Px(44),0,Width-Px(50),Height),ink,ContentAlignment.MiddleLeft);
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(r,-3,-3),ink,bg);
  }
 }
 class OptionsWindow:DialogFrame {
  Harekaze app;
  int accent;
  Button[] tones=new Button[4];
  readonly Picker language=new Picker();
  readonly Picker appearance=new Picker();
  bool BlackStyle{get{return appearance.SelectedIndex==1;}}
  bool GlassStyle{get{return appearance.SelectedIndex==2;}}
  bool LightStyle{get{return appearance.SelectedIndex==3;}}
  public bool initialLogin;public CheckBox login=new UiCheck();
  readonly Picker closingChoice=new Picker{AccessibleName="When closing"};
  CheckBox automatic=new UiCheck(),pixelShift=new UiCheck();
  CheckBox compact=new UiCheck(),battery=new UiCheck();
  public CheckBox minimise=new UiCheck(),track=new UiCheck();
  readonly UiCheck startMinimised=new UiCheck();
  NumericUpDown speed=new NumericUpDown(),alpha=new NumericUpDown();
  Surface preview=new Surface();
  void TextAt(string text,int x,int y,int w,bool title=false){
   Place(this,new UiLabel{Text=UiStrings.Get(text),ForeColor=title?textInk:app.muted,Font=title?new Font("Segoe UI Semibold",13):Font},x,y,w,34);
  }
  void Toggle(CheckBox c,string name,int x,int y,bool initial){
   c.Text=UiStrings.Get(name);c.Checked=initial;c.AutoSize=false;c.Cursor=Cursors.Hand;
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
    swatch.ForeColor=i==j?(LightStyle?Color.White:Color.FromArgb(15,19,25)):textInk;
    swatch.AccessibleName=swatch.Text+(i==j?", selected":"");swatch.Invalidate();
   }
   preview.Invalidate();
  }
  readonly string[] pages={"General","Appearance","Monitoring","Overlay","Dock","Backup","About"};
  readonly Button[] navigation=new Button[7];
  readonly System.Collections.Generic.Dictionary<Control,int> sections=new System.Collections.Generic.Dictionary<Control,int>();
  readonly Picker netMode=new Picker(),dockMode=new Picker(),dockPosition=new Picker(),companion=new Picker(),petSize=new Picker();
  readonly CheckBox scheduled=new UiCheck(),dockOn=new UiCheck(),reactions=new UiCheck();
  readonly UiCheck[] metrics=new UiCheck[10];
  int standardFields,compactFields;
  bool changingFields;
  void UpdateFields(){
   changingFields=true;
   int mask=compact.Checked?compactFields:standardFields;
   for(int i=0;i<metrics.Length;i++)metrics[i].Checked=(mask&(1<<i))!=0;
   changingFields=false;preview.Invalidate();
  }
  void PickFields(){
   if(changingFields)return;
   int mask=0;
   for(int i=0;i<metrics.Length;i++)if(metrics[i].Checked)mask|=1<<i;
   if(mask==0){UpdateFields();return;}
   if(compact.Checked)compactFields=mask;else standardFields=mask;
   preview.Invalidate();
  }
  readonly Picker[] mods={new Picker(),new Picker(),new Picker()};
  readonly Picker[] functions={new Picker(),new Picker(),new Picker(),new Picker()};
  readonly Picker dragKey=new Picker();
  bool DuplicateBindings(){
   return Enumerable.Range(0,3).Select(i=>mods[i].SelectedIndex*16+functions[i].SelectedIndex).Distinct().Count()!=3;
  }
  void SetBindings(Preferences p){
   int[] m={p.DockMod,p.OverlayMod,p.CornerMod},f={p.DockFn,p.OverlayFn,p.CornerFn,p.WallFn};
   for(int i=0;i<3;i++)mods[i].SelectedIndex=m[i];
   for(int i=0;i<4;i++)functions[i].SelectedIndex=f[i]-1;
   dragKey.SelectedIndex=p.DragModifier;
  }
  int building=-1;
  void Page(int page){
   SuspendLayout();
   foreach(var pair in sections)pair.Key.Visible=pair.Value==page;
   for(int i=0;i<pages.Length;i++)app.StyleButton(navigation[i],UiStrings.Get(pages[i]),i==page?mint:panel);
   ResumeLayout();Invalidate(true);
  }
  void Field(Picker field,string label,int y,string[] options,int index){
   TextAt(label,246,y,220);field.AccessibleName=label;field.Items.AddRange(options);
   field.SelectedIndex=index;Place(this,field,476,y,275,34);
  }
  public void ApplyModules(){
   if(app.daily.Checked!=scheduled.Checked)app.daily.Checked=scheduled.Checked;
   if(app.healthMode!=netMode.SelectedIndex)app.policy.SelectedIndex=netMode.SelectedIndex;
   app.launcher.ApplyOptions(dockOn.Checked,dockMode.SelectedIndex,dockPosition.SelectedIndex,companion.SelectedIndex,petSize.SelectedIndex,reactions.Checked);
  }
  public OptionsWindow(Harekaze a){
   app=a;var p=a.prefs;
   Text="Harekaze   /   "+UiStrings.Get("Settings");BackColor=bg;ForeColor=textInk;Font=a.Font;
   StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
   ClientSize=new Size(Px(806),Px(542));
   Place(this,new UiLabel{Text=UiStrings.Get("Settings"),Font=new Font("Segoe UI Semibold",20)},22,26,182,50);
   for(int j=0;j<pages.Length;j++){
    int index=j;var b=navigation[j]=new SectionButton{Section=j};Place(this,b,20,95+54*j,176,43);
    b.Click+=delegate{Page(index);};
   }
   ControlAdded+=delegate(object sender,ControlEventArgs e){if(building>=0)sections[e.Control]=building;};
   building=0;
   TextAt("Startup and window",246,45,500,true);
   Toggle(login,"Start in tray at Windows sign-in",246,102,initialLogin=!a.testing&&LoginEnabled());
   Toggle(startMinimised,"Start minimised",246,152,p.StartMinimised);
   Toggle(minimise,"Minimise to the system tray",246,202,a.toTray.Checked);
   Field(closingChoice,"When closing",260,new[]{"Ask every time","Minimise to tray","Exit Harekaze"},p.CloseAction);
   Field(language,"Language",315,new[]{"English","简体中文","日本語"},p.Language=="zh-CN"?1:p.Language=="ja-JP"?2:0);
   building=1;
   TextAt("Appearance",246,40,340,true);
   for(int j=0;j<4;j++){
    int i=j;var b=tones[j]=new ToneButton();
    app.StyleButton(b,toneNames[0][j],panel);
    Place(this,b,246+j*129,177,118,40);b.Click+=delegate{SelectTone(i);};
   }
   Field(appearance,"Style",105,new[]{"Harekaze Modern","OLED Black","Aero Glass","Sakura Light"},p.Light?3:p.Aero?2:p.Black?1:0);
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
   TextAt("Overlay",246,45,500,true);
   Toggle(track,"Track listed games automatically",246,86,a.book.Enabled);track.Enabled=!a.bookLocked;
   Toggle(automatic,"Show overlay for tracked games",246,122,p.AutoOverlay);
   Toggle(compact,"Compact layout",246,158,p.Compact);
   TextAt("Opacity (%)",552,158,112);Number(alpha,671,158,40,100,p.Opacity);
   compact.Width=Px(280);
   standardFields=p.StandardFields;compactFields=p.CompactFields;
   Toggle(pixelShift,"OLED pixel shift (overlay and battery strip)",246,194,p.PixelShift);pixelShift.Width=Px(505);
   TextAt("Sensors",246,232,300,true);
   for(int j=0;j<metrics.Length;j++){
    var check=metrics[j]=new UiCheck{Text=UiStrings.Get(SensorNames[j])};
    Place(this,check,246+258*(j%2),270+35*(j/2),246,32);
    check.CheckedChanged+=delegate{PickFields();};
   }
   compact.CheckedChanged+=delegate{UpdateFields();};UpdateFields();
   building=4;
   TextAt("Floating dock",246,45,500,true);
   const int dockTop=102,dockStep=55;
   Toggle(dockOn,"Enable dock",246,dockTop+1,a.DockEnabled);
   Field(dockMode,"Behaviour",dockTop+dockStep,new[]{"Edge hover","Always floating","Companion mode"},a.launcher.ModeIndex);
   var placements=new[]{"Top centre","Bottom centre","Left edge","Right edge","Custom position"};
   Field(dockPosition,"Position",dockTop+2*dockStep,placements.Take(a.launcher.PlaceIndex==4?5:4).ToArray(),a.launcher.PlaceIndex);
   Field(companion,"Companion",dockTop+3*dockStep,new[]{"Automatic","Harekaze","Chibi","Chibi - Full Body"},a.launcher.AppearanceIndex);
   Field(petSize,"Companion size",dockTop+4*dockStep,new[]{"Small","Medium","Large"},a.launcher.SizeIndex);
   Toggle(reactions,"Animate chibi expressions",246,dockTop+5*dockStep+1,a.launcher.Animated);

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
   TextAt("Shortcuts",246,150,260,true);
   var defaults=new SoftButton();app.StyleButton(defaults,UiStrings.Get("Reset shortcuts"),panel);
   Place(this,defaults,592,148,159,36);defaults.Click+=delegate{SetBindings(new Preferences());};
   string[] actions={"Show or hide dock","Toggle overlay","Next overlay corner","Sensor Wall / fullscreen"};
   for(int i=0;i<4;i++){
    int y=201+i*49;
    TextAt(actions[i],246,y,225);
    if(i<3){
     mods[i].AccessibleName=actions[i]+" modifiers";mods[i].Items.AddRange(ModifierLabels);
     Place(this,mods[i],476,y,164,34);
    }
    functions[i].AccessibleName=actions[i]+" key";
    functions[i].Items.AddRange(Enumerable.Range(1,11).Select(n=>"F"+n));
    Place(this,functions[i],650,y,101,34);
   }
   Field(dragKey,"Move companion",397,new[]{"Shift + drag","Ctrl + drag","Alt + drag"},0);
   SetBindings(p);
   FormClosing+=delegate(object sender,FormClosingEventArgs e){
    if(DialogResult==DialogResult.OK&&DuplicateBindings()){
     e.Cancel=true;Page(6);MessageBox.Show(this,UiStrings.Get("Choose a different shortcut for each action."),"Harekaze");
    }
   };
   building=-1;
   var cancel=new SoftButton{DialogResult=DialogResult.Cancel};app.StyleButton(cancel,UiStrings.Get("Cancel"),panel);Place(this,cancel,484,478,118,42);
   var save=new SoftButton{DialogResult=DialogResult.OK};app.StyleButton(save,UiStrings.Get("Save settings"),mint);Place(this,save,614,478,170,42);
   AcceptButton=save;CancelButton=cancel;SelectTone(p.Accent);Page(0);
   if(a.testing){StartPosition=FormStartPosition.Manual;Location=new Point(-26000,-26000);ShowInTaskbar=false;}
  }
  void PreviewLayer(Graphics target,OverlayStyle style,Size size,int y,int radius,float opacity,Action<Graphics> paint){
   using(var image=new Bitmap(size.Width,size.Height,System.Drawing.Imaging.PixelFormat.Format24bppRgb))
   using(var attr=new System.Drawing.Imaging.ImageAttributes()){
    using(var layer=Graphics.FromImage(image))paint(layer);
    int width=Math.Min(preview.Width-2*Px(12),size.Width);
    float ratio=width/(float)size.Width;
    var dest=new Rectangle(Px(12),y,width,Math.Max(1,(int)Math.Round(size.Height*ratio)));
    attr.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix{Matrix33=opacity});
    attr.SetWrapMode(WrapMode.TileFlipXY);
    using(var shape=Curve(dest,Math.Max(1,(int)Math.Round(Px(radius)*ratio))))
    using(var texture=new TextureBrush(image,new Rectangle(Point.Empty,size),attr)){
     texture.TranslateTransform(dest.X,dest.Y);
     texture.ScaleTransform(ratio,dest.Height/(float)size.Height);
     target.FillPath(texture,shape);
    }
    // Draw one glass rim after scaling, inset half a pixel on every side.
    if(style.Glass){
     var saved=target.Save();
     target.TranslateTransform(.5f,.5f);
     var bounds=new Rectangle(dest.Left,dest.Top,dest.Width-1,dest.Height-1);
     using(var edge=Curve(bounds,Math.Max(1,(int)Math.Round(Px(radius)*ratio))))
     using(var glow=Vertical(bounds,new[]{0f,.6f,1f},Color.FromArgb((int)(160*opacity),Color.White),Color.FromArgb((int)(65*opacity),style.Accent),Color.FromArgb((int)(126*opacity),style.Accent)))
     using(var rim=new Pen(glow,1))target.DrawPath(rim,edge);
     target.Restore(saved);
    }
   }
  }
  void DrawPreview(object sender,PaintEventArgs e){
   var settings=Value();var style=new OverlayStyle(settings,true);
   int mask=settings.Compact?settings.CompactFields:settings.StandardFields;var size=Hud.Measure(mask,settings.Compact);
   bool demo=app.pins.Count==0;
   var labels=demo?new[]{UiStrings.Get("Mouse"),UiStrings.Get("Keyboard"),UiStrings.Get("Headset")}:app.pins.Select(app.PinName).ToArray();
   var levels=demo?new[]{68,100,42}:app.pins.Select(k=>app.devices.ContainsKey(k)?app.devices[k].Level:-1).ToArray();
   var widths=Strip.MeasureLabels(labels);
   int pad=Px(12),available=preview.Width-2*pad;
   if(available<=0)return;
   int naturalStrip=widths.Sum(),content=Math.Min(available,Math.Max(size.Width,naturalStrip));
   // Pad shorter previews without changing the live windows or stretching text.
   size.Width=Math.Max(size.Width,content);
   int extra=Math.Max(0,content-naturalStrip);
   for(int i=0;i<widths.Length;i++)widths[i]+=(i+1)*extra/widths.Length-i*extra/widths.Length;
   var stripSize=new Size(widths.Sum(),Px(26));
   int labelY=pad+(int)Math.Round(size.Height*(double)content/size.Width)+Px(5),stripY=labelY+Px(23);
   int width=content+2*pad;
   var area=new Rectangle(0,0,width,stripY+(int)Math.Round(stripSize.Height*(double)content/stripSize.Width)+pad);
   var g=e.Graphics;
   var state=g.Save();
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   g.PixelOffsetMode=PixelOffsetMode.Half;
   using(var clip=Curve(area,Px(12)))
   using(var wash=new System.Drawing.Drawing2D.LinearGradientBrush(area,Color.FromArgb(85,112,139),Color.FromArgb(64,65,99),24f)){
    wash.InterpolationColors=new ColorBlend{Positions=new[]{0f,.51f,.515f,1f},
     Colors=new[]{Color.FromArgb(96,121,147),Color.FromArgb(87,99,129),Color.FromArgb(75,87,119),Color.FromArgb(64,65,99)}};
    g.FillPath(wash,clip);
   }
   PreviewLayer(g,style,size,pad,9,settings.Opacity/100f,layer=>Hud.PaintReadings(layer,size,style,app.points.LastOrDefault(),app.running,settings.Compact,mask));
   DrawCaption(g,UiStrings.Get(demo?"Battery strip (sample)":"Battery strip"),new Rectangle(pad,labelY,width-pad*2,Px(22)),Color.White,ContentAlignment.MiddleLeft);
   PreviewLayer(g,style,stripSize,stripY,7,.97f,layer=>Strip.PaintLevels(layer,stripSize,style,labels,levels,widths,app.threshold));
   g.Restore(state);
  }
  static double Luminance(Color c){
   Func<double,double> linear=n=>n<=.04045?n/12.92:Math.Pow((n+.055)/1.055,2.4);
   return .2126*linear(c.R/255d)+.7152*linear(c.G/255d)+.0722*linear(c.B/255d);
  }
  static double Contrast(Color a,Color b){
   double x=Luminance(a),y=Luminance(b);
   return (Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);
  }
  public void CheckChoices(){
   Page(0);
   bool initial=startMinimised.Checked;startMinimised.Checked=!initial;
   if(Value().StartMinimised==initial)throw new Exception("Start minimised setting");
   startMinimised.Checked=initial;
   Page(3);
   var before=Value();
   compact.Checked=false;metrics[9].Checked=true;
   compact.Checked=true;metrics[3].Checked=true;
   if(Value().StandardFields!=(before.StandardFields|512)||Value().CompactFields!=(before.CompactFields|8))throw new Exception("Independent layouts");
   for(int i=0;i<metrics.Length;i++)metrics[i].Checked=false;
   if(Value().CompactFields==0||!metrics.Any(c=>c.Checked))throw new Exception("Empty overlay");
   standardFields=before.StandardFields;compactFields=before.CompactFields;compact.Checked=before.Compact;UpdateFields();
   Page(6);mods[1].SelectedIndex=mods[0].SelectedIndex;functions[1].SelectedIndex=functions[0].SelectedIndex;
   if(!DuplicateBindings())throw new Exception("Duplicate shortcut");
   SetBindings(before);if(DuplicateBindings())throw new Exception("Reset shortcuts");
   foreach(string key in pages.Concat(SensorNames))if(UiStrings.Resolve(key,"zh-CN")==key)throw new Exception("Missing translation "+key);
   if(UiStrings.Resolve("Harekaze","zh-CN")!="Harekaze")throw new Exception("Translation fallback");
  }
  public void CheckPalette(){
   Page(1);
   int start=appearance.SelectedIndex,chosen=accent;
   using(var sheet=new Bitmap(Px(4*520),Px(4*144)))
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
      int x=j*Px(520),y=i*Px(144);
      using(var tile=new Bitmap(Px(520),Px(144)))
      using(var canvas=Graphics.FromImage(tile)){
       canvas.Clear(style.Base);
       DrawCaption(canvas,b.Text,new Rectangle(Px(12),0,Px(320),Px(32)),style.Accent,ContentAlignment.MiddleLeft);
       var size=Hud.Measure(127,false);
       using(var hudImage=new Bitmap(size.Width,size.Height))
       using(var stripImage=new Bitmap(Px(320),Px(26))){
        using(var layer=Graphics.FromImage(hudImage))Hud.PaintReadings(layer,size,style,app.points.LastOrDefault(),true,false);
        using(var layer=Graphics.FromImage(stripImage))Strip.PaintLevels(layer,stripImage.Size,style,new[]{"Mouse","Keyboard","Headset"},new[]{68,12,42},new[]{Px(98),Px(118),Px(104)},15);
        canvas.DrawImageUnscaled(hudImage,Px(12),Px(36));
        canvas.DrawImageUnscaled(stripImage,Px(12),Px(104));
       }
       g.DrawImageUnscaled(tile,x,y);
      }
     }
    }
    sheet.Save("test-data/palettes.png");
   }
   var savedPins=app.pins.ToArray();int savedMask=standardFields;
   bool wasCompact=compact.Checked;
   try{
    app.pins.Clear();app.pins.AddRange(new[]{"VID_0B05&PID_1ACE/31D20000","VID_0B05&PID_1AFA",Beast});
    compact.Checked=false;standardFields=61;appearance.SelectedIndex=3;
    using(var shot=new Bitmap(preview.Width,preview.Height)){
     preview.DrawToBitmap(shot,preview.ClientRectangle);
     shot.Save("test-data/pinned-preview.png");
     int x=Strip.MeasureLabels(app.pins.Select(app.PinName).ToArray()).Sum()+Px(12)-Px(3);
     if(shot.GetPixel(x,Px(40)).GetBrightness()<.7f||shot.GetPixel(x,Px(109)).GetBrightness()<.7f)throw new Exception("Preview right edge");
    }
    appearance.SelectedIndex=2;SelectTone(0);
    using(var shot=new Bitmap(preview.Width,preview.Height)){
     preview.DrawToBitmap(shot,preview.ClientRectangle);
     shot.Save("test-data/pinned-aero.png");
     int left=Px(12),right=left+Math.Max(Hud.Measure(61,false).Width,Strip.MeasureLabels(app.pins.Select(app.PinName).ToArray()).Sum())-1;
     foreach(int y in new[]{Px(40),Px(109)}){
      int l=shot.GetPixel(left,y).B,r=shot.GetPixel(right,y).B;
      if(Math.Abs(l-r)>28||l-shot.GetPixel(left+2,y).B<20||r-shot.GetPixel(right-2,y).B<20)
       throw new Exception("Uneven Aero preview rim "+l+"/"+r);
     }
    }
   }finally{
    app.pins.Clear();app.pins.AddRange(savedPins);compact.Checked=wasCompact;standardFields=savedMask;
    appearance.SelectedIndex=start;SelectTone(chosen);
   }
  }
  public void LocalizedShots(string locale){
   if(Value().Language!=locale)throw new Exception("Language picker");
   for(int i=0;i<pages.Length;i++){
    navigation[i].PerformClick();
    using(var shot=new Bitmap(Width,Height)){
     DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));shot.Save("test-data/"+locale+"-settings-"+i+".png");
    }
   }
   language.SelectedIndex=0;
   if(Value().Language!="en-AU")throw new Exception("English picker");
  }
  public void CheckNavigation(){
   Exception failure=null;
   Shown+=delegate{
    try{
     if((WindowStyle(app.Handle,-16)&CaptionStyle)!=0)throw new Exception("Dashboard caption during modal settings");
     var rows=new Control[]{dockOn,dockMode,dockPosition,companion,petSize,reactions};
     for(int i=1;i<rows.Length;i++){
      int centre=rows[i].Top+rows[i].Height/2;
      if(Math.Abs(centre-(rows[i-1].Top+rows[i-1].Height/2)-Px(55))>1)throw new Exception("Dock settings spacing");
     }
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
    if(!app.prefs.Light&&!app.prefs.Aero&&!app.prefs.Black)using(var shot=new Bitmap(Width,Height)){DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));shot.Save("test-data/modern-settings-"+page+".png");}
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
  public Preferences Value(){return new Preferences{StartMinimised=startMinimised.Checked,Language=language.SelectedIndex==1?"zh-CN":language.SelectedIndex==2?"ja-JP":"en-AU",DockMod=mods[0].SelectedIndex,OverlayMod=mods[1].SelectedIndex,CornerMod=mods[2].SelectedIndex,DockFn=functions[0].SelectedIndex+1,OverlayFn=functions[1].SelectedIndex+1,CornerFn=functions[2].SelectedIndex+1,WallFn=functions[3].SelectedIndex+1,DragModifier=dragKey.SelectedIndex,StandardFields=standardFields,CompactFields=compactFields,CloseAction=closingChoice.SelectedIndex,Light=LightStyle,Aero=GlassStyle,Accent=accent,Black=BlackStyle,Compact=compact.Checked,Seconds=(int)speed.Value,Opacity=(int)alpha.Value,AutoBattery=battery.Checked,PixelShift=pixelShift.Checked,AutoOverlay=automatic.Checked};}
 }
 void TestLanguages(){
  UiStrings.CheckCatalog();
  foreach(var locale in new[]{"zh-CN","ja-JP"})TestLanguage(locale);
 }
 void TestLanguage(string locale){
  var saved=prefs;
  try{
   Switch(true,true);
   SetPreferences(new Preferences{Language=locale,Aero=true});
   points.Add(Sensors.Read());System.Threading.Thread.Sleep(130);points.Add(Sensors.Read());RefreshDisplay();
   if(UiStrings.Get("Devices")!=(locale=="zh-CN"?"设备":"デバイス")||grid.Columns[0].HeaderText!=UiStrings.Get("Game or folder"))throw new Exception("Chinese navigation");
   using(var dialog=new OptionsWindow(this)){dialog.Show(this);dialog.LocalizedShots(locale);}
   foreach(string page in new[]{"Overview","Storage","Connection","Devices"}){
    if(page=="Storage"){Switch(false,true);Render();}
    if(page=="Connection"){OpenHealth();RenderHealth();}
    if(page=="Devices"){
     devices[Beast]=new Peripheral{Key=Beast,Name="WLmouse Beast X 4K",Level=71,Status="Beast X live"};
     OpenPeripherals();RenderDevices(Beast);
    }
    CheckHeader();
    using(var shot=new Bitmap(Width,Height)){
     DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));shot.Save("test-data/"+locale+"-"+page+".png");
    }
   }
  }finally{devices.Remove(Beast);Switch(true,true);SetPreferences(saved);}
  if(UiStrings.Get("Devices")!="Devices"||grid.Columns[0].HeaderText!="Game or folder")throw new Exception("English restore");
 }
 void TestSettings(){
  NumberField.Check();Backup.Test();
  var saved=prefs;
  using(var dialog=new OptionsWindow(this)){
   dialog.Show(this);
   using(var img=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(img,new Rectangle(0,0,img.Width,img.Height));img.Save("test-data/settings.png"); }dialog.CheckChoices();dialog.CheckPalette();dialog.CheckStyles();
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
  if(prefs.CloseAction!=1||!prefs.AutoOverlay||bg!=Color.Black||timer.Interval!=1000||hud.Height!=Px(32)||mint!=oledAccents[1])throw new Exception("Preferences");
  CheckHeader();
  using(var img=new Bitmap(Width,Height)){DrawToBitmap(img,new Rectangle(0,0,Width,Height));img.Save("test-data/oled.png");}
  using(var dialog=new OptionsWindow(this)){dialog.Show(this);dialog.CheckStyles();}
  SetPreferences(new Preferences{Light=true,Accent=3});
  using(var dialog=new OptionsWindow(this)){dialog.Show(this);dialog.CheckStyles();}
  WritePrefs(saved);SetPreferences(ReadPrefs());CheckHeader();
  if(timer.Interval!=2000||hud.Height!=Px(56)||mint!=accents[0])throw new Exception("Preference restore");
 }
}
