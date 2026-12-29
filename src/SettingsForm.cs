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
        private readonly TextBox beeps;
        private readonly CheckBox dark;
        private readonly Label counter, preview;
        private readonly Dictionary<int,Font> previewFonts=new Dictionary<int,Font>();
        protected override void Dispose(bool disposing) {
            base.Dispose(disposing);
            if(disposing) {
                foreach(Font font in previewFonts.Values) font.Dispose();
                previewFonts.Clear();
            }
        }
        private readonly int slideCount;
        internal TimerConfig Result { get; private set; }
        private static readonly Color Ink = Color.FromArgb(29,39,56), Muted = Color.FromArgb(91,102,120), Blue = Color.FromArgb(37,85,208);
        private static string L(string a,string b) { return Lang.T(a,b); }
        internal SettingsForm(TimerConfig config, int slides, string presentationName) {
            slideCount = slides;
            Text = L("放映计时设置 · SlideTimer","SlideTimer settings");
            Font = new Font("Segoe UI", 10f);
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode=AutoScaleMode.None;
            int unit=Math.Max(16,Font.Height);
            Rectangle work=Screen.FromPoint(Cursor.Position).WorkingArea;
            MinimumSize=new Size(Math.Min(work.Width,unit*32),Math.Min(work.Height,unit*21));
            ClientSize=new Size(Math.Min(work.Width-40,unit*41),Math.Min(work.Height-90,unit*33));
            AutoScroll=true; ShowIcon=false;
            BackColor = Color.FromArgb(245,247,251); ForeColor = Ink;
            TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(14), MinimumSize=new Size(unit*31,unit*23), BackColor = BackColor };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            for(int row=0;row<6;row++)
                layout.RowStyles.Add(row==2 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.AutoSize));
            Controls.Add(layout);
            Label title=new Label { AutoEllipsis=true, UseMnemonic=false, Dock=DockStyle.Fill,
                Height=unit+10, Text=slides+L(" 张幻灯片"," slides")+"   ·   "+presentationName,
                ForeColor=Muted, Margin=new Padding(0,0,0,6) };
            layout.Controls.Add(title,0,0);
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
            grid.ColumnHeadersHeight=unit+16; grid.RowTemplate.Height=unit+14;
            grid.MinimumSize=new Size(0,grid.ColumnHeadersHeight+3*grid.RowTemplate.Height+4);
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
            layout.Controls.Add(buttons,0,1);
            FlowLayoutPanel opts = new FlowLayoutPanel { AutoSize=true, WrapContents=true, Dock=DockStyle.Fill, Margin=new Padding(0,0,0,6) };
            opts.Controls.Add(new Label { Text=L("提前变红 (秒)","Red before expiry (s)"), AutoSize=true, Margin=new Padding(0,8,5,0) });
            warning=new NumericUpDown { Minimum=0,Maximum=3600,Value=Math.Min(3600,Math.Max(0,config.Warning)), Width=unit*4, Margin=new Padding(0,5,16,0) };
            opts.Controls.Add(warning);
            opts.Controls.Add(new Label { Text=L("计时字号","Timer size"), AutoSize=true,Margin=new Padding(0,8,5,0) });
            fontSize=new NumericUpDown { Minimum=16,Maximum=64,Value=Math.Min(64,Math.Max(16,config.FontSize)),Width=unit*4,Margin=new Padding(0,5,16,0) };
            opts.Controls.Add(fontSize);
            dark=new CheckBox { Text=L("深色底","Dark background"), Checked=config.Dark, AutoSize=true, Margin=new Padding(0,7,0,0) }; opts.Controls.Add(dark);
            var sounds=new FlowLayoutPanel { AutoSize=true, Dock=DockStyle.Fill, Margin=new Padding(0,0,0,4) };
            sounds.Controls.Add(new Label { Text=L("剩余几秒时提示","Beep at (seconds left)"), AutoSize=true, Margin=new Padding(0,8,5,0) });
            beeps=new TextBox { Name="BeepSeconds", Width=unit*10, Text=String.Join(", ",config.Beeps), Margin=new Padding(0,5,8,0) };
            sounds.Controls.Add(beeps);
            sounds.Controls.Add(new Label { Text=L("如 60, 30, 0，留空静音","e.g. 60, 30, 0 · blank for silent"), ForeColor=Muted, AutoSize=true, Margin=new Padding(0,8,8,0) });
            sounds.Controls.Add(MakeButton(L("试听","Test sound"),delegate { ReminderTone.Play(); }));
            layout.Controls.Add(sounds,0,3);
            layout.Controls.Add(opts,0,4);
            preview=new Label { Name="TimerPreview", UseCompatibleTextRendering=false, Dock=DockStyle.Fill,
                TextAlign=ContentAlignment.MiddleLeft, Margin=new Padding(0), AccessibleName=L("倒计时预览","Countdown preview") };
            var footer=new TableLayoutPanel { AutoSize=true,Dock=DockStyle.Fill,ColumnCount=3,RowCount=1, Margin=new Padding(0),BackColor=Color.White,Padding=new Padding(8) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.MinimumSize=new Size(0,unit*3+16);
            footer.Controls.Add(preview,0,0);
            Button save=MakeButton(L("应用配置","Apply settings"),Save); Primary(save);
            Button cancel=MakeButton(L("取消","Cancel"),delegate { DialogResult=DialogResult.Cancel; Close(); });
            footer.Controls.Add(cancel,1,0); footer.Controls.Add(save,2,0); layout.Controls.Add(footer,0,5); AcceptButton=save; CancelButton=cancel;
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
                for(int row=0;row<3;row++) panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                var start=new NumericUpDown { Width=Font.Height*7,Minimum=1,Maximum=slideCount,Value=first };
                var end=new NumericUpDown { Width=Font.Height*7,Minimum=first,Maximum=slideCount,Value=first };
                start.ValueChanged+=delegate { end.Minimum=start.Value; };
                var duration=new TextBox { Text="02:30", Width=Font.Height*7 };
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
            int i=grid.Rows.Add(start,end,TimerConfig.FormatTime(seconds)); grid.CurrentCell=grid.Rows[i].Cells[0]; grid.ClearSelection(); grid.Rows[i].Selected=true; RefreshPreview();
        }
        private void RefreshPreview() {
            if (counter==null || preview==null) return;
            int seconds=300;
            if(grid.CurrentRow!=null) { int parsed; if(TimerConfig.TryDuration(Convert.ToString(grid.CurrentRow.Cells[2].Value),out parsed)) seconds=parsed; }
            counter.Text=grid.Rows.Count+L(" 组"," groups");
            // WinForms may retain an equal Font when the property is assigned again.
            // Keep fonts alive until the entire control tree has been disposed.
            int size=Math.Min(seconds>=3600 ? 18 : 24,(int)fontSize.Value);
            Font face;
            if(!previewFonts.TryGetValue(size,out face)) {
                face=new Font("Consolas",size,FontStyle.Bold);
                previewFonts.Add(size,face);
            }
            if(!Object.ReferenceEquals(preview.Font,face)) preview.Font=face;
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
                try { c.SetBeeps(beeps.Text); }
                catch(FormatException) { throw new ArgumentException(L("请输入最多 32 个剩余秒数（0–359999），用逗号分隔。","Enter up to 32 comma-separated seconds left (0–359999).")); }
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



