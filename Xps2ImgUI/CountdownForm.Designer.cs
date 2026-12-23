namespace Xps2ImgUI
{
    partial class CountdownForm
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
            this.components = new System.ComponentModel.Container();
            this.cancelButton = new System.Windows.Forms.Button();
            this.okButton = new System.Windows.Forms.Button();
            this.iconPictureBox = new System.Windows.Forms.PictureBox();
            this.countdownTimer = new System.Windows.Forms.Timer(this.components);
            this.countdownProgressBar = new System.Windows.Forms.ProgressBar();
            this.textLabel = new System.Windows.Forms.Label();
            this.confirmCheckBox = new System.Windows.Forms.CheckBox();
            this.messagePanel = new System.Windows.Forms.Panel();
            this.countdownPanel = new System.Windows.Forms.Panel();
            this.buttonsFlowLayoutPanel = new System.Windows.Forms.FlowLayoutPanel();
            ((System.ComponentModel.ISupportInitialize)(this.iconPictureBox)).BeginInit();
            this.messagePanel.SuspendLayout();
            this.countdownPanel.SuspendLayout();
            this.buttonsFlowLayoutPanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // cancelButton
            // 
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.cancelButton.Location = new System.Drawing.Point(436, 8);
            this.cancelButton.Margin = new System.Windows.Forms.Padding(3, 8, 0, 3);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(75, 23);
            this.cancelButton.TabIndex = 1;
            this.cancelButton.Text = "cancelButton";
            this.cancelButton.UseVisualStyleBackColor = true;
            // 
            // okButton
            // 
            this.okButton.AutoSize = true;
            this.okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.okButton.Location = new System.Drawing.Point(358, 8);
            this.okButton.Margin = new System.Windows.Forms.Padding(0, 8, 0, 3);
            this.okButton.Name = "okButton";
            this.okButton.Size = new System.Drawing.Size(75, 23);
            this.okButton.TabIndex = 0;
            this.okButton.Text = "okButton";
            this.okButton.UseVisualStyleBackColor = true;
            // 
            // iconPictureBox
            // 
            this.iconPictureBox.Dock = System.Windows.Forms.DockStyle.Left;
            this.iconPictureBox.Location = new System.Drawing.Point(0, 0);
            this.iconPictureBox.Name = "iconPictureBox";
            this.iconPictureBox.Size = new System.Drawing.Size(32, 32);
            this.iconPictureBox.SizeMode = System.Windows.Forms.PictureBoxSizeMode.CenterImage;
            this.iconPictureBox.TabIndex = 0;
            this.iconPictureBox.TabStop = false;
            // 
            // countdownTimer
            // 
            this.countdownTimer.Interval = 1000;
            this.countdownTimer.Tick += new System.EventHandler(this.CountdownTimerTick);
            // 
            // countdownProgressBar
            // 
            this.countdownProgressBar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.countdownProgressBar.Location = new System.Drawing.Point(0, 0);
            this.countdownProgressBar.Name = "countdownProgressBar";
            this.countdownProgressBar.Size = new System.Drawing.Size(511, 10);
            this.countdownProgressBar.Style = System.Windows.Forms.ProgressBarStyle.Continuous;
            this.countdownProgressBar.TabIndex = 0;
            // 
            // textLabel
            // 
            this.textLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textLabel.Location = new System.Drawing.Point(32, 0);
            this.textLabel.Name = "textLabel";
            this.textLabel.Padding = new System.Windows.Forms.Padding(6, 0, 0, 0);
            this.textLabel.Size = new System.Drawing.Size(479, 32);
            this.textLabel.TabIndex = 1;
            this.textLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // confirmCheckBox
            // 
            this.confirmCheckBox.AutoSize = true;
            this.confirmCheckBox.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.confirmCheckBox.Location = new System.Drawing.Point(8, 93);
            this.confirmCheckBox.Name = "confirmCheckBox";
            this.confirmCheckBox.Size = new System.Drawing.Size(15, 14);
            this.confirmCheckBox.TabIndex = 1;
            this.confirmCheckBox.UseVisualStyleBackColor = true;
            // 
            // messagePanel
            // 
            this.messagePanel.Controls.Add(this.textLabel);
            this.messagePanel.Controls.Add(this.iconPictureBox);
            this.messagePanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.messagePanel.Location = new System.Drawing.Point(8, 7);
            this.messagePanel.Name = "messagePanel";
            this.messagePanel.Padding = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.messagePanel.Size = new System.Drawing.Size(511, 40);
            this.messagePanel.TabIndex = 3;
            // 
            // countdownPanel
            // 
            // Keeps the space when the progress bar is hidden.
            this.countdownPanel.Controls.Add(this.countdownProgressBar);
            this.countdownPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.countdownPanel.Location = new System.Drawing.Point(8, 47);
            this.countdownPanel.Name = "countdownPanel";
            this.countdownPanel.Size = new System.Drawing.Size(511, 10);
            this.countdownPanel.TabIndex = 2;
            // 
            // buttonsFlowLayoutPanel
            // 
            this.buttonsFlowLayoutPanel.AutoSize = true;
            this.buttonsFlowLayoutPanel.Controls.Add(this.cancelButton);
            this.buttonsFlowLayoutPanel.Controls.Add(this.okButton);
            this.buttonsFlowLayoutPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttonsFlowLayoutPanel.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.buttonsFlowLayoutPanel.Location = new System.Drawing.Point(8, 57);
            this.buttonsFlowLayoutPanel.Name = "buttonsFlowLayoutPanel";
            this.buttonsFlowLayoutPanel.Size = new System.Drawing.Size(511, 34);
            this.buttonsFlowLayoutPanel.TabIndex = 0;
            this.buttonsFlowLayoutPanel.WrapContents = false;
            // 
            // CountdownForm
            // 
            this.AcceptButton = this.okButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.cancelButton;
            this.ClientSize = new System.Drawing.Size(527, 116);
            this.Controls.Add(this.messagePanel);
            this.Controls.Add(this.countdownPanel);
            this.Controls.Add(this.buttonsFlowLayoutPanel);
            this.Controls.Add(this.confirmCheckBox);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "CountdownForm";
            this.Padding = new System.Windows.Forms.Padding(8, 7, 8, 9);
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            ((System.ComponentModel.ISupportInitialize)(this.iconPictureBox)).EndInit();
            this.messagePanel.ResumeLayout(false);
            this.countdownPanel.ResumeLayout(false);
            this.buttonsFlowLayoutPanel.ResumeLayout(false);
            this.buttonsFlowLayoutPanel.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Panel messagePanel;
        private System.Windows.Forms.Panel countdownPanel;
        private System.Windows.Forms.FlowLayoutPanel buttonsFlowLayoutPanel;
        private System.Windows.Forms.Button cancelButton;
        private System.Windows.Forms.Button okButton;
        private System.Windows.Forms.PictureBox iconPictureBox;
        private System.Windows.Forms.Timer countdownTimer;
        private System.Windows.Forms.ProgressBar countdownProgressBar;
        private System.Windows.Forms.Label textLabel;
        private System.Windows.Forms.CheckBox confirmCheckBox;

    }
}

