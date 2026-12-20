using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Runtime.InteropServices;
using System.IO;

partial class Harekaze {
 const int ShowKey=1031,MoveKey=1032;
 [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window,int id);
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int WindowStyle(IntPtr window,int index);
 const int HudFlags=0x80000|0x20|0x8000000|0x80; // layered, click-through, no activate, tool window
 sealed class Hud:Form {
  public Reading Sample;
  public bool ActiveSample,Compact;
  public Hud(){
   FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
   StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
   ClientSize=Measure(127,false);DoubleBuffered=true;BackColor=bg;ClipEdges(this,9);
  }
  // A layered window needs an explicit alpha even when fully opaque.
  [DllImport("user32.dll")]static extern bool SetLayeredWindowAttributes(IntPtr window,uint key,byte alpha,uint flags);
  [DllImport("user32.dll")]public static extern bool GetLayeredWindowAttributes(IntPtr window,out uint key,out byte alpha,out uint flags);
  byte alpha=240;
  public void SetOpacity(int percent){
   alpha=(byte)Math.Round(percent*255d/100);
   if(IsHandleCreated)SetLayeredWindowAttributes(Handle,0,alpha,2);
  }
  protected override void OnHandleCreated(EventArgs e){
   base.OnHandleCreated(e);
   SetLayeredWindowAttributes(Handle,0,alpha,2);
  }
  protected override bool ShowWithoutActivation {get{return true;}}
  protected override CreateParams CreateParams {
   get{var p=base.CreateParams;p.ExStyle|=HudFlags;return p;}
  }
  protected override void WndProc(ref Message m){
   if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
   base.WndProc(ref m);
  }
  protected override void OnPaint(PaintEventArgs a){
   PaintReadings(a.Graphics,ClientSize,appliedStyle,Sample,ActiveSample,Compact,Fields);
  }
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,uint flags);
  [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr window,uint command);
  public void RaiseWithoutFocus(){
   if(Visible&&IsHandleCreated&&!IsDisposed)
    SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x0013); // no activation, move or resize
  }
  public bool Behind(IntPtr foreground){
   if(foreground==IntPtr.Zero||foreground==Handle)return false;
   // Only topmost windows can cover the HUD in the desktop compositor.
   if((WindowStyle(foreground,-20)&8)==0)return false;
   var above=Handle;
   for(int i=0;i<64;i++){
    above=GetWindow(above,3); // GW_HWNDPREV
    if(above==IntPtr.Zero)return false;
    if(above==foreground)return true;
   }
   return false;
  }
  public int Fields=127;
  public static bool SameDisplay(Reading prior,Reading next,int fields){
   if(prior==null||next==null)return prior==next;
   for(int i=0;i<units.Length;i++){
    if((fields&(1<<i))==0)continue;
    double a=Metric(prior,i),b=Metric(next,i);
    if(a!=b&&Value(a,units[i])!=Value(b,units[i]))return false;
   }
   return true;
  }
  public void UpdateSample(Reading next,bool active){
   bool redraw=Visible&&(ActiveSample!=active||active&&!SameDisplay(Sample,next,Fields));
   Sample=next;ActiveSample=active;
   if(redraw)Invalidate();
  }
  static readonly string[] codes={"GPU","Temp","Power","CPU","RAM","VRAM","Core","Fan","Limit","Mem"};
  static readonly string[] units={"%","°C","W","%"," GiB"," GiB"," MHz","%","W"," MHz"};
  static readonly int[] widths={82,94,108,82,128,136,140,82,108,140};
  static double Metric(Reading r,int i){
   switch(i){
    case 0:return r.Gpu;case 1:return r.Temp;case 2:return r.Watts;case 3:return r.Cpu;
    case 4:return r.Ram;case 5:return r.Vram;case 6:return r.Clock;case 7:return r.Fan;
    case 8:return r.Limit;default:return r.MemoryClock;
   }
  }
  static int Split(int fields,bool compact,out int width){
   int total=0;
   for(int i=0;i<widths.Length;i++)if((fields&(1<<i))!=0)total+=widths[i];
   int split=widths.Length,left=0;width=total;
   if(!compact)for(int i=0;i<widths.Length;i++)if((fields&(1<<i))!=0){
    left+=widths[i];int widest=Math.Max(left,total-left);
    if(widest<width){width=widest;split=i+1;}
   }
   return split;
  }
  public static Size Measure(int fields,bool compact){
   int width;int split=Split(fields,compact,out width);
   return new Size(Px(width+30),Px(split<widths.Length?56:32));
  }
  public static void PaintReadings(Graphics g,Size size,OverlayStyle style,Reading Sample,bool ActiveSample,bool Compact,int fields=127){
   var natural=Measure(fields,Compact);
   if(size.Width<natural.Width){
    using(var image=new Bitmap(natural.Width,natural.Height)){
     using(var layer=Graphics.FromImage(image))PaintReadings(layer,natural,style,Sample,ActiveSample,Compact,fields);
     g.DrawImage(image,new Rectangle(Point.Empty,size));
    }
    return;
   }
   style.Background(g,size,9);
   var r=Sample??new Reading();
   int width,split=Split(fields,Compact,out width),x=12,y=6;
   var state=g.Save(); // Restore the caller’s drawing state after painting text.


   using(var font=new Font("Consolas",Px(14),FontStyle.Bold,GraphicsUnit.Pixel))
   using(var brush=new SolidBrush(ActiveSample?style.Accent:style.Warning)){
    if(!style.Glass&&!style.Light)g.FillRectangle(brush,0,0,Px(3),size.Height);
    if(!ActiveSample||Sample==null){
     OverlayText(g,style,UiStrings.Get(!ActiveSample?"Paused":"Waiting"),font,new Rectangle(Px(12),0,Px(width),size.Height),style.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
    }else for(int i=0;i<widths.Length;i++){
     if(i==split){x=12;y+=24;}
     if((fields&(1<<i))==0)continue;
     int label=codes[i].Length*9+5;
     var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine;
     OverlayText(g,style,codes[i],font,new Rectangle(Px(x),Px(y),Px(label),Px(20)),i==3||i==4?style.Accent:style.Warning,flags);
     OverlayText(g,style,Value(Metric(r,i),units[i]),font,new Rectangle(Px(x+label),Px(y),Px(widths[i]-label),Px(20)),style.Ink,flags);
     x+=widths[i];
    }
   }
   g.Restore(state);
  }
 }
 static void OverlayText(Graphics g,OverlayStyle style,string text,Font font,Rectangle box,Color ink,TextFormatFlags flags){
  if(!style.Light){TextRenderer.DrawText(g,text,font,box,ink,flags|TextFormatFlags.PreserveGraphicsTranslateTransform);return;}
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  using(var brush=new SolidBrush(ink))
  using(var fmt=new StringFormat(StringFormat.GenericTypographic)){
   fmt.FormatFlags|=StringFormatFlags.NoWrap;
   fmt.Trimming=StringTrimming.EllipsisCharacter;
   if((flags&TextFormatFlags.Right)!=0)fmt.Alignment=StringAlignment.Far;
   if((flags&TextFormatFlags.VerticalCenter)!=0)fmt.LineAlignment=StringAlignment.Center;
   g.DrawString(text,font,brush,box,fmt);
  }
 }
 Hud hud=new Hud();
 Button overlayButton=new SoftButton(),positionButton=new SoftButton();
 ContextMenuStrip positions=new ContextMenuStrip();
 ToolTip hints=new ToolTip();
 bool hardwareActive,testing,showBound,moveBound;
 int corner;
 string target="";
 string[] corners={"Top left","Top right","Bottom right","Bottom left"};
 string settings {get{return Path.Combine(home,"overlay.txt");}}
 static readonly string[] ModifierLabels={"Ctrl + Alt","Ctrl + Shift","Alt + Shift"};
 static readonly Keys[] Modifiers={Keys.Control|Keys.Alt,Keys.Control|Keys.Shift,Keys.Alt|Keys.Shift};
 static readonly Keys[] DragKeys={Keys.Shift,Keys.Control,Keys.Alt};
 static Keys FunctionKey(int number){return (Keys)((int)Keys.F1+number-1);}
 static Keys Combination(int mod,int fn){return Modifiers[mod]|FunctionKey(fn);}
 static string BindingName(int mod,int fn){return ModifierLabels[mod]+" + F"+fn;}
 static bool RegisterBinding(IntPtr window,int id,int mod,int fn){
  return RegisterHotKey(window,id,0x4000u|(mod==0?3u:mod==1?6u:5u),(uint)FunctionKey(fn));
 }
 void UpdateShortcutHints(){
  hints.SetToolTip(overlayButton,UiStrings.Get("Toggle overlay")+"   "+BindingName(prefs.OverlayMod,prefs.OverlayFn)+(showBound?"":UiStrings.Get(" (in app only)")));
  hints.SetToolTip(positionButton,UiStrings.Get("Cycle corners")+"   "+BindingName(prefs.CornerMod,prefs.CornerFn)+(moveBound?"":UiStrings.Get(" (in app only)")));
  hints.SetToolTip(wallButton,"F"+prefs.WallFn+"   |   "+UiStrings.Get("Right-click for fullscreen on another display"));
 }
 void Rebind(){
  if(showBound)UnregisterHotKey(hotWindow,ShowKey);
  if(moveBound)UnregisterHotKey(hotWindow,MoveKey);
  launcher.Unbind();
  showBound=RegisterBinding(Handle,ShowKey,prefs.OverlayMod,prefs.OverlayFn);
  moveBound=RegisterBinding(Handle,MoveKey,prefs.CornerMod,prefs.CornerFn);
  launcher.Bind();UpdateShortcutHints();
  if(!showBound||!moveBound||DockEnabled&&!launcher.Bound)
   MessageBox.Show(this,UiStrings.Get("A shortcut is unavailable globally. Choose another combination under Settings > About."),"Harekaze");
 }
 readonly UiLabel overlayCaption=new UiLabel{Tag="overlay-label",Text="Overlay",TextAlign=ContentAlignment.MiddleCenter,UseMnemonic=false};
 void FitOverlayCaption(){
  if(overlayCaption.Parent!=this)return;
  bool japanese=UiStrings.Active=="ja-JP";
  if(options.Parent==this){
   int right=options.Right;
   int menuWidth=Px(japanese?91:83);
   options.SetBounds(right-menuWidth,options.Top,menuWidth,options.Height);
   positionButton.Width=Px(japanese?32:38);
  }
  int width=Px(japanese?108:86);
  overlayCaption.SetBounds(overlayButton.Left-Px(3)-width,positionButton.Top,width,positionButton.Height);
 }
 Bitmap overlayPaneImage;
 Color paneBackground,paneTone,paneAccent;
 static void OverlayPane(Graphics g,Control child){
  var app=(child as Harekaze)??child.Parent as Harekaze;
  if(app==null||app.IsDisposed)return;
  var bounds=Rectangle.FromLTRB(app.overlayCaption.Left,app.positionButton.Top,app.positionButton.Right,app.positionButton.Bottom);
  if(bounds.Width<6||bounds.Height<6)return;
  // Use the same gradient origin and rasterised rim for all four paint surfaces.
  if(app.overlayPaneImage==null||app.overlayPaneImage.Size!=bounds.Size||
     app.paneBackground!=bg||app.paneTone!=panel||app.paneAccent!=mint){
   if(app.overlayPaneImage!=null)app.overlayPaneImage.Dispose();
   app.overlayPaneImage=new Bitmap(bounds.Width,bounds.Height);
   using(var layer=Graphics.FromImage(app.overlayPaneImage)){
    layer.Clear(bg);
    layer.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    Pane(layer,new Rectangle(1,1,bounds.Width-3,bounds.Height-3),panel);
   }
   app.paneBackground=bg;app.paneTone=panel;app.paneAccent=mint;
  }
  if(child!=app)bounds.Offset(-child.Left,-child.Top);
  g.DrawImageUnscaled(app.overlayPaneImage,bounds.Location);
 }
 void SetupOverlay(bool test){
  Disposed+=delegate{if(overlayPaneImage!=null)overlayPaneImage.Dispose();};
  Paint+=delegate(object sender,PaintEventArgs e){if(glass)OverlayPane(e.Graphics,this);};
  testing=test;
  var right=AnchorStyles.Top|AnchorStyles.Right;
  Place(this,overlayCaption,714,14,86,36,right);
  Place(this,overlayButton,803,21,40,21,right);Place(this,positionButton,849,14,38,36,right);
  overlayButton.Top=positionButton.Top+(positionButton.Height-overlayButton.Height)/2;
  FitOverlayCaption();
  overlayButton.Tag="toggle";positionButton.Tag="position";positionButton.AccessibleName="Overlay position";
  overlayButton.AccessibleRole=AccessibleRole.CheckButton;
  StyleButton(positionButton,"▼",panel);
  overlayButton.Click+=delegate{ToggleOverlay();};
  positionButton.Click+=delegate{
   while(positions.Items.Count>0)positions.Items[0].Dispose();
   var follow=new ToolStripMenuItem(UiStrings.Get("Follow game display")){Checked=target==""};
   follow.Click+=delegate{target="";PositionHud(true);SyncDisplayWatch();};
   positions.Items.Add(follow);positions.Items.Add(new ToolStripSeparator());
   foreach(var screen in Screen.AllScreens){
    var name=screen.DeviceName;
    positions.Items.Add(name.Substring(name.LastIndexOf('\\')+1)+(screen.Primary?"  |  "+UiStrings.Get("Primary"):"")).Enabled=false;
    for(int j=0;j<4;j++){
     int n=j;
     var item=new ToolStripMenuItem(corners[n]){Checked=name==TargetScreen().DeviceName&&n==corner};
     item.Click+=delegate{target=name;corner=n;PositionHud(true);SyncDisplayWatch();};
     positions.Items.Add(item);
    }
   }
   positions.Show(positionButton,(positionButton.Width-positions.GetPreferredSize(Size.Empty).Width)/2,positionButton.Height+Px(5));
  };
  Shown+=delegate{
   if(!test)try{
    if(File.Exists(settings)){
     var saved=File.ReadAllLines(settings);int n;
     if(saved.Length==2&&int.TryParse(saved[1],out n)&&n>=0&&n<4){target=saved[0];corner=n;}
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}
   hotWindow=Handle;
   showBound=RegisterBinding(Handle,ShowKey,prefs.OverlayMod,prefs.OverlayFn);
   int showError=showBound?0:Marshal.GetLastWin32Error();
   moveBound=RegisterBinding(Handle,MoveKey,prefs.CornerMod,prefs.CornerFn);
   int moveError=moveBound?0:Marshal.GetLastWin32Error();
   if(test)File.WriteAllText("test-data/bindings.txt",showError+" "+moveError);
   UpdateShortcutHints();

   RefreshDisplay();
  };
  HandleDestroyed+=delegate{
   if(showBound)UnregisterHotKey(hotWindow,ShowKey);
   if(moveBound)UnregisterHotKey(hotWindow,MoveKey);
  };

  pixelTimer.Tick+=delegate{if(hud.Visible)PositionHud(false);};
  hud.VisibleChanged+=delegate{if(!Disposing&&!IsDisposed){SyncPixelTimer();SyncDisplayWatch();}};
  Disposed+=delegate{pixelTimer.Dispose();hud.Dispose();positions.Dispose();hints.Dispose();};
 }
 IntPtr hotWindow;
 string gameDisplay="";
 IntPtr lastHudForeground;
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint processId);
 Screen TargetScreen(){
  var screens=Screen.AllScreens;
  return screens.FirstOrDefault(s=>s.DeviceName==target)??screens.FirstOrDefault(s=>s.DeviceName==gameDisplay)??Screen.FromControl(this);
 }
 void GameDisplay(IntPtr window,bool found){
  var next=!found?"":window==IntPtr.Zero?gameDisplay:Screen.FromHandle(window).DeviceName;
  if(next==gameDisplay)return;
  gameDisplay=next;
  if(hud.Visible)PositionHud(false);
 }
 void CheckHudOrder(){
  if(!hud.Visible||testing)return;
  var foreground=GetForegroundWindow();
  MaintainHudOrder(foreground);
 }
 void MaintainHudOrder(IntPtr foreground){
  if(foreground==IntPtr.Zero||foreground==Handle){lastHudForeground=IntPtr.Zero;return;}
  if(foreground!=lastHudForeground||hud.Behind(foreground)){
   lastHudForeground=foreground;
   hud.RaiseWithoutFocus();
  }
 }
 static Point HudLocation(Rectangle rect,Size size,int index,int margin){
  int dx=Math.Max(0,rect.Width-size.Width),dy=Math.Max(0,rect.Height-size.Height);
  int x=Math.Min(dx/2,margin),y=Math.Min(dy/2,margin);
  return new Point(rect.Left+(index==1||index==2?dx-x:x),rect.Top+(index>1?dy-y:y));
 }
 readonly Timer pixelTimer=new Timer{Interval=120000};
 static readonly Point[] offsets={Point.Empty,new Point(1,-1),new Point(2,0),new Point(1,1),new Point(0,2),new Point(-1,1),new Point(-2,0),new Point(-1,-1),new Point(0,-2)};
 static int ShiftPhase(){return (int)((DateTime.UtcNow.Ticks/TimeSpan.TicksPerMinute/2)%offsets.Length);}
 static Point ShiftWithin(Point anchor,Size size,Rectangle bounds,int phase){
  var delta=offsets[phase];
  return new Point(Math.Max(bounds.Left,Math.Min(bounds.Right-size.Width,anchor.X+delta.X)),
   Math.Max(bounds.Top,Math.Min(bounds.Bottom-size.Height,anchor.Y+delta.Y)));
 }
 void SyncPixelTimer(){pixelTimer.Enabled=prefs.PixelShift&&hud.Visible&&!testing;}
 void PositionHud(bool save){
  var screen=TargetScreen();
  var desired=Hud.Measure(hud.Fields,hud.Compact);
  desired.Width=Math.Min(desired.Width,Math.Max(1,screen.WorkingArea.Width-Px(32)));
  hud.ClientSize=desired;
  var anchor=HudLocation(screen.WorkingArea,hud.Size,corner,Px(16));
  hud.Location=testing?new Point(-25000,-25000):prefs.PixelShift?ShiftWithin(anchor,hud.Size,screen.WorkingArea,ShiftPhase()):anchor;
  if(save&&!testing)try{
   Directory.CreateDirectory(home);File.WriteAllLines(settings,new[]{target,corner.ToString()});
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void ToggleOverlay(){
  autoOpened=false;
  if(hud.Visible){
   hud.Hide();if(!hardwareActive)Sampling(false);
  }else{
   PositionHud(false);hud.Show();hud.RaiseWithoutFocus();if(!running)Sampling(true);
  }
  RefreshDisplay();
 }
 void RefreshDisplay(){
  if(wall!=null&&!wall.IsDisposed)wall.UpdateReadings();
  if(monitor.Visible&&WindowState!=FormWindowState.Minimized)monitor.Invalidate();
  if(hud.IsDisposed)return;
  hud.UpdateSample(points.LastOrDefault(),running);
  CheckHudOrder();
  string t=hud.Visible?"Overlay on":"Overlay";
  if(overlayButton.Text!=t){StyleButton(overlayButton,t,hud.Visible?mint:panel);overlayButton.AccessibleName=hud.Visible?"Overlay on":"Overlay off";}
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
  if(wall!=null&&keyData==FunctionKey(prefs.WallFn)){wall.ToggleSize();return true;}
  if(wall!=null&&keyData==Keys.Escape){if(wall.Expanded)wall.RestoreSize();else wall.Close();return true;}
  if(keyData==FunctionKey(prefs.WallFn)&&monitor.Visible){OpenWall();return true;}
  if(!showBound&&keyData==Combination(prefs.OverlayMod,prefs.OverlayFn)){ToggleOverlay();return true;}
  if(!moveBound&&keyData==Combination(prefs.CornerMod,prefs.CornerFn)){corner=(corner+1)%4;PositionHud(true);return true;}
  return base.ProcessCmdKey(ref msg,keyData);
 }
 protected override void WndProc(ref Message m){
  if(WallFrameMessage(ref m)||TitleMessage(ref m))return;
  if(taskbarCreated!=0&&m.Msg==taskbarCreated)TraceRun("Windows broadcast TaskbarCreated");
  if(m.Msg==0x312){
   if(m.WParam.ToInt32()==DockKey&&launcher!=null){launcher.Toggle();return;}
   if(m.WParam.ToInt32()==ShowKey){ToggleOverlay();return;}
   if(m.WParam.ToInt32()==MoveKey){corner=(corner+1)%4;PositionHud(true);return;}
  }
  if((m.Msg==0x7e||(m.Msg==0x1a&&m.WParam.ToInt64()==47))&&!testing&&!IsDisposed&&IsHandleCreated){
   BeginInvoke((Action)delegate{if(IsDisposed||Disposing)return;if(wall!=null)wall.DisplayChanged();if(hud.Visible)PositionHud(false);if(launcher!=null)launcher.DisplayChanged();});
  }
  base.WndProc(ref m);
 }
 void TestOverlay(){
  if(GetChildAtPoint(new Point(overlayButton.Left-Px(30),overlayButton.Top+Px(10))) is Button||overlayButton.Width!=Px(40))throw new Exception("Overlay label hit area");
  TestUpgrade();
  foreach(var display in Screen.AllScreens){
   var work=display.WorkingArea;
   for(int cornerIndex=0;cornerIndex<4;cornerIndex++){
    var start=HudLocation(work,hud.Size,cornerIndex,16);
    for(int i=0;i<offsets.Length;i++)
     if(!work.Contains(new Rectangle(ShiftWithin(start,hud.Size,work,i),hud.Size)))
      throw new Exception("Overlay outside "+display.DeviceName);
   }
  }
  var bar=new Rectangle(-1920,1040,1920,40);
  var tray=new Rectangle(-240,1040,240,40);
  var stripSize=new Size(310,32);
  var anchor=Strip.Position(bar,tray,stripSize,0);
  for(int phase=0;phase<offsets.Length;phase++){
   var shifted=ShiftWithin(anchor.Location,stripSize,Rectangle.FromLTRB(bar.Left,bar.Top,tray.Left,bar.Bottom),phase);
   var box=new Rectangle(shifted,stripSize);
   if(!bar.Contains(box)||box.IntersectsWith(tray)||Math.Abs(box.X-anchor.X)>2||Math.Abs(box.Y-anchor.Y)>2)throw new Exception("Battery strip shift");
   var area=new Rectangle(-1920,0,1920,1040);
   for(int c=0;c<4;c++){
    var origin=HudLocation(area,hud.Size,c,16);
    if(!area.Contains(new Rectangle(ShiftWithin(origin,hud.Size,area,phase),hud.Size)))throw new Exception("Overlay shift");
   }
  }
  for(int mask=1;mask<1024;mask++){
   var single=Hud.Measure(mask,true);var normal=Hud.Measure(mask,false);
   if(single.Height!=Px(32)||normal.Height>Px(56)||normal.Width>single.Width)throw new Exception("Overlay layout");
  }
  var priorReading=new Reading{Gpu=15,Cpu=1,Ram=14.41};
  var nextReading=new Reading{Gpu=16,Cpu=1.2,Ram=14.42};
  if(!Hud.SameDisplay(priorReading,nextReading,24)||Hud.SameDisplay(priorReading,nextReading,1)||
     Hud.SameDisplay(null,nextReading,1)||Hud.SameDisplay(priorReading,new Reading{Ram=14.5},16))throw new Exception("Overlay change detection");
  var all=Sensors.Read(false,1023);
  foreach(bool compact in new[]{true,false}){
   var size=Hud.Measure(1023,compact);
   using(var image=new Bitmap(size.Width,size.Height)){
    using(var layer=Graphics.FromImage(image))Hud.PaintReadings(layer,size,appliedStyle,all,true,compact,1023);
    image.Save("test-data/all-fields-"+compact+".png");
   }
  }
  using(var image=new Bitmap(260,300)){
   using(var g=Graphics.FromImage(image)){
    g.Clear(bg);int y=5;
    foreach(int dpi in new[]{96,120,144,168,192,240}){
     var size=new Size((int)Math.Round(40*dpi/96d),(int)Math.Round(21*dpi/96d));
     var left=Thumb(size,false);var right=Thumb(size,true);
     if(left.Left!=size.Width-right.Right||left.Top!=size.Height-left.Bottom||right.Top!=size.Width-right.Right)throw new Exception("Switch centring");
     foreach(int index in new[]{0,1,2,3}){
      var area=new Rectangle(-1920,-120,1920,1040);
      var hudSize=new Size(320*dpi/96,100*dpi/96);
      if(!area.Contains(new Rectangle(HudLocation(area,hudSize,index,16*dpi/96),hudSize)))throw new Exception("Overlay bounds");
     }
     g.TranslateTransform(10,y);PaintSwitch(g,size,false,Tint(bg,textInk,28),Color.White);
     g.TranslateTransform(120,0);PaintSwitch(g,size,true,Color.FromArgb(166,51,77),Color.White);
     g.ResetTransform();y+=size.Height+12;
    }
   }
   image.Save("test-data/switch-scales.png");
  }
  using(var probe=new Hud()){
   probe.SetOpacity(100);bool initial=true;
   foreach(int percent in new[]{100,40,94,100}){
    var handle=probe.Handle;
    if(!initial)probe.SetOpacity(percent);
    initial=false;
    uint key,flags;byte alpha;
    if(!Hud.GetLayeredWindowAttributes(handle,out key,out alpha,out flags)||(flags&2)==0||alpha!=(byte)Math.Round(percent*255d/100))
     throw new Exception("Overlay alpha "+percent);
   }
  }
  TestAutoOverlay();
  ToggleOverlay();
  if(!hud.Visible||!hud.TopMost||(WindowStyle(hud.Handle,-20)&HudFlags)!=HudFlags)throw new Exception("Overlay styles");
  using(var game=new Form{FormBorderStyle=FormBorderStyle.None,TopMost=true,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Bounds=hud.Bounds}){
   game.Show();
   if(!hud.Behind(game.Handle))throw new Exception("Borderless overlay test setup");
   var active=GetForegroundWindow();
   lastHudForeground=game.Handle;
   MaintainHudOrder(game.Handle);lastHudForeground=IntPtr.Zero;
   if(hud.Behind(game.Handle)||active!=GetForegroundWindow())throw new Exception("Overlay z-order or activation");
   game.Close();
  }
  using(var bmp=new Bitmap(hud.Width,hud.Height)){hud.DrawToBitmap(bmp,hud.ClientRectangle);bmp.Save("test-data/overlay.png");}
  File.WriteAllText("test-data/shortcuts.txt","Toggle "+showBound+" / position "+moveBound);
  WindowState=FormWindowState.Minimized;
  if(!hud.Visible||!timer.Enabled)throw new Exception("Minimized");
  WindowState=FormWindowState.Normal;
  Switch(false,true);if(!hud.Visible||!timer.Enabled)throw new Exception("Storage with overlay");
  ToggleOverlay();if(hud.Visible||timer.Enabled)throw new Exception("Hide");
  Switch(true,true);Sampling(true);
 }
}
