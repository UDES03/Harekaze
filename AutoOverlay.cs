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
 void UpdateGameWatch(){
  if(testing||closingSession)return;
  watchGeneration++;
  if(!prefs.AutoOverlay)SyncGameOverlay(false);
  sessionTimer.Enabled=book.Enabled||prefs.AutoOverlay||DockEnabled||WatchConnection;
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
