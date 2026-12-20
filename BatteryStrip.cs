using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

partial class Harekaze {
 readonly Button gear=new SoftButton();
 readonly List<string> pins=new List<string>();
 int trayGap=6;
 string pinPath{get{return Path.Combine(deviceFolder,"taskbar.txt");}}
 Strip badges;
 readonly Timer align=new Timer{Interval=1200};
 void HidePeripherals(){
  if(peripheralWindow!=null)peripheralWindow.Hide();
  StyleButton(gear,"Devices",panel);
 }
 void SetupPins(){
  Place(this,gear,550,10,105,44);StyleButton(gear,"Devices",panel);
  gear.Click+=delegate{OpenPeripherals();};
  if(!testing){
   LoadPins();
   Shown+=delegate{if(pins.Count>0){EnableBattery();UpdateStrip();}};
  }
  align.Tick+=delegate{if(badges!=null)badges.Align();};
  Disposed+=delegate{align.Dispose();if(badges!=null)badges.Dispose();};
 }
 void LoadPins(){
  try{
   if(!File.Exists(pinPath))return;
   var lines=File.ReadAllLines(pinPath);int gap;
   if(lines.Length>0&&int.TryParse(lines[0],out gap))trayGap=Math.Min(900,Math.Max(0,gap));
   pins.Clear();pins.AddRange(lines.Skip(1).Where(k=>k.StartsWith("VID_")&&k.Length<=50).Distinct().Take(6));
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void SavePins(){
  try{Directory.CreateDirectory(deviceFolder);File.WriteAllLines(pinPath,new[]{trayGap.ToString()}.Concat(pins));}
  catch(Exception){if(help!=null)help.Text="Unable to save taskbar preferences.";}
 }
 void TogglePin(string key){
  if(!pins.Remove(key)){
   if(pins.Count>=6){help.Text="Unpin a device before adding another. Up to six fit on the taskbar.";return;}
   pins.Add(key);
  }
  SavePins();RenderDevices(key);
 }
 string PinName(string key){
  Peripheral d;
  if(names.ContainsKey(key))return names[key];
  if(HarpeChannel(key)&&(!devices.TryGetValue(key,out d)||d.Name.StartsWith("Omni mouse")))return ProductLabel(HarpeShort);
  if(key==Beast)return "Beast X";
  if(key.Contains("1A83"))return ProductLabel("Azoth");
  if(key.Contains("1AFA"))return ProductLabel("Delta II");
  if(devices.TryGetValue(key,out d))return ProductLabel(d.Name.Replace("Omni mouse","Mouse").Replace("Omni keyboard","Keys").Replace("ROG ",""));
  return key.Substring(Math.Max(0,key.Length-4));
 }
 void UpdateStrip(){
  UpdateOverview();
  if(testing||IsDisposed)return;
  if(pins.Count==0){align.Stop();if(badges!=null)badges.Hide();return;}
  if(badges==null)badges=new Strip();
  badges.SetData(pins.Select(PinName).ToArray(),pins.Select(k=>devices.ContainsKey(k)?devices[k].Level:-1).ToArray(),trayGap,threshold);
  badges.PixelShift=prefs.PixelShift;badges.Align();align.Start();
 }
 class Strip:Form {
  [StructLayout(LayoutKind.Sequential)]struct Box{public int Left,Top,Right,Bottom;public Rectangle Rect{get{return Rectangle.FromLTRB(Left,Top,Right,Bottom);}}}
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr h,IntPtr after,string cls,string title);
  [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Box box);
  [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder text,int cap);
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
  string[] labels=new string[0];int[] levels;int gap,low;
  int[] widths;
  public Strip(){
   FormBorderStyle=FormBorderStyle.None;TopMost=true;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
   AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;Opacity=.97;BackColor=bg;ClipEdges(this,7);
  }
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=HudFlags;return p;}}
  protected override void WndProc(ref Message m){if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}base.WndProc(ref m);}
  public void SetData(string[] names,int[] values,int offset,int alert){
   labels=names;levels=values;low=alert;gap=offset;BackColor=bg;
   widths=MeasureLabels(labels);
   ClientSize=new Size(widths.Sum(),Px(26));Invalidate();
  }
  public static Rectangle Position(Rectangle bar,Rectangle tray,Size size,int gap){
   int left=tray.Left-gap-size.Width;
   if(left<bar.Left||bar.Width<=bar.Height||tray.Left>=bar.Right||!bar.IntersectsWith(tray)||size.Height>bar.Height)return Rectangle.Empty;
   return new Rectangle(left,bar.Top+(bar.Height-size.Height)/2,size.Width,size.Height);
  }
  public string PlacementTest(){
   IntPtr bar=FindWindow("Shell_TrayWnd",null),area=FindWindowEx(bar,IntPtr.Zero,"TrayNotifyWnd",null);Box a,b;
   if(!GetWindowRect(bar,out a)||!GetWindowRect(area,out b))return "No active tray";
   return "Taskbar "+a.Rect+" tray "+b.Rect+" strip "+Position(a.Rect,b.Rect,Size,gap);
  }
  public bool PixelShift;
  public void Align(){
   IntPtr bar=FindWindow("Shell_TrayWnd",null),area=FindWindowEx(bar,IntPtr.Zero,"TrayNotifyWnd",null);
   Box a,b,front;
   if(!IsWindowVisible(bar)||!GetWindowRect(bar,out a)||!GetWindowRect(area,out b)){Hide();return;}
   var screen=Screen.FromHandle(bar).Bounds;
   var active=GetForegroundWindow();
   var cls=new StringBuilder(128);GetClassName(active,cls,128);
   if(GetWindowRect(active,out front)&&front.Rect.Contains(screen)&&active!=bar&&cls.ToString()!="Progman"&&cls.ToString()!="WorkerW"){Hide();return;}
   var target=Position(a.Rect,b.Rect,Size,gap);
   if(target.IsEmpty||!screen.Contains(target)){Hide();return;}
   if(PixelShift){
    var room=Rectangle.Intersect(screen,Rectangle.FromLTRB(a.Left,a.Top,b.Left,a.Bottom));
    if(room.Width>=Width&&room.Height>=Height)target.Location=ShiftWithin(target.Location,Size,room,ShiftPhase());
   }
   if(Bounds!=target)Bounds=target;
   if(!Visible)Show();
   SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x0013);
  }
  protected override void OnPaint(PaintEventArgs e){
   PaintLevels(e.Graphics,ClientSize,appliedStyle,labels,levels,widths,low);
  }
  public static int[] MeasureLabels(string[] names){
   using(var f=new Font("Segoe UI Semibold",9))
    return names.Select(x=>Math.Min(Px(186),TextRenderer.MeasureText(x,f).Width+Px(57))).ToArray();
  }
  public static void PaintLevels(Graphics g,Size size,OverlayStyle style,string[] labels,int[] levels,int[] widths,int low){
   style.Background(g,size,7);
   Color textInk=style.Ink,mint=style.Accent,amber=style.Warning,panel=style.Panel;
   int x=0,Height=size.Height;
   using(var f=new Font("Segoe UI Semibold",9))
   using(var pen=new Pen(Tint(panel,textInk,18))){
    var flags=TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix;
    for(int i=0;i<labels.Length;i++){
     if(i>0)g.DrawLine(pen,x,Px(6),x,Height-Px(6));
     OverlayText(g,style,labels[i],f,new Rectangle(x+Px(8),0,widths[i]-Px(53),Height),textInk,flags);
     OverlayText(g,style,levels[i]<0?"—":levels[i]+"%",f,new Rectangle(x+widths[i]-Px(48),0,Px(40),Height),levels[i]<0?Tint(textInk,panel,22):levels[i]<=low?amber:mint,flags|TextFormatFlags.Right);
     x+=widths[i];
    }
   }
  }
 }
 static void CheckPopup(ContextMenuStrip popup,string name){
  popup.PerformLayout();
  var row=popup.Items.OfType<ToolStripMenuItem>().First(i=>i.Available&&i.Enabled);
  row.Select();
  int y=row.Bounds.Top+row.Height/2;
  foreach(var item in popup.Items.OfType<ToolStripMenuItem>().Where(i=>i.Available&&i.Enabled)){
   int mid=item.Bounds.Top+item.Height/2;
   if(item.Bounds.Left!=0||item.Bounds.Right!=popup.ClientSize.Width||
      popup.GetItemAt(2,mid)!=item||popup.GetItemAt(popup.ClientSize.Width-3,mid)!=item)
    throw new Exception("Popup hit area "+name+" "+item.Bounds+" "+popup.ClientSize);
  }
  using(var bmp=new Bitmap(popup.Width,popup.Height)){
   popup.DrawToBitmap(bmp,popup.ClientRectangle);
   int highlight=Tint(panel,mint,18).ToArgb();
   if(bmp.GetPixel(Px(5),y).ToArgb()!=highlight||bmp.GetPixel(bmp.Width-Px(5),y).ToArgb()!=highlight)
    throw new Exception("Popup highlight "+name);
   bmp.Save("test-data/"+name+".png");
  }
 }
 void TestNavigation(){
  Switch(false,true);CheckHeader();
  if(grid.Rows.Count>grid.DisplayedRowCount(false))ScrollSkin.Check(grid);
  var before=TileColor(0);
  SetPreferences(new Preferences{Accent=1,Black=true});
  if(before==TileColor(0)||grid.DefaultCellStyle.SelectionBackColor!=Tint(panel,mint,24))throw new Exception("Storage accent");
  using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save("test-data/lilac.png");}
  using(var popup=new ContextMenuStrip()){
   ThemeMenu(popup);
   foreach(ToolStripItem item in trayMenu.Items){
    if(item.Text=="Restore Harekaze")continue;
    if(item is ToolStripSeparator)popup.Items.Add(new ToolStripSeparator());
    else popup.Items.Add(new ToolStripMenuItem(item.Text){Checked=item==toTray});
   }
   popup.CreateControl();popup.PerformLayout();popup.Size=popup.GetPreferredSize(Size.Empty);
   CheckPopup(popup,"menu");
  }
  foreach(var style in new[]{new Preferences(),new Preferences{Black=true},new Preferences{Aero=true},new Preferences{Light=true}}){
   SetPreferences(style);
   using(var popup=new ContextMenuStrip()){
    ThemeMenu(popup);popup.MinimumSize=new Size(Px(248),0);
    foreach(var label in new[]{"All games","Delta Force","Genshin Impact"})popup.Items.Add(new ToolStripMenuItem(label){Checked=label=="All games"});
    popup.CreateControl();popup.PerformLayout();popup.Size=popup.GetPreferredSize(Size.Empty);
    CheckPopup(popup,"picker-"+(glass?"aero":daylight?"sakura":style.Black?"black":"metro"));
    popup.MinimumSize=new Size(Px(360),0);popup.Size=popup.GetPreferredSize(Size.Empty);
    CheckPopup(popup,"picker-wide");
    if(glass){
     popup.Items.Clear();popup.MinimumSize=new Size(Px(112),0);
     foreach(string drive in new[]{"All drives","C:","D:"})popup.Items.Add(drive);
     popup.PerformLayout();popup.Size=popup.GetPreferredSize(Size.Empty);
     CheckPopup(popup,"picker-drives");
     popup.Items.Clear();popup.MinimumSize=new Size(Px(279),0);
     for(int i=0;i<17;i++)popup.Items.Add("17 Dec 2026,  16:"+i.ToString("00")+":00");
     popup.PerformLayout();popup.Size=popup.GetPreferredSize(Size.Empty);
     CheckPopup(popup,"picker-history");
    }
   }
  }
  SetPreferences(new Preferences());
 }
 void TestPins(){

  SetPreferences(new Preferences{Accent=1,Black=true});
  if(deviceList.DefaultCellStyle.SelectionBackColor!=grid.DefaultCellStyle.SelectionBackColor||checks.DefaultCellStyle.SelectionBackColor!=grid.DefaultCellStyle.SelectionBackColor)throw new Exception("Device selection theme");
  CheckHeader();
  const string mouse="VID_0B05&PID_1ACE/31D20000";
  devices[mouse]=new Peripheral{Key=mouse,Name="Omni mouse 31D2"};
  if(PinName(mouse)!="Harpe Ace"||pretty(devices[mouse])!="ROG Harpe Ace Mini")throw new Exception("Mouse alias");
  names[mouse]="Custom";if(PinName(mouse)!="Custom"||pretty(devices[mouse])!="Custom")throw new Exception("Manual alias");
  names.Remove(mouse);devices.Remove(mouse);
  var key="VID_0B05&PID_0000";TogglePin(key);pins.Clear();LoadPins();
  if(pins.Count!=1||pins[0]!=key)throw new Exception("Pinned device persistence");
  if(deviceList.Rows.Cast<DataGridViewRow>().First(x=>(string)x.Tag==key).Cells[5].Value.ToString().IndexOf("Pinned")<0)throw new Exception("Star state");
  var clear=peripheralWindow.Controls.OfType<Button>().Single(x=>x.Text=="Clear pins");
  for(int y=clear.Top;y<clear.Bottom;y++)for(int x=clear.Left;x<clear.Right;x++)
   if(peripheralWindow.GetChildAtPoint(new Point(x,y),GetChildAtPointSkip.Invisible)!=clear)throw new Exception("Blocked Clear pins");
  using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save("test-data/fixed.png");}
  GlassShot("peripherals-glass");
  var original=Size;
  if(peripheralWindow.Controls.OfType<Button>().Any(b=>b.Text=="Troubleshooting"))throw new Exception("Retired device tool");
  foreach(var size in new[]{MinimumSize,new Size(Px(1420),Px(850)),original}){
   Size=size;
   if(peripheralWindow.Width!=ClientSize.Width-2*Px(28)||clear.Right!=peripheralWindow.ClientSize.Width||deviceList.Bounds.IntersectsWith(batteryLog.Bounds)||deviceList.Bounds.IntersectsWith(clear.Bounds))throw new Exception("Devices resize");
   if(size.Width>original.Width)GlassShot("wide-devices-glass");

  }
  int split=Px(1280)+2*Px(28);

  foreach(int width in new[]{split-1,split,split+1,Px(2048),split-1}){
   ClientSize=new Size(width,Px(680));Height=MinimumSize.Height;
   if(sideTools!=(width>=split)||deviceList.Bounds.IntersectsWith(clear.Bounds)||help.Bottom>peripheralWindow.Height||deviceList.Width<Px(900))throw new Exception("Device tools breakpoint "+width+" actual "+ClientSize+" table "+deviceList.Bounds);
  }

  Switch(true,true);ClientSize=new Size(split,Px(720));OpenPeripherals();
  if(!sideTools||clear.Right!=peripheralWindow.Width)throw new Exception("Devices after hidden resize");
  Size=original;
  clear.PerformClick();LoadPins();if(pins.Count!=0)throw new Exception("Clear pins");
  SetPreferences(new Preferences());
  using(var strip=new Strip()){
   strip.SetData(new[]{HarpeShort,"Azoth","Delta II"},new[]{14,100,63},6,15);
   var target=Strip.Position(new Rectangle(0,1392,2560,48),new Rectangle(2200,1392,360,48),strip.Size,6);
   File.WriteAllText("test-data/placement.txt",strip.PlacementTest());
   if(target.Right!=2194||target.Top<1392)throw new Exception("Tray positioning");
   using(var img=new Bitmap(strip.Width,strip.Height)){strip.DrawToBitmap(img,strip.ClientRectangle);img.Save("test-data/strip.png");}
  }
  using(var img=new Bitmap(Width,Height)){DrawToBitmap(img,new Rectangle(0,0,Width,Height));img.Save("test-data/peripherals.png");}
 }
}
