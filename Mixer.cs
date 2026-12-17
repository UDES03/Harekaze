using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class Harekaze {
 MixerWindow mixer;
 void OpenMixer(){
  if(mixer!=null&&!mixer.IsDisposed){mixer.WindowState=FormWindowState.Normal;mixer.Activate();mixer.Reload();return;}
  mixer=new MixerWindow(this,false);
  if(Visible)mixer.Show(this);else mixer.Show();
 }
 sealed class LevelSlider:Control{
  public int Level;
  public Action<int> Changed;
  public LevelSlider(){DoubleBuffered=true;Cursor=Cursors.Hand;TabStop=true;AccessibleRole=AccessibleRole.Slider;}
  void Set(int n){
   n=Math.Min(100,Math.Max(0,n));if(n==Level)return;
   Changed(n);
  }
  protected override bool IsInputKey(Keys key){return key==Keys.Left||key==Keys.Right||base.IsInputKey(key);}
  protected override void OnKeyDown(KeyEventArgs e){
   if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right)Set(Level+(e.KeyCode==Keys.Left?-2:2));
   base.OnKeyDown(e);
  }
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;OnMouseMove(e);}}
  protected override void OnMouseMove(MouseEventArgs e){
   if(Capture&&e.Button==MouseButtons.Left)Set((int)Math.Round((e.X-Px(8))*100d/(Width-Px(16))));
   base.OnMouseMove(e);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   int y=Height/2,w=Width-Px(16),x=Px(8)+w*Level/100;
   using(var rail=new SolidBrush(Tint(bg,textInk,21)))Card(g,rail,new Rectangle(Px(8),y-Px(2),w,Px(5)),Px(3));
   using(var b=new SolidBrush(mint)){
    Card(g,b,new Rectangle(Px(8),y-Px(2),x-Px(8),Px(5)),Px(3));
    g.FillEllipse(b,x-Px(6),y-Px(6),Px(12),Px(12));
   }
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,textInk,bg);
  }
 }
 sealed class MixerWindow:DialogFrame{
  readonly Harekaze app;
  readonly bool demo;
  readonly Picker outputs=new Picker(),inputs=new Picker();
  readonly Panel rows=new Panel{AutoScroll=true};
  readonly Label message=new UiLabel{AutoEllipsis=true};
  readonly List<object> resources=new List<object>();
  bool loading;
  int line;
  public MixerWindow(Harekaze owner,bool preview){
   app=owner;demo=preview;Text="Harekaze   /   Sound";Font=app.Font;BackColor=bg;ForeColor=textInk;
   ClientSize=new Size(Px(596),Px(526));MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedDialog;StartPosition=FormStartPosition.CenterScreen;
   Place(this,new UiLabel{Text="Sound mixer",Font=new Font("Segoe UI Semibold",18)},20,14,282,45);
   Action<string,int,int,Action> button=(name,x,w,click)=>{
    var b=new SoftButton();app.StyleButton(b,name,panel);Place(this,b,x,18,w,35);b.Click+=delegate{click();};
   };
   button("Refresh",320,94,Reload);
   button("Windows Sound",424,151,delegate{try{Process.Start("ms-settings:sound");}catch{message.Text="Could not open Windows Sound.";}});
   Place(this,new UiLabel{Text="Default output",ForeColor=app.muted},22,84,136,30);
   Place(this,new UiLabel{Text="Default input",ForeColor=app.muted},22,132,136,30);
   Place(this,outputs,170,80,404,34);Place(this,inputs,170,128,404,34);
   outputs.AccessibleName="Default output";inputs.AccessibleName="Default microphone";
   Place(this,rows,20,181,556,286);
   Place(this,message,22,482,552,36);message.ForeColor=app.muted;
   outputs.SelectedIndexChanged+=delegate{SwitchEndpoint(outputs);};
   inputs.SelectedIndexChanged+=delegate{SwitchEndpoint(inputs);};
   Shown+=delegate{Reload();};Disposed+=delegate{ReleaseAll();};
  }
  void ReleaseAll(){
   for(int i=resources.Count-1;i>=0;i--)if(Marshal.IsComObject(resources[i]))Marshal.ReleaseComObject(resources[i]);
   resources.Clear();
  }
  T Hold<T>(T value){resources.Add(value);return value;}
  void SwitchEndpoint(Picker box){
   if(loading||demo||box.SelectedIndex<0||!Visible)return;
   var ids=box.Tag as List<string>;int i=box.SelectedIndex;
   if(ids==null||i>=ids.Count)return;
   bool ok=true;
   try{
    var policy=Hold((IPolicy)New("870af99c-171d-4f9e-af0d-e63df40c2bc9"));
    policy.Default(ids[i],0);policy.Default(ids[i],1);
   }catch{ok=false;}
   Reload();
   if(!ok)message.Text="Switch unavailable. Check your selection in Windows Sound.";
  }
  void AddRow(string name,float level,bool muted,Action<float> volume,Action<bool> mute){
   int y=line++*54;
   var caption=new UiLabel{Text=name,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
   Place(rows,caption,3,y,162,43);
   var value=new UiLabel{TextAlign=ContentAlignment.MiddleCenter};
   Place(rows,value,378,y,61,43);
   var slider=new LevelSlider{Level=(int)Math.Round(level*100),AccessibleName=name+" volume"};
   value.Text=slider.Level+"%";
   Place(rows,slider,168,y+4,207,36);
   slider.Changed=n=>{
    try{volume(n/100f);value.Text=n+"%";slider.Level=n;slider.Invalidate();}
    catch{message.Text="Audio session changed. Refresh the mixer.";}
   };
   var b=new SoftButton();Place(rows,b,445,y+4,87,35);b.AccessibleName=name+" mute";
   Action update=()=>app.StyleButton(b,muted?"Unmute":"Mute",muted?mint:panel);
   update();b.Click+=delegate{
    try{mute(!muted);muted=!muted;update();}catch{message.Text="Audio session changed. Refresh the mixer.";}
   };
  }
  public void Reload(){
   if(loading)return;
   loading=true;rows.SuspendLayout();
   try{
    while(rows.Controls.Count>0)rows.Controls[0].Dispose();
    ReleaseAll();line=0;rows.AutoScrollPosition=Point.Empty;
    foreach(var box in new[]{inputs,outputs}){box.Items.Clear();box.SelectedIndex=-1;box.Tag=null;box.Enabled=false;box.Text="Unavailable";}
    message.Text="Refresh to pick up new apps and device changes.";
    if(demo){
     outputs.Enabled=inputs.Enabled=true;outputs.Text="Headphones";inputs.Text="Desktop microphone";
     foreach(string name in new[]{"Output","Microphone","Game","Voice chat","Browser"})AddRow(name,.8f-line*.12f,line==1,v=>{},m=>{});
     return;
    }
    var devices=Hold((IEndpoints)New("BCDE0395-E52F-467C-8E3D-C4579291692E"));
    IEndpoint playback=null;
    foreach(int flow in new[]{0,1}){
     try{
      var box=flow==0?outputs:inputs;
      IDevices list;devices.List(flow,1,out list);Hold(list);
      uint count;list.Count(out count);
      var ids=new List<string>();
      for(uint i=0;i<count;i++){
       IEndpoint endpoint;list.At(i,out endpoint);Hold(endpoint);
       string id;endpoint.Id(out id);
       var title=Friendly(endpoint);
       if(box.Items.Contains(title))title+=" ("+(i+1)+")";
       ids.Add(id);box.Items.Add(title);
      }
      box.Tag=ids;box.Enabled=ids.Count>0;
      IEndpoint active;devices.Current(flow,1,out active);Hold(active);
      string current;active.Id(out current);box.SelectedIndex=ids.IndexOf(current);
      if(flow==0)playback=active;
      var master=Activate<IMaster>(active);
      float volume;bool mute;master.GetLevel(out volume);master.GetMute(out mute);
      AddRow(flow==0?"Output":"Microphone",volume,mute,v=>master.SetLevel(v,IntPtr.Zero),m=>master.SetMute(m,IntPtr.Zero));

     }catch(Exception){message.Text="Some audio controls are unavailable. Try Windows Sound.";}
    }
    if(playback!=null)try{Sessions(playback);}catch(Exception){message.Text="App volumes unavailable. Windows Sound has more controls.";}
   }catch(Exception){message.Text="Windows audio unavailable. Try Windows Sound.";}
   finally{loading=false;rows.ResumeLayout();}
  }
  public void CheckRows(){
   if(Controls.OfType<Label>().Any(c=>c.Bounds.IntersectsWith(outputs.Bounds)||c.Bounds.IntersectsWith(inputs.Bounds)))throw new Exception("Mixer label overlap");
   if(!demo||line!=5||rows.Controls.OfType<LevelSlider>().Count()!=5)throw new Exception("Mixer layout");
   var fader=rows.Controls.OfType<LevelSlider>().First();
   fader.Changed(57);if(fader.Level!=57)throw new Exception("Mixer volume");
   fader.Changed(80);
   var mute=rows.Controls.OfType<SoftButton>().First();
   mute.PerformClick();if(mute.Text!="Unmute")throw new Exception("Mixer mute");mute.PerformClick();
  }
  void Sessions(IEndpoint active){
   var manager=Activate<ISessions>(active);
   ISessionList list;manager.List(out list);Hold(list);
   int count;list.Count(out count);
   for(int i=0;i<count;i++)try{
    object raw;list.At(i,out raw);Hold(raw);
    var control=(ISession)raw;int state;control.State(out state);if(state==2)continue;
    uint pid;control.Pid(out pid);
    string label="System sounds";
    if(pid!=0)using(var proc=Process.GetProcessById((int)pid))label=proc.ProcessName;
    var audio=(ISimple)raw;float value;bool muted;audio.Get(out value);audio.GetMute(out muted);
    AddRow(label,value,muted,v=>audio.Set(v,IntPtr.Zero),m=>audio.SetMute(m,IntPtr.Zero));
   }catch(Exception){}
  }
  T Activate<T>(IEndpoint device){
   object raw;Guid id=typeof(T).GUID;device.Activate(ref id,23,IntPtr.Zero,out raw);Hold(raw);return (T)raw;
  }
  static object New(string cls){return Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(cls),true));}
  string Friendly(IEndpoint device){
   IProperties props;device.Properties(0,out props);Hold(props);
   var key=new PropertyKey{fmt=new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),id=14};
   Variant v;props.Get(ref key,out v);
   try{return v.type==31?Marshal.PtrToStringUni(v.ptr):"Audio device";}finally{PropVariantClear(ref v);}
  }
 }
 // Core Audio COM slots in Windows SDK order. Reserved declarations are never called.
 [StructLayout(LayoutKind.Sequential)]struct PropertyKey{public Guid fmt;public uint id;}
 [StructLayout(LayoutKind.Explicit,Size=24)]struct Variant{[FieldOffset(0)]public ushort type;[FieldOffset(8)]public IntPtr ptr;}
 [DllImport("ole32.dll")]static extern int PropVariantClear(ref Variant value);
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IEndpoints{void List(int flow,uint mask,out IDevices devices);void Current(int flow,int role,out IEndpoint device);}
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDevices{void Count(out uint count);void At(uint index,out IEndpoint device);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IEndpoint{
  void Activate(ref Guid iid,uint context,IntPtr args,[MarshalAs(UnmanagedType.IUnknown)]out object result);
  void Properties(uint mode,out IProperties store);
  void Id([MarshalAs(UnmanagedType.LPWStr)]out string id);
 }
 [ComImport,Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IProperties{void Skip0();void Skip1();void Get(ref PropertyKey key,out Variant value);}
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IMaster{
  void Register();void Unregister();void Count();void SetDb();
  void SetLevel(float scalar,IntPtr context);void GetDb();void GetLevel(out float scalar);
  void SetChannel();void SetChannelScalar();void GetChannel();void GetChannelScalar();
  void SetMute([MarshalAs(UnmanagedType.Bool)]bool v,IntPtr context);void GetMute([MarshalAs(UnmanagedType.Bool)]out bool value);
 }
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ISessions{void GetSession();void SimpleVolume();void List(out ISessionList list);}
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ISessionList{void Count(out int value);void At(int index,[MarshalAs(UnmanagedType.IUnknown)]out object session);}
 [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ISession{
  void State(out int state);void GetName();void SetName();void GetIcon();void SetIcon();void GetGroup();void SetGroup();
  void Register();void Unregister();void Identifier();void InstanceIdentifier();void Pid(out uint pid);
 }
 [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ISimple{
  void Set(float value,IntPtr context);void Get(out float value);
  void SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,IntPtr context);void GetMute([MarshalAs(UnmanagedType.Bool)]out bool muted);
 }
 // Optional Windows policy interface. Fall back to the system settings if unavailable.
 [ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IPolicy{
  void MixFormat();void DeviceFormat();void ResetFormat();void SetFormat();void Period();void SetPeriod();
  void ShareMode();void SetMode();void Property();void SetProperty();
  void Default([MarshalAs(UnmanagedType.LPWStr)]string endpoint,int role);
 }
 void TestMixer(){
  using(var preview=new MixerWindow(this,true)){
   preview.StartPosition=FormStartPosition.Manual;preview.Location=new Point(-30000,-30000);preview.ShowInTaskbar=false;
   preview.Show(this);preview.Reload();preview.CheckRows();
   using(var img=new Bitmap(preview.Width,preview.Height)){preview.DrawToBitmap(img,new Rectangle(Point.Empty,img.Size));img.Save("test-data/audio.png");}
  }
 }
}
