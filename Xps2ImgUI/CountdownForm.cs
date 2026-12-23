using System;
using System.Drawing;
using System.ComponentModel;
using System.Windows.Forms;

using Xps2Img.Shared.Localization.Forms;
using Xps2Img.Shared.Utils;

using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI;

internal sealed partial class CountdownForm : Form, IFormLocalization
{
    private const string HotKeyMarker = "&";

    private readonly string _headerText;

    public CountdownForm(string headerText, int countdownSeconds)
    {
        InitializeComponent();

        _headerText = headerText.ToLowerInvariant();

        countdownProgressBar.Maximum = countdownProgressBar.Value = countdownSeconds;

        this.EnableFormLocalization();
    }

    private void UpdateLabelText()
    {
        var value = countdownProgressBar.Value;
        textLabel.Text = string.Format(Resources.Strings.GoingToActionInFormat, _headerText.ToUpperFirst(), value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string OKText
    {
        get => okButton.Text;
        set => okButton.Text = value.Contains(HotKeyMarker) ? value : HotKeyMarker + value;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ConfirmChecked
    {
        get => confirmCheckBox.Checked;
        set => confirmCheckBox.Checked = value;
    }
    
    protected override void OnLoad(EventArgs args)
    {
        this.RemoveSystemMenuDisabledItems();

        confirmCheckBox.Text = Resources.Strings.AlwaysConfirmAndDoNotAskAgain;

        Text = Resources.Strings.WindowTitle;
        iconPictureBox.Image = SystemIcons.Exclamation.ToBitmap();

        ManageEvents(true);

        countdownTimer.Start();
        base.OnLoad(args);

        FitHeight();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);

        FitHeight();
    }

    // Form and its controls are scaled differently.
    private void FitHeight() =>
        ClientSize = ClientSize with { Height = buttonsTableLayoutPanel.Bottom + Padding.Bottom };

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        iconPictureBox.Image!.Dispose();
        countdownTimer.Dispose();

        ManageEvents(false);

        base.OnFormClosed(e);
    }

    private void ManageEvents(bool subscribe)
    {
        if (subscribe)
        {
            cancelButton.GotFocus += CancelButtonGotFocus;
        }
        else
        {
            cancelButton.GotFocus -= CancelButtonGotFocus;
        }
    }

    private void CancelButtonGotFocus(object? sender, EventArgs e)
    {
        ManageEvents(false);

        countdownTimer.Stop();

        textLabel.Text = string.Format(Resources.Strings.PressTheButtonFormat, _headerText);

        countdownProgressBar.Visible = false;
    }

    private void CountdownTimerTick(object? sender, EventArgs e)
    {
        if (countdownProgressBar.Value == 0)
        {
            countdownTimer.Stop();
            DialogResult = okButton.DialogResult;
            Close();
            return;
        }

        countdownProgressBar.Value--;

        UpdateLabelText();
    }

    public void UICultureChanged()
    {
        okButton.Text = Xps2Img.Shared.Resources.Strings.OK;
        cancelButton.Text = Xps2Img.Shared.Resources.Strings.Cancel;

        UpdateLabelText();
    }
}
