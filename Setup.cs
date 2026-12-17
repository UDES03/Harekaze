using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

class Setup {
 const string title="Harekaze Setup";
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Harekaze");
 static string programs=Environment.GetFolderPath(Environment.SpecialFolder.Programs);
 static void Manage(bool install,bool test){
  string exe=Path.Combine(root,"Harekaze.exe"),link=Path.Combine(programs,"Harekaze.lnk");
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic shortcut=shell.CreateShortcut(link);
  if(File.Exists(link)&&!string.Equals((string)shortcut.TargetPath,exe,StringComparison.OrdinalIgnoreCase))
   throw new IOException("An unrelated Harekaze shortcut exists. Rename it first.");
  if(install){
   Directory.CreateDirectory(root);
   string temp=Path.Combine(root,Guid.NewGuid().ToString()+".tmp");
   try{
    using(var payload=Assembly.GetExecutingAssembly().GetManifestResourceStream("app"))
    using(var stream=new FileStream(temp,FileMode.CreateNew))payload.CopyTo(stream);
    if(File.Exists(exe))File.Replace(temp,exe,null);else File.Move(temp,exe);
   }finally{if(File.Exists(temp))File.Delete(temp);}
   shortcut.TargetPath=exe;shortcut.WorkingDirectory=root;shortcut.Save();
  }else{
   if(File.Exists(exe))File.Delete(exe);
   if(File.Exists(link))File.Delete(link);
   if(!test)using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){
    if(key!=null&&string.Equals(key.GetValue("Harekaze") as string,"\""+exe+"\" --tray",StringComparison.OrdinalIgnoreCase))key.DeleteValue("Harekaze",false);
   }
   if(Directory.Exists(root)&&Directory.GetFileSystemEntries(root).Length==0)Directory.Delete(root);
  }
 }
 [STAThread] static int Main(string[] args){
  bool test=args.Length==1&&args[0]=="--test";
  try{
   if(test){
    programs=Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory,"test-data",Guid.NewGuid().ToString())).FullName;
    root=Path.Combine(programs,"Programs");
    Manage(true,true);Manage(true,true);
    if(!File.Exists(Path.Combine(programs,"Harekaze.lnk"))||!System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(Path.Combine(root,"Harekaze.exe")),File.ReadAllBytes("Harekaze.exe")))return 2;
    Manage(false,true);
    return Directory.GetFileSystemEntries(programs).Length==0?0:3;
   }
   Application.EnableVisualStyles();
   bool exists=File.Exists(Path.Combine(root,"Harekaze.exe"));
   var answer=MessageBox.Show("Exit Harekaze from the tray before continuing.\n\n"+root+"\n\n"+
    (exists?"Yes updates Harekaze. No opens removal options.":"Install for your Windows account and add a Start menu shortcut?")+
    "\nYour settings and history are preserved.",title,exists?MessageBoxButtons.YesNoCancel:MessageBoxButtons.OKCancel);
   if(answer==DialogResult.Cancel)return 0;
   bool install=answer!=DialogResult.No;
   if(!install&&MessageBox.Show("Remove the installed app and its shortcut?",title,MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return 0;
   Manage(install,false);
   MessageBox.Show(install?"Open Harekaze from Start. Run this installer again to update or remove it.":"Harekaze removed.",title);
   return 0;
  }catch(Exception e){if(test)File.WriteAllText("setup-error.txt",e.ToString());else MessageBox.Show(e.Message,title);return 1;}
 }
}
