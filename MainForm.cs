using System.Runtime.InteropServices;
using System.Xml;
using System.Diagnostics;

namespace NewAuth;

public partial class MainForm : Form
{
    private const string ProjectUrl = "https://github.com/XSenX-AI/NewWinAuth";
    private const int WmNclButtonDown = 0x00A1;
    private const int HtCaption = 0x0002;
    private const int TilesPerRow = 5;
    private readonly List<AuthenticatorEntry> authenticators = [];
    private readonly List<AuthenticatorRow> authenticatorRows = [];
    private readonly System.Windows.Forms.Timer refreshTimer = new() { Interval = 250 };
    private readonly ToolTip toolTip = new();

    public MainForm()
    {
        InitializeComponent();
        Icon = UiAssets.Icon("NewWinAuth.ico");
        addButton.Text = AppText.AddToken;
        optionsButton.AccessibleName = AppText.Settings;
        toolTip.SetToolTip(optionsButton, AppText.Settings);
        BuildAddMenu();
        BuildOptionsMenu();
        Resize += (_, _) => ResizeTiles();
        FormClosed += (_, _) => toolTip.Dispose();
        Shown += (_, _) => LoadConfiguration();
        refreshTimer.Tick += (_, _) => RefreshCodes();
        minimizeButton.BringToFront();
        closeButton.BringToFront();
        optionsButton.BringToFront();
        UpdateEmptyState();
    }

    public void SetAuthenticators(IEnumerable<AuthenticatorVisual> items)
    {
        authenticatorList.SuspendLayout();
        authenticatorList.Controls.Clear();
        authenticatorRows.Clear();
        foreach (AuthenticatorVisual item in items)
        {
            AuthenticatorRow row = new(item) { Width = TileWidth };
            int entryIndex = authenticatorRows.Count;
            row.IconChanged += (_, skin) => ChangeIcon(entryIndex, skin);
            row.Selected += _ => SelectToken(entryIndex);
            row.RenameRequested += _ => RenameToken(entryIndex);
            row.CopyCodeRequested += _ => CopyTokenCode(entryIndex);
            row.DeleteRequested += _ => DeleteToken(entryIndex);
            // Let the context menu close and release input capture before opening a modal window.
            row.ShowSecretRequested += _ => BeginInvoke(() => ShowTokenSecret(entryIndex));
            authenticatorRows.Add(row);
            authenticatorList.Controls.Add(row);
        }
        authenticatorList.ResumeLayout();
        UpdateEmptyState();
    }

    private void SelectToken(int index)
    {
        for (int rowIndex = 0; rowIndex < authenticatorRows.Count; rowIndex++)
        {
            authenticatorRows[rowIndex].IsSelected = rowIndex == index;
        }
    }

