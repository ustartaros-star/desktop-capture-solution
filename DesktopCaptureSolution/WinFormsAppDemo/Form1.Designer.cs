namespace WinFormsAppDemo
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.pictureBox1 = new PictureBox();
            this.panel1 = new Panel();
            this.CaptureButton = new Button();
            this.CaptureModeBox = new ComboBox();
            this.label1 = new Label();
            ((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // pictureBox1
            // 
            this.pictureBox1.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            this.pictureBox1.Location = new Point(0, 0);
            this.pictureBox1.Name = "pictureBox1";
            this.pictureBox1.Size = new Size(873, 465);
            this.pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            this.pictureBox1.TabIndex = 0;
            this.pictureBox1.TabStop = false;
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.CaptureButton);
            this.panel1.Controls.Add(this.CaptureModeBox);
            this.panel1.Controls.Add(this.label1);
            this.panel1.Dock = DockStyle.Bottom;
            this.panel1.Location = new Point(0, 471);
            this.panel1.Name = "panel1";
            this.panel1.Size = new Size(873, 55);
            this.panel1.TabIndex = 1;
            // 
            // CaptureButton
            // 
            this.CaptureButton.Location = new Point(246, 19);
            this.CaptureButton.Name = "CaptureButton";
            this.CaptureButton.Size = new Size(75, 23);
            this.CaptureButton.TabIndex = 2;
            this.CaptureButton.Text = "开始采集";
            this.CaptureButton.UseVisualStyleBackColor = true;
            this.CaptureButton.Click += this.CaptureButton_Click;
            // 
            // CaptureModeBox
            // 
            this.CaptureModeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            this.CaptureModeBox.FormattingEnabled = true;
            this.CaptureModeBox.Location = new Point(110, 18);
            this.CaptureModeBox.Name = "CaptureModeBox";
            this.CaptureModeBox.Size = new Size(121, 25);
            this.CaptureModeBox.TabIndex = 1;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new Point(21, 21);
            this.label1.Name = "label1";
            this.label1.Size = new Size(83, 17);
            this.label1.TabIndex = 0;
            this.label1.Text = "选择采集类型:";
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new SizeF(7F, 17F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(873, 526);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.pictureBox1);
            this.Name = "Form1";
            this.Text = "MainFrm";
            ((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private PictureBox pictureBox1;
        private Panel panel1;
        private Button CaptureButton;
        private ComboBox CaptureModeBox;
        private Label label1;
    }
}
