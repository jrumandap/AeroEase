using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Npgsql;

namespace AeroEase
{
    public class MyProfileTab : UserControl
    {
        public event Action StartBookingRequested;
        public event Action ProfileCompleted;

        private readonly string user;
        private readonly TextBox txtFirst = new TextBox();
        private readonly TextBox txtMiddle = new TextBox();
        private readonly TextBox txtLast = new TextBox();
        private readonly TextBox txtEmail = new TextBox();
        private readonly TextBox txtPhone = new TextBox();
        private readonly DateTimePicker dtpDob = new DateTimePicker();
        private readonly ComboBox cboDocType = new ComboBox();
        private readonly TextBox txtDocNo = new TextBox();
        private readonly TextBox txtUsername = new TextBox();

        private readonly Label lblProfileName = new Label();
        private readonly Label lblProfileHandle = new Label();
        private readonly Label lblStatBookings = new Label();
        private readonly Label lblStatTickets = new Label();
        private readonly Label lblStatSpent = new Label();

        public MyProfileTab(string username)
        {
            user = username;
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;
            AutoScroll = true;

            Panel pnlHero = new Panel
            {
                Location = new Point(24, 20),
                Size = new Size(900, 110),
                BackColor = UiKit.Navy
            };

            Panel avatar = new Panel
            {
                Location = new Point(24, 22),
                Size = new Size(66, 66),
                BackColor = UiKit.GoldBright
            };
            avatar.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                string initial = user.Substring(0, 1).ToUpper();
                using (Font f = new Font("Segoe UI", 22F, FontStyle.Bold))
                using (SolidBrush b = new SolidBrush(UiKit.Navy))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    e.Graphics.DrawString(initial, f, b, new RectangleF(0, 0, avatar.Width, avatar.Height), sf);
                }
            };

            lblProfileName.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblProfileName.ForeColor = Color.White;
            lblProfileName.AutoSize = true;
            lblProfileName.Location = new Point(108, 24);

            lblProfileHandle.Font = new Font("Segoe UI", 9.5F);
            lblProfileHandle.ForeColor = Color.FromArgb(195, 212, 238);
            lblProfileHandle.AutoSize = true;
            lblProfileHandle.Location = new Point(110, 56);

            Button btnBookNow = UiKit.MakeButton("Reserve a Flight  →", 685, 34, 185, 42, false);
            btnBookNow.BackColor = UiKit.GoldBright;
            btnBookNow.ForeColor = UiKit.Navy;
            btnBookNow.FlatAppearance.BorderSize = 0;
            btnBookNow.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBookNow.Click += (s, e) =>
            {
                if (!PassengerStore.IsProfileComplete(PassengerStore.GetProfile(user)))
                {
                    MessageBox.Show("Complete and save your profile first.", "Profile Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (StartBookingRequested != null) StartBookingRequested();
            };

            pnlHero.Controls.AddRange(new Control[] { avatar, lblProfileName, lblProfileHandle, btnBookNow });

            Panel pnlStats = new Panel
            {
                Location = new Point(24, 146),
                Size = new Size(900, 92),
                BackColor = Color.White
            };
            pnlStats.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(p, 0, 0, pnlStats.Width - 1, pnlStats.Height - 1);
            };

            AddStatBlock(pnlStats, "TOTAL BOOKINGS", lblStatBookings, 30);
            AddStatBlock(pnlStats, "ISSUED TICKETS", lblStatTickets, 330);
            AddStatBlock(pnlStats, "TOTAL SPENT", lblStatSpent, 630);

            Panel pnlForm = new Panel
            {
                Location = new Point(24, 254),
                Size = new Size(900, 355),
                BackColor = Color.White
            };
            pnlForm.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(p, 0, 0, pnlForm.Width - 1, pnlForm.Height - 1);
            };

            pnlForm.Controls.Add(UiKit.MakeLabel("Passenger Details & Travel Document", 12F, FontStyle.Bold, UiKit.Navy, 24, 18));
            pnlForm.Controls.Add(UiKit.MakeLabel("Saved details auto-fill Passenger 1 during reservation.", 8.5F, FontStyle.Regular, UiKit.TextMuted, 24, 42));

            pnlForm.Controls.Add(UiKit.MakeLabel("First Name", 9F, FontStyle.Bold, UiKit.TextMuted, 24, 74));
            txtFirst.Location = new Point(24, 96);
            txtFirst.Width = 260;