    private void RenameToken(int index)
    {
        SelectToken(index);
        AuthenticatorEntry entry = authenticators[index];
        using RenameTokenDialog dialog = new(entry.Name);
        if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.TokenName) || dialog.TokenName == entry.Name)
        {
            return;
        }

        try
        {
            NewWinAuthXmlLoader.UpdateName(entry.Id, dialog.TokenName);
            entry.Name = dialog.TokenName;
            authenticatorRows[index].Item = entry.GetVisual(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or XmlException or InvalidDataException)
        {
            ShowOperationError(exception);
        }
    }

    private void CopyTokenCode(int index)
    {
        SelectToken(index);
        string code = authenticators[index].GetVisual(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).Code;
        if (string.IsNullOrWhiteSpace(code) || code == "------") return;
        try
        {
            Clipboard.SetText(code);
        }
        catch (ExternalException exception)
        {
            ShowOperationError(exception);
        }
    }

    private void DeleteToken(int index)
    {
        SelectToken(index);
        AuthenticatorEntry entry = authenticators[index];
        if (MessageBox.Show(this, AppText.DeleteConfirm(entry.Name), AppText.DeleteToken, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            NewWinAuthXmlLoader.DeleteAuthenticator(entry.Id);
            authenticators.RemoveAt(index);
            SetAuthenticators(authenticators.Select(item => item.GetVisual(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or XmlException or InvalidDataException)
        {
            ShowOperationError(exception);
        }
    }

    private void ShowTokenSecret(int index)
    {
        SelectToken(index);
        AuthenticatorEntry entry = authenticators[index];
        if (entry.SecretKey is null)
        {
            MessageBox.Show(this, AppText.TokenUnavailable, AppText.SecretKey, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using SecretKeyForm form = new(entry);
        bool wasTopMost = TopMost;
        try
        {
            // Transfer the owner's topmost state so it cannot obscure the modal window.
            TopMost = false;
            form.TopMost = wasTopMost;
            form.Shown += (_, _) =>
            {
                form.BringToFront();
                form.Activate();
            };
            form.ShowDialog(this);
        }
        finally
        {
            TopMost = wasTopMost;
            BringToFront();
            Activate();
        }
    }

    private void ShowOperationError(Exception exception) => MessageBox.Show(this, exception.Message, "NewWinAuth", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private void LoadConfiguration()
    {
        refreshTimer.Stop();
        try
        {
            authenticators.Clear();
            authenticators.AddRange(NewWinAuthXmlLoader.Load());
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            SetAuthenticators(authenticators.Select(item => item.GetVisual(now)));
            Text = $"NewWinAuth - {NewWinAuthXmlLoader.FileName}";
            refreshTimer.Start();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or XmlException or InvalidDataException or NotSupportedException)
        {
            authenticators.Clear();
            SetAuthenticators([]);
            introLabel.Text = exception.Message;
            introLabel.ForeColor = Color.FromArgb(180, 40, 40);
            introLabel.Visible = true;
            Text = "NewWinAuth - XML 读取失败";
        }
    }

    private void ChangeIcon(int index, string? skin)
    {
        try
        {
            AuthenticatorEntry entry = authenticators[index];
            NewWinAuthXmlLoader.UpdateSkin(entry.Id, skin);
            entry.Skin = skin;
            authenticatorRows[index].Item = entry.GetVisual(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or XmlException or InvalidDataException or ArgumentException)
        {
            MessageBox.Show(this, exception.Message, "NewWinAuth", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RefreshCodes()
    {
        if (authenticatorRows.Count != authenticators.Count)
        {
            return;
        }

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        for (int index = 0; index < authenticators.Count; index++)
        {
            authenticatorRows[index].Item = authenticators[index].GetVisual(now);
        }
    }

    private int TileWidth
    {
        get
        {
            int available = authenticatorList.ClientSize.Width;
            if (authenticatorList.VerticalScroll.Visible)
            {
                available -= SystemInformation.VerticalScrollBarWidth;
            }

            return Math.Max(150, available / TilesPerRow);
        }
    }

    private void BuildAddMenu()
    {
        AddAuthenticatorItem(AppText.AddGenericAuthenticator, "NewWinAuthIcon.png", null);
        addMenu.Items.Add(new ToolStripSeparator());
        AddAuthenticatorItem(AppText.AddAuthenticator("Google"), "GoogleIcon.png", () => ShowAddTokenDialog(
            "Google", "WinAuth.GoogleAuthenticator", "GoogleIcon.png", ["GoogleIcon.png", "Google2Icon.png", "ChromeIcon.png"]));
        AddAuthenticatorItem(AppText.AddAuthenticator("Microsoft"), "MicrosoftAuthenticatorIcon.png", () => ShowAddTokenDialog(
            "Microsoft", "WinAuth.MicrosoftAuthenticator", "MicrosoftAuthenticatorIcon.png", ["MicrosoftAuthenticatorIcon.png", "Windows8Icon.png", "Windows7Icon.png"]));
        AddAuthenticatorItem(AppText.AddAuthenticator("Battle.net"), "BattleNetAuthenticatorIcon.png", null);
        AddAuthenticatorItem(AppText.AddAuthenticator("Guild Wars 2"), "GuildWarsAuthenticatorIcon.png", null);
        AddAuthenticatorItem(AppText.AddAuthenticator("Glyph / Trion"), "GlyphIcon.png", null);
        AddAuthenticatorItem(AppText.AddAuthenticator("Steam"), "SteamAuthenticatorIcon.png", null);
        addMenu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem import = new(AppText.Import + "...");
        import.Click += (_, _) => BeginInvoke(ImportConfiguration);
        addMenu.Items.Add(import);
    }

    private void AddAuthenticatorItem(string text, string iconName, Action? action)
    {
        ToolStripMenuItem item = new(text, UiAssets.Image(iconName)) { Enabled = action is not null };
        if (action is not null) item.Click += (_, _) => BeginInvoke(action);
        addMenu.Items.Add(item);
    }

    private void ShowAddTokenDialog(string provider, string typeName, string defaultIcon, IReadOnlyList<string> iconChoices)
    {
        using AddTokenForm dialog = new(provider, typeName, defaultIcon, iconChoices,
            secret => authenticators.Any(entry => entry.SecretKey is byte[] existing && existing.AsSpan().SequenceEqual(secret)));
        bool wasTopMost = TopMost;
        DialogResult result;
        try
        {
            TopMost = false;
            dialog.TopMost = wasTopMost;
            dialog.Shown += (_, _) =>
            {
                dialog.BringToFront();
                dialog.Activate();
            };
            result = dialog.ShowDialog(this);
        }
        finally
        {
            TopMost = wasTopMost;
            BringToFront();
            Activate();
        }
        if (result != DialogResult.OK) return;

        try
        {
            NewWinAuthXmlLoader.AddAuthenticator(dialog.TokenName, dialog.TypeName, dialog.SelectedSkin, dialog.SecretKey, dialog.CodeDigits);
            LoadConfiguration();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or XmlException or InvalidDataException or ArgumentException or InvalidOperationException)
        {
            ShowOperationError(exception);
        }
    }

    private void ImportConfiguration()
    {
        using OpenFileDialog dialog = new()
        {
            CheckFileExists = true,
            Filter = "Authenticator files (*.xml;*.txt)|*.xml;*.txt|XML files (*.xml)|*.xml|Text files (*.txt)|*.txt|All files (*.*)|*.*",
            InitialDirectory = AppContext.BaseDirectory,
            Title = AppText.ImportTitle
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            ImportResult result = NewWinAuthXmlLoader.Import(dialog.FileName);
            if (result.Imported != 0) LoadConfiguration();
            MessageBox.Show(this, AppText.ImportResult(result.Imported, result.Duplicates, result.Invalid), AppText.ImportTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or XmlException or InvalidDataException or NotSupportedException or FormatException)
        {
            ShowOperationError(exception);
        }
    }

    private void BuildOptionsMenu()
    {
        optionsMenu.ShowImageMargin = false;
        ToolStripMenuItem export = new(AppText.Export + "...");
        export.Click += (_, _) => ExportConfiguration();
        optionsMenu.Items.Add(export);
        ToolStripMenuItem about = new(AppText.About);
        about.Click += (_, _) => OpenProjectPage();
        optionsMenu.Items.Add(about);
    }

    private void ExportConfiguration()
    {
        using SaveFileDialog dialog = new()
        {
            AddExtension = true,
            DefaultExt = "txt",
            FileName = $"NewAuth-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            InitialDirectory = AppContext.BaseDirectory,
            Title = AppText.ExportTitle
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            NewWinAuthXmlLoader.Export(dialog.FileName);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException or InvalidDataException or FormatException)
        {
            ShowOperationError(exception);
        }
    }

    private void OpenProjectPage()
    {
        try
        {
            Process.Start(new ProcessStartInfo(ProjectUrl) { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            ShowOperationError(exception);
        }
    }

    private void UpdateEmptyState()
    {
        bool empty = authenticatorList.Controls.Count == 0;
        introLabel.Visible = empty;
        authenticatorList.Visible = !empty;
        int rows = Math.Max(1, (authenticatorList.Controls.Count + TilesPerRow - 1) / TilesPerRow);
        int workingAreaHeight = Screen.FromControl(this).WorkingArea.Height;
        int maximumClientHeight = Math.Max(MinimumSize.Height, Math.Min(MaximumSize.Height, workingAreaHeight));
        ClientSize = new Size(ClientSize.Width, Math.Clamp(116 + rows * 84, MinimumSize.Height, maximumClientHeight));
    }

    private void ResizeTiles()
    {
        int width = TileWidth;
        foreach (Control control in authenticatorList.Controls)
        {
            control.Width = width;
        }
    }

    private void AuthenticatorList_MouseEnter(object? sender, EventArgs e)
    {
        if (!authenticatorList.ContainsFocus)
        {
            authenticatorList.Focus();
        }
    }

    private void AddButton_Click(object? sender, EventArgs e) => addMenu.Show(addButton, new Point(0, addButton.Height));
    private void OptionsButton_Click(object? sender, EventArgs e) => optionsMenu.Show(optionsButton, new Point(optionsButton.Width - optionsMenu.PreferredSize.Width, -optionsMenu.PreferredSize.Height));
    private void MinimizeButton_Click(object? sender, EventArgs e) => WindowState = FormWindowState.Minimized;
    private void CloseButton_Click(object? sender, EventArgs e) => Close();
    private void CloseButton_MouseEnter(object? sender, EventArgs e) => closeButton.ForeColor = Color.White;
    private void CloseButton_MouseLeave(object? sender, EventArgs e) => closeButton.ForeColor = Color.FromArgb(52, 52, 52);

    private void TitlePanel_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        ReleaseCapture();
        SendMessage(Handle, WmNclButtonDown, HtCaption, 0);
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, int wParam, int lParam);
}
