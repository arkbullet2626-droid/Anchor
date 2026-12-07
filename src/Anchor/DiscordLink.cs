using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Anchor;

/// <summary>
/// Small "Join our Discord" link: the Discord logo drawn from vector path data,
/// with optional text. Click, Enter or Space opens the Opifex Studios invite.
/// </summary>
sealed class DiscordLink : Control
{
    public const string InviteUrl = "https://discord.gg/u6D34HzhQx";

    // Discord logo (simple-icons, CC0) in a 24x24 box; only M, C and Z commands.
    const string IconPath24 = "M20.317 4.37C18.761 3.656 17.119 3.146 15.432 2.855 15.4 2.849 15.369 2.864 15.353 2.892 15.142 3.267 14.909 3.756 14.745 4.141 12.9 3.865 11.065 3.865 9.258 4.141 9.095 3.748 8.852 3.267 8.641 2.892 8.625 2.864 8.593 2.85 8.562 2.855 6.875 3.146 5.233 3.655 3.677 4.37 3.664 4.375 3.652 4.385 3.645 4.397 0.533 9.046 -0.319 13.58 0.099 18.058 0.102 18.08 0.113 18.1 0.13 18.114 2.183 19.622 4.172 20.537 6.123 21.143 6.154 21.153 6.188 21.142 6.207 21.116 6.669 20.485 7.081 19.82 7.433 19.122 7.443 19.102 7.444 19.08 7.436 19.059 7.428 19.039 7.412 19.023 7.392 19.016 6.739 18.768 6.118 18.466 5.52 18.124 5.498 18.11 5.483 18.087 5.482 18.062 5.48 18.036 5.492 18.011 5.512 17.996 5.638 17.902 5.764 17.804 5.884 17.704 5.906 17.686 5.936 17.682 5.962 17.694 9.889 19.487 14.142 19.487 18.023 17.694 18.049 17.682 18.079 17.685 18.101 17.703 18.222 17.802 18.347 17.902 18.474 17.996 18.495 18.011 18.506 18.036 18.505 18.061 18.504 18.087 18.49 18.11 18.468 18.123 17.869 18.473 17.243 18.771 16.595 19.015 16.574 19.023 16.558 19.039 16.55 19.059 16.543 19.079 16.544 19.102 16.554 19.122 16.914 19.82 17.326 20.484 17.779 21.115 17.798 21.141 17.832 21.153 17.863 21.143 19.824 20.537 21.813 19.621 23.865 18.114 23.883 18.101 23.895 18.081 23.897 18.059 24.397 12.882 23.059 8.385 20.348 4.398 20.342 4.385 20.33 4.375 20.317 4.37ZM8.02 15.331C6.837 15.331 5.863 14.245 5.863 12.912 5.863 11.579 6.819 10.493 8.02 10.493 9.231 10.493 10.196 11.589 10.177 12.912 10.177 14.246 9.221 15.331 8.02 15.331ZM15.995 15.331C14.812 15.331 13.838 14.245 13.838 12.912 13.838 11.579 14.793 10.493 15.995 10.493 17.206 10.493 18.171 11.589 18.152 12.912 18.152 14.246 17.206 15.331 15.995 15.331Z";

    bool _hover;

    public Color NormalColor { get; set; } = SystemColors.HotTrack;
    public Color HoverColor { get; set; } = SystemColors.Highlight;

    public DiscordLink(string text = "Join our Discord")
    {
        Text = text;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleName = "Join the Opifex Studios Discord";
        AccessibleRole = AccessibleRole.Link;
        Size = GetPreferredSize(Size.Empty);
    }

    int IconSize => Math.Max(16, Font.Height + 2);

    public override Size GetPreferredSize(Size proposedSize)
    {
        int w = IconSize;
        if (!string.IsNullOrEmpty(Text))
            w += 6 + TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        return new Size(w + 2, IconSize + 4);
    }

    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); Size = GetPreferredSize(Size.Empty); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Size = GetPreferredSize(Size.Empty); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnClick(EventArgs e) { base.OnClick(e); OpenInvite(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space) { OpenInvite(); e.Handled = true; }
    }

    public static void OpenInvite()
    {
        try { Process.Start(new ProcessStartInfo(InviteUrl) { UseShellExecute = true }); } catch { }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var color = _hover || Focused ? HoverColor : NormalColor;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int s = IconSize;
        var box = new RectangleF(0, (Height - s) / 2f, s, s);
        using (var path = BuildIcon(box))
        using (var brush = new SolidBrush(color))
            g.FillPath(brush, path);

        if (!string.IsNullOrEmpty(Text))
        {
            var textRect = new Rectangle(s + 6, 0, Width - s - 6, Height);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding;
            if (_hover) using (var u = new Font(Font, FontStyle.Underline)) TextRenderer.DrawText(g, Text, u, textRect, color, flags);
            else TextRenderer.DrawText(g, Text, Font, textRect, color, flags);
        }
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle);
    }

    /// <summary>Builds the logo path scaled into <paramref name="box"/>.</summary>
    static GraphicsPath BuildIcon(RectangleF box)
    {
        float k = Math.Min(box.Width, box.Height) / 24f;
        PointF P(float x, float y) => new(box.X + x * k, box.Y + y * k);

        var path = new GraphicsPath(FillMode.Winding);
        var tokens = Regex.Matches(IconPath24, @"[MCZ]|-?\d*\.?\d+");
        char cmd = 'M';
        PointF cur = PointF.Empty;
        var nums = new List<float>();

        void Flush()
        {
            if (cmd == 'M' && nums.Count >= 2) { path.StartFigure(); cur = P(nums[0], nums[1]); }
            else if (cmd == 'C')
                for (int i = 0; i + 5 < nums.Count; i += 6)
                {
                    var c1 = P(nums[i], nums[i + 1]); var c2 = P(nums[i + 2], nums[i + 3]); var end = P(nums[i + 4], nums[i + 5]);
                    path.AddBezier(cur, c1, c2, end);
                    cur = end;
                }
            nums.Clear();
        }

        foreach (Match t in tokens)
        {
            char c = t.Value[0];
            if (c is 'M' or 'C' or 'Z')
            {
                Flush();
                cmd = c;
                if (c == 'Z') path.CloseFigure();
            }
            else nums.Add(float.Parse(t.Value, CultureInfo.InvariantCulture));
        }
        Flush();
        return path;
    }
}
