using Net.Codecrete.QrCodeGenerator;

namespace NewAuth;

internal sealed class SecretKeyForm : Form
{
    public SecretKeyForm(AuthenticatorEntry entry)
    {
        if (entry.SecretKey is null) throw new ArgumentException(AppText.TokenUnavailable, nameof(entry));

        string secret = Base32Encoder.Encode(entry.SecretKey);
        string uri = $"otpauth://totp/{Uri.EscapeDataString(entry.Name)}?secret={secret}&digits={entry.CodeDigits}&period={entry.PeriodSeconds}";

        Text = AppText.SecretKey;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(480, 366);
        Font = new Font("Segoe UI", 9F);

        TextBox secretBox = new()
        {
            Location = new Point(20, 20),
            ReadOnly = true,
            Size = new Size(440, 23),
            Text = secret
        };
        PictureBox qrImage = new()
        {
            BackColor = Color.White,
            Image = RenderQr(uri, 240),
            Location = new Point(120, 62),
            Size = new Size(240, 240),
            SizeMode = PictureBoxSizeMode.Normal
        };
        Button close = new()
        {
            DialogResult = DialogResult.OK,
            Location = new Point(385, 322),
            Size = new Size(75, 26),
            Text = AppText.Close
        };
        Controls.AddRange([secretBox, qrImage, close]);
        AcceptButton = close;
        CancelButton = close;
        Shown += (_, _) => secretBox.SelectAll();
    }

    private static Bitmap RenderQr(string content, int size)
    {
        QrCode qr = QrCode.EncodeText(content, QrCode.Ecc.Medium);
        const int border = 4;
        int modules = qr.Size + border * 2;
        int scale = Math.Max(1, size / modules);
        int renderedSize = modules * scale;
        Bitmap bitmap = new(size, size);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.White);
        int offset = (size - renderedSize) / 2;
        using Brush black = new SolidBrush(Color.Black);
        for (int y = 0; y < qr.Size; y++)
        {
            for (int x = 0; x < qr.Size; x++)
            {
                if (qr.GetModule(x, y))
                {
                    graphics.FillRectangle(black, offset + (x + border) * scale, offset + (y + border) * scale, scale, scale);
                }
            }
        }
        return bitmap;
    }
}
