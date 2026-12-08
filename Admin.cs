using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace AeroEase
{
    public partial class Admin : Form
    {
        private readonly string activeAdmin;
        private Button activeNavButton;
        private int pendingReservationsCount;

        private AdminDashboardView dashboardView;
        private AdminFlightsView flightsView;
        private AdminSeatsView seatsView;
        private AdminReservationsView reservationsView;
        private AdminPaymentsView paymentsView;
        private AdminReportsView reportsView;
        private AdminBackupView backupView;

        public Admin() : this("admin")
        {
        }

        public Admin(string username)
        {
            InitializeComponent();
            this.WindowState = FormWindowState.Maximized;
            activeAdmin = string.IsNullOrWhiteSpace(username) ? "admin" : username;
            lblAdminBadge.Text = activeAdmin + "  •  Administrator";

            pnlLogoBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Font f = new Font("Segoe UI Symbol", 15F, FontStyle.Bold))
                using (SolidBrush b = new SolidBrush(UiKit.Navy))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    e.Graphics.DrawString("✈", f, b, new RectangleF(0, 0, pnlLogoBox.Width, pnlLogoBox.Height), sf);
                }
            };

            pnlTopBar.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, pnlTopBar.Height - 1, pnlTopBar.Width, pnlTopBar.Height - 1);
            };

            SetupSidebarNavigation();
            LoadViews();
            UpdateReservationBadge();
            SelectSection(btnNavDashboard, "DASHBOARD");
        }

        private void UpdateReservationBadge()
        {
            pendingReservationsCount = PassengerStore.Bookings != null
                ? PassengerStore.Bookings.Count(b => string.Equals(b.ReservationStatus, "Pending Approval", StringComparison.OrdinalIgnoreCase))
                : 0;
            btnNavReservations.Invalidate();
        }

        private void SetupSidebarNavigation()
        {
            Button[] navButtons =
            {
                btnNavDashboard, btnNavFlights, btnNavSeats,
                btnNavReservations, btnNavPayments, btnNavReports, btnNavBackup
            };

            foreach (Button btn in navButtons)
            {
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 0;
                btn.TextAlign = ContentAlignment.MiddleLeft;
                btn.Padding = new Padding(18, 0, 0, 0);
                btn.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                btn.Cursor = Cursors.Hand;
                btn.Paint += NavButton_Paint;
            }

            btnNavDashboard.Click += (s, e) =>
            {
                dashboardView.RefreshData();
                UpdateReservationBadge();
                SelectSection(btnNavDashboard, "DASHBOARD");
            };
            btnNavFlights.Click += (s, e) =>
            {
                flightsView.RefreshData();
                SelectSection(btnNavFlights, "FLIGHTS");
            };
            btnNavSeats.Click += (s, e) =>
            {
                seatsView.RefreshData();
                SelectSection(btnNavSeats, "SEATS");
            };
            btnNavReservations.Click += (s, e) =>
            {
                reservationsView.RefreshData();
                UpdateReservationBadge();
                SelectSection(btnNavReservations, "RESERVATIONS");
            };
            btnNavPayments.Click += (s, e) =>
            {
                paymentsView.RefreshData();
                UpdateReservationBadge();
                SelectSection(btnNavPayments, "PAYMENTS");
            };
            btnNavReports.Click += (s, e) =>
            {
                reportsView.RefreshData();
                SelectSection(btnNavReports, "REPORTS");
            };
            btnNavBackup.Click += (s, e) =>
            {
                backupView.RefreshData();
                UpdateReservationBadge();
                SelectSection(btnNavBackup, "BACKUP & RESTORE");
            };
        }

        private void NavButton_Paint(object sender, PaintEventArgs e)
        {
            Button btn = (Button)sender;
            bool selected = btn == activeNavButton;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.Clear(UiKit.Navy);

            if (selected)
            {
                Rectangle r = new Rectangle(0, 2, btn.Width + 16, btn.Height - 4);
                int radius = 20;
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddArc(r.X, r.Y, radius, radius, 180, 90);
                    path.AddLine(r.X + radius, r.Y, r.Right, r.Y);
                    path.AddLine(r.Right, r.Y, r.Right, r.Bottom);
                    path.AddLine(r.Right, r.Bottom, r.X + radius, r.Bottom);
                    path.AddArc(r.X, r.Bottom - radius, radius, radius, 90, 90);
                    path.CloseFigure();

                    using (SolidBrush pill = new SolidBrush(UiKit.Bg))
                        g.FillPath(pill, path);
                }

                using (SolidBrush goldBar = new SolidBrush(UiKit.GoldBright))
                    g.FillRectangle(goldBar, 0, 8, 5, btn.Height - 16);
            }

            int badgeW = 0;
            if (btn == btnNavReservations && pendingReservationsCount > 0)
            {
                string badgeText = pendingReservationsCount.ToString();
                badgeW = Math.Max(22, TextRenderer.MeasureText(badgeText, new Font("Segoe UI", 8F, FontStyle.Bold)).Width + 10);
                int badgeH = 20;
                int badgeX = btn.Width - badgeW - 12;
                int badgeY = (btn.Height - badgeH) / 2;
                Rectangle badgeRect = new Rectangle(badgeX, badgeY, badgeW, badgeH);

                using (SolidBrush badgeBg = new SolidBrush(UiKit.GoldBright))
                    g.FillRectangle(badgeBg, badgeRect);
                using (Font bf = new Font("Segoe UI", 8F, FontStyle.Bold))
                using (SolidBrush bfg = new SolidBrush(UiKit.Navy))
                using (StringFormat bsf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(badgeText, bf, bfg, badgeRect, bsf);
            }

            Color textColor = selected ? UiKit.Navy : Color.FromArgb(205, 218, 238);
            float textWidth = Math.Max(20, btn.Width - 24 - (badgeW > 0 ? badgeW + 6 : 0));
            using (SolidBrush tb = new SolidBrush(textColor))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(btn.Text, btn.Font, tb, new RectangleF(20, 0, textWidth, btn.Height), sf);
            }
        }

        private void SelectSection(Button navBtn, string title)
        {
            activeNavButton = navBtn;
            lblPageTitle.Text = title;

            dashboardView.Visible = navBtn == btnNavDashboard;
            flightsView.Visible = navBtn == btnNavFlights;
            seatsView.Visible = navBtn == btnNavSeats;
            reservationsView.Visible = navBtn == btnNavReservations;
            paymentsView.Visible = navBtn == btnNavPayments;
            reportsView.Visible = navBtn == btnNavReports;
            backupView.Visible = navBtn == btnNavBackup;

            btnNavDashboard.Invalidate();
            btnNavFlights.Invalidate();
            btnNavSeats.Invalidate();
            btnNavReservations.Invalidate();
            btnNavPayments.Invalidate();
            btnNavReports.Invalidate();
            btnNavBackup.Invalidate();
        }

        private void LoadViews()
        {
            dashboardView = new AdminDashboardView();
            flightsView = new AdminFlightsView();
            seatsView = new AdminSeatsView();
            reservationsView = new AdminReservationsView(activeAdmin);
            paymentsView = new AdminPaymentsView();
            reportsView = new AdminReportsView();
            backupView = new AdminBackupView();

            reservationsView.DataChanged += () =>
            {
                dashboardView.RefreshData();
                paymentsView.RefreshData();
                seatsView.RefreshData();
                reportsView.RefreshData();
                UpdateReservationBadge();
            };

            paymentsView.DataChanged += () =>
            {
                dashboardView.RefreshData();
                reservationsView.RefreshData();
                reportsView.RefreshData();
                UpdateReservationBadge();
            };

            flightsView.DataChanged += () =>
            {
                seatsView.RefreshData();
                dashboardView.RefreshData();
                reportsView.RefreshData();
                UpdateReservationBadge();
            };

            seatsView.DataChanged += () =>
            {
                flightsView.RefreshData();
                dashboardView.RefreshData();
            };

            backupView.Restored += () =>
            {
                dashboardView.RefreshData();
                flightsView.RefreshData();
                seatsView.RefreshData();
                reservationsView.RefreshData();
                paymentsView.RefreshData();
                reportsView.RefreshData();
                UpdateReservationBadge();
            };

            pnlContentHost.Controls.AddRange(new Control[]
            {
                dashboardView, flightsView, seatsView,
                reservationsView, paymentsView, reportsView, backupView
            });
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            Login loginForm = new Login();
            loginForm.FormClosed += (s, args) => this.Close();
            loginForm.Show();
            this.Hide();
        }
    }

    internal sealed class AircraftSelectionItem
    {
        public int AircraftId { get; set; }
        public string AircraftCode { get; set; }
        public string Model { get; set; }
        public int TotalSeats { get; set; }

        public override string ToString()
        {
            if (string.IsNullOrWhiteSpace(AircraftCode))
                return Model + " (" + TotalSeats + " seats)";
            return AircraftCode + " — " + Model + " (" + TotalSeats + " seats)";
        }
    }

    internal static class AdminStoreHelper
    {
        public static Panel MakeCard(int x, int y, int w, int h, string title)
        {
            Panel p = new Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = Color.White };
            p.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
            p.Controls.Add(UiKit.MakeLabel(title, 11F, FontStyle.Bold, UiKit.Navy, 16, 12));
            return p;
        }

        public static void ApplyBookingStatus(BookingInfo booking, string newStatus, string adminName = "Admin")
        {
            if (booking == null) return;

            if (string.Equals(newStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                booking.ReservationStatus = "Cancelled";
                booking.TicketStatus = "Not Issued";

                if (booking.ReservedSeats != null)
                {
                    foreach (SeatInfo s in booking.ReservedSeats)
                    {
                        s.SeatStatus = "Available";
                        s.LockedBy = null;
                        s.LockedUntil = null;
                    }
                }
                if (string.Equals(booking.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(booking.PaymentStatus, "Payment Verified", StringComparison.OrdinalIgnoreCase))
                {
                    booking.PaymentStatus = "Refunded";
                }
            }
            else if (string.Equals(newStatus, "Confirmed", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(newStatus, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                booking.ReservationStatus = "Approved";
                booking.TicketStatus = "Ticket Issued";
                booking.PaymentStatus = "Payment Verified";
                booking.ApprovedBy = string.IsNullOrWhiteSpace(adminName) ? "Admin" : adminName;
                booking.ApprovedAt = DateTime.Now;
                booking.PaidAt = DateTime.Now;
                booking.RejectionReason = null;

                if (booking.ReservedSeats != null)
                {
                    foreach (SeatInfo s in booking.ReservedSeats)
                    {
                        s.SeatStatus = "Booked";
                        s.LockedBy = null;
                        s.LockedUntil = null;
                    }
                }

                string dateTag = DateTime.Now.ToString("yyMMdd");
                int seq = 1;
                foreach (PassengerInfo p in booking.Passengers)
                {
                    if (string.IsNullOrWhiteSpace(p.TicketNumber))
                        p.TicketNumber = "TKT-" + dateTag + "-" + booking.ReservationId.ToString("D3") + "-" + (seq).ToString("D2");
                    seq++;
                }

                Ticket.GenerateForBooking(booking);
            }
        }
    }

    public class AdminDashboardView : UserControl
    {
        private readonly Label lblTotalFlights = new Label();
        private readonly Label lblConfirmedBookings = new Label();
        private readonly Label lblTotalPassengers = new Label();
        private readonly Label lblTotalRevenue = new Label();
        private readonly DataGridView dgvRecent = new DataGridView();
        private readonly DataGridView dgvTimeline = new DataGridView();

        public AdminDashboardView()
        {
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            Panel pnlKpis = new Panel { Location = new Point(24, 18), Size = new Size(1000, 104), BackColor = Color.Transparent };
            AddKpiCard(pnlKpis, "TOTAL FLIGHTS", lblTotalFlights, 0);
            AddKpiCard(pnlKpis, "RESERVATIONS", lblConfirmedBookings, 256);
            AddKpiCard(pnlKpis, "PASSENGERS BOOKED", lblTotalPassengers, 512);
            AddKpiCard(pnlKpis, "REVENUE COLLECTED", lblTotalRevenue, 768);

            Panel pnlLeft = AdminStoreHelper.MakeCard(24, 136, 485, 510, "Flight Timeline & Seat Load");
            UiKit.StyleGrid(dgvTimeline);
            dgvTimeline.Location = new Point(16, 44);
            dgvTimeline.Size = new Size(453, 448);
            dgvTimeline.Columns.Add("flight", "Flight");
            dgvTimeline.Columns.Add("route", "Route");
            dgvTimeline.Columns.Add("dep", "Departure");
            dgvTimeline.Columns.Add("avail", "Seats Left");
            dgvTimeline.Columns.Add("status", "Status");
            pnlLeft.Controls.Add(dgvTimeline);

            Panel pnlRight = AdminStoreHelper.MakeCard(523, 136, 501, 510, "Recent Reservations & Payments");
            UiKit.StyleGrid(dgvRecent);
            dgvRecent.Location = new Point(16, 44);
            dgvRecent.Size = new Size(469, 448);
            dgvRecent.Columns.Add("pnr", "PNR");
            dgvRecent.Columns.Add("route", "Route");
            dgvRecent.Columns.Add("pax", "Pax");
            dgvRecent.Columns.Add("total", "Amount");
            dgvRecent.Columns.Add("status", "Status");
            pnlRight.Controls.Add(dgvRecent);

            Controls.AddRange(new Control[] { pnlKpis, pnlLeft, pnlRight });

            Resize += (s, e) =>
            {
                int w = Math.Max(900, ClientSize.Width - 48);
                int h = Math.Max(420, ClientSize.Height - 156);
                pnlKpis.Width = w;
                int cardW = (w - 36) / 4;
                Control[] kpis = pnlKpis.Controls.Cast<Control>().ToArray();
                for (int i = 0; i < kpis.Length; i++)
                {
                    kpis[i].Width = cardW;
                    kpis[i].Left = i * (cardW + 12);
                }

                int halfW = (w - 14) / 2;
                pnlLeft.SetBounds(24, 136, halfW, h);
                dgvTimeline.Size = new Size(halfW - 32, h - 60);

                pnlRight.SetBounds(24 + halfW + 14, 136, halfW, h);
                dgvRecent.Size = new Size(halfW - 32, h - 60);
            };

            RefreshData();
        }

        private void AddKpiCard(Panel host, string title, Label valLabel, int x)
        {
            Panel p = new Panel { Location = new Point(x, 0), Size = new Size(232, 104), BackColor = Color.White };
            p.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                using (SolidBrush bar = new SolidBrush(UiKit.GoldBright))
                    e.Graphics.FillRectangle(bar, 0, 0, 5, p.Height);
            };
            p.Controls.Add(UiKit.MakeLabel(title, 8.5F, FontStyle.Bold, UiKit.TextMuted, 18, 16));
            valLabel.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
            valLabel.ForeColor = UiKit.Navy;
            valLabel.AutoSize = true;
            valLabel.Location = new Point(18, 46);
            valLabel.Text = "0";
            p.Controls.Add(valLabel);
            host.Controls.Add(p);
        }

        public void RefreshData()
        {
            PassengerStore.RefreshFromDb();
            List<FlightInfo> flights = PassengerStore.Flights;
            List<BookingInfo> bookings = PassengerStore.Bookings;
            List<BookingInfo> activeBookings = bookings.Where(b => b.ReservationStatus != "Cancelled" && b.ReservationStatus != "Rejected").ToList();

            lblTotalFlights.Text = flights.Count.ToString();
            lblConfirmedBookings.Text = activeBookings.Count.ToString();
            lblTotalPassengers.Text = activeBookings.Sum(b => b.Passengers.Count).ToString();
            decimal paidTotal = bookings
                .Where(b => string.Equals(b.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(b.PaymentStatus, "Payment Verified", StringComparison.OrdinalIgnoreCase))
                .Sum(b => b.Fare.Total);
            lblTotalRevenue.Text = PassengerStore.Money(paidTotal);

            dgvTimeline.Rows.Clear();
            foreach (FlightInfo f in flights.OrderBy(x => x.Departure))
            {
                int totalSeats = f.Seats != null && f.Seats.Count > 0 ? f.Seats.Count : PassengerStore.TotalSeats;
                dgvTimeline.Rows.Add(
                    f.FlightNumber,
                    f.Route,
                    f.Departure.ToString("MMM d  h:mm tt"),
                    f.AvailableSeats + "/" + totalSeats,
                    f.Status);
            }

            dgvRecent.Rows.Clear();
            foreach (BookingInfo b in bookings.OrderByDescending(x => x.BookingDate).Take(15))
            {
                dgvRecent.Rows.Add(
                    b.PnrCode,
                    b.Flight.Route,
                    b.Passengers.Count + " Pax",
                    PassengerStore.Money(b.Fare.Total),
                    b.ReservationStatus + " (" + b.PaymentStatus + ")");
            }
        }
    }

    public class AdminFlightsView : UserControl
    {
        public event Action DataChanged;

        private readonly DataGridView dgv = new DataGridView();
        private readonly ComboBox cboOrigin = new ComboBox();
        private readonly ComboBox cboDestination = new ComboBox();
        private readonly TextBox txtFlightNo = new TextBox();
        private readonly ComboBox cboAircraft = new ComboBox();
        private readonly NumericUpDown nudFare = new NumericUpDown();
        private readonly DateTimePicker dtpDep = new DateTimePicker();
        private readonly NumericUpDown nudDuration = new NumericUpDown();
        private readonly ComboBox cboStatus = new ComboBox();
        private readonly List<AircraftSelectionItem> aircraftOptions = new List<AircraftSelectionItem>();

        public AdminFlightsView()
        {
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            UiKit.StyleGrid(dgv);
            dgv.Dock = DockStyle.Fill;
            dgv.Columns.Add("flight", "Flight No");
            dgv.Columns.Add("route", "Route");
            dgv.Columns.Add("cities", "Origin → Destination");
            dgv.Columns.Add("dep", "Departure");
            dgv.Columns.Add("arr", "Arrival");
            dgv.Columns.Add("aircraft", "Aircraft");
            dgv.Columns.Add("fare", "Base Fare");
            dgv.Columns.Add("seats", "Available Seats");
            dgv.Columns.Add("status", "Status");
            dgv.SelectionChanged += (s, e) => PopulateFromSelected();

            Panel gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 18, 24, 12), BackColor = UiKit.Bg };
            gridHost.Controls.Add(dgv);

            Panel pnlEditor = new Panel { Dock = DockStyle.Bottom, Height = 175, BackColor = Color.White };
            pnlEditor.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, 0, pnlEditor.Width, 0);
            };
            pnlEditor.Controls.Add(UiKit.MakeLabel("Flight CRUD — Insert, Edit, Update & Delete", 11F, FontStyle.Bold, UiKit.Navy, 24, 10));

            pnlEditor.Controls.Add(UiKit.MakeLabel("Flight No", 8.5F, FontStyle.Bold, UiKit.TextMuted, 24, 38));
            txtFlightNo.Location = new Point(24, 56);
            txtFlightNo.Width = 100;
            UiKit.StyleInput(txtFlightNo);

            pnlEditor.Controls.Add(UiKit.MakeLabel("Origin", 8.5F, FontStyle.Bold, UiKit.TextMuted, 134, 38));
            cboOrigin.Location = new Point(134, 56);
            cboOrigin.Width = 155;
            cboOrigin.DropDownStyle = ComboBoxStyle.DropDownList;
            UiKit.StyleInput(cboOrigin);

            pnlEditor.Controls.Add(UiKit.MakeLabel("Destination", 8.5F, FontStyle.Bold, UiKit.TextMuted, 299, 38));
            cboDestination.Location = new Point(299, 56);
            cboDestination.Width = 155;
            cboDestination.DropDownStyle = ComboBoxStyle.DropDownList;
            UiKit.StyleInput(cboDestination);

            foreach (AirportInfo a in PassengerStore.Airports)
            {
                cboOrigin.Items.Add(a);
                cboDestination.Items.Add(a);
            }
            if (cboOrigin.Items.Count > 0) cboOrigin.SelectedIndex = 0;
            if (cboDestination.Items.Count > 1) cboDestination.SelectedIndex = 1;

            pnlEditor.Controls.Add(UiKit.MakeLabel("Departure", 8.5F, FontStyle.Bold, UiKit.TextMuted, 464, 38));
            dtpDep.Location = new Point(464, 56);
            dtpDep.Width = 185;
            dtpDep.Format = DateTimePickerFormat.Custom;
            dtpDep.CustomFormat = "MMM dd, yyyy hh:mm tt";
            dtpDep.Value = DateTime.Today.AddDays(1).AddHours(8);
            UiKit.StyleInput(dtpDep);

            pnlEditor.Controls.Add(UiKit.MakeLabel("Mins", 8.5F, FontStyle.Bold, UiKit.TextMuted, 659, 38));
            nudDuration.Location = new Point(659, 56);
            nudDuration.Width = 70;
            nudDuration.Minimum = 30;
            nudDuration.Maximum = 1200;
            nudDuration.Value = 65;
            UiKit.StyleInput(nudDuration);

            pnlEditor.Controls.Add(UiKit.MakeLabel("Aircraft", 8.5F, FontStyle.Bold, UiKit.TextMuted, 24, 96));
            cboAircraft.Location = new Point(24, 114);
            cboAircraft.Width = 220;
            cboAircraft.DropDownStyle = ComboBoxStyle.DropDownList;
            UiKit.StyleInput(cboAircraft);
            LoadAircraftChoices();

            pnlEditor.Controls.Add(UiKit.MakeLabel("Base Fare (₱)", 8.5F, FontStyle.Bold, UiKit.TextMuted, 254, 96));
            nudFare.Location = new Point(254, 114);
            nudFare.Width = 115;
            nudFare.Minimum = 500;
            nudFare.Maximum = 100000;
            nudFare.Increment = 100;
            nudFare.Value = 2500;
            UiKit.StyleInput(nudFare);

            pnlEditor.Controls.Add(UiKit.MakeLabel("Flight Status", 8.5F, FontStyle.Bold, UiKit.TextMuted, 379, 96));
            cboStatus.Location = new Point(379, 114);
            cboStatus.Width = 135;
            cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cboStatus.Items.AddRange(new object[] { "Scheduled", "Boarding", "Delayed", "Cancelled" });
            cboStatus.SelectedIndex = 0;
            UiKit.StyleInput(cboStatus);

            Button btnAdd = UiKit.MakeButton("+ Insert Flight", 524, 110, 120, 36, true);
            Button btnUpdate = UiKit.MakeButton("Update", 652, 110, 95, 36, false);
            Button btnDelete = UiKit.MakeButton("Delete", 755, 110, 95, 36, false);

            btnAdd.Click += (s, e) => AddFlight();
            btnUpdate.Click += (s, e) => UpdateSelectedFlight();
            btnDelete.Click += (s, e) => DeleteSelectedFlight();

            pnlEditor.Controls.AddRange(new Control[]
            {
                txtFlightNo, cboOrigin, cboDestination, dtpDep, nudDuration,
                cboAircraft, nudFare, cboStatus, btnAdd, btnUpdate, btnDelete
            });

            Controls.Add(gridHost);
            Controls.Add(pnlEditor);

            RefreshData();
        }

        private void LoadAircraftChoices()
        {
            aircraftOptions.Clear();
            cboAircraft.Items.Clear();

            aircraftOptions.AddRange(new[]
            {
                new AircraftSelectionItem { AircraftId = 1, AircraftCode = "RP-C3201", Model = "Airbus A320neo", TotalSeats = 180 },
                new AircraftSelectionItem { AircraftId = 2, AircraftCode = "RP-C3212", Model = "Airbus A321neo", TotalSeats = 220 },
                new AircraftSelectionItem { AircraftId = 3, AircraftCode = "RP-C7385", Model = "Boeing 737-800", TotalSeats = 189 },
                new AircraftSelectionItem { AircraftId = 4, AircraftCode = "RP-C3204", Model = "Airbus A320-200", TotalSeats = 150 },
                new AircraftSelectionItem { AircraftId = 5, AircraftCode = "RP-C7391", Model = "Boeing 737 MAX 8", TotalSeats = 200 },
                new AircraftSelectionItem { AircraftId = 6, AircraftCode = "RP-C2208", Model = "Airbus A220-300", TotalSeats = 145 }
            });

            foreach (AircraftSelectionItem item in aircraftOptions)
                cboAircraft.Items.Add(item);

            if (cboAircraft.Items.Count > 0)
                cboAircraft.SelectedIndex = 0;
        }

        private void SelectAircraftByNameOrCode(string aircraftName)
        {
            if (cboAircraft.Items.Count == 0) return;

            if (!string.IsNullOrWhiteSpace(aircraftName))
            {
                string trimmed = aircraftName.Trim();
                AircraftSelectionItem match = aircraftOptions.FirstOrDefault(a =>
                    string.Equals(a.Model, trimmed, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a.AircraftCode, trimmed, StringComparison.OrdinalIgnoreCase) ||
                    trimmed.IndexOf(a.Model, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    trimmed.IndexOf(a.AircraftCode, StringComparison.OrdinalIgnoreCase) >= 0);

                if (match != null)
                {
                    cboAircraft.SelectedItem = match;
                    return;
                }
            }

            cboAircraft.SelectedIndex = 0;
        }

        private AircraftSelectionItem CurrentAircraftSelection()
        {
            if (cboAircraft.SelectedItem is AircraftSelectionItem item)
                return item;
            return aircraftOptions.FirstOrDefault() ?? new AircraftSelectionItem
            {
                AircraftId = 1,
                AircraftCode = "RP-C3201",
                Model = "Airbus A320neo",
                TotalSeats = 180
            };
        }

        public void RefreshData()
        {
            PassengerStore.RefreshFromDb();
            dgv.Rows.Clear();
            foreach (FlightInfo f in PassengerStore.Flights.OrderBy(x => x.Departure))
            {
                int totalSeats = f.Seats != null && f.Seats.Count > 0 ? f.Seats.Count : PassengerStore.TotalSeats;
                int idx = dgv.Rows.Add(
                    f.FlightNumber,
                    f.Route,
                    f.Origin.City + " → " + f.Destination.City,
                    f.Departure.ToString("ddd, MMM d  h:mm tt"),
                    f.Arrival.ToString("h:mm tt"),
                    f.Aircraft,
                    PassengerStore.Money(f.BaseFare),
                    f.AvailableSeats + "/" + totalSeats,
                    f.Status);
                dgv.Rows[idx].Tag = f;
            }
            if (dgv.Rows.Count > 0 && dgv.SelectedRows.Count == 0)
            {
                dgv.Rows[0].Selected = true;
                PopulateFromSelected();
            }
            else if (dgv.Rows.Count == 0)
            {
                txtFlightNo.Text = "";
            }
        }

        private FlightInfo SelectedFlight()
        {
            if (dgv.SelectedRows.Count == 0) return null;
            return dgv.SelectedRows[0].Tag as FlightInfo;
        }

        private void PopulateFromSelected()
        {
            FlightInfo f = SelectedFlight();
            if (f == null) return;
            txtFlightNo.Text = f.FlightNumber;
            cboOrigin.SelectedItem = PassengerStore.Airports.FirstOrDefault(a => a.Code == f.Origin.Code);
            cboDestination.SelectedItem = PassengerStore.Airports.FirstOrDefault(a => a.Code == f.Destination.Code);
            dtpDep.Value = f.Departure;
            int mins = Math.Max(30, (int)(f.Arrival - f.Departure).TotalMinutes);
            nudDuration.Value = Math.Min(nudDuration.Maximum, mins);
            SelectAircraftByNameOrCode(f.Aircraft);
            nudFare.Value = Math.Min(nudFare.Maximum, Math.Max(nudFare.Minimum, f.BaseFare));
            cboStatus.SelectedItem = f.Status;
        }

        private void AddFlight()
        {
            AirportInfo orig = cboOrigin.SelectedItem as AirportInfo;
            AirportInfo dest = cboDestination.SelectedItem as AirportInfo;
            if (orig == null || dest == null || orig.Code == dest.Code)
            {
                MessageBox.Show("Select different Origin and Destination airports.", "Invalid Route", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string fNo = txtFlightNo.Text.Trim().ToUpper();
            if (string.IsNullOrEmpty(fNo))
                fNo = "AE" + (200 + PassengerStore.Flights.Count * 11);

            AircraftSelectionItem selectedAircraft = CurrentAircraftSelection();
            int nextId = PassengerStore.Flights.Count == 0 ? 1 : PassengerStore.Flights.Max(x => x.FlightId) + 1;
            FlightInfo flight = new FlightInfo
            {
                FlightId = nextId,
                FlightNumber = fNo,
                Airline = "AeroEase Airlines",
                Origin = orig,
                Destination = dest,
                Departure = dtpDep.Value,
                Arrival = dtpDep.Value.AddMinutes((double)nudDuration.Value),
                Aircraft = selectedAircraft.Model,
                BaseFare = nudFare.Value,
                Status = cboStatus.SelectedItem.ToString(),
                Seats = BuildFreshSeats(nextId, selectedAircraft.TotalSeats)
            };

            PassengerStore.SaveFlightToDb(flight);
            RefreshData();
            if (DataChanged != null) DataChanged();
            MessageBox.Show("Flight " + flight.FlightNumber + " (" + flight.Route + " • " + selectedAircraft.Model + ") added.", "Flight Created", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void UpdateSelectedFlight()
        {
            FlightInfo f = SelectedFlight();
            if (f == null)
            {
                MessageBox.Show("Select a flight to update.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            AirportInfo orig = cboOrigin.SelectedItem as AirportInfo;
            AirportInfo dest = cboDestination.SelectedItem as AirportInfo;
            if (orig != null && dest != null && orig.Code != dest.Code)
            {
                f.Origin = orig;
                f.Destination = dest;
            }

            AircraftSelectionItem selectedAircraft = CurrentAircraftSelection();
            if (!string.IsNullOrWhiteSpace(txtFlightNo.Text)) f.FlightNumber = txtFlightNo.Text.Trim().ToUpper();
            f.Departure = dtpDep.Value;
            f.Arrival = dtpDep.Value.AddMinutes((double)nudDuration.Value);

            if (!string.Equals(f.Aircraft, selectedAircraft.Model, StringComparison.OrdinalIgnoreCase))
            {
                f.Aircraft = selectedAircraft.Model;
                f.Seats = BuildFreshSeats(f.FlightId, selectedAircraft.TotalSeats);
            }

            f.BaseFare = nudFare.Value;
            f.Status = cboStatus.SelectedItem.ToString();

            PassengerStore.SaveFlightToDb(f);
            RefreshData();
            if (DataChanged != null) DataChanged();
            MessageBox.Show("Flight " + f.FlightNumber + " updated.", "Flight Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        private void DeleteSelectedFlight()
        {
            FlightInfo f = SelectedFlight();
            if (f == null)
            {
                MessageBox.Show("Select a flight to delete.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int reservations = PassengerStore.CountReservationsForFlight(f.FlightId);
            string warning = "Delete flight " + f.FlightNumber + " (" + f.Route + ")?";
            if (reservations > 0)
            {
                warning += "\r\n\r\nThere are " + reservations + " reservation(s) on this flight. " +
                           "Their reservations, passengers, and tickets will also be deleted, and this cannot be undone.\r\n\r\n" +
                           "Tip: If you only want to stop the flight, set Flight Status to \"Cancelled\" instead of deleting it.";
            }

            DialogResult confirm = MessageBox.Show(
                warning,
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            try
            {
                PassengerStore.DeleteFlightFromDb(f.FlightId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to delete flight: " + ex.Message, "Delete Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            RefreshData();
            if (DataChanged != null) DataChanged();
            MessageBox.Show("Flight " + f.FlightNumber + " deleted.", "Flight Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static List<SeatInfo> BuildFreshSeats(int flightId, int totalSeatsTarget)
        {
            List<SeatInfo> seats = new List<SeatInfo>();
            int seatId = flightId * 1000;
            string letters = "ABCDEF";
            int colsPerRow = 6;
            int rowsFromAircraft = totalSeatsTarget > 0
                ? (int)Math.Ceiling(totalSeatsTarget / (double)colsPerRow)
                : PassengerStore.SeatRows;
            int totalRows = Math.Max(2, rowsFromAircraft);

            for (int row = 1; row <= totalRows; row++)
            {
                string seatClass = row <= 2 ? "VIP" : (row <= 5 ? "Preferred" : "Standard");
                decimal fee = row <= 2 ? PassengerStore.VipSeatFee : (row <= 5 ? PassengerStore.PreferredSeatFee : PassengerStore.StandardSeatFee);

                for (int c = 0; c < colsPerRow; c++)
                {
                    seats.Add(new SeatInfo
                    {
                        SeatId = seatId++,
                        SeatNumber = row.ToString("D2") + letters[c],
                        SeatClass = seatClass,
                        ExtraFee = fee,
                        Row = row,
                        Col = c,
                        SeatStatus = "Available"
                    });
                }
            }
            return seats;
        }
    }
}