using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class Harekaze {
 [DllImport("user32.dll")]static extern uint GetDpiForSystem();
 static readonly float scale=GetDpiForSystem()/96f;
 static int Px(int x){return (int)Math.Round(x*scale);}
 NotifyIcon tray=new NotifyIcon();
 ContextMenuStrip trayMenu=new ContextMenuStrip();
 ToolStripMenuItem toTray=new ToolStripMenuItem("Minimise to tray"){CheckOnClick=true};
 Button options=new SoftButton();
 bool hiddenInTray,explicitExit;
 void HideDashboard(){
  hiddenInTray=true;TraceRun("Minimised to tray");
  if(!testing)tray.Visible=true;
  Hide();
 }
 class CloseChoice:DialogFrame {
  public CheckBox remember=new UiCheck{Text="Don't ask again"};
  public CloseChoice(Harekaze app){
   Text="Harekaze";BackColor=bg;ForeColor=textInk;Font=app.Font;
   ClientSize=new Size(Px(470),Px(207));StartPosition=FormStartPosition.CenterParent;
   FormBorderStyle=FormBorderStyle.FixedDialog;ShowInTaskbar=false;MinimizeBox=MaximizeBox=false;
   Place(this,new UiLabel{Text="Close Harekaze?",Font=new Font("Segoe UI Semibold",16)},22,16,420,40);
   Place(this,new UiLabel{Text="Minimise to keep the dock and monitoring running.",ForeColor=app.muted},23,63,430,34);
   Place(this,remember,23,99,320,30);
   var cancel=new SoftButton{DialogResult=DialogResult.Cancel};
   var quit=new SoftButton{DialogResult=DialogResult.No};
   var hide=new SoftButton{DialogResult=DialogResult.Yes};
   app.StyleButton(cancel,"Cancel",panel);app.StyleButton(quit,"Exit",panel);app.StyleButton(hide,"Minimise to tray",mint);
   Place(this,cancel,22,146,111,40);Place(this,quit,144,146,106,40);Place(this,hide,261,146,187,40);
   CancelButton=cancel;AcceptButton=hide;
  }
 }
 void ClosingDashboard(object sender,FormClosingEventArgs args){
  if(args.CloseReason!=CloseReason.UserClosing||args.Cancel)return;
  int action=explicitExit?2:prefs.CloseAction;
  bool remember=false;
  if(action==0&&!testing){
   using(var dialog=new CloseChoice(this)){
    var choice=dialog.ShowDialog(this);
    if(choice!=DialogResult.Yes&&choice!=DialogResult.No){args.Cancel=true;return;}
    action=choice==DialogResult.Yes?1:2;
    remember=dialog.remember.Checked;
   }
  }

  if(remember){
   prefs.CloseAction=action;
   try{WritePrefs(prefs);}catch(Exception){prefs.CloseAction=0;MessageBox.Show(this,UiStrings.Get("Could not save your close preference. Harekaze will ask again."));}
  }
  if(action==1){args.Cancel=true;HideDashboard();}
 }
 string pref{get{return Path.Combine(home,"minimise-to-tray.flag");}}
 static Icon Compass(int size){
  using(var stream=typeof(Harekaze).Assembly.GetManifestResourceStream("Harekaze.ico"))
   return new Icon(stream,size,size);
 }
 void SetupDesktop(Preferences initial){
  Place(this,options,897,14,83,36,AnchorStyles.Top|AnchorStyles.Right);options.Tag="menu";
  StyleButton(options,"Menu",panel);
  var windowIcon=Compass(Px(32));var trayIcon=Compass(Px(16));
  tray.Text="Harekaze";Icon=windowIcon;tray.Icon=trayIcon;
  var restore=trayMenu.Items.Add("Restore Harekaze",null,delegate{RestoreWindow();});
  trayMenu.Opening+=delegate{restore.Available=trayMenu.SourceControl!=options;};
  trayMenu.Items.Add("Toggle overlay",null,delegate{ToggleOverlay();});

  trayMenu.Items.Add(new ToolStripSeparator());
  trayMenu.Items.Add("Sound mixer",null,delegate{OpenMixer();});
  trayMenu.Items.Add("Activity",null,delegate{RestoreWindow();OpenAnalytics();});
  SetupSessions();SetupPeripherals();

  trayMenu.Items.Add(new ToolStripSeparator());
  SetupLauncher();SetupPreferences(initial);DiagnosticMenu();
  trayMenu.Items.Add(new ToolStripSeparator());
  toTray.Checked=!testing&&File.Exists(pref);
  trayMenu.Items.Add(toTray);
  trayMenu.Items.Add("Exit",null,delegate{TraceRun("Exit selected from menu");explicitExit=true;try{Close();}finally{explicitExit=false;}});
  options.Click+=delegate{
   restore.Available=false;trayMenu.PerformLayout();
   trayMenu.Show(options,options.Width-trayMenu.GetPreferredSize(Size.Empty).Width,options.Height+Px(5));
  };
  tray.ContextMenuStrip=trayMenu;
  tray.DoubleClick+=delegate{RestoreWindow();};
  toTray.Click+=delegate{
   if(!testing)try{
    Directory.CreateDirectory(home);
    if(toTray.Checked)File.WriteAllText(pref,"enabled");else File.Delete(pref);
   }catch(Exception e){MessageBox.Show(e.Message);}
   if(!toTray.Checked&&hiddenInTray)RestoreWindow();
  };
  Resize+=delegate{
   if(WindowState!=FormWindowState.Minimized||!toTray.Checked||hiddenInTray)return;
   HideDashboard();
  };
  FormClosing+=ClosingDashboard;
  // Form.Close may already have cleared Form.Icon when Disposed runs.
  EventHandler cleanup=null;
  cleanup=delegate{
   Disposed-=cleanup;
   tray.Visible=false;tray.Dispose();trayMenu.Dispose();
   trayIcon.Dispose();windowIcon.Dispose();
  };
  Disposed+=cleanup;
 }
 void RestoreWindow(){
  if(wall!=null)wall.Close();
  if(hiddenInTray)TraceRun("Restored from tray");hiddenInTray=false;Show();WindowState=FormWindowState.Normal;
  tray.Visible=false;if(!testing){Activate();if(running&&!busy)Poll();}
 }
 void TestTray(){
  TestTitleBar();
  Intro.Check(this);
  var originalStart=prefs.StartMinimised;
  prefs.StartMinimised=false;toTray.Checked=true;
  if(StartupMode(false)!=LaunchMode.Dashboard||StartupMode(true)!=LaunchMode.Tray)throw new Exception("Normal startup");
  prefs.StartMinimised=true;
  if(StartupMode(false)!=LaunchMode.Tray)throw new Exception("Start in tray");
  toTray.Checked=false;
  if(StartupMode(false)!=LaunchMode.Taskbar||StartupMode(true)!=LaunchMode.Tray)throw new Exception("Start on taskbar");
  prefs.StartMinimised=originalStart;
  foreach(bool trayMode in new[]{false,true}){
   using(var probe=new Harekaze(true)){
    probe.ShowInTaskbar=false;probe.StartPosition=FormStartPosition.Manual;probe.Location=new Point(-29000,-29000);
    probe.prefs.StartMinimised=true;probe.toTray.Checked=trayMode;
    probe.ConfigureStartup(false);probe.Show();Application.DoEvents();
    if(trayMode?(!probe.hiddenInTray||probe.Visible):(!probe.Visible||probe.WindowState!=FormWindowState.Minimized))
     throw new Exception("Minimised launch "+trayMode);
    probe.RestoreWindow();
    if(!probe.Visible||probe.hiddenInTray||probe.WindowState!=FormWindowState.Normal)throw new Exception("Minimised launch restore");
   }
  }
  toTray.Checked=true;minimiseKey.PerformClick();
  if(!hiddenInTray||Visible||timer.Enabled)throw new Exception("Tray hide");
  RestoreWindow();if(!Visible||hiddenInTray||!timer.Enabled)throw new Exception("Tray restore");
  using(var dialog=new CloseChoice(this)){
   dialog.StartPosition=FormStartPosition.Manual;dialog.Location=new Point(-30000,-30000);dialog.Show(this);
   using(var img=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(img,new Rectangle(Point.Empty,img.Size));img.Save("test-data/close.png");}
  }
  int saved=prefs.CloseAction;prefs.CloseAction=1;toTray.Checked=false;
  var close=new FormClosingEventArgs(CloseReason.UserClosing,false);ClosingDashboard(this,close);
  if(!close.Cancel||!hiddenInTray||Visible)throw new Exception("Tray close");
  RestoreWindow();explicitExit=true;
  close=new FormClosingEventArgs(CloseReason.UserClosing,false);ClosingDashboard(this,close);explicitExit=false;
  if(close.Cancel)throw new Exception("Explicit exit");
  prefs.CloseAction=saved;toTray.Checked=true;
  File.WriteAllText("test-data/dpi.txt",scale.ToString());
 }
}
