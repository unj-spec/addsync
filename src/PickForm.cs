using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AddSync
{
    /// <summary>고르기 목록의 한 줄</summary>
    public class PickItem
    {
        public string Key = "";      // 돌려줄 값
        public string Name = "";     // 왼쪽에 보이는 이름
        public string Detail = "";   // 오른쪽에 보이는 설명 (용량 등)
        public bool Checked = true;  // 보낼 것인가
    }

    /// <summary>체크해서 고르는 어두운 목록</summary>
    public class PickList : ListBox
    {
        int hoverIndex = -1;
        public event EventHandler CheckChanged;

        public PickList()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 30;
            BorderStyle = BorderStyle.None;
            BackColor = Theme.Side;
            ForeColor = Theme.Text;
            IntegralHeight = false;
            Font = Theme.Body;
        }

        public void SetAll(bool on)
        {
            foreach (object o in Items)
            {
                PickItem p = o as PickItem;
                if (p != null) p.Checked = on;
            }
            Invalidate();
            if (CheckChanged != null) CheckChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int i = IndexFromPoint(e.Location);
            if (i >= 0 && i < Items.Count)
            {
                PickItem p = Items[i] as PickItem;
                if (p != null)
                {
                    p.Checked = !p.Checked;
                    Invalidate();
                    if (CheckChanged != null) CheckChanged(this, EventArgs.Empty);
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = IndexFromPoint(e.Location);
            if (i != hoverIndex) { hoverIndex = i; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverIndex = -1; Invalidate(); base.OnMouseLeave(e);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            PickItem p = Items[e.Index] as PickItem;
            if (p == null) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle b = e.Bounds;

            using (SolidBrush br = new SolidBrush(
                       e.Index == hoverIndex ? Theme.RowHover : Theme.Side))
                g.FillRectangle(br, b);

            Rectangle box = new Rectangle(b.X + 10, b.Y + (b.Height - 16) / 2, 16, 16);
            if (p.Checked)
            {
                Theme.DrawRound(g, box, 4, Theme.Accent, Theme.Accent);
                using (Pen pen = new Pen(Color.White, 1.8f))
                {
                    g.DrawLine(pen, box.X + 4, box.Y + 8, box.X + 7, box.Y + 11);
                    g.DrawLine(pen, box.X + 7, box.Y + 11, box.X + 12, box.Y + 5);
                }
            }
            else Theme.DrawRound(g, box, 4, Theme.Side, Theme.Line);

            int rightW = 110;
            Rectangle name = new Rectangle(b.X + 36, b.Y, b.Width - 36 - rightW - 14, b.Height);
            TextRenderer.DrawText(g, p.Name, Theme.Body, name,
                p.Checked ? Theme.Text : Theme.TextOff,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis);

            Rectangle detail = new Rectangle(b.Right - rightW - 14, b.Y, rightW, b.Height);
            TextRenderer.DrawText(g, p.Detail, Theme.Small, detail,
                p.Checked ? Theme.TextDim : Theme.TextOff,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    /// <summary>무엇을 보낼지 체크해서 고르는 창</summary>
    public class PickForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, int wp, int lp);
        const int WM_NCLBUTTONDOWN = 0xA1;
        const int HTCAPTION = 2;

        readonly PickList list = new PickList();
        readonly Label lblSum = new Label();
        readonly string caption;

        /// <summary>체크가 풀린 것들의 Key — 즉 '보내지 않을 것'</summary>
        public List<string> Unchecked
        {
            get
            {
                List<string> outp = new List<string>();
                foreach (object o in list.Items)
                {
                    PickItem p = o as PickItem;
                    if (p != null && !p.Checked) outp.Add(p.Key);
                }
                return outp;
            }
        }

        public PickForm(string caption, string note, List<PickItem> items)
        {
            this.caption = caption;

            Font = Theme.Body;
            BackColor = Theme.Panel;
            ForeColor = Theme.Text;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            KeyPreview = true;
            ClientSize = new Size(560, 560);

            Panel title = new Panel();
            title.Dock = DockStyle.Top;
            title.Height = 44;
            title.BackColor = Theme.TitleBar;
            title.Paint += delegate (object s, PaintEventArgs e)
            {
                TextRenderer.DrawText(e.Graphics, this.caption, Theme.BodyBold,
                    new Rectangle(18, 0, title.Width - 70, title.Height), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                using (Pen p = new Pen(Theme.Line))
                    e.Graphics.DrawLine(p, 0, title.Height - 1, title.Width, title.Height - 1);
            };
            title.MouseDown += delegate (object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            };
            Controls.Add(title);

            SysBtn close = new SysBtn();
            close.Kind = SysKind.Close;
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            close.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            title.Controls.Add(close);
            title.Resize += delegate
            { close.Location = new Point(title.Width - close.Width - 8, 8); };
            close.Location = new Point(title.Width - close.Width - 8, 8);

            Label lblNote = new Label();
            lblNote.Text = note;
            lblNote.AutoSize = false;
            lblNote.Location = new Point(20, 56);
            lblNote.Size = new Size(520, 36);
            lblNote.ForeColor = Theme.TextDim;
            lblNote.BackColor = Theme.Panel;
            Controls.Add(lblNote);

            foreach (PickItem p in items) list.Items.Add(p);
            list.Location = new Point(20, 98);
            list.Size = new Size(520, 364);
            list.CheckChanged += delegate { UpdateSum(); };
            Controls.Add(list);

            lblSum.AutoSize = false;
            lblSum.Location = new Point(20, 468);
            lblSum.Size = new Size(520, 20);
            lblSum.Font = Theme.Small;
            lblSum.ForeColor = Theme.TextDim;
            lblSum.BackColor = Theme.Panel;
            Controls.Add(lblSum);

            Panel foot = new Panel();
            foot.Dock = DockStyle.Bottom;
            foot.Height = 62;
            foot.BackColor = Theme.Panel;
            foot.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Line))
                    e.Graphics.DrawLine(p, 0, 0, foot.Width, 0);
            };
            Controls.Add(foot);

            FlatBtn all = Btn("모두 선택", BtnKind.Ghost);
            all.Location = new Point(20, 14);
            all.Click += delegate { list.SetAll(true); };
            foot.Controls.Add(all);

            FlatBtn none = Btn("모두 해제", BtnKind.Ghost);
            none.Location = new Point(124, 14);
            none.Click += delegate { list.SetAll(false); };
            foot.Controls.Add(none);

            FlatBtn ok = Btn("확인", BtnKind.Primary);
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            foot.Controls.Add(ok);

            FlatBtn cancel = Btn("취소", BtnKind.Ghost);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            foot.Controls.Add(cancel);

            EventHandler lay = delegate
            {
                cancel.Location = new Point(foot.Width - 20 - cancel.Width, 14);
                ok.Location = new Point(cancel.Left - 8 - ok.Width, 14);
            };
            foot.Resize += lay;
            lay(null, EventArgs.Empty);

            KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            };

            UpdateSum();
        }

        static FlatBtn Btn(string text, BtnKind kind)
        {
            FlatBtn b = new FlatBtn();
            b.Text = text;
            b.Kind = kind;
            b.Size = new Size(Math.Max(96, TextRenderer.MeasureText(text, Theme.Body).Width + 36), 34);
            return b;
        }

        void UpdateSum()
        {
            int on = 0, off = 0;
            foreach (object o in list.Items)
            {
                PickItem p = o as PickItem;
                if (p == null) continue;
                if (p.Checked) on++; else off++;
            }
            lblSum.Text = "보낼 것 " + on + "개" + (off > 0 ? " · 뺀 것 " + off + "개" : "");
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(Theme.Line))
                e.Graphics.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }
    }
}
