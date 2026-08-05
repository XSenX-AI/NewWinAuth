namespace NewAuth;

internal sealed class RenameTokenDialog : Form
{
    private readonly TextBox nameBox = new();

    public RenameTokenDialog(string currentName)
    {
        Text = AppText.RenameTitle;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(410, 126);
        Font = new Font("Segoe UI", 9F);

        Label prompt = new() { AutoSize = true, Location = new Point(16, 15), Text = AppText.RenamePrompt };
        nameBox.Location = new Point(16, 42);
        nameBox.Size = new Size(378, 23);
        nameBox.Text = currentName;
        nameBox.SelectAll();

        Button ok = new() { DialogResult = DialogResult.OK, Location = new Point(238, 84), Size = new Size(75, 26), Text = AppText.Ok };
        Button cancel = new() { DialogResult = DialogResult.Cancel, Location = new Point(319, 84), Size = new Size(75, 26), Text = AppText.Cancel };
        Controls.AddRange([prompt, nameBox, ok, cancel]);
        AcceptButton = ok;
        CancelButton = cancel;
        Shown += (_, _) => nameBox.Focus();
    }

    public string TokenName => nameBox.Text.Trim();
}
