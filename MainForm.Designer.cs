#nullable enable

namespace NewAuth;

partial class MainForm
{
    private System.ComponentModel.IContainer? components;
    private Panel titlePanel = null!;
    private Panel accentBar = null!;
    private Label titleLabel = null!;
    private Button minimizeButton = null!;
    private Button closeButton = null!;
    private FlowLayoutPanel authenticatorList = null!;
    private Label introLabel = null!;
    private Panel commandPanel = null!;
    private Button addButton = null!;
    private Button optionsButton = null!;
    private ContextMenuStrip addMenu = null!;
    private ContextMenuStrip optionsMenu = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        accentBar = new Panel();
        titlePanel = new Panel();
        titleLabel = new Label();
        minimizeButton = new Button();
        closeButton = new Button();
        authenticatorList = new FlowLayoutPanel();
        introLabel = new Label();
        commandPanel = new Panel();
        addButton = new Button();
        optionsButton = new Button();
        addMenu = new ContextMenuStrip(components);
        optionsMenu = new ContextMenuStrip(components);
        titlePanel.SuspendLayout();
        commandPanel.SuspendLayout();
        SuspendLayout();

        accentBar.BackColor = Color.FromArgb(0, 174, 219);
        accentBar.Dock = DockStyle.Top;
        accentBar.Height = 4;

        titlePanel.BackColor = Color.White;
        titlePanel.Controls.Add(titleLabel);
        titlePanel.Controls.Add(minimizeButton);
        titlePanel.Controls.Add(closeButton);
        titlePanel.Dock = DockStyle.Top;
        titlePanel.Size = new Size(1040, 46);
        titlePanel.MouseDown += TitlePanel_MouseDown;

        titleLabel.AutoSize = true;
        titleLabel.Font = new Font("Segoe UI", 12F);
        titleLabel.ForeColor = Color.FromArgb(70, 70, 70);
        titleLabel.Location = new Point(16, 12);
        titleLabel.Text = "NewWinAuth";
        titleLabel.MouseDown += TitlePanel_MouseDown;

        minimizeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        minimizeButton.FlatAppearance.BorderSize = 0;
        minimizeButton.FlatStyle = FlatStyle.Flat;
        minimizeButton.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        minimizeButton.BackColor = Color.White;
        minimizeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(229, 229, 229);
        minimizeButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(204, 204, 204);
        minimizeButton.Font = new Font("Segoe MDL2 Assets", 9F, FontStyle.Regular);
        minimizeButton.ForeColor = Color.FromArgb(52, 52, 52);
        minimizeButton.Location = new Point(948, 4);
        minimizeButton.Size = new Size(46, 42);
        minimizeButton.TabStop = false;
        minimizeButton.Text = "";
        minimizeButton.UseVisualStyleBackColor = false;
        minimizeButton.Click += MinimizeButton_Click;

        closeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        closeButton.FlatAppearance.BorderSize = 0;
        closeButton.BackColor = Color.White;
        closeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(232, 17, 35);
        closeButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(190, 10, 25);
        closeButton.FlatStyle = FlatStyle.Flat;
        closeButton.Font = new Font("Segoe MDL2 Assets", 9F, FontStyle.Regular);
        closeButton.ForeColor = Color.FromArgb(52, 52, 52);
        closeButton.Location = new Point(994, 4);
        closeButton.Size = new Size(46, 42);
        closeButton.TabStop = false;
        closeButton.Text = "";
        closeButton.UseVisualStyleBackColor = false;
        closeButton.Click += CloseButton_Click;
        closeButton.MouseEnter += CloseButton_MouseEnter;
        closeButton.MouseLeave += CloseButton_MouseLeave;

        authenticatorList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        authenticatorList.AutoScroll = true;
        authenticatorList.BackColor = Color.White;
        authenticatorList.FlowDirection = FlowDirection.LeftToRight;
        authenticatorList.Location = new Point(20, 50);
        authenticatorList.Margin = Padding.Empty;
        authenticatorList.Padding = Padding.Empty;
        authenticatorList.Size = new Size(1000, 100);
        authenticatorList.TabStop = true;
        authenticatorList.WrapContents = true;
        authenticatorList.MouseEnter += AuthenticatorList_MouseEnter;

        introLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        introLabel.Font = new Font("Segoe UI", 9.5F);
        introLabel.ForeColor = Color.FromArgb(70, 70, 70);
        introLabel.Location = new Point(23, 73);
        introLabel.Size = new Size(977, 36);
        introLabel.Text = "Click the \"Add\" button to create or import your authenticator";

        commandPanel.BackColor = Color.White;
        commandPanel.Controls.Add(addButton);
        commandPanel.Controls.Add(optionsButton);
        commandPanel.Dock = DockStyle.Bottom;
        commandPanel.Size = new Size(1040, 50);

        addButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        addButton.BackColor = Color.FromArgb(242, 242, 242);
        addButton.FlatAppearance.BorderColor = Color.FromArgb(210, 210, 210);
        addButton.FlatStyle = FlatStyle.Flat;
        addButton.Font = new Font("Segoe UI", 9F);
        addButton.Location = new Point(20, 9);
        addButton.Size = new Size(92, 32);
        addButton.Text = "Add";
        addButton.UseVisualStyleBackColor = false;
        addButton.Click += AddButton_Click;

        optionsButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        optionsButton.BackColor = Color.FromArgb(238, 241, 243);
        optionsButton.FlatAppearance.BorderColor = Color.FromArgb(185, 192, 197);
        optionsButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(218, 231, 239);
        optionsButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(196, 216, 228);
        optionsButton.FlatStyle = FlatStyle.Flat;
        optionsButton.Image = UiAssets.Image("OptionsIcon.png");
        optionsButton.ImageAlign = ContentAlignment.MiddleCenter;
        optionsButton.Location = new Point(988, 9);
        optionsButton.Padding = Padding.Empty;
        optionsButton.Size = new Size(40, 32);
        optionsButton.TabStop = false;
        optionsButton.Text = string.Empty;
        optionsButton.UseVisualStyleBackColor = false;
        optionsButton.Click += OptionsButton_Click;

        BackColor = Color.White;
        ClientSize = new Size(1040, 200);
        Controls.Add(introLabel);
        Controls.Add(authenticatorList);
        Controls.Add(commandPanel);
        Controls.Add(titlePanel);
        Controls.Add(accentBar);
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 9F);
        FormBorderStyle = FormBorderStyle.None;
        MaximumSize = new Size(1620, 1080);
        MinimumSize = new Size(840, 200);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "NewWinAuth";
        TopMost = true;
        titlePanel.ResumeLayout(false);
        titlePanel.PerformLayout();
        commandPanel.ResumeLayout(false);
        ResumeLayout(false);
    }
}
