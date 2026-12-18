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
   ClientSize=new Size(Px(320),Px(100));DoubleBuffered=true;BackColor=bg;Opacity=.94;ClipEdges(this,9);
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
   PaintReadings(a.Graphics,ClientSize,appliedStyle,Sample,ActiveSample,Compact);
  }
  public static void PaintReadings(Graphics g,Size size,OverlayStyle style,Reading Sample,bool ActiveSample,bool Compact){
   style.Background(g,size,9);
   var mint=style.Accent;var textInk=style.Ink;
   var r=Sample??new Reading();
   Color amber=style.Light?style.Warning:Color.FromArgb(255,190,105);
   using(var f=new Font("Consolas",Px(14),FontStyle.Bold,GraphicsUnit.Pixel))
   using(var small=new Font("Segoe UI",Px(11),FontStyle.Bold,GraphicsUnit.Pixel))
   using(var brush=new SolidBrush(mint)){
    Action<string,int,int,Color> text=(t,x,y,c)=>OverlayText(g,style,t,f,new Rectangle(Px(x),Px(y),size.Width-Px(x),Px(20)),c,TextFormatFlags.NoPadding);
    if(!style.Glass&&!style.Light)g.FillRectangle(brush,0,0,Px(3),size.Height);
    OverlayText(g,style,"H A R E K A Z E",small,new Rectangle(Px(14),Px(5),Px(155),Px(18)),mint,TextFormatFlags.NoPadding);
    string state=!ActiveSample?"PAUSED":Sample==null?"WAITING":"";
    if(state!="")OverlayText(g,style,state,small,new Rectangle(Px(180),Px(5),Px(128),Px(16)),ActiveSample?mint:amber,TextFormatFlags.Right);
    text("GPU",14,27,amber);text(Value(r.Gpu,"%"),64,27,textInk);
    text(Value(r.Temp," °C"),128,27,textInk);text(Value(r.Watts," W"),226,27,textInk);
    if(Compact)return;
    text("CPU",14,50,mint);text(Value(r.Cpu,"%"),64,50,textInk);
    text("RAM",128,50,mint);text(Value(r.Ram," GiB"),184,50,textInk);
    text("VRAM",14,73,amber);text(Value(r.Vram," GiB"),64,73,textInk);
    text(Value(r.Clock," MHz"),184,73,textInk);
   }
  }
 }
 static void OverlayText(Graphics g,OverlayStyle style,string text,Font font,Rectangle box,Color ink,TextFormatFlags flags){
  if(!style.Light){TextRenderer.DrawText(g,text,font,box,ink,flags);return;}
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
 void SetupOverlay(bool test){
  testing=test;
  var right=AnchorStyles.Top|AnchorStyles.Right;
  Place(this,new UiLabel{Text="Overlay",TextAlign=ContentAlignment.MiddleCenter,UseMnemonic=false},802,20,73,38,right);
  Place(this,overlayButton,879,28,40,21,right);Place(this,positionButton,925,20,40,38,right);
  overlayButton.Tag="toggle";positionButton.Tag="position";positionButton.AccessibleName="Overlay position";
  overlayButton.AccessibleRole=AccessibleRole.CheckButton;
  StyleButton(positionButton,"▼",panel);
  overlayButton.Click+=delegate{ToggleOverlay();};
  positionButton.Click+=delegate{
   while(positions.Items.Count>0)positions.Items[0].Dispose();
   foreach(var screen in Screen.AllScreens){
    var name=screen.DeviceName;
    positions.Items.Add(name.Substring(name.LastIndexOf('\\')+1)+(screen.Primary?"  ·  Primary":"")).Enabled=false;
    for(int j=0;j<4;j++){
     int n=j;
     var item=new ToolStripMenuItem(corners[n]){Checked=name==TargetScreen().DeviceName&&n==corner};
     item.Click+=delegate{target=name;corner=n;PositionHud(true);};
     positions.Items.Add(item);
    }
   }
   positions.Show(positionButton,0,positionButton.Height+Px(5));
  };
  Shown+=delegate{
   if(!test)try{
    if(File.Exists(settings)){
     var saved=File.ReadAllLines(settings);int n;
     if(saved.Length==2&&int.TryParse(saved[1],out n)&&n>=0&&n<4){target=saved[0];corner=n;}
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}
   hotWindow=Handle;
   showBound=RegisterHotKey(Handle,ShowKey,0x4003,(uint)Keys.F10);
   int showError=showBound?0:Marshal.GetLastWin32Error();
   moveBound=RegisterHotKey(Handle,MoveKey,0x4003,(uint)Keys.F11);
   int moveError=moveBound?0:Marshal.GetLastWin32Error();
   if(test)File.WriteAllText("test-data/bindings.txt",showError+" "+moveError);
   hints.SetToolTip(overlayButton,showBound?"Toggle overlay   Ctrl + Alt + F10":"Toggle overlay   (shortcut only in app)");
   hints.SetToolTip(positionButton,moveBound?"Choose screen and corner   Ctrl + Alt + F11 cycles corners":"Choose screen and corner   (shortcut only in app)");
   RefreshDisplay();
  };
  HandleDestroyed+=delegate{
   if(showBound)UnregisterHotKey(hotWindow,ShowKey);
   if(moveBound)UnregisterHotKey(hotWindow,MoveKey);
  };

  Disposed+=delegate{hud.Dispose();positions.Dispose();hints.Dispose();};
 }
 IntPtr hotWindow;
 Screen TargetScreen(){return Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==target)??Screen.FromControl(this);}
 static Point HudLocation(Rectangle rect,Size size,int index,int margin){
  int dx=Math.Max(0,rect.Width-size.Width),dy=Math.Max(0,rect.Height-size.Height);
  int x=Math.Min(dx/2,margin),y=Math.Min(dy/2,margin);
  return new Point(rect.Left+(index==1||index==2?dx-x:x),rect.Top+(index>1?dy-y:y));
 }
 void PositionHud(bool save){
  var screen=TargetScreen();if(save||target=="")target=screen.DeviceName;
  hud.Location=testing?new Point(-25000,-25000):HudLocation(screen.WorkingArea,hud.Size,corner,Px(16));
  if(save&&!testing)try{
   Directory.CreateDirectory(home);File.WriteAllLines(settings,new[]{target,corner.ToString()});
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void ToggleOverlay(){
  autoOpened=false;
  if(hud.Visible){
   hud.Hide();if(!hardwareActive)Sampling(false);
  }else{
   PositionHud(false);hud.Show();if(!running)Sampling(true);
  }
  RefreshDisplay();
 }
 void RefreshDisplay(){
  if(wall!=null&&!wall.IsDisposed)wall.UpdateReadings();
  if(monitor.Visible&&WindowState!=FormWindowState.Minimized)monitor.Invalidate();
  if(hud.IsDisposed)return;
  hud.Sample=points.LastOrDefault();hud.ActiveSample=running;if(hud.Visible)hud.Invalidate();
  string t=hud.Visible?"Overlay on":"Overlay";
  if(overlayButton.Text!=t){StyleButton(overlayButton,t,hud.Visible?mint:panel);overlayButton.AccessibleName=hud.Visible?"Overlay on":"Overlay off";}
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
  if(wall!=null&&keyData==Keys.F11){wall.ToggleSize();return true;}
  if(wall!=null&&keyData==Keys.Escape){if(wall.Expanded)wall.RestoreSize();else wall.Close();return true;}
  if(keyData==Keys.F11&&monitor.Visible){OpenWall();return true;}
  if(!showBound&&keyData==(Keys.Control|Keys.Alt|Keys.F10)){ToggleOverlay();return true;}
  if(!moveBound&&keyData==(Keys.Control|Keys.Alt|Keys.F11)){corner=(corner+1)%4;PositionHud(true);return true;}
  return base.ProcessCmdKey(ref msg,keyData);
 }
 protected override void WndProc(ref Message m){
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
  TestAutoOverlay();
  ToggleOverlay();
  if(!hud.Visible||!hud.TopMost||(WindowStyle(hud.Handle,-20)&HudFlags)!=HudFlags)throw new Exception("Overlay styles");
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
