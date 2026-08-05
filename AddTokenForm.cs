namespace NewAuth;

internal sealed class AddTokenForm : Form
{
    private readonly string provider;
    private readonly string typeName;
    private readonly string defaultIcon;
    private readonly TextBox nameField = new();
    private readonly TextBox secretCodeField = new();
    private readonly TextBox codeField = new();
    private readonly Button verifyButton = new();
    private readonly List<Button> iconButtons = [];
    private readonly System.Windows.Forms.Timer codeTimer = new() { Interval = 250 };
    private readonly Func<byte[], bool>? duplicateChecker;
    private byte[]? verifiedSecret;
    private int verifiedDigits = 6;
    private string selectedIcon;

    public AddTokenForm(string provider, string typeName, string defaultIcon, IReadOnlyList<string> iconChoices, Func<byte[], bool>? duplicateChecker = null)
    {
        this.provider = provider;
        this.typeName = typeName;
        this.defaultIcon = defaultIcon;
        this.duplicateChecker = duplicateChecker;
        selectedIcon = defaultIcon;

        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(480, 360);
        Font = new Font("Segoe UI", 9F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = AppText.AddAuthenticator(provider);
        Icon = UiAssets.Icon("NewWinAuth.ico");

        Label nameLabel = CreateLabel(AppText.TokenName + "：", new Point(24, 28), new Size(96, 24));
        nameField.Location = new Point(124, 24);
        nameField.Size = new Size(332, 28);
        nameField.Text = provider;

        Label iconLabel = CreateLabel(AppText.Icon + "：", new Point(24, 79), new Size(96, 24));
        FlowLayoutPanel iconPanel = new()
        {
            Location = new Point(124, 64),
            Size = new Size(332, 64),
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            WrapContents = false
        };
        foreach (string iconName in iconChoices.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            Button iconButton = new()
            {
                AccessibleName = iconName,
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Image = UiAssets.Image(iconName),
                ImageAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(0, 0, 8, 0),
                Size = new Size(56, 56),
                Tag = iconName,
                TabStop = false,
                UseVisualStyleBackColor = false
            };
            iconButton.Click += IconButton_Click;
            iconButtons.Add(iconButton);
            iconPanel.Controls.Add(iconButton);
        }
        UpdateIconSelection();

        secretCodeField.Location = new Point(24, 145);
        secretCodeField.PlaceholderText = AppText.SecretCodePlaceholder;
        secretCodeField.Size = new Size(432, 28);
        secretCodeField.TextChanged += (_, _) => InvalidateVerification();

        verifyButton.Location = new Point(165, 188);
        verifyButton.Size = new Size(150, 32);
        verifyButton.Text = AppText.VerifyToken;
        verifyButton.UseVisualStyleBackColor = true;
        verifyButton.Click += (_, _) => VerifySecret(true);

        codeField.Font = new Font("Arial", 26F, FontStyle.Bold);
        codeField.ForeColor = Color.FromArgb(20, 20, 20);
        codeField.Location = new Point(24, 232);
        codeField.Size = new Size(432, 52);
        codeField.Text = "------";
        codeField.TextAlign = HorizontalAlignment.Center;
        codeField.BackColor = Color.White;
        codeField.BorderStyle = BorderStyle.None;
        codeField.ReadOnly = true;
        codeField.ShortcutsEnabled = true;
        codeField.Click += (_, _) => codeField.SelectAll();

        Panel separator = new() { BackColor = Color.FromArgb(230, 230, 230), Location = new Point(0, 299), Size = new Size(480, 1) };
        Button okButton = new()
        {
            Location = new Point(300, 315),
            Size = new Size(75, 30),
            Text = AppText.Ok,
            UseVisualStyleBackColor = true
        };
        okButton.Click += OkButton_Click;
        Button cancelButton = new()
        {
            DialogResult = DialogResult.Cancel,
            Location = new Point(381, 315),
            Size = new Size(75, 30),
            Text = AppText.Cancel,
            UseVisualStyleBackColor = true
        };

        AcceptButton = okButton;
        CancelButton = cancelButton;
        Controls.AddRange([nameLabel, nameField, iconLabel, iconPanel, secretCodeField, verifyButton, codeField, separator, okButton, cancelButton]);
        codeTimer.Tick += (_, _) => UpdateCode();
        FormClosed += (_, _) => codeTimer.Dispose();
    }

    public string TokenName { get; private set; } = string.Empty;
    public string TypeName => typeName;
    public string? SelectedSkin => selectedIcon.Equals(defaultIcon, StringComparison.OrdinalIgnoreCase) ? null : selectedIcon;
    public byte[] SecretKey => verifiedSecret ?? throw new InvalidOperationException(AppText.VerifyRequired);
    public int CodeDigits => verifiedDigits;

    private static Label CreateLabel(string text, Point location, Size size) => new()
    {
        AutoEllipsis = true,
        Location = location,
        Size = size,
        Text = text,
        TextAlign = ContentAlignment.MiddleLeft
    };

    private void IconButton_Click(object? sender, EventArgs e)
    {
        if (sender is Button { Tag: string iconName })
        {
            selectedIcon = iconName;
            UpdateIconSelection();
        }
    }

    private void UpdateIconSelection()
    {
        foreach (Button button in iconButtons)
        {
            bool selected = button.Tag is string iconName && iconName.Equals(selectedIcon, StringComparison.OrdinalIgnoreCase);
            button.BackColor = selected ? Color.FromArgb(219, 239, 250) : Color.White;
            button.FlatAppearance.BorderColor = selected ? Color.FromArgb(0, 120, 190) : Color.FromArgb(210, 210, 210);
            button.FlatAppearance.BorderSize = selected ? 2 : 1;
        }
    }

    private void InvalidateVerification()
    {
        verifiedSecret = null;
        codeTimer.Stop();
        codeField.Text = "------";
    }

    private bool VerifySecret(bool showError)
    {
        try
        {
            ParsedOtpSecret parsed = OtpSecretParser.Parse(secretCodeField.Text);
            if (parsed.IsHotp) throw new FormatException();
            verifiedSecret = parsed.SecretKey;
            verifiedDigits = parsed.CodeDigits;
            if (!string.IsNullOrWhiteSpace(parsed.Label) && (string.IsNullOrWhiteSpace(nameField.Text) || nameField.Text == provider))
            {
                nameField.Text = parsed.Label;
            }
            UpdateCode();
            codeTimer.Start();
            return true;
        }
        catch (Exception exception) when (exception is FormatException or UriFormatException)
        {
            InvalidateVerification();
            if (showError)
            {
                MessageBox.Show(this, AppText.InvalidSecret, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return false;
        }
    }

    private void UpdateCode()
    {
        if (verifiedSecret is null) return;
        long counter = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        codeField.Text = TotpCalculator.Calculate(verifiedSecret, counter, verifiedDigits);
    }

    private void OkButton_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(nameField.Text))
        {
            MessageBox.Show(this, AppText.NameRequired, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            nameField.Focus();
            return;
        }
        if (verifiedSecret is null && !VerifySecret(true)) return;
        if (duplicateChecker?.Invoke(verifiedSecret!) == true)
        {
            MessageBox.Show(this, AppText.DuplicateToken, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        TokenName = nameField.Text.Trim();
        DialogResult = DialogResult.OK;
        Close();
    }
}
