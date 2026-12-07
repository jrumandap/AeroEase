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
    public class MyBookingsTab : UserControl
    {
        public event Action NewBookingRequested;

        private readonly string user;
        private readonly DataGridView dgv = new DataGridView();
        private readonly Label lblDetails = new Label();
        private readonly Button btnTicket;
        private readonly Button btnReceipt;
        private readonly Button btnCancel;
        private readonly Button btnNewBooking;

        public MyBookingsTab(string username)
        {
            user = username;
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            Panel pnlTop = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = UiKit.Bg };
            pnlTop.Controls.Add(UiKit.MakeLabel("My Bookings  •  Receipts & Tickets", 11F, FontStyle.Bold, UiKit.Navy, 24, 18));
            btnNewBooking = UiKit.MakeButton("+ Reserve New Flight", 0, 12, 195, 36, true);
            btnNewBooking.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnNewBooking.Click += (s, e) =>
            {
                if (NewBookingRequested != null) NewBookingRequested();
            };
            pnlTop.Resize += (s, e) => btnNewBooking.Left = pnlTop.Width - btnNewBooking.Width - 24;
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
        }

        public void RefreshList(BookingInfo select)
        {
            dgv.Rows.Clear();
            foreach (BookingInfo b in PassengerStore.BookingsFor(user)
                .Where(x => !string.Equals(x.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)))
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
                    ? "Already Cancelled"
                    : "Cancel Booking";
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

            lblDetails.Text =
                "PNR: " + b.PnrCode + "   |   Receipt: " + b.ReceiptNumber + "   |   24h Review Target By: " + b.ReviewDeadline.ToString("MMM dd hh:mm tt") + "\r\n" +
                "Reservation Status: " + b.ReservationStatus + "   |   Payment Status: " + b.PaymentStatus + "   |   Ticket Status: " + b.TicketStatus + "\r\n" +
                "Passengers: " + paxSummary + "\r\n" +
                (string.Equals(b.ReservationStatus, "Rejected", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(b.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)
                    ? "Reason: " + b.RejectionReason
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