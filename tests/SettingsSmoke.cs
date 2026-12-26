using System;
using System.Linq;
using System.Windows.Forms;
using SlideTimer;
class Smoke {
 [STAThread] static void Main(){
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

