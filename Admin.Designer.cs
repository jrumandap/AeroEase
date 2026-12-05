namespace AeroEase
{
    partial class Admin
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlSidebar;
        private System.Windows.Forms.Panel pnlLogoBox;
        private System.Windows.Forms.Label lblBrand;
        private System.Windows.Forms.Label lblSubBrand;
        private System.Windows.Forms.Button btnNavDashboard;
        private System.Windows.Forms.Button btnNavFlights;
        private System.Windows.Forms.Button btnNavSchedules;
        private System.Windows.Forms.Button btnNavSeats;
        private System.Windows.Forms.Button btnNavPassengers;
        private System.Windows.Forms.Button btnNavReservations;
        private System.Windows.Forms.Button btnNavPayments;
        private System.Windows.Forms.Button btnNavReports;
        private System.Windows.Forms.Button btnNavBackup;
        private System.Windows.Forms.Button btnLogout;
        private System.Windows.Forms.Panel pnlMain;
        private System.Windows.Forms.Panel pnlTopBar;
        private System.Windows.Forms.Label lblPageTitle;
        private System.Windows.Forms.Label lblAdminBadge;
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
            this.btnNavDashboard = new System.Windows.Forms.Button();
            this.btnNavFlights = new System.Windows.Forms.Button();
            this.btnNavSchedules = new System.Windows.Forms.Button();
            this.btnNavSeats = new System.Windows.Forms.Button();
            this.btnNavPassengers = new System.Windows.Forms.Button();
            this.btnNavReservations = new System.Windows.Forms.Button();
            this.btnNavPayments = new System.Windows.Forms.Button();
            this.btnNavReports = new System.Windows.Forms.Button();
            this.btnNavBackup = new System.Windows.Forms.Button();
            this.btnLogout = new System.Windows.Forms.Button();
            this.pnlMain = new System.Windows.Forms.Panel();
            this.pnlTopBar = new System.Windows.Forms.Panel();
            this.lblPageTitle = new System.Windows.Forms.Label();
            this.lblAdminBadge = new System.Windows.Forms.Label();
            this.pnlContentHost = new System.Windows.Forms.Panel();

            this.pnlSidebar.SuspendLayout();
            this.pnlMain.SuspendLayout();
            this.pnlTopBar.SuspendLayout();
            this.SuspendLayout();

            this.pnlSidebar.BackColor = System.Drawing.Color.FromArgb(13, 32, 68);
            this.pnlSidebar.Controls.Add(this.btnLogout);
            this.pnlSidebar.Controls.Add(this.btnNavBackup);
            this.pnlSidebar.Controls.Add(this.btnNavReports);
            this.pnlSidebar.Controls.Add(this.btnNavPayments);
            this.pnlSidebar.Controls.Add(this.btnNavReservations);
            this.pnlSidebar.Controls.Add(this.btnNavPassengers);
            this.pnlSidebar.Controls.Add(this.btnNavSeats);
            this.pnlSidebar.Controls.Add(this.btnNavSchedules);
            this.pnlSidebar.Controls.Add(this.btnNavFlights);
            this.pnlSidebar.Controls.Add(this.btnNavDashboard);
            this.pnlSidebar.Controls.Add(this.lblSubBrand);
            this.pnlSidebar.Controls.Add(this.lblBrand);
            this.pnlSidebar.Controls.Add(this.pnlLogoBox);
            this.pnlSidebar.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlSidebar.Location = new System.Drawing.Point(0, 0);
            this.pnlSidebar.Name = "pnlSidebar";
            this.pnlSidebar.Size = new System.Drawing.Size(244, 760);
            this.pnlSidebar.TabIndex = 0;

            this.pnlLogoBox.BackColor = System.Drawing.Color.FromArgb(250, 204, 21);
            this.pnlLogoBox.Location = new System.Drawing.Point(22, 20);
            this.pnlLogoBox.Name = "pnlLogoBox";
            this.pnlLogoBox.Size = new System.Drawing.Size(40, 40);
            this.pnlLogoBox.TabIndex = 0;

            this.lblBrand.AutoSize = true;
            this.lblBrand.Font = new System.Drawing.Font("Segoe UI", 14.5F, System.Drawing.FontStyle.Bold);
            this.lblBrand.ForeColor = System.Drawing.Color.White;
            this.lblBrand.Location = new System.Drawing.Point(70, 18);
            this.lblBrand.Name = "lblBrand";
            this.lblBrand.Size = new System.Drawing.Size(102, 28);
            this.lblBrand.TabIndex = 1;
            this.lblBrand.Text = "AeroEase";

            this.lblSubBrand.AutoSize = true;
            this.lblSubBrand.Font = new System.Drawing.Font("Segoe UI", 8.2F);
            this.lblSubBrand.ForeColor = System.Drawing.Color.FromArgb(180, 198, 226);
            this.lblSubBrand.Location = new System.Drawing.Point(72, 45);
            this.lblSubBrand.Name = "lblSubBrand";
            this.lblSubBrand.Size = new System.Drawing.Size(112, 15);
            this.lblSubBrand.TabIndex = 2;
            this.lblSubBrand.Text = "Admin Operations";

            this.btnNavDashboard.Location = new System.Drawing.Point(16, 86);
            this.btnNavDashboard.Name = "btnNavDashboard";
            this.btnNavDashboard.Size = new System.Drawing.Size(228, 42);
            this.btnNavDashboard.TabIndex = 3;
            this.btnNavDashboard.Text = "DASHBOARD";

            this.btnNavFlights.Location = new System.Drawing.Point(16, 132);
            this.btnNavFlights.Name = "btnNavFlights";
            this.btnNavFlights.Size = new System.Drawing.Size(228, 42);
            this.btnNavFlights.TabIndex = 4;
            this.btnNavFlights.Text = "FLIGHTS";

            this.btnNavSchedules.Location = new System.Drawing.Point(16, 178);
            this.btnNavSchedules.Name = "btnNavSchedules";
            this.btnNavSchedules.Size = new System.Drawing.Size(228, 42);
            this.btnNavSchedules.TabIndex = 5;
            this.btnNavSchedules.Text = "SCHEDULES";

            this.btnNavSeats.Location = new System.Drawing.Point(16, 224);
            this.btnNavSeats.Name = "btnNavSeats";
            this.btnNavSeats.Size = new System.Drawing.Size(228, 42);
            this.btnNavSeats.TabIndex = 6;
            this.btnNavSeats.Text = "SEATS";

            this.btnNavPassengers.Location = new System.Drawing.Point(16, 270);
            this.btnNavPassengers.Name = "btnNavPassengers";
            this.btnNavPassengers.Size = new System.Drawing.Size(228, 42);
            this.btnNavPassengers.TabIndex = 7;
            this.btnNavPassengers.Text = "PASSENGERS";

            this.btnNavReservations.Location = new System.Drawing.Point(16, 316);
            this.btnNavReservations.Name = "btnNavReservations";
            this.btnNavReservations.Size = new System.Drawing.Size(228, 42);
            this.btnNavReservations.TabIndex = 8;
            this.btnNavReservations.Text = "RESERVATIONS";

            this.btnNavPayments.Location = new System.Drawing.Point(16, 362);
            this.btnNavPayments.Name = "btnNavPayments";
            this.btnNavPayments.Size = new System.Drawing.Size(228, 42);
            this.btnNavPayments.TabIndex = 9;
            this.btnNavPayments.Text = "PAYMENTS";

            this.btnNavReports.Location = new System.Drawing.Point(16, 408);
            this.btnNavReports.Name = "btnNavReports";
            this.btnNavReports.Size = new System.Drawing.Size(228, 42);
            this.btnNavReports.TabIndex = 10;
            this.btnNavReports.Text = "REPORTS";

            this.btnNavBackup.Location = new System.Drawing.Point(16, 454);
            this.btnNavBackup.Name = "btnNavBackup";
            this.btnNavBackup.Size = new System.Drawing.Size(228, 42);
            this.btnNavBackup.TabIndex = 11;
            this.btnNavBackup.Text = "BACKUP & RESTORE";

            this.btnLogout.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnLogout.BackColor = System.Drawing.Color.FromArgb(250, 204, 21);
            this.btnLogout.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnLogout.FlatAppearance.BorderSize = 0;
            this.btnLogout.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLogout.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnLogout.ForeColor = System.Drawing.Color.FromArgb(13, 32, 68);
            this.btnLogout.Location = new System.Drawing.Point(22, 694);
            this.btnLogout.Name = "btnLogout";
            this.btnLogout.Size = new System.Drawing.Size(200, 42);
            this.btnLogout.TabIndex = 12;
            this.btnLogout.Text = "LOGOUT";
            this.btnLogout.UseVisualStyleBackColor = false;
            this.btnLogout.Click += new System.EventHandler(this.btnLogout_Click);

            this.pnlMain.BackColor = System.Drawing.Color.FromArgb(244, 246, 250);
            this.pnlMain.Controls.Add(this.pnlContentHost);
            this.pnlMain.Controls.Add(this.pnlTopBar);
            this.pnlMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlMain.Location = new System.Drawing.Point(244, 0);
            this.pnlMain.Name = "pnlMain";
            this.pnlMain.Size = new System.Drawing.Size(1036, 760);
            this.pnlMain.TabIndex = 1;

            this.pnlTopBar.BackColor = System.Drawing.Color.White;
            this.pnlTopBar.Controls.Add(this.lblAdminBadge);
            this.pnlTopBar.Controls.Add(this.lblPageTitle);
            this.pnlTopBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTopBar.Location = new System.Drawing.Point(0, 0);
            this.pnlTopBar.Name = "pnlTopBar";
            this.pnlTopBar.Size = new System.Drawing.Size(1036, 64);
            this.pnlTopBar.TabIndex = 0;

            this.lblPageTitle.AutoSize = true;
            this.lblPageTitle.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Bold);
            this.lblPageTitle.ForeColor = System.Drawing.Color.FromArgb(13, 32, 68);
            this.lblPageTitle.Location = new System.Drawing.Point(24, 17);
            this.lblPageTitle.Name = "lblPageTitle";
            this.lblPageTitle.Size = new System.Drawing.Size(140, 28);
            this.lblPageTitle.TabIndex = 0;
            this.lblPageTitle.Text = "DASHBOARD";

            this.lblAdminBadge.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblAdminBadge.AutoSize = true;
            this.lblAdminBadge.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblAdminBadge.ForeColor = System.Drawing.Color.FromArgb(13, 32, 68);
            this.lblAdminBadge.Location = new System.Drawing.Point(820, 22);
            this.lblAdminBadge.Name = "lblAdminBadge";
            this.lblAdminBadge.Size = new System.Drawing.Size(190, 17);
            this.lblAdminBadge.TabIndex = 1;
            this.lblAdminBadge.Text = "admin  •  System Administrator";

            this.pnlContentHost.BackColor = System.Drawing.Color.FromArgb(244, 246, 250);
            this.pnlContentHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlContentHost.Location = new System.Drawing.Point(0, 64);
            this.pnlContentHost.Name = "pnlContentHost";
            this.pnlContentHost.Size = new System.Drawing.Size(1036, 696);
            this.pnlContentHost.TabIndex = 1;

            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1280, 760);
            this.Controls.Add(this.pnlMain);
            this.Controls.Add(this.pnlSidebar);
            this.MinimumSize = new System.Drawing.Size(1120, 700);
            this.Name = "Admin";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "AeroEase - Admin Portal";
            this.pnlSidebar.ResumeLayout(false);
            this.pnlSidebar.PerformLayout();
            this.pnlMain.ResumeLayout(false);
            this.pnlTopBar.ResumeLayout(false);
            this.pnlTopBar.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}