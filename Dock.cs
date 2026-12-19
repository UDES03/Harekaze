using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;

partial class Harekaze {
 const int DockKey=1033;
 LaunchBar launcher;
 bool DockEnabled{get{return launcher!=null&&launcher.EnabledDock;}}
 void SetupLauncher(){
  launcher=new LaunchBar(this);
  var toggle=new ToolStripMenuItem("Enable dock"){CheckOnClick=true,Checked=DockEnabled};
  var show=trayMenu.Items.Add("Show dock",null,delegate{launcher.Toggle();});
  trayMenu.Items.Add(toggle);

  toggle.Click+=delegate{
   launcher.EnableDock(toggle.Checked);
   toggle.Checked=DockEnabled;
   UpdateGameWatch();
   if(DockEnabled)launcher.ResumeMode(true);
  };
  trayMenu.Opening+=delegate{
   toggle.Checked=DockEnabled;show.Enabled=DockEnabled&&!launcher.InGame;
   show.Text=launcher.InGame&&DockEnabled?"Dock paused in game":(launcher.Suspended?"Resume dock":"Hide dock")+(launcher.Bound?"    "+BindingName(prefs.DockMod,prefs.DockFn):"");
  };
  Shown+=delegate{if(!testing)launcher.Bind();};
  HandleDestroyed+=delegate{launcher.Unbind();};
  Disposed+=delegate{launcher.Dispose();};
 }
 sealed partial class LaunchBar:Form {
  static readonly string[] defaults={"@Hardware","@Batteries","@Overlay","@Explorer","@Sound"};
  readonly Harekaze app;
  readonly string path;
  readonly List<string> entries=new List<string>();
  readonly Dictionary<string,Icon> icons=new Dictionary<string,Icon>();
  readonly Timer tick=new Timer{Interval=40};
  readonly ContextMenuStrip menu=new ContextMenuStrip();
  readonly ToolTip tip=new ToolTip();
  readonly Stopwatch clock=Stopwatch.StartNew();
  public bool EnabledDock,InGame;
  public bool Bound{get{return keyHandle!=IntPtr.Zero;}}
  IntPtr keyHandle;
  long hideAt;
  int hover=-1,slot,down=-1;
  bool busy,handled;
  Point start,lastPoint=new Point(int.MinValue,int.MinValue);
  public LaunchBar(Harekaze owner){
   app=owner;path=Path.Combine(home,"dock.txt");
   FormBorderStyle=FormBorderStyle.None;TopMost=true;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
   AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;AllowDrop=true;ThemeMenu(menu);
   try{
    if(File.Exists(path)){
     var lines=File.ReadAllLines(path);
     EnabledDock=lines.FirstOrDefault()=="on";ReadPosition(lines.Skip(1).FirstOrDefault());
     entries.AddRange(lines.Skip(1).Where(Valid).Distinct(StringComparer.OrdinalIgnoreCase).Take(12));
    }else entries.AddRange(defaults);
   }catch(Exception){entries.AddRange(defaults);TraceRun("Could not read dock configuration");}
   tick.Tick+=delegate{CheckEdge();};
   menu.Closed+=delegate{hideAt=0;};
   DragEnter+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effect=DragDropEffects.Copy;hideAt=0;}};
   DragDrop+=(s,e)=>{var paths=e.Data.GetData(DataFormats.FileDrop) as string[];if(paths!=null)AddItems(paths);};
  }
  protected override bool ShowWithoutActivation{get{return true;}}
  public void Bind(){
   if(!EnabledDock||app.testing||Bound)return;
   if(RegisterBinding(app.Handle,DockKey,app.prefs.DockMod,app.prefs.DockFn))keyHandle=app.Handle;
   else TraceRun("Dock shortcut unavailable");
   ResumeMode(false);
  }
  public void Unbind(){if(Bound)UnregisterHotKey(keyHandle,DockKey);keyHandle=IntPtr.Zero;tick.Stop();}
  public void EnableDock(bool on){
   bool old=EnabledDock;EnabledDock=on;
   if(!Save()){EnabledDock=old;return;}
   Suspended=false;if(on)Bind();else{Unbind();Dismiss();InGame=false;}
  }
  public void Game(bool found){
   if(InGame==(found&&EnabledDock))return;
   InGame=found&&EnabledDock;
   if(InGame){tick.Stop();Dismiss();}else if(!app.testing)ResumeMode(false);
  }
  void Dismiss(){TrimCompanion();retainedEdge=null;moving=false;Capture=false;menu.Close();Hide();hover=down=-1;lastPoint=Cursor.Position;tick.Interval=40;tip.RemoveAll();}
  static bool Web(string s){
   Uri url;return Uri.TryCreate(s,UriKind.Absolute,out url)&&(url.Scheme=="https"||url.Scheme=="http")&&!string.IsNullOrEmpty(url.Host);
  }
  static bool Valid(string s){
   return !string.IsNullOrWhiteSpace(s)&&s.Length<=2048&&s.IndexOfAny(new[]{'\r','\n','\0'})<0&&
    (defaults.Contains(s)||Web(s)||(s.Length>=3&&char.IsLetter(s[0])&&s[1]==':'&&s[2]=='\\'&&s.Substring(2).IndexOf(':')<0&&s.IndexOfAny(Path.GetInvalidPathChars())<0));
  }
  static string Title(string s){
   if(s.StartsWith("@"))return UiStrings.Get(s.Substring(1));
   if(Web(s))return new Uri(s).Host;
   string name=Path.GetFileName(s);
   if(new[]{".exe",".lnk",".url"}.Contains(Path.GetExtension(s),StringComparer.OrdinalIgnoreCase))name=Path.GetFileNameWithoutExtension(s);
   return name.Length==0?s:name;
  }
  bool Save(){
   try{
    Directory.CreateDirectory(home);
    File.WriteAllLines(path+".tmp",new[]{EnabledDock?"on":"off",PositionLine()}.Concat(entries));
    if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);
    return true;
   }catch(Exception){MessageBox.Show(UiStrings.Get("Couldn't save the dock layout."),"Harekaze");return false;}
  }
  void Change(Action update){
   var old=entries.ToArray();update();
   if(!Save()){entries.Clear();entries.AddRange(old);}
   foreach(var icon in icons.Values)if(icon!=null)icon.Dispose();icons.Clear();
   hover=-1;tip.RemoveAll();if(Visible)Reveal();RefreshSkin();
  }
  void AddItems(IEnumerable<string> paths){
   var items=paths.Where(Valid).Where(s=>!s.StartsWith("@")).Distinct(StringComparer.OrdinalIgnoreCase).Except(entries,StringComparer.OrdinalIgnoreCase).ToArray();
   int room=12-entries.Count;
   if(items.Length>0&&room>0)Change(()=>entries.AddRange(items.Take(room)));
   if(items.Length>room||items.Length==0)MessageBox.Show(UiStrings.Get("Use a new local file, folder or HTTP(S) link. The dock holds 12 items."),"Harekaze");
  }
  void Pick(int type){
   busy=true;
   try{
    if(type==0)using(var d=new OpenFileDialog{Title=UiStrings.Get("Add apps, shortcuts or files"),Multiselect=true,DereferenceLinks=false,RestoreDirectory=true}){
     if(d.ShowDialog(this)==DialogResult.OK)AddItems(d.FileNames);
    }else if(type==1)using(var d=new FolderBrowserDialog{ShowNewFolderButton=false}){
     if(d.ShowDialog(this)==DialogResult.OK)AddItems(new[]{d.SelectedPath});
    }else using(var d=new DialogFrame{Text="Add website",StartPosition=FormStartPosition.CenterScreen,BackColor=bg,ClientSize=new Size(Px(430),Px(110)),Font=app.Font,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
     var field=new TextBox{Text="https://",BackColor=panel,ForeColor=textInk};
     var add=new SoftButton();app.StyleButton(add,"Add",mint);add.DialogResult=DialogResult.OK;
     Place(d,field,15,15,400,32);Place(d,add,305,58,110,36);d.AcceptButton=add;field.Select(8,0);
     if(d.ShowDialog(this)==DialogResult.OK){
      if(Web(field.Text.Trim()))AddItems(new[]{field.Text.Trim()});
      else MessageBox.Show(UiStrings.Get("Enter a full https:// or http:// address."),"Harekaze");
     }
    }
   }finally{busy=false;Reveal();}
  }
  void MoveItem(int a,int b){Change(()=>{string x=entries[a];entries.RemoveAt(a);entries.Insert(b,x);});}
  void Options(int i){
   while(menu.Items.Count>0)menu.Items[0].Dispose();
   if(i>=0&&i<entries.Count){
    menu.Items.Add(side==0?"Move left":"Move up",null,delegate{MoveItem(i,i-1);}).Enabled=i>0;
    menu.Items.Add(side==0?"Move right":"Move down",null,delegate{MoveItem(i,i+1);}).Enabled=i+1<entries.Count;
    menu.Items.Add("Remove from dock",null,delegate{Change(()=>entries.RemoveAt(i));});
    menu.Items.Add(new ToolStripSeparator());
   }
   menu.Items.Add("Add app or file…",null,delegate{Pick(0);});
   menu.Items.Add("Add folder…",null,delegate{Pick(1);});
   menu.Items.Add("Add website…",null,delegate{Pick(2);});
   menu.Items.Add("Restore missing defaults",null,delegate{Change(()=>entries.AddRange(defaults.Except(entries).Take(12-entries.Count).ToArray()));}).Enabled=entries.Count<12&&defaults.Except(entries).Any();
   menu.Items.Add("Dock settings",null,delegate{BeginInvoke((Action)Configure);});
   menu.Show(Cursor.Position);
  }
  void RunItem(string s){
   if(mode==0)Dismiss();else if(mode==2)ResumeMode(false);
   try{
    switch(s){
     case "@Hardware":app.RestoreWindow();app.Switch(true,false);break;
     case "@Batteries":app.RestoreWindow();app.OpenPeripherals();break;
     case "@Overlay":app.ToggleOverlay();RefreshSkin();break;
     case "@Explorer":Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"));break;
     case "@Sound":app.OpenMixer();break;
     default:
      if(!Valid(s)||(!Web(s)&&!File.Exists(s)&&!Directory.Exists(s)))throw new FileNotFoundException();
      var info=new ProcessStartInfo(s){UseShellExecute=true};
      if(!Web(s)&&File.Exists(s))info.WorkingDirectory=Path.GetDirectoryName(s);
      using(Process.Start(info)){}break;
    }
   }catch(Exception){MessageBox.Show(UiStrings.Get("Could not open this item. Check its location or default app."),"Harekaze");}
  }
  int Hit(Point p){
   if(circle||p.Y<Px(13))return -1;
   int x=side==0?p.X-Px(10):p.Y-Px(18);
   return slot>0&&x>=0&&x/slot<=entries.Count&&ClientRectangle.Contains(p)?x/slot:-1;
  }
  protected override void OnMouseMove(MouseEventArgs e){
   base.OnMouseMove(e);
   if(moving){DragWindow();return;}
   if(down>=0&&(Math.Abs(start.X-e.X)>Px(5)||Math.Abs(start.Y-e.Y)>Px(5)))handled=true;
   int i=Hit(e.Location);if(i==hover)return;
   hover=i;Cursor=i>=0?Cursors.Hand:Cursors.SizeAll;
   tip.SetToolTip(this,i<0?"":i==entries.Count?UiStrings.Get("Add or drop shortcuts here"):Title(entries[i])+"   ·   Drag to move, right-click to edit");
   RefreshSkin();
  }
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);if(hover<0)return;hover=-1;RefreshSkin();}
  protected override void OnMouseDown(MouseEventArgs e){
   base.OnMouseDown(e);down=Hit(e.Location);start=e.Location;handled=false;
   if(e.Button==MouseButtons.Left&&(down<0||(ModifierKeys&DragKeys[app.prefs.DragModifier])!=0)){moving=true;Capture=true;grab=Cursor.Position;origin=Location;down=-1;}
  }
  protected override void OnMouseUp(MouseEventArgs e){
   base.OnMouseUp(e);int i=Hit(e.Location),from=down;down=-1;
   if(moving){if(e.Button==MouseButtons.Left)EndDrag();return;}
   if(e.Button==MouseButtons.Right&&i<0){Configure();return;}
   if(i<0||from<0)return;
   if(e.Button==MouseButtons.Right){Options(i);return;}
   if(e.Button!=MouseButtons.Left)return;
   if(handled){if(from<entries.Count&&i!=from)MoveItem(from,Math.Min(i,entries.Count-1));return;}
   if(from!=i)return;
   if(i==entries.Count)Options(i);else RunItem(entries[i]);
  }
  void Glyph(Graphics g,string item,Rectangle box){
   if(!item.StartsWith("@")&&!Web(item)){
    Icon icon;
    if(!icons.TryGetValue(item,out icon)){
     try{if(File.Exists(item))icon=Icon.ExtractAssociatedIcon(item);}catch(Exception){}
     icons[item]=icon;
    }
    if(icon!=null){g.DrawIcon(icon,box);return;}
    item="@Explorer";
   }
   var state=g.Save();g.TranslateTransform(box.X,box.Y);g.ScaleTransform(box.Width/32f,box.Height/32f);
   using(var pen=new Pen(mint,daylight?1.85f:2.2f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
    switch(item){
     case "@Hardware":g.DrawRectangle(pen,2,4,28,20);g.DrawLine(pen,16,24,16,29);g.DrawLine(pen,10,29,22,29);g.DrawLines(pen,new[]{new Point(6,15),new Point(10,15),new Point(13,10),new Point(17,19),new Point(20,14),new Point(26,14)});break;
     case "@Batteries":g.DrawRectangle(pen,2,8,25,16);g.DrawLine(pen,30,14,30,18);for(int k=7;k<21;k+=5)g.DrawLine(pen,k,12,k,20);break;
     case "@Overlay":g.DrawRectangle(pen,3,4,20,16);using(var fill=new SolidBrush(panel))g.FillRectangle(fill,11,12,18,15);g.DrawRectangle(pen,11,12,18,15);g.DrawLine(pen,15,17,24,17);break;
     case "@Explorer":g.DrawPolygon(pen,new[]{new Point(2,6),new Point(12,6),new Point(16,10),new Point(30,10),new Point(30,26),new Point(2,26)});g.DrawLine(pen,3,14,29,14);break;
     case "@Sound":g.DrawPolygon(pen,new[]{new Point(2,12),new Point(8,12),new Point(16,5),new Point(16,27),new Point(8,20),new Point(2,20)});g.DrawArc(pen,12,9,13,14,-55,110);g.DrawArc(pen,8,4,22,24,-50,100);break;
     case "@Add":g.DrawLine(pen,16,6,16,26);g.DrawLine(pen,6,16,26,16);break;
     default:g.DrawEllipse(pen,3,3,26,26);g.DrawEllipse(pen,10,3,12,26);g.DrawLine(pen,3,16,29,16);break;
    }
   }
   g.Restore(state);
  }
  void DrawLightBar(Graphics g){
   var rect=ClientRectangle;
   using(var wash=new LinearGradientBrush(rect,Color.FromArgb(255,243,247),Color.FromArgb(231,247,255),15f)){
    wash.InterpolationColors=new ColorBlend{Positions=new[]{0f,.43f,1f},Colors=new[]{Color.FromArgb(255,242,247),Color.White,Color.FromArgb(230,247,255)}};
    g.FillRectangle(wash,rect);
   }
   using(var grip=new Pen(Tint(Color.White,mint,36),Px(3)){StartCap=LineCap.Round,EndCap=LineCap.Round})
    g.DrawLine(grip,Width/2-Px(16),Px(6),Width/2+Px(16),Px(6));
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   using(var font=new Font("Segoe UI",9))
   using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter}){
    for(int i=0;i<=entries.Count;i++){
     string item=i==entries.Count?"@Add":entries[i];
     int x=Px(10)+i*slot;
     bool active=i==hover||item=="@Overlay"&&app.hud.Visible;
     if(active){
      var cell=new Rectangle(x+Px(2),Px(12),slot-Px(4),Height-Px(20));
      using(var shape=Curve(cell,Px(13)))
      using(var wash=new LinearGradientBrush(cell,Tint(Color.White,mint,5),Tint(Color.White,mint,13),90f))
      using(var edge=new Pen(Tint(Color.White,mint,23))){
       g.FillPath(wash,shape);g.DrawPath(edge,shape);
      }
     }
     if(i==hover)Highlight(g,new Rectangle(x+Px(2),Px(12),slot-Px(4),Height-Px(20)),Px(13));int size=Math.Min(slot-Px(6),Px(28));
     Glyph(g,item,new Rectangle(x+(slot-size)/2,Px(21),size,size));
     using(var ink=new SolidBrush(active?mint:textInk))
      g.DrawString(Title(item),font,ink,new RectangleF(x+1,Px(52),slot-2,Px(25)),format);
    }
   }
  }
  void DockGlass(Graphics g){
   var state=g.Save();
   if(side!=0){g.TranslateTransform(Width,0);g.RotateTransform(90);}
   int w=side==0?Width:Height,h=side==0?Height:Width;
   var r=new Rectangle(0,0,w,h);
   var tone=Tint(panel,mint,15);
   using(var fill=Vertical(r,new[]{0f,.43f,.46f,.82f,1f},
    Tint(tone,Color.White,28),Tint(tone,Color.White,9),Tint(tone,bg,46),Tint(tone,bg,65),Tint(tone,mint,25)))
    g.FillRectangle(fill,r);
   using(var shine=new SolidBrush(Color.FromArgb(18,Color.White)))
    g.FillPolygon(shine,new[]{new Point(w*3/4,0),new Point(w*3/4+h/2,0),new Point(w*3/4-h/3,h),new Point(w*3/4-h,h)});
   using(var edge=Curve(new Rectangle(2,2,w-5,h-5),Px(15)))
   using(var light=new Pen(Color.FromArgb(100,Color.White)))g.DrawPath(light,edge);
   g.Restore(state);
  }
  void DockSelection(Graphics g,Rectangle box){
   if(glass)GlassFace(g,box,mint,false,false);
   else using(var fill=new SolidBrush(Tint(panel,mint,daylight?11:16)))Card(g,fill,box,Px(11));
  }
  void DrawSide(Graphics g){
   var area=ClientRectangle;
   if(glass)DockGlass(g);
   if(daylight)using(var wash=new LinearGradientBrush(area,Color.FromArgb(255,242,247),Color.FromArgb(230,247,255),90f))g.FillRectangle(wash,area);
   using(var grip=new Pen(Tint(panel,daylight?mint:textInk,40),Px(3)){StartCap=LineCap.Round,EndCap=LineCap.Round})
    g.DrawLine(grip,Width/2-Px(16),Px(9),Width/2+Px(16),Px(9));
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   using(var font=new Font(daylight?"Segoe UI":"Segoe UI Semibold",9))
   using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter}){
    for(int i=0;i<=entries.Count;i++){
     string item=i==entries.Count?"@Add":entries[i];
     int y=Px(18)+i*slot;
     bool active=i==hover||item=="@Overlay"&&app.hud.Visible;
     if(active)DockSelection(g,new Rectangle(Px(6),y+1,Width-Px(12),slot-2));
     if(i==hover)Highlight(g,new Rectangle(Px(6),y+1,Width-Px(12),slot-2),Px(11));bool compact=slot<Px(48);
     int size=Math.Min(Px(28),compact?slot-Px(6):slot-Px(29));
     Glyph(g,item,new Rectangle((Width-size)/2,y+(slot-size-(compact?0:Px(20)))/2,size,size));
     if(!compact)using(var ink=new SolidBrush(active?mint:textInk))
      g.DrawString(Title(item),font,ink,new RectangleF(Px(4),y+(slot+size-Px(20))/2,Width-Px(8),Px(21)),format);
    }
   }
  }
  void DrawFace(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(bg);
   if(circle){PaintCircle(g);return;}
   if(side!=0){DrawSide(g);return;}
   if(daylight){DrawLightBar(g);return;}
   var rect=new Rectangle(0,0,Width,Height);
   if(glass)DockGlass(g);
   else using(var path=Curve(rect,Px(16)))using(var edge=new Pen(Tint(panel,mint,32)))g.DrawPath(edge,path);
   using(var grip=new Pen(Tint(panel,textInk,45),Px(3)){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(grip,Width/2-Px(17),Px(6),Width/2+Px(17),Px(6));
   using(var font=new Font("Segoe UI Semibold",9)){
    for(int i=0;i<=entries.Count;i++){
     int x=Px(10)+i*slot;
     string item=i==entries.Count?"@Add":entries[i];
     if(i==hover||item=="@Overlay"&&app.hud.Visible)
      DockSelection(g,new Rectangle(x+2,Px(12),slot-4,Height-Px(19)));
     if(i==hover)Highlight(g,new Rectangle(x+2,Px(12),slot-4,Height-Px(19)),Px(11));int size=Math.Min(slot-Px(6),Px(31));
     Glyph(g,item,new Rectangle(x+(slot-size)/2,Px(18),size,size));
     TextRenderer.DrawText(g,Title(item),font,new Rectangle(x+2,Px(55),slot-4,Px(24)),i==hover?mint:textInk,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
    }
   }
  }
  protected override void Dispose(bool disposing){
   if(disposing){if(sheet!=null)sheet.Dispose();if(bodySheet!=null)bodySheet.Dispose();Unbind();tick.Dispose();menu.Dispose();tip.Dispose();foreach(var icon in icons.Values)if(icon!=null)icon.Dispose();icons.Clear();}
   base.Dispose(disposing);
  }
  public void Check(){CheckFirstSwitch();
   var work=new Rectangle(-1920,0,1920,1040);
   CheckHoverZones(work);
   if(Valid("javascript:alert(1)")||!Valid("https://example.org/"))throw new Exception("Dock links");
   EnableDock(true);
   AddItems(new[]{Application.ExecutablePath,Application.ExecutablePath,"https://example.org/"});
   MoveItem(6,0);
   using(var copy=new LaunchBar(app)){
    if(!copy.EnabledDock||copy.entries.Count!=7||copy.entries[0]!="https://example.org/")throw new Exception("Dock persistence");
   }
   LayoutBar(work);if(!work.Contains(Bounds)||Hit(new Point(Px(20),Px(30)))!=0)throw new Exception("Dock placement");
   Location=new Point(-30000,-30000);Show();if(!Visible)throw new Exception("Dock reveal");
   Game(true);Reveal();if(Visible||!InGame)throw new Exception("Dock game suppression");
   Game(false);EnableDock(false);Reveal();if(Visible||tick.Enabled)throw new Exception("Dock disabled");
   var saved=app.prefs;
   try{
    app.SetPreferences(new Preferences{Aero=true,Accent=1});
    hover=2;
    CheckStyles(work);
   }finally{app.SetPreferences(saved);}
  }
 }
}
