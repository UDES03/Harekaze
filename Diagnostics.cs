using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

partial class Harekaze {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]
 static extern int RegisterWindowMessage(string name);
 static readonly int taskbarCreated=RegisterWindowMessage("TaskbarCreated");
 static Journal diagnostics;
 sealed class Journal {
  readonly string folder;
  string file;
  public bool Interrupted;
  public bool Unavailable;
  public Journal(string dir){folder=dir;}
  string[] Files(){
   return Directory.GetFiles(folder,"run-*.txt").Where(p=>System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(p),@"^run-\d{8}-\d{6}-\d{7}-[a-f0-9]{32}\.txt$")).OrderByDescending(x=>x,StringComparer.Ordinal).ToArray();
  }
  public void Begin(){
   try{
    Directory.CreateDirectory(folder);
    var runs=Files();
    if(runs.Length>0)Interrupted=!(File.ReadLines(runs[0]).LastOrDefault()??"").Contains("Normal exit");
    file=Path.Combine(folder,"run-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff",System.Globalization.CultureInfo.InvariantCulture)+"-"+Guid.NewGuid().ToString("N")+".txt");
    Note("Harekaze "+DisplayVersion+" started");
    if(Interrupted)Note("Previous run has no normal exit record. Cause unknown.");
    if(!Unavailable)foreach(var old in runs.Skip(9))File.Delete(old);

   }catch(Exception){Unavailable=true;}
  }
  public void Note(string value){
   if(file==null)return;
   lock(this)try{
    var info=new FileInfo(file);
    if(info.Exists&&info.Length>65536){
     var tail=File.ReadAllText(file);
     File.WriteAllText(file,"Earlier entries trimmed"+Environment.NewLine+tail.Substring(Math.Max(0,tail.Length-32768)));
    }
    File.AppendAllText(file,DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz")+"  "+value+Environment.NewLine);
   }catch(Exception){Unavailable=true;}
  }
  public void Error(string context,Exception ex){
   try{
    var detail=new StringBuilder(context);
    for(int i=0;i<3&&ex!=null;i++,ex=ex.InnerException){
     detail.AppendFormat("  {0} (0x{1:X8})",ex.GetType().FullName,ex.HResult);
     var frames=new StackTrace(ex,false).GetFrames();
     if(frames!=null)foreach(var frame in frames.Take(15)){
      var method=frame.GetMethod();
      if(method!=null&&method.DeclaringType!=null)detail.AppendLine().Append("    "+method.DeclaringType.FullName+"."+method.Name);
     }
    }
    Note(detail.ToString());
   }catch(Exception){Note(context);}
  }
  public string Report(){
   try{
    return (Unavailable?"Some entries could not be saved.\r\n":"")+string.Join("\r\n",Files().Take(10).Select(p=>File.ReadAllText(p)));
   }catch(Exception){return "Local diagnostics unavailable.";}
  }
 }
 static void TraceRun(string message){if(diagnostics!=null)diagnostics.Note(message);}
 static void StartDiagnostics(){
  diagnostics=new Journal(Path.Combine(home,"Diagnostics"));
  diagnostics.Begin();
  AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e){
   diagnostics.Error("Unhandled exception. Terminating = "+e.IsTerminating,e.ExceptionObject as Exception);
  };
  Application.ThreadException+=delegate(object sender,System.Threading.ThreadExceptionEventArgs e){
   diagnostics.Error("UI exception",e.Exception);
   if(MessageBox.Show(UiStrings.Get("Harekaze encountered an error. Some features may have stopped working.\n\nClose Harekaze now? Choose No to continue and review Menu > Diagnostics."),"Harekaze",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)==DialogResult.Yes)Application.Exit();
  };
 }
 void DiagnosticMenu(){
  var button=trayMenu.Items.Add(diagnostics!=null&&diagnostics.Interrupted?"Diagnostics (unexpected stop)":"Diagnostics");
  button.Click+=delegate{
   RestoreWindow();
   using(var view=new DialogFrame{Text="Harekaze   /   Diagnostics",StartPosition=FormStartPosition.CenterParent,ClientSize=new System.Drawing.Size(Px(760),Px(480)),BackColor=bg,ForeColor=textInk,Font=Font}){
    var log=new TextBox{ReadOnly=true,Multiline=true,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Both,WordWrap=false,BackColor=panel,ForeColor=textInk,MaxLength=0,Text=diagnostics==null?"Test session":diagnostics.Report()};
    Place(view,log,16,16,728,380,AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top|AnchorStyles.Bottom);
    Place(view,new UiLabel{Text="Latest runs first. Reports stay on this PC unless you share them."},16,421,550,44,AnchorStyles.Bottom|AnchorStyles.Left);
    var copy=new SoftButton();StyleButton(copy,"Copy report",mint);Place(view,copy,590,412,154,44,AnchorStyles.Right|AnchorStyles.Bottom);
    copy.Click+=delegate{try{Clipboard.SetText(log.Text);copy.Text="Copied";}catch(Exception){copy.Text="Retry copy";}};
    view.MinimumSize=view.Size;view.ShowDialog(this);
   }
  };
  if(testing)return;
  var clock=Stopwatch.StartNew();
  var beat=new Timer{Interval=5000};
  beat.Tick+=delegate{
   if(clock.Elapsed.TotalSeconds>=15)TraceRun("UI timer gap of "+(long)clock.Elapsed.TotalSeconds+" seconds (possible sleep or stall)");
   clock.Restart();
  };
  Shown+=delegate{clock.Restart();beat.Start();TraceRun("Dashboard ready");};
  Disposed+=delegate{beat.Dispose();};
  FormClosed+=delegate(object sender,FormClosedEventArgs e){TraceRun("Window closed ("+e.CloseReason+")");};
 }
 static void TestJournal(){
  string dir=Path.Combine(home,"diagnostic-test");
  var first=new Journal(dir);first.Begin();
  try{throw new InvalidOperationException("private test message");}catch(Exception ex){first.Error("UI exception",ex);}
  var second=new Journal(dir);second.Begin();
  var report=second.Report();
  if(!second.Interrupted||!report.Contains("InvalidOperationException")||!report.Contains("TestJournal")||report.Contains("private test message"))throw new Exception("Diagnostic capture");
  for(int i=0;i<11;i++){
   second.Note("Normal exit");System.Threading.Thread.Sleep(16);
   second=new Journal(dir);second.Begin();
   if(second.Interrupted||second.Unavailable)throw new Exception("Exit classification");
  }
  if(Directory.GetFiles(dir).Length!=10)throw new Exception("Diagnostic retention");
 }
}
