using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AeroEase
{
    public class MyBookingsTab : UserControl
    {
        public event Action NewBookingRequested;

        private readonly string user;
        private readonly DataGridView dgv = new DataGridView();
        private readonly Label lblDetails = new Label();
        private readonly Button btnTicket;
        private readonly Button btnReceipt;
        private readonly Button btnCancel;
        private readonly Button btnInbox;
        private readonly Button btnNewBooking;

        public MyBookingsTab(string username)
        {
            user = username;
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            Panel pnlTop = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = UiKit.Bg };
            pnlTop.Controls.Add(UiKit.MakeLabel("My Bookings  •  Receipts & Tickets", 11F, FontStyle.Bold, UiKit.Navy, 24, 18));

            btnInbox = UiKit.MakeButton("Inbox", 0, 12, 125, 36, false);
            btnNewBooking = UiKit.MakeButton("+ Reserve New Flight", 0, 12, 195, 36, true);
            btnInbox.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnNewBooking.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            btnInbox.Click += (s, e) => OpenInbox();
            btnNewBooking.Click += (s, e) =>
            {
                if (NewBookingRequested != null) NewBookingRequested();
            };

            pnlTop.Resize += (s, e) =>
            {
                btnNewBooking.Left = pnlTop.Width - btnNewBooking.Width - 24;
                btnInbox.Left = btnNewBooking.Left - btnInbox.Width - 10;
            };
            pnlTop.Controls.Add(btnInbox);
            pnlTop.Controls.Add(btnNewBooking);

            UiKit.StyleGrid(dgv);
            dgv.Dock = DockStyle.Fill;
            dgv.Columns.Add("pnr", "Booking Ref (PNR)");
            dgv.Columns.Add("flight", "Flight");
            dgv.Columns.Add("route", "Route");
            dgv.Columns.Add("departure", "Departure");
            dgv.Columns.Add("pax", "Passengers");
            dgv.Columns.Add("total", "Total Paid");
            dgv.Columns.Add("payStatus", "Payment Status");
            dgv.Columns.Add("resStatus", "Reservation / Ticket");
            dgv.SelectionChanged += (s, e) => ShowDetails();

            Panel gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 0), BackColor = UiKit.Bg };
            gridHost.Controls.Add(dgv);

            Panel pnlDetails = new Panel { Dock = DockStyle.Bottom, Height = 168, BackColor = Color.White };
            pnlDetails.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, 0, pnlDetails.Width, 0);
            };
            pnlDetails.Controls.Add(UiKit.MakeLabel("Booking Details, Receipt PDF & Ticket Button", 11F, FontStyle.Bold, UiKit.Navy, 24, 12));
            lblDetails.Font = new Font("Segoe UI", 9.5F);
            lblDetails.ForeColor = UiKit.TextMuted;
            lblDetails.Location = new Point(24, 40);
            lblDetails.Size = new Size(690, 118);
            lblDetails.Text = "No bookings yet. Click \"+ Reserve New Flight\" to start a reservation.";

            btnReceipt = UiKit.MakeButton("Open Receipt PDF", 0, 22, 215, 38, false);
            btnTicket = UiKit.MakeButton("Ticket: Pending / Processing", 0, 66, 215, 38, true);
            btnCancel = UiKit.MakeButton("Cancel Booking", 0, 110, 215, 38, false);
            btnCancel.ForeColor = Color.Firebrick;
            btnCancel.FlatAppearance.BorderColor = Color.Firebrick;

            btnReceipt.Anchor = btnTicket.Anchor = btnCancel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnReceipt.Enabled = btnTicket.Enabled = btnCancel.Enabled = false;

            btnReceipt.Click += (s, e) => OpenReceiptPdf();
            btnTicket.Click += (s, e) => OpenTicketPdfs();
            btnCancel.Click += (s, e) => CancelSelectedBooking();

            pnlDetails.Resize += (s, e) =>
            {
                int rx = pnlDetails.Width - 215 - 24;
                btnReceipt.Left = btnTicket.Left = btnCancel.Left = rx;
                lblDetails.Width = Math.Max(300, rx - 40);
            };
            pnlDetails.Controls.AddRange(new Control[] { lblDetails, btnReceipt, btnTicket, btnCancel });

            Controls.Add(gridHost);
            Controls.Add(pnlDetails);
            Controls.Add(pnlTop);

            RefreshList(null);

            VisibleChanged += (s, e) =>
            {
                if (!Visible) return;
                BookingInfo keep = Selected();
                PassengerStore.RefreshFromDb();
                RefreshList(keep);
                UpdateInboxButton(BuildInboxItems());
            };
        }

        private sealed class InboxItem
        {
            public string Pnr;
            public string Status;
            public string Title;
            public string Body;
        }

        private static bool IsAdminCancelled(BookingInfo b)
        {
            if (b == null) return false;
            if (!string.Equals(b.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)) return false;
            return !string.IsNullOrWhiteSpace(b.RejectionReason)
                && !string.Equals(b.RejectionReason, PassengerStore.PassengerCancelReason, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsRejected(BookingInfo b)
        {
            return b != null && string.Equals(b.ReservationStatus, "Rejected", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsApproved(BookingInfo b)
        {
            return b != null && (b.IsTicketReleased
                || string.Equals(b.ReservationStatus, "Approved", StringComparison.OrdinalIgnoreCase));
        }

        private string SeenFilePath(string prefix)
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AeroEase");
            Directory.CreateDirectory(dir);
            string safe = new string(user.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
            return Path.Combine(dir, prefix + "_" + safe + ".txt");
        }

        private HashSet<string> LoadSeen(string prefix)
        {
            try
            {
                string f = SeenFilePath(prefix);
                return File.Exists(f) ? new HashSet<string>(File.ReadAllLines(f)) : new HashSet<string>();
            }
            catch { return new HashSet<string>(); }
        }

        private void SaveSeen(string prefix, IEnumerable<string> keys)
        {
            try { File.AppendAllLines(SeenFilePath(prefix), keys.ToArray()); }
            catch { }
        }

        private static string FlightSummary(BookingInfo b)
        {
            if (b.Flight == null) return "";
            return " (" + b.Flight.FlightNumber + ", " + b.Flight.Origin.City + " -> " + b.Flight.Destination.City + ")";
        }

        private List<InboxItem> BuildInboxItems()
        {
            List<InboxItem> items = new List<InboxItem>();
            foreach (BookingInfo b in PassengerStore.BookingsFor(user))
            {
                if (IsApproved(b))
                {
                    items.Add(new InboxItem
                    {
                        Pnr = b.PnrCode,
                        Status = "Approved",
                        Title = "Reservation Approved - " + b.PnrCode,
                        Body = "Your reservation " + b.PnrCode + FlightSummary(b) +
                               " has been approved.\r\n\r\n" +
                               "Payment Status: " + b.PaymentStatus + "\r\n" +
                               "Ticket Status: " + b.TicketStatus + "\r\n" +
                               "You can now view or download your ticket PDF in My Bookings."
                    });
                }
                else if (IsAdminCancelled(b) || IsRejected(b))
                {
                    string action = IsRejected(b) ? "rejected" : "cancelled";
                    items.Add(new InboxItem
                    {
                        Pnr = b.PnrCode,
                        Status = IsRejected(b) ? "Rejected" : "Cancelled",
                        Title = "Reservation " + (IsRejected(b) ? "Rejected" : "Cancelled") + " - " + b.PnrCode,
                        Body = "Booking " + b.PnrCode + FlightSummary(b) +
                               " was " + action + " by the administrator.\r\n\r\n" +
                               "Reason: " + b.RejectionReason + "\r\n\r\n" +
                               "Your reserved seats were released. You may book another flight."
                    });
                }
            }
            return items;
        }

        private void UpdateInboxButton(List<InboxItem> items)
        {
            HashSet<string> seenApproved = LoadSeen("seen_approvals");
            HashSet<string> seenCancelled = LoadSeen("seen_cancellations");

            int unread = items.Count(item =>
                item.Status == "Approved"
                    ? !seenApproved.Contains(item.Pnr)
                    : !seenCancelled.Contains(item.Pnr));

            btnInbox.Text = unread > 0 ? "Inbox (" + unread + ")" : "Inbox";
        }

        private void ShowUpdatePopup(string title, string message, bool isWarning)
        {
            Passenger host = FindForm() as Passenger;
            if (host != null && !host.IsDisposed)
            {
                host.ShowPopupCard(title, message, isWarning);
                return;
            }

            MessageBox.Show(message, title, MessageBoxButtons.OK,
                isWarning ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        public void NotifyAdminApprovals()
        {
            HashSet<string> seen = LoadSeen("seen_approvals");
            List<BookingInfo> fresh = PassengerStore.BookingsFor(user)
                .Where(b => IsApproved(b) && !seen.Contains(b.PnrCode)).ToList();
            if (fresh.Count == 0)
            {
                UpdateInboxButton(BuildInboxItems());
                return;
            }

            string msg = string.Join("\r\n\r\n", fresh.Select(b =>
                "Booking " + b.PnrCode + FlightSummary(b) +
                " has been approved. Your e-ticket is ready in My Bookings.").ToArray());

            SaveSeen("seen_approvals", fresh.Select(b => b.PnrCode));
            ShowUpdatePopup("Reservation Approved", msg, false);
            UpdateInboxButton(BuildInboxItems());
        }

        public void NotifyAdminCancellations()
        {
            HashSet<string> seen = LoadSeen("seen_cancellations");
            List<BookingInfo> fresh = PassengerStore.BookingsFor(user)
                .Where(b => (IsAdminCancelled(b) || IsRejected(b)) && !seen.Contains(b.PnrCode)).ToList();
            if (fresh.Count == 0)
            {
                UpdateInboxButton(BuildInboxItems());
                return;
            }

            string msg = string.Join("\r\n\r\n", fresh.Select(b =>
                "Booking " + b.PnrCode + FlightSummary(b) +
                " was " + (IsRejected(b) ? "rejected" : "cancelled") + " by the administrator.\r\nReason: " + b.RejectionReason).ToArray());

            SaveSeen("seen_cancellations", fresh.Select(b => b.PnrCode));
            ShowUpdatePopup("Reservation Update",
                msg + "\r\n\r\nYour reserved seats were released. You may book another flight.",
                true);
            UpdateInboxButton(BuildInboxItems());
        }

        private void OpenInbox()
        {
            PassengerStore.RefreshFromDb();
            List<InboxItem> items = BuildInboxItems();

            using (Form dlg = new Form())
            {
                dlg.Text = "Inbox - Reservation Messages";
                dlg.Size = new Size(760, 440);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = Color.White;
                dlg.Font = new Font("Segoe UI", 9.5F);

                ListBox lst = new ListBox
                {
                    Dock = DockStyle.Left,
                    Width = 270,
                    BorderStyle = BorderStyle.FixedSingle
                };

                TextBox txtBody = new TextBox
                {
                    Dock = DockStyle.Fill,
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.None
                };

                Panel bodyHost = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(16)
                };
                bodyHost.Controls.Add(txtBody);

                foreach (InboxItem item in items)
                    lst.Items.Add(item.Title);

                lst.SelectedIndexChanged += (s, e) =>
                {
                    if (lst.SelectedIndex < 0 || lst.SelectedIndex >= items.Count) return;
                    txtBody.Text = items[lst.SelectedIndex].Body;
                };

                if (items.Count > 0)
                    lst.SelectedIndex = 0;
                else
                    txtBody.Text = "No messages yet. Approval and cancellation updates will appear here.";

                dlg.Controls.Add(bodyHost);
                dlg.Controls.Add(lst);
                dlg.ShowDialog(FindForm());
            }

            UpdateInboxButton(items);
        }

        public void RefreshList(BookingInfo select)
        {
            dgv.Rows.Clear();
            foreach (BookingInfo b in PassengerStore.BookingsFor(user)
                .Where(x => !string.Equals(x.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)
                         && !string.Equals(x.ReservationStatus, "Rejected", StringComparison.OrdinalIgnoreCase)))
            {
                string paxLabel = b.Passengers.Count + " Pax";
                string statusText = b.ReservationStatus + " (" + b.TicketStatus + ")";
                string flightNum = b.Flight != null ? b.Flight.FlightNumber : "N/A";
                string routeText = b.Flight != null ? (b.Flight.Origin.City + " → " + b.Flight.Destination.City) : "N/A";
                string depText = b.Flight != null ? b.Flight.Departure.ToString("ddd, MMM d  h:mm tt") : "N/A";

                int idx = dgv.Rows.Add(
                    b.PnrCode,
                    flightNum,
                    routeText,
                    depText,
                    paxLabel,
                    PassengerStore.Money(b.Fare.Total),
                    b.PaymentStatus,
                    statusText);
                dgv.Rows[idx].Tag = b;
                if (select != null && b.PnrCode == select.PnrCode) dgv.Rows[idx].Selected = true;
            }

            if (select == null) dgv.ClearSelection();
            ShowDetails();
            UpdateInboxButton(BuildInboxItems());
        }

        private BookingInfo Selected()
        {
            if (dgv.SelectedRows.Count == 0) return null;
            return dgv.SelectedRows[0].Tag as BookingInfo;
        }

        private static bool CanCancel(BookingInfo b)
        {
            if (b == null || b.IsTicketReleased) return false;
            return !string.Equals(b.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(b.ReservationStatus, "Rejected", StringComparison.OrdinalIgnoreCase);
        }

        private void ShowDetails()
        {
            BookingInfo b = Selected();
            if (b == null)
            {
                btnReceipt.Enabled = btnTicket.Enabled = btnCancel.Enabled = false;
                btnTicket.Text = "Ticket: Pending / Processing";
                btnCancel.Text = "Cancel Booking";
                lblDetails.ForeColor = UiKit.TextMuted;
                lblDetails.Text = "No booking selected. Click \"+ Reserve New Flight\" to start a reservation.";
                return;
            }

            btnReceipt.Enabled = !string.IsNullOrWhiteSpace(b.ReceiptPdfPath);

            if (b.IsTicketReleased)
            {
                btnTicket.Enabled = true;
                btnTicket.Text = "View Ticket PDF";
                btnCancel.Enabled = false;
                btnCancel.Text = "Approved (Cannot Cancel)";
            }
            else if (string.Equals(b.ReservationStatus, "Rejected", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(b.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                btnTicket.Enabled = false;
                btnTicket.Text = "Ticket: Not Issued";
                btnCancel.Enabled = false;
                btnCancel.Text = string.Equals(b.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)
                    ? "Cancelled by Admin"
                    : "Rejected by Admin";
            }
            else
            {
                btnTicket.Enabled = false;
                btnTicket.Text = "Ticket: Pending / Processing";
                btnCancel.Enabled = CanCancel(b);
                btnCancel.Text = "Cancel Booking";
            }

            string paxSummary = string.Join(" | ", b.Passengers.Select(p =>
                p.FullName + " (" + p.PassengerType + ")" + (b.IsTicketReleased && !string.IsNullOrWhiteSpace(p.TicketNumber) ? " [" + p.TicketNumber + "]" : "")).ToArray());

            lblDetails.ForeColor = (IsAdminCancelled(b) || IsRejected(b)) ? Color.Firebrick : UiKit.TextMuted;
            lblDetails.Text =
                "PNR: " + b.PnrCode + "   |   Receipt: " + b.ReceiptNumber + "   |   24h Review Target By: " + b.ReviewDeadline.ToString("MMM dd hh:mm tt") + "\r\n" +
                "Reservation Status: " + b.ReservationStatus + "   |   Payment Status: " + b.PaymentStatus + "   |   Ticket Status: " + b.TicketStatus + "\r\n" +
                "Passengers: " + paxSummary + "\r\n" +
                (string.Equals(b.ReservationStatus, "Rejected", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(b.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)
                    ? "Your reservation was " + (IsRejected(b) ? "rejected" : "cancelled") + " by the administrator.  Reason: " + b.RejectionReason
                    : (!b.IsTicketReleased ? "Ticket is Pending / Processing until admin confirms the reservation." : "Ticket is ready."));
        }

        private void CancelSelectedBooking()
        {
            BookingInfo b = Selected();
            if (b == null) return;

            PassengerStore.RefreshFromDb();
            BookingInfo latest = PassengerStore.BookingsFor(user).FirstOrDefault(x => x.PnrCode == b.PnrCode) ?? b;

            if (!CanCancel(latest))
            {
                RefreshList(latest);
                MessageBox.Show("This booking can no longer be cancelled.",
                    "Cancel Not Allowed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Cancel booking " + latest.PnrCode + "? Reserved seats will return to Available.",
                "Confirm Cancellation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            PassengerStore.CancelReservation(latest);
            RefreshList(null);
            MessageBox.Show("Booking " + latest.PnrCode + " has been cancelled and removed from the list.",
                "Booking Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OpenReceiptPdf()
        {
            BookingInfo b = Selected();
            if (b == null) return;
            if (string.IsNullOrWhiteSpace(b.ReceiptPdfPath) || !File.Exists(b.ReceiptPdfPath))
                b.ReceiptPdfPath = Receipt.GeneratePdf(b);

            Passenger.OpenPdfFile(b.ReceiptPdfPath);
        }

        private void OpenTicketPdfs()
        {
            BookingInfo b = Selected();
            if (b == null) return;
            if (!b.IsTicketReleased)
            {
                MessageBox.Show("Ticket is still Pending / Processing until admin confirms the reservation.",
                    "Ticket Pending", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string path = b.Passengers.Count > 0 ? b.Passengers[0].TicketPdfPath : null;
            bool needsRebuild = string.IsNullOrWhiteSpace(path)
                || !File.Exists(path)
                || b.Passengers.Any(x => x.TicketPdfPath != path);

            if (needsRebuild)
            {
                path = Ticket.GenerateForBooking(b);
                PassengerStore.SaveBookingToDb(b);
            }

            Passenger.OpenPdfFile(path);
        }
    }
}