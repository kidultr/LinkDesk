using System.Diagnostics;
using System;
using System.IO;
using System.Drawing;
using System.ComponentModel;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text;
using System.Security.Cryptography;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
partial class LinkDesk {
 static readonly Icon appIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 static Icon TrayImage(){
  using(var data=typeof(LinkDesk).Assembly.GetManifestResourceStream("LinkDesk.ico"))
   return new Icon(data,SystemInformation.SmallIconSize);
 }
 static void ScaleWindow(Form f){
  using(var g=f.CreateGraphics()){
   float factor=g.DpiX/96f;
   if(factor!=1f)f.Scale(new SizeF(factor,factor));
  }
 }
 static string title {get{return T("硬链接助手","Hard Link Manager")+" · LinkDesk";}}
 const string K="kernel32.dll";
 [DllImport(K,CharSet=CharSet.Unicode,SetLastError=true)] static extern bool CreateHardLink(string dest,string source,IntPtr zero);
 [DllImport(K,CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
 static extern IntPtr FindFirstFileNameW(string path,uint flags,ref uint length,[Out] char[] name);
 [DllImport(K,CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
 static extern bool FindNextFileNameW(IntPtr h,ref uint length,[Out] char[] name);
 [DllImport(K)] static extern bool FindClose(IntPtr h);
 [DllImport(K,CharSet=CharSet.Unicode,SetLastError=true)] static extern bool MoveFileEx(string from,string dest,int flags);
 [DllImport("shell32.dll")] static extern void SHChangeNotify(int id,uint flags,IntPtr a,IntPtr b);
 // Reuse only the names in the last complete parent chain, never its security decisions.
 static string Check(string p,List<DirectoryInfo> parents=null){
  var a=File.GetAttributes(p);
  if((a&(FileAttributes.ReparsePoint|FileAttributes.Directory|FileAttributes.Offline))!=0)throw new IOException(T("仅支持本机普通文件","Only regular local files are supported."));
  string root=Path.GetPathRoot(p);
  var drive=new DriveInfo(root);
  if(drive.DriveType!=DriveType.Fixed || drive.DriveFormat!="NTFS")throw new IOException(T("请使用本地 NTFS 分区","Choose a local NTFS volume."));
  var dir=Directory.GetParent(p);
  if(parents!=null && parents.Count>0 && dir!=null && parents[0].FullName==dir.FullName){
   for(int i=0;i<parents.Count;i++){
    parents[i].Refresh();
    CheckParent(parents[i]);
   }
  }else{
   if(parents!=null)parents.Clear();
   try{
    for(;dir!=null;dir=dir.Parent){
     CheckParent(dir);
     if(parents!=null)parents.Add(dir);
    }
   }catch{
    if(parents!=null)parents.Clear();
    throw;
   }
  }
  return root;
 }
 static void CheckParent(DirectoryInfo dir){
  if((dir.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException(T("跳过重定向目录","Redirected folders are skipped."));
 }
 // BY_HANDLE_FILE_INFORMATION uses 32-bit DWORDs and three FILETIMEs.
 [StructLayout(LayoutKind.Sequential)]
 struct FileInformation {
  public uint Attributes;
  public System.Runtime.InteropServices.ComTypes.FILETIME Created,Accessed,Written;
  public uint VolumeSerial,SizeHigh,SizeLow,NumberOfLinks,IndexHigh,IndexLow;
 }
 [DllImport(K,SetLastError=true)]
 static extern bool GetFileInformationByHandle(SafeFileHandle file,out FileInformation info);

 // Only the prompt needs a count. Never use it for the two path-set checks.
 static bool HasMultipleLinks(string p){
  Check(p);
  try{
   using(var file=File.Open(p,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
    FileInformation info;
    if(GetFileInformationByHandle(file.SafeFileHandle,out info) && info.NumberOfLinks!=0)
     return info.NumberOfLinks>1;
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
  // Enumeration may still work when opening a read handle is denied.
  return Links(p).Count>1;
 }

 static List<string> Links(string p){
  var paths=new List<string>();
  string root=Check(p).TrimEnd('\\');
  // Reuse the UTF-16 output buffer across all names, including long aliases.
  var buf=new char[32768];
  uint len=(uint)buf.Length;
  var h=FindFirstFileNameW(p,0,ref len,buf);
  if(h==new IntPtr(-1))throw new Win32Exception();
  try{
   do{
    int end=Array.IndexOf(buf,'\0');
    if(end<0)throw new IOException(T("无法读取完整的硬链接路径。","Could not read the full link path."));
    paths.Add(root+new string(buf,0,end));
    len=(uint)buf.Length;
   }while(FindNextFileNameW(h,ref len,buf));
   const int ErrorHandleEof=38;
   int e=Marshal.GetLastWin32Error();
   if(e!=ErrorHandleEof)throw new Win32Exception(e);
  }finally{FindClose(h);}
  return paths;
 }
 static string Collision {get{return T("同名文件已存在，未覆盖","Name already in use. Nothing was overwritten.");}}
 static string LinkUnlessExists(string p,string dir,string targetRoot,List<DirectoryInfo> parents=null){
  string sourceRoot=Check(p,parents);
  string dest=Path.Combine(dir,Path.GetFileName(p));
  if(!String.Equals(sourceRoot,targetRoot,StringComparison.OrdinalIgnoreCase))
   throw new IOException(T("跨盘，已跳过","Skipped a file on a different volume."));
  if(File.Exists(dest)||Directory.Exists(dest))return null;
  if(!CreateHardLink(dest,p,IntPtr.Zero))throw new Win32Exception();
  return dest;
 }

 static string Link(string p,string dir){
  string dest=LinkUnlessExists(p,dir,Path.GetPathRoot(dir));
  if(dest==null)throw new IOException(Collision);
  return dest;
 }

 static bool TryBatchItem(string file,string dir,string root,List<string> errors,List<DirectoryInfo> parents){
  try{
   if(LinkUnlessExists(file,dir,root,parents)!=null)return true;
   errors.Add(file+"  —  "+Collision);
  }catch(Exception ex){errors.Add(file+"  —  "+ex.Message);}
  return false;
 }
 static int LinkBatch(System.Collections.IEnumerable files,string dir,List<string> errors){
  string root=Path.GetPathRoot(dir);
  int created=0;
  foreach(string file in files)if(TryBatchItem(file,dir,root,errors,null))created++;
  return created;
 }
 static void ReportBatch(string p,int n,List<string> errors){
  string result=string.Format(T("已创建 {0} 个硬链接，跳过 {1} 项。","Links created: {0} · Skipped: {1}"),n,errors.Count);
  if(errors.Count>0)Show(result,String.Join("\r\n",errors));
  else if(tray==null)MessageBox.Show(result,title);
  else tray.ShowBalloonTip(1800,result,p+T(" · 编辑前先转为独立文件"," · Make an independent copy before editing."),ToolTipIcon.Info);
 }

 // A single UI-thread job. Clipboard data and the confirmed destination are immutable for its lifetime.
 sealed class PasteJob {
  readonly System.Collections.Specialized.StringCollection files;
  readonly List<DirectoryInfo> paths=new List<DirectoryInfo>();
  readonly string root;
  public readonly string Destination;
  public readonly List<string> Errors=new List<string>();
  public int Created,Index;
  public PasteJob(System.Collections.Specialized.StringCollection files,string dir){
   this.files=files;
   Destination=dir;
   root=Path.GetPathRoot(dir);
  }
  public bool Step(){
   // Roughly 12 ms between message-loop turns. Never interrupt a file operation.
   long until=Stopwatch.GetTimestamp()+Stopwatch.Frequency/85;
   CheckDirectory(Destination);
   do{
    if(TryBatchItem(files[Index],Destination,root,Errors,paths))Created++;
    Index++;
   }while(Index<files.Count && Stopwatch.GetTimestamp()<until);
   return Index==files.Count;
  }
  public string Progress(){return T("正在创建硬链接 · ","Creating links · ")+Index+" / "+files.Count;}
 }

 static PasteJob pending;
 static Label batchStatus;
 static string previousStatus;
 static long nextProgress;
 static bool exitAfterBatch;
 [DllImport(U,SetLastError=true)]static extern bool PostMessage(IntPtr w,uint msg,IntPtr a,IntPtr b);

 static void RequestExit(){
  if(pending==null)Application.ExitThread();
  else exitAfterBatch=true;
 }
 static void StartBatch(System.Collections.Specialized.StringCollection files,string dir){
  if(pending!=null)throw new InvalidOperationException(T("已有任务正在执行。","A task is already running."));
  pending=new PasteJob(files,dir);
  previousStatus=batchStatus.Text;
  batchStatus.Text=pending.Progress();
  nextProgress=Stopwatch.GetTimestamp()+Stopwatch.Frequency/4;
  Application.Idle+=ContinueBatch;
 }
 static void ContinueBatch(object sender,EventArgs e){
  // Unsubscribe while working: a modal message loop must never re-enter this job.
  Application.Idle-=ContinueBatch;
  var job=pending;
  try{
   if(!job.Step()){
    long now=Stopwatch.GetTimestamp();
    if(now>=nextProgress){
     batchStatus.Text=job.Progress();
     nextProgress=now+Stopwatch.Frequency/4;
    }
    // Wake this thread with WM_NULL. Input, paint and timers run before the next idle slice.
    if(!PostMessage(IntPtr.Zero,0,IntPtr.Zero,IntPtr.Zero))throw new Win32Exception();
    Application.Idle+=ContinueBatch;
    return;
   }
   ReportBatch(job.Destination,job.Created,job.Errors);
  }catch(Exception ex){
   MessageBox.Show(string.Format(T("任务已停止，已创建 {0} 项。\n","Task stopped. Links created: {0}.\n"),job.Created)+ex.Message,title);
  }
  pending=null;
  batchStatus.Text=previousStatus;
  previousStatus=null;
  if(exitAfterBatch)Application.ExitThread();
 }

 const int VerifyBufferSize=32*1024;
 static string Hash(Stream s){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(s));}
 static bool Split(string p){
  var paths=Links(p);
  if(paths.Count<2)return false;return CopyChecked(p,paths);}
 static bool CopyChecked(string p,List<string> paths){
  if((File.GetAttributes(p)&(FileAttributes.ReadOnly|FileAttributes.Encrypted))!=0)throw new IOException(T("只读或加密文件不处理","Read-only and encrypted files are not supported."));
  string temp=Path.Combine(Path.GetDirectoryName(p),".linkdesk-"+Guid.NewGuid().ToString("N")+".tmp");
  bool created=false;
  using(var src=new FileStream(p,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete,VerifyBufferSize)){
   try{
    File.Copy(p,temp,false);created=true;
    using(var other=new FileStream(temp,FileMode.Open,FileAccess.Read,FileShare.Read,VerifyBufferSize))
     if(Hash(src)!=Hash(other))throw new IOException(T("副本校验失败","Copy verification failed."));
    if(!new HashSet<string>(paths).SetEquals(Links(p)))throw new IOException(T("文件路径发生变化，请重试","File paths changed. Please try again."));
    src.Dispose();
    if(!MoveFileEx(temp,p,9))throw new Win32Exception();
    created=false;
   }finally{if(created)File.Delete(temp);}
  }
  return true;
 }
 static string[] verbs={"paste","list","split"};
 static string[] labels {get{return new[]{T("粘贴为硬链接","Paste as hard link"),T("查看硬链接关系","Show hard links"),T("转为独立文件","Make independent copy")};}}
 static string Key(int i){return @"Software\Classes\"+(i==0?@"Directory\Background":@"*")+@"\shell\LinkDeskProject_"+verbs[i];}
 static string Cmd(int i){return "\""+Application.ExecutablePath+"\" "+verbs[i]+" \""+(i==0?"%V":"%1")+"\"";}
 static void Install(bool add){
  for(int i=0;i<3;i++){
   using(var old=Registry.CurrentUser.OpenSubKey(Key(i))){
    if(old!=null && (string)old.GetValue("LinkDeskOwner")!=Application.ExecutablePath)throw new IOException(T("存在其他安装，请先从原位置卸载。","Remove the menu from the original installation first."));
   }
  }
  for(int i=0;i<3;i++){
   if(!add){Registry.CurrentUser.DeleteSubKeyTree(Key(i),false);continue;}
   using(var key=Registry.CurrentUser.CreateSubKey(Key(i))){
    key.SetValue("LinkDeskOwner",Application.ExecutablePath);
    key.SetValue("",labels[i]);key.SetValue("Icon",Application.ExecutablePath+",0");
    if(i>0)key.SetValue("MultiSelectModel","Single");
    using(var sub=key.CreateSubKey("command"))sub.SetValue("",Cmd(i));
   }
  }
  SHChangeNotify(0x8000000,0,IntPtr.Zero,IntPtr.Zero);
 }
 static bool Yes(string msg){
  using(var f=new Form{Text=title,Icon=appIcon,AutoScaleMode=AutoScaleMode.None,StartPosition=FormStartPosition.CenterScreen,
     BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,Font=Body}){
   var area=Screen.FromPoint(Cursor.Position).WorkingArea;
   float scale;
   using(var g=f.CreateGraphics())scale=g.DpiX/96f;
   int pad=(int)(22*scale),w=Math.Min((int)(500*scale),area.Width-4*pad),bh=(int)(36*scale),bw=(int)(98*scale);
   int gap=(int)(10*scale);
   var body=new Panel{Left=pad,Top=pad,Width=w-2*pad,AutoScroll=true};
   var label=new Label{AutoSize=true,MaximumSize=new Size(body.Width-SystemInformation.VerticalScrollBarWidth,0),UseMnemonic=false,Text=msg,ForeColor=Color.FromArgb(23,48,60)};
   body.Controls.Add(label);
   body.Height=Math.Min(label.PreferredHeight+gap,Math.Max(bh,area.Height-6*pad-bh));
   f.ClientSize=new Size(w,body.Bottom+bh+pad+gap);
   var no=new Button{Text=T("否(&N)","&No"),DialogResult=DialogResult.No,Width=bw,Height=bh,Left=w-pad-bw,Top=body.Bottom+gap,UseVisualStyleBackColor=true};
   var yes=new Button{Text=T("是(&Y)","&Yes"),DialogResult=DialogResult.Yes,Width=bw,Height=bh,Left=no.Left-gap-bw,Top=no.Top,BackColor=Accent,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
   f.Controls.AddRange(new Control[]{body,no,yes});
   f.AcceptButton=no;f.CancelButton=no;f.ActiveControl=no;
   return f.ShowDialog()==DialogResult.Yes;
  }
 }
 static void Show(string heading,string text){
  using(var f=new Form{Icon=appIcon,AutoScaleMode=AutoScaleMode.None,Text=heading,Width=800,Height=410,StartPosition=FormStartPosition.CenterScreen,Font=Body}){
   f.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Both,BackColor=Color.White,Text=text,WordWrap=false});
   ScaleWindow(f); f.ShowDialog();
  }
 }
 static void CheckDirectory(string p){
  for(var d=new DirectoryInfo(p);d!=null;d=d.Parent)
   if((d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException(T("请使用本地普通目录。","Select a regular local folder."));
 }
 static void Run(string op,string p,bool confirmTarget=true){
  if(op=="paste"){
   var files=Clipboard.GetFileDropList();CheckDirectory(p);
   if(files.Count==0)throw new IOException(T("请先在资源管理器中用 Ctrl+C 复制文件。","Copy files in File Explorer with Ctrl+C first."));
   if((files.Count>10 || confirmTarget) && !Yes(string.Format(T("将 {0} 项链接到以下文件夹？\n{1}\n\n硬链接共享内容。如需单独编辑，请先转为独立文件。\n同名文件和文件夹会跳过。","Create hard links in this folder? Items: {0}\n{1}\n\nLinks share file contents. Make an independent copy to edit separately. Existing names will be skipped."),files.Count,p)))return;
   if(files.Count>10 && tray!=null){
    StartBatch(files,p);
    return;
   }
   var errors=new List<string>();
   int n=LinkBatch(files,p,errors);
   ReportBatch(p,n,errors);
  }else if(op=="list"){
   var paths=Links(p);Show(string.Format(T("共 {0} 个路径","Paths: {0}"),paths.Count)+" · "+title,String.Join("\r\n\r\n",paths));
  }else if(op=="split"){
   if(!HasMultipleLinks(p)){MessageBox.Show(T("已经是独立文件。","This file is already independent."),title);return;}
   if(Yes(string.Format(T("请先关闭正在编辑此文件的程序。\n\n仅将下列路径转为独立副本？\n{0}\n\n将额外占用约 {1:N2} MB。其他路径保留原内容。","Close any editors using this file first.\n\nMake only this path independent?\n{0}\n\nThe copy requires about {1:N2} MB of extra space. All other links will keep their original contents."),p,new FileInfo(p).Length/1048576.0))&&Split(p))MessageBox.Show(T("已转为独立文件，可以编辑。","The copy is now independent. You can edit it separately."),title);
  }
 }
 static void Test(){
  string dir=Path.Combine(Application.StartupPath,Guid.NewGuid().ToString());
  string dst=Directory.CreateDirectory(Path.Combine(dir,"项目 空格")).FullName;
  string p=Path.Combine(dir,"样本 & 1.pdf"),q=Path.Combine(dir,"样本2.dwg");
  try{
  File.WriteAllText(p,"original");File.WriteAllText(q,"second");
  string a=Link(p,dst),b=Link(q,dst);
  if(Links(a).Count!=2||Links(b).Count!=2)throw new Exception("count");
  bool skipped=false;try{Link(p,dst);}catch(IOException){skipped=true;}
  if(!skipped)throw new Exception("collision");
  bool locked=false;using(var held=File.OpenWrite(p)){try{Split(a);}catch(IOException){locked=true;}}
  if(!locked||Links(a).Count!=2)throw new Exception("lock");
  if(!Split(a)||Split(a)||Links(p).Count!=1||File.ReadAllText(a)!="original")throw new Exception("split");
  File.WriteAllText(a,"edit");if(File.ReadAllText(p)!="original")throw new Exception("edit");
  File.Delete(q);if(File.ReadAllText(b)!="second")throw new Exception("delete");
  }finally{foreach(string x in new[]{p,q,Path.Combine(dst,Path.GetFileName(p)),Path.Combine(dst,Path.GetFileName(q))})File.Delete(x);Directory.Delete(dst);Directory.Delete(dir);}
 }
 [ComImport,Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Services { [PreserveSig]int QueryService(ref Guid service,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out Browser result); }
 [ComImport,Guid("000214E2-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Browser { [PreserveSig]int GetWindow(out IntPtr hwnd); }
 const string U="user32.dll";
 [DllImport(U)]static extern IntPtr GetForegroundWindow();
 [DllImport(U,CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr w,StringBuilder b,int n);
 [DllImport(U)]static extern bool IsWindowVisible(IntPtr w);
 [DllImport(U,SetLastError=true)]static extern bool RegisterHotKey(IntPtr w,int id,uint flags,uint key);
 [DllImport(U)]static extern bool UnregisterHotKey(IntPtr w,int id);
 delegate void Notice(IntPtr h,uint e,IntPtr w,int obj,int child,uint tid,uint t);
 [DllImport(U)]static extern IntPtr SetWinEventHook(uint a,uint b,IntPtr mod,Notice cb,uint pid,uint tid,uint flags);
 [DllImport(U)]static extern bool UnhookWinEvent(IntPtr h);
 static bool Explorer(IntPtr w){
  var b=new StringBuilder(100);GetClassName(w,b,100);return b.ToString()=="CabinetWClass";
 }
 // Automation interfaces: ieframe.dll and shell32.dll type libraries.
 [ComImport,Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")]
 class ShellWindows {}
 [ComImport,Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"),InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
 interface WindowsList {
  [DispId(1610743808)] int Count {get;}
  [DispId(0)] [return:MarshalAs(UnmanagedType.IDispatch)] object Item([MarshalAs(UnmanagedType.Struct)]object index);
 }
 [ComImport,Guid("D30C1661-CDAF-11D0-8A3E-00C04FC9E26E"),InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
 interface WebWindow {
  [DispId(-515)] long HWND {get;}
  [DispId(203)] object Document { [return:MarshalAs(UnmanagedType.IDispatch)] get;}
 }
 [ComImport,Guid("E7A1AF80-4D96-11CF-960C-0080C7F4EE85"),InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
 interface FolderView {
  [DispId(1610743810)] ShellFolder Folder {get;}
  [DispId(1610743811)] Selection SelectedItems();
 }
 [ComImport,Guid("F0D2D8EF-3890-11D2-BF8B-00C04FB93661"),InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
 interface ShellFolder {
  [DispId(1610809344)] ShellItem Self {get;}
 }
 [ComImport,Guid("744129E0-CBE5-11CE-8350-444553540000"),InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
 interface Selection {
  [DispId(1610743808)] int Count {get;}
  [DispId(1610743811)] ShellItem Item([MarshalAs(UnmanagedType.Struct)]object index);
 }
 [ComImport,Guid("FAC32C80-CBE4-11CE-8350-444553540000"),InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
 interface ShellItem {
  [DispId(1610743812)] string Path {get;}
 }

 // Keep each returned COM reference for this lookup only. Casts are not new references.
 sealed class ShellQuery:IDisposable{
  readonly List<object> refs=new List<object>(12);
  public T Own<T>(T value) where T:class{
   if(value!=null && Marshal.IsComObject(value))refs.Add(value);
   return value;
  }
  public void Dispose(){
   for(int i=refs.Count-1;i>=0;i--)Marshal.ReleaseComObject(refs[i]);
  }
  bool Active(WebWindow item){
   var sid=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
   var iid=typeof(Browser).GUID;
   Browser br;IntPtr handle;
   int hr=((Services)item).QueryService(ref sid,ref iid,out br);
   Own(br);
   return hr==0 && br!=null && br.GetWindow(out handle)==0 && IsWindowVisible(handle);
  }
  public FolderView Resolve(IntPtr w,out bool multiple){
   var windows=(WindowsList)Own(new ShellWindows());
   var matches=new List<WebWindow>();
   int count=windows.Count;
   for(int i=0;i<count;i++){
    var item=Own(windows.Item(i)) as WebWindow;
    if(item!=null && item.HWND==w.ToInt64())matches.Add(item);
   }
   if(count!=windows.Count)throw new IOException(T("资源管理器窗口发生变化，请重试。","The File Explorer window changed. Try again."));
   multiple=matches.Count>1;
   if(multiple)matches.RemoveAll(x=>!Active(x));
   if(matches.Count!=1)throw new IOException(T("无法确定当前标签页，请在单独的资源管理器窗口中打开目标目录。","Cannot identify the active tab. Open the folder in a separate File Explorer window."));
   return (FolderView)Own(matches[0].Document);
  }
 }
 static string Target(IntPtr w,bool file,out bool multiple){
  using(var query=new ShellQuery()){
   var doc=query.Resolve(w,out multiple);
   string folder=query.Own(query.Own(doc.Folder).Self).Path;
   if(String.IsNullOrEmpty(folder)||folder.Length<3||folder[1]!=':'||!Directory.Exists(folder))
    throw new IOException(T("请进入本地磁盘的普通文件夹。","Open a regular folder on a local drive."));
   if(!file)return folder;
   var items=query.Own(doc.SelectedItems());
   if(items.Count!=1)throw new IOException(T("请先选中一个文件。","Select one file first."));
   string p=query.Own(items.Item(0)).Path;
   Check(p);
   return p;
  }
 }

 static NotifyIcon tray;
 class Quick:NativeWindow,IDisposable{
  uint[] keys={86,73,68};bool[] registered=new bool[3];bool busy,enabled,warned;
  IntPtr hook;Notice callback;
  public Quick(){
   CreateHandle(new CreateParams{Caption="LinkDesk Quick"});
   callback=delegate{RefreshKeys();};
   hook=SetWinEventHook(3,3,IntPtr.Zero,callback,0,0,0);
   if(hook==IntPtr.Zero)throw new IOException(T("无法启用窗口切换通知。","Could not monitor window changes."));
   RefreshKeys();
  }
  public void RefreshKeys(){
   bool next=allowKeys && Explorer(GetForegroundWindow());
   if(next==enabled)return;enabled=next;
   for(int i=0;i<3;i++){
    if(next){
     registered[i]=RegisterHotKey(Handle,101+i,0x4003,keys[i]);
     if(!registered[i]&&!warned){warned=true;tray.ShowBalloonTip(4000,title,"Ctrl+Alt+"+(char)keys[i]+T(" 注册失败，请检查权限或键位冲突。"," is unavailable. Check permissions and shortcut conflicts."),ToolTipIcon.Warning);}
    }else if(registered[i]){UnregisterHotKey(Handle,101+i);registered[i]=false;}
   }
  }
  protected override void WndProc(ref Message m){
   if(m.Msg!=0x312){base.WndProc(ref m);return;}
   int i=m.WParam.ToInt32()-101;var w=GetForegroundWindow();
   if(i<0||i>2||busy||pending!=null||!Explorer(w))return;
   busy=true;
   try{
    bool multiple;
    string p=Target(w,i!=0,out multiple);
    if(w!=GetForegroundWindow())return;
    Run(verbs[i],p,multiple);
   }catch(Exception e){MessageBox.Show(e.Message,title);}
   finally{busy=false;RefreshKeys();}
  }
  public void Dispose(){UnhookWinEvent(hook);for(int i=0;i<3;i++)UnregisterHotKey(Handle,101+i);DestroyHandle();}
 }
 static bool allowKeys=true;
 static Quick keys;
 static string startup=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string runCmd="\""+Application.ExecutablePath+"\" silent";
 static string legacy="\""+Path.Combine(Application.StartupPath,@"Quick\LinkDeskQuick.exe")+"\" silent";
 static string ReadStartup(){
  using(var key=Registry.CurrentUser.OpenSubKey(startup))return key==null?null:key.GetValue("LinkDeskQuick") as string;
 }
 static void SetStartup(bool on){
  using(var key=Registry.CurrentUser.CreateSubKey(startup)){
   var value=key.GetValue("LinkDeskQuick") as string;
   if(value!=null && value!=runCmd && value!=legacy)throw new IOException(T("已有其他路径的快捷键助手，请先在原程序取消登录启动。","Disable startup in the original installation first."));
   if(on)key.SetValue("LinkDeskQuick",runCmd);else key.DeleteValue("LinkDeskQuick",false);
  }
 }
 static bool Menus(){
  for(int i=0;i<3;i++)using(var k=Registry.CurrentUser.OpenSubKey(Key(i)+@"\command"))
   if(k==null || (string)k.GetValue("")!=Cmd(i))return false;
  return true;
 }
 static void Start(bool silent){
  bool created;
  using(var mutex=new System.Threading.Mutex(true,@"Local\LinkDeskQuick89",out created)){
   if(!created){MessageBox.Show(T("助手已在运行。双击托盘图标打开面板；若旧版快捷键助手仍在运行，请先退出旧版。","LinkDesk is already running. Double-click its tray icon to open it. If an older helper is running, exit it first."),title);return;}
   using(var trayIcon=TrayImage()) using(tray=new NotifyIcon{Icon=trayIcon,Text=title,Visible=true}){
    try{
     if(ReadStartup()==legacy)SetStartup(true);
    }catch(Exception e){if(!silent)MessageBox.Show(T("无法检查或迁移旧启动项：","Could not migrate the old startup entry. ")+e.Message,title);}
    try{keys=new Quick();}catch(Exception e){allowKeys=false;MessageBox.Show(e.Message,title);}
    try{
     using(var f=Panel()){
      EventHandler open=delegate{f.Show();f.WindowState=FormWindowState.Normal;f.Activate();};
      var m=new ContextMenuStrip();
      m.Items.Add(T("打开主面板","Open LinkDesk"),null,open);
      m.Items.Add(T("退出程序","Quit LinkDesk"),null,delegate{RequestExit();});
      tray.ContextMenuStrip=m;tray.DoubleClick+=open;
      if(!silent)f.Show();
      Application.Run();
     }
    }finally{if(keys!=null)keys.Dispose();}
   }
  }
 }
 [STAThread]static int Main(string[] args){
  Application.EnableVisualStyles();
  english=ReadLanguage();
  bool batch=args.Length==1 && (args[0]=="test"||args[0]=="check"||args[0]=="ui");
  try{
   if(args.Length==0 || (args.Length==1 && args[0]=="silent"))Start(args.Length==1);
   else if(args[0]=="ui"){ using(var icon=TrayImage()){if(icon.Width<16)throw new Exception("icon");}
    CheckPanel();
   }
   else if(args.Length==2 && Array.IndexOf(verbs,args[0])>=0)Run(args[0],args[1]);
   else if(args[0]=="test")Test();
   else if(args[0]=="check"){if(Links(Application.ExecutablePath).Count<1)throw new Exception("enumeration");string tmp=Path.Combine(Application.StartupPath,Guid.NewGuid()+".txt");try{File.WriteAllText(tmp,"check");CopyChecked(tmp,Links(tmp));if(File.ReadAllText(tmp)!="check")throw new Exception("content");}finally{File.Delete(tmp);}}
   else return 2;
   if(batch)File.WriteAllText(args[0]+".log","PASS");return 0;
  }catch(Exception ex){if(batch)File.WriteAllText(args[0]+".log",ex.ToString());else MessageBox.Show(ex.Message,title);return 1;}
 }
}
