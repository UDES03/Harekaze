using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;

partial class Harekaze {
 static class Backup {
  // Version 1 uses fixed slots. No file path comes from an imported file.
  static readonly string[] slots={@"Preferences\display.xml","dock.txt","overlay.txt",
   @"Peripherals\preferences.txt",@"Peripherals\taskbar.txt",@"Network\Health\mode.txt",
   @"Sessions\rate.txt","minimise-to-tray.flag","manual-storage.flag"};
  const int Limit=256*1024;
  public static string Folder{get{return Path.Combine(home,"Backups");}}
  static string Pending{get{return Path.Combine(Folder,"pending.bin");}}
  static string Journal{get{return Path.Combine(Folder,"rollback.bin");}}
  public static bool Queued{get{return File.Exists(Pending);}}
  static byte[] Read(string file,int limit){
   using(var f=File.OpenRead(file)){
    if(f.Length>limit)throw new InvalidDataException("Settings file is too large.");
    using(var reader=new BinaryReader(f))return reader.ReadBytes((int)f.Length);
   }
  }
  static void Put(string path,byte[] data){
   if(data==null){if(File.Exists(path))File.Delete(path);return;}
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    File.WriteAllBytes(temp,data);
    if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
   }finally{if(File.Exists(temp))File.Delete(temp);}
  }
  static byte[][] Capture(){
   var values=slots.Select(s=>Path.Combine(home,s)).Select(p=>File.Exists(p)?Read(p,Limit):null).ToArray();
   using(var stream=new MemoryStream()){
    prefsXml.Serialize(stream,ReadPrefs());
    values[0]=stream.ToArray();
   }
   return values;
  }
  static byte[] Pack(byte[][] values){
   using(var s=new MemoryStream())using(var w=new BinaryWriter(s))using(var hash=SHA256.Create()){
    w.Write(0x014B5A48);
    foreach(var data in values){w.Write(data==null?-1:data.Length);if(data!=null)w.Write(data);}
    w.Write(hash.ComputeHash(s.ToArray()));
    return s.ToArray();
   }
  }
  static byte[][] Load(string path){
   var bytes=Read(path,Limit*slots.Length+128);
   int length=bytes.Length-32;
   using(var hash=SHA256.Create())
    if(length<4||!hash.ComputeHash(bytes,0,length).SequenceEqual(bytes.Skip(length)))
     throw new InvalidDataException("This backup is incomplete or damaged.");
   var values=new byte[slots.Length][];
   using(var s=new MemoryStream(bytes,0,length))using(var r=new BinaryReader(s)){
    if(r.ReadInt32()!=0x014B5A48)throw new InvalidDataException("Unsupported backup version.");
    for(int i=0;i<slots.Length;i++){
     int size=r.ReadInt32();
     if(size==-1&&i>0)continue;
     if(size<0||size>Limit||size>s.Length-s.Position)throw new InvalidDataException("Invalid settings data.");
     values[i]=r.ReadBytes(size);
    }
    if(s.Position!=s.Length)throw new InvalidDataException("Unexpected backup data.");
   }
   using(var input=new MemoryStream(values[0]))
   using(var xml=System.Xml.XmlReader.Create(input,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null})){
    var p=(Preferences)prefsXml.Deserialize(xml);
    if(p==null)throw new InvalidDataException("Missing display settings.");
    p.Validate();
    using(var clean=new MemoryStream()){prefsXml.Serialize(clean,p);values[0]=clean.ToArray();}
   }
   return values;
  }
  static void Apply(byte[][] values){
   for(int i=0;i<slots.Length;i++)Put(Path.Combine(home,slots[i]),values[i]);
   Put(ConfigPath+".bak",values[0]);
  }
  static void Undo(){
   Apply(Load(Journal));
   File.Delete(Pending);File.Delete(Journal);
  }
  public static bool Recovering{get{return File.Exists(Journal);}}
  public static void Start(){
   if(Recovering){Undo();return;}
   if(!Queued)return;
   var incoming=Load(Pending);
   byte[] before=Pack(Capture());
   Put(Path.Combine(Folder,"Before-restore-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".harekaze"),before);
   Put(Journal,before);
   try{Apply(incoming);File.Delete(Pending);File.Delete(Journal);}
   catch{Undo();throw;}
  }
  const string Filter="Harekaze settings (*.harekaze)|*.harekaze";
  public static void Export(Form owner){
   try{
    using(var d=new SaveFileDialog{Filter=UiStrings.Get(Filter),DefaultExt="harekaze",FileName="Harekaze-"+DateTime.Now.ToString("yyyy-MM-dd-HHmmss")+".harekaze"}){
     if(d.ShowDialog(owner)!=DialogResult.OK)return;
     if(!d.FileName.EndsWith(".harekaze",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Use the .harekaze extension.");
     Put(d.FileName,Pack(Capture()));
     MessageBox.Show(owner,UiStrings.Get("Saved settings backed up."),"Harekaze");
    }
   }catch(Exception ex){MessageBox.Show(owner,UiStrings.Get(ex.Message),UiStrings.Get("Backup failed"));}
  }
  public static void Restore(Form owner){
   try{
    if(Queued){File.Delete(Pending);return;}
    using(var d=new OpenFileDialog{Filter=UiStrings.Get(Filter)}){
     if(Directory.Exists(Folder))d.InitialDirectory=Folder;
     if(d.ShowDialog(owner)!=DialogResult.OK)return;
     var values=Load(d.FileName);
     if(MessageBox.Show(owner,string.Format(UiStrings.Get("Restore {0} on the next launch?\n\nOnly use your own trusted backups. Dock shortcuts can open programs and websites. Your current settings will be backed up first.\n\nThis closes Settings and discards unsaved edits. Use Menu > Exit and reopen Harekaze to finish."),Path.GetFileName(d.FileName)),UiStrings.Get("Restore settings"),MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
     Put(Pending,Pack(values));owner.DialogResult=DialogResult.Cancel;
    }
   }catch(Exception ex){MessageBox.Show(owner,UiStrings.Get(ex.Message),UiStrings.Get("Could not queue restore"));}
  }
  public static void Test(){
   var previous=home;
   try{
    home=Path.Combine(previous,"backup-test");
    WritePrefs(new Preferences{Accent=3,Light=true});
    string dock=Path.Combine(home,slots[1]),flag=Path.Combine(home,slots[7]);
    Put(dock,Encoding.UTF8.GetBytes("on\r\ndock2|2|False|False|0|0|0|3|1|True\r\n@Overlay"));
    var saved=Pack(Capture());Put(Pending,saved);
    WritePrefs(new Preferences());File.Delete(dock);Put(flag,new byte[]{1});
    Start();
    if(!ReadPrefs().Light||!File.ReadAllText(dock).Contains("@Overlay")||Queued||File.Exists(flag))throw new Exception("Restore");
    Put(Journal,Read(Directory.GetFiles(Folder,"*.harekaze").Single(),Limit));
    Start();
    if(ReadPrefs().Light||File.Exists(dock)||!File.Exists(flag))throw new Exception("Rollback");
    saved[10]^=1;Put(Pending,saved);
    try{Start();throw new Exception("Damaged backup accepted");}catch(InvalidDataException){}
    if(ReadPrefs().Light||File.Exists(dock))throw new Exception("Damaged restore");
    File.Delete(Pending);
   }finally{home=previous;}
  }
 }
}
