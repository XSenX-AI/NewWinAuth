using System.Drawing.Drawing2D;
using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace NewAuth;

public sealed class AuthenticatorRow : Control
{
    private static readonly Color Countdown = Color.FromArgb(171, 204, 228);
    private AuthenticatorVisual _item;
    private readonly ToolStripMenuItem iconMenu;
    private bool isSelected;

    public AuthenticatorRow(AuthenticatorVisual item)
    {
        _item = item;
        BackColor = Color.White;
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 9F);
        Height = 84;
        Margin = Padding.Empty;
        MinimumSize = new Size(150, 84);
        ContextMenuStrip = CreateContextMenu(out iconMenu);
        ContextMenuStrip.Opening += (_, _) => Selected?.Invoke(this);
        AccessibleName = item.Name;
        AccessibleDescription = item.Status;
    }

    public event Action<AuthenticatorRow, string?>? IconChanged;
    public event Action<AuthenticatorRow>? Selected;
    public event Action<AuthenticatorRow>? RenameRequested;
    public event Action<AuthenticatorRow>? CopyCodeRequested;
    public event Action<AuthenticatorRow>? DeleteRequested;
    public event Action<AuthenticatorRow>? ShowSecretRequested;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsSelected
    {
        get => isSelected;
        set { if (isSelected != value) { isSelected = value; Invalidate(); } }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public AuthenticatorVisual Item
    {
        get => _item;
        set { _item = value; AccessibleName = value.Name; AccessibleDescription = value.Status; Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics graphics = e.Graphics;
        graphics.Clear(isSelected ? Color.FromArgb(219, 239, 250) : Color.White);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        graphics.DrawImage(UiAssets.Image(_item.IconName), new Rectangle(8, 22, 36, 36));
        int textWidth = Math.Max(68, Width - 92);
        TextRenderer.DrawText(graphics, _item.Name, Font, new Rectangle(50, 14, textWidth, 22), Color.FromArgb(45, 45, 45), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
        using Font codeFont = new("Arial", 14.25F, FontStyle.Bold);
        TextRenderer.DrawText(graphics, string.IsNullOrWhiteSpace(_item.Code) ? "------" : _item.Code, codeFont, new Rectangle(50, 37, textWidth, 28), Color.FromArgb(20, 20, 20), TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
        Rectangle indicator = new(Width - 38, 26, 28, 28);
        if (_item.IsLocked)
        {
            graphics.DrawImage(UiAssets.Image("RefreshIconWithLock.png"), indicator);
        }
        else
        {
            DrawCountdown(graphics, indicator, _item.RemainingFraction);
        }
        using Pen divider = new(Color.FromArgb(235, 235, 235));
        graphics.DrawLine(divider, 0, Height - 1, Width, Height - 1);
        graphics.DrawLine(divider, Width - 1, 8, Width - 1, Height - 9);
        if (isSelected)
        {
            using Pen selectedBorder = new(Color.FromArgb(0, 120, 190), 2F);
            graphics.DrawRectangle(selectedBorder, 1, 1, Width - 3, Height - 3);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Selected?.Invoke(this);
        base.OnMouseDown(e);
    }

    private static void DrawCountdown(Graphics graphics, Rectangle bounds, double fraction)
    {
        using Brush background = new SolidBrush(Color.FromArgb(244, 248, 251));
        using Brush fill = new SolidBrush(Countdown);
        using Pen outline = new(Color.FromArgb(197, 217, 232));
        graphics.FillEllipse(background, bounds);
        graphics.FillPie(fill, bounds, -90F, (float)(360d * Math.Clamp(fraction, 0d, 1d)));
        graphics.DrawEllipse(outline, bounds);
    }

    private ContextMenuStrip CreateContextMenu(out ToolStripMenuItem iconMenuItem)
    {
        ContextMenuStrip menu = new() { ShowImageMargin = false };
        ToolStripMenuItem copyCode = new(AppText.CopyCode);
        copyCode.Click += (_, _) => CopyCodeRequested?.Invoke(this);
        menu.Items.Add(copyCode);
        ToolStripMenuItem showSecret = new(AppText.ShowSecret);
        showSecret.Click += (_, _) => ShowSecretRequested?.Invoke(this);
        menu.Items.Add(showSecret);
        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem delete = new(AppText.DeleteToken);
        delete.Click += (_, _) => DeleteRequested?.Invoke(this);
        menu.Items.Add(delete);
        ToolStripMenuItem rename = new(AppText.Rename);
        rename.Click += (_, _) => RenameRequested?.Invoke(this);
        menu.Items.Add(rename);
        ToolStripMenuItem iconMenu = new(AppText.SetIcon);
        iconMenuItem = iconMenu;
        iconMenu.DropDownOpening += (_, _) =>
        {
            if (iconMenu.DropDownItems.Count == 0)
            {
                BuildIconMenu(iconMenu);
            }
            UpdateIconChecks(iconMenu.DropDownItems);
        };
        menu.Items.Add(iconMenu);
        return menu;
    }

    private void BuildIconMenu(ToolStripMenuItem iconMenuItem)
    {
        AddIconItem(iconMenuItem.DropDownItems, AppText.UseDefaultIcon, string.Empty, null);
        iconMenuItem.DropDownItems.Add(new ToolStripSeparator());
        foreach (AuthenticatorIconChoice choice in AuthenticatorIcons.General)
        {
            AddIconItem(iconMenuItem.DropDownItems, choice.Name, choice.FileName, UiAssets.Image(choice.FileName));
        }
        foreach (AuthenticatorIconGroup group in AuthenticatorIcons.Groups)
        {
            ToolStripMenuItem groupItem = new(group.Name, UiAssets.Image(group.GroupIcon));
            foreach (AuthenticatorIconChoice choice in group.Icons)
            {
                AddIconItem(groupItem.DropDownItems, choice.Name, choice.FileName, UiAssets.Image(choice.FileName));
            }
            iconMenuItem.DropDownItems.Add(groupItem);
        }
        iconMenuItem.DropDownItems.Add(new ToolStripSeparator());
        ToolStripMenuItem other = new(AppText.CustomIcon + "...");
        other.Click += (_, _) => SelectCustomIcon();
        iconMenuItem.DropDownItems.Add(other);
    }

    private void AddIconItem(ToolStripItemCollection items, string text, string skin, Image? image)
    {
        ToolStripMenuItem item = new(text, image) { Tag = skin };
        item.Click += (_, _) => IconChanged?.Invoke(this, skin.Length == 0 ? null : skin);
        items.Add(item);
    }

    private void UpdateIconChecks(ToolStripItemCollection items)
    {
        foreach (ToolStripItem item in items)
        {
            if (item is not ToolStripMenuItem menuItem) continue;
            if (menuItem.Tag is string skin)
            {
                menuItem.Checked = string.IsNullOrEmpty(skin)
                    ? string.IsNullOrWhiteSpace(_item.Skin)
                    : skin.Equals(_item.Skin, StringComparison.OrdinalIgnoreCase);
            }
            if (menuItem.HasDropDownItems) UpdateIconChecks(menuItem.DropDownItems);
        }
    }

    private void SelectCustomIcon()
    {
        using OpenFileDialog dialog = new()
        {
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files (*.*)|*.*",
            Title = AppText.ChooseIcon
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        try
        {
            using Image source = Image.FromFile(dialog.FileName);
            using Bitmap scaled = new(48, 48, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(scaled))
            {
                graphics.SmoothingMode = SmoothingMode.HighQuality;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.DrawImage(source, new Rectangle(0, 0, 48, 48));
            }
            using MemoryStream stream = new();
            scaled.Save(stream, ImageFormat.Png);
            IconChanged?.Invoke(this, "base64:" + Convert.ToBase64String(stream.ToArray()));
        }
        catch (Exception exception) when (exception is ArgumentException or ExternalException or OutOfMemoryException)
        {
            MessageBox.Show(FindForm(), $"Unable to load icon: {exception.Message}", "NewWinAuth", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
