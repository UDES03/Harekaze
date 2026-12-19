using System;
partial class Harekaze {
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
 bool NeedsGameWatch{get{return book.Enabled||prefs.AutoOverlay||DockEnabled||WatchConnection||(hud.Visible&&target=="");}}
 void SyncDisplayWatch(){
  if(testing||closingSession||Disposing||IsDisposed||sessionTimer.Enabled==NeedsGameWatch)return;
  UpdateGameWatch();
 }
 void UpdateGameWatch(){
  if(testing||closingSession)return;
  watchGeneration++;
  if(!prefs.AutoOverlay)SyncGameOverlay(false);
  sessionTimer.Enabled=NeedsGameWatch;
  if(!sessionTimer.Enabled){gameDisplay="";HealthGames(new System.Collections.Generic.HashSet<string>());}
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
  int policyBefore=healthMode;
  string savedDisplay=target;
  healthMode=2;target="";
  ToggleOverlay();
  if(!NeedsGameWatch)throw new Exception("Manual HUD display tracking");
  target=System.Windows.Forms.Screen.PrimaryScreen.DeviceName;
  GameDisplay(Handle,true);
  if(TargetScreen().DeviceName!=target)throw new Exception("Pinned HUD display changed");
  ToggleOverlay();gameDisplay="";target=savedDisplay;healthMode=policyBefore;
 }
}
