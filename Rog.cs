using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

// Protocol references: github.com/dvalfrid/rigstats/blob/main/docs/control-architecture.md
// Battery GET only. Match product, collection, usage and report length before sending.
partial class Devices {
 [DllImport("hid.dll",SetLastError=true)]static extern bool HidD_SetOutputReport(SafeFileHandle handle,byte[] report,int size);
 internal static ushort BeastChecksum(byte[] b){
  int crc=0xffff;
  for(int i=3;i<32;i++){
   crc^=b[i];
   for(int j=0;j<8;j++)crc=(crc>>1)^((crc&1)!=0?0xa001:0);
  }
  return (ushort)crc;
 }
 internal static int BeastLevel(byte[] b,int count){
  if(count!=64||b.Length!=64||b[0]!=4||b[3]!=0x1a||b[4]!=6||b[8]>100)return -1;
  return BeastChecksum(b)==(b[1]|(b[2]<<8))?b[8]:-1;
 }
 internal static int ReadBeast(string path,out string status){
  status="No reply";
  if(path.IndexOf("#VID_36A7&PID_A887&MI_00&COL05#",StringComparison.OrdinalIgnoreCase)<0){status="Wrong interface";return -1;}
  using(var h=CreateFile(path,0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)){
   if(h.IsInvalid){status="Open error "+Marshal.GetLastWin32Error();return -1;}
   IntPtr pp;
   if(!HidD_GetPreparsedData(h,out pp)){status="No descriptor";return -1;}
   try{
    var c=new ushort[32];
    if(HidP_GetCaps(pp,c)!=0x110000||c[0]!=0x92||c[1]!=0xff1c||c[2]!=64||c[3]!=64){status="Descriptor mismatch";return -1;}
   }finally{HidD_FreePreparsedData(pp);}
   var q=new byte[64];q[0]=4;q[1]=0x64;q[2]=0x6f;q[3]=0x1a;q[4]=6;
   if(BeastChecksum(q)!=0x6f64){status="Checksum failure";return -1;}
   try{
    using(var stream=new FileStream(h,FileAccess.ReadWrite,64,true)){
     var buf=new byte[64];
     var pending=stream.ReadAsync(buf,0,64);
     if(!HidD_SetOutputReport(h,q,64)){
      status="Query error "+Marshal.GetLastWin32Error();CancelIoEx(h,IntPtr.Zero);return -1;
     }
     var clock=Stopwatch.StartNew();
     for(int i=0;i<12;i++){
      if(!WaitIO(pending,h,Math.Max(1,850-(int)clock.ElapsedMilliseconds)))break;
      int pct=BeastLevel(buf,pending.Result);
      if(pct>=0){status="Beast X live";return pct;}
      status="Unmatched reply";
      if(i==11||clock.ElapsedMilliseconds>=850)break;
      pending=stream.ReadAsync(buf,0,64);
     }
    }
   }catch(Exception e){status="Read failed: "+e.GetType().Name;}
  }
  return -1;
 }
 internal static void TestBeast(){
  var b=new byte[64];b[0]=4;b[1]=0xb1;b[2]=0x52;b[3]=0x1a;b[4]=6;b[8]=0x48;b[32]=0x14;b[33]=0xff;
  if(BeastLevel(b,64)!=72||BeastLevel(b,63)!=-1)throw new Exception("Beast X fixture failed");
  b[8]=71;if(BeastLevel(b,64)!=-1)throw new Exception("Invalid checksum accepted");
 }
 [DllImport("kernel32.dll")]static extern bool CancelIoEx(SafeFileHandle h,IntPtr request);
 internal class Channel {
  public string Name;
  public byte Id,Key;
  public int Length;
  public Channel(string name,byte id,byte key,int length){Name=name;Id=id;Key=key;Length=length;}
  public byte[] Request(){
   var data=new byte[Length];data[0]=Id;data[1]=0x12;data[2]=Key;return data;
  }
  public int Parse(byte[] data,int count){
   if(count<11||count>data.Length||data[0]!=Id||data[1]!=0x12||data[2]!=Key||
    (data[5]==255&&data[6]==170))return -1;
   int pct=data[Id==3?5:6];
   if(pct>100||pct==0)return -1;
   return pct;
  }
 }
 internal static Channel MatchChannel(string id,string info){
  switch(id){
   case "VID_0B05&PID_1A83&MI_01":
    if(info.StartsWith("usage FF00/0001  input 65 "))return new Channel("ROG Azoth",0,1,65);break;
   case "VID_0B05&PID_1AFA&MI_03&COL04":
    if(info.StartsWith("usage FF00/0001  input 64 "))return new Channel("ROG Delta II",0xcc,7,64);break;
   case "VID_0B05&PID_1ACE&MI_02&COL02":
    if(info.StartsWith("usage FF00/0001  input 64 "))return new Channel("Omni keyboard",2,1,64);break;
   case "VID_0B05&PID_1ACE&MI_02&COL03":
    if(info.StartsWith("usage FF01/0001  input 64 "))return new Channel("Omni mouse",3,7,64);break;
  }
  return null;
 }
 static bool WaitIO(Task op,SafeFileHandle h,int ms){
  if(op.Wait(ms))return true;
  CancelIoEx(h,IntPtr.Zero);return false;
 }
 internal static int QueryBattery(string path,Channel ch,out string state){
  state="No response";
  using(var h=CreateFile(path,0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)){
   if(h.IsInvalid){state="Open error "+Marshal.GetLastWin32Error();return -1;}
   IntPtr pp;
   if(!HidD_GetPreparsedData(h,out pp)){state="No descriptor";return -1;}
   try{
    var c=new ushort[32];
    if(HidP_GetCaps(pp,c)!=0x110000||c[3]!=ch.Length||c[2]!=ch.Length){state="Size mismatch";return -1;}
   }finally{HidD_FreePreparsedData(pp);}
   try{
    using(var port=new FileStream(h,FileAccess.ReadWrite,ch.Length,true)){
     var query=ch.Request();var response=new byte[ch.Length];
     if(!WaitIO(port.WriteAsync(query,0,query.Length),h,500))return -1;
     var clock=Stopwatch.StartNew();
     for(int j=0;j<6&&clock.ElapsedMilliseconds<650;j++){
      var read=port.ReadAsync(response,0,response.Length);
      if(!WaitIO(read,h,Math.Max(1,650-(int)clock.ElapsedMilliseconds)))return -1;
      int value=ch.Parse(response,read.Result);
      if(value>=0){state="ROG live";return value;}
      state="No valid reply";
     }
    }
   }catch(Exception){state="I/O unavailable";}
  }
  return -1;
 }
 internal static string ReceiverKey(string path){
  using(var hash=System.Security.Cryptography.SHA256.Create())
   return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(path)),0,4).Replace("-","");
 }
}
