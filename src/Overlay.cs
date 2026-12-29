using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SlideTimer {
    internal sealed class Overlay : Form {
        private string value="";
        private Color foreground, background;
        private int pixels=32;
        private Rectangle lastBounds;
        internal Overlay() {
            // TopMost during handle creation takes keyboard focus. Use SWP_NOACTIVATE below.
            FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual; DoubleBuffered=true;
            AutoScaleMode=AutoScaleMode.None;
            BackColor=Color.Magenta; TransparencyKey=Color.Magenta;
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { CreateParams cp=base.CreateParams; cp.ExStyle |= 0x08000000 | 0x00000080 | 0x00000020 | 0x00080000; return cp; } }
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x0084) { m.Result=new IntPtr(-1); return; } // click-through
            if(m.Msg==0x0021) { m.Result=new IntPtr(3); return; } // do not activate
            base.WndProc(ref m);
        }
        internal void Display(Rectangle slide,int remaining,TimerConfig c) {
            if(slide.Width<100||slide.Height<80) { Hide(); return; }
            string newValue=TimerConfig.FormatTime(remaining);
            Color bg=c.Dark?Color.FromArgb(22,30,44):Color.FromArgb(252,253,255);
            Color fg=remaining<=c.Warning?(c.Dark?Color.FromArgb(255,112,112):Color.FromArgb(185,28,28)):(c.Dark?Color.White:Color.FromArgb(22,30,44));
            // Size relative to audience slide, independent of editing-window zoom.
            int px=Math.Max(16,Math.Min((int)(slide.Height*0.15), (int)Math.Round(c.FontSize*slide.Height/540.0)));
            int width=Math.Min(slide.Width/2,(int)Math.Ceiling(px*(newValue.Length*0.66+1.2)));
            int height=(int)Math.Ceiling(px*1.65), margin=Math.Max(7,(int)Math.Round(slide.Height*0.02));
            Rectangle bounds=new Rectangle(slide.Right-width-margin,slide.Top+margin,width,height);
            bool changed=value!=newValue||foreground!=fg||background!=bg||pixels!=px||lastBounds!=bounds;
            value=newValue; foreground=fg; background=bg; pixels=px;
            if(lastBounds!=bounds) { Bounds=bounds; lastBounds=bounds; }
            if(!Visible) Show();
            Native.SetWindowPos(Handle,new IntPtr(-1),bounds.X,bounds.Y,bounds.Width,bounds.Height,0x0010 | 0x0200);
            if(changed) Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            Rectangle r=new Rectangle(1,1,Math.Max(1,ClientSize.Width-3),Math.Max(1,ClientSize.Height-3));
            using(GraphicsPath path=Rounded(r,Math.Max(4,pixels/4)))
            using(SolidBrush fill=new SolidBrush(background))
            using(Pen edge=new Pen(Color.FromArgb(160,170,185),1f)) {
                e.Graphics.FillPath(fill,path); e.Graphics.DrawPath(edge,path);
            }
            using(Font font=new Font("Consolas",pixels,FontStyle.Bold,GraphicsUnit.Pixel))
                TextRenderer.DrawText(e.Graphics,value,font,r,foreground,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
        }
        private static GraphicsPath Rounded(Rectangle r,int radius) {
            int d=Math.Min(Math.Min(r.Width,r.Height),radius*2); GraphicsPath p=new GraphicsPath();
            p.AddArc(r.Left,r.Top,d,d,180,90); p.AddArc(r.Right-d,r.Top,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); p.AddArc(r.Left,r.Bottom-d,d,d,90,90); p.CloseFigure(); return p;
        }
    }
}
