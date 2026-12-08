using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AeroEase
{
    public class AdminReservationsView : UserControl
    {
        public event Action DataChanged;

        private readonly string adminActor;
        private readonly DataGridView dgv = new DataGridView();
        private readonly Label lblDetail = new Label();
        private readonly Label lblPendingBadge = new Label();
        private readonly Label lblTotalBadge = new Label();

        public AdminReservationsView(string adminName = "Admin")
        {
            adminActor = string.IsNullOrWhiteSpace(adminName) ? "Admin" : adminName;
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            Panel pnlTop = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Color.White };
            pnlTop.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, pnlTop.Height - 1, pnlTop.Width, pnlTop.Height - 1);
            };
            pnlTop.Controls.Add(UiKit.MakeLabel("Reservations", 11.5F, FontStyle.Bold, UiKit.Navy, 24, 15));

            lblPendingBadge.Size = new Size(175, 28);
            lblPendingBadge.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblPendingBadge.TextAlign = ContentAlignment.MiddleCenter;
            lblPendingBadge.Location = new Point(24, 13);

            lblTotalBadge.Size = new Size(140, 28);
            lblTotalBadge.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblTotalBadge.BackColor = Color.FromArgb(241, 245, 249);
            lblTotalBadge.ForeColor = UiKit.Navy;
            lblTotalBadge.TextAlign = ContentAlignment.MiddleCenter;

            pnlTop.Resize += (s, e) =>
            {
                lblTotalBadge.Location = new Point(pnlTop.Width - lblTotalBadge.Width - 24, 13);
                lblPendingBadge.Location = new Point(lblTotalBadge.Left - lblPendingBadge.Width - 10, 13);
            };
            pnlTop.Controls.AddRange(new Control[] { lblPendingBadge, lblTotalBadge });

            UiKit.StyleGrid(dgv);
            dgv.Dock = DockStyle.Fill;
            dgv.Columns.Add("pnr", "PNR");
            dgv.Columns.Add("user", "Account");
            dgv.Columns.Add("flight", "Flight & Route");
            dgv.Columns.Add("pax", "Passengers");
            dgv.Columns.Add("seats", "Seats");
            dgv.Columns.Add("total", "Total Amount");
            dgv.Columns.Add("pay", "Payment");
            dgv.Columns.Add("status", "Reservation Status");
            dgv.SelectionChanged += (s, e) => ShowSelected();

            Panel gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 18, 24, 12), BackColor = UiKit.Bg };
            gridHost.Controls.Add(dgv);

            Panel pnlBottom = new Panel { Dock = DockStyle.Bottom, Height = 128, BackColor = Color.White };
            pnlBottom.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, 0, pnlBottom.Width, 0);
            };
            pnlBottom.Controls.Add(UiKit.MakeLabel("Admin Reservation Confirmation", 11F, FontStyle.Bold, UiKit.Navy, 24, 10));
            lblDetail.Font = new Font("Segoe UI", 9.5F);
            lblDetail.ForeColor = UiKit.TextMuted;
            lblDetail.Location = new Point(24, 38);
            lblDetail.Size = new Size(640, 76);
            lblDetail.Text = "Select a reservation row to confirm, cancel, edit or delete it.";

            Button btnConfirm = UiKit.MakeButton("Confirm Booking", 0, 10, 165, 36, true);
            Button btnCancel = UiKit.MakeButton("Cancel Booking", 0, 10, 155, 36, false);
            Button btnEdit = UiKit.MakeButton("Edit Reservation", 0, 54, 165, 36, false);
            Button btnDelete = UiKit.MakeButton("Delete Reservation", 0, 54, 155, 36, false);
            btnDelete.ForeColor = Color.Firebrick;
            btnDelete.FlatAppearance.BorderColor = Color.Firebrick;
            btnConfirm.Anchor = btnCancel.Anchor = btnEdit.Anchor = btnDelete.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnConfirm.Click += (s, e) => ChangeStatus("Approved");
            btnCancel.Click += (s, e) => ChangeStatus("Cancelled");
            btnEdit.Click += (s, e) => EditSelected();
            btnDelete.Click += (s, e) => DeleteSelected();

            pnlBottom.Resize += (s, e) =>
            {
                btnCancel.Left = btnDelete.Left = pnlBottom.Width - btnCancel.Width - 24;
                btnConfirm.Left = btnEdit.Left = btnCancel.Left - btnConfirm.Width - 12;
                lblDetail.Width = Math.Max(300, btnConfirm.Left - 24 - 24);
            };

            pnlBottom.Controls.AddRange(new Control[] { lblDetail, btnConfirm, btnCancel, btnEdit, btnDelete });

            Controls.Add(gridHost);
            Controls.Add(pnlBottom);
            Controls.Add(pnlTop);

            RefreshData();
        }

        public void RefreshData()
        {
            PassengerStore.RefreshFromDb();
            dgv.Rows.Clear();

            int pendingCount = PassengerStore.Bookings.Count(x =>
                string.Equals(x.ReservationStatus, "Pending Approval", StringComparison.OrdinalIgnoreCase));
            int totalCount = PassengerStore.Bookings.Count;

            lblPendingBadge.Text = pendingCount + " Pending Booking" + (pendingCount == 1 ? "" : "s");
            if (pendingCount > 0)
            {
                lblPendingBadge.BackColor = Color.FromArgb(254, 243, 199);
                lblPendingBadge.ForeColor = Color.FromArgb(146, 64, 14);
            }
            else
            {
                lblPendingBadge.BackColor = Color.FromArgb(241, 245, 249);
                lblPendingBadge.ForeColor = UiKit.TextMuted;
            }
            lblTotalBadge.Text = "Total: " + totalCount;

            foreach (BookingInfo b in PassengerStore.Bookings.OrderByDescending(x => x.BookingDate))
            {
                string flightInfo = b.Flight != null ? (b.Flight.FlightNumber + " (" + b.Flight.Route + ")") : "N/A";
                int idx = dgv.Rows.Add(
                    b.PnrCode,
                    b.Username,
                    flightInfo,
                    b.Passengers.Count + " Pax",
                    b.SeatSummary,
                    PassengerStore.Money(b.Fare.Total),
                    b.PaymentMethod + " • " + b.PaymentStatus,
                    b.ReservationStatus);
                dgv.Rows[idx].Tag = b;
            }
            ShowSelected();
        }

        private BookingInfo Selected()
        {
            if (dgv.SelectedRows.Count == 0) return null;
            return dgv.SelectedRows[0].Tag as BookingInfo;
        }

        private void ShowSelected()
        {
            BookingInfo b = Selected();
            if (b == null) return;
            string names = string.Join(", ", b.Passengers.Select(p =>
                p.FullName + (string.IsNullOrWhiteSpace(p.TicketNumber) ? " (Pending Ticket)" : " (" + p.TicketNumber + ")")).ToArray());
            lblDetail.Text =
                "PNR: " + b.PnrCode + "   •   Status: " + b.ReservationStatus + "   •   Payment: " + b.PaymentStatus + "\r\n" +
                "Passengers & Tickets: " + names;
        }

        private void EditSelected()
        {
            BookingInfo b = Selected();
            if (b == null)
            {
                MessageBox.Show("Please select a reservation from the list first.", "Edit Reservation", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (ReservationEditForm dlg = new ReservationEditForm(b, adminActor))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
            }

            RefreshData();
            if (DataChanged != null) DataChanged();
            MessageBox.Show("Reservation " + b.PnrCode + " updated.", "Reservation Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void DeleteSelected()
        {
            BookingInfo b = Selected();
            if (b == null)
            {
                MessageBox.Show("Please select a reservation from the list first.", "Delete Reservation", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Delete reservation " + b.PnrCode + " (" + b.Passengers.Count + " pax)?\r\n" +
                "This is permanent and reserved seats will return to Available.",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                PassengerStore.DeleteReservationFromDb(b.ReservationId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to delete reservation: " + ex.Message, "Delete Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            RefreshData();
            if (DataChanged != null) DataChanged();
            MessageBox.Show("Reservation " + b.PnrCode + " deleted.", "Reservation Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ChangeStatus(string status)
        {
            BookingInfo b = Selected();
            if (b == null) return;

            string reason = null;
            if (string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(b.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("This reservation is already cancelled.", "Already Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                using (CancelReasonDialog dlg = new CancelReasonDialog(b, "Cancel", null))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    reason = dlg.ReasonText;
                }
            }

            AdminStoreHelper.ApplyBookingStatus(b, status, adminActor);
            if (reason != null) b.RejectionReason = reason;
            else if (string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(b.RejectionReason))
                b.RejectionReason = "Cancelled by administrator.";

            PassengerStore.SaveBookingToDb(b);
            RefreshData();
            if (DataChanged != null) DataChanged();
            MessageBox.Show("Reservation " + b.PnrCode + " is now " + b.ReservationStatus + ".", "Reservation Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    public class ReservationEditForm : Form
    {
        private static readonly string[] ReservationStatuses = { "Pending Approval", "Approved", "Rejected", "Cancelled" };
        private static readonly string[] PaymentStatuses = { "Pending Verification", "Payment Verified", "Paid", "Refunded" };

        private readonly BookingInfo booking;
        private readonly string adminName;
        private readonly string originalPayment;
        private readonly ComboBox cboStatus = new ComboBox();
        private readonly ComboBox cboPayment = new ComboBox();
        private readonly TextBox txtReason = new TextBox();
        private readonly DataGridView dgv = new DataGridView();

        public ReservationEditForm(BookingInfo b, string admin)
        {
            booking = b;
            adminName = string.IsNullOrWhiteSpace(admin) ? "Admin" : admin;
            originalPayment = b.PaymentStatus;

            Text = "Edit Reservation " + b.PnrCode;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(900, 510);
            BackColor = UiKit.Bg;
            Font = new Font("Segoe UI", 9.5F);

            Controls.Add(UiKit.MakeLabel("Edit Reservation  •  PNR " + b.PnrCode, 12F, FontStyle.Bold, UiKit.Navy, 24, 16));

            Controls.Add(UiKit.MakeLabel("Reservation Status", 8.5F, FontStyle.Bold, UiKit.TextMuted, 24, 56));
            cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cboStatus.SetBounds(24, 78, 200, 30);
            FillCombo(cboStatus, ReservationStatuses, b.ReservationStatus);

            Controls.Add(UiKit.MakeLabel("Payment Status", 8.5F, FontStyle.Bold, UiKit.TextMuted, 244, 56));
            cboPayment.DropDownStyle = ComboBoxStyle.DropDownList;
            cboPayment.SetBounds(244, 78, 200, 30);
            FillCombo(cboPayment, PaymentStatuses, b.PaymentStatus);

            Controls.Add(UiKit.MakeLabel("Reason / Note (asked when Cancelled or Rejected)", 8.5F, FontStyle.Bold, UiKit.TextMuted, 464, 56));
            txtReason.SetBounds(464, 78, 412, 30);
            txtReason.Text = b.RejectionReason ?? "";

            Controls.Add(UiKit.MakeLabel("Passengers (double-click a cell to edit)", 8.5F, FontStyle.Bold, UiKit.TextMuted, 24, 124));

            UiKit.StyleGrid(dgv);
            dgv.ReadOnly = false;
            dgv.AllowUserToAddRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgv.SetBounds(24, 148, 852, 290);
            dgv.Columns.Add("first", "First Name");
            dgv.Columns.Add("middle", "Middle Name");
            dgv.Columns.Add("last", "Last Name");
            dgv.Columns.Add("gender", "Gender");
            dgv.Columns.Add("nat", "Nationality");
            dgv.Columns.Add("doctype", "ID Type");
            dgv.Columns.Add("docno", "ID Number");
            dgv.Columns.Add("seat", "Seat");
            dgv.Columns.Add("ticket", "Ticket No.");
            dgv.Columns["seat"].ReadOnly = true;
            dgv.Columns["ticket"].ReadOnly = true;

            foreach (PassengerInfo p in b.Passengers)
            {
                int idx = dgv.Rows.Add(
                    p.FirstName, p.MiddleName, p.LastName, p.Gender, p.Nationality,
                    p.DocumentType, p.DocumentNumber,
                    p.AssignedSeat != null ? p.AssignedSeat.SeatNumber : "-",
                    string.IsNullOrWhiteSpace(p.TicketNumber) ? "-" : p.TicketNumber);
                dgv.Rows[idx].Tag = p;
            }

            Button btnSave = UiKit.MakeButton("Save Changes", 596, 452, 135, 40, true);
            Button btnClose = UiKit.MakeButton("Cancel", 741, 452, 135, 40, false);
            btnSave.Click += (s, e) => SaveChanges();
            btnClose.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { cboStatus, cboPayment, txtReason, dgv, btnSave, btnClose });
        }

        private static void FillCombo(ComboBox c, string[] items, string current)
        {
            c.Items.AddRange(items);
            if (!string.IsNullOrWhiteSpace(current) && !c.Items.Contains(current)) c.Items.Add(current);
            c.SelectedItem = string.IsNullOrWhiteSpace(current) ? items[0] : current;
        }

        private static bool Is(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private static string Cell(DataGridViewRow row, string col)
        {
            object v = row.Cells[col].Value;
            return v == null ? "" : v.ToString().Trim();
        }

        private void SaveChanges()
        {
            dgv.EndEdit();

            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (Cell(row, "first").Length == 0 || Cell(row, "last").Length == 0)
                {
                    MessageBox.Show("First Name and Last Name are required for each passenger.",
                        "Missing Name", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            string newStatus = cboStatus.SelectedItem.ToString();
            string oldStatus = booking.ReservationStatus;
            bool wasReleased = Is(oldStatus, "Cancelled") || Is(oldStatus, "Rejected");
            bool toActive = Is(newStatus, "Pending Approval") || Is(newStatus, "Approved");

            if (wasReleased && toActive && booking.ReservedSeats != null &&
                booking.ReservedSeats.Any(s => !Is(s.SeatStatus, "Available")))
            {
                MessageBox.Show("Some seats for this reservation are no longer available, so it cannot be restored.",
                    "Seats Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                foreach (DataGridViewRow row in dgv.Rows)
                {
                    PassengerInfo p = (PassengerInfo)row.Tag;
                    p.FirstName = Cell(row, "first");
                    p.MiddleName = Cell(row, "middle");
                    p.LastName = Cell(row, "last");
                    if (Cell(row, "gender").Length > 0) p.Gender = Cell(row, "gender");
                    if (Cell(row, "nat").Length > 0) p.Nationality = Cell(row, "nat");
                    if (Cell(row, "doctype").Length > 0) p.DocumentType = Cell(row, "doctype");
                    p.DocumentNumber = Cell(row, "docno");
                }

                bool statusChanged = !Is(newStatus, oldStatus);
                string reason = txtReason.Text.Trim();

                if (statusChanged && (Is(newStatus, "Cancelled") || Is(newStatus, "Rejected")))
                {
                    using (CancelReasonDialog dlg = new CancelReasonDialog(booking, Is(newStatus, "Cancelled") ? "Cancel" : "Reject", reason))
                    {
                        if (dlg.ShowDialog(this) != DialogResult.OK) return;
                        reason = dlg.ReasonText;
                    }
                }

                if (statusChanged)
                {
                    if (Is(newStatus, "Approved"))
                    {
                        AdminStoreHelper.ApplyBookingStatus(booking, "Approved", adminName);
                    }
                    else if (Is(newStatus, "Cancelled"))
                    {
                        AdminStoreHelper.ApplyBookingStatus(booking, "Cancelled", adminName);
                        booking.RejectionReason = reason.Length > 0 ? reason : "Cancelled by administrator.";
                    }
                    else if (Is(newStatus, "Rejected"))
                    {
                        booking.ReservationStatus = "Rejected";
                        booking.TicketStatus = "Not Issued";
                        booking.RejectionReason = reason.Length > 0 ? reason : "Rejected by administrator.";
                        ReleaseSeats("Available");
                    }
                    else
                    {
                        booking.ReservationStatus = newStatus;
                        booking.TicketStatus = "Pending / Processing";
                        booking.ApprovedBy = null;
                        booking.ApprovedAt = null;
                        booking.RejectionReason = null;
                        ReleaseSeats("Booked");
                    }
                }
                else if (Is(newStatus, "Rejected") || Is(newStatus, "Cancelled"))
                {
                    booking.RejectionReason = reason.Length > 0 ? reason : booking.RejectionReason;
                }

                string newPayment = cboPayment.SelectedItem.ToString();
                if (!Is(newPayment, originalPayment)) booking.PaymentStatus = newPayment;

                if (!statusChanged && booking.IsTicketReleased)
                    Ticket.GenerateForBooking(booking);

                PassengerStore.SaveBookingToDb(booking);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to save changes: " + ex.Message,
                    "Save Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private void ReleaseSeats(string status)
        {
            if (booking.ReservedSeats == null) return;
            foreach (SeatInfo s in booking.ReservedSeats)
            {
                s.SeatStatus = status;
                s.LockedBy = null;
                s.LockedUntil = null;
            }
        }
    }

    public class CancelReasonDialog : Form
    {
        public static readonly string[] Reasons =
        {
            "Passport / ID problem",
            "Incomplete or incorrect passenger information",
            "Payment problem",
            "Flight cancelled or rescheduled by the airline",
            "Selected seats are no longer available",
            "Duplicate booking",
            "Not eligible for the selected fare / discount"
        };

        private static readonly string[] Advice =
        {
            "Please update your passport or valid ID (it must be valid and match your booking details), then try to reserve again.",
            "Please make sure all passenger names and details are complete and correct, then try to reserve again.",
            "We could not verify your payment. Please check your payment details and try to reserve again.",
            "Please choose another available flight or schedule and reserve again. We apologize for the inconvenience.",
            "Please choose different seats or another flight, then try to reserve again.",
            "You already have a reservation for this flight. Please check My Bookings before reserving again.",
            "Please provide a valid Senior Citizen / PWD ID or choose the regular fare, then try to reserve again."
        };

        public string ReasonText { get; private set; }

        private readonly ComboBox cboReason = new ComboBox();
        private readonly Label lblPreview = new Label();

        public CancelReasonDialog(BookingInfo b, string actionWord, string current)
        {
            Text = actionWord + " Reservation " + b.PnrCode;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(560, 334);
            BackColor = UiKit.Bg;
            Font = new Font("Segoe UI", 9.5F);

            Controls.Add(UiKit.MakeLabel(actionWord + " Reservation  •  PNR " + b.PnrCode, 12F, FontStyle.Bold, UiKit.Navy, 24, 16));
            Controls.Add(UiKit.MakeLabel("Select a reason (the passenger will see the message below)", 8.5F, FontStyle.Bold, UiKit.TextMuted, 24, 56));

            cboReason.DropDownStyle = ComboBoxStyle.DropDownList;
            cboReason.SetBounds(24, 78, 512, 30);
            cboReason.Items.AddRange(Reasons);
            cboReason.SelectedIndexChanged += (s, e) => UpdateUi();

            Controls.Add(UiKit.MakeLabel("Message preview", 8.5F, FontStyle.Bold, UiKit.TextMuted, 24, 124));
            lblPreview.SetBounds(24, 146, 512, 110);
            lblPreview.ForeColor = Color.Firebrick;
            lblPreview.BackColor = Color.FromArgb(254, 242, 242);
            lblPreview.Padding = new Padding(8);

            Button btnOk = UiKit.MakeButton(actionWord + " Booking", 276, 276, 150, 38, true);
            Button btnBack = UiKit.MakeButton("Back", 436, 276, 100, 38, false);
            btnOk.Click += (s, e) => Confirm();
            btnBack.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { cboReason, lblPreview, btnOk, btnBack });

            int idx = -1;
            for (int i = 0; i < Reasons.Length; i++)
                if (!string.IsNullOrEmpty(current) && current.StartsWith(Reasons[i], StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
            if (idx >= 0) cboReason.SelectedIndex = idx;
            else cboReason.SelectedIndex = 0;
            UpdateUi();
        }

        private string Build()
        {
            string reason = cboReason.SelectedItem as string ?? "";
            return reason + ". " + Advice[cboReason.SelectedIndex];
        }

        private void UpdateUi()
        {
            lblPreview.Text = "Your reservation was cancelled by the administrator.\r\nReason: " + Build();
        }

        private void Confirm()
        {
            ReasonText = Build();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}