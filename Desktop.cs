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
 bool hiddenInTray;
 string pref{get{return Path.Combine(home,"minimise-to-tray.flag");}}
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
 static Icon Compass(){
  using(var bitmap=new Bitmap(32,32))
  using(var g=Graphics.FromImage(bitmap))
  using(var pen=new Pen(mint,2.8f))
  using(var fill=new SolidBrush(bg)){
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   g.FillEllipse(fill,1,1,30,30);g.DrawEllipse(pen,2,2,28,28);
   g.FillPolygon(Brushes.White,new[]{new Point(6,19),new Point(24,7),new Point(14,26),new Point(13,19)});
   var handle=bitmap.GetHicon();
   try{using(var icon=Icon.FromHandle(handle))return (Icon)icon.Clone();}finally{DestroyIcon(handle);}
  }
 }
 void SetupDesktop(){
  Place(this,options,781,24,61,38);
  StyleButton(options,"Menu",panel);
  tray.Text="Harekaze";Icon=Compass();tray.Icon=Icon;
  var restore=trayMenu.Items.Add("Restore Harekaze",null,delegate{RestoreWindow();});
  trayMenu.Opening+=delegate{restore.Available=trayMenu.SourceControl!=options;};
  trayMenu.Items.Add("Toggle overlay",null,delegate{ToggleOverlay();});
  trayMenu.Items.Add("Analytics",null,delegate{RestoreWindow();OpenAnalytics();});
  trayMenu.Items.Add(new ToolStripSeparator());
  SetupSessions();SetupPeripherals();
  trayMenu.Items.Add("GPU efficiency…",null,delegate{RestoreWindow();OpenEnergy();});
  trayMenu.Items.Add("Frame test (60 s)…",null,delegate{RestoreWindow();ChooseGame();});
  trayMenu.Items.Add(new ToolStripSeparator());
  SetupLauncher();SetupPreferences();DiagnosticMenu();
  trayMenu.Items.Add(new ToolStripSeparator());
  toTray.Checked=!testing&&File.Exists(pref);
  trayMenu.Items.Add(toTray);
  trayMenu.Items.Add("Exit",null,delegate{TraceRun("Exit selected from menu");Close();});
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
   hiddenInTray=true;TraceRun("Minimised to tray");
   if(!testing)tray.Visible=true;
   Hide();
  };
  FormClosing+=delegate(object sender,FormClosingEventArgs args){
   if(!recording||args.CloseReason!=CloseReason.UserClosing)return;
   args.Cancel=true;RestoreWindow();OpenEnergy();
   insight.Text="Recording in progress. Stop and save the session before exiting.";
  };
  Disposed+=delegate{tray.Visible=false;tray.Dispose();trayMenu.Dispose();Icon.Dispose();};
 }
 void RestoreWindow(){
  if(hiddenInTray)TraceRun("Restored from tray");hiddenInTray=false;Show();WindowState=FormWindowState.Normal;
  tray.Visible=false;if(!testing){Activate();if(running&&!busy)Poll();}
 }
 void TestTray(){
  toTray.Checked=true;WindowState=FormWindowState.Minimized;
  if(!hiddenInTray||Visible)throw new Exception("Tray hide");
  RestoreWindow();if(!Visible||hiddenInTray)throw new Exception("Tray restore");
  File.WriteAllText("test-data/dpi.txt",scale.ToString());
 }
}
