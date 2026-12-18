using System;
using System.Collections.Generic;

partial class Harekaze {
 // Keep display strings separate from persisted field positions and keyboard codes.
 // English remains active until all pages have been translated and reviewed.
 static class UiStrings {
  const string Active="en-AU";
  static readonly Dictionary<string,string> Chinese=new Dictionary<string,string>{
   {"General","常规"},{"Appearance","外观"},{"Monitoring","监测"},{"Overlay","游戏悬浮窗"},
   {"Dock","快捷栏"},{"Backup","备份"},{"About","关于"},{"Settings","设置"},
   {"Track listed games automatically","自动记录列表中的游戏"},{"Show overlay for tracked games","运行列表中的游戏时显示悬浮窗"},
   {"Compact layout","紧凑布局"},{"Opacity (%)","不透明度 (%)"},{"Sensors","传感器"},{"OLED pixel shift (overlay and battery strip)","OLED 像素位移（悬浮窗和电量栏）"},
   {"GPU load","GPU 使用率"},{"GPU temperature","GPU 温度"},{"GPU power","GPU 功耗"},
   {"CPU load","CPU 使用率"},{"RAM used","内存占用"},{"VRAM used","显存占用"},
   {"GPU clock","GPU 核心频率"},{"GPU fan","GPU 风扇转速"},{"GPU power limit","GPU 功耗上限"},{"VRAM clock","显存频率"},
   {"Shortcuts","快捷键"},{"Reset shortcuts","重置快捷键"},{"Show or hide dock","显示或隐藏快捷栏"},
   {"Toggle overlay","显示或隐藏悬浮窗"},{"Next overlay corner","切换悬浮窗位置"},
   {"Sensor Wall / fullscreen","监控面板 / 全屏"},{"Move companion","移动桌宠"},
   {"Save settings","保存设置"},{"Cancel","取消"}
  };
  public static string Get(string english){return Resolve(english,Active);}
  public static string Resolve(string english,string locale){
   string value;
   return (locale=="zh-CN"||locale=="zh-Hans")&&Chinese.TryGetValue(english,out value)?value:english;
  }
 }
}
