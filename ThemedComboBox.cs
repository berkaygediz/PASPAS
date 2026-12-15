using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PASPAS
{
    public class ThemedSelect : Control
    {
        private readonly ContextMenuStrip _menu = new();
        private Color _bg = SystemColors.Window;
        private Color _fg = SystemColors.WindowText;
        private Color _border = SystemColors.ControlDark;
        private ThemePalette _palette;

        public event EventHandler SelectedIndexChanged;

        public ThemedSelect()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(200, 24);
            Cursor = Cursors.Hand;
            _menu.ShowImageMargin = false;
            _menu.Renderer = new PaletteRenderer();
        }

        public int SelectedIndex { get; private set; } = -1;
        public object SelectedItem { get; private set; }

        public string SelectedAction => (SelectedItem as ActionItemBase)?.ActionName;

        public void AddItem(string action, string label)
        {
            var item = new ActionItemBase(action, label);
            var menuItem = new ToolStripMenuItem(label) { Tag = item };
            menuItem.Click += (s, e) =>
            {
                SelectedItem = item;
                SelectedIndex = _menu.Items.IndexOf(menuItem);
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            };
            _menu.Items.Add(menuItem);
            if (SelectedIndex < 0)
            {
                SelectedItem = item;
                SelectedIndex = 0;
            }
        }

        public void ApplyPalette(ThemePalette palette)
        {
            _palette = palette;
            _bg = palette.BgInput;
            _fg = palette.FgText;
            _border = palette.BorderButton;
            _menu.BackColor = palette.BgCard;
            _menu.ForeColor = palette.FgText;
            if (_menu.Renderer is PaletteRenderer renderer) renderer.ApplyPalette(palette);
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (_menu.Items.Count == 0) return;
            _menu.Show(this, new Point(0, Height + 1));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var fill = new SolidBrush(_bg)) g.FillRectangle(fill, rect);
            using (var pen = new Pen(_border)) g.DrawRectangle(pen, rect);

            var label = (SelectedItem as ActionItemBase)?.LabelText ?? "";
            var textRect = new Rectangle(6, 0, Width - 28, Height);
            TextRenderer.DrawText(g, label, Font, textRect, _fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

            int cx = Width - 14;
            int cy = Height / 2;
            using var arrow = new SolidBrush(_fg);
            g.FillPolygon(arrow, new[]
            {
                new Point(cx - 4, cy - 2),
                new Point(cx + 4, cy - 2),
                new Point(cx, cy + 3),
            });
        }

        private sealed class PaletteRenderer : ToolStripProfessionalRenderer
        {
            private ThemePalette _palette;

            public PaletteRenderer() : base(new PaletteColors()) { }

            public void ApplyPalette(ThemePalette palette)
            {
                _palette = palette;
                if (ColorTable is PaletteColors colors) colors.ApplyPalette(palette);
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                if (_palette is null)
                {
                    base.OnRenderMenuItemBackground(e);
                    return;
                }
                var rect = new Rectangle(Point.Empty, e.Item.Size);
                using var brush = new SolidBrush(e.Item.Selected
                    ? (_palette.IsDark ? Color.FromArgb(70, 70, 76) : Color.FromArgb(210, 226, 245))
                    : _palette.BgCard);
                e.Graphics.FillRectangle(brush, rect);
            }
        }

        private sealed class PaletteColors : ProfessionalColorTable
        {
            private ThemePalette _palette;

            public void ApplyPalette(ThemePalette palette) => _palette = palette;

            public override Color ToolStripDropDownBackground => _palette?.BgCard ?? base.ToolStripDropDownBackground;
            public override Color MenuBorder => _palette?.BorderButton ?? base.MenuBorder;
            public override Color ImageMarginGradientBegin => _palette?.BgCard ?? base.ImageMarginGradientBegin;
            public override Color ImageMarginGradientMiddle => _palette?.BgCard ?? base.ImageMarginGradientMiddle;
            public override Color ImageMarginGradientEnd => _palette?.BgCard ?? base.ImageMarginGradientEnd;
            public override Color MenuItemBorder => _palette?.BorderButton ?? base.MenuItemBorder;
            public override Color MenuItemSelected => _palette?.BgInput ?? base.MenuItemSelected;
            public override Color MenuItemSelectedGradientBegin => _palette?.BgInput ?? base.MenuItemSelectedGradientBegin;
            public override Color MenuItemSelectedGradientEnd => _palette?.BgInput ?? base.MenuItemSelectedGradientEnd;
        }
    }

    public sealed class ActionItemBase
    {
        public string ActionName { get; }
        public string LabelText { get; }
        public ActionItemBase(string action, string label)
        {
            ActionName = action;
            LabelText = label;
        }
    }
}
