using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace IndependentAppshots {
 static class Native {
  [StructLayout(LayoutKind.Sequential)] internal struct RECT { public int L,T,R,B; }
  [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr h);
  [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h,out RECT r);
  [DllImport("user32.dll")] internal static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
  [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr h,int cmd);
  [DllImport("user32.dll")] internal static extern bool UpdateWindow(IntPtr h);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetWindowText(IntPtr h,StringBuilder s,int max);
  [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
  [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
  [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr h,int id);
  [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int k);
  [DllImport("user32.dll")] internal static extern uint GetClipboardSequenceNumber();
  [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  internal static bool KeyDown(int k) { return (GetAsyncKeyState(k)&0x8000)!=0; }
  internal static bool InputsClear() { return !KeyDown(1)&&!KeyDown(2)&&!KeyDown(16)&&!KeyDown(17)&&!KeyDown(18)&&!KeyDown(91)&&!KeyDown(92); }
  internal static uint Pid(IntPtr h) { uint p; GetWindowThreadProcessId(h,out p); return p; }
 }
 sealed class Capture : IDisposable {
  internal Bitmap Image;
  internal string Png, TextFile, Context, Title;
  public void Dispose(){ if(Image!=null) Image.Dispose(); }
 }
 static class CaptureEngine {
  internal static string DirectoryPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AntigravityAppshots-Public","Captures"); } }
  internal static Bitmap Take(IntPtr h) {
   Native.RECT r;
   if(h==IntPtr.Zero||!Native.IsWindow(h)||!Native.IsWindowVisible(h)||Native.IsIconic(h)||!Native.GetWindowRect(h,out r)) throw new InvalidOperationException("Window is unavailable or minimized.");
   int w=r.R-r.L, t=r.B-r.T;
   if(w<20||t<20||w>12288||t>12288||(long)w*t>40000000) throw new InvalidOperationException("Window size is not supported.");
   Bitmap b=new Bitmap(w,t,PixelFormat.Format32bppRgb);
   try {
    bool rendered;
    using(Graphics g=Graphics.FromImage(b)) {
     g.Clear(Color.Black); IntPtr dc=g.GetHdc();
     try { rendered=Native.PrintWindow(h,dc,2); } finally { g.ReleaseHdc(dc); }
    }
    if(!rendered||Blank(b)) throw new InvalidOperationException("The application did not return a usable window image.");
    if(!Native.IsWindow(h)||!Native.IsWindowVisible(h)) throw new InvalidOperationException("Window disappeared.");
    return b;
   } catch { b.Dispose(); throw; }
  }
  internal static bool Blank(Bitmap b) {
   Color first=b.GetPixel(b.Width/2,b.Height/2); if(first.R>6||first.G>6||first.B>6) return false;
   for(int y=1;y<10;y++)for(int x=1;x<10;x++){Color c=b.GetPixel(x*(b.Width-1)/10,y*(b.Height-1)/10);if(c.R>6||c.G>6||c.B>6)return false;}return true;
  }
  internal static string Describe(IntPtr h) {
   var title=new StringBuilder(512); Native.GetWindowText(h,title,title.Capacity); using(Process p=Process.GetProcessById((int)Native.Pid(h))) return "Application: "+p.ProcessName+"\r\nWindow: "+title+"\r\n";
  }
  internal static string ReadText(IntPtr h) {
   StringBuilder result=new StringBuilder(Describe(h));
   AutomationElement root=AutomationElement.FromHandle(h);
   TreeWalker walker=TreeWalker.ControlViewWalker;
   int remaining=180; Stopwatch timer=Stopwatch.StartNew();
   ReadNode(root,walker,result,0,ref remaining,timer);
   return result.ToString();
  }
  static void ReadNode(AutomationElement e,TreeWalker walker,StringBuilder s,int depth,ref int left,Stopwatch timer) {
   if(e==null||depth>10||left--<=0||s.Length>=12000||timer.ElapsedMilliseconds>1400)return;
   try {
    if(e.Current.IsPassword||e.Current.IsOffscreen)return;
    ControlType type=e.Current.ControlType;
    string name=e.Current.Name??"";
    if(type==ControlType.Edit||type==ControlType.Document||type==ControlType.Text||type==ControlType.Button||type==ControlType.Hyperlink||type==ControlType.ListItem||type==ControlType.TabItem){
     if(name.Length>160)name=name.Substring(0,160);
     s.Append(new string(' ',Math.Min(depth,10)*2)).Append(type.ProgrammaticName).Append(": ").AppendLine(name);
     // Only visible read-only document/text controls; never read edit field values.
     if(type==ControlType.Document||type==ControlType.Text){
      object pat;
      if(e.TryGetCurrentPattern(TextPattern.Pattern,out pat)){
       var text=((TextPattern)pat).GetVisibleRanges();
       foreach(var range in text){if(s.Length>11000)break; string value=range.GetText(1000); if(!String.IsNullOrWhiteSpace(value))s.AppendLine(value);}
      }
     }
    }
    for(AutomationElement c=walker.GetFirstChild(e);c!=null&&left>0&&s.Length<12000&&timer.ElapsedMilliseconds<1400;c=walker.GetNextSibling(c))ReadNode(c,walker,s,depth+1,ref left,timer);
   }catch(ElementNotAvailableException){}catch(InvalidOperationException){}
  }
  internal static Capture Run(IntPtr h,bool withText) {
   Capture c=new Capture();
   try {
    uint pid=Native.Pid(h);c.Title=Describe(h);c.Image=Take(h);
    if(Native.Pid(h)!=pid)throw new InvalidOperationException("Window changed during capture.");
    if(withText) {
     Task<string> t=Task.Factory.StartNew(()=>ReadText(h));
     try { if(t.Wait(1800)) c.Context=t.Result; else c.Context=c.Title+"(Accessibility scan timed out.)"; } catch { c.Context=c.Title+"(Accessibility scan unavailable.)"; }
    }
    if(Native.Pid(h)!=pid)throw new InvalidOperationException("Window changed during capture.");
    Directory.CreateDirectory(DirectoryPath);
    string stem=Path.Combine(DirectoryPath,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
    c.Png=stem+".png"; c.Image.Save(c.Png,ImageFormat.Png);
    if(withText&&!String.IsNullOrEmpty(c.Context)) { c.TextFile=stem+".txt"; File.WriteAllText(c.TextFile,c.Context,new UTF8Encoding(false));}
    return c;
   }catch{c.Dispose();throw;}
  }
 }
 static class Destination {
  internal static IntPtr Find() {
   var candidates=new List<IntPtr>();
   string expected=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","antigravity","Antigravity.exe");
   foreach(Process p in Process.GetProcessesByName("Antigravity"))using(p){
    try{if(p.MainWindowHandle!=IntPtr.Zero&&Native.IsWindowVisible(p.MainWindowHandle)&&String.Equals(p.MainModule.FileName,expected,StringComparison.OrdinalIgnoreCase))candidates.Add(p.MainWindowHandle);}catch{}
   }
   return candidates.Count==1?candidates[0]:IntPtr.Zero;
  }
  internal static bool NameMatches(string name) { return String.Equals(name,"Message input",StringComparison.OrdinalIgnoreCase)||name=="消息输入"||name=="消息输入框"||name=="消息输入区"; }
  internal static AutomationElement Composer(IntPtr h) {
   var a=AutomationElement.FromHandle(h);
   var found=a.FindAll(TreeScope.Descendants,new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ComboBox)));
   AutomationElement result=null;
   foreach(AutomationElement e in found)try {
    if(!NameMatches(e.Current.Name)||!e.Current.IsEnabled||e.Current.IsOffscreen||e.Current.IsPassword||!e.Current.IsKeyboardFocusable)continue;
    if(result!=null)return null;result=e;
   }catch{}
   return result;
  }
  static bool Same(AutomationElement a,AutomationElement b) { return a!=null&&b!=null&&Automation.Compare(a,b); }
  static bool FocusOK(IntPtr h,AutomationElement e) {
   try { return Native.GetForegroundWindow()==h&&Native.InputsClear()&&Same(AutomationElement.FocusedElement,e)&&!e.Current.IsPassword&&e.Current.IsEnabled; }catch{return false;}
  }
  internal static bool NoSelection(AutomationElement e) {
   object p;
   if(e.TryGetCurrentPattern(TextPattern.Pattern,out p)){
    var ranges=((TextPattern)p).GetSelection();if(ranges==null||ranges.Length!=1)return false;
    return ranges[0].CompareEndpoints(TextPatternRangeEndpoint.Start,ranges[0],TextPatternRangeEndpoint.End)==0;
   }
   if(e.TryGetCurrentPattern(ValuePattern.Pattern,out p))return String.IsNullOrEmpty(((ValuePattern)p).Current.Value);
   return false;
  }
  // Clipboard snapshot is best effort. Refuse unknown formats that cannot be materialized.
  static DataObject Snapshot() {
   IDataObject current=Clipboard.GetDataObject();
   if(current==null)return new DataObject();
   var result=new DataObject();
   foreach(string format in current.GetFormats(false)){
    object value=current.GetData(format,false); if(value==null)throw new InvalidOperationException("Clipboard contains an unsupported format.");
    if(value is Stream){ Stream st=(Stream)value; if(!st.CanRead)throw new InvalidOperationException("Clipboard stream is unavailable."); var ms=new MemoryStream();if(st.CanSeek)st.Position=0;st.CopyTo(ms);ms.Position=0;value=ms; }
    else if(value is Bitmap)value=new Bitmap((Bitmap)value);
    else if(value is string[])value=((string[])value).Clone();
    else if(value is byte[])value=((byte[])value).Clone();
    else if(!(value is string))throw new InvalidOperationException("Clipboard contains an unsupported format.");
    result.SetData(format,false,value);
   }
   return result;
  }
  internal static bool Attach(Capture c,IntPtr h) {
   if(h==IntPtr.Zero||Native.IsIconic(h)||!Native.InputsClear())return false;
   AutomationElement e=Composer(h);
   if(e==null||!NoSelection(e))return false;
   if(!Native.SetForegroundWindow(h))return false;
   Thread.Sleep(100);e.SetFocus();Thread.Sleep(100);
   if(!FocusOK(h,e)||!NoSelection(e))return false;
   uint before=Native.GetClipboardSequenceNumber(); DataObject old=Snapshot();
   if(Native.GetClipboardSequenceNumber()!=before)return false;
   uint ours=0;
   try {
    var data=new DataObject();
    // PNG + bitmap for native image paste; optional context is a second ordinary paste.
    using(var png=new MemoryStream(File.ReadAllBytes(c.Png))) {
     data.SetData("PNG",false,png);data.SetImage(c.Image);
     if(!FocusOK(h,e)||!NoSelection(e))return false;
     Clipboard.SetDataObject(data,true,3,50);ours=Native.GetClipboardSequenceNumber();
     if(!FocusOK(h,e))return false;
     SendKeys.SendWait("^v");Thread.Sleep(550);
    }
    if(!String.IsNullOrEmpty(c.Context)&&Native.GetClipboardSequenceNumber()==ours&&FocusOK(h,e)&&NoSelection(e)){
     Clipboard.SetText("\r\n[Application capture context]\r\n"+c.Context);ours=Native.GetClipboardSequenceNumber();
     if(!FocusOK(h,e))return false;
     SendKeys.SendWait("^v");Thread.Sleep(250);
    }
    return true; // dispatched only; target ingestion is not guaranteed.
   }finally{
    if(ours!=0&&Native.GetClipboardSequenceNumber()==ours)try{if(old.GetFormats(false).Length==0)Clipboard.Clear();else Clipboard.SetDataObject(old,true,3,50);}catch{}
   }
  }
 }
 sealed class HotWindow:NativeWindow,IDisposable {
  internal bool Registered;
  internal Action OnCapture;
  internal HotWindow(){CreateHandle(new CreateParams());}
  internal bool Register(){Registered=Native.RegisterHotKey(Handle,7,0x4000,0x91);return Registered;}
  protected override void WndProc(ref Message m){if(m.Msg==0x0312&&m.WParam.ToInt32()==7&&OnCapture!=null)OnCapture();base.WndProc(ref m);}
  public void Dispose(){if(Registered)Native.UnregisterHotKey(Handle,7);DestroyHandle();}
 }
 sealed class App:ApplicationContext {
  const string MenuName="Antigravity Appshots Public";
  const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
  readonly HotWindow hot=new HotWindow();
  readonly NotifyIcon tray=new NotifyIcon();
  readonly ToolStripMenuItem text=new ToolStripMenuItem("附加可访问性文字 / Include text"){CheckOnClick=true};
  readonly ToolStripMenuItem auto=new ToolStripMenuItem("自动附加至 Antigravity / Auto attach"){CheckOnClick=true,Checked=true};
  readonly ToolStripMenuItem start=new ToolStripMenuItem("开机自启 / Start at login"){CheckOnClick=true};
  readonly string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AntigravityAppshots-Public","settings.txt");
  bool busy;
  internal App(){
   Load();
   tray.Icon=SystemIcons.Application;tray.Text=MenuName;tray.Visible=true;
   var menu=new ContextMenuStrip();
   menu.Items.Add(new ToolStripMenuItem("Scroll Lock: capture foreground window"){Enabled=false});
   menu.Items.Add(auto);menu.Items.Add(text);menu.Items.Add(start);
   menu.Items.Add("打开截图目录 / Open captures",null,(s,e)=>{Directory.CreateDirectory(CaptureEngine.DirectoryPath);Process.Start("explorer.exe",CaptureEngine.DirectoryPath);});
   menu.Items.Add("退出 / Exit",null,(s,e)=>ExitThread());
   tray.ContextMenuStrip=menu;
   auto.CheckedChanged+=(s,e)=>Save();text.CheckedChanged+=(s,e)=>Save();
   try{using(var k=Registry.CurrentUser.OpenSubKey(RunKey)){start.Checked=k!=null&&String.Equals(k.GetValue(MenuName) as string,"\""+Application.ExecutablePath+"\"",StringComparison.OrdinalIgnoreCase);}}catch{}
   start.Click+=(s,e)=>{try{using(var k=Registry.CurrentUser.CreateSubKey(RunKey)){var old=k.GetValue(MenuName) as string;var self="\""+Application.ExecutablePath+"\"";if(old!=null&&!String.Equals(old,self,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Existing startup entry points to another path.");if(start.Checked)k.SetValue(MenuName,self);else k.DeleteValue(MenuName,false);}}catch(Exception ex){start.Checked=!start.Checked;Notify(ex.Message);}};
   hot.OnCapture=CaptureNow;
   if(!hot.Register())Notify("Scroll Lock 已被占用。请先退出其他截图程序。");
   else Notify("Scroll Lock：截取当前窗口（不自动发送）。");
  }
  void Load(){try{var lines=File.ReadAllLines(config);auto.Checked=lines.Length>0&&lines[0]=="auto=1";text.Checked=lines.Length>1&&lines[1]=="text=1";}catch{}}
  void Save(){try{Directory.CreateDirectory(Path.GetDirectoryName(config));File.WriteAllLines(config,new[]{"auto="+(auto.Checked?"1":"0"),"text="+(text.Checked?"1":"0")});}catch{}}
  void Notify(string message){tray.ShowBalloonTip(3500,MenuName,message,ToolTipIcon.Info);}
  async void CaptureNow(){
   if(busy)return;IntPtr h=Native.GetForegroundWindow();IntPtr target=Destination.Find();
   if(h==IntPtr.Zero||h==target||Native.Pid(h)==(uint)Process.GetCurrentProcess().Id){Notify("请先切换到要截图的应用窗口。");return;}
   bool withText=text.Checked;bool attach=auto.Checked;
   busy=true;Capture capture=null;
   try {
    capture=await Task.Factory.StartNew(()=>CaptureEngine.Run(h,withText));
    if(!attach){Notify("截图已保存。");return;}
    // If the user changed foreground during capture, do not interrupt the new task.
    if(Native.GetForegroundWindow()!=h){Notify("截图已保存；窗口已切换，未自动附加。");return;}
    bool sent=Destination.Attach(capture,target);
    Notify(sent?"已尝试附加，检查 Antigravity 草稿后再发送。":"截图已保存；无法安全定位输入框，请手动添加。");
   }catch(Exception ex){Notify("截图或附加失败："+ex.Message);}finally{if(capture!=null)capture.Dispose();busy=false;}
  }
  protected override void ExitThreadCore(){hot.Dispose();tray.Visible=false;tray.Dispose();base.ExitThreadCore();}
 }
 static class Program {
  [STAThread] static int Main(string[] args){
   try{if(!Native.SetProcessDpiAwarenessContext(new IntPtr(-4)))Native.SetProcessDPIAware();}catch{try{Native.SetProcessDPIAware();}catch{}}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(args.Length==1&&args[0]=="--self-test")return Test();
   if(args.Length==1&&args[0]=="--probe-target"){try{IntPtr h=Destination.Find();if(h==IntPtr.Zero)return 20;return Destination.Composer(h)!=null?0:21;}catch{return 22;}}
   SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
   bool fresh;using(var mutex=new Mutex(true,@"Local\AntigravityAppshots-Public-v1",out fresh)){if(!fresh)return 0;Application.Run(new App());}return 0;
  }
  static int Test(){
   try{
    using(var small=new Bitmap(64,64)){using(var g=Graphics.FromImage(small))g.Clear(Color.Black);if(!CaptureEngine.Blank(small))return 10;small.SetPixel(31,31,Color.White);using(var g=Graphics.FromImage(small))g.Clear(Color.Blue);if(CaptureEngine.Blank(small))return 11;}
    if(!Destination.NameMatches("Message input")||!Destination.NameMatches("消息输入区")||Destination.NameMatches("Password"))return 12;
    using(var f=new Form()){f.Text="Synthetic capture test";f.Size=new Size(320,220);f.BackColor=Color.CornflowerBlue;var label=new Label{Text="Synthetic AX label",AutoSize=true,Location=new Point(20,20)};f.Controls.Add(label);f.Show();Native.ShowWindow(f.Handle,4);Native.UpdateWindow(f.Handle);Application.DoEvents();using(var img=CaptureEngine.Take(f.Handle)){if(img.Width<200||img.Height<100||CaptureEngine.Blank(img))return 13;}string context=CaptureEngine.ReadText(f.Handle);if(!context.Contains("Synthetic AX label"))return 14;f.Close();}
    return 0;
   }catch(Exception ex){File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath),"self-test-error.txt"),ex.ToString());return 99;}
  }
 }
}

