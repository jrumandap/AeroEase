using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace AeroEase
{
    public partial class Admin : Form
    {
        private readonly string activeAdmin;
        private Button activeNavButton;

        private AdminDashboardView dashboardView;
        private AdminFlightsView flightsView;
        private AdminSeatsView seatsView;
        private AdminPassengersView passengersView;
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
            SelectSection(btnNavDashboard, "DASHBOARD");
        }

        private void SetupSidebarNavigation()
        {
            Button[] navButtons =
            {
                btnNavDashboard, btnNavFlights, btnNavSeats,
                btnNavPassengers, btnNavReservations, btnNavPayments, btnNavReports, btnNavBackup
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
            btnNavPassengers.Click += (s, e) =>
            {
                passengersView.RefreshData();
                SelectSection(btnNavPassengers, "PASSENGERS");
            };
            btnNavReservations.Click += (s, e) =>
            {
                reservationsView.RefreshData();
                SelectSection(btnNavReservations, "RESERVATIONS");
            };
            btnNavPayments.Click += (s, e) =>
            {
                paymentsView.RefreshData();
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

            Color textColor = selected ? UiKit.Navy : Color.FromArgb(205, 218, 238);
            using (SolidBrush tb = new SolidBrush(textColor))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(btn.Text, btn.Font, tb, new RectangleF(20, 0, btn.Width - 24, btn.Height), sf);
            }
        }

        private void SelectSection(Button navBtn, string title)
        {
            activeNavButton = navBtn;
            lblPageTitle.Text = title;

            dashboardView.Visible = navBtn == btnNavDashboard;
            flightsView.Visible = navBtn == btnNavFlights;
            seatsView.Visible = navBtn == btnNavSeats;
            passengersView.Visible = navBtn == btnNavPassengers;
            reservationsView.Visible = navBtn == btnNavReservations;
            paymentsView.Visible = navBtn == btnNavPayments;
            reportsView.Visible = navBtn == btnNavReports;
            backupView.Visible = navBtn == btnNavBackup;

            btnNavDashboard.Invalidate();
            btnNavFlights.Invalidate();
            btnNavSeats.Invalidate();
            btnNavPassengers.Invalidate();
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
            passengersView = new AdminPassengersView();
            reservationsView = new AdminReservationsView(activeAdmin);
            paymentsView = new AdminPaymentsView();
            reportsView = new AdminReportsView();
            backupView = new AdminBackupView();

            reservationsView.DataChanged += () =>
            {
                dashboardView.RefreshData();
                paymentsView.RefreshData();
                passengersView.RefreshData();
                seatsView.RefreshData();
                reportsView.RefreshData();
            };

            paymentsView.DataChanged += () =>
            {
                dashboardView.RefreshData();
                reservationsView.RefreshData();
                reportsView.RefreshData();
            };

            flightsView.DataChanged += () =>
            {
                seatsView.RefreshData();
                dashboardView.RefreshData();
                reportsView.RefreshData();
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
                passengersView.RefreshData();
                reservationsView.RefreshData();
                paymentsView.RefreshData();
                reportsView.RefreshData();
            };

            pnlContentHost.Controls.AddRange(new Control[]
            {
                dashboardView, flightsView, seatsView,
                passengersView, reservationsView, paymentsView, reportsView, backupView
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
            else if (string.Equals(newStatus, "Confirmed", StringComparison.OrdinalIgnoreCase))
            {
                booking.ReservationStatus = "Confirmed";
                booking.TicketStatus = "Ticket Issued";
                booking.PaymentStatus = "Paid";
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
                        p.TicketNumber = "TKT-" + dateTag + "-" + booking.ReservationId.ToString("D3") + "-" + (seq++).ToString("D2");

                    p.TicketPdfPath = Ticket.GeneratePdf(booking, p);
                }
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
            List<FlightInfo> flights = PassengerStore.Flights;
            List<BookingInfo> bookings = PassengerStore.Bookings;
            List<BookingInfo> activeBookings = bookings.Where(b => b.ReservationStatus != "Cancelled").ToList();

            lblTotalFlights.Text = flights.Count.ToString();
            lblConfirmedBookings.Text = activeBookings.Count.ToString();
            lblTotalPassengers.Text = activeBookings.Sum(b => b.Passengers.Count).ToString();
            decimal paidTotal = bookings
                .Where(b => string.Equals(b.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase))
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
        private readonly TextBox txtAircraft = new TextBox();
        private readonly NumericUpDown nudFare = new NumericUpDown();
        private readonly DateTimePicker dtpDep = new DateTimePicker();
        private readonly NumericUpDown nudDuration = new NumericUpDown();
        private readonly ComboBox cboStatus = new ComboBox();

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
            cboOrigin.SelectedIndex = 0;
            cboDestination.SelectedIndex = 1;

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
            txtAircraft.Location = new Point(24, 114);
            txtAircraft.Width = 140;
            txtAircraft.Text = "Airbus A320";
            UiKit.StyleInput(txtAircraft);

            pnlEditor.Controls.Add(UiKit.MakeLabel("Base Fare (₱)", 8.5F, FontStyle.Bold, UiKit.TextMuted, 174, 96));
            nudFare.Location = new Point(174, 114);
            nudFare.Width = 125;
            nudFare.Minimum = 500;
            nudFare.Maximum = 100000;
            nudFare.Increment = 100;
            nudFare.Value = 2500;
            UiKit.StyleInput(nudFare);

            pnlEditor.Controls.Add(UiKit.MakeLabel("Flight Status", 8.5F, FontStyle.Bold, UiKit.TextMuted, 309, 96));
            cboStatus.Location = new Point(309, 114);
            cboStatus.Width = 145;
            cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cboStatus.Items.AddRange(new object[] { "Scheduled", "Boarding", "Delayed", "Cancelled" });
            cboStatus.SelectedIndex = 0;
            UiKit.StyleInput(cboStatus);

            Button btnAdd = UiKit.MakeButton("+ Insert Flight", 464, 110, 125, 36, true);
            Button btnUpdate = UiKit.MakeButton("Update", 597, 110, 105, 36, false);
            Button btnDelete = UiKit.MakeButton("Delete", 710, 110, 105, 36, false);

            btnAdd.Click += (s, e) => AddFlight();
            btnUpdate.Click += (s, e) => UpdateSelectedFlight();
            btnDelete.Click += (s, e) => DeleteSelectedFlight();

            pnlEditor.Controls.AddRange(new Control[]
            {
                txtFlightNo, cboOrigin, cboDestination, dtpDep, nudDuration,
                txtAircraft, nudFare, cboStatus, btnAdd, btnUpdate, btnDelete
            });

            Controls.Add(gridHost);
            Controls.Add(pnlEditor);

            RefreshData();
        }

        public void RefreshData()
        {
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
            txtAircraft.Text = f.Aircraft;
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

            int nextId = PassengerStore.Flights.Count == 0 ? 1 : PassengerStore.Flights.Max(x => x.FlightId) + 1;
            FlightInfo flight = new FlightInfo
            {
                FlightId = nextId,
                FlightNumber = fNo,
                Origin = orig,
                Destination = dest,
                Departure = dtpDep.Value,
                Arrival = dtpDep.Value.AddMinutes((double)nudDuration.Value),
                Aircraft = string.IsNullOrWhiteSpace(txtAircraft.Text) ? "Airbus A320" : txtAircraft.Text.Trim(),
                BaseFare = nudFare.Value,
                Status = cboStatus.SelectedItem.ToString(),
                Seats = BuildFreshSeats(nextId)
            };

            PassengerStore.Flights.Add(flight);
            RefreshData();
            if (DataChanged != null) DataChanged();
            MessageBox.Show("Flight " + flight.FlightNumber + " (" + flight.Route + ") added.", "Flight Created", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            if (!string.IsNullOrWhiteSpace(txtFlightNo.Text)) f.FlightNumber = txtFlightNo.Text.Trim().ToUpper();
            f.Departure = dtpDep.Value;
            f.Arrival = dtpDep.Value.AddMinutes((double)nudDuration.Value);
            if (!string.IsNullOrWhiteSpace(txtAircraft.Text)) f.Aircraft = txtAircraft.Text.Trim();
            f.BaseFare = nudFare.Value;
            f.Status = cboStatus.SelectedItem.ToString();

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

            DialogResult confirm = MessageBox.Show(
                "Delete flight " + f.FlightNumber + " (" + f.Route + ")?",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            PassengerStore.Flights.Remove(f);
            RefreshData();
            if (DataChanged != null) DataChanged();
            MessageBox.Show("Flight " + f.FlightNumber + " deleted.", "Flight Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static List<SeatInfo> BuildFreshSeats(int flightId)
        {
            List<SeatInfo> seats = new List<SeatInfo>();
            int seatId = flightId * 1000;
            string letters = "ABCDEF";
            int colsPerRow = 6;
            int totalRows = Math.Max(2, PassengerStore.SeatRows);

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

    public class AdminSeatsView : UserControl
    {
        public event Action DataChanged;

        private readonly Panel pnlTop = new Panel();
        private readonly Label lblFlight = new Label();
        private readonly ComboBox cboFlight = new ComboBox();
        private readonly Button btnReleaseLocks = UiKit.MakeButton("Release All Locks", 0, 16, 155, 36, false);
        private readonly Panel pnlSummaryBadges = new Panel();
        private readonly Label lblAvailBadge = new Label();
        private readonly Label lblBookedBadge = new Label();

        private readonly Panel pnlCabinWrap = new Panel();
        private readonly Panel pnlSeatGrid = new Panel();

        private readonly Panel pnlSide = new Panel();
        private readonly Label lblInspectTitle = new Label();
        private readonly Label lblInspectClass = new Label();
        private readonly Label lblInspectStatus = new Label();
        private readonly Label lblInspectNote = new Label();
        private readonly Button btnQuickToggle = UiKit.MakeButton("Book / Release", 18, 178, 264, 38, true);
        private readonly Panel pnlOccupancyTrack = new Panel();
        private readonly Label lblOccupancyText = new Label();
        private readonly Panel pnlLegendBox = new Panel();

        private SeatInfo inspectedSeat;
        private int lastToggledCount = 1;
        private double occupancyRatio = 0;

        public AdminSeatsView()
        {
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            pnlTop.Dock = DockStyle.Top;
            pnlTop.Height = 68;
            pnlTop.BackColor = UiKit.Bg;

            lblFlight = UiKit.MakeLabel("Flight", 9F, FontStyle.Bold, UiKit.TextMuted, 24, 23);

            cboFlight.Location = new Point(74, 18);
            cboFlight.Width = 460;
            cboFlight.DropDownWidth = 560;
            cboFlight.DropDownStyle = ComboBoxStyle.DropDownList;
            UiKit.StyleInput(cboFlight);
            cboFlight.SelectedIndexChanged += (s, e) =>
            {
                inspectedSeat = null;
                RenderFlightSeats();
            };

            btnReleaseLocks.Click += (s, e) => ReleaseAllLocks();

            pnlSummaryBadges.Size = new Size(244, 34);
            pnlSummaryBadges.BackColor = Color.Transparent;

            StylePill(lblAvailBadge, 0, Color.FromArgb(236, 253, 245), Color.FromArgb(6, 95, 70));
            StylePill(lblBookedBadge, 126, Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85));
            pnlSummaryBadges.Controls.AddRange(new Control[] { lblAvailBadge, lblBookedBadge });

            pnlTop.Controls.AddRange(new Control[] { lblFlight, cboFlight, btnReleaseLocks, pnlSummaryBadges });
            pnlTop.Resize += (s, e) => LayoutTopBar();

            pnlCabinWrap.BackColor = Color.White;
            pnlCabinWrap.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(p, 0, 0, pnlCabinWrap.Width - 1, pnlCabinWrap.Height - 1);
            };

            Panel pnlCabinHeader = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(248, 250, 252) };
            pnlCabinHeader.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, pnlCabinHeader.Height - 1, pnlCabinHeader.Width, pnlCabinHeader.Height - 1);
            };
            pnlCabinHeader.Controls.Add(UiKit.MakeLabel("CABIN SEAT MAP", 10.5F, FontStyle.Bold, UiKit.Navy, 20, 12));

            pnlSeatGrid.Dock = DockStyle.Fill;
            pnlSeatGrid.AutoScroll = true;
            pnlSeatGrid.BackColor = Color.White;
            pnlSeatGrid.MouseEnter += (s, e) => pnlSeatGrid.Focus();
            pnlSeatGrid.Resize += (s, e) => RenderFlightSeats();

            pnlCabinWrap.Controls.Add(pnlSeatGrid);
            pnlCabinWrap.Controls.Add(pnlCabinHeader);

            BuildSidePanel();

            Controls.AddRange(new Control[] { pnlTop, pnlCabinWrap, pnlSide });

            Resize += (s, e) => LayoutBody();
            LayoutTopBar();
            LayoutBody();
            RefreshData();
        }

        private void LayoutTopBar()
        {
            int leftX = 24;
            lblFlight.Location = new Point(leftX, 23);

            int comboX = leftX + 50;
            int rightControlsW = 14 + btnReleaseLocks.Width + 14 + pnlSummaryBadges.Width;
            int availableForCombo = Math.Max(280, pnlTop.ClientSize.Width - comboX - rightControlsW - 24);
            cboFlight.Location = new Point(comboX, 18);
            cboFlight.Width = availableForCombo;
            cboFlight.DropDownWidth = Math.Max(availableForCombo + 80, 540);

            int btnX = cboFlight.Right + 14;
            btnReleaseLocks.Location = new Point(btnX, 16);

            pnlSummaryBadges.Location = new Point(btnReleaseLocks.Right + 14, 17);
        }

        private void StylePill(Label lbl, int x, Color fill, Color fore)
        {
            lbl.Location = new Point(x, 2);
            lbl.Size = new Size(118, 30);
            lbl.BackColor = fill;
            lbl.ForeColor = fore;
            lbl.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lbl.TextAlign = ContentAlignment.MiddleCenter;
        }

        private void BuildSidePanel()
        {
            pnlSide.BackColor = Color.White;
            pnlSide.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(p, 0, 0, pnlSide.Width - 1, pnlSide.Height - 1);
                using (SolidBrush bar = new SolidBrush(UiKit.GoldBright))
                    e.Graphics.FillRectangle(bar, 0, 0, pnlSide.Width, 4);
            };

            pnlSide.Controls.Add(UiKit.MakeLabel("SEAT INSPECTOR", 9.5F, FontStyle.Bold, UiKit.Navy, 18, 18));

            lblInspectTitle.Location = new Point(18, 46);
            lblInspectTitle.Size = new Size(264, 28);
            lblInspectTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblInspectTitle.ForeColor = UiKit.Navy;
            lblInspectTitle.Text = "No seat selected";

            lblInspectClass.Location = new Point(18, 80);
            lblInspectClass.Size = new Size(264, 22);
            lblInspectClass.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblInspectClass.ForeColor = UiKit.TextMuted;

            lblInspectStatus.Location = new Point(18, 104);
            lblInspectStatus.Size = new Size(264, 22);
            lblInspectStatus.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblInspectStatus.ForeColor = UiKit.Navy;

            lblInspectNote.Location = new Point(18, 130);
            lblInspectNote.Size = new Size(264, 40);
            lblInspectNote.Font = new Font("Segoe UI", 8.5F);
            lblInspectNote.ForeColor = UiKit.TextMuted;
            lblInspectNote.Text = "Click any seat on the map. VIP Seat #1 or #2 updates all seats in that block.";

            btnQuickToggle.Enabled = false;
            btnQuickToggle.Click += (s, e) =>
            {
                FlightInfo f = cboFlight.SelectedItem as FlightInfo;
                if (f != null && inspectedSeat != null)
                    ToggleSeatStatus(f, inspectedSeat);
            };

            pnlSide.Controls.Add(UiKit.MakeLabel("CABIN OCCUPANCY", 8.5F, FontStyle.Bold, UiKit.TextMuted, 18, 236));

            pnlOccupancyTrack.Location = new Point(18, 258);
            pnlOccupancyTrack.Size = new Size(264, 12);
            pnlOccupancyTrack.BackColor = Color.FromArgb(226, 232, 240);
            pnlOccupancyTrack.Paint += (s, e) =>
            {
                int fillW = (int)Math.Round(pnlOccupancyTrack.Width * occupancyRatio);
                if (fillW > 0)
                {
                    using (SolidBrush b = new SolidBrush(UiKit.Navy))
                        e.Graphics.FillRectangle(b, 0, 0, fillW, pnlOccupancyTrack.Height);
                }
            };

            lblOccupancyText.Location = new Point(18, 276);
            lblOccupancyText.Size = new Size(264, 22);
            lblOccupancyText.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblOccupancyText.ForeColor = UiKit.Navy;

            pnlLegendBox.Location = new Point(18, 314);
            pnlLegendBox.Size = new Size(264, 168);
            pnlLegendBox.BackColor = Color.FromArgb(248, 250, 252);
            pnlLegendBox.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(p, 0, 0, pnlLegendBox.Width - 1, pnlLegendBox.Height - 1);
            };

            pnlLegendBox.Controls.Add(UiKit.MakeLabel("SEAT LEGEND", 8.5F, FontStyle.Bold, UiKit.Navy, 14, 12));
            AddLegendItem(pnlLegendBox, 38, Color.FromArgb(255, 251, 235), Color.FromArgb(217, 119, 6), "VIP Seat (1 click)");
            AddLegendItem(pnlLegendBox, 68, Color.FromArgb(239, 246, 255), Color.FromArgb(59, 130, 246), "Preferred (Rows 3–5)");
            AddLegendItem(pnlLegendBox, 98, Color.White, Color.FromArgb(148, 163, 184), "Standard (Rows 6+)");
            AddLegendItem(pnlLegendBox, 128, Color.FromArgb(226, 232, 240), Color.FromArgb(148, 163, 184), "Booked / Occupied");

            pnlSide.Controls.AddRange(new Control[]
            {
                lblInspectTitle, lblInspectClass, lblInspectStatus, lblInspectNote,
                btnQuickToggle, pnlOccupancyTrack, lblOccupancyText, pnlLegendBox
            });
        }

        private void AddLegendItem(Panel host, int y, Color fill, Color border, string text)
        {
            Panel swatch = new Panel { Location = new Point(14, y + 2), Size = new Size(18, 18), BackColor = fill };
            swatch.Paint += (s, e) =>
            {
                using (Pen p = new Pen(border, 1.5F))
                    e.Graphics.DrawRectangle(p, 0, 0, swatch.Width - 1, swatch.Height - 1);
            };
            host.Controls.Add(swatch);
            host.Controls.Add(UiKit.MakeLabel(text, 8.5F, FontStyle.Regular, UiKit.TextDark, 40, y + 2));
        }

        private void LayoutBody()
        {
            int sideW = 300;
            int gap = 16;
            int topY = 72;
            int h = Math.Max(480, ClientSize.Height - 92);
            int mapW = Math.Max(560, ClientSize.Width - 48 - sideW - gap);

            pnlCabinWrap.SetBounds(24, topY, mapW, h);
            pnlSide.SetBounds(24 + mapW + gap, topY, sideW, h);
        }

        public void RefreshData()
        {
            FlightInfo currentSelected = cboFlight.SelectedItem as FlightInfo;
            cboFlight.Items.Clear();
            foreach (FlightInfo f in PassengerStore.Flights) cboFlight.Items.Add(f);
            if (cboFlight.Items.Count > 0)
            {
                int idx = 0;
                if (currentSelected != null)
                {
                    int found = PassengerStore.Flights.FindIndex(x => x.FlightId == currentSelected.FlightId);
                    if (found >= 0) idx = found;
                }
                cboFlight.SelectedIndex = idx;
            }
            RenderFlightSeats();
        }

        private void EnsureSixColsLayout(FlightInfo f)
        {
            if (f == null || f.Seats == null || f.Seats.Count == 0) return;

            string letters = "ABCDEF";
            int maxRow = Math.Max(2, f.Seats.Max(s => s.Row));
            bool needsSixCols = f.Seats.Any(s => s.Col >= 3) || f.Seats.Count == maxRow * 6;

            if (!needsSixCols)
            {
                List<SeatInfo> expanded = new List<SeatInfo>();
                int nextSeatId = f.Seats.Max(s => s.SeatId) + 1;

                for (int row = 1; row <= maxRow; row++)
                {
                    string seatClass = row <= 2 ? "VIP" : (row <= 5 ? "Preferred" : "Standard");
                    decimal fee = row <= 2 ? PassengerStore.VipSeatFee : (row <= 5 ? PassengerStore.PreferredSeatFee : PassengerStore.StandardSeatFee);

                    List<SeatInfo> existingRow = f.Seats.Where(s => s.Row == row).OrderBy(s => s.Col).ToList();
                    for (int c = 0; c < 6; c++)
                    {
                        SeatInfo existing = existingRow.FirstOrDefault(x => x.Col == c);
                        if (existing != null)
                        {
                            existing.SeatNumber = row.ToString("D2") + letters[c];
                            existing.SeatClass = seatClass;
                            existing.ExtraFee = fee;
                            if (existing.SeatStatus == "Locked") existing.SeatStatus = "Available";
                            existing.LockedBy = null;
                            existing.LockedUntil = null;
                            expanded.Add(existing);
                        }
                        else
                        {
                            SeatInfo donor = existingRow.Count > 0 ? existingRow[c % existingRow.Count] : null;
                            string donorStatus = donor != null && donor.SeatStatus != "Locked" ? donor.SeatStatus : "Available";
                            expanded.Add(new SeatInfo
                            {
                                SeatId = nextSeatId++,
                                SeatNumber = row.ToString("D2") + letters[c],
                                SeatClass = seatClass,
                                ExtraFee = fee,
                                Row = row,
                                Col = c,
                                SeatStatus = donorStatus,
                                LockedBy = null,
                                LockedUntil = null
                            });
                        }
                    }
                }

                f.Seats.Clear();
                f.Seats.AddRange(expanded);
            }
            else
            {
                foreach (SeatInfo seat in f.Seats)
                {
                    if (seat.Row <= 2)
                    {
                        seat.SeatClass = "VIP";
                        seat.ExtraFee = PassengerStore.VipSeatFee;
                    }
                    else if (seat.Row <= 5)
                    {
                        seat.SeatClass = "Preferred";
                        seat.ExtraFee = PassengerStore.PreferredSeatFee;
                    }
                    else
                    {
                        seat.SeatClass = "Standard";
                        seat.ExtraFee = PassengerStore.StandardSeatFee;
                    }
                    if (seat.SeatStatus == "Locked") seat.SeatStatus = "Available";
                    seat.LockedBy = null;
                    seat.LockedUntil = null;
                }
            }

            SyncVipBlock(f, true);
            SyncVipBlock(f, false);
        }

        private void SyncVipBlock(FlightInfo f, bool leftSide)
        {
            List<SeatInfo> block = f.Seats
                .Where(s => s.Row >= 1 && s.Row <= 2 && (leftSide ? s.Col <= 2 : s.Col >= 3))
                .ToList();
            if (block.Count == 0) return;

            string status = block.Any(s => s.SeatStatus == "Booked") ? "Booked" : "Available";

            foreach (SeatInfo s in block)
            {
                s.SeatStatus = status;
                s.LockedBy = null;
                s.LockedUntil = null;
            }
        }

        private int SeatX(int baseSeatX, int col)
        {
            int aisleGap = col >= 3 ? 44 : 0;
            return baseSeatX + col * 62 + aisleGap;
        }

        private void RenderFlightSeats()
        {
            FlightInfo f = cboFlight.SelectedItem as FlightInfo;
            pnlSeatGrid.SuspendLayout();
            pnlSeatGrid.Controls.Clear();
            if (f == null)
            {
                pnlSeatGrid.ResumeLayout(true);
                return;
            }

            EnsureSixColsLayout(f);

            int avail = f.Seats.Count(s => s.SeatStatus == "Available");
            int booked = f.Seats.Count(s => s.SeatStatus == "Booked");
            int total = Math.Max(1, f.Seats.Count);

            lblAvailBadge.Text = "Available: " + avail;
            lblBookedBadge.Text = "Booked: " + booked;

            occupancyRatio = (double)booked / total;
            lblOccupancyText.Text = booked + " / " + total + " booked (" + (int)Math.Round(occupancyRatio * 100) + "%)";
            pnlOccupancyTrack.Invalidate();

            int fuselageW = 442;
            int fuselageX = Math.Max(20, (pnlSeatGrid.ClientSize.Width - fuselageW) / 2);
            int baseSeatX = fuselageX + 16;
            int sectionW = fuselageW - 32;
            int y = 20;

            string[] colLetters = { "A", "B", "C", "D", "E", "F" };
            for (int c = 0; c < 6; c++)
            {
                pnlSeatGrid.Controls.Add(new Label
                {
                    Text = colLetters[c],
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    ForeColor = UiKit.TextMuted,
                    AutoSize = false,
                    Size = new Size(54, 20),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Location = new Point(SeatX(baseSeatX, c), y)
                });
            }

            pnlSeatGrid.Controls.Add(new Label
            {
                Text = "AISLE",
                Font = new Font("Segoe UI", 7.2F, FontStyle.Bold),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = false,
                Size = new Size(44, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(baseSeatX + 3 * 62, y)
            });

            y += 28;

            List<SeatInfo> vipLeftSeats = f.Seats
                .Where(s => s.Row >= 1 && s.Row <= 2 && s.Col >= 0 && s.Col <= 2)
                .OrderBy(s => s.Row)
                .ThenBy(s => s.Col)
                .ToList();

            List<SeatInfo> vipRightSeats = f.Seats
                .Where(s => s.Row >= 1 && s.Row <= 2 && s.Col >= 3 && s.Col <= 5)
                .OrderBy(s => s.Row)
                .ThenBy(s => s.Col)
                .ToList();

            int vipBoxW = 3 * 62 + 10;
            int vipBoxH = 100;
            int leftBoxX = SeatX(baseSeatX, 0) - 9;
            int rightBoxX = SeatX(baseSeatX, 3) - 9;

            pnlSeatGrid.Controls.Add(BuildVipBox(f, "VIP SEAT #1", vipLeftSeats, leftBoxX, y, vipBoxW, vipBoxH, 0));
            pnlSeatGrid.Controls.Add(BuildVipBox(f, "VIP SEAT #2", vipRightSeats, rightBoxX, y, vipBoxW, vipBoxH, 3));

            y += vipBoxH + 18;

            int maxRow = f.Seats.Count > 0 ? f.Seats.Max(s => s.Row) : PassengerStore.SeatRows;

            for (int row = 3; row <= maxRow; row++)
            {
                List<SeatInfo> rowSeats = f.Seats
                    .Where(s => s.Row == row && s.Col >= 0 && s.Col < 6)
                    .OrderBy(s => s.Col)
                    .ToList();

                if (row == 3)
                {
                    AddSectionDivider(baseSeatX, y, sectionW,
                        "PREFERRED  •  Rows 3–5  (+" + PassengerStore.Money(PassengerStore.PreferredSeatFee) + ")",
                        UiKit.Navy);
                    y += 28;
                }
                else if (row == 6)
                {
                    y += 8;
                    AddSectionDivider(baseSeatX, y, sectionW,
                        "STANDARD  •  Rows 6+  (Included)",
                        UiKit.TextMuted);
                    y += 28;
                }

                foreach (SeatInfo seat in rowSeats)
                {
                    SeatButton sb = new SeatButton(seat)
                    {
                        Size = new Size(54, 30),
                        Location = new Point(SeatX(baseSeatX, seat.Col), y),
                        Selected = false,
                        Taken = seat.SeatStatus == "Booked"
                    };
                    sb.Click += (s, e) => ToggleSeatStatus(f, seat);
                    sb.MouseEnter += (s, e) => pnlSeatGrid.Focus();
                    pnlSeatGrid.Controls.Add(sb);
                }

                y += 38;
            }

            Panel fuselage = new Panel
            {
                Location = new Point(fuselageX, 10),
                Size = new Size(fuselageW, y + 10),
                BackColor = Color.FromArgb(252, 253, 255)
            };
            fuselage.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(226, 232, 240), 1.5F))
                    e.Graphics.DrawRectangle(p, 0, 0, fuselage.Width - 1, fuselage.Height - 1);
            };
            pnlSeatGrid.Controls.Add(fuselage);
            fuselage.SendToBack();

            pnlSeatGrid.ResumeLayout(true);
            UpdateSeatInfoBox();
        }

        private void AddSectionDivider(int x, int y, int width, string text, Color color)
        {
            Panel strip = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(width, 22),
                BackColor = Color.FromArgb(241, 245, 249)
            };
            strip.Controls.Add(UiKit.MakeLabel(text, 8F, FontStyle.Bold, color, 8, 3));
            pnlSeatGrid.Controls.Add(strip);
        }

        private Panel BuildVipBox(FlightInfo f, string title, List<SeatInfo> seats, int x, int y, int w, int h, int colOffset)
        {
            bool allBooked = seats.Count > 0 && seats.All(s => s.SeatStatus == "Booked");

            Panel vipBox = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = allBooked ? Color.FromArgb(241, 245, 249) : Color.FromArgb(255, 251, 235)
            };
            vipBox.Paint += (s, e) =>
            {
                Color border = allBooked ? Color.FromArgb(148, 163, 184) : Color.FromArgb(217, 119, 6);
                using (Pen borderPen = new Pen(border, 2F))
                    e.Graphics.DrawRectangle(borderPen, 0, 0, vipBox.Width - 1, vipBox.Height - 1);
            };

            string badge = allBooked ? " • BOOKED" : " • OPEN";
            vipBox.Controls.Add(UiKit.MakeLabel(
                title + badge,
                7.8F, FontStyle.Bold,
                allBooked ? Color.FromArgb(71, 85, 105) : Color.FromArgb(146, 64, 14),
                9, 5));

            foreach (SeatInfo seat in seats)
            {
                int localCol = seat.Col - colOffset;
                int rowY = 26 + (seat.Row - 1) * 36;
                SeatButton sb = new SeatButton(seat)
                {
                    Size = new Size(54, 30),
                    Location = new Point(9 + localCol * 62, rowY),
                    Selected = false,
                    Taken = seat.SeatStatus == "Booked"
                };
                sb.Click += (s, e) => ToggleSeatStatus(f, seat);
                sb.MouseEnter += (s, e) => pnlSeatGrid.Focus();
                vipBox.Controls.Add(sb);
            }

            return vipBox;
        }

        private void UpdateSeatInfoBox()
        {
            if (inspectedSeat == null)
            {
                lblInspectTitle.Text = "No seat selected";
                lblInspectClass.Text = "Class: —";
                lblInspectStatus.Text = "Status: —";
                lblInspectNote.Text = "Click any seat on the map. VIP Seat #1 or #2 updates all seats in that block.";
                btnQuickToggle.Enabled = false;
                btnQuickToggle.Text = "Book / Release";
                return;
            }

            string feeText = inspectedSeat.ExtraFee > 0
                ? "+" + PassengerStore.Money(inspectedSeat.ExtraFee)
                : "Included";

            btnQuickToggle.Enabled = true;
            bool isBooked = inspectedSeat.SeatStatus == "Booked";

            if (inspectedSeat.Row <= 2)
            {
                string vipLabel = inspectedSeat.Col <= 2 ? "VIP Seat #1" : "VIP Seat #2";
                lblInspectTitle.Text = vipLabel;
                lblInspectClass.Text = "VIP Seat  •  " + feeText;
                lblInspectStatus.Text = "Status: " + inspectedSeat.SeatStatus;
                lblInspectNote.Text = "Clicked " + inspectedSeat.SeatNumber + " — updated " + lastToggledCount + " seats together.";
                btnQuickToggle.Text = isBooked ? "Release VIP Seat" : "Book VIP Seat";
            }
            else
            {
                lblInspectTitle.Text = "Seat " + inspectedSeat.SeatNumber;
                lblInspectClass.Text = inspectedSeat.SeatClass + "  •  " + feeText;
                lblInspectStatus.Text = "Status: " + inspectedSeat.SeatStatus;
                lblInspectNote.Text = "Single seat toggle.";
                btnQuickToggle.Text = isBooked ? "Set Seat Available" : "Mark Seat Booked";
            }
        }

        private void ToggleSeatStatus(FlightInfo f, SeatInfo seat)
        {
            inspectedSeat = seat;
            string targetStatus = seat.SeatStatus == "Booked" ? "Available" : "Booked";

            if (seat.Row <= 2 && f != null)
            {
                bool isLeftSide = seat.Col <= 2;
                List<SeatInfo> vipSetSeats = f.Seats
                    .Where(s => s.Row >= 1 && s.Row <= 2 && (isLeftSide ? s.Col <= 2 : s.Col >= 3))
                    .ToList();

                foreach (SeatInfo s in vipSetSeats)
                {
                    s.SeatStatus = targetStatus;
                    s.LockedBy = null;
                    s.LockedUntil = null;
                }
                lastToggledCount = vipSetSeats.Count;
            }
            else
            {
                seat.SeatStatus = targetStatus;
                seat.LockedBy = null;
                seat.LockedUntil = null;
                lastToggledCount = 1;
            }

            RenderFlightSeats();
            if (DataChanged != null) DataChanged();
        }

        private void ReleaseAllLocks()
        {
            FlightInfo f = cboFlight.SelectedItem as FlightInfo;
            if (f == null || f.Seats == null) return;
            foreach (SeatInfo s in f.Seats)
            {
                s.SeatStatus = "Available";
                s.LockedBy = null;
                s.LockedUntil = null;
            }
            inspectedSeat = null;
            RenderFlightSeats();
            if (DataChanged != null) DataChanged();
        }
    }

    public class AdminPassengersView : UserControl
    {
        private readonly DataGridView dgv = new DataGridView();
        private readonly TextBox txtSearch = new TextBox();

        public AdminPassengersView()
        {
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            Panel pnlTop = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = UiKit.Bg };
            pnlTop.Controls.Add(UiKit.MakeLabel("Search Passenger / PNR / Ticket:", 9.5F, FontStyle.Bold, UiKit.Navy, 24, 20));
            txtSearch.Location = new Point(245, 16);
            txtSearch.Width = 280;
            UiKit.StyleInput(txtSearch);
            txtSearch.TextChanged += (s, e) => RefreshData();
            pnlTop.Controls.Add(txtSearch);

            UiKit.StyleGrid(dgv);
            dgv.Dock = DockStyle.Fill;
            dgv.Columns.Add("ticket", "Ticket No");
            dgv.Columns.Add("pnr", "PNR");
            dgv.Columns.Add("name", "Passenger Name");
            dgv.Columns.Add("type", "Type");
            dgv.Columns.Add("flight", "Flight & Route");
            dgv.Columns.Add("seat", "Assigned Seat");
            dgv.Columns.Add("doc", "Document");
            dgv.Columns.Add("status", "Booking Status");

            Panel gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 20), BackColor = UiKit.Bg };
            gridHost.Controls.Add(dgv);

            Controls.Add(gridHost);
            Controls.Add(pnlTop);

            RefreshData();
        }

        public void RefreshData()
        {
            string q = (txtSearch.Text ?? "").Trim().ToLower();
            dgv.Rows.Clear();

            foreach (BookingInfo b in PassengerStore.Bookings.OrderByDescending(x => x.BookingDate))
            {
                foreach (PassengerInfo p in b.Passengers)
                {
                    string seatCode = p.AssignedSeat != null ? p.AssignedSeat.SeatNumber : "-";
                    string routeInfo = b.Flight.FlightNumber + " (" + b.Flight.Route + ")";
                    string docInfo = p.DocumentType + " " + p.DocumentNumber;
                    string tktDisplay = string.IsNullOrWhiteSpace(p.TicketNumber) ? "Pending" : p.TicketNumber;

                    bool match = string.IsNullOrEmpty(q)
                        || p.FullName.ToLower().Contains(q)
                        || b.PnrCode.ToLower().Contains(q)
                        || tktDisplay.ToLower().Contains(q)
                        || routeInfo.ToLower().Contains(q);

                    if (match)
                    {
                        dgv.Rows.Add(
                            tktDisplay,
                            b.PnrCode,
                            p.FullName,
                            p.PassengerType,
                            routeInfo,
                            seatCode,
                            docInfo,
                            b.ReservationStatus);
                    }
                }
            }
        }
    }

    public class AdminReservationsView : UserControl
    {
        public event Action DataChanged;

        private readonly string adminActor;
        private readonly DataGridView dgv = new DataGridView();
        private readonly Label lblDetail = new Label();

        public AdminReservationsView(string adminName = "Admin")
        {
            adminActor = string.IsNullOrWhiteSpace(adminName) ? "Admin" : adminName;
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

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
            lblDetail.Text = "Select a reservation row to confirm and issue tickets or cancel.";

            Button btnConfirm = UiKit.MakeButton("Confirm Booking", 0, 38, 165, 38, true);
            Button btnCancel = UiKit.MakeButton("Cancel Booking", 0, 38, 155, 38, false);
            btnConfirm.Anchor = btnCancel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnConfirm.Click += (s, e) => ChangeStatus("Confirmed");
            btnCancel.Click += (s, e) => ChangeStatus("Cancelled");

            pnlBottom.Resize += (s, e) =>
            {
                btnCancel.Left = pnlBottom.Width - btnCancel.Width - 24;
                btnConfirm.Left = btnCancel.Left - btnConfirm.Width - 12;
            };

            pnlBottom.Controls.AddRange(new Control[] { lblDetail, btnConfirm, btnCancel });

            Controls.Add(gridHost);
            Controls.Add(pnlBottom);

            RefreshData();
        }

        public void RefreshData()
        {
            dgv.Rows.Clear();
            foreach (BookingInfo b in PassengerStore.Bookings.OrderByDescending(x => x.BookingDate))
            {
                int idx = dgv.Rows.Add(
                    b.PnrCode,
                    b.Username,
                    b.Flight.FlightNumber + " (" + b.Flight.Route + ")",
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

        private void ChangeStatus(string status)
        {
            BookingInfo b = Selected();
            if (b == null) return;
            AdminStoreHelper.ApplyBookingStatus(b, status, adminActor);
            RefreshData();
            if (DataChanged != null) DataChanged();
            MessageBox.Show("Reservation " + b.PnrCode + " is now " + status + ".", "Reservation Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    public class AdminPaymentsView : UserControl
    {
        public event Action DataChanged;

        private readonly DataGridView dgv = new DataGridView();
        private readonly Label lblTotal = new Label();

        public AdminPaymentsView()
        {
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            Panel pnlTop = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = UiKit.Bg };
            lblTotal.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblTotal.ForeColor = UiKit.Navy;
            lblTotal.AutoSize = true;
            lblTotal.Location = new Point(24, 18);

            Button btnMarkPaid = UiKit.MakeButton("Mark Paid", 0, 12, 130, 36, true);
            Button btnRefund = UiKit.MakeButton("Mark Refunded", 0, 12, 145, 36, false);
            btnMarkPaid.Anchor = btnRefund.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnMarkPaid.Click += (s, e) => SetPaymentStatus("Paid");
            btnRefund.Click += (s, e) => SetPaymentStatus("Refunded");

            pnlTop.Resize += (s, e) =>
            {
                btnRefund.Left = pnlTop.Width - btnRefund.Width - 24;
                btnMarkPaid.Left = btnRefund.Left - btnMarkPaid.Width - 10;
            };

            pnlTop.Controls.AddRange(new Control[] { lblTotal, btnMarkPaid, btnRefund });

            UiKit.StyleGrid(dgv);
            dgv.Dock = DockStyle.Fill;
            dgv.Columns.Add("receipt", "Receipt No");
            dgv.Columns.Add("pnr", "PNR");
            dgv.Columns.Add("method", "Payment Method");
            dgv.Columns.Add("ref", "Reference");
            dgv.Columns.Add("paidAt", "Date");
            dgv.Columns.Add("amount", "Amount");
            dgv.Columns.Add("status", "Payment Status");

            Panel gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 20), BackColor = UiKit.Bg };
            gridHost.Controls.Add(dgv);

            Controls.Add(gridHost);
            Controls.Add(pnlTop);

            RefreshData();
        }

        public void RefreshData()
        {
            dgv.Rows.Clear();
            decimal sumPaid = 0m;
            foreach (BookingInfo b in PassengerStore.Bookings.OrderByDescending(x => x.PaidAt))
            {
                string masked = string.IsNullOrEmpty(b.PaymentReference) || b.PaymentReference.Length <= 4
                    ? b.PaymentReference
                    : new string('*', b.PaymentReference.Length - 4) + b.PaymentReference.Substring(b.PaymentReference.Length - 4);

                int idx = dgv.Rows.Add(
                    b.ReceiptNumber,
                    b.PnrCode,
                    b.PaymentMethod,
                    masked,
                    b.PaidAt.ToString("MMM d, yyyy  h:mm tt"),
                    PassengerStore.Money(b.Fare.Total),
                    b.PaymentStatus);
                dgv.Rows[idx].Tag = b;

                if (string.Equals(b.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase))
                    sumPaid += b.Fare.Total;
            }

            lblTotal.Text = "Total Paid Transactions: " + PassengerStore.Money(sumPaid);
        }

        private void SetPaymentStatus(string status)
        {
            if (dgv.SelectedRows.Count == 0) return;
            BookingInfo b = dgv.SelectedRows[0].Tag as BookingInfo;
            if (b == null) return;
            b.PaymentStatus = status;
            if (status == "Paid") b.PaidAt = DateTime.Now;
            RefreshData();
            if (DataChanged != null) DataChanged();
        }
    }

    public class AdminReportsView : UserControl
    {
        private readonly DataGridView dgv = new DataGridView();

        public AdminReportsView()
        {
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            Panel pnlTop = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = UiKit.Bg };
            pnlTop.Controls.Add(UiKit.MakeLabel("Flight Revenue & Occupancy Report", 11.5F, FontStyle.Bold, UiKit.Navy, 24, 18));

            Button btnPrint = UiKit.MakeButton("Print Summary Report", 0, 12, 195, 36, true);
            btnPrint.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnPrint.Click += (s, e) => PrintReport();
            pnlTop.Resize += (s, e) => btnPrint.Left = pnlTop.Width - btnPrint.Width - 24;
            pnlTop.Controls.Add(btnPrint);

            UiKit.StyleGrid(dgv);
            dgv.Dock = DockStyle.Fill;
            dgv.Columns.Add("flight", "Flight");
            dgv.Columns.Add("route", "Route");
            dgv.Columns.Add("bookings", "Bookings");
            dgv.Columns.Add("pax", "Passengers");
            dgv.Columns.Add("bookedSeats", "Booked Seats");
            dgv.Columns.Add("revenue", "Revenue");

            Panel gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 20), BackColor = UiKit.Bg };
            gridHost.Controls.Add(dgv);

            Controls.Add(gridHost);
            Controls.Add(pnlTop);

            RefreshData();
        }

        public void RefreshData()
        {
            dgv.Rows.Clear();
            foreach (FlightInfo f in PassengerStore.Flights)
            {
                List<BookingInfo> fBookings = PassengerStore.Bookings
                    .Where(b => b.Flight.FlightId == f.FlightId && b.ReservationStatus != "Cancelled")
                    .ToList();

                int paxCount = fBookings.Sum(b => b.Passengers.Count);
                int bookedSeats = f.Seats.Count(s => s.SeatStatus == "Booked");
                int totalSeats = f.Seats != null && f.Seats.Count > 0 ? f.Seats.Count : PassengerStore.TotalSeats;
                decimal rev = fBookings
                    .Where(b => string.Equals(b.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase))
                    .Sum(b => b.Fare.Total);

                dgv.Rows.Add(
                    f.FlightNumber,
                    f.Origin.City + " → " + f.Destination.City,
                    fBookings.Count,
                    paxCount,
                    bookedSeats + "/" + totalSeats,
                    PassengerStore.Money(rev));
            }
        }

        private void PrintReport()
        {
            PrintDocument doc = new PrintDocument();
            doc.DocumentName = "AeroEase Admin Report";
            doc.PrintPage += (s, e) =>
            {
                Graphics g = e.Graphics;
                int x = e.MarginBounds.Left;
                int y = e.MarginBounds.Top;
                int w = e.MarginBounds.Width;

                using (Font fTitle = new Font("Segoe UI", 18F, FontStyle.Bold))
                using (Font fSub = new Font("Segoe UI", 9.5F))
                using (Font fRow = new Font("Segoe UI", 10F))
                using (SolidBrush navy = new SolidBrush(UiKit.Navy))
                using (SolidBrush dark = new SolidBrush(UiKit.TextDark))
                {
                    g.FillRectangle(navy, x, y, w, 60);
                    g.DrawString("AeroEase — Admin Operations Report", fTitle, Brushes.White, x + 14, y + 14);
                    y += 76;
                    g.DrawString("Generated on: " + DateTime.Now.ToString("MMM dd, yyyy hh:mm tt"), fSub, dark, x, y);
                    y += 28;

                    foreach (DataGridViewRow row in dgv.Rows)
                    {
                        string line = string.Format("{0} | {1} | Bookings: {2} | Pax: {3} | Seats: {4} | Revenue: {5}",
                            row.Cells[0].Value, row.Cells[1].Value, row.Cells[2].Value,
                            row.Cells[3].Value, row.Cells[4].Value, row.Cells[5].Value);
                        g.DrawString(line, fRow, dark, x, y);
                        y += 24;
                    }
                }
            };

            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 920;
                dlg.Height = 720;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ShowDialog(this);
            }
        }
    }

    [Serializable]
    public class BackupSnapshot
    {
        public DateTime CreatedAt { get; set; }
        public List<FlightInfo> Flights { get; set; }
        public List<BookingInfo> Bookings { get; set; }
    }

    public class AdminBackupView : UserControl
    {
        public event Action Restored;

        private readonly Label lblStatus = new Label();
        private readonly TextBox txtPreview = new TextBox();

        public AdminBackupView()
        {
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            Panel pnlTop = new Panel { Dock = DockStyle.Top, Height = 112, BackColor = Color.White };
            pnlTop.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, pnlTop.Height - 1, pnlTop.Width, pnlTop.Height - 1);
            };
            pnlTop.Controls.Add(UiKit.MakeLabel("Backup & Restore File", 11.5F, FontStyle.Bold, UiKit.Navy, 24, 12));

            Button btnCreateBackup = UiKit.MakeButton("Create Backup File", 24, 46, 195, 38, true);
            Button btnRestoreBackup = UiKit.MakeButton("Restore Backup File", 229, 46, 195, 38, false);

            btnCreateBackup.Click += (s, e) => CreateBackupFile();
            btnRestoreBackup.Click += (s, e) => RestoreBackupFile();

            lblStatus.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblStatus.ForeColor = UiKit.TextMuted;
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(440, 56);
            lblStatus.Text = "Ready to create or restore a backup file";

            pnlTop.Controls.AddRange(new Control[] { btnCreateBackup, btnRestoreBackup, lblStatus });

            txtPreview.Multiline = true;
            txtPreview.ScrollBars = ScrollBars.Both;
            txtPreview.ReadOnly = true;
            txtPreview.Font = new Font("Consolas", 9F);
            txtPreview.BackColor = Color.White;

            Panel host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 18, 24, 24), BackColor = UiKit.Bg };
            host.Controls.Add(txtPreview);
            txtPreview.Dock = DockStyle.Fill;

            Controls.Add(host);
            Controls.Add(pnlTop);
        }

        public void RefreshData()
        {
        }

        private string SerializeState()
        {
            BackupSnapshot snap = new BackupSnapshot
            {
                CreatedAt = DateTime.Now,
                Flights = PassengerStore.Flights,
                Bookings = PassengerStore.Bookings
            };

            XmlSerializer serializer = new XmlSerializer(typeof(BackupSnapshot));
            using (StringWriter sw = new StringWriter())
            {
                serializer.Serialize(sw, snap);
                return sw.ToString();
            }
        }

        private void CreateBackupFile()
        {
            try
            {
                string xml = SerializeState();

                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = "XML Backup File (*.xml)|*.xml";
                    sfd.FileName = "AeroEase_Backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xml";
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                    {
                        File.WriteAllText(sfd.FileName, xml, Encoding.UTF8);
                        txtPreview.Text = xml;
                        lblStatus.Text = "Backup saved: " + Path.GetFileName(sfd.FileName);
                        MessageBox.Show("Backup file created successfully.", "Backup Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to create backup file: " + ex.Message, "Backup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RestoreBackupFile()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "XML Backup File (*.xml)|*.xml";
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        string xml = File.ReadAllText(ofd.FileName, Encoding.UTF8);
                        XmlSerializer serializer = new XmlSerializer(typeof(BackupSnapshot));
                        BackupSnapshot snap;

                        using (StringReader sr = new StringReader(xml))
                        {
                            snap = serializer.Deserialize(sr) as BackupSnapshot;
                        }

                        if (snap == null || snap.Flights == null || snap.Bookings == null)
                        {
                            MessageBox.Show("Invalid backup file.", "Restore Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        PassengerStore.Flights.Clear();
                        PassengerStore.Flights.AddRange(snap.Flights);

                        PassengerStore.Bookings.Clear();
                        PassengerStore.Bookings.AddRange(snap.Bookings);

                        txtPreview.Text = xml;
                        lblStatus.Text = "Restored from: " + Path.GetFileName(ofd.FileName);
                        if (Restored != null) Restored();
                        MessageBox.Show("Backup file restored successfully.", "Restore Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Failed to restore backup file: " + ex.Message, "Restore Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
    }
}