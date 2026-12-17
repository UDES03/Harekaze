using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Collections.Generic;
partial class Devices {
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_Interface_List_SizeW(out int len,ref Guid id,string dev,int flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_Interface_ListW(ref Guid id,string dev,[Out]char[] chars,int count,int flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFile(string name,uint access,uint share,IntPtr sec,int open,uint flags,IntPtr t);
 [DllImport("hid.dll")]static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr data);
 [DllImport("hid.dll")]static extern bool HidD_FreePreparsedData(IntPtr data);
 [DllImport("hid.dll")]static extern int HidP_GetCaps(IntPtr data,[Out]ushort[] caps);
 [DllImport("hid.dll")]static extern int HidP_GetValueCaps(int kind,[Out]byte[] values,ref ushort count,IntPtr data);
 [DllImport("hid.dll")]static extern int HidP_GetUsageValue(int kind,ushort page,ushort link,ushort usage,out uint value,IntPtr data,byte[] report,int length);
 [DllImport("hid.dll")]static extern bool HidD_GetFeature(SafeFileHandle h,[In,Out]byte[] values,int size);
 [DllImport("hid.dll")]static extern bool HidD_GetInputReport(SafeFileHandle h,[In,Out]byte[] values,int size);
 [DllImport("hid.dll")] static extern bool HidD_GetProductString(SafeFileHandle h,[Out]byte[] name,int len);
 static string Inspect(string path,string label){
  using(var h=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)){
   if(h.IsInvalid)return "metadata unavailable ("+Marshal.GetLastWin32Error()+")";
   IntPtr pp;
   if(!HidD_GetPreparsedData(h,out pp))return "no descriptor";
   try{
    var c=new ushort[32];
    if(HidP_GetCaps(pp,c)!=0x110000)return "no capabilities";
    string s=String.Format("usage {0:X4}/{1:X4}  input {2}  feature {3}",c[1],c[0],c[2],c[4]);
    foreach(int kind in new[]{0,2}){
     ushort count=c[kind==0?24:30];
     int len=c[kind==0?2:4];if(count==0||count>1024||len==0||len>8192)continue;
     byte[] fields=new byte[count*72];
     if(HidP_GetValueCaps(kind,fields,ref count,pp)!=0x110000)continue;
     for(int i=0;i<count;i++){
      int off=i*72;
      ushort page=BitConverter.ToUInt16(fields,off),link=BitConverter.ToUInt16(fields,off+6);
      ushort min=BitConverter.ToUInt16(fields,off+56),max=fields[off+12]!=0?BitConverter.ToUInt16(fields,off+58):min;
      ushort usage=(ushort)(page==6?32:page==0x85?0x66:0);
      if(usage==0||min>usage||max<usage)continue;
      byte[] buf=new byte[len];buf[0]=fields[off+2];uint v;
      bool ok=kind==2?HidD_GetFeature(h,buf,len):HidD_GetInputReport(h,buf,len);
      if(ok&&HidP_GetUsageValue(kind,page,link,usage,out v,pp,buf,len)==0x110000){
       int lo=BitConverter.ToInt32(fields,off+40),hi=BitConverter.ToInt32(fields,off+44);
       s+="  Battery "+v+(lo==0&&hi==100&&v<=100?"%":" (raw scale "+lo+" to "+hi+")");
      }else s+="  battery field unavailable";
     }
    }
    if(label.Contains("36A7")&&label.Contains("PID_A887")&&label.Contains("MI_00&COL05")){
     using(var read=CreateFile(path,0x80000000,3,IntPtr.Zero,3,0,IntPtr.Zero)){
      s+="  Beast X status interface: "+(read.IsInvalid?"read denied ("+Marshal.GetLastWin32Error()+")":"read access OK");
     }
    }
    return s;
   }finally{HidD_FreePreparsedData(pp);}
  }
 }
 internal static void InspectOne(string path,string label,Action<string,string,string> onDevice,Action<string,string,string,string> vendor){
  var info=Inspect(path,label);
  string title="";
  if(!label.StartsWith("VID_0B05&PID_1ACE")&&!label.StartsWith("VID_36A7&PID_A887")){
   var product=new byte[256];
   using(var handle=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero))
    if(!handle.IsInvalid&&HidD_GetProductString(handle,product,product.Length))title=Encoding.Unicode.GetString(product).TrimEnd((char)0).Trim();
  }
  onDevice(label.Substring(0,17),title,info);
  vendor(label,path,title,info);
 }
 public static string Scan(Action<string,string,string> onDevice=null,Action<string,string,string,string> vendor=null,Action<string,string> listOnly=null){
  Guid id=new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");int n;
  if(CM_Get_Device_Interface_List_SizeW(out n,ref id,null,0)!=0)return "Windows HID enumeration unavailable.";
  char[] b=new char[n];
  if(CM_Get_Device_Interface_ListW(ref id,null,b,n,0)!=0)return "Devices changed. Retry.";
  var rows=new List<string>();
  foreach(var path in new string(b).Split('\0')){
   var m=Regex.Match(path.ToUpperInvariant(),@"#(VID_(?:36A7|0B05)&PID_[A-F0-9]{4}(?:&MI_[A-F0-9]{2})?(?:&COL[A-F0-9]{2})?)#");
   if(!m.Success)continue;
   string label=m.Groups[1].Value;
   if(listOnly!=null){listOnly(label,path);continue;}
   string family=label.Contains("36A7")?"WLmouse":"ASUS";
   try{
    var info=Inspect(path,label);
    if(onDevice!=null){
     var product=new byte[256];string title="";
     using(var handle=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero))
      if(!handle.IsInvalid&&HidD_GetProductString(handle,product,product.Length))title=Encoding.Unicode.GetString(product).TrimEnd((char)0).Trim();
     onDevice(label.Substring(0,17),title,info);
     if(vendor!=null)vendor(label,path,title,info);
    }
    rows.Add(family+" "+label+"\r\n  "+info);
   }catch(Exception e){rows.Add(label+" "+e.GetType().Name);}
  }
  rows.Sort();rows.Reverse();
  return "Error 5 = access denied. Missing percentage = no verified standard battery reading.\r\nHID interfaces: "+rows.Count+" (one device can have several)\r\n"+String.Join("\r\n",rows)+"\r\n";
 }
}
