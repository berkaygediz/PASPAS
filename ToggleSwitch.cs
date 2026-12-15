using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PASPAS
{
    public class ToggleSwitch : Control
    {
        private bool _checked;
        private Color _trackOff;
        private Color _trackOn;
        private Color _knob;

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(44, 22);
            Cursor = Cursors.Hand;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void ApplyPalette(ThemePalette palette)
        {
            _trackOff = palette.IsDark ? Color.FromArgb(70, 70, 76) : Color.FromArgb(205, 205, 210);
            _trackOn = palette.IsDark ? Color.FromArgb(56, 142, 60) : Color.FromArgb(46, 139, 87);
            _knob = Color.White;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Checked = !Checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int r = Height;
            var track = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Rounded(track, r / 2))
            using (var brush = new SolidBrush(_checked ? _trackOn : _trackOff))
            {
                g.FillPath(brush, path);
            }
            int knobSize = Height - 6;
            int knobX = _checked ? Width - knobSize - 3 : 3;
            using var knobBrush = new SolidBrush(_knob);
            g.FillEllipse(knobBrush, knobX, 3, knobSize, knobSize);
        }

        private static GraphicsPath Rounded(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
