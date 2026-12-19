using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class Harekaze {
 sealed partial class LaunchBar {
  // Modes: edge, floating, companion. Position is the centre on the virtual desktop.
  int mode,side;
  bool bottom,custom,circle,moving;
  public bool Suspended;
  Point centre,grab,origin;
  string PositionLine(){return string.Join("|","dock2",mode,bottom,custom,centre.X,centre.Y,side,AppearanceIndex,SizeIndex,Animated);}
  void ReadPosition(string line){
   var a=(line??"").Split('|');
   int m,x,y;bool b,c;
   if((a.Length==6||a.Length==7||a.Length==10)&&a[0]=="dock2"&&int.TryParse(a[1],out m)&&m>=0&&m<=2&&bool.TryParse(a[2],out b)&&bool.TryParse(a[3],out c)&&int.TryParse(a[4],out x)&&int.TryParse(a[5],out y)&&Math.Abs((long)x)<100000&&Math.Abs((long)y)<100000){
    mode=m;bottom=b;custom=c;centre=new Point(x,y);side=0;
    if(c&&a.Length>=7)side=a[6]=="-1"?-1:a[6]=="1"?1:0;
    int face,size;bool animate;
    AppearanceIndex=0;SizeIndex=1;Animated=true;
    if(a.Length==10&&int.TryParse(a[7],out face)&&face>=0&&face<=3&&int.TryParse(a[8],out size)&&size>=0&&size<=2&&bool.TryParse(a[9],out animate)){
     AppearanceIndex=face;SizeIndex=size;Animated=animate;
    }
   }
  }
  public void Configure(){
   BuildModeMenu();
   menu.Show(Cursor.Position);
  }
  void BuildModeMenu(){
   while(menu.Items.Count>0)menu.Items[0].Dispose();
   Action<string,bool,Action> option=(label,selected,action)=>{
    var item=new ToolStripMenuItem(label){Checked=selected};
    item.Click+=delegate{
     string old=PositionLine();action();
     if(!Save()){ReadPosition(old);return;}
     Suspended=false;
     // Edge mode may never have shown the dock. Queue on the existing dashboard.
     if(app.IsHandleCreated&&!app.Disposing)app.BeginInvoke((Action)delegate{
      if(!IsDisposed&&!Disposing&&!app.IsDisposed&&!app.Disposing)ResumeMode(true);
     });
    };
    menu.Items.Add(item);
   };
   option("Edge hover",mode==0,()=>mode=0);
   option("Always floating",mode==1,()=>mode=1);
   option("Companion mode",mode==2,()=>mode=2);
   menu.Items.Add(new ToolStripSeparator());
   option("Left edge",side<0,()=>SetSide(-1));
   option("Right edge",side>0,()=>SetSide(1));
   option("Top centre",!custom&&!bottom,()=>{custom=false;side=0;bottom=false;centre=Cursor.Position;});
   option("Bottom centre",!custom&&bottom,()=>{custom=false;side=0;bottom=true;centre=Cursor.Position;});
  }
  public int ModeIndex{get{return mode;}}
  public int PlaceIndex{get{return side<0?2:side>0?3:custom?4:bottom?1:0;}}
  public void ApplyOptions(bool enabled,int style,int placement,int appearance,int size,bool animate){
   if(enabled==EnabledDock&&style==mode&&placement==PlaceIndex&&appearance==AppearanceIndex&&size==SizeIndex&&animate==Animated)return;
   string prior=PositionLine();
   bool previous=EnabledDock;
   mode=style;AppearanceIndex=appearance;SizeIndex=size;Animated=animate;nextMood=0;
   if(placement!=PlaceIndex&&placement!=4){
    if(placement>=2)SetSide(placement==2?-1:1);
    else{custom=false;side=0;bottom=placement==1;centre=Cursor.Position;}
   }
   EnabledDock=enabled;
   if(!Save()){EnabledDock=previous;ReadPosition(prior);return;}
   Suspended=false;
   if(enabled){Bind();ResumeMode(true);}
   else{Unbind();Dismiss();InGame=false;}
  }
  void SetSide(int edge){
   var r=Screen.FromPoint(Cursor.Position).WorkingArea;
   side=edge;custom=true;centre=new Point(r.Left+r.Width/2,r.Top+r.Height/2);
  }
  static int SnapSide(Rectangle bar,Rectangle work){
   int left=bar.Left-work.Left,right=work.Right-bar.Right;
   return Math.Min(left,right)>Px(16)?0:left<=right?-1:1;
  }
  public void Toggle(){
   if(busy||!EnabledDock)return;
   Suspended=!Suspended;
   if(Suspended){tick.Stop();Dismiss();}else ResumeMode(true);
  }
  public void ResumeMode(bool preview){
   if(!EnabledDock||Suspended||InGame||busy||app.IsDisposed)return;
   TrimCompanion();tick.Enabled=mode!=1&&!app.testing;
   lastPoint=Cursor.Position;hover=down=-1;
   if(mode==2)Present(true);
   else if(mode==1||preview){Reveal();if(mode==0)hideAt=clock.ElapsedMilliseconds+3200;}
   else Dismiss();
  }
  static bool NearCircle(Rectangle r,Point p){
   long dx=p.X-(r.Left+r.Width/2),dy=p.Y-(r.Top+r.Height/2),radius=r.Width/2+Px(12);
   return dx*dx+dy*dy<=radius*radius;
  }
  int SlotWidth(Rectangle work){if(side!=0)return Math.Min(Px(72),(work.Height-Px(44))/(entries.Count+1));return Math.Min(Px(85),(work.Width-Px(36))/(entries.Count+1));}
  Rectangle Target(Rectangle work,bool small){
   if(side!=0){
    int width=small?PetPixels:Px(94),height=small?width:SlotWidth(work)*(entries.Count+1)+Px(26);
    var anchor=new Point(side<0?work.Left+Px(9):work.Right-width-Px(9),centre.Y-height/2);
    return new Rectangle(Limit(anchor,work,width,height),new Size(width,height));
   }
   int w=small?PetPixels:SlotWidth(work)*(entries.Count+1)+Px(20);
   int h=small?PetPixels:Px(94);
   var location=custom?new Point(centre.X-w/2,centre.Y-h/2):
    new Point(work.Left+(work.Width-w)/2,bottom?work.Bottom-h-Px(9):work.Top+Px(9));
   return new Rectangle(Limit(location,work,w,h),new Size(w,h));
  }
  bool InFootprint(Rectangle work,Point p){
   var zone=Target(work,false);
   if(side!=0){zone.Width+=Px(9);if(side<0)zone.X-=Px(9);}else if(!custom){
    zone.Height+=Px(9);
    if(!bottom)zone.Y-=Px(9);
   }
   return zone.Contains(p);
  }
  bool waitingForExit;
  bool HoverReady(Point p){
   if(waitingForExit){
    waitingForExit=Rectangle.Inflate(Bounds,Px(12),Px(12)).Contains(p);
    return false;
   }
   return NearCircle(Bounds,p);
  }
  void CheckExit(Point p,long now,Rectangle work){
   if(mode==1)return;
   if(mode==0&&InFootprint(work,p)){hideAt=0;return;}
   if(now<hideAt)return;
   if(mode==0)Dismiss();
   else if(!NearCircle(Target(work,true),p)){happyUntil=now+1100;Present(true);}
  }
  Point? retainedEdge;
  void CheckEdge(){
   if(moving||busy||menu.Visible||InGame||!EnabledDock||Suspended||Capture)return;
   var p=Cursor.Position;long now=clock.ElapsedMilliseconds;
   if(Visible&&!circle){
    if(Bounds.Contains(p)){retainedEdge=null;hideAt=0;return;}
    // Stationary in the screen-edge gap or the companion halo. No new screen lookup.
    if(retainedEdge==p&&hideAt==0)return;
    CheckExit(p,now,Screen.FromRectangle(Bounds).WorkingArea);
    retainedEdge=Visible&&!circle&&hideAt==0?(Point?)p:null;
    return;
   }
   if(Visible&&circle&&Chibi&&Animated&&now>=nextMood){
    int mood=Mood(now);
    if(mood!=lastMood||(FullBody&&lastPose!=BodyPose(mood,now,Animated)))RenderLayer();
   }
   if(p==lastPoint||MouseButtons!=MouseButtons.None)return;
   lastPoint=p;
   if(Visible&&circle){
    if(HoverReady(p)&&(ModifierKeys&DragKeys[app.prefs.DragModifier])==0)Reveal();
    else if(FullBody&&Animated&&!waitingForExit&&now>=happyUntil&&
            Rectangle.Inflate(Bounds,Px(32),Px(32)).Contains(p)&&!NearCircle(Bounds,p)){
     happyUntil=now+1100;
     RenderLayer();
    }
   }else if(mode==0&&InFootprint(Screen.FromPoint(custom?centre:p).WorkingArea,p)){
    Reveal();
   }
  }
  static Point Limit(Point p,Rectangle r,int w,int h){
   return new Point(Math.Max(r.Left,Math.Min(r.Right-w,p.X)),Math.Max(r.Top,Math.Min(r.Bottom-h,p.Y)));
  }
  public void DisplayChanged(){
   if(!Visible||moving||IsDisposed)return;
   var screen=Screen.FromPoint(custom||mode!=0?centre:Cursor.Position);
   LayoutBar(screen.WorkingArea);RenderLayer();
  }
  void LayoutBar(Rectangle work){
   retainedEdge=null;
   slot=SlotWidth(work);
   Bounds=Target(work,circle);
  }
  public void Reveal(){Present(false);}
  void Present(bool small){
   if(!EnabledDock||Suspended||InGame||busy||app.IsDisposed)return;
   waitingForExit=false;tick.Interval=40;circle=small;lastPoint=Cursor.Position;hover=down=-1;tip.RemoveAll();
   LayoutBar(app.testing?new Rectangle(-30000,-30000,1920,1040):Screen.FromPoint(custom||mode!=0?centre:Cursor.Position).WorkingArea);
   hideAt=0;
   RenderLayer();
   if(!Visible)Show();
  }
  void DragWindow(){
   var p=Cursor.Position;
   if(!handled&&Math.Abs(p.X-grab.X)+Math.Abs(p.Y-grab.Y)<Px(4))return;
   handled=true;
   MoveDrag(p,Screen.FromPoint(p).WorkingArea);
  }
  void MoveDrag(Point p,Rectangle work){
   if(mode!=2){
    Location=Limit(new Point(origin.X+p.X-grab.X,origin.Y+p.Y-grab.Y),work,Width,Height);
    return;
   }
   int size=PetPixels;
   var at=Limit(new Point(p.X-size/2,p.Y-size/2),work,size,size);
   if(circle){Location=at;if(moving&&Chibi&&Animated&&lastMood!=2)RenderLayer();return;}
   circle=true;hover=down=-1;tip.RemoveAll();Cursor=Cursors.SizeAll;
   tick.Interval=40;
   Bounds=new Rectangle(at,new Size(size,size));
   RenderLayer();
  }
  void DropAt(Point p,Rectangle work){
   MoveDrag(p,work);
   custom=true;side=SnapSide(Bounds,work);
   centre=new Point(Left+Width/2,Top+Height/2);
   LayoutBar(work);
   waitingForExit=circle;
   lastPoint=p;hideAt=0;
   RenderLayer();Save();
  }
  void EndDrag(){
   var p=Cursor.Position;
   moving=false;Capture=false;
   if(handled)DropAt(p,Screen.FromPoint(p).WorkingArea);
   else if(circle)Reveal();
  }
  public int AppearanceIndex,SizeIndex=1;
  public bool Animated=true;
  bool FullBody{get{return AppearanceIndex==3;}}
  int PetPixels{get{return FullBody?Px(SizeIndex==0?100:SizeIndex==1?128:160):Px(SizeIndex==0?44:SizeIndex==1?58:80);}}
  bool Chibi{get{return FullBody||AppearanceIndex==2||AppearanceIndex==0&&daylight;}}
  Bitmap sheet,bodySheet;
  void TrimCompanion(){
   bool use=EnabledDock&&mode==2&&!Suspended&&!InGame&&Chibi;
   if(sheet!=null&&(!use||FullBody)){sheet.Dispose();sheet=null;}
   if(bodySheet!=null&&(!use||!FullBody)){bodySheet.Dispose();bodySheet=null;}
  }
  int lastPose=-1;
  static int BodyPose(int mood,long now,bool animate){
   if(!animate)return 1;
   if(mood!=0)return mood==6?3:mood+3;
   // A short swing with a pause between cycles.
   switch((now/360)%16){
    case 1:return 0;
    case 3:return 2;
    default:return 1;
   }
  }
  int lastMood=-1,forcedMood=-1;
  long nextMood,happyUntil,blinkUntil,blinkAt=6000;
  [StructLayout(LayoutKind.Sequential)]struct LastInput{public uint size,time;}
  [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref LastInput info);
  int Mood(long now){
   if(forcedMood>=0)return forcedMood;
   if(!Animated)return 0;
   if(moving)return 2;
   nextMood=now+500;
   var samples=app.points;
   if(samples.Count>0){
    var reading=samples[samples.Count-1];
    if(reading.Temp>=85&&(DateTime.Now-reading.Time).TotalSeconds<30)return 4;
   }
   if(app.threshold>0)foreach(var key in app.pins){
    if(!app.devices.ContainsKey(key))continue;
    int level=app.devices[key].Level;
    if(level>=0&&level<=app.threshold)return 3;
   }
   if(now<happyUntil)return 1;
   var info=new LastInput{size=8};
   if(GetLastInputInfo(ref info)&&unchecked((uint)Environment.TickCount-info.time)>=300000)return 5;
   if(now>=blinkAt){blinkAt=now+6500;blinkUntil=now+140;}
   if(now<blinkUntil){nextMood=blinkUntil;return FullBody?6:5;}
   if(FullBody)nextMood=Math.Min(blinkAt,now+360-now%360);
   return 0;
  }
  void PaintChibi(Graphics g,Rectangle r){
    if(FullBody){
     if(bodySheet==null)using(var stream=typeof(Harekaze).Assembly.GetManifestResourceStream("Perch.png"))
     using(var image=Image.FromStream(stream)){
      int cell=Math.Min(image.Width/3,Math.Max(192,Px(160)));
      bodySheet=new Bitmap(cell*3,cell*3,PixelFormat.Format32bppPArgb);
      using(var draw=Graphics.FromImage(bodySheet)){
       draw.InterpolationMode=InterpolationMode.HighQualityBicubic;
       draw.DrawImage(image,new Rectangle(0,0,bodySheet.Width,bodySheet.Height));
      }
     }
     long now=clock.ElapsedMilliseconds;
     lastMood=Mood(now);
     lastPose=BodyPose(lastMood,now,Animated);
     int stride=bodySheet.Width/3;
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.DrawImage(bodySheet,r,new Rectangle(lastPose%3*stride,lastPose/3*stride,stride,stride),GraphicsUnit.Pixel);
     return;
    }
    if(sheet==null)using(var stream=typeof(Harekaze).Assembly.GetManifestResourceStream("Companion.png"))
    using(var image=Image.FromStream(stream)){
     int cell=Math.Min(image.Width/3,Math.Max(128,Px(96)));
     sheet=new Bitmap(cell*3,cell*2,PixelFormat.Format32bppPArgb);
     using(var draw=Graphics.FromImage(sheet)){
      draw.InterpolationMode=InterpolationMode.HighQualityBicubic;
      draw.DrawImage(image,new Rectangle(0,0,sheet.Width,sheet.Height));
     }
    }
    lastMood=Mood(clock.ElapsedMilliseconds);
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    int w=sheet.Width/3,h=sheet.Height/2;
    g.DrawImage(sheet,r,new Rectangle(lastMood%3*w,lastMood/3*h,w,h),GraphicsUnit.Pixel);
  }
  void PaintCircle(Graphics g){
   var r=new Rectangle(0,0,Width,Height);
   using(var fill=new LinearGradientBrush(r,daylight?Color.FromArgb(255,217,229):Tint(panel,mint,32),daylight?Color.FromArgb(214,246,255):bg,65f))g.FillEllipse(fill,r);
   var state=g.Save();g.TranslateTransform(Width/2f,Height/2f);g.ScaleTransform(Width/58f,Height/58f);
   using(var pen=new Pen(mint,2.5f)){
    g.DrawArc(pen,-20,-20,40,40,-65,310);
    g.DrawLines(pen,new[]{new Point(-14,7),new Point(11,-12),new Point(0,13),new Point(-3,2),new Point(-14,7)});
   }
   g.Restore(state);
  }
  protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x80000;return cp;}}
  [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr bitmap);
  [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
  [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
  [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr screen,ref Point dest,ref Size size,IntPtr source,ref Point from,int key,ref uint blend,int flags);
  Bitmap Skin(){
   var r=new Rectangle(0,0,Width,Height);
   var output=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
   if(circle&&Chibi){
    using(var g=Graphics.FromImage(output))PaintChibi(g,r);
    return output;
   }
   using(var face=new Bitmap(Width,Height,PixelFormat.Format24bppRgb))
   using(var g=Graphics.FromImage(output)){
    using(var draw=Graphics.FromImage(face))using(var e=new PaintEventArgs(draw,r))DrawFace(e);
    g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var shape=Curve(new Rectangle(1,1,Width-2,Height-2),circle?Width/2:Px(16)))
    using(var fill=new TextureBrush(face))
    using(var rim=new Pen(Tint(panel,glass?Color.White:mint,glass?36:daylight?20:42),1)){
     g.FillPath(fill,shape);g.DrawPath(rim,shape);
    }
   }
   return output;
  }
  public void RefreshSkin(){TrimCompanion();if(Visible&&!IsDisposed)RenderLayer();}
  void RenderLayer(){
   using(var bitmap=Skin()){
    var dc=CreateCompatibleDC(IntPtr.Zero);var native=bitmap.GetHbitmap(Color.FromArgb(0));
    var prev=SelectObject(dc,native);
    try{
     var pos=Location;var size=Size;var zero=Point.Empty;uint blend=0x01ff0000;
     if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref zero,0,ref blend,2)){
      if(app.testing)throw new Exception("Dock render "+Marshal.GetLastWin32Error());
      TraceRun("Dock rendering failed");
     }
    }finally{SelectObject(dc,prev);DeleteObject(native);DeleteDC(dc);}
   }
  }
  void CheckFirstSwitch(){
   using(var fresh=new LaunchBar(app)){
    fresh.EnabledDock=true;
    fresh.BuildModeMenu();
    if(fresh.mode!=0||fresh.IsHandleCreated)throw new Exception("Expected an unshown edge dock");
    fresh.menu.Items[1].PerformClick();
    Application.DoEvents();
    if(!fresh.Visible||fresh.mode!=1||fresh.circle)throw new Exception("First floating switch");
    fresh.Hide();
   }
  }
  void CheckHoverZones(Rectangle work){
   foreach(bool lower in new[]{false,true}){
    bottom=lower;
    var r=Target(work,false);
    if(!InFootprint(work,new Point(r.Left+1,r.Bottom-1))||!InFootprint(work,new Point(r.Right-1,r.Top+1))||
       !InFootprint(work,new Point(r.Left+4,lower?work.Bottom-1:work.Top))||
       InFootprint(work,new Point(r.Right+1,r.Top)))throw new Exception("Dock hover footprint");
   }
   bottom=false;custom=true;centre=new Point(-700,510);
   var bar=Target(work,false);var pet=Target(work,true);
   if(!InFootprint(work,centre)||InFootprint(work,new Point(centre.X,work.Top))||
      !NearCircle(pet,new Point(pet.Right+Px(9),centre.Y))||NearCircle(pet,new Point(pet.Right+Px(15),centre.Y)))throw new Exception("Custom dock hover");
   custom=false;centre=Point.Empty;
  }
  void CheckStyles(Rectangle work){
   mode=1;bottom=true;LayoutBar(work);
   if(Bottom!=work.Bottom-Px(9))throw new Exception("Dock bottom");
   using(var img=Skin()){
    if(img.GetPixel(0,0).A!=0||img.GetPixel(Width/2,Height/2).A!=255)throw new Exception("Dock alpha");
    img.Save("test-data/dock.png");
   }
   var original=app.prefs;
   try{
    for(int i=0;i<4;i++){
     app.SetPreferences(new Preferences{Light=true,Accent=i});
     using(var img=Skin())img.Save("test-data/dock-light-"+i+".png");
    }
   }finally{app.SetPreferences(original);}
   foreach(int edge in new[]{-1,1}){
    side=edge;custom=true;centre=new Point(-900,500);LayoutBar(work);
    if(SnapSide(Bounds,work)!=edge||Height<=Width||!work.Contains(Bounds)||Hit(new Point(Width/2,Px(18)+slot))!=1)throw new Exception("Side dock");
    if(!InFootprint(work,new Point(edge<0?work.Left:work.Right-1,500)))throw new Exception("Side hover");
    using(var image=Skin())image.Save("test-data/vertical.png");
    using(var copy=new LaunchBar(app)){copy.ReadPosition(PositionLine());if(copy.side!=side)throw new Exception("Side restore");}
   }
   side=0;custom=false;LayoutBar(work);
   if(SnapSide(Bounds,work)!=0)throw new Exception("Undock");
   Location=new Point(-30000,-30000);RenderLayer();
   mode=2;custom=true;centre=new Point(-1900,999);circle=true;LayoutBar(work);
   if(!work.Contains(Bounds)||Width!=Height)throw new Exception("Circle layout");
   using(var img=Skin())img.Save("test-data/circle.png");
   var savedPet=PositionLine();
   try{
    foreach(bool light in new[]{false,true}){
     app.SetPreferences(new Preferences{Light=light});
     if(Chibi!=light)throw new Exception("Automatic companion");
    }
    AppearanceIndex=2;
    using(var sample=new Bitmap(Px(58)*6,Px(58)))
    using(var draw=Graphics.FromImage(sample)){
     for(forcedMood=0;forcedMood<6;forcedMood++)
      using(var img=Skin())draw.DrawImageUnscaled(img,forcedMood*Width,0);
     sample.Save("test-data/expressions.png");
    }
    forcedMood=-1;Animated=false;
    if(Mood(8000)!=0)throw new Exception("Static companion");
    for(SizeIndex=0;SizeIndex<3;SizeIndex++){
     LayoutBar(work);
     using(var cutout=Skin()){
      if(cutout.GetPixel(Width/2,Height/10).A>20||cutout.GetPixel(Width/2,Height/2).A<230)
       throw new Exception("Chibi transparency");
      cutout.Save("test-data/chibi-"+SizeIndex+".png");
     }
     using(var copy=new LaunchBar(app)){
      copy.ReadPosition(PositionLine());
      if(copy.Animated||copy.PetPixels!=Width||copy.AppearanceIndex!=2||!work.Contains(Bounds))throw new Exception("Companion restore");
      copy.ReadPosition("dock2|2|False|True|30|50|-1");
      if(copy.side!=-1||copy.AppearanceIndex!=0||!copy.Animated||copy.SizeIndex!=1)throw new Exception("Legacy companion");
     }
    }
    AppearanceIndex=3;
    for(SizeIndex=0;SizeIndex<3;SizeIndex++){
     LayoutBar(work);
     using(var copy=new LaunchBar(app)){
      copy.ReadPosition(PositionLine());
      if(!copy.FullBody||copy.PetPixels!=Width||!work.Contains(Bounds))throw new Exception("Full body restore");
     }
     using(var img=Skin()){
      if(lastPose!=1||img.GetPixel(0,0).A!=0||img.GetPixel(Width/2,Height/2).A<200)throw new Exception("Full body alpha");
      img.Save("test-data/perch-"+SizeIndex+".png");
     }
    }
    SizeIndex=1;Animated=true;LayoutBar(work);
    if(BodyPose(0,360,true)!=0||BodyPose(0,1080,true)!=2)throw new Exception("Leg swing");
    using(var sample=new Bitmap(Width*3,Height*3))
    using(var draw=Graphics.FromImage(sample)){
     int i=0;
     foreach(int mood in new[]{0,0,0,6,1,2,3,4,5}){
      forcedMood=mood;
      using(var img=Skin()){
       if(i<3){
        int stride=bodySheet.Width/3;
        draw.InterpolationMode=InterpolationMode.HighQualityBicubic;
        draw.DrawImage(bodySheet,new Rectangle(i*Width,0,Width,Height),new Rectangle(i*stride,0,stride,stride),GraphicsUnit.Pixel);
       }else draw.DrawImageUnscaled(img,(i%3)*Width,(i/3)*Height);
      }
      i++;
     }
     sample.Save("test-data/perch.png");
    }
    forcedMood=-1;moving=true;
    MoveDrag(new Point(work.Left+work.Width/2,work.Top+work.Height/2),work);
    if(lastPose!=5||Width!=Px(128))throw new Exception("Full body drag");
    MoveDrag(work.Location,work);
    if(!work.Contains(Bounds)||SnapSide(Bounds,work)!=-1)throw new Exception("Full body corner");
    moving=false;
   }finally{moving=false;forcedMood=-1;ReadPosition(savedPet);app.SetPreferences(original);LayoutBar(work);}
   Save();
   using(var copy=new LaunchBar(app)){
    if(copy.mode!=2||!copy.custom||copy.centre!=centre||!copy.bottom)throw new Exception("Dock settings");
   }
   var prior=PositionLine();
   ApplyOptions(EnabledDock,ModeIndex,PlaceIndex,AppearanceIndex,SizeIndex,Animated);
   if(prior!=PositionLine()||PlaceIndex!=4)throw new Exception("Custom placement changed");
   EnabledDock=true;ResumeMode(false);
   if(!Visible||!circle||Width!=Height)throw new Exception("Dock companion startup");
   Reveal();
   if(!Visible||circle||Width<=Height||tick.Interval!=40||hideAt!=0)throw new Exception("Dock expansion");
   var area=new Rectangle(-30000,-30000,1920,1040);
   var outside=new Point(area.Left-100,area.Top-100);
   CheckExit(outside,0,area);
   if(!Visible||!circle||Width!=Height)throw new Exception("Dock collapse");
   var savedPlacement=PositionLine();
   mode=0;custom=false;side=0;bottom=false;Reveal();
   CheckExit(new Point(Left+10,area.Top),0,area);
   if(!Visible||tick.Interval!=40)throw new Exception("Edge gap");
   CheckExit(outside,0,area);
   if(Visible)throw new Exception("Edge exit");
   ReadPosition(savedPlacement);Present(true);
   var mid=new Point(area.Left+960,area.Top+520);
   foreach(int edge in new[]{-1,1}){
    Reveal();MoveDrag(mid,area);
    if(!circle||Width!=Px(58)||Left+Width/2!=mid.X||Top+Height/2!=mid.Y)throw new Exception("Drag centre");
    var corner=new Point(edge<0?area.Left:area.Right-1,area.Top);
    DropAt(corner,area);
    if(side!=edge||!area.Contains(Bounds)||!circle)throw new Exception("Corner drop");
    var near=new Point(Left+Width/2,Top+Height/2);
    if(HoverReady(corner)||HoverReady(near))throw new Exception("Corner reopened");
    DropAt(near,area);
    if(HoverReady(near)||HoverReady(mid)||!HoverReady(near))throw new Exception("Companion re-entry");
    Reveal();
    if(circle||Height<=Width)throw new Exception("Side expansion");
   }
   DropAt(mid,area);
   if(side!=0||!circle)throw new Exception("Companion undock");
   mode=1;ResumeMode(false);
   if(!Visible||circle||tick.Enabled||sheet!=null||bodySheet!=null)throw new Exception("Floating state");
   Toggle();Game(true);Game(false);Reveal();
   if(Visible||!Suspended)throw new Exception("Dock hard off");
   Toggle();if(!Visible||Suspended)throw new Exception("Dock resume");
   EnableDock(false);
  }
 }
}
