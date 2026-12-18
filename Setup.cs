using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

class Setup {
 static string locale="en";
 static string L(string en,string zh,string ja){return locale=="ja-JP"?ja:locale=="zh-CN"?zh:en;}
 static string title{get{return L("Harekaze Setup","晴风安装程序","晴風 セットアップ");}}
 static string Language(string path,string fallback){
  try{
   if(File.Exists(path))using(var xml=System.Xml.XmlReader.Create(path,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=65536})){
    if(xml.ReadToFollowing("Language")){
     var saved=xml.ReadElementContentAsString();
     if(saved=="zh-CN"||saved=="ja-JP"||saved=="en-AU")return saved;
    }
   }
  }catch(System.Xml.XmlException){}catch(IOException){}catch(UnauthorizedAccessException){}
  return fallback.StartsWith("ja")?"ja-JP":fallback=="zh-CN"||fallback=="zh-Hans"||fallback=="zh-SG"?"zh-CN":"en-AU";
 }
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Harekaze");
 static string programs=Environment.GetFolderPath(Environment.SpecialFolder.Programs);
 static void Manage(bool install,bool test){
  string exe=Path.Combine(root,"Harekaze.exe"),link=Path.Combine(programs,"Harekaze.lnk");
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic shortcut=shell.CreateShortcut(link);
  if(File.Exists(link)&&!string.Equals((string)shortcut.TargetPath,exe,StringComparison.OrdinalIgnoreCase))
   throw new IOException(L("An unrelated Harekaze shortcut exists. Rename it first.","已存在同名快捷方式，请先将其重命名。","同名の別のショートカットがあります。先に名前を変更してください。"));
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
    string config=Path.Combine(programs,"display.xml");
    foreach(var code in new[]{"zh-CN","ja-JP","en-AU"}){
     File.WriteAllText(config,"<Preferences><Language>"+code+"</Language></Preferences>");
     if(Language(config,"en-US")!=code)return 4;
    }
    File.Delete(config);
    if(Language(config,"ja-JP")!="ja-JP"||Language(config,"zh-CN")!="zh-CN"||Language(config,"fr")!="en-AU")return 5;
    Manage(true,true);Manage(true,true);
    if(!File.Exists(Path.Combine(programs,"Harekaze.lnk"))||!System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(Path.Combine(root,"Harekaze.exe")),File.ReadAllBytes("Harekaze.exe")))return 2;
    Manage(false,true);
    return Directory.GetFileSystemEntries(programs).Length==0?0:3;
   }
   locale=Language(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Harekaze","Storage","Preferences","display.xml"),System.Globalization.CultureInfo.CurrentUICulture.Name);
   Application.EnableVisualStyles();
   bool exists=File.Exists(Path.Combine(root,"Harekaze.exe"));
   var answer=MessageBox.Show(L("Exit Harekaze from the tray before continuing.\n\n","请先从系统托盘退出晴风。\n\n","続行する前にタスクトレイから晴風を終了してください。\n\n")+root+"\n\n"+
    (exists?L("Yes updates Harekaze. No opens removal options.","选择“是”更新晴风，选择“否”查看卸载选项。","「はい」で更新、「いいえ」で削除の確認画面を開きます。"):L("Install for your Windows account and add a Start menu shortcut?","为当前 Windows 账户安装晴风并添加开始菜单快捷方式？","この Windows アカウントにインストールしてスタートメニューに追加しますか？"))+
    L("\nYour settings and history are preserved.","\n设置和历史记录将保留。","\n設定と履歴は保持されます。"),title,exists?MessageBoxButtons.YesNoCancel:MessageBoxButtons.OKCancel);
   if(answer==DialogResult.Cancel)return 0;
   bool install=answer!=DialogResult.No;
   if(!install&&MessageBox.Show(L("Remove the installed app and its shortcut?","卸载晴风并删除快捷方式？","晴風とショートカットを削除しますか？"),title,MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return 0;
   Manage(install,false);
   MessageBox.Show(install?L("Open Harekaze from Start. Run this installer again to update or remove it.","请从开始菜单打开晴风。如需更新或卸载，请再次运行安装程序。","スタートメニューから晴風を開いてください。更新や削除にはこのセットアップを再度実行してください。"):L("Harekaze removed.","晴风已卸载。","晴風を削除しました。"),title);
   return 0;
  }catch(Exception e){if(test)File.WriteAllText("setup-error.txt",e.ToString());else MessageBox.Show(e.Message,title);return 1;}
 }
}
