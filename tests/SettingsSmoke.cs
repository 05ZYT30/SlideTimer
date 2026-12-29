using System;
using System.Linq;
using System.Windows.Forms;
using SlideTimer;
class Smoke {
 [STAThread] static void Main(){
  Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
  System.Threading.Thread.CurrentThread.CurrentUICulture=new System.Globalization.CultureInfo("zh-CN");
  if(new Connect().TimerImage(null)==null) throw new Exception("Missing clock");
  var config=new TimerConfig();
  for(int n=1;n<=5;n++) config.Groups.Add(new TimerGroup(n,n,10));
  using(var f=new SettingsForm(config,44,new string((char)65,120))){
   f.Shown+=delegate {
    var panel=f.Controls[0];
    f.Controls.Find("BeepSeconds",true).Single().Text="60，30,0";
    var grid=panel.Controls.OfType<DataGridView>().Single();
    var buttons=panel.Controls.OfType<FlowLayoutPanel>().First();
    var preview=f.Controls.Find("TimerPreview",true).Single();
    var size=panel.Controls.OfType<FlowLayoutPanel>().Last().Controls.OfType<NumericUpDown>().Last();
    for(int i=0;i<20;i++){
     ((Button)buttons.Controls[i%2]).PerformClick();
     if(i>5) size.Value=16+i;
     using(var bitmap=new System.Drawing.Bitmap(preview.Width,preview.Height))
      preview.DrawToBitmap(bitmap,preview.ClientRectangle);
     if(grid.Rows.Count!=6+i || grid.DisplayedRowCount(false)<3 || !grid.CurrentRow.Displayed)
      throw new Exception("Grid layout");
     if(i==0) Console.WriteLine("Grid="+grid.Size+" visible="+grid.DisplayedRowCount(false));
    }
    ((Button)f.AcceptButton).PerformClick();
   };
   f.ShowDialog();
   if(String.Join(",",f.Result.Beeps)!="60,30,0") throw new Exception("Beeps");
   if(f.Result.Groups.Count!=25) throw new Exception("Row count");
   Console.WriteLine("PASS: clock, 20 insertions with forced redraw, font changes");
  }
  using(var f=new SettingsForm(new TimerConfig(),10,"Demo")){
   f.Shown+=delegate {
    var panel=f.Controls[0];
    var buttons=panel.Controls.OfType<FlowLayoutPanel>().First();
    var timer=new Timer { Interval=100 };
    timer.Tick+=delegate {
     timer.Stop();
     var controls=Application.OpenForms.Cast<Form>().Single(w=>w.Owner==f).Controls[0].Controls;
     var nums=controls.OfType<NumericUpDown>().ToArray();
     nums[0].Value=3; nums[1].Value=5;
     controls.OfType<TextBox>().Single().Text="02:45";
     controls.OfType<Button>().Last().PerformClick();
    };
    timer.Start();
    ((Button)buttons.Controls[2]).PerformClick();
    ((Button)f.AcceptButton).PerformClick();
   };
   f.ShowDialog();
   var g=f.Result.Groups.Single();
   if(g.Start!=3 || g.End!=5 || g.Seconds!=165) throw new Exception();
   Console.WriteLine("PASS: custom range 3-5, 165 seconds");
  }
 }
}


