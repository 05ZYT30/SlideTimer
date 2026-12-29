using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Security;

[assembly: AssemblyTitle("SlideTimer")]
[assembly: AssemblyDescription("PowerPoint section countdown")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]
[assembly: ComVisible(false)]

namespace SlideTimer {
    internal static class Storage {
        private const string Prefix="SLIDETIMER_8F10_";
        private const string Meta=Prefix+"CONFIG";
        private static string Key(int i) { return Prefix+"GROUP_"+i.ToString("000",CultureInfo.InvariantCulture); }
        private static Dictionary<string,string> Tags(dynamic p) {
            Dictionary<string,string> result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            dynamic t=p.Tags; int count=(int)t.Count;
            for(int i=1;i<=count;i++) {
                string n=(string)t.Name(i);
                if(n.StartsWith(Prefix,StringComparison.OrdinalIgnoreCase)) result[n]=(string)t.Value(i);
            }
            return result;
        }
        internal static TimerConfig Read(dynamic p) {
            Dictionary<string,string> tags=Tags(p);
            string meta; tags.TryGetValue(Meta,out meta);
            TimerConfig result=TimerConfig.Parse(meta,delegate(int i) { string s; return tags.TryGetValue(Key(i),out s)?s:""; });
            string points;
            if(!String.IsNullOrWhiteSpace(meta) && tags.TryGetValue(Prefix+"BEEPS",out points)) result.SetBeeps(points);
            return result;
        }
        internal static void Write(dynamic p,TimerConfig c) {
            Dictionary<string,string> old=Tags(p);
            Dictionary<string,string> next=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            for(int i=0;i<c.Groups.Count;i++) next[Key(i)]=TimerConfig.GroupValue(c.Groups[i]);
            next[Meta]=c.Metadata();
            if(c.Beeps.Count>0) next[Prefix+"BEEPS"]=String.Join(",",c.Beeps);
            dynamic tags=p.Tags;
            try {
                foreach(var pair in old) if(!next.ContainsKey(pair.Key)) tags.Delete(pair.Key);
                foreach(var pair in next) {
                    string val; if(old.TryGetValue(pair.Key,out val)&&val==pair.Value) continue;
                    if(old.ContainsKey(pair.Key)) tags.Delete(pair.Key);
                    tags.Add(pair.Key,pair.Value);
                }
                Dictionary<string,string> actual=Tags(p);
                foreach(var pair in next) if(!actual.ContainsKey(pair.Key)||actual[pair.Key]!=pair.Value) throw new IOException("PowerPoint did not retain the settings.");
            } catch {
                try {
                    foreach(var pair in Tags(p)) tags.Delete(pair.Key);
                    foreach(var pair in old) tags.Add(pair.Key,pair.Value);
                } catch(Exception restore) { Log.Write("Restore tags",restore); }
                throw;
            }
        }
    }
    internal static class Log {
        internal static string DirectoryPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SlideTimer"); } }
        internal static void Write(string context,Exception ex) {
            try {
                Directory.CreateDirectory(DirectoryPath);
                string file=Path.Combine(DirectoryPath,"SlideTimer.log");
                if(File.Exists(file)&&new FileInfo(file).Length>262144) File.Delete(file);
                File.AppendAllText(file,DateTime.Now.ToString("s")+" "+context+": "+ex.GetType().Name+" "+ex.Message+Environment.NewLine);
            } catch { }
        }
    }
    internal sealed class Owner : IWin32Window {
        public IntPtr Handle { get; private set; }
        public Owner(IntPtr h) { Handle=h; }
    }
    [ComVisible(true),Guid("8F10C99A-9F55-47D3-B757-710C6A62BD4B"),ProgId("SlideTimer.Connect"),ClassInterface(ClassInterfaceType.None),ComDefaultInterface(typeof(IRibbonCallbacks))]
    public sealed class Connect : IOfficeAddIn, IRibbonExtensibility, IRibbonCallbacks {
        private dynamic app;
        private Timer ticker;
        private Overlay overlay;
        private readonly Countdown countdown=new Countdown();
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private bool busy, session, invalidConfig;
        private IntPtr currentWindow=IntPtr.Zero;
        private TimerConfig config;
        private double aspect=16.0/9.0, lastLog=-1000;
        public void OnConnection(object application,int connectMode,object addIn,ref Array custom) {
            app=application;
            try { StartTicker(); } catch(Exception ex) { Log.Write("Connect",ex); }
        }
        public void OnDisconnection(int mode,ref Array custom) { Stop(); app=null; }
        public void OnAddInsUpdate(ref Array custom) {}
        public void OnStartupComplete(ref Array custom) { try { StartTicker(); } catch(Exception ex) { Log.Write("Startup",ex); } }
        public void OnBeginShutdown(ref Array custom) { Stop(); }
        private void StartTicker() {
            if(ticker!=null) return;
            ticker=new Timer { Interval=200 };
            ticker.Tick+=Tick; ticker.Start();
        }
        private void Stop() {
            if(ticker!=null) { ticker.Stop(); ticker.Dispose(); ticker=null; }
            if(overlay!=null) { overlay.Dispose(); overlay=null; }
            ResetSession();
        }
        private void ResetSession() {
            session=false; invalidConfig=false; config=null; currentWindow=IntPtr.Zero; countdown.Reset();
            if(overlay!=null) overlay.Hide();
        }
        private void Hide() { if(overlay!=null) overlay.Hide(); }
        private static string L(string a,string b) { return Lang.T(a,b); }
        private static string Xml(string s) { return SecurityElement.Escape(s); }
        public string GetCustomUI(string ribbonID) {
            return "<customUI xmlns='http://schemas.microsoft.com/office/2009/07/customui'><ribbon><tabs>"+
                "<tab id='SlideTimerTab' label='"+Xml(L("放映计时","SlideTimer"))+"'>"+
                "<group id='SlideTimerGroup' label='"+Xml(L("分组倒计时","Section countdown"))+"'>"+
                "<button id='SlideTimerConfigure' label='"+Xml(L("计时设置","Timer settings"))+"' size='large' getImage='TimerImage' onAction='Configure'/>"+
                "<button id='SlideTimerRun' label='"+Xml(L("开始放映","Start slide show"))+"' size='large' imageMso='SlideShowFromBeginning' onAction='StartShow'/>"+
                "<button id='SlideTimerClear' label='"+Xml(L("清空分组","Clear groups"))+"' imageMso='Delete' onAction='Clear'/>"+
                "<button id='SlideTimerAbout' label='"+Xml(L("帮助","Help"))+"' imageMso='Help' onAction='About'/>"+
                "</group></tab></tabs></ribbon></customUI>";
        }
        private dynamic ActivePresentation() {
            if(app==null || (int)app.Presentations.Count==0) throw new InvalidOperationException(L("请先打开演示文稿。","Open a presentation first."));
            return app.ActivePresentation;
        }
        private void EnsureNotShowing() {
            if((int)app.SlideShowWindows.Count!=0) throw new InvalidOperationException(L("请先退出当前放映，再修改设置。","Exit the slide show before editing settings."));
        }
        private sealed class ClockPicture : AxHost {
            private ClockPicture() : base("") {}
            internal static object CreateClock() {
                using(var bitmap=new Bitmap(32,32))
                using(var g=Graphics.FromImage(bitmap))
                using(var pen=new Pen(Color.White,2.5f)) {
                    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.FillEllipse(Brushes.RoyalBlue,1,1,30,30);
                    g.DrawEllipse(Pens.White,5,5,22,22);
                    pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;
                    g.DrawLines(pen,new Point[]{new Point(16,9),new Point(16,16),new Point(22,19)});
                    return GetIPictureDispFromPicture(bitmap);
                }
            }
        }
        public object TimerImage(object control) { return ClockPicture.CreateClock(); }
        public void Configure(object control) {
            try {
                EnsureNotShowing();
                dynamic p=ActivePresentation(); int count=(int)p.Slides.Count; string name=(string)p.Name;
                if(count<1) throw new InvalidOperationException(L("文稿没有幻灯片。","Presentation has no slides."));
                TimerConfig c;
                try { c=Storage.Read(p); }
                catch(Exception ex) {
                    Log.Write("Read settings",ex);
                    if(MessageBox.Show(L("计时配置无法读取。是否用新配置替换？","Timer settings are unreadable. Replace them with new settings?"),"SlideTimer",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes) return;
                    c=new TimerConfig();
                }
                using(SettingsForm form=new SettingsForm(c,count,name)) {
                    DialogResult result=form.ShowDialog(new Owner(Native.GetForegroundWindow()));
                    if(result!=DialogResult.OK) return;
                    Storage.Write(p,form.Result);
                }
                MessageBox.Show(L("计时配置已应用。按 Ctrl+S 保存当前 PPT，使配置随文件分发。","Settings applied. Press Ctrl+S to save the presentation and carry the configuration with the file."),"SlideTimer",MessageBoxButtons.OK,MessageBoxIcon.Information);
            } catch(Exception ex) { ShowError("Configure",ex); }
        }
        public void StartShow(object control) {
            try { EnsureNotShowing(); dynamic p=ActivePresentation(); TimerConfig c=Storage.Read(p); c.Validate((int)p.Slides.Count); ResetSession(); p.SlideShowSettings.Run(); }
            catch(Exception ex) { ShowError("Start",ex); }
        }
        public void Clear(object control) {
            try {
                EnsureNotShowing(); dynamic p=ActivePresentation();
                if(MessageBox.Show(L("清空当前 PPT 的所有计时组？","Clear all timer groups in this presentation?"),"SlideTimer",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes) return;
                TimerConfig c=new TimerConfig(); Storage.Write(p,c);
                MessageBox.Show(L("已清空。按 Ctrl+S 保存。","Groups cleared. Press Ctrl+S to save."),"SlideTimer");
            } catch(Exception ex) { ShowError("Clear",ex); }
        }
        public void About(object control) {
            MessageBox.Show(L("SlideTimer 1.2.0\n\n配置页码范围和限时，保存 PPT 后直接按 F5。\n同组翻页不断表，离组再返回重新计时。\n倒计时浮层仅显示在放映输出的右上角。\n支持一场同时放映；不改变幻灯片内容。\n问题日志：", "SlideTimer 1.2.0\n\nConfigure ranges and durations, save the presentation, then press F5.\nTime continues within a group; leaving and re-entering restarts it.\nThe timer overlays the audience slide show only.\nOne simultaneous slide show is supported; no slide content is modified.\nLog folder: ")+Log.DirectoryPath,"SlideTimer");
        }
        private void ShowError(string context,Exception ex) { Log.Write(context,ex); MessageBox.Show(ex.Message,"SlideTimer",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        private void Tick(object sender,EventArgs args) {
            if(busy || app==null) return;
            busy=true;
            try {
                dynamic windows=app.SlideShowWindows;
                if((int)windows.Count!=1) { ResetSession(); return; }
                dynamic show=windows.Item(1);
                IntPtr handle=IntPtr.Zero;
                // HWND can be restricted on some versions. Use the specific slide-show canvas instead.
                try { handle=Native.FindShowWindow(); } catch { }
                if(!session || (handle!=IntPtr.Zero&&currentWindow!=IntPtr.Zero&&handle!=currentWindow)) {
                    ResetSession(); session=true; currentWindow=handle;
                    try {
                        dynamic pres=show.Presentation;
                        config=Storage.Read(pres); config.Validate((int)pres.Slides.Count);
                        double w=(double)pres.PageSetup.SlideWidth,h=(double)pres.PageSetup.SlideHeight; if(w>0&&h>0) aspect=w/h;
                    } catch(Exception ex) { invalidConfig=true; Log.Write("Slide show config (open settings to fix)",ex); }
                }
                if(handle!=IntPtr.Zero) currentWindow=handle;
                if(invalidConfig || config==null || config.Groups.Count==0) { Hide(); return; }
                dynamic view=show.View;
                int page=(int)view.Slide.SlideIndex;
                int left=countdown.Update(config,page,clock.Elapsed.TotalSeconds);
                if(countdown.BeepDue) {
                    try { ReminderTone.Play(); }
                    catch(Exception ex) { Log.Write("Beep",ex); }
                }
                int state=(int)view.State;
                // Keep time flowing even if black/white screen is used or user switches apps.
                if(left<0||state==3||state==4||state==5||!Native.IsOfficeForeground()||handle==IntPtr.Zero) { Hide(); return; }
                Rectangle slide=Native.FitSlide(Native.ClientBounds(handle),aspect);
                if(slide.IsEmpty) { Hide(); return; }
                if(overlay==null) overlay=new Overlay();
                overlay.Display(slide,left,config);
            } catch(Exception ex) {
                Hide();
                double now=clock.Elapsed.TotalSeconds;
                if(now-lastLog>10) { lastLog=now; Log.Write("Slide show polling",ex); }
            } finally { busy=false; }
        }
    }
}


