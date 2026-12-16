using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
partial class Harekaze {
 readonly Dictionary<string,NotifyIcon> nativePins=new Dictionary<string,NotifyIcon>();
 readonly Dictionary<string,string> pinSignatures=new Dictionary<string,string>();
 NumericUpDown gapControl;
 Label gapCaption;
 static Icon NumberIcon(int percent,Color stripe,bool low){
  int n=Math.Max(16,SystemInformation.SmallIconSize.Width);
  using(var bitmap=new Bitmap(n,n))
  using(var g=Graphics.FromImage(bitmap))
  using(var ink=new SolidBrush(low?Color.FromArgb(255,205,122):Color.White))
  using(var baseFill=new SolidBrush(Color.FromArgb(14,22,35)))
  using(var accent=new SolidBrush(stripe))
  using(var shape=new GraphicsPath()){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   Card(g,baseFill,new Rectangle(0,0,n,n),Math.Max(2,n/6));
   string number=percent<0?"–":percent.ToString();
   shape.AddString(number,FontFamily.GenericSansSerif,(int)FontStyle.Bold,32,Point.Empty,StringFormat.GenericTypographic);
   var rect=shape.GetBounds();
   int bar=Math.Max(2,n/7);
   float height=percent<0?2:n-bar-3;
   float width=Math.Min(n-2,rect.Width*height/rect.Height);
   float sx=width/rect.Width,sy=height/rect.Height;
   using(var transform=new Matrix(sx,0,0,sy,(n-width)/2-rect.Left*sx,(n-bar-height)/2-rect.Top*sy)){
    shape.Transform(transform);g.FillPath(ink,shape);
   }
   g.FillRectangle(accent,2,n-bar,n-4,bar);
   var ptr=bitmap.GetHicon();
   try{using(var icon=Icon.FromHandle(ptr))return (Icon)icon.Clone();}finally{DestroyIcon(ptr);}
  }
 }
 void DropPin(string key){
  var slot=nativePins[key];slot.Visible=false;var old=slot.Icon;
  slot.Dispose();if(old!=null)old.Dispose();nativePins.Remove(key);pinSignatures.Remove(key);
 }
 void UpdateNative(){
  foreach(var key in nativePins.Keys.ToArray())if(prefs.NamedStrip||!pins.Contains(key))DropPin(key);
  if(prefs.NamedStrip)return;
  Color[] colors={mint,Color.FromArgb(182,150,255),Color.FromArgb(87,232,168),Color.Coral,Color.Gold,Color.SkyBlue};
  for(int i=0;i<pins.Count;i++){
   string key=pins[i];
   int percent=devices.ContainsKey(key)?devices[key].Level:-1;
   bool low=threshold>0&&percent>=0&&percent<=threshold;
   var stripe=colors[i%colors.Length];
   string signature=percent+"|"+stripe.ToArgb()+"|"+low;
   NotifyIcon slot;
   if(!nativePins.TryGetValue(key,out slot)){
    slot=new NotifyIcon();
    slot.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left){RestoreWindow();OpenPeripherals();RenderDevices(key);}};
    slot.ContextMenuStrip=trayMenu;
    nativePins.Add(key,slot);
   }
   var name=PinName(key);if(name.Length>38)name=name.Substring(0,38);
   var tip=name+"  ·  "+(percent<0?"No live reading":percent+"%");
   if(slot.Text!=tip)slot.Text=tip;
   if(!pinSignatures.ContainsKey(key)||pinSignatures[key]!=signature){
    var next=NumberIcon(percent,stripe,low);var previous=slot.Icon;
    slot.Icon=next;if(previous!=null)previous.Dispose();
    pinSignatures[key]=signature;
   }
   if(!testing&&!slot.Visible)slot.Visible=true;
  }
 }
 void TestNative(){
  const string key="VID_0B05&PID_0000";
  pins.Add(key);UpdateNative();
  var before=nativePins[key].Icon;UpdateNative();
  if(!Object.ReferenceEquals(before,nativePins[key].Icon)||!nativePins[key].Text.Contains("37%"))throw new Exception("Native icon cache");
  prefs.NamedStrip=true;UpdateNative();if(nativePins.Count!=0)throw new Exception("Strip transition");
  prefs.NamedStrip=false;pins.Clear();
  using(var icon=NumberIcon(100,Color.MediumPurple,false))if(icon.Width<16)throw new Exception("Icon size");
 }
 bool autoOpened,gamePresent;
 void SyncGameOverlay(bool found){
  bool now=prefs.AutoOverlay&&found;
  if(now==gamePresent)return;
  gamePresent=now;
  if(now){
   if(!hud.Visible){ToggleOverlay();autoOpened=true;}
  }else{
   if(autoOpened&&hud.Visible)ToggleOverlay();
   autoOpened=false;
  }
 }
 void UpdateGameWatch(){
  if(testing||closingSession)return;
  watchGeneration++;
  if(!prefs.AutoOverlay)SyncGameOverlay(false);
  sessionTimer.Enabled=book.Enabled||prefs.AutoOverlay;
  if(sessionTimer.Enabled)DetectGames();
 }
 void TestAutoOverlay(){
  prefs.AutoOverlay=true;
  int count=book.History.Count;
  SyncGameOverlay(true);
  if(!hud.Visible||!autoOpened)throw new Exception("Auto overlay start");
  ToggleOverlay();SyncGameOverlay(true);
  if(hud.Visible)throw new Exception("Manual hide override");
  SyncGameOverlay(false);SyncGameOverlay(true);SyncGameOverlay(false);
  if(hud.Visible||book.History.Count!=count)throw new Exception("Auto overlay end");
  ToggleOverlay();SyncGameOverlay(true);SyncGameOverlay(false);
  if(!hud.Visible)throw new Exception("Manual ownership");
  ToggleOverlay();prefs.AutoOverlay=false;
 }
}
