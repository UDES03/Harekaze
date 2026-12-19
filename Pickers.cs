using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
partial class Harekaze {
 static Color Tint(Color a,Color b,int pct){
  return Color.FromArgb((a.R*(100-pct)+b.R*pct)/100,(a.G*(100-pct)+b.G*pct)/100,(a.B*(100-pct)+b.B*pct)/100);
 }
 static Color TileColor(int i){
  int[] weights={45,25,36,18,31,41,23};
  return Tint(panel,mint,weights[i%weights.Length]/(daylight?2:1));
 }
 class PopupRenderer:ToolStripProfessionalRenderer{
  public PopupRenderer():base(new MenuPalette()){RoundedEdges=false;}
  protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
   e.Graphics.Clear(panel);
   var r=new Rectangle(0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
   if(glass)Pane(e.Graphics,r,panel,true,Px(8));else if(daylight)DayCard(e.Graphics,r,false,false,Px(8));
  }
  protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   using(var pen=new Pen(Tint(panel,mint,22)))
   using(var edge=Curve(new Rectangle(0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1),Px(8)))e.Graphics.DrawPath(pen,edge);
  }
  protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
   if(!e.Item.Enabled||!e.Item.Selected)return;
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   using(var fill=new SolidBrush(Tint(panel,mint,18)))Card(e.Graphics,fill,new Rectangle(Px(3),Px(1),e.Item.Width-Px(6),e.Item.Height-2*Px(1)),Px(5));
  }
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
   var item=e.Item as ToolStripMenuItem;
   e.TextColor=!e.Item.Enabled?Color.FromArgb(150,168,187):e.Item.Selected||item!=null&&item.Checked?mint:textInk;
   var area=new Rectangle(Px(30),0,Math.Max(1,e.Item.Width-Px(37)),e.Item.Height);
   TextRenderer.DrawText(e.Graphics,UiStrings.Get(e.Text),e.TextFont,area,e.TextColor,TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis);
  }
  protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
   using(var p=new Pen(Tint(panel,textInk,13)))e.Graphics.DrawLine(p,Px(10),e.Item.Height/2,e.Item.Width-Px(10),e.Item.Height/2);
  }
  protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){
   var r=new Rectangle(Px(6),(e.Item.Height-Px(16))/2,Px(16),Px(16));e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   using(var p=new Pen(mint,Px(2)))e.Graphics.DrawLines(p,new[]{new Point(r.Left+2,r.Top+r.Height/2),new Point(r.Left+r.Width/3,r.Bottom-4),new Point(r.Right-1,r.Top+3)});
  }
 }
 class Picker:UserControl{
  readonly TextBox field=new TextBox();
  readonly ContextMenuStrip pop=new ContextMenuStrip();
  public bool DroppedDown{get{return pop.Visible;}}
  public readonly List<string> Items=new List<string>();
  public event EventHandler SelectedIndexChanged;
  int indexValue=-1;
  public int SelectedIndex{
   get{return indexValue>=0&&indexValue<Items.Count&&Items[indexValue]==field.Text?indexValue:Items.IndexOf(field.Text);}
   set{indexValue=value;string next=value<0?"":Items[value];if(Text!=next)Text=next;else if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);}
  }
  public override string Text{get{return field==null?"":field.Text;}set{if(field!=null)field.Text=value;}}
  public Picker(bool editable=false){
   DoubleBuffered=true;ResizeRedraw=true;BackColor=panel;ForeColor=textInk;
   field.BorderStyle=BorderStyle.None;field.ReadOnly=!editable;field.Cursor=editable?Cursors.IBeam:Cursors.Hand;
   field.BackColor=panel;field.ForeColor=textInk;field.MaxLength=100;field.ShortcutsEnabled=true;
   field.TextChanged+=delegate{Invalidate();OnTextChanged(EventArgs.Empty);if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);};
   field.Click+=delegate{if(!editable)OpenList();};
   PreviewKeyDown+=delegate(object sender,PreviewKeyDownEventArgs key){
    if(!editable&&(key.KeyCode==Keys.Down||key.KeyCode==Keys.Up||key.KeyCode==Keys.Enter))key.IsInputKey=true;
   };
   KeyEventHandler keys=(s,e)=>{
    if(e.KeyCode==Keys.F4||e.Alt&&e.KeyCode==Keys.Down||!editable&&(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space)){e.SuppressKeyPress=true;OpenList();}
    else if((e.KeyCode==Keys.Down||e.KeyCode==Keys.Up)&&Items.Count>0){e.SuppressKeyPress=true;SelectedIndex=Math.Max(0,Math.Min(Items.Count-1,SelectedIndex+(e.KeyCode==Keys.Down?1:-1)));}
   };
   field.KeyDown+=keys;KeyDown+=keys;
   if(!editable){field.Visible=false;TabStop=true;AccessibleRole=AccessibleRole.ComboBox;}
   GotFocus+=delegate{Invalidate();};LostFocus+=delegate{Invalidate();};
   field.GotFocus+=delegate{Invalidate();};field.LostFocus+=delegate{Invalidate();};
   Controls.Add(field);ThemeMenu(pop);Cursor=Cursors.Hand;
   Click+=delegate{if(!editable)Focus();OpenList();};Disposed+=delegate{pop.Dispose();};
  }
  protected override void OnLayout(LayoutEventArgs e){
   base.OnLayout(e);if(field!=null)field.SetBounds(Px(9),Math.Max(0,(Height-field.PreferredHeight)/2),Math.Max(1,Width-Px(37)),field.PreferredHeight);
  }
  void OpenList(){
   if(Items.Count==0||pop.Visible)return;
   while(pop.Items.Count>0)pop.Items[0].Dispose();
   pop.MinimumSize=new Size(Width,0);
   for(int i=0;i<Items.Count;i++){
    int index=i;var row=new ToolStripMenuItem(Items[i].Replace("&","&&")){Checked=i==SelectedIndex};
    row.Click+=delegate{if(index<Items.Count)SelectedIndex=index;};
    pop.Items.Add(row);
   }
   pop.Show(this,0,Height+Px(4));
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;
   if((glass||daylight)&&Parent is DialogFrame){
    var state=g.Save();
    g.TranslateTransform(-Left,-Top);
    using(var args=new PaintEventArgs(g,Bounds))InvokePaintBackground(Parent,args);
    g.Restore(state);
   }else g.Clear(Parent==null?bg:Parent.BackColor);
   g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var shape=Curve(new Rectangle(1,1,Width-3,Height-3),Px(7)))
   using(var fill=new SolidBrush(panel))
   using(var edge=new Pen(ContainsFocus?mint:Tint(panel,textInk,15))){
    var box=new Rectangle(1,1,Width-3,Height-3);
    if(glass)Pane(g,box,panel,false,Px(7));
    else if(daylight)DayCard(g,box,false,false,Px(7));
    else g.FillPath(fill,shape);
    g.DrawPath(edge,shape);
   }
   if(field.ReadOnly)DrawCaption(g,Text,new Rectangle(Px(9),0,Width-Px(37),Height),Enabled?ForeColor:Color.Gray,ContentAlignment.MiddleLeft);
   int x=Width-Px(15),y=Height/2;
   using(var pen=new Pen(Enabled?mint:Color.Gray,1.5f*scale))g.DrawLines(pen,new[]{new Point(x-Px(4),y-2),new Point(x,y+Px(3)),new Point(x+Px(4),y-2)});
  }
 }
}
