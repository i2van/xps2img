using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

using TKageyu.Utils;

using Xps2Img.Shared.Localization.Forms;
using Xps2Img.Shared.Utils.System;

using Xps2ImgUI.Settings;
using Xps2ImgUI.Utils.UI;

namespace Xps2ImgUI;

internal sealed partial class AboutForm : Form, IFormLocalization
{
    private const int IconSize = 48;

    public AboutForm()
    {
        InitializeComponent();

        this.EnableFormLocalization();
    }

    protected override void OnLoad(EventArgs e)
    {
        this.RemoveSystemMenuDisabledItems();

        using (var iconExtractor = new IconExtractor(Application.ExecutablePath))
        {
            iconPictureBox.Image = IconExtractor.SplitIcon(iconExtractor.GetIcon(0)).First(static icon => icon.Width == IconSize).ToBitmap();
        }

        // Disabled link color is not used if the whole label is disabled.
        checkForUpdatesLinkLabel.Links[0].Enabled = CheckForUpdatesEnabled;
        checkForUpdatesLinkLabel.TabStop = CheckForUpdatesEnabled;

        base.OnLoad(e);
    }

    public void UICultureChanged()
    {
        copyrightLabel.Text = AssemblyInfo.Copyright;
        aboutLabel.Text = SettingsManager.IsPortable ? Resources.Strings.HelpAbout_DescriptionPortable : Resources.Strings.HelpAbout_Description;

        Text = string.Format(Resources.Strings.HelpAbout_Title, Resources.Strings.WindowTitle, AssemblyInfo.AssemblyVersion);

        closeButton.Text = Resources.Strings.Close;

        siteLinkLabel.Text = Resources.Strings.HelpAbout_SiteLinkLabel;
        historyLinkLabel.Text = Resources.Strings.HelpAbout_HistoryLinkLabel;
        checkForUpdatesLinkLabel.Text = Resources.Strings.HelpAbout_CheckForUpdatesLinkLabel;
    }

    protected override void OnHelpRequested(HelpEventArgs e)
    {
        e.Handled = true;
        ShowHelp();
    }

    private void SiteLinkLabelLinkClicked(object? sender, LinkLabelLinkClickedEventArgs e) =>
        Explorer.ShellExecute(AssemblyInfo.Company);

    private void AboutFormHelpButtonClicked(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        ShowHelp();
    }

    private static void ShowHelp() =>
        HelpUtils.ShowHelpTableOfContents();

    private void HistoryLinkLabelLinkClicked(object? sender, LinkLabelLinkClickedEventArgs e) =>
        HelpUtils.ShowReleases();

    private void CheckForUpdatesLinkLabelLinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
    {
        // Disabled link still might be activated by assistive technology.
        if (!CheckForUpdatesEnabled)
        {
            return;
        }

        CheckForUpdates = true;
        Close();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CheckForUpdatesEnabled { get; set; }
    public bool CheckForUpdates { get; private set; }
}