            pnlForm.Controls.Add(UiKit.MakeLabel("Middle Name", 9F, FontStyle.Bold, UiKit.TextMuted, 310, 74));
            txtMiddle.Location = new Point(310, 96);
            txtMiddle.Width = 260;

            pnlForm.Controls.Add(UiKit.MakeLabel("Last Name", 9F, FontStyle.Bold, UiKit.TextMuted, 596, 74));
            txtLast.Location = new Point(596, 96);
            txtLast.Width = 260;

            pnlForm.Controls.Add(UiKit.MakeLabel("Email Address", 9F, FontStyle.Bold, UiKit.TextMuted, 24, 140));
            txtEmail.Location = new Point(24, 162);
            txtEmail.Width = 260;

            pnlForm.Controls.Add(UiKit.MakeLabel("Mobile Number", 9F, FontStyle.Bold, UiKit.TextMuted, 310, 140));
            Label lblPhPrefix = new Label
            {
                Text = "+639",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = UiKit.Navy,
                BackColor = Color.FromArgb(241, 245, 249),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(310, 162),
                Size = new Size(48, 25)
            };
            txtPhone.Location = new Point(360, 162);
            txtPhone.Width = 210;
            txtPhone.MaxLength = 9;
            txtPhone.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                    e.Handled = true;
            };

            pnlForm.Controls.Add(UiKit.MakeLabel("Date of Birth", 9F, FontStyle.Bold, UiKit.TextMuted, 596, 140));
            dtpDob.Location = new Point(596, 162);
            dtpDob.Width = 260;
            dtpDob.Format = DateTimePickerFormat.Short;
            dtpDob.MaxDate = DateTime.Today;

            pnlForm.Controls.Add(UiKit.MakeLabel("Travel Document Type", 9F, FontStyle.Bold, UiKit.TextMuted, 24, 206));
            cboDocType.Location = new Point(24, 228);
            cboDocType.Width = 260;
            cboDocType.DropDownStyle = ComboBoxStyle.DropDownList;
            cboDocType.Items.AddRange(new object[] { "Passport", "National ID", "Driver's License", "School ID", "Birth Cert" });

            pnlForm.Controls.Add(UiKit.MakeLabel("Document / ID Number", 9F, FontStyle.Bold, UiKit.TextMuted, 310, 206));
            txtDocNo.Location = new Point(310, 228);
            txtDocNo.Width = 260;

            pnlForm.Controls.Add(UiKit.MakeLabel("Username (cannot be changed)", 9F, FontStyle.Bold, UiKit.TextMuted, 596, 206));
            txtUsername.Location = new Point(596, 228);
            txtUsername.Width = 260;
            txtUsername.ReadOnly = true;
            txtUsername.BackColor = Color.FromArgb(241, 245, 249);
            txtUsername.ForeColor = UiKit.TextMuted;

            bool docGuard = false;
            cboDocType.SelectedIndexChanged += (s, e) =>
            {
                if (docGuard) return;
                docGuard = true;
                string dt = cboDocType.SelectedItem != null ? cboDocType.SelectedItem.ToString() : "Passport";
                txtDocNo.Text = PassengerStore.FormatIdAutoDash(dt, txtDocNo.Text);
                docGuard = false;
            };
            txtDocNo.TextChanged += (s, e) =>
            {
                if (docGuard) return;
                docGuard = true;
                string dt = cboDocType.SelectedItem != null ? cboDocType.SelectedItem.ToString() : "Passport";
                string fmt = PassengerStore.FormatIdAutoDash(dt, txtDocNo.Text);
                if (txtDocNo.Text != fmt)
                {
                    txtDocNo.Text = fmt;
                    txtDocNo.SelectionStart = txtDocNo.Text.Length;
                }
                docGuard = false;
            };

            foreach (Control c in new Control[] { txtFirst, txtMiddle, txtLast, txtEmail, txtPhone, dtpDob, cboDocType, txtDocNo, txtUsername })
                UiKit.StyleInput(c);

            Button btnSave = UiKit.MakeButton("Save Profile", 24, 286, 165, 40, true);
            btnSave.Click += (s, e) => SaveProfile();

            pnlForm.Controls.AddRange(new Control[]
            {
                txtFirst, txtMiddle, txtLast, txtEmail, lblPhPrefix, txtPhone,
                dtpDob, cboDocType, txtDocNo, txtUsername, btnSave
            });

            Controls.AddRange(new Control[] { pnlHero, pnlStats, pnlForm });

            Resize += (s, e) =>
            {
                int w = Math.Max(680, ClientSize.Width - 48);
                pnlHero.Width = w;
                pnlStats.Width = w;
                pnlForm.Width = w;
            };

            RefreshProfile();
        }

        private void AddStatBlock(Panel host, string title, Label valLabel, int x)
        {
            host.Controls.Add(UiKit.MakeLabel(title, 8.5F, FontStyle.Bold, UiKit.TextMuted, x, 18));
            valLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            valLabel.ForeColor = UiKit.Navy;
            valLabel.AutoSize = true;
            valLabel.Location = new Point(x, 42);
            host.Controls.Add(valLabel);
        }

        public void RefreshProfile()
        {
            UserProfileInfo p = PassengerStore.GetProfile(user);
            txtFirst.Text = p.FirstName;
            txtMiddle.Text = p.MiddleName ?? "";
            txtLast.Text = p.LastName;
            txtEmail.Text = p.Email;
            txtPhone.Text = new string((p.Phone ?? "").Where(char.IsDigit).ToArray()).Take(9).Aggregate("", (acc, ch) => acc + ch);
            if (p.DateOfBirth <= dtpDob.MaxDate && p.DateOfBirth >= dtpDob.MinDate)
                dtpDob.Value = p.DateOfBirth;
            if (cboDocType.Items.Contains(p.DocumentType))
                cboDocType.SelectedItem = p.DocumentType;
            else
                cboDocType.SelectedIndex = 0;
            txtDocNo.Text = p.DocumentNumber;
            txtUsername.Text = user;

            string fullName = string.Join(" ", new[] { p.FirstName, p.MiddleName, p.LastName }
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim()));
            lblProfileName.Text = string.IsNullOrWhiteSpace(fullName) ? user : fullName;
            lblProfileHandle.Text = "@" + user + "   •   " + p.Email;

            List<BookingInfo> mine = PassengerStore.BookingsFor(user)
                .Where(x => !string.Equals(x.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .ToList();
            lblStatBookings.Text = mine.Count.ToString();
            lblStatTickets.Text = mine.Sum(b => b.IsTicketReleased ? b.Passengers.Count : 0).ToString();
            lblStatSpent.Text = PassengerStore.Money(mine.Sum(b => b.Fare.Total));
        }

        private void SaveProfile()
        {
            if (string.IsNullOrWhiteSpace(txtFirst.Text) ||
                string.IsNullOrWhiteSpace(txtLast.Text) ||
                string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                MessageBox.Show("Fill out First Name, Last Name, and Email Address.", "Incomplete Profile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!Regex.IsMatch(txtEmail.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                MessageBox.Show("Enter a valid email address.", "Email Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!Regex.IsMatch(txtPhone.Text.Trim(), @"^\d{9}$"))
            {
                MessageBox.Show("Enter 9 digits only after +639 for mobile number.", "Mobile Number Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (dtpDob.Value.Date > DateTime.Today)
            {
                MessageBox.Show("Select a valid date of birth.", "Date of Birth Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string dt = cboDocType.SelectedItem != null ? cboDocType.SelectedItem.ToString() : "";
            if (string.IsNullOrWhiteSpace(dt))
            {
                MessageBox.Show("Select a travel document type.", "Document Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string formattedDoc = PassengerStore.FormatIdAutoDash(dt, txtDocNo.Text).Trim().ToUpperInvariant();
            string hint;
            if (!PassengerStore.ValidateIdFormat(dt, formattedDoc, out hint))
            {
                MessageBox.Show("Invalid " + dt + " number. " + hint, "Document Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            UserProfileInfo p = PassengerStore.GetProfile(user);
            p.FirstName = txtFirst.Text.Trim();
            p.MiddleName = txtMiddle.Text.Trim();
            p.LastName = txtLast.Text.Trim();
            p.Email = txtEmail.Text.Trim();
            p.Phone = txtPhone.Text.Trim();
            p.DateOfBirth = dtpDob.Value.Date;
            p.DocumentType = dt;
            p.DocumentNumber = formattedDoc;

            PassengerStore.SaveProfileToDb(p);
            RefreshProfile();
            MessageBox.Show("Profile details saved.", "Profile Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);

            if (PassengerStore.IsProfileComplete(p) && ProfileCompleted != null)
                ProfileCompleted();
        }
    }
}