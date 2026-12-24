namespace Xps2ImgUI
{
    partial class PreferencesForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.cancelButton = new System.Windows.Forms.Button();
            this.okButton = new System.Windows.Forms.Button();
            this.preferencesPropertyGrid = new Xps2ImgUI.Controls.PropertyGridEx.PropertyGridEx();
            this.buttonsFlowLayoutPanel = new Xps2ImgUI.Controls.ButtonsFlowLayoutPanel();
            this.buttonsFlowLayoutPanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // cancelButton
            // 
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.cancelButton.Location = new System.Drawing.Point(423, 4);
            this.cancelButton.Margin = new System.Windows.Forms.Padding(3, 4, 0, 0);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(75, 23);
            this.cancelButton.TabIndex = 1;
            this.cancelButton.Text = "cancelButton";
            this.cancelButton.UseVisualStyleBackColor = true;
            // 
            // okButton
            // 
            this.okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.okButton.Location = new System.Drawing.Point(345, 4);
            this.okButton.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.okButton.Name = "okButton";
            this.okButton.Size = new System.Drawing.Size(75, 23);
            this.okButton.TabIndex = 0;
            this.okButton.Text = "okButton";
            this.okButton.UseVisualStyleBackColor = true;
            // 
            // buttonsFlowLayoutPanel
            // 
            this.buttonsFlowLayoutPanel.AutoSize = true;
            this.buttonsFlowLayoutPanel.Controls.Add(this.cancelButton);
            this.buttonsFlowLayoutPanel.Controls.Add(this.okButton);
            this.buttonsFlowLayoutPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttonsFlowLayoutPanel.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.buttonsFlowLayoutPanel.Location = new System.Drawing.Point(7, 414);
            this.buttonsFlowLayoutPanel.Name = "buttonsFlowLayoutPanel";
            this.buttonsFlowLayoutPanel.Size = new System.Drawing.Size(498, 27);
            this.buttonsFlowLayoutPanel.TabIndex = 1;
            this.buttonsFlowLayoutPanel.WrapContents = false;
            // 
            // preferencesPropertyGrid
            // 
            this.preferencesPropertyGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            this.preferencesPropertyGrid.IsSplitterFixed = true;
            this.preferencesPropertyGrid.LineColor = System.Drawing.SystemColors.InactiveBorder;
            this.preferencesPropertyGrid.Location = new System.Drawing.Point(7, 1);
            this.preferencesPropertyGrid.Name = "preferencesPropertyGrid";
            this.preferencesPropertyGrid.Size = new System.Drawing.Size(498, 413);
            this.preferencesPropertyGrid.TabIndex = 0;
            this.preferencesPropertyGrid.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.PreferencesPropertyGridPropertyValueChanged);
            // 
            // PreferencesForm
            // 
            this.AcceptButton = this.okButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.cancelButton;
            this.ClientSize = new System.Drawing.Size(512, 447);
            this.Controls.Add(this.preferencesPropertyGrid);
            this.Controls.Add(this.buttonsFlowLayoutPanel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.HelpButton = true;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "PreferencesForm";
            this.Padding = new System.Windows.Forms.Padding(7, 1, 7, 6);
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.HelpButtonClicked += new System.ComponentModel.CancelEventHandler(this.PreferencesFormHelpButtonClicked);
            this.buttonsFlowLayoutPanel.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private Xps2ImgUI.Controls.ButtonsFlowLayoutPanel buttonsFlowLayoutPanel;
        private System.Windows.Forms.Button cancelButton;
        private System.Windows.Forms.Button okButton;
        private Controls.PropertyGridEx.PropertyGridEx preferencesPropertyGrid;
    }
}