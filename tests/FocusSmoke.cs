using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using SlideTimer;
class FocusSmoke {
    [DllImport("user32.dll")] static extern IntPtr GetFocus();
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [STAThread] static void Main() {
        using(var host = new Form { ClientSize=new Size(760,440) })
        using(var canvas = new Panel { Dock=DockStyle.Fill }) {
            host.Controls.Add(canvas);
            host.Show(); host.Activate(); canvas.Focus(); Application.DoEvents();
            if(GetFocus()!=canvas.Handle || Native.GetForegroundWindow()!=host.Handle) throw new Exception("No initial focus");
            using(var overlay = new Overlay()) {
                var slide=canvas.RectangleToScreen(canvas.ClientRectangle);
                var config=new TimerConfig();
                for(int i=0;i<6;i++){
                    if(i==3) overlay.Hide();
                    else overlay.Display(slide,60-i,config);
                    Application.DoEvents();
                    if(GetFocus()!=canvas.Handle || Native.GetForegroundWindow()!=host.Handle) throw new Exception("Lost focus "+i);
                    if(IsWindowVisible(overlay.Handle)==(i==3)) throw new Exception("Visibility "+i);
                    if(WindowFromPoint(new Point(slide.Right-40,slide.Top+24))!=canvas.Handle) throw new Exception("Mouse blocked "+i);
                }
                Console.WriteLine("PASS: foreground, keyboard focus, mouse hit target, visibility, hide and redisplay");
            }
        }
    }
}
