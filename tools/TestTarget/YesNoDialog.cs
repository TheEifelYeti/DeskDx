namespace TestTarget;

/// <summary>
/// App-owned modal Yes/No dialog with fixed German buttons.
/// </summary>
/// <remarks>
/// A WinForms <see cref="MessageBox"/> labels its buttons with the OS UI language — "Ja"/"Nein" on
/// German Windows, "Yes"/"No" on the English CI runner — which would make the dialog watcher's
/// text-based answers locale-dependent. A migrated legacy application ships its own dialog on
/// every machine, so TestTarget does too.
/// </remarks>
public sealed class YesNoDialog : Form
{
    private YesNoDialog(string text, string caption)
    {
        Text = caption;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(300, 92);

        var message = new Label
        {
            Text = text,
            Location = new Point(12, 12),
            AutoSize = true,
        };

        var yes = new Button
        {
            Name = "btnYes",
            Text = "Ja",
            DialogResult = DialogResult.Yes,
            Location = new Point(104, 50),
            Size = new Size(80, 28),
        };

        var no = new Button
        {
            Name = "btnNo",
            Text = "Nein",
            DialogResult = DialogResult.No,
            Location = new Point(196, 50),
            Size = new Size(80, 28),
        };

        Controls.Add(message);
        Controls.Add(yes);
        Controls.Add(no);
        AcceptButton = yes;
    }

    /// <summary>Shows the dialog modally and returns the pressed answer, like a Yes/No message box.</summary>
    public static DialogResult Show(IWin32Window owner, string text, string caption)
    {
        using var dialog = new YesNoDialog(text, caption);
        return dialog.ShowDialog(owner);
    }
}
