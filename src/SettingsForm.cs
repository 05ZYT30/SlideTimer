using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace SlideTimer {
    internal static class Lang {
        public static readonly bool Chinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        public static string T(string cn, string en) { return Chinese ? cn : en; }
    }
    internal sealed class SettingsForm : Form {
        private readonly DataGridView grid;
        private readonly NumericUpDown warning, fontSize;
        private readonly CheckBox dark;
        private readonly Label counter, preview, status;
        private readonly int slideCount;
        internal TimerConfig Result { get; private set; }
        private static readonly Color Ink = Color.FromArgb(29,39,56), Muted = Color.FromArgb(91,102,120), Blue = Color.FromArgb(37,85,208);
        private static string L(string a,string b) { return Lang.T(a,b); }
        internal SettingsForm(TimerConfig config, int slides, string presentationName) {
            slideCount = slides;
            Text = L("放映计时设置 · SlideTimer","SlideTimer settings");
            Font = new Font("Segoe UI", 10f);
            StartPosition = FormStartPosition.CenterParent; MinimumSize = new Size(690,600);
            ClientSize = new Size(790,630); AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(245,247,251); ForeColor = Ink;
            TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, Padding = new Padding(24), BackColor = BackColor };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(layout);
            Label heading = new Label { Text = L("放映计时","Section countdown"), Font = new Font("Segoe UI",19f,FontStyle.Bold), AutoSize=true, Margin=new Padding(0,0,0,3) };
            layout.Controls.Add(heading,0,0);
            Label subtitle = new Label { Text = presentationName + "  ·  " + slides + L(" 张幻灯片"," slides"), ForeColor=Muted, AutoSize=true, Margin=new Padding(0,0,0,12), MaximumSize=new Size(665,0) };
            layout.Controls.Add(subtitle,0,1);
            grid = new DataGridView { Dock=DockStyle.Fill, BackgroundColor=Color.White, BorderStyle=BorderStyle.None,
                RowHeadersVisible=false, AllowUserToAddRows=false, AllowUserToDeleteRows=false, AllowUserToResizeRows=false,
                AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill, SelectionMode=DataGridViewSelectionMode.FullRowSelect,
                MultiSelect=true, EditMode=DataGridViewEditMode.EditOnEnter, EnableHeadersVisualStyles=false, Margin=new Padding(0,0,0,9) };
            grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(229,235,246);
            grid.ColumnHeadersDefaultCellStyle.ForeColor=Muted;
            grid.ColumnHeadersDefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;
            grid.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;
            grid.DefaultCellStyle.Font=new Font("Segoe UI",11f);
            grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
            grid.GridColor=Color.FromArgb(233,237,244);
            grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight=42; grid.RowTemplate.Height=40;
            grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(225,236,255); grid.DefaultCellStyle.SelectionForeColor=Ink;
            grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(249,251,253);
            foreach (string name in new[]{L("起始页","Start slide"),L("结束页","End slide"),L("限时 (分:秒)","Duration (mm:ss)")}) {
                DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn { HeaderText=name, SortMode=DataGridViewColumnSortMode.NotSortable }; grid.Columns.Add(col);
            }
            foreach (TimerGroup g in config.Groups) grid.Rows.Add(g.Start,g.End,TimerConfig.FormatTime(g.Seconds));
            layout.Controls.Add(grid,0,2);
            FlowLayoutPanel buttons = new FlowLayoutPanel { AutoSize=true, Dock=DockStyle.Fill, WrapContents=true, Margin=new Padding(0,0,0,6) };
            buttons.Controls.Add(MakeButton(L("+ 3 分钟","+ 3 min"),delegate { AddRow(180); }));
            buttons.Controls.Add(MakeButton(L("+ 5 分钟","+ 5 min"),delegate { AddRow(300); }));
            var custom=MakeButton(L("+ 自定义…","+ Custom..."),AddCustom);
            custom.ForeColor=Blue; custom.FlatAppearance.BorderColor=Blue;
            buttons.Controls.Add(custom);
            buttons.Controls.Add(MakeButton(L("删除所选","Remove selected"),delegate {
                grid.EndEdit(); List<int> ids = new List<int>(); foreach(DataGridViewRow r in grid.SelectedRows) ids.Add(r.Index); ids.Sort(); ids.Reverse();
                foreach(int i in ids) grid.Rows.RemoveAt(i); RefreshPreview();
            }));
            counter = new Label { AutoSize=true, ForeColor=Muted, Margin=new Padding(10,9,0,0) }; buttons.Controls.Add(counter);
            layout.Controls.Add(buttons,0,3);
            Label hint = new Label { Text=L("单击表格即可修改。输入 3 代表 3 分钟，02:30 代表 2 分 30 秒。同组翻页继续计时。","Edit the cells directly. Enter 3, 03:00 or 00:03:00. Slides in a group share the timer."),
                AutoSize=true, ForeColor=Muted, Margin=new Padding(0,0,0,10), MaximumSize=new Size(665,0) };
            layout.Controls.Add(hint,0,4);
            FlowLayoutPanel opts = new FlowLayoutPanel { AutoSize=true, WrapContents=true, Dock=DockStyle.Fill, Margin=new Padding(0,0,0,6) };
            opts.Controls.Add(new Label { Text=L("提前变红 (秒)","Red before expiry (s)"), AutoSize=true, Margin=new Padding(0,8,5,0) });
            warning=new NumericUpDown { Minimum=0,Maximum=3600,Value=Math.Min(3600,Math.Max(0,config.Warning)), Width=64, Margin=new Padding(0,5,16,0) };
            opts.Controls.Add(warning);
            opts.Controls.Add(new Label { Text=L("计时字号","Timer size"), AutoSize=true,Margin=new Padding(0,8,5,0) });
            fontSize=new NumericUpDown { Minimum=16,Maximum=64,Value=Math.Min(64,Math.Max(16,config.FontSize)),Width=64,Margin=new Padding(0,5,16,0) };
            opts.Controls.Add(fontSize);
            dark=new CheckBox { Text=L("深色底","Dark background"), Checked=config.Dark, AutoSize=true, Margin=new Padding(0,7,0,0) }; opts.Controls.Add(dark);
            layout.Controls.Add(opts,0,5);
            TableLayoutPanel sample = new TableLayoutPanel { AutoSize=true, Dock=DockStyle.Fill, ColumnCount=2, RowCount=1, BackColor=Color.FromArgb(255,255,255), Padding=new Padding(16), Margin=new Padding(0,6,0,16) };
            sample.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); sample.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            status=new Label { AutoSize=true,MaximumSize=new Size(450,0),Anchor=AnchorStyles.Left, ForeColor=Muted,Text=L("倒计时预览\n超时后停在红色 00:00，不自动翻页。","Countdown preview\nStops at red 00:00 without advancing slides.") };
            preview=new Label { AutoSize=false,Width=210,Height=52,TextAlign=ContentAlignment.MiddleCenter,Anchor=AnchorStyles.Right,BackColor=Color.White };
            sample.Controls.Add(status,0,0); sample.Controls.Add(preview,1,0); layout.Controls.Add(sample,0,6);
            FlowLayoutPanel footer=new FlowLayoutPanel { AutoSize=true,Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,WrapContents=false,Margin=new Padding(0) };
            Button save=MakeButton(L("应用配置","Apply settings"),Save); Primary(save);
            Button cancel=MakeButton(L("取消","Cancel"),delegate { DialogResult=DialogResult.Cancel; Close(); });
            footer.Controls.Add(save); footer.Controls.Add(cancel); layout.Controls.Add(footer,0,7); AcceptButton=save; CancelButton=cancel;
            grid.CellValueChanged += delegate { RefreshPreview(); }; grid.SelectionChanged+=delegate { RefreshPreview(); };
            grid.RowsRemoved+=delegate { RefreshPreview(); }; grid.RowsAdded+=delegate { RefreshPreview(); };
            warning.ValueChanged+=delegate { RefreshPreview(); }; fontSize.ValueChanged+=delegate { RefreshPreview(); }; dark.CheckedChanged+=delegate { RefreshPreview(); };
            RefreshPreview();
        }
        private Button MakeButton(string text, Action action) {
            Button b=new Button { Text=text,AutoSize=true,MinimumSize=new Size(96,38),Padding=new Padding(8,2,8,2),FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=Ink,Margin=new Padding(0,0,8,0) };
            b.FlatAppearance.BorderColor=Color.FromArgb(213,221,233); b.Cursor=Cursors.Hand; b.FlatAppearance.MouseOverBackColor=Color.FromArgb(231,239,255); b.Click+=delegate { action(); }; return b;
        }
        private static void Primary(Button button) {
            button.BackColor=Blue; button.ForeColor=Color.White;
            button.FlatAppearance.BorderSize=0;
            button.FlatAppearance.MouseOverBackColor=Color.FromArgb(29,68,177);
            button.FlatAppearance.MouseDownBackColor=Color.FromArgb(22,54,143);
        }
        private void AddCustom() {
            grid.EndEdit();
            TimerConfig existing;
            try { existing=ReadSettings(); }
            catch(ArgumentException ex) { MessageBox.Show(this,ex.Message); return; }
            int first=1;
            foreach(TimerGroup g in existing.Groups) {
                if(g.Start>first) break;
                first=g.End+1;
            }
            if(first>slideCount || existing.Groups.Count>=100) {
                MessageBox.Show(this,L("没有可用页或已达 100 组，请编辑现有分组。","No free slides or group limit reached. Edit an existing group."));
                return;
            }
            using(Form dialog=new Form { Text=L("自定义计时段","Custom countdown"), Font=Font,
                FormBorderStyle=FormBorderStyle.FixedDialog, StartPosition=FormStartPosition.CenterParent,
                MinimizeBox=false, MaximizeBox=false, ShowInTaskbar=false, AutoSize=true, AutoSizeMode=AutoSizeMode.GrowAndShrink }) {
                var panel=new TableLayoutPanel { ColumnCount=2, AutoSize=true, Padding=new Padding(22), BackColor=BackColor, ForeColor=Ink };
                dialog.Controls.Add(panel);
                for(int row=0;row<3;row++) panel.RowStyles.Add(new RowStyle(SizeType.Absolute,44));
                var start=new NumericUpDown { Minimum=1,Maximum=slideCount,Value=first };
                var end=new NumericUpDown { Minimum=first,Maximum=slideCount,Value=first };
                start.ValueChanged+=delegate { end.Minimum=start.Value; };
                var duration=new TextBox { Text="02:30", Width=120 };
                panel.Controls.Add(new Label { Text=L("起始页","Start slide"),AutoSize=true });
                panel.Controls.Add(start);
                panel.Controls.Add(new Label { Text=L("结束页","End slide"),AutoSize=true });
                panel.Controls.Add(end);
                panel.Controls.Add(new Label { Text=L("时长 (分:秒 或 时:分:秒)","Duration (mm:ss or hh:mm:ss)"),AutoSize=true });
                panel.Controls.Add(duration);
                var cancel=MakeButton(L("取消","Cancel"),delegate { dialog.DialogResult=DialogResult.Cancel; });
                var add=MakeButton(L("添加","Add"),delegate {
                    int seconds;
                    if(!TimerConfig.TryDuration(duration.Text.Replace('：',':'),out seconds)) {
                        MessageBox.Show(dialog,L("请输入 00:01 至 99:59:59，如 02:30。","Enter 00:01 to 99:59:59, e.g. 02:30."));
                        duration.Focus(); return;
                    }
                    int a=(int)start.Value,b=(int)end.Value;
                    foreach(TimerGroup group in existing.Groups) {
                        if(a<=group.End && b>=group.Start) {
                            MessageBox.Show(dialog,L("页码与已有分组重叠，请调整。","Slides overlap an existing group."));
                            return;
                        }
                    }
                    InsertRow(a,b,seconds);
                    dialog.DialogResult=DialogResult.OK;
                });
                Primary(add);
                panel.Controls.Add(cancel); panel.Controls.Add(add);
                dialog.AcceptButton=add; dialog.CancelButton=cancel;
                dialog.ShowDialog(this);
            }
        }
        private void AddRow(int seconds) {
            grid.EndEdit();
            if (grid.Rows.Count>=100) { MessageBox.Show(this,L("最多支持 100 组。","Maximum 100 groups.")); return; }
            int max=0, end;
            foreach(DataGridViewRow r in grid.Rows) if(Int32.TryParse(Convert.ToString(r.Cells[1].Value),out end)) max=Math.Max(max,end);
            int start=Math.Min(slideCount, max+1);
            if(start<1) start=1;
            InsertRow(start,start,seconds);
        }
        private void InsertRow(int start,int end,int seconds) {
            int i=grid.Rows.Add(start,end,TimerConfig.FormatTime(seconds)); grid.ClearSelection(); grid.Rows[i].Selected=true; grid.CurrentCell=grid.Rows[i].Cells[0]; RefreshPreview();
        }
        private void RefreshPreview() {
            if (counter==null || preview==null) return;
            int seconds=300;
            if(grid.CurrentRow!=null) { int parsed; if(TimerConfig.TryDuration(Convert.ToString(grid.CurrentRow.Cells[2].Value),out parsed)) seconds=parsed; }
            counter.Text=grid.Rows.Count+L(" 组"," groups");
            Font old=preview.Font; preview.Font=new Font("Consolas",Math.Min(30,(float)fontSize.Value),FontStyle.Bold); if(old!=null && old.Name=="Consolas") old.Dispose();
            preview.Text=TimerConfig.FormatTime(seconds);
            preview.BackColor=dark.Checked?Color.FromArgb(21,29,43):Color.White;
            preview.ForeColor=seconds<=(int)warning.Value?(dark.Checked?Color.Salmon:Color.Firebrick):(dark.Checked?Color.White:Ink);
        }
        private TimerConfig ReadSettings() {
                TimerConfig c=new TimerConfig { Warning=(int)warning.Value,FontSize=(int)fontSize.Value,Dark=dark.Checked };
                foreach(DataGridViewRow r in grid.Rows) {
                    int a,b,s;
                    if(!Int32.TryParse(Convert.ToString(r.Cells[0].Value),out a)||!Int32.TryParse(Convert.ToString(r.Cells[1].Value),out b)||!TimerConfig.TryDuration(Convert.ToString(r.Cells[2].Value),out s))
                        throw new ArgumentException(L("第 "+(r.Index+1)+" 行格式有误。","Invalid value in row "+(r.Index+1)+"."));
                    c.Groups.Add(new TimerGroup(a,b,s));
                }
                c.Validate(slideCount);
                return c;
        }
        private void Save() {
            grid.EndEdit();
            try {
                Result=ReadSettings(); DialogResult=DialogResult.OK; Close();
            } catch(Exception ex) { MessageBox.Show(this,ex.Message,L("请检查配置","Check settings"),MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        }
    }
}


