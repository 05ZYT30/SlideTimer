using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Diagnostics;
using System.Globalization;
[assembly: AssemblyVersion("1.1.1.0")]
[assembly: AssemblyProduct("SlideTimer Setup")]
class Setup {
    static string T(string zh,string en) { return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="zh"?zh:en; }
    [STAThread] static int Main(string[] args) {
        bool test=args.Length==1 && args[0]=="--check";
        string dir=Path.Combine(Path.GetTempPath(),"SlideTimer-"+Guid.NewGuid().ToString("N"));
        try {
            var action=test?DialogResult.Yes:MessageBox.Show(T("请先保存并关闭 PowerPoint。\n\n是  ·  安装或更新\n否  ·  卸载\n取消  ·  退出","Save and close PowerPoint first.\n\nYes  ·  Install or update\nNo  ·  Uninstall\nCancel  ·  Exit"),"SlideTimer 1.1.1 Beta",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Information);
            if(action==DialogResult.Cancel) return 0;
            Directory.CreateDirectory(dir);
            var assembly=Assembly.GetExecutingAssembly();
            foreach(string name in assembly.GetManifestResourceNames()) {
                string path=Path.Combine(dir,name.Replace('/',Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using(var stream=assembly.GetManifestResourceStream(name))
                using(var file=File.Create(path)) stream.CopyTo(file);
            }
            if(test) return File.Exists(Path.Combine(dir,@"src\TimerCore.cs")) && File.Exists(Path.Combine(dir,"Install.ps1")) && File.Exists(Path.Combine(dir,"Uninstall.ps1")) && File.Exists(Path.Combine(dir,@"tests\CoreTests.cs")) ? 0 : 2;
            bool install=action==DialogResult.Yes;
            string script=Path.Combine(dir,install?"Install.ps1":"Uninstall.ps1");
            var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \""+script+"\""){
                UseShellExecute=false,WorkingDirectory=dir,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true
            };
            using(var p=Process.Start(info)){
                string error="";
                p.ErrorDataReceived+=delegate(object s,DataReceivedEventArgs e){error+=e.Data;};
                p.BeginErrorReadLine();
                string output=p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                if(p.ExitCode!=0) throw new Exception(output+"\n"+error);
            }
            MessageBox.Show(install?T("安装完成。打开 PowerPoint，选择「放映计时」。","Installed. Open PowerPoint and select SlideTimer."):T("已卸载。","Uninstalled."),"SlideTimer");
            return 0;
        } catch(Exception e) {
            if(!test) MessageBox.Show(e.Message,"SlideTimer",MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        } finally {
            try { if(Directory.Exists(dir)) Directory.Delete(dir,true); } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
    }
}

