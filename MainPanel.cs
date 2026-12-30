using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class LinkDesk {
 static Color Gray(int v){return Color.FromArgb(v,v,v);}
 static readonly Color Ink=Gray(36),Muted=Gray(99),Rail=Gray(244),Accent=Color.FromArgb(194,78,38);
 static readonly Font Body=new Font("Microsoft YaHei UI",10f);
 static readonly Font Small=new Font("Microsoft YaHei UI",9f);
 static readonly Font Strong=new Font("Microsoft YaHei UI",10.5f,FontStyle.Bold);
 static readonly Font Heading=new Font("Microsoft YaHei UI",14f,FontStyle.Bold);
 static readonly Font Symbol=new Font(Environment.OSVersion.Version.Build>=22000 || System.IO.File.Exists(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"SegoeIcons.ttf"))?"Segoe Fluent Icons":"Segoe MDL2 Assets",14);
 static readonly Font KeyFont=new Font("Segoe UI",9f);
 static int Px(float scale,int n){return (int)Math.Round(scale*n);}
 static void Write(Graphics g,float s,string text,Font font,Color color,int x,int y,int w,int h,bool center=false){
  TextRenderer.DrawText(g,text,font,new Rectangle(Px(s,x),Px(s,y),Px(s,w),Px(s,h)),color,
    TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|
    TextFormatFlags.EndEllipsis|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
 }
 static void Box(Graphics g,float s,Color fill,Color border,int x,int y,int w,int h,int r){
  float a=x*s+.5f,b=y*s+.5f,c=(x+w)*s-.5f,d=(y+h)*s-.5f,t=Math.Min(2*r*s,Math.Min(c-a,d-b));
  using(var path=new GraphicsPath()){
   path.AddArc(a,b,t,t,180,90);path.AddArc(c-t,b,t,t,270,90);
   path.AddArc(c-t,d-t,t,t,0,90);path.AddArc(a,d-t,t,t,90,90);path.CloseFigure();
   using(var brush=new SolidBrush(fill))g.FillPath(brush,path);
   using(var pen=new Pen(border))g.DrawPath(pen,path);
  }
 }
 class Row:Button {
  public bool Current;
  readonly string Hint,Key;
  readonly int w,h;
  readonly string glyph;
  bool hover,pressed;
  public Row(Control parent,int x,int y,int width,int height,string text,string icon,string hint=null,string key=null){
   w=width;h=height;glyph=icon;Hint=hint;Key=key;Text=text;AccessibleDescription=hint;
   Bounds=new Rectangle(x,y,w,h);Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;
   BackColor=parent.BackColor;DoubleBuffered=true;parent.Controls.Add(this);
   MouseEnter+=delegate{hover=true;Invalidate();};MouseLeave+=delegate{hover=false;pressed=false;Invalidate();};
   MouseDown+=delegate{pressed=true;Invalidate();};MouseUp+=delegate{pressed=false;Invalidate();};
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;float s=(float)Width/w;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
   bool card=Hint!=null,plain=glyph==null;
   var fill=pressed?Gray(224):hover?Gray(237):Current?Gray(228):BackColor;
   var border=Focused&&ShowFocusCues?Accent:card||plain?(hover?Gray(185):Gray(222)):fill;
   Box(g,s,fill,border,0,0,w,h,card?10:7);
   if(plain){Write(g,s,Text,Body,Ink,0,0,w,h,true);return;}
   if(Current)Box(g,s,Accent,Accent,1,10,3,h-20,2);
   Write(g,s,glyph,Symbol,Current?Accent:Ink,card?14:10,0,28,h,true);
   if(!card){Write(g,s,Text,Body,Ink,45,0,w-48,h);return;}
   Write(g,s,Text,Strong,Ink,54,13,230,24);
   Write(g,s,Hint,Small,Muted,54,39,w-70,22);
   if(Key!=null && allowKeys){
    int x=w-137;
    foreach(string part in new[]{"Ctrl","Alt",Key}){
     int width=part=="Ctrl"?39:part=="Alt"?33:26;
     Box(g,s,Gray(248),Gray(218),x,26,width,24,5);
     Write(g,s,part,KeyFont,Muted,x,26,width,24,true);x+=width+4;
    }
   }
   Write(g,s,"\uE76C",Symbol,Muted,w-30,0,22,h,true);
  }
 }
 class Switch:CheckBox {
  public Switch(Control parent,int y,string text,bool on){
   Text=text;Checked=on;Cursor=Cursors.Hand;Bounds=new Rectangle(0,y,460,44);DoubleBuffered=true;parent.Controls.Add(this);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;float s=Width/460f;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
   Write(g,s,Text,Body,Enabled?Ink:Muted,0,0,395,44);
   var color=Enabled&&Checked?Accent:Gray(124);
   Box(g,s,Checked?color:Gray(248),color,414,11,42,22,11);
   using(var b=new SolidBrush(Checked?Color.White:color))g.FillEllipse(b,(Checked?438:418)*s,15*s,14*s,14*s);
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
  }
 }
 static Label Caption(Control parent,string text,int x,int y,int w,int h,Font font,Color ink){
  var label=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),Font=font,ForeColor=ink,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
  parent.Controls.Add(label);return label;
 }
 static Form Panel(){
  var f=new Form{Icon=appIcon,AutoScaleMode=AutoScaleMode.None,Text=title+"  ·  LinkDesk 2.2.1",ClientSize=new Size(680,428),
    FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false,StartPosition=FormStartPosition.CenterScreen,Font=Body,BackColor=Color.White};
  var rail=new Panel{Bounds=new Rectangle(0,0,164,428),BackColor=Rail};
  var home=new Panel{Bounds=new Rectangle(192,0,460,370),Name="home"};
  var prefs=new Panel{Bounds=home.Bounds,Name="prefs"};
  f.Controls.AddRange(new Control[]{rail,home,prefs,new Panel{Bounds=new Rectangle(163,0,1,428),BackColor=Gray(225)}});
  var brand=new PictureBox{Bounds=new Rectangle(20,25,26,26),SizeMode=PictureBoxSizeMode.Zoom,Image=appIcon.ToBitmap()};
  rail.Controls.Add(brand);f.Disposed+=delegate{brand.Image.Dispose();};
  Caption(rail,"LinkDesk",54,20,108,36,Strong,Ink);
  var first=new Row(rail,10,76,144,38,"文件操作","\uE8B7");
  var second=new Row(rail,10,119,144,38,"设置","\uE713");
  var test=new Row(rail,10,330,144,38,"运行自测","\uE9D9");
  var exit=new Row(rail,10,373,144,38,"退出程序","\uE7E8");
  Caption(home,"文件操作",0,17,460,40,Heading,Ink);
  var actions=new[]{
   new Row(home,0,76,460,76,labels[0],"\uE77F","复制文件后，选择同一分区的目标文件夹","V"),
   new Row(home,0,162,460,76,labels[1],"\uE71B","查看所选文件的全部链接路径","I"),
   new Row(home,0,248,460,76,labels[2],"\uE8C8","保留当前内容，之后可单独编辑","D")
  };
  Caption(home,"硬链接共享内容。只想修改其中一份时，请先转为独立文件。",0,333,460,31,Small,Muted);
  batchStatus=Caption(f,"关闭窗口后，双击托盘图标可重新打开。",192,381,460,30,Small,Muted);
  f.Controls.Add(new Panel{Bounds=new Rectangle(192,374,460,1),BackColor=Gray(230)});
  Caption(prefs,"设置",0,17,460,40,Heading,Ink);
  Caption(prefs,"Windows 资源管理器右键菜单",0,73,440,26,Strong,Ink);
  var status=Caption(prefs,"",0,103,460,25,Small,Muted);
  var install=new Row(prefs,0,141,120,36,"安装菜单",null);
  var remove=new Row(prefs,132,141,120,36,"卸载菜单",null);
  Caption(prefs,"Windows 11 中可在“显示更多选项”里找到这些命令。",0,187,460,28,Small,Muted);
  prefs.Controls.Add(new Panel{Bounds=new Rectangle(0,228,460,1),BackColor=Gray(230)});
  var hot=new Switch(prefs,239,"启用 Windows 资源管理器快捷键",allowKeys){Enabled=keys!=null};
  var auto=new Switch(prefs,289,"登录时启动 LinkDesk",false);
  try{auto.Checked=ReadStartup()==runCmd;}catch{}
  Action refresh=delegate{try{status.Text=Menus()?"已安装":"未安装或程序路径已变化";}catch{status.Text="无法读取菜单状态";}};
  Action<bool> page=delegate(bool settings){
   home.Visible=first.Current=!settings;prefs.Visible=second.Current=settings;
   first.Invalidate();second.Invalidate();if(settings)refresh();
  };
  first.Click+=delegate{page(false);};second.Click+=delegate{page(true);};page(false);
  hot.CheckedChanged+=delegate{
   allowKeys=hot.Checked;if(keys!=null)keys.RefreshKeys();
   for(int i=0;i<3;i++){actions[i].Invalidate();}
  };
  auto.Click+=delegate{try{SetStartup(auto.Checked);}catch(Exception e){auto.Checked=!auto.Checked;MessageBox.Show(e.Message,title);}};
  var buttons=new[]{actions[0],actions[1],actions[2],install,remove,test,exit};
  for(int i=0;i<buttons.Length;i++){
   int k=i;
   buttons[i].Click+=delegate{
    try{
     if(k==6){RequestExit();return;}
     if(pending!=null)return;
     if(k==5){Test();MessageBox.Show("样本自测通过。",title);return;}
     if(k>=3){
      if(k==3)Test();
      Install(k==3);refresh();
     }else if(k==0){
      using(var dlg=new FolderBrowserDialog{Description="选择目标项目文件夹"})if(dlg.ShowDialog(f)==DialogResult.OK)Run("paste",dlg.SelectedPath);
     }else using(var dlg=new OpenFileDialog{DereferenceLinks=false})if(dlg.ShowDialog(f)==DialogResult.OK)Run(verbs[k],dlg.FileName);
    }catch(Exception e){MessageBox.Show(e.Message,title);}
   };
  }
  f.FormClosing+=delegate(object sender,FormClosingEventArgs e){if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;f.Hide();}};
  ScaleWindow(f);return f;
 }
}
