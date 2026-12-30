using System;
using System.Windows.Forms;
using Microsoft.Win32;

partial class LinkDesk {
 const string Preferences=@"Software\LinkDesk";
 static bool english;
 static string T(string zh,string en){return english?en:zh;}
 static bool ReadLanguage(){
  try{
   using(var key=Registry.CurrentUser.OpenSubKey(Preferences)){
    var value=key==null?null:key.GetValue("Language") as string;
    if(value=="en"||value=="zh")return value=="en";
   }
  }catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}catch(System.IO.IOException){}
  return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="zh";
 }
 static void SaveLanguage(bool en){
  using(var key=Registry.CurrentUser.CreateSubKey(Preferences))key.SetValue("Language",en?"en":"zh");
  english=en;
  // Only rename commands owned by this installation. Never recreate uninstalled verbs.
  bool changed=false;
  try{
   for(int i=0;i<verbs.Length;i++){
    using(var key=Registry.CurrentUser.OpenSubKey(Key(i),true)){
     if(key==null || !String.Equals(key.GetValue("LinkDeskOwner") as string,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase))continue;
     using(var cmd=key.OpenSubKey("command")){
      if(cmd==null || (string)cmd.GetValue("")!=Cmd(i))continue;
     }
     key.SetValue("",labels[i]);changed=true;
    }
   }
  }finally{
   if(changed)SHChangeNotify(0x8000000,0,IntPtr.Zero,IntPtr.Zero);
  }
 }
 static void LocalizeTray(){
  if(tray==null)return;
  tray.Text=title;
  var menu=tray.ContextMenuStrip;
  if(menu==null)return;
  menu.Items[0].Text=T("打开主面板","Open LinkDesk");
  menu.Items[1].Text=T("退出程序","Quit LinkDesk");
 }
}
