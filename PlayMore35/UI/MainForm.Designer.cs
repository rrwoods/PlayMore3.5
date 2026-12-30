namespace PlayMore35 {
    partial class MainForm {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing) {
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
        private void InitializeComponent() {
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.fileToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.newCharacterToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.loadCharacterToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.saveCharacterToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.optionsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.configureAttackRoutinesToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.trackActionCostsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.tabMain = new System.Windows.Forms.TabControl();
            this.pagBuild = new System.Windows.Forms.TabPage();
            this.buildTabControl = new PlayMore35.UI.BuildTabControl();
            this.pagInventory = new System.Windows.Forms.TabPage();
            this.pagCharacter = new System.Windows.Forms.TabPage();
            this.timelinePanel = new PlayMore35.TimelinePanel();
            this.tabMain.SuspendLayout();
            this.pagBuild.SuspendLayout();
            this.pagInventory.SuspendLayout();
            this.pagCharacter.SuspendLayout();
            this.menuStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabMain
            // 
            this.tabMain.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tabMain.Controls.Add(this.pagCharacter);
            this.tabMain.Controls.Add(this.pagInventory);
            this.tabMain.Controls.Add(this.pagBuild);
            this.tabMain.Location = new System.Drawing.Point(0, 24);
            this.tabMain.Name = "tabMain";
            this.tabMain.SelectedIndex = 0;
            this.tabMain.Size = new System.Drawing.Size(1289, 629);
            this.tabMain.TabIndex = 1;
            this.tabMain.Selected += new System.Windows.Forms.TabControlEventHandler(this.TabSwitch);
            // 
            // pagBuild
            // 
            this.pagBuild.Controls.Add(this.buildTabControl);
            this.pagBuild.Location = new System.Drawing.Point(4, 26);
            this.pagBuild.Name = "pagBuild";
            this.pagBuild.Size = new System.Drawing.Size(1281, 623);
            this.pagBuild.TabIndex = 2;
            this.pagBuild.Text = "Build";
            this.pagBuild.UseVisualStyleBackColor = true;
            this.pagBuild.Enter += new System.EventHandler(this.BuildTab_Enter);
            this.pagBuild.Leave += new System.EventHandler(this.BuildTab_Leave);
            // 
            // buildTabControl
            // 
            this.buildTabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.buildTabControl.Location = new System.Drawing.Point(0, 0);
            this.buildTabControl.Name = "buildTabControl";
            this.buildTabControl.Size = new System.Drawing.Size(1281, 623);
            this.buildTabControl.TabIndex = 0;
            // 
            // pagInventory
            // 
            this.pagInventory.Location = new System.Drawing.Point(4, 26);
            this.pagInventory.Name = "pagInventory";
            this.pagInventory.Padding = new System.Windows.Forms.Padding(3);
            this.pagInventory.Size = new System.Drawing.Size(1281, 623);
            this.pagInventory.TabIndex = 1;
            this.pagInventory.Text = "Inventory";
            this.pagInventory.UseVisualStyleBackColor = true;
            // 
            // pagCharacter
            // 
            this.pagCharacter.Location = new System.Drawing.Point(4, 26);
            this.pagCharacter.Name = "pagCharacter";
            this.pagCharacter.Padding = new System.Windows.Forms.Padding(3);
            this.pagCharacter.Size = new System.Drawing.Size(1281, 623);
            this.pagCharacter.TabIndex = 0;
            this.pagCharacter.Text = "Character";
            this.pagCharacter.UseVisualStyleBackColor = true;
            // 
            // timelinePanel
            // 
            this.timelinePanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.timelinePanel.Location = new System.Drawing.Point(0, 0);
            this.timelinePanel.Name = "timelinePanel";
            this.timelinePanel.Size = new System.Drawing.Size(1275, 46);
            this.timelinePanel.TabIndex = 1;
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fileToolStripMenuItem,
            this.optionsToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(1289, 24);
            this.menuStrip1.TabIndex = 0;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // fileToolStripMenuItem
            // 
            this.fileToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.newCharacterToolStripMenuItem,
            this.loadCharacterToolStripMenuItem,
            this.saveCharacterToolStripMenuItem});
            this.fileToolStripMenuItem.Name = "fileToolStripMenuItem";
            this.fileToolStripMenuItem.Size = new System.Drawing.Size(37, 20);
            this.fileToolStripMenuItem.Text = "File";
            // 
            // newCharacterToolStripMenuItem
            // 
            this.newCharacterToolStripMenuItem.Name = "newCharacterToolStripMenuItem";
            this.newCharacterToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.newCharacterToolStripMenuItem.Text = "New Character";
            this.newCharacterToolStripMenuItem.Click += new System.EventHandler(this.NewCharacter_Click);
            // 
            // loadCharacterToolStripMenuItem
            // 
            this.loadCharacterToolStripMenuItem.Name = "loadCharacterToolStripMenuItem";
            this.loadCharacterToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.loadCharacterToolStripMenuItem.Text = "Load Character...";
            this.loadCharacterToolStripMenuItem.Click += new System.EventHandler(this.LoadCharacter_Click);
            // 
            // saveCharacterToolStripMenuItem
            // 
            this.saveCharacterToolStripMenuItem.Name = "saveCharacterToolStripMenuItem";
            this.saveCharacterToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.saveCharacterToolStripMenuItem.Text = "Save Character...";
            this.saveCharacterToolStripMenuItem.Click += new System.EventHandler(this.SaveCharacter_Click);
            // 
            // optionsToolStripMenuItem
            // 
            this.optionsToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.configureAttackRoutinesToolStripMenuItem,
            this.trackActionCostsToolStripMenuItem});
            this.optionsToolStripMenuItem.Name = "optionsToolStripMenuItem";
            this.optionsToolStripMenuItem.Size = new System.Drawing.Size(61, 20);
            this.optionsToolStripMenuItem.Text = "Options";
            // 
            // configureAttackRoutinesToolStripMenuItem
            // 
            this.configureAttackRoutinesToolStripMenuItem.Name = "configureAttackRoutinesToolStripMenuItem";
            this.configureAttackRoutinesToolStripMenuItem.Size = new System.Drawing.Size(211, 22);
            this.configureAttackRoutinesToolStripMenuItem.Text = "Configure Attack Routines";
            this.configureAttackRoutinesToolStripMenuItem.Click += new System.EventHandler(this.ConfigureAttackRoutines_Click);
            // 
            // trackActionCostsToolStripMenuItem
            // 
            this.trackActionCostsToolStripMenuItem.Checked = true;
            this.trackActionCostsToolStripMenuItem.CheckOnClick = true;
            this.trackActionCostsToolStripMenuItem.CheckState = System.Windows.Forms.CheckState.Checked;
            this.trackActionCostsToolStripMenuItem.Name = "trackActionCostsToolStripMenuItem";
            this.trackActionCostsToolStripMenuItem.Size = new System.Drawing.Size(211, 22);
            this.trackActionCostsToolStripMenuItem.Text = "Track Action Costs";
            this.trackActionCostsToolStripMenuItem.Click += new System.EventHandler(this.TrackActionCosts_Click);
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(1289, 653);
            this.Controls.Add(this.tabMain);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "MainForm";
            this.Text = "PlayMore3.5";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.tabMain.ResumeLayout(false);
            this.pagBuild.ResumeLayout(false);
            this.pagBuild.PerformLayout();
            this.pagInventory.ResumeLayout(false);
            this.pagInventory.PerformLayout();
            this.pagCharacter.ResumeLayout(false);
            this.pagCharacter.PerformLayout();
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.TabControl tabMain;
        private System.Windows.Forms.TabPage pagInventory;
        private System.Windows.Forms.TabPage pagBuild;
        private PlayMore35.UI.BuildTabControl buildTabControl;
        private System.Windows.Forms.TabPage pagCharacter;
        public TimelinePanel timelinePanel;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem fileToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem newCharacterToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem loadCharacterToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem saveCharacterToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem optionsToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem configureAttackRoutinesToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem trackActionCostsToolStripMenuItem;
    }
}

