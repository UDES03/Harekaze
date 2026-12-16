using System;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
[assembly:DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
class BeastProbe {
 static int Main(){
  try{
   Devices.TestBeast();
   Console.WriteLine("Recorded 72% sample and invalid checksum tests passed.");
   if(Process.GetProcessesByName("WLmouse").Length>0){
    Console.WriteLine("Exit WLmouse from its tray menu, then try again.");return 2;
   }
   int last=-1,successful=0;
   for(int trial=1;trial<=2;trial++){
    bool matched=false;
    Devices.Scan((id,name,info)=>{},(id,path,name,info)=>{
     if(matched||id!="VID_36A7&PID_A887&MI_00&COL05")return;
     matched=true;
     string status;
     int pct=Devices.ReadBeast(path,out status);
     Console.WriteLine("Read "+trial+": "+status+(pct<0?"":"  "+pct+"%"));
     if(pct>=0){if(last!=-1&&last!=pct)Console.WriteLine("Values changed. Check against WLmouse.");last=pct;successful++;}
    });
    if(!matched){Console.WriteLine("Receiver interface not found. Check that the wireless dongle is connected.");return 3;}
    if(trial==1)Thread.Sleep(3000);
   }
   return successful==2?0:4;
  }catch(Exception ex){Console.WriteLine(ex.GetType().Name+": "+ex.Message);return 1;}
 }
}
