using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class LinkDesk {
 static Color Hex(int rgb){return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
 static readonly Color Ink=Hex(0x142D2E),Muted=Hex(0x54696B),Accent=Hex(0x006D67),Deep=Hex(0x0D4142),
  Line=Hex(0xDFE7E6),Mist=Hex(0xEFF5F4),Paper=Hex(0xFBFCFC),Mint=Hex(0xADFAE2);
 static readonly Font Body=new Font("Microsoft YaHei UI",10f);
 static readonly Font Small=new Font("Microsoft YaHei UI",9f);
 static readonly Font Strong=new Font("Microsoft YaHei UI",11f,FontStyle.Bold);
 static readonly Font Brand=new Font("Segoe UI",16f,FontStyle.Bold);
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

 enum Style { Link, Primary, Action, Language, Tool, Outline }
 class Row:Button {
  public bool Current;
  public string Hint;
  readonly int w,h;
  public string Glyph;
  readonly string key;
  readonly Style style;
  bool hover,pressed;
  public Row(Control parent,string name,int x,int y,int width,int height,Style kind,string icon=null,string shortcut=null){
   w=width;h=height;Glyph=icon;key=shortcut;Name=name;style=kind;
   Bounds=new Rectangle(x,y,w,h);Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;
   BackColor=parent.BackColor;DoubleBuffered=true;parent.Controls.Add(this);
   MouseEnter+=delegate{hover=true;Invalidate();};MouseLeave+=delegate{hover=false;pressed=false;Invalidate();};
   MouseDown+=delegate{pressed=true;Invalidate();};MouseUp+=delegate{pressed=false;Invalidate();};
  }
  public void Set(string text,string hint=null){
   Text=AccessibleName=text;Hint=AccessibleDescription=hint;Invalidate();
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;float s=(float)Width/w;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
   bool primary=style==Style.Primary;
   var fill=pressed?Line:hover?Mist:BackColor;
   if(primary)fill=pressed?Hex(0x092F30):hover?Hex(0x115554):Deep;
   if(style==Style.Language)fill=Current?Accent:hover?Line:Mist;
   Color border=style==Style.Outline||Current?Line:fill;
   if(Focused && ShowFocusCues)border=primary?Mint:Accent;
   Box(g,s,fill,border,0,0,w,h,primary?15:9);
   if(style==Style.Language||style==Style.Outline){
    Write(g,s,Text,style==Style.Outline?Body:Small,Current?Color.White:Ink,0,0,w,h,true);return;
   }
   if(style==Style.Tool){Write(g,s,Glyph,Symbol,hover?Accent:Ink,0,0,w,h,true);return;}
   if(style==Style.Link){
    Write(g,s,Glyph,Symbol,hover?Accent:Muted,4,0,28,h,true);
    Write(g,s,Text,Small,hover?Accent:Muted,38,0,w-38,h);return;
   }
   int top=(h-42)/2;
   if(primary)Box(g,s,Hex(0x205657),Hex(0x326665),18,(h-42)/2,42,42,12);
   Write(g,s,Glyph,Symbol,primary?Mint:Accent,18,0,42,h,true);
   Write(g,s,Text,Strong,primary?Color.White:Ink,76,top-2,w-206,24);
   Write(g,s,Hint,Small,primary?Hex(0xC9E3DF):Muted,76,top+23,w-90,21);
   if(allowKeys){
    Write(g,s,"Ctrl + Alt + "+key,KeyFont,primary?Mint:Muted,w-149,top-1,103,23,true);
   }
   Write(g,s,"\uE76C",Symbol,primary?Mint:Muted,w-42,0,28,h,true);
  }
 }
 class Toggle:CheckBox {
  public Toggle(Control parent,string name,int y,bool on){
   Name=name;Checked=on;Cursor=Cursors.Hand;Bounds=new Rectangle(0,y,516,50);
   DoubleBuffered=true;parent.Controls.Add(this);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;float s=Width/516f;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
   Write(g,s,Text,Body,Enabled?Ink:Muted,2,0,445,50);
   var color=Enabled&&Checked?Accent:Hex(0x879897);
   Box(g,s,color,color,472,14,42,22,11);
   using(var b=new SolidBrush(Color.White))g.FillEllipse(b,(Checked?495:475)*s,17*s,16*s,16*s);
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
  }
 }
 static Label Caption(Control parent,int x,int y,int w,int h,Font font,Color ink,string text=""){
  var label=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),Font=font,ForeColor=ink,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
  parent.Controls.Add(label);return label;
 }
 static void Rule(Control parent,int x,int y,int width){
  parent.Controls.Add(new Panel{Bounds=new Rectangle(x,y,width,1),BackColor=Line});
 }
 static Form Panel(){
  var f=new Form{Icon=appIcon,AutoScaleMode=AutoScaleMode.None,Text="LinkDesk",ClientSize=new Size(572,422),
   FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false,StartPosition=FormStartPosition.CenterScreen,Font=Body,BackColor=Paper};
  var logo=new PictureBox{Bounds=new Rectangle(29,25,32,32),SizeMode=PictureBoxSizeMode.Zoom,Image=appIcon.ToBitmap()};
  f.Controls.Add(logo);f.Disposed+=delegate{logo.Image.Dispose();};
  Caption(f,70,18,118,44,Brand,Ink,"LinkDesk");
  Caption(f,181,24,75,36,KeyFont,Muted,"v2.3.0");
  var zh=new Row(f,"zh",379,25,56,32,Style.Language);
  var en=new Row(f,"en",437,25,56,32,Style.Language);
  var gear=new Row(f,"gear",506,22,38,38,Style.Tool,"\uE713");
  var tips=new ToolTip();f.Disposed+=delegate{tips.Dispose();};
  var home=new Panel{Bounds=new Rectangle(28,83,516,259),Name="home"};
  var prefs=new Panel{Bounds=home.Bounds,Name="prefs"};
  f.Controls.AddRange(new Control[]{home,prefs});
  var actions=new[]{
   new Row(home,"paste",0,0,516,90,Style.Primary,"\uE77F","V"),
   new Row(home,"list",0,99,516,78,Style.Action,"\uE71B","I"),
   new Row(home,"split",0,180,516,78,Style.Action,"\uE8C8","D")
  };
  Rule(home,76,178,424);Rule(home,0,258,516);
  var heading=Caption(prefs,1,0,440,32,Strong,Ink);
  var status=Caption(prefs,1,34,350,30,Small,Muted);
  var menu=new Row(prefs,"menu",385,25,130,38,Style.Outline);
  Rule(prefs,0,78,516);
  var hot=new Toggle(prefs,"hot",85,allowKeys){Enabled=keys!=null};
  var auto=new Toggle(prefs,"auto",135,false);
  try{auto.Checked=ReadStartup()==runCmd;}catch{}
  Rule(prefs,0,193,516);
  var test=new Row(prefs,"test",0,205,165,42,Style.Link,"\uE9D9");
  var exit=new Row(prefs,"exit",379,205,137,42,Style.Link,"\uE7E8");
  Rule(prefs,0,258,516);
  Caption(f,29,352,27,46,Symbol,Accent,"\uE946");
  batchStatus=Caption(f,63,350,480,51,Small,Muted);
  bool settings=false,installed=false;
  Action refresh=delegate{
   try{
    installed=Menus();menu.Enabled=true;
    status.Text=installed?T("已安装 · Windows 11 请查看“显示更多选项”","Installed · Windows 11: Show more options"):T("尚未在当前位置安装","Not installed at this location");
    menu.Set(installed?T("卸载菜单","Remove menu"):T("安装菜单","Install menu"));
   }catch{menu.Enabled=false;status.Text=T("无法读取菜单状态","Cannot read menu status");}
  };
  Action render=delegate{
   zh.Current=!english;en.Current=english;zh.Set("中文");en.Set("EN");
   gear.Glyph=settings?"\uE72B":"\uE713";gear.Set(settings?T("返回","Back"):T("设置","Settings"));
   tips.SetToolTip(gear,gear.Text);tips.SetToolTip(en,"English");tips.SetToolTip(zh,"简体中文");
   home.Visible=!settings;prefs.Visible=settings;
   var names=labels;
   actions[0].Set(names[0],T("复制文件后，选择同一分区的目标文件夹","Copy files, then choose a folder on the same volume."));
   actions[1].Set(names[1],T("查看指向同一文件的所有路径","See every path to the selected file."));
   actions[2].Set(names[2],T("保留当前内容，之后可单独编辑","Edit this copy without changing the other links."));
   heading.Text=T("资源管理器右键菜单","File Explorer context menu");
   hot.Text=T("资源管理器快捷键","File Explorer shortcuts");
   auto.Text=T("登录时启动 LinkDesk","Start LinkDesk at sign-in");
   test.Set(T("运行自测","Run self-test"));exit.Set(T("退出程序","Quit LinkDesk"));
   if(settings)refresh();
   string hint=settings?T("关闭窗口后，双击托盘图标即可重新打开。","Double-click the tray icon to reopen LinkDesk."):
    T("硬链接共享内容。如需单独编辑，请先转为独立文件。","Hard links share content. Make a copy before editing separately.");
   if(pending==null)batchStatus.Text=hint;else previousStatus=hint;
   LocalizeTray();
  };
  Action<bool> select=delegate(bool useEnglish){
   if(english==useEnglish)return;
   try{SaveLanguage(useEnglish);}catch(Exception ex){MessageBox.Show(f,ex.Message,title);}
   render();
  };
  zh.Click+=delegate{select(false);};en.Click+=delegate{select(true);};
  gear.Click+=delegate{settings=!settings;render();};
  hot.CheckedChanged+=delegate{allowKeys=hot.Checked;if(keys!=null)keys.RefreshKeys();foreach(var a in actions)a.Invalidate();};
  auto.Click+=delegate{try{SetStartup(auto.Checked);}catch(Exception e){auto.Checked=!auto.Checked;MessageBox.Show(f,e.Message,title);}};
  exit.Click+=delegate{RequestExit();};
  test.Click+=delegate{
   try{if(pending==null){Test();MessageBox.Show(f,T("样本自测通过。","Self-test passed."),title);}}
   catch(Exception ex){MessageBox.Show(f,ex.Message,title);}
  };
  menu.Click+=delegate{
   try{
    if(pending!=null)return;
    if(Menus()!=installed){refresh();return;}
    if(!installed)Test();
    Install(!installed);
   }catch(Exception ex){MessageBox.Show(f,ex.Message,title);}
   refresh();
  };
  for(int i=0;i<3;i++){
   int k=i;
   actions[i].Click+=delegate{
    try{
     if(pending!=null)return;
     if(k==0){
      using(var dlg=new FolderBrowserDialog{Description=T("选择目标文件夹","Choose the destination folder")})if(dlg.ShowDialog(f)==DialogResult.OK)Run("paste",dlg.SelectedPath);
     }else using(var dlg=new OpenFileDialog{Title=labels[k],DereferenceLinks=false})if(dlg.ShowDialog(f)==DialogResult.OK)Run(verbs[k],dlg.FileName);
    }catch(Exception e){MessageBox.Show(f,e.Message,title);}
   };
  }
  f.FormClosing+=delegate(object sender,FormClosingEventArgs e){if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;f.Hide();}};
  render();ScaleWindow(f);f.ActiveControl=actions[0];return f;
 }
 static void CheckPanel(){
  foreach(bool en in new[]{false,true}){
   english=en;
   using(var f=Panel()){
    if(f.Controls["home"].Controls["paste"].Text!=(en?"Paste as hard link":"粘贴为硬链接") ||
       f.Controls["prefs"].Controls["exit"].Text!=(en?"Quit LinkDesk":"退出程序"))throw new Exception("Language");
    foreach(var name in new[]{"home","prefs"}){
     var page=f.Controls[name];
     foreach(Control c in page.Controls)if(c is Button && !page.ClientRectangle.Contains(c.Bounds))throw new Exception(c.Name);
    }
    for(int i=0;i<3;i++)if(!Cmd(i).Contains(verbs[i]))throw new Exception("Menu");
   }
  }
 }
}
