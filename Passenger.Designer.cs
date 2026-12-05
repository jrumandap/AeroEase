namespace AeroEase
{
    partial class Passenger
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlSidebar;
        private System.Windows.Forms.Panel pnlLogoBox;
        private System.Windows.Forms.Label lblBrand;
        private System.Windows.Forms.Label lblSubBrand;
        private System.Windows.Forms.Button btnNavHome;
        private System.Windows.Forms.Button btnNavSearch;
        private System.Windows.Forms.Button btnNavReserve;
        private System.Windows.Forms.Button btnNavBookings;
        private System.Windows.Forms.Button btnNavProfile;
        private System.Windows.Forms.Button btnLogout;
        private System.Windows.Forms.Panel pnlMain;
        private System.Windows.Forms.Panel pnlTopBar;
        private System.Windows.Forms.Label lblPageTitle;
        private System.Windows.Forms.Label lblWelcome;
        private System.Windows.Forms.Panel pnlContentHost;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pnlSidebar = new System.Windows.Forms.Panel();
            this.pnlLogoBox = new System.Windows.Forms.Panel();
            this.lblBrand = new System.Windows.Forms.Label();
            this.lblSubBrand = new System.Windows.Forms.Label();
            this.btnNavHome = new System.Windows.Forms.Button();
            this.btnNavSearch = new System.Windows.Forms.Button();
            this.btnNavReserve = new System.Windows.Forms.Button();
            this.btnNavBookings = new System.Windows.Forms.Button();
            this.btnNavProfile = new System.Windows.Forms.Button();
            this.btnLogout = new System.Windows.Forms.Button();
            this.pnlMain = new System.Windows.Forms.Panel();
            this.pnlTopBar = new System.Windows.Forms.Panel();
            this.lblPageTitle = new System.Windows.Forms.Label();
            this.lblWelcome = new System.Windows.Forms.Label();
            this.pnlContentHost = new System.Windows.Forms.Panel();

            this.pnlSidebar.SuspendLayout();
            this.pnlMain.SuspendLayout();
            this.pnlTopBar.SuspendLayout();
            this.SuspendLayout();

            this.pnlSidebar.BackColor = System.Drawing.Color.FromArgb(13, 32, 68);
            this.pnlSidebar.Controls.Add(this.btnLogout);
            this.pnlSidebar.Controls.Add(this.btnNavProfile);
            this.pnlSidebar.Controls.Add(this.btnNavBookings);
            this.pnlSidebar.Controls.Add(this.btnNavReserve);
            this.pnlSidebar.Controls.Add(this.btnNavSearch);
            this.pnlSidebar.Controls.Add(this.btnNavHome);
            this.pnlSidebar.Controls.Add(this.lblSubBrand);
            this.pnlSidebar.Controls.Add(this.lblBrand);
            this.pnlSidebar.Controls.Add(this.pnlLogoBox);
            this.pnlSidebar.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlSidebar.Location = new System.Drawing.Point(0, 0);
            this.pnlSidebar.Name = "pnlSidebar";
            this.pnlSidebar.Size = new System.Drawing.Size(240, 740);
            this.pnlSidebar.TabIndex = 0;

            this.pnlLogoBox.BackColor = System.Drawing.Color.FromArgb(250, 204, 21);
            this.pnlLogoBox.Location = new System.Drawing.Point(22, 24);
            this.pnlLogoBox.Name = "pnlLogoBox";
            this.pnlLogoBox.Size = new System.Drawing.Size(40, 40);
            this.pnlLogoBox.TabIndex = 0;

            this.lblBrand.AutoSize = true;
            this.lblBrand.Font = new System.Drawing.Font("Segoe UI", 14.5F, System.Drawing.FontStyle.Bold);
            this.lblBrand.ForeColor = System.Drawing.Color.White;
            this.lblBrand.Location = new System.Drawing.Point(70, 22);
            this.lblBrand.Name = "lblBrand";
            this.lblBrand.Size = new System.Drawing.Size(102, 28);
            this.lblBrand.TabIndex = 1;
            this.lblBrand.Text = "AeroEase";

            this.lblSubBrand.AutoSize = true;
            this.lblSubBrand.Font = new System.Drawing.Font("Segoe UI", 8.2F);
            this.lblSubBrand.ForeColor = System.Drawing.Color.FromArgb(180, 198, 226);
            this.lblSubBrand.Location = new System.Drawing.Point(72, 49);
            this.lblSubBrand.Name = "lblSubBrand";
            this.lblSubBrand.Size = new System.Drawing.Size(96, 15);
            this.lblSubBrand.TabIndex = 2;
            this.lblSubBrand.Text = "Passenger Portal";

            this.btnNavHome.Location = new System.Drawing.Point(16, 105);
            this.btnNavHome.Name = "btnNavHome";
            this.btnNavHome.Size = new System.Drawing.Size(224, 46);
            this.btnNavHome.TabIndex = 3;
            this.btnNavHome.Text = "Home";

            this.btnNavSearch.Location = new System.Drawing.Point(16, 158);
            this.btnNavSearch.Name = "btnNavSearch";
            this.btnNavSearch.Size = new System.Drawing.Size(224, 46);
            this.btnNavSearch.TabIndex = 4;
            this.btnNavSearch.Text = "Search Flights";

            this.btnNavReserve.Location = new System.Drawing.Point(16, 211);
            this.btnNavReserve.Name = "btnNavReserve";
            this.btnNavReserve.Size = new System.Drawing.Size(224, 46);
            this.btnNavReserve.TabIndex = 5;
            this.btnNavReserve.Text = "Reserve Flight";

            this.btnNavBookings.Location = new System.Drawing.Point(16, 264);
            this.btnNavBookings.Name = "btnNavBookings";
            this.btnNavBookings.Size = new System.Drawing.Size(224, 46);
            this.btnNavBookings.TabIndex = 6;
            this.btnNavBookings.Text = "My Bookings";

            this.btnNavProfile.Location = new System.Drawing.Point(16, 317);
            this.btnNavProfile.Name = "btnNavProfile";
            this.btnNavProfile.Size = new System.Drawing.Size(224, 46);
            this.btnNavProfile.TabIndex = 7;
            this.btnNavProfile.Text = "My Profile";

            this.btnLogout.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnLogout.BackColor = System.Drawing.Color.FromArgb(250, 204, 21);
            this.btnLogout.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnLogout.FlatAppearance.BorderSize = 0;
            this.btnLogout.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLogout.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnLogout.ForeColor = System.Drawing.Color.FromArgb(13, 32, 68);
            this.btnLogout.Location = new System.Drawing.Point(22, 672);
            this.btnLogout.Name = "btnLogout";
            this.btnLogout.Size = new System.Drawing.Size(196, 42);
            this.btnLogout.TabIndex = 8;
            this.btnLogout.Text = "Logout";
            this.btnLogout.UseVisualStyleBackColor = false;
            this.btnLogout.Click += new System.EventHandler(this.btnLogout_Click);

            this.pnlMain.BackColor = System.Drawing.Color.FromArgb(244, 246, 250);
            this.pnlMain.Controls.Add(this.pnlContentHost);
            this.pnlMain.Controls.Add(this.pnlTopBar);
            this.pnlMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlMain.Location = new System.Drawing.Point(240, 0);
            this.pnlMain.Name = "pnlMain";
            this.pnlMain.Size = new System.Drawing.Size(960, 740);
            this.pnlMain.TabIndex = 1;

            this.pnlTopBar.BackColor = System.Drawing.Color.White;
            this.pnlTopBar.Controls.Add(this.lblWelcome);
            this.pnlTopBar.Controls.Add(this.lblPageTitle);
            this.pnlTopBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTopBar.Location = new System.Drawing.Point(0, 0);
            this.pnlTopBar.Name = "pnlTopBar";
            this.pnlTopBar.Size = new System.Drawing.Size(960, 64);
            this.pnlTopBar.TabIndex = 0;

            this.lblPageTitle.AutoSize = true;
            this.lblPageTitle.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Bold);
            this.lblPageTitle.ForeColor = System.Drawing.Color.FromArgb(13, 32, 68);
            this.lblPageTitle.Location = new System.Drawing.Point(24, 17);
            this.lblPageTitle.Name = "lblPageTitle";
            this.lblPageTitle.Size = new System.Drawing.Size(72, 28);
            this.lblPageTitle.TabIndex = 0;
            this.lblPageTitle.Text = "Home";

            this.lblWelcome.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblWelcome.AutoSize = true;
            this.lblWelcome.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblWelcome.ForeColor = System.Drawing.Color.FromArgb(13, 32, 68);
            this.lblWelcome.Location = new System.Drawing.Point(750, 22);
            this.lblWelcome.Name = "lblWelcome";
            this.lblWelcome.Size = new System.Drawing.Size(180, 17);
            this.lblWelcome.TabIndex = 1;
            this.lblWelcome.Text = "Welcome, Passenger";

            this.pnlContentHost.BackColor = System.Drawing.Color.FromArgb(244, 246, 250);
            this.pnlContentHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlContentHost.Location = new System.Drawing.Point(0, 64);
            this.pnlContentHost.Name = "pnlContentHost";
            this.pnlContentHost.Size = new System.Drawing.Size(960, 676);
            this.pnlContentHost.TabIndex = 1;

            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1200, 740);
            this.Controls.Add(this.pnlMain);
            this.Controls.Add(this.pnlSidebar);
            this.MinimumSize = new System.Drawing.Size(1120, 700);
            this.Name = "Passenger";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "AeroEase - Passenger Portal";
            this.pnlSidebar.ResumeLayout(false);
            this.pnlSidebar.PerformLayout();
            this.pnlMain.ResumeLayout(false);
            this.pnlTopBar.ResumeLayout(false);
            this.pnlTopBar.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}