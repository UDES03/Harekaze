using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Security.Principal;

partial class Harekaze {
 static string InstanceName(string suffix){
  using(var identity=WindowsIdentity.GetCurrent())return @"Local\Harekaze_"+identity.User.Value+"_"+suffix;
 }
 enum LaunchMode{Dashboard,Taskbar,Tray}
 LaunchMode StartupMode(bool trayArgument){
  if(trayArgument)return LaunchMode.Tray;
  if(!prefs.StartMinimised)return LaunchMode.Dashboard;
  return toTray.Checked?LaunchMode.Tray:LaunchMode.Taskbar;
 }
 void ConfigureStartup(bool trayArgument){
  var mode=StartupMode(trayArgument);
  if(mode==LaunchMode.Taskbar)WindowState=FormWindowState.Minimized;
  if(mode==LaunchMode.Tray){
   Opacity=0;
   Shown+=delegate{
    hiddenInTray=true;
    if(!testing)tray.Visible=true;
    Hide();TraceRun("Started in tray");Opacity=1;
   };
  }
 }
 static void Launch(){
  bool first;
  using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,InstanceName("activate"),out first)){
   if(!first){signal.Set();return;}

   try{Backup.Start();}catch(Exception e){UiStrings.Active=ReadPrefs().Language;if(Backup.Recovering){MessageBox.Show(UiStrings.Get("Settings recovery could not finish. Close any programs locking settings files and reopen Harekaze.")+"\n"+e.Message,"Harekaze");return;}
    MessageBox.Show(UiStrings.Get("Settings restore failed. Check Settings > Backup before trying again.")+"\n"+e.Message,"Harekaze");}
   StartDiagnostics();
   bool trayLaunch=Array.IndexOf(Environment.GetCommandLineArgs(),"--tray")>=0;
   var settings=ReadPrefs();
   using(var boot=Intro.Boot.Enabled(settings,trayLaunch)?new Intro.Boot(settings):null)
   using(var app=new Harekaze(false,settings)){
    app.ConfigureStartup(trayLaunch);
    if(boot!=null)boot.Attach(app);
    if(app.StartupMode(trayLaunch)==LaunchMode.Dashboard){
     app.Shown+=delegate{
      app.BeginInvoke((Action)delegate{
       if(app.IsDisposed||!app.Visible||app.WindowState==FormWindowState.Minimized)return;
       app.BringToFront();app.Activate();
       TraceRun("Dashboard visible, foreground="+(GetForegroundWindow()==app.Handle)+", intro="+(boot==null?"off":boot.Painted?"handoff":"dashboard"));
      });
     };
    }
    var context=new WindowsFormsSynchronizationContext();
    var waiter=ThreadPool.RegisterWaitForSingleObject(signal,delegate(object state,bool timeout){
     try{context.Post(delegate{
      if(app.IsDisposed||app.Disposing)return;
      TraceRun("Second launch requested activation");
      if(!app.Visible||app.WindowState==FormWindowState.Minimized)app.RestoreWindow();
      else app.Activate();
      foreach(Form f in app.OwnedForms)if(f.Modal){f.Activate();break;}
     },null);}catch(InvalidOperationException){}
    },null,Timeout.Infinite,false);
    try{Application.Run(app);}
    finally{waiter.Unregister(null);Sensors.Disconnect();}
   }
   TraceRun("Normal exit");
  }
 }
 static void SignalTest(string suffix){
  bool first;
  using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,InstanceName(suffix),out first)){
   if(first)Environment.ExitCode=1;else signal.Set();
  }
 }
 void TestReliability(){TestJournal();
  string id=Guid.NewGuid().ToString("N");
  using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,InstanceName(id)))
  using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--signal-test "+id){UseShellExecute=false,CreateNoWindow=true})){
   if(!signal.WaitOne(8000)||!child.WaitForExit(8000)||child.ExitCode!=0)throw new Exception("Second launch signal");
  }
  string previous=home;
  var saved=book;
  try{
   home=Path.Combine(previous,"Recovery");book=new SessionBook();
   book.Extras.Add("first");SaveBook();book.Extras.Add("second");SaveBook();
   File.WriteAllText(bookPath,"<bad");LoadBook();
   if(bookLocked||book.Extras.Count!=1||book.Extras[0]!="first")throw new Exception("Session backup");
   SaveBook();LoadBook();
   if(bookLocked||book.Extras.Count!=1||!File.Exists(bookPath+".bak"))throw new Exception("Recovered save");
   File.WriteAllText(bookPath,"<bad");File.WriteAllText(bookPath+".bak","<bad");LoadBook();SaveBook();
   if(!bookLocked||File.ReadAllText(bookPath)!="<bad")throw new Exception("Preserve damaged history");
  }finally{home=previous;book=saved;bookLocked=false;fromBackup=false;sessionNotice="";}
 }
}
