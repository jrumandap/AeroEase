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
    public partial class Passenger : Form
    {
        private readonly string activeUser;
        private readonly System.Windows.Forms.Timer notifTimer;
        private Home homeForm;
        private Panel homeContainer;
        private SearchFlightsTab searchTab;
        private ReserveFlightTab reserveTab;
        private MyBookingsTab bookingsTab;
        private MyProfileTab profileTab;
        private Button activeNavButton;
        private PopupCard activePopup;

        public Passenger() : this("passenger")
        {
        }

        public Passenger(string username)
        {
            InitializeComponent();
            this.WindowState = FormWindowState.Maximized;
            activeUser = string.IsNullOrWhiteSpace(username) ? "passenger" : username;
            lblWelcome.Text = activeUser + "  •  Passenger";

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

            PassengerStore.EnsureInitialized();
            SetupSidebarNavigation();
            LoadViews();

            notifTimer = new System.Windows.Forms.Timer();
            notifTimer.Interval = 3000;
            notifTimer.Tick += (s, e) =>
            {
                if (!this.Visible || bookingsTab == null) return;
                notifTimer.Stop();
                try
                {
                    bookingsTab.NotifyAdminCancellations();
                    bookingsTab.NotifyAdminApprovals();
                }
                finally
                {
                    if (!this.IsDisposed && this.Visible) notifTimer.Start();
                }
            };
            notifTimer.Start();

            FormClosed += (s, e) =>
            {
                notifTimer.Stop();
                notifTimer.Dispose();
            };

            Shown += (s, e) =>
            {
                bookingsTab.NotifyAdminCancellations();
                bookingsTab.NotifyAdminApprovals();
            };

            bool ready = PassengerStore.IsProfileComplete(PassengerStore.GetProfile(activeUser));
            SetNavEnabled(ready);
            if (ready)
                SelectSection(btnNavHome, "Home");
            else
                SelectSection(btnNavProfile, "My Profile");
        }

        internal void ShowPopupCard(string title, string message, bool isWarning)
        {
            if (this.IsDisposed || pnlContentHost == null || pnlContentHost.IsDisposed) return;

            if (activePopup != null && !activePopup.IsDisposed)
            {
                pnlContentHost.Resize -= ContentHost_ResizePopup;
                pnlContentHost.Controls.Remove(activePopup);
                activePopup.Dispose();
                activePopup = null;
            }

            activePopup = new PopupCard(title, message, isWarning);
            activePopup.Size = new Size(430, 215);
            PositionPopupCard();

            pnlContentHost.Resize += ContentHost_ResizePopup;
            activePopup.Closed += (s, e) =>
            {
                pnlContentHost.Resize -= ContentHost_ResizePopup;
                if (activePopup != null)
                {
                    pnlContentHost.Controls.Remove(activePopup);
                    activePopup.Dispose();
                    activePopup = null;
                }
            };

            pnlContentHost.Controls.Add(activePopup);
            activePopup.BringToFront();
        }

        private void ContentHost_ResizePopup(object sender, EventArgs e)
        {
            PositionPopupCard();
        }

        private void PositionPopupCard()
        {
            if (activePopup == null || activePopup.IsDisposed || pnlContentHost == null) return;
            int x = Math.Max(16, (pnlContentHost.ClientSize.Width - activePopup.Width) / 2);
            int y = Math.Max(16, (pnlContentHost.ClientSize.Height - activePopup.Height) / 2);
            activePopup.Location = new Point(x, y);
        }

        private void SetNavEnabled(bool enabled)
        {
            btnNavHome.Enabled = enabled;
            btnNavSearch.Enabled = enabled;
            btnNavReserve.Enabled = enabled;
            btnNavBookings.Enabled = enabled;
            btnNavProfile.Enabled = true;
            btnLogout.Enabled = true;
        }

        private bool RequireCompleteProfile()
        {
            UserProfileInfo p = PassengerStore.GetProfile(activeUser);
            if (PassengerStore.IsProfileComplete(p)) return true;

            SetNavEnabled(false);
            profileTab.RefreshProfile();
            SelectSection(btnNavProfile, "My Profile");
            MessageBox.Show("Complete your profile details before using the portal.", "Profile Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        private void SetupSidebarNavigation()
        {
            Button[] navButtons = { btnNavHome, btnNavSearch, btnNavReserve, btnNavBookings, btnNavProfile };
            foreach (Button btn in navButtons)
            {
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 0;
                btn.TextAlign = ContentAlignment.MiddleLeft;
                btn.Padding = new Padding(22, 0, 0, 0);
                btn.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
                btn.Cursor = Cursors.Hand;
                btn.Paint += NavButton_Paint;
            }

            btnNavHome.Click += (s, e) =>
            {
                if (!RequireCompleteProfile()) return;
                PassengerStore.RefreshFromDb();
                bookingsTab.NotifyAdminCancellations();
                bookingsTab.NotifyAdminApprovals();
                SelectSection(btnNavHome, "Home");
            };

            btnNavSearch.Click += (s, e) =>
            {
                if (!RequireCompleteProfile()) return;
                PassengerStore.RefreshFromDb();
                searchTab.RunSearch();
                SelectSection(btnNavSearch, "Search Flights");
            };
            btnNavReserve.Click += (s, e) =>
            {
                if (!RequireCompleteProfile()) return;
                PassengerStore.RefreshFromDb();
                reserveTab.EnsureFlightLoaded();
                SelectSection(btnNavReserve, "Reserve Flight");
            };
            btnNavBookings.Click += (s, e) =>
            {
                if (!RequireCompleteProfile()) return;
                PassengerStore.RefreshFromDb();
                bookingsTab.RefreshList(null);
                SelectSection(btnNavBookings, "My Bookings");
            };
            btnNavProfile.Click += (s, e) =>
            {
                PassengerStore.RefreshFromDb();
                profileTab.RefreshProfile();
                SelectSection(btnNavProfile, "My Profile");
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
                int radius = 22;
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
                    g.FillRectangle(goldBar, 0, 10, 5, btn.Height - 20);
            }

            Color textColor = selected
                ? UiKit.Navy
                : (btn.Enabled ? Color.FromArgb(205, 218, 238) : Color.FromArgb(115, 134, 166));
            using (SolidBrush tb = new SolidBrush(textColor))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(btn.Text, btn.Font, tb, new RectangleF(24, 0, btn.Width - 28, btn.Height), sf);
            }
        }

        private void SelectSection(Button navBtn, string title)
        {
            activeNavButton = navBtn;
            lblPageTitle.Text = title;

            homeContainer.Visible = navBtn == btnNavHome;
            searchTab.Visible = navBtn == btnNavSearch;
            reserveTab.Visible = navBtn == btnNavReserve;
            bookingsTab.Visible = navBtn == btnNavBookings;
            profileTab.Visible = navBtn == btnNavProfile;

            if (activePopup != null && !activePopup.IsDisposed)
                activePopup.BringToFront();

            btnNavHome.Invalidate();
            btnNavSearch.Invalidate();
            btnNavReserve.Invalidate();
            btnNavBookings.Invalidate();
            btnNavProfile.Invalidate();
        }

        private void LoadViews()
        {
            homeContainer = new Panel { Dock = DockStyle.Fill, BackColor = UiKit.Bg };
            homeForm = new Home(activeUser)
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill
            };
            homeForm.WindowState = FormWindowState.Normal;
            HideAuthButtons(homeForm);
            homeContainer.Controls.Add(homeForm);
            homeForm.Show();

            searchTab = new SearchFlightsTab();
            reserveTab = new ReserveFlightTab(activeUser);
            bookingsTab = new MyBookingsTab(activeUser);
            profileTab = new MyProfileTab(activeUser);

            pnlContentHost.Controls.Add(homeContainer);
            pnlContentHost.Controls.Add(searchTab);
            pnlContentHost.Controls.Add(reserveTab);
            pnlContentHost.Controls.Add(bookingsTab);
            pnlContentHost.Controls.Add(profileTab);

            searchTab.ReserveRequested += flight =>
            {
                if (!RequireCompleteProfile()) return;
                reserveTab.StartReservation(flight);
                SelectSection(btnNavReserve, "Reserve Flight");
            };

            reserveTab.BookingCompleted += booking =>
            {
                bookingsTab.RefreshList(booking);
                profileTab.RefreshProfile();
                SelectSection(btnNavBookings, "My Bookings");
            };

            reserveTab.ReservationCancelled += () =>
            {
                searchTab.RunSearch();
                SelectSection(btnNavSearch, "Search Flights");
            };

            bookingsTab.NewBookingRequested += () =>
            {
                if (!RequireCompleteProfile()) return;
                reserveTab.EnsureFlightLoaded();
                SelectSection(btnNavReserve, "Reserve Flight");
            };

            profileTab.StartBookingRequested += () =>
            {
                if (!RequireCompleteProfile()) return;
                reserveTab.EnsureFlightLoaded();
                SelectSection(btnNavReserve, "Reserve Flight");
            };

            profileTab.ProfileCompleted += () =>
            {
                SetNavEnabled(true);
                SelectSection(btnNavHome, "Home");
            };
        }

        private void HideAuthButtons(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (c is Button b && (b.Text == "Login" || b.Text == "Register"))
                    b.Visible = false;
                else
                    HideAuthButtons(c);
            }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            if (notifTimer != null) notifTimer.Stop();
            if (reserveTab != null) reserveTab.ReleaseSeats();

            if (homeForm != null)
            {
                homeForm.Close();
                homeForm.Dispose();
                homeForm = null;
            }

            Login loginForm = new Login();
            loginForm.FormClosed += (s, args) => this.Close();
            loginForm.Show();
            this.Hide();
        }

        internal static void OpenPdfFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                MessageBox.Show("PDF file not found.", "File Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = filePath,
                UseShellExecute = true
            });
        }
    }

    internal sealed class PopupCard : Panel
    {
        public event EventHandler Closed;

        public PopupCard(string title, string message, bool isWarning)
        {
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5F);
            Color accent = isWarning ? Color.Firebrick : UiKit.Navy;

            Paint += (s, e) =>
            {
                using (SolidBrush bar = new SolidBrush(accent))
                    e.Graphics.FillRectangle(bar, 0, 0, 6, Height);
                using (Pen border = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            };

            Label lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = accent,
                Location = new Point(18, 14),
                Size = new Size(340, 24),
                UseMnemonic = false
            };

            Button btnX = new Button
            {
                Text = "X",
                Location = new Point(386, 10),
                Size = new Size(32, 28),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = UiKit.TextMuted,
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnX.FlatAppearance.BorderSize = 0;

            TextBox txtMessage = new TextBox
            {
                Text = message,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = UiKit.TextDark,
                Font = new Font("Segoe UI", 9F),
                Location = new Point(18, 44),
                Size = new Size(396, 114)
            };

            Button btnOk = UiKit.MakeButton("OK", 324, 168, 90, 34, true);

            EventHandler closeCard = (s, e) =>
            {
                if (Closed != null) Closed(this, EventArgs.Empty);
            };
            btnX.Click += closeCard;
            btnOk.Click += closeCard;

            Controls.AddRange(new Control[] { lblTitle, btnX, txtMessage, btnOk });
        }
    }

    public class AirportInfo
    {
        public string Code { get; set; }
        public string City { get; set; }
        public string Name { get; set; }
        public override string ToString() { return Code + " - " + City; }
    }

    public class SeatInfo
    {
        public int SeatId { get; set; }
        public string SeatNumber { get; set; }
        public string SeatClass { get; set; }
        public decimal ExtraFee { get; set; }
        public int Row { get; set; }
        public int Col { get; set; }
        public string SeatStatus { get; set; }
        public DateTime? LockedUntil { get; set; }
        public string LockedBy { get; set; }
    }

    public class FlightInfo
    {
        public int FlightId { get; set; }
        public string FlightNumber { get; set; }
        public string Airline { get; set; }
        public AirportInfo Origin { get; set; }
        public AirportInfo Destination { get; set; }
        public DateTime Departure { get; set; }
        public DateTime Arrival { get; set; }
        public decimal BaseFare { get; set; }
        public string Status { get; set; }
        public string Aircraft { get; set; }
        public List<SeatInfo> Seats { get; set; }

        public int AvailableSeats { get { return Seats == null ? 0 : Seats.Count(s => s.SeatStatus == "Available"); } }
        public string Route { get { return Origin.Code + " → " + Destination.Code; } }
        public TimeSpan Duration { get { return Arrival - Departure; } }
        public override string ToString()
        {
            return FlightNumber + " (" + Airline + ")  |  " + Origin.City + " → " + Destination.City +
                   "  (" + Departure.ToString("MMM d, h:mm tt") + ")  -  " + PassengerStore.Money(BaseFare);
        }
    }

    public class PassengerInfo
    {
        public string PassengerType { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string Nationality { get; set; }
        public string DocumentType { get; set; }
        public string DocumentNumber { get; set; }
        public bool IsSeniorCitizen { get; set; }
        public string SeniorIdNumber { get; set; }
        public bool IsPwd { get; set; }
        public string PwdIdNumber { get; set; }
        public SeatInfo AssignedSeat { get; set; }
        public string TicketNumber { get; set; }
        public string TicketPdfPath { get; set; }
        public decimal AppliedDiscountAmount { get; set; }
        public string AppliedDiscountLabel { get; set; }

        public string FullName
        {
            get
            {
                return string.IsNullOrWhiteSpace(MiddleName)
                    ? FirstName + " " + LastName
                    : FirstName + " " + MiddleName + " " + LastName;
            }
        }
    }

    public class UserProfileInfo
    {
        public string Username { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Gender { get; set; }
        public string Nationality { get; set; }
        public string DocumentType { get; set; }
        public string DocumentNumber { get; set; }
        public DateTime DateOfBirth { get; set; }
    }

    public class FareBreakdown
    {
        public decimal BaseAmount { get; set; }
        public decimal SeatUpgradeFees { get; set; }
        public decimal ChildDiscount { get; set; }
        public decimal SeniorDiscount { get; set; }
        public decimal PwdDiscount { get; set; }
        public decimal Taxes { get; set; }
        public decimal Fees { get; set; }
        public decimal PromoDiscount { get; set; }
        public decimal Total
        {
            get
            {
                decimal net = BaseAmount + SeatUpgradeFees - ChildDiscount - SeniorDiscount - PwdDiscount + Taxes + Fees - PromoDiscount;
                return Math.Max(0m, Math.Round(net, 2));
            }
        }
    }

    public class BookingInfo
    {
        public int ReservationId { get; set; }
        public string PnrCode { get; set; }
        public DateTime BookingDate { get; set; }
        public DateTime ReviewDeadline { get; set; }
        public string ReservationStatus { get; set; }
        public string TicketStatus { get; set; }
        public string RejectionReason { get; set; }
        public string ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string Username { get; set; }
        public FlightInfo Flight { get; set; }
        public FlightInfo ReturnFlight { get; set; }
        public bool IsRoundTrip { get; set; }
        public List<SeatInfo> ReservedSeats { get; set; }
        public List<PassengerInfo> Passengers { get; set; }
        public FareBreakdown Fare { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal Change { get; set; }
        public string PaymentMethod { get; set; }
        public string PaymentReference { get; set; }
        public string PaymentStatus { get; set; }
        public string ReceiptNumber { get; set; }
        public string ReceiptPdfPath { get; set; }
        public DateTime PaidAt { get; set; }

        public int AdultCount { get { return Passengers.Count(p => p.PassengerType == "Adult"); } }
        public int ChildCount { get { return Passengers.Count(p => p.PassengerType != "Adult"); } }
        public bool IsTicketReleased
        {
            get
            {
                return string.Equals(ReservationStatus, "Approved", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(ReservationStatus, "Confirmed", StringComparison.OrdinalIgnoreCase);
            }
        }
        public string SeatSummary
        {
            get
            {
                return string.Join(", ", Passengers.Where(p => p.AssignedSeat != null).Select(p => p.AssignedSeat.SeatNumber).ToArray());
            }
        }
    }

    public static class PassengerStore
    {
        public const string PassengerCancelReason = "Cancelled by passenger.";
        public static decimal TaxRate = 0.12m;
        public static decimal ServiceFeePerPax = 350m;
        public static decimal ChildDiscountRate = 0.20m;
        public static decimal SeniorDiscountRate = 0.20m;
        public static decimal PwdDiscountRate = 0.20m;
        public static decimal VipSeatFee = 600m;
        public static decimal PreferredSeatFee = 250m;
        public static decimal StandardSeatFee = 0m;

        public const int MaxPassengersPerBooking = 15;
        public const int SeatRows = 20;
        public const int SeatsPerRow = 6;
        public const int TotalSeats = SeatRows * SeatsPerRow;
        public const string PromoCode = "HELLOWORLD";

        private static readonly Random rng = new Random();
        private static int nextTicketSeq = 1;
        private static bool initialized = false;
        private static readonly Dictionary<string, UserProfileInfo> profiles = new Dictionary<string, UserProfileInfo>(StringComparer.OrdinalIgnoreCase);

        public static List<AirportInfo> Airports { get; private set; }
        public static List<FlightInfo> Flights { get; private set; }
        public static List<BookingInfo> Bookings { get; private set; }

        public static string OutputFolder
        {
            get
            {
                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AeroEaseDocuments");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        static PassengerStore()
        {
            Airports = new List<AirportInfo>();
            Flights = new List<FlightInfo>();
            Bookings = new List<BookingInfo>();
            EnsureInitialized();
        }

        public static void EnsureInitialized()
        {
            if (initialized)
            {
                RefreshFromDb();
                return;
            }

            SeedDefaultsIfEmpty();
            RefreshFromDb();
            initialized = true;
        }

        public static bool IsProfileComplete(UserProfileInfo p)
        {
            if (p == null) return false;

            string phoneDigits = new string((p.Phone ?? "").Where(char.IsDigit).ToArray());
            if (phoneDigits.Length != 9) return false;

            if (string.IsNullOrWhiteSpace(p.FirstName)) return false;
            if (string.IsNullOrWhiteSpace(p.LastName)) return false;
            if (string.IsNullOrWhiteSpace(p.Email)) return false;
            if (!Regex.IsMatch(p.Email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) return false;
            if (p.DateOfBirth == DateTime.MinValue || p.DateOfBirth > DateTime.Today) return false;
            if (string.IsNullOrWhiteSpace(p.DocumentType)) return false;

            string hint;
            if (!ValidateIdFormat(p.DocumentType, (p.DocumentNumber ?? "").Trim().ToUpperInvariant(), out hint))
                return false;

            return true;
        }

        public static void SyncAllToDb()
        {
            SeedDefaultsIfEmpty();

            using (NpgsqlConnection conn = DbConfig.GetConnection())
            {
                conn.Open();

                foreach (AirportInfo a in Airports)
                {
                    const string upAirport = @"INSERT INTO airports (airport_code, city, airport_name)
                        VALUES (@code, @city, @name)
                        ON CONFLICT (airport_code) DO UPDATE SET city = EXCLUDED.city, airport_name = EXCLUDED.airport_name";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(upAirport, conn))
                    {
                        cmd.Parameters.AddWithValue("@code", a.Code);
                        cmd.Parameters.AddWithValue("@city", a.City);
                        cmd.Parameters.AddWithValue("@name", a.Name);
                        cmd.ExecuteNonQuery();
                    }
                }

                foreach (FlightInfo f in Flights)
                {
                    SaveFlightInternal(conn, f);
                }
            }

            RefreshFromDb();
        }

        public static void SaveFlightToDb(FlightInfo f)
        {
            if (f == null) return;
            using (NpgsqlConnection conn = DbConfig.GetConnection())
            {
                conn.Open();
                SaveFlightInternal(conn, f);
            }
            RefreshFromDb();
        }

        public static void SaveFlightToDb(
            string flightNumber,
            string airline,
            string originCode,
            string destinationCode,
            DateTime departureTime,
            DateTime arrivalTime,
            decimal baseFare,
            string aircraft,
            string status)
        {
            using (NpgsqlConnection conn = DbConfig.GetConnection())
            {
                conn.Open();
                const string sql = @"INSERT INTO flights
                    (flight_number, airline, origin_code, destination_code, departure_time, arrival_time, base_fare, aircraft, status)
                    VALUES (@flight_number, @airline, @origin_code, @destination_code, @departure_time, @arrival_time, @base_fare, @aircraft, @status)
                    ON CONFLICT (flight_number) DO UPDATE SET
                        airline = EXCLUDED.airline,
                        origin_code = EXCLUDED.origin_code,
                        destination_code = EXCLUDED.destination_code,
                        departure_time = EXCLUDED.departure_time,
                        arrival_time = EXCLUDED.arrival_time,
                        base_fare = EXCLUDED.base_fare,
                        aircraft = EXCLUDED.aircraft,
                        status = EXCLUDED.status
                    RETURNING flight_id";

                int flightId;
                using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@flight_number", flightNumber);
                    cmd.Parameters.AddWithValue("@airline", airline);
                    cmd.Parameters.AddWithValue("@origin_code", originCode);
                    cmd.Parameters.AddWithValue("@destination_code", destinationCode);
                    cmd.Parameters.AddWithValue("@departure_time", departureTime);
                    cmd.Parameters.AddWithValue("@arrival_time", arrivalTime);
                    cmd.Parameters.AddWithValue("@base_fare", baseFare);
                    cmd.Parameters.AddWithValue("@aircraft", aircraft);
                    cmd.Parameters.AddWithValue("@status", status);
                    flightId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                foreach (SeatInfo s in BuildSeats(flightId))
                {
                    SaveSeatInternal(conn, flightId, s);
                }
            }
            RefreshFromDb();
        }

        public static int RestoreFromBackup(List<FlightInfo> backupFlights, List<BookingInfo> backupBookings)
        {
            if (backupFlights == null || backupBookings == null)
                throw new ArgumentException("Invalid backup data.");

            Dictionary<int, KeyValuePair<string, string>> oldSeats = new Dictionary<int, KeyValuePair<string, string>>();
            foreach (FlightInfo bf in backupFlights)
            {
                if (bf.Seats == null) continue;
                foreach (SeatInfo bs in bf.Seats)
                    oldSeats[bs.SeatId] = new KeyValuePair<string, string>(bf.FlightNumber, bs.SeatNumber);
            }

            using (NpgsqlConnection conn = DbConfig.GetConnection())
            {
                conn.Open();
                foreach (FlightInfo bf in backupFlights)
                    SaveFlightInternal(conn, bf);
            }
            RefreshFromDb();

            Dictionary<string, FlightInfo> fresh = new Dictionary<string, FlightInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (FlightInfo cur in Flights)
                fresh[cur.FlightNumber] = cur;

            Func<SeatInfo, FlightInfo, SeatInfo> resolveSeat = (oldSeat, fallbackFlight) =>
            {
                if (oldSeat == null) return null;
                string flightNo = fallbackFlight != null ? fallbackFlight.FlightNumber : null;
                KeyValuePair<string, string> pair;
                if (oldSeats.TryGetValue(oldSeat.SeatId, out pair)) flightNo = pair.Key;

                FlightInfo target;
                if (flightNo == null || !fresh.TryGetValue(flightNo, out target) || target.Seats == null) return null;
                return target.Seats.FirstOrDefault(q => string.Equals(q.SeatNumber, oldSeat.SeatNumber, StringComparison.OrdinalIgnoreCase));
            };

            int restored = 0;
            using (NpgsqlConnection conn = DbConfig.GetConnection())
            {
                conn.Open();
                using (NpgsqlTransaction tx = conn.BeginTransaction())
                {
                    string[] clear =
                    {
                        "DELETE FROM booking_reserved_seats",
                        "DELETE FROM booking_passengers",
                        "DELETE FROM bookings"
                    };
                    foreach (string clearSql in clear)
                    {
                        using (NpgsqlCommand cmd = new NpgsqlCommand(clearSql, conn, tx))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }

                    foreach (BookingInfo bk in backupBookings)
                    {
                        FlightInfo flight;
                        if (bk.Flight == null || !fresh.TryGetValue(bk.Flight.FlightNumber, out flight)) continue;

                        FlightInfo returnFlight = null;
                        if (bk.ReturnFlight != null) fresh.TryGetValue(bk.ReturnFlight.FlightNumber, out returnFlight);

                        bk.Flight = flight;
                        bk.ReturnFlight = returnFlight;
                        bk.IsRoundTrip = bk.IsRoundTrip && returnFlight != null;

                        List<SeatInfo> seats = new List<SeatInfo>();
                        if (bk.ReservedSeats != null)
                        {
                            foreach (SeatInfo rs in bk.ReservedSeats)
                            {
                                SeatInfo resolved = resolveSeat(rs, flight);
                                if (resolved != null && !seats.Contains(resolved)) seats.Add(resolved);
                            }
                        }
                        bk.ReservedSeats = seats;

                        if (bk.Passengers == null) bk.Passengers = new List<PassengerInfo>();
                        foreach (PassengerInfo px in bk.Passengers)
                            px.AssignedSeat = resolveSeat(px.AssignedSeat, flight);

                        bool active = !string.Equals(bk.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)
                                   && !string.Equals(bk.ReservationStatus, "Rejected", StringComparison.OrdinalIgnoreCase);
                        if (active)
                        {
                            foreach (SeatInfo st in seats)
                            {
                                st.SeatStatus = "Booked";
                                st.LockedBy = null;
                                st.LockedUntil = null;
                            }
                        }

                        UpsertBookingInternal(conn, tx, bk);
                        restored++;
                    }

                    const string freeSeats = @"UPDATE flight_seats
                        SET seat_status = 'Available', locked_until = NULL, locked_by = NULL
                        WHERE seat_status = 'Booked'
                          AND seat_id NOT IN (
                              SELECT rs.seat_id
                              FROM booking_reserved_seats rs
                              JOIN bookings b ON b.reservation_id = rs.reservation_id
                              WHERE b.reservation_status NOT IN ('Cancelled', 'Rejected'))";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(freeSeats, conn, tx))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                }
            }

            RefreshFromDb();
            return restored;
        }

        public static void DeleteReservationFromDb(int reservationId)
        {
            using (NpgsqlConnection conn = DbConfig.GetConnection())
            {
                conn.Open();
                using (NpgsqlTransaction tx = conn.BeginTransaction())
                {
                    const string freeSeats = @"UPDATE flight_seats
                        SET seat_status = 'Available', locked_until = NULL, locked_by = NULL
                        WHERE seat_id IN (SELECT seat_id FROM booking_reserved_seats WHERE reservation_id = @id)
                          AND EXISTS (SELECT 1 FROM bookings
                                      WHERE reservation_id = @id
                                        AND reservation_status NOT IN ('Cancelled', 'Rejected'))";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(freeSeats, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", reservationId);
                        cmd.ExecuteNonQuery();
                    }

                    string[] deletes =
                    {
                        "DELETE FROM booking_reserved_seats WHERE reservation_id = @id",
                        "DELETE FROM booking_passengers WHERE reservation_id = @id",
                        "DELETE FROM bookings WHERE reservation_id = @id"
                    };
                    foreach (string sql in deletes)
                    {
                        using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@id", reservationId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                }
            }
            RefreshFromDb();
        }

        public static int CountReservationsForFlight(int flightId)
        {
            RefreshFromDb();
            return Bookings.Count(b =>
                (b.Flight != null && b.Flight.FlightId == flightId) ||
                (b.ReturnFlight != null && b.ReturnFlight.FlightId == flightId));
        }

        public static void DeleteFlightFromDb(int flightId)
        {
            using (NpgsqlConnection conn = DbConfig.GetConnection())
            {
                conn.Open();
                using (NpgsqlTransaction tx = conn.BeginTransaction())
                {
                    const string tied = "SELECT reservation_id FROM bookings WHERE flight_id = @id OR return_flight_id = @id";
                    string[] steps =
                    {
                        "DELETE FROM booking_reserved_seats WHERE reservation_id IN (" + tied + ")",
                        "DELETE FROM booking_passengers WHERE reservation_id IN (" + tied + ")",
                        "DELETE FROM bookings WHERE flight_id = @id OR return_flight_id = @id",
                        "DELETE FROM booking_reserved_seats WHERE seat_id IN (SELECT seat_id FROM flight_seats WHERE flight_id = @id)",
                        "UPDATE booking_passengers SET seat_id = NULL WHERE seat_id IN (SELECT seat_id FROM flight_seats WHERE flight_id = @id)",
                        "DELETE FROM flight_seats WHERE flight_id = @id",
                        "DELETE FROM flights WHERE flight_id = @id"
                    };
                    foreach (string sql in steps)
                    {
                        using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@id", flightId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                }
            }
            RefreshFromDb();
        }

        public static void SaveFlightSeatsToDb(int flightId, IEnumerable<SeatInfo> seats)
        {
            if (seats == null) return;
            using (NpgsqlConnection conn = DbConfig.GetConnection())
            {
                conn.Open();
                foreach (SeatInfo s in seats)
                {
                    SaveSeatInternal(conn, flightId, s);
                }
            }
            RefreshFromDb();
        }

        public static void SaveBookingToDb(BookingInfo b)
        {
            if (b == null) return;
            using (NpgsqlConnection conn = DbConfig.GetConnection())
            {
                conn.Open();
                using (NpgsqlTransaction tx = conn.BeginTransaction())
                {
                    UpsertBookingInternal(conn, tx, b);
                    tx.Commit();
                }
            }
            RefreshFromDb();
        }

        private static void SaveFlightInternal(NpgsqlConnection conn, FlightInfo f)
        {
            const string sql = @"INSERT INTO flights
                (flight_number, airline, origin_code, destination_code, departure_time, arrival_time, base_fare, aircraft, status)
                VALUES (@flight_number, @airline, @origin_code, @destination_code, @departure_time, @arrival_time, @base_fare, @aircraft, @status)
                ON CONFLICT (flight_number) DO UPDATE SET
                    airline = EXCLUDED.airline,
                    origin_code = EXCLUDED.origin_code,
                    destination_code = EXCLUDED.destination_code,
                    departure_time = EXCLUDED.departure_time,
                    arrival_time = EXCLUDED.arrival_time,
                    base_fare = EXCLUDED.base_fare,
                    aircraft = EXCLUDED.aircraft,
                    status = EXCLUDED.status
                RETURNING flight_id";

            int dbFlightId;
            using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@flight_number", f.FlightNumber);
                cmd.Parameters.AddWithValue("@airline", f.Airline);
                cmd.Parameters.AddWithValue("@origin_code", f.Origin.Code);
                cmd.Parameters.AddWithValue("@destination_code", f.Destination.Code);
                cmd.Parameters.AddWithValue("@departure_time", f.Departure);
                cmd.Parameters.AddWithValue("@arrival_time", f.Arrival);
                cmd.Parameters.AddWithValue("@base_fare", f.BaseFare);
                cmd.Parameters.AddWithValue("@aircraft", f.Aircraft);
                cmd.Parameters.AddWithValue("@status", f.Status);
                dbFlightId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            f.FlightId = dbFlightId;
            List<SeatInfo> seatsToSave = (f.Seats != null && f.Seats.Count > 0) ? f.Seats : BuildSeats(dbFlightId);
            foreach (SeatInfo s in seatsToSave)
            {
                SaveSeatInternal(conn, dbFlightId, s);
            }
        }

        private static void SaveSeatInternal(NpgsqlConnection conn, int flightId, SeatInfo s)
        {
            const string sql = @"INSERT INTO flight_seats
                (flight_id, seat_number, seat_class, extra_fee, seat_row, seat_col, seat_status, locked_until, locked_by)
                VALUES (@flight_id, @seat_number, @seat_class, @extra_fee, @seat_row, @seat_col, @seat_status, @locked_until, @locked_by)
                ON CONFLICT (flight_id, seat_number) DO UPDATE SET
                    seat_class = EXCLUDED.seat_class,
                    extra_fee = EXCLUDED.extra_fee,
                    seat_row = EXCLUDED.seat_row,
                    seat_col = EXCLUDED.seat_col,
                    seat_status = EXCLUDED.seat_status,
                    locked_until = EXCLUDED.locked_until,
                    locked_by = EXCLUDED.locked_by
                RETURNING seat_id";

            using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@flight_id", flightId);
                cmd.Parameters.AddWithValue("@seat_number", s.SeatNumber);
                cmd.Parameters.AddWithValue("@seat_class", s.SeatClass);
                cmd.Parameters.AddWithValue("@extra_fee", s.ExtraFee);
                cmd.Parameters.AddWithValue("@seat_row", s.Row);
                cmd.Parameters.AddWithValue("@seat_col", s.Col);
                cmd.Parameters.AddWithValue("@seat_status", s.SeatStatus);
                cmd.Parameters.AddWithValue("@locked_until", s.LockedUntil.HasValue ? (object)s.LockedUntil.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@locked_by", string.IsNullOrWhiteSpace(s.LockedBy) ? (object)DBNull.Value : s.LockedBy);
                s.SeatId = Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static void UpsertBookingInternal(NpgsqlConnection conn, NpgsqlTransaction tx, BookingInfo b)
        {
            EnsureClientExistsForBooking(conn, tx, b.Username);

            const string sql = @"INSERT INTO bookings
                (pnr_code, booking_date, review_deadline, reservation_status, ticket_status, rejection_reason,
                 approved_by, approved_at, username, flight_id, return_flight_id, is_round_trip,
                 base_amount, seat_upgrade_fees, child_discount, senior_discount, pwd_discount,
                 taxes, fees, promo_discount, total_amount, payment_method, payment_reference,
                 payment_status, receipt_number, receipt_pdf_path, paid_at)
                VALUES
                (@pnr_code, @booking_date, @review_deadline, @reservation_status, @ticket_status, @rejection_reason,
                 @approved_by, @approved_at, @username, @flight_id, @return_flight_id, @is_round_trip,
                 @base_amount, @seat_upgrade_fees, @child_discount, @senior_discount, @pwd_discount,
                 @taxes, @fees, @promo_discount, @total_amount, @payment_method, @payment_reference,
                 @payment_status, @receipt_number, @receipt_pdf_path, @paid_at)
                ON CONFLICT (pnr_code) DO UPDATE SET
                    reservation_status = EXCLUDED.reservation_status,
                    ticket_status = EXCLUDED.ticket_status,
                    rejection_reason = EXCLUDED.rejection_reason,
                    approved_by = EXCLUDED.approved_by,
                    approved_at = EXCLUDED.approved_at,
                    payment_status = EXCLUDED.payment_status,
                    receipt_pdf_path = EXCLUDED.receipt_pdf_path,
                    paid_at = EXCLUDED.paid_at
                RETURNING reservation_id";

            int resId;
            using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("@pnr_code", b.PnrCode);
                cmd.Parameters.AddWithValue("@booking_date", b.BookingDate);
                cmd.Parameters.AddWithValue("@review_deadline", b.ReviewDeadline);
                cmd.Parameters.AddWithValue("@reservation_status", b.ReservationStatus);
                cmd.Parameters.AddWithValue("@ticket_status", b.TicketStatus);
                cmd.Parameters.AddWithValue("@rejection_reason", string.IsNullOrWhiteSpace(b.RejectionReason) ? (object)DBNull.Value : b.RejectionReason);
                cmd.Parameters.AddWithValue("@approved_by", string.IsNullOrWhiteSpace(b.ApprovedBy) ? (object)DBNull.Value : b.ApprovedBy);
                cmd.Parameters.AddWithValue("@approved_at", b.ApprovedAt.HasValue ? (object)b.ApprovedAt.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@username", b.Username);
                cmd.Parameters.AddWithValue("@flight_id", b.Flight.FlightId);
                cmd.Parameters.AddWithValue("@return_flight_id", b.ReturnFlight != null ? (object)b.ReturnFlight.FlightId : DBNull.Value);
                cmd.Parameters.AddWithValue("@is_round_trip", b.IsRoundTrip);
                cmd.Parameters.AddWithValue("@base_amount", b.Fare.BaseAmount);
                cmd.Parameters.AddWithValue("@seat_upgrade_fees", b.Fare.SeatUpgradeFees);
                cmd.Parameters.AddWithValue("@child_discount", b.Fare.ChildDiscount);
                cmd.Parameters.AddWithValue("@senior_discount", b.Fare.SeniorDiscount);
                cmd.Parameters.AddWithValue("@pwd_discount", b.Fare.PwdDiscount);
                cmd.Parameters.AddWithValue("@taxes", b.Fare.Taxes);
                cmd.Parameters.AddWithValue("@fees", b.Fare.Fees);
                cmd.Parameters.AddWithValue("@promo_discount", b.Fare.PromoDiscount);
                cmd.Parameters.AddWithValue("@total_amount", b.Fare.Total);
                cmd.Parameters.AddWithValue("@payment_method", b.PaymentMethod);
                cmd.Parameters.AddWithValue("@payment_reference", b.PaymentReference);
                cmd.Parameters.AddWithValue("@payment_status", b.PaymentStatus);
                cmd.Parameters.AddWithValue("@receipt_number", b.ReceiptNumber);
                cmd.Parameters.AddWithValue("@receipt_pdf_path", string.IsNullOrWhiteSpace(b.ReceiptPdfPath) ? (object)DBNull.Value : b.ReceiptPdfPath);
                cmd.Parameters.AddWithValue("@paid_at", b.PaidAt);
                resId = Convert.ToInt32(cmd.ExecuteScalar());
            }
            b.ReservationId = resId;

            const string delPax = "DELETE FROM booking_passengers WHERE reservation_id = @rid";
            using (NpgsqlCommand cmd = new NpgsqlCommand(delPax, conn, tx))
            {
                cmd.Parameters.AddWithValue("@rid", resId);
                cmd.ExecuteNonQuery();
            }

            foreach (PassengerInfo p in b.Passengers)
            {
                const string insPax = @"INSERT INTO booking_passengers
                    (reservation_id, passenger_type, first_name, middle_name, last_name, date_of_birth,
                     gender, nationality, document_type, document_number, is_senior_citizen, senior_id_number,
                     is_pwd, pwd_id_number, seat_id, ticket_number, ticket_pdf_path,
                     applied_discount_amount, applied_discount_label)
                    VALUES
                    (@rid, @ptype, @fname, @mname, @lname, @dob,
                     @gender, @nat, @doctype, @docnum, @issenior, @seniorid,
                     @ispwd, @pwdid, @seatid, @tktnum, @tktpdf,
                     @discamt, @disclabel)";

                using (NpgsqlCommand cmd = new NpgsqlCommand(insPax, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@rid", resId);
                    cmd.Parameters.AddWithValue("@ptype", p.PassengerType ?? "Adult");
                    cmd.Parameters.AddWithValue("@fname", p.FirstName ?? "");
                    cmd.Parameters.AddWithValue("@mname", string.IsNullOrWhiteSpace(p.MiddleName) ? (object)DBNull.Value : p.MiddleName);
                    cmd.Parameters.AddWithValue("@lname", p.LastName ?? "");
                    cmd.Parameters.AddWithValue("@dob", p.DateOfBirth);
                    cmd.Parameters.AddWithValue("@gender", p.Gender ?? "Other");
                    cmd.Parameters.AddWithValue("@nat", p.Nationality ?? "Filipino");
                    cmd.Parameters.AddWithValue("@doctype", p.DocumentType ?? "Passport");
                    cmd.Parameters.AddWithValue("@docnum", p.DocumentNumber ?? "");
                    cmd.Parameters.AddWithValue("@issenior", p.IsSeniorCitizen);
                    cmd.Parameters.AddWithValue("@seniorid", string.IsNullOrWhiteSpace(p.SeniorIdNumber) ? (object)DBNull.Value : p.SeniorIdNumber);
                    cmd.Parameters.AddWithValue("@ispwd", p.IsPwd);
                    cmd.Parameters.AddWithValue("@pwdid", string.IsNullOrWhiteSpace(p.PwdIdNumber) ? (object)DBNull.Value : p.PwdIdNumber);
                    cmd.Parameters.AddWithValue("@seatid", p.AssignedSeat != null && p.AssignedSeat.SeatId > 0 ? (object)p.AssignedSeat.SeatId : DBNull.Value);
                    cmd.Parameters.AddWithValue("@tktnum", string.IsNullOrWhiteSpace(p.TicketNumber) ? (object)DBNull.Value : p.TicketNumber);
                    cmd.Parameters.AddWithValue("@tktpdf", string.IsNullOrWhiteSpace(p.TicketPdfPath) ? (object)DBNull.Value : p.TicketPdfPath);
                    cmd.Parameters.AddWithValue("@discamt", p.AppliedDiscountAmount);
                    cmd.Parameters.AddWithValue("@disclabel", p.AppliedDiscountLabel ?? "None");
                    cmd.ExecuteNonQuery();
                }
            }

            const string delResSeats = "DELETE FROM booking_reserved_seats WHERE reservation_id = @rid";
            using (NpgsqlCommand cmd = new NpgsqlCommand(delResSeats, conn, tx))
            {
                cmd.Parameters.AddWithValue("@rid", resId);
                cmd.ExecuteNonQuery();
            }

            foreach (SeatInfo s in b.ReservedSeats)
            {
                if (s.SeatId <= 0) continue;
                const string insSeat = @"INSERT INTO booking_reserved_seats (reservation_id, seat_id)
                    VALUES (@rid, @sid) ON CONFLICT (reservation_id, seat_id) DO NOTHING";
                using (NpgsqlCommand cmd = new NpgsqlCommand(insSeat, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@rid", resId);
                    cmd.Parameters.AddWithValue("@sid", s.SeatId);
                    cmd.ExecuteNonQuery();
                }

                const string updSeat = @"UPDATE flight_seats SET seat_status = @status, locked_until = NULL, locked_by = NULL
                    WHERE seat_id = @sid";
                using (NpgsqlCommand cmd = new NpgsqlCommand(updSeat, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@status", s.SeatStatus ?? "Booked");
                    cmd.Parameters.AddWithValue("@sid", s.SeatId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void EnsureClientExistsForBooking(NpgsqlConnection conn, NpgsqlTransaction tx, string username)
        {
            const string chk = "SELECT 1 FROM clients WHERE username = @u LIMIT 1";
            using (NpgsqlCommand cmd = new NpgsqlCommand(chk, conn, tx))
            {
                cmd.Parameters.AddWithValue("@u", username);
                if (cmd.ExecuteScalar() != null) return;
            }

            UserProfileInfo p = GetProfile(username);
            const string ins = @"INSERT INTO clients
                (first_name, middle_name, last_name, username, email, contact_number, password, role,
                 gender, nationality, document_type, document_number, date_of_birth)
                VALUES
                (@fn, @mn, @ln, @u, @em, @ph, '1234', 'client',
                 @g, @nat, @dt, @dn, @dob)
                ON CONFLICT (username) DO NOTHING";
            using (NpgsqlCommand cmd = new NpgsqlCommand(ins, conn, tx))
            {
                cmd.Parameters.AddWithValue("@fn", p.FirstName ?? "Passenger");
                cmd.Parameters.AddWithValue("@mn", string.IsNullOrWhiteSpace(p.MiddleName) ? (object)DBNull.Value : p.MiddleName);
                cmd.Parameters.AddWithValue("@ln", p.LastName ?? "User");
                cmd.Parameters.AddWithValue("@u", username);
                cmd.Parameters.AddWithValue("@em", (p.Email ?? (username + "@aeroease.ph")));
                cmd.Parameters.AddWithValue("@ph", string.IsNullOrWhiteSpace(p.Phone) ? (object)DBNull.Value : p.Phone);
                cmd.Parameters.AddWithValue("@g", string.IsNullOrWhiteSpace(p.Gender) ? (object)DBNull.Value : p.Gender);
                cmd.Parameters.AddWithValue("@nat", p.Nationality ?? "Filipino");
                cmd.Parameters.AddWithValue("@dt", p.DocumentType ?? "Passport");
                cmd.Parameters.AddWithValue("@dn", string.IsNullOrWhiteSpace(p.DocumentNumber) ? (object)DBNull.Value : p.DocumentNumber);
                cmd.Parameters.AddWithValue("@dob", p.DateOfBirth);
                cmd.ExecuteNonQuery();
            }
        }

        private static void SeedDefaultsIfEmpty()
        {
            try
            {
                using (NpgsqlConnection conn = DbConfig.GetConnection())
                {
                    conn.Open();

                    int airportCount;
                    using (NpgsqlCommand cmd = new NpgsqlCommand("SELECT COUNT(*) FROM airports", conn))
                        airportCount = Convert.ToInt32(cmd.ExecuteScalar());

                    if (airportCount == 0)
                    {
                        AirportInfo[] defaultAirports =
                        {
                            new AirportInfo { Code = "MNL", City = "Manila",    Name = "Ninoy Aquino Intl" },
                            new AirportInfo { Code = "MPH", City = "Boracay",   Name = "Godofredo P. Ramos (Caticlan)" },
                            new AirportInfo { Code = "CEB", City = "Cebu",      Name = "Mactan-Cebu Intl" },
                            new AirportInfo { Code = "DVO", City = "Davao",     Name = "Francisco Bangoy Intl" },
                            new AirportInfo { Code = "ILO", City = "Iloilo",    Name = "Iloilo Intl" },
                            new AirportInfo { Code = "TPE", City = "Taipei",    Name = "Taoyuan Intl" },
                            new AirportInfo { Code = "SIN", City = "Singapore", Name = "Changi" },
                            new AirportInfo { Code = "HKG", City = "Hong Kong", Name = "Hong Kong Intl" }
                        };

                        foreach (AirportInfo a in defaultAirports)
                        {
                            using (NpgsqlCommand cmd = new NpgsqlCommand(
                                "INSERT INTO airports (airport_code, city, airport_name) VALUES (@c, @ci, @n) ON CONFLICT (airport_code) DO NOTHING", conn))
                            {
                                cmd.Parameters.AddWithValue("@c", a.Code);
                                cmd.Parameters.AddWithValue("@ci", a.City);
                                cmd.Parameters.AddWithValue("@n", a.Name);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }

                    int flightCount;
                    using (NpgsqlCommand cmd = new NpgsqlCommand("SELECT COUNT(*) FROM flights", conn))
                        flightCount = Convert.ToInt32(cmd.ExecuteScalar());

                    if (flightCount == 0)
                    {
                        object[][] seed =
                        {
                            new object[] { "MNL", "MPH", 1, 7,  65,  2450m,  "Airbus A320" },
                            new object[] { "MNL", "MPH", 2, 11, 65,  2650m,  "Airbus A320" },
                            new object[] { "MPH", "MNL", 3, 15, 65,  2500m,  "Airbus A320" },
                            new object[] { "MNL", "CEB", 1, 6,  80,  2500m,  "Airbus A320" },
                            new object[] { "MNL", "CEB", 2, 14, 80,  2300m,  "Airbus A320" },
                            new object[] { "CEB", "MNL", 2, 9,  80,  2400m,  "Airbus A320" },
                            new object[] { "MNL", "DVO", 1, 8,  120, 3200m,  "Airbus A321" },
                            new object[] { "MNL", "ILO", 3, 7,  70,  2100m,  "ATR 72" },
                            new object[] { "MNL", "TPE", 4, 10, 135, 7800m,  "Airbus A330" },
                            new object[] { "MNL", "SIN", 5, 13, 225, 9500m,  "Airbus A330" },
                            new object[] { "MNL", "HKG", 6, 16, 130, 8200m,  "Airbus A321" }
                        };

                        int idx = 1;
                        foreach (object[] s in seed)
                        {
                            DateTime dep = DateTime.Today.AddDays((int)s[2]).AddHours((int)s[3]);
                            FlightInfo f = new FlightInfo
                            {
                                FlightNumber = "AE" + (100 + idx * 7),
                                Airline = "AeroEase Airlines",
                                Origin = new AirportInfo { Code = (string)s[0] },
                                Destination = new AirportInfo { Code = (string)s[1] },
                                Departure = dep,
                                Arrival = dep.AddMinutes((int)s[4]),
                                BaseFare = (decimal)s[5],
                                Aircraft = (string)s[6],
                                Status = "Scheduled"
                            };
                            SaveFlightInternal(conn, f);
                            idx++;
                        }
                    }
                }
            }
            catch
            {
            }
        }

        public static void RefreshFromDb()
        {
            try
            {
                using (NpgsqlConnection conn = DbConfig.GetConnection())
                {
                    conn.Open();

                    Dictionary<string, AirportInfo> airportMap = new Dictionary<string, AirportInfo>(StringComparer.OrdinalIgnoreCase);
                    using (NpgsqlCommand cmd = new NpgsqlCommand("SELECT airport_code, city, airport_name FROM airports ORDER BY airport_code", conn))
                    using (NpgsqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            AirportInfo a = new AirportInfo
                            {
                                Code = r.GetString(0),
                                City = r.GetString(1),
                                Name = r.GetString(2)
                            };
                            airportMap[a.Code] = a;
                        }
                    }
                    Airports = airportMap.Values.OrderBy(a => a.Code).ToList();

                    Dictionary<int, FlightInfo> flightMap = new Dictionary<int, FlightInfo>();
                    Dictionary<int, SeatInfo> seatMap = new Dictionary<int, SeatInfo>();

                    const string flightSql = @"SELECT flight_id, flight_number, airline, origin_code, destination_code,
                        departure_time, arrival_time, base_fare, aircraft, status
                        FROM flights ORDER BY departure_time, flight_id";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(flightSql, conn))
                    using (NpgsqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int fid = r.GetInt32(0);
                            string origCode = r.GetString(3);
                            string destCode = r.GetString(4);

                            FlightInfo f = new FlightInfo
                            {
                                FlightId = fid,
                                FlightNumber = r.GetString(1),
                                Airline = r.GetString(2),
                                Origin = airportMap.ContainsKey(origCode) ? airportMap[origCode] : new AirportInfo { Code = origCode, City = origCode, Name = origCode },
                                Destination = airportMap.ContainsKey(destCode) ? airportMap[destCode] : new AirportInfo { Code = destCode, City = destCode, Name = destCode },
                                Departure = r.GetDateTime(5),
                                Arrival = r.GetDateTime(6),
                                BaseFare = r.GetDecimal(7),
                                Aircraft = r.GetString(8),
                                Status = r.GetString(9),
                                Seats = new List<SeatInfo>()
                            };
                            flightMap[fid] = f;
                        }
                    }

                    const string seatSql = @"SELECT seat_id, flight_id, seat_number, seat_class, extra_fee,
                        seat_row, seat_col, seat_status, locked_until, locked_by
                        FROM flight_seats ORDER BY flight_id, seat_row, seat_col";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(seatSql, conn))
                    using (NpgsqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int sid = r.GetInt32(0);
                            int fid = r.GetInt32(1);
                            SeatInfo s = new SeatInfo
                            {
                                SeatId = sid,
                                SeatNumber = r.GetString(2),
                                SeatClass = r.GetString(3),
                                ExtraFee = r.GetDecimal(4),
                                Row = r.GetInt32(5),
                                Col = r.GetInt32(6),
                                SeatStatus = r.GetString(7),
                                LockedUntil = r.IsDBNull(8) ? (DateTime?)null : r.GetDateTime(8),
                                LockedBy = r.IsDBNull(9) ? null : r.GetString(9)
                            };
                            seatMap[sid] = s;
                            if (flightMap.ContainsKey(fid))
                                flightMap[fid].Seats.Add(s);
                        }
                    }

                    Flights = flightMap.Values.OrderBy(f => f.Departure).ThenBy(f => f.FlightId).ToList();

                    List<BookingInfo> loadedBookings = new List<BookingInfo>();
                    Dictionary<int, BookingInfo> bookingById = new Dictionary<int, BookingInfo>();

                    const string bookingSql = @"SELECT reservation_id, pnr_code, booking_date, review_deadline,
                        reservation_status, ticket_status, rejection_reason, approved_by, approved_at,
                        username, flight_id, return_flight_id, is_round_trip,
                        base_amount, seat_upgrade_fees, child_discount, senior_discount, pwd_discount,
                        taxes, fees, promo_discount, total_amount, payment_method, payment_reference,
                        payment_status, receipt_number, receipt_pdf_path, paid_at
                        FROM bookings ORDER BY booking_date DESC, reservation_id DESC";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(bookingSql, conn))
                    using (NpgsqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int rid = r.GetInt32(0);
                            int fid = r.GetInt32(10);
                            int? rfid = r.IsDBNull(11) ? (int?)null : r.GetInt32(11);
                            decimal loadedTotal = r.GetDecimal(21);

                            BookingInfo b = new BookingInfo
                            {
                                ReservationId = rid,
                                PnrCode = r.GetString(1),
                                BookingDate = r.GetDateTime(2),
                                ReviewDeadline = r.GetDateTime(3),
                                ReservationStatus = r.GetString(4),
                                TicketStatus = r.GetString(5),
                                RejectionReason = r.IsDBNull(6) ? null : r.GetString(6),
                                ApprovedBy = r.IsDBNull(7) ? null : r.GetString(7),
                                ApprovedAt = r.IsDBNull(8) ? (DateTime?)null : r.GetDateTime(8),
                                Username = r.GetString(9),
                                Flight = flightMap.ContainsKey(fid) ? flightMap[fid] : null,
                                ReturnFlight = (rfid.HasValue && flightMap.ContainsKey(rfid.Value)) ? flightMap[rfid.Value] : null,
                                IsRoundTrip = r.GetBoolean(12),
                                ReservedSeats = new List<SeatInfo>(),
                                Passengers = new List<PassengerInfo>(),
                                Fare = new FareBreakdown
                                {
                                    BaseAmount = r.GetDecimal(13),
                                    SeatUpgradeFees = r.GetDecimal(14),
                                    ChildDiscount = r.GetDecimal(15),
                                    SeniorDiscount = r.GetDecimal(16),
                                    PwdDiscount = r.GetDecimal(17),
                                    Taxes = r.GetDecimal(18),
                                    Fees = r.GetDecimal(19),
                                    PromoDiscount = r.GetDecimal(20)
                                },
                                AmountPaid = loadedTotal,
                                Change = 0m,
                                PaymentMethod = r.GetString(22),
                                PaymentReference = r.GetString(23),
                                PaymentStatus = r.GetString(24),
                                ReceiptNumber = r.GetString(25),
                                ReceiptPdfPath = r.IsDBNull(26) ? null : r.GetString(26),
                                PaidAt = r.GetDateTime(27)
                            };

                            loadedBookings.Add(b);
                            bookingById[rid] = b;
                        }
                    }

                    const string paxSql = @"SELECT reservation_id, passenger_type, first_name, middle_name, last_name,
                        date_of_birth, gender, nationality, document_type, document_number,
                        is_senior_citizen, senior_id_number, is_pwd, pwd_id_number,
                        seat_id, ticket_number, ticket_pdf_path, applied_discount_amount, applied_discount_label
                        FROM booking_passengers ORDER BY passenger_id";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(paxSql, conn))
                    using (NpgsqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int rid = r.GetInt32(0);
                            if (!bookingById.ContainsKey(rid)) continue;
                            int? sid = r.IsDBNull(14) ? (int?)null : r.GetInt32(14);

                            PassengerInfo p = new PassengerInfo
                            {
                                PassengerType = r.GetString(1),
                                FirstName = r.GetString(2),
                                MiddleName = r.IsDBNull(3) ? "" : r.GetString(3),
                                LastName = r.GetString(4),
                                DateOfBirth = r.GetDateTime(5),
                                Gender = r.GetString(6),
                                Nationality = r.GetString(7),
                                DocumentType = r.GetString(8),
                                DocumentNumber = r.GetString(9),
                                IsSeniorCitizen = r.GetBoolean(10),
                                SeniorIdNumber = r.IsDBNull(11) ? null : r.GetString(11),
                                IsPwd = r.GetBoolean(12),
                                PwdIdNumber = r.IsDBNull(13) ? null : r.GetString(13),
                                AssignedSeat = (sid.HasValue && seatMap.ContainsKey(sid.Value)) ? seatMap[sid.Value] : null,
                                TicketNumber = r.IsDBNull(15) ? null : r.GetString(15),
                                TicketPdfPath = r.IsDBNull(16) ? null : r.GetString(16),
                                AppliedDiscountAmount = r.GetDecimal(17),
                                AppliedDiscountLabel = r.GetString(18)
                            };
                            bookingById[rid].Passengers.Add(p);
                        }
                    }

                    const string resSeatSql = "SELECT reservation_id, seat_id FROM booking_reserved_seats ORDER BY id";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(resSeatSql, conn))
                    using (NpgsqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int rid = r.GetInt32(0);
                            int sid = r.GetInt32(1);
                            if (bookingById.ContainsKey(rid) && seatMap.ContainsKey(sid))
                                bookingById[rid].ReservedSeats.Add(seatMap[sid]);
                        }
                    }

                    Bookings = loadedBookings;
                }
            }
            catch
            {
            }
        }

        public static string FormatIdAutoDash(string docType, string rawInput)
        {
            string upper = (rawInput ?? "").ToUpperInvariant();

            if (docType == "National ID")
            {
                string digits = new string(upper.Where(char.IsDigit).Take(16).ToArray());
                List<string> parts = new List<string>();
                for (int i = 0; i < digits.Length; i += 4)
                    parts.Add(digits.Substring(i, Math.Min(4, digits.Length - i)));
                return string.Join("-", parts.ToArray());
            }

            if (docType == "Driver's License")
            {
                string clean = new string(upper.Where(char.IsLetterOrDigit).Take(9).ToArray());
                string letter = new string(clean.Where(char.IsLetter).Take(1).ToArray());
                string digits = new string(clean.Where(char.IsDigit).Take(8).ToArray());
                string combined = letter + digits;

                if (combined.Length <= 3) return combined;
                if (combined.Length <= 5) return combined.Substring(0, 3) + "-" + combined.Substring(3);
                return combined.Substring(0, 3) + "-" + combined.Substring(3, 2) + "-" + combined.Substring(5);
            }

            if (docType == "School ID")
            {
                string clean = new string(upper.Where(char.IsLetterOrDigit).Take(13).ToArray());
                if (clean.Length <= 4) return clean;
                if (clean.Length <= 9) return clean.Substring(0, 4) + "-" + clean.Substring(4);
                if (clean.Length <= 11) return clean.Substring(0, 4) + "-" + clean.Substring(4, 5) + "-" + clean.Substring(9);
                return clean.Substring(0, 4) + "-" + clean.Substring(4, 5) + "-" + clean.Substring(9, 2) + "-" + clean.Substring(11);
            }

            if (docType == "Birth Cert")
            {
                string digits = new string(upper.Where(char.IsDigit).Take(13).ToArray());
                if (digits.Length <= 4) return digits;
                if (digits.Length <= 10) return digits.Substring(0, 4) + "-" + digits.Substring(4);
                return digits.Substring(0, 4) + "-" + digits.Substring(4, 6) + "-" + digits.Substring(10);
            }

            if (docType == "Passport")
            {
                string digits = new string(upper.Where(char.IsDigit).Take(7).ToArray());
                return digits.Length == 0 ? "" : "P" + digits;
            }

            if (docType == "Senior Citizen ID")
            {
                string digits = new string(upper.Where(char.IsDigit).Take(6).ToArray());
                return digits.Length == 0 ? "" : "SC-" + digits;
            }

            if (docType == "PWD ID")
            {
                string digits = new string(upper.Where(char.IsDigit).Take(16).ToArray());
                if (digits.Length <= 2) return digits;
                if (digits.Length <= 6) return digits.Substring(0, 2) + "-" + digits.Substring(2);
                if (digits.Length <= 9) return digits.Substring(0, 2) + "-" + digits.Substring(2, 4) + "-" + digits.Substring(6);
                return digits.Substring(0, 2) + "-" + digits.Substring(2, 4) + "-" + digits.Substring(6, 3) + "-" + digits.Substring(9);
            }

            return new string(upper.Where(c => char.IsLetterOrDigit(c) || c == '-').Take(18).ToArray());
        }

        public static bool ValidateIdFormat(string docType, string value, out string formatHint)
        {
            string v = FormatIdAutoDash(docType, value).Trim().ToUpperInvariant();
            if (docType == "Passport")
            {
                formatHint = "Format: P1234567 (enter 7 digits)";
                return Regex.IsMatch(v, @"^P\d{7}$");
            }
            if (docType == "National ID")
            {
                formatHint = "Format: 1234-5678-9012-3456 (16 digits)";
                return Regex.IsMatch(v, @"^\d{4}-\d{4}-\d{4}-\d{4}$");
            }
            if (docType == "Driver's License")
            {
                formatHint = "Format: N01-23-456789 (letter + 8 digits)";
                return Regex.IsMatch(v, @"^[A-Z]\d{2}-\d{2}-\d{6}$");
            }
            if (docType == "School ID")
            {
                formatHint = "Format: 2024-01234-TG-0";
                return Regex.IsMatch(v, @"^[A-Z0-9]{4}(-[A-Z0-9]{1,5}){1,3}$");
            }
            if (docType == "Birth Cert")
            {
                formatHint = "Format: 2006-123456-001 (13 digits)";
                return Regex.IsMatch(v, @"^\d{4}-\d{6}-\d{3}$");
            }
            if (docType == "Senior Citizen ID")
            {
                formatHint = "Format: SC-123456 (6 digits)";
                return Regex.IsMatch(v, @"^SC-\d{6}$");
            }
            if (docType == "PWD ID")
            {
                formatHint = "Format: 04-3428-001-0001234 (16 digits)";
                return Regex.IsMatch(v, @"^\d{2}-\d{4}-\d{3}-\d{7}$");
            }

            formatHint = "Enter at least 6 characters";
            return v.Length >= 6;
        }

        public static string ClassifyPassengerAge(DateTime dob)
        {
            int age = CalculateAge(dob);
            if (age <= 3) return "Infant (1-3)";
            if (age <= 11) return "Child (4-11)";
            return "Adult";
        }

        public static int CalculateAge(DateTime dob)
        {
            DateTime today = DateTime.Today;
            int age = today.Year - dob.Year;
            if (dob.Date > today.AddYears(-age)) age--;
            return Math.Max(0, age);
        }

        public static UserProfileInfo GetProfile(string username)
        {
            try
            {
                using (NpgsqlConnection conn = DbConfig.GetConnection())
                {
                    conn.Open();
                    const string sql = @"SELECT username, first_name, middle_name, last_name, email, contact_number,
                        gender, nationality, document_type, document_number, date_of_birth
                        FROM clients WHERE username = @u LIMIT 1";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@u", username);
                        using (NpgsqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                string rawPhone = r.IsDBNull(5) ? "" : r.GetString(5);
                                string digitsPhone = rawPhone.StartsWith("+639") ? rawPhone.Substring(4) : rawPhone;
                                UserProfileInfo loaded = new UserProfileInfo
                                {
                                    Username = r.GetString(0),
                                    FirstName = r.GetString(1),
                                    MiddleName = r.IsDBNull(2) ? "" : r.GetString(2),
                                    LastName = r.GetString(3),
                                    Email = r.GetString(4),
                                    Phone = digitsPhone,
                                    Gender = r.IsDBNull(6) ? "Male" : r.GetString(6),
                                    Nationality = r.IsDBNull(7) ? "Filipino" : r.GetString(7),
                                    DocumentType = r.IsDBNull(8) ? "Passport" : r.GetString(8),
                                    DocumentNumber = r.IsDBNull(9) ? "" : r.GetString(9),
                                    DateOfBirth = r.IsDBNull(10) ? DateTime.Today.AddYears(-24) : r.GetDateTime(10)
                                };
                                profiles[username] = loaded;
                                return loaded;
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            UserProfileInfo p;
            if (!profiles.TryGetValue(username, out p))
            {
                p = new UserProfileInfo
                {
                    Username = username,
                    FirstName = "",
                    MiddleName = "",
                    LastName = "",
                    Email = "",
                    Phone = "",
                    Gender = "Male",
                    Nationality = "Filipino",
                    DocumentType = "Passport",
                    DocumentNumber = "",
                    DateOfBirth = DateTime.Today.AddYears(-24)
                };
                profiles[username] = p;
            }
            return p;
        }

        public static void SaveProfileToDb(UserProfileInfo p)
        {
            if (p == null) return;
            profiles[p.Username] = p;

            using (NpgsqlConnection conn = DbConfig.GetConnection())
            {
                conn.Open();
                string formattedPhone = string.IsNullOrWhiteSpace(p.Phone) ? null : "+639" + new string(p.Phone.Where(char.IsDigit).ToArray());
                const string sql = @"UPDATE clients SET
                    first_name = @fn,
                    middle_name = @mn,
                    last_name = @ln,
                    email = @em,
                    contact_number = @ph,
                    gender = @g,
                    nationality = @nat,
                    document_type = @dt,
                    document_number = @dn,
                    date_of_birth = @dob
                    WHERE username = @u";

                using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@fn", p.FirstName ?? "");
                    cmd.Parameters.AddWithValue("@mn", string.IsNullOrWhiteSpace(p.MiddleName) ? (object)DBNull.Value : p.MiddleName);
                    cmd.Parameters.AddWithValue("@ln", p.LastName ?? "");
                    cmd.Parameters.AddWithValue("@em", p.Email ?? "");
                    cmd.Parameters.AddWithValue("@ph", formattedPhone == null ? (object)DBNull.Value : formattedPhone);
                    cmd.Parameters.AddWithValue("@g", string.IsNullOrWhiteSpace(p.Gender) ? (object)DBNull.Value : p.Gender);
                    cmd.Parameters.AddWithValue("@nat", p.Nationality ?? "Filipino");
                    cmd.Parameters.AddWithValue("@dt", p.DocumentType ?? "Passport");
                    cmd.Parameters.AddWithValue("@dn", string.IsNullOrWhiteSpace(p.DocumentNumber) ? (object)DBNull.Value : p.DocumentNumber);
                    cmd.Parameters.AddWithValue("@dob", p.DateOfBirth);
                    cmd.Parameters.AddWithValue("@u", p.Username);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static List<SeatInfo> BuildSeats(int flightId)
        {
            Random r = new Random(flightId * 37);
            List<SeatInfo> seats = new List<SeatInfo>();
            int seatId = flightId * 1000;
            string letters = "ABCDEF";

            for (int row = 1; row <= SeatRows; row++)
            {
                string seatClass;
                decimal fee;
                if (row <= 2)
                {
                    seatClass = "VIP";
                    fee = VipSeatFee;
                }
                else if (row <= 5)
                {
                    seatClass = "Preferred";
                    fee = PreferredSeatFee;
                }
                else
                {
                    seatClass = "Standard";
                    fee = StandardSeatFee;
                }

                for (int c = 0; c < SeatsPerRow; c++)
                {
                    seats.Add(new SeatInfo
                    {
                        SeatId = seatId++,
                        SeatNumber = row.ToString("D2") + letters[c],
                        SeatClass = seatClass,
                        ExtraFee = fee,
                        Row = row,
                        Col = c,
                        SeatStatus = r.Next(100) < 20 ? "Booked" : "Available"
                    });
                }
            }
            return seats;
        }

        public static List<FlightInfo> SearchFlights(AirportInfo origin, AirportInfo destination, DateTime? date)
        {
            RefreshFromDb();
            return Flights
                .Where(f => !string.Equals(f.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .Where(f => origin == null || f.Origin.Code == origin.Code)
                .Where(f => destination == null || f.Destination.Code == destination.Code)
                .Where(f => !date.HasValue || f.Departure.Date == date.Value.Date)
                .OrderBy(f => f.Departure)
                .ToList();
        }

        public static bool TryLockSeat(SeatInfo seat, string user)
        {
            bool expired = seat.SeatStatus == "Locked" && seat.LockedUntil.HasValue && seat.LockedUntil.Value < DateTime.Now;
            if (seat.SeatStatus == "Available" || expired || (seat.SeatStatus == "Locked" && seat.LockedBy == user))
            {
                seat.SeatStatus = "Locked";
                seat.LockedBy = user;
                seat.LockedUntil = DateTime.Now.AddMinutes(10);
                UpdateSeatLockInDb(seat);
                return true;
            }
            return false;
        }

        public static void UnlockSeat(SeatInfo seat)
        {
            if (seat != null && seat.SeatStatus == "Locked")
            {
                seat.SeatStatus = "Available";
                seat.LockedBy = null;
                seat.LockedUntil = null;
                UpdateSeatLockInDb(seat);
            }
        }

        public static void UnlockSeats(IEnumerable<SeatInfo> seats)
        {
            if (seats == null) return;
            foreach (SeatInfo s in seats) UnlockSeat(s);
        }

        private static void UpdateSeatLockInDb(SeatInfo seat)
        {
            if (seat == null || seat.SeatId <= 0) return;
            try
            {
                using (NpgsqlConnection conn = DbConfig.GetConnection())
                {
                    conn.Open();
                    const string sql = @"UPDATE flight_seats
                        SET seat_status = @st, locked_until = @lu, locked_by = @lb
                        WHERE seat_id = @id";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@st", seat.SeatStatus);
                        cmd.Parameters.AddWithValue("@lu", seat.LockedUntil.HasValue ? (object)seat.LockedUntil.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@lb", string.IsNullOrWhiteSpace(seat.LockedBy) ? (object)DBNull.Value : seat.LockedBy);
                        cmd.Parameters.AddWithValue("@id", seat.SeatId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch
            {
            }
        }

        public static FareBreakdown CalculateDetailedFare(FlightInfo flight, FlightInfo returnFlight,
            List<SeatInfo> reservedSeats, List<PassengerInfo> passengers, string promo)
        {
            if (flight == null || passengers == null || passengers.Count == 0)
                return new FareBreakdown();

            int tripMultiplier = (returnFlight != null) ? 2 : 1;
            decimal unitRate = flight.BaseFare + (returnFlight != null ? returnFlight.BaseFare : 0m);

            decimal baseAmount = 0m;
            decimal childDiscount = 0m;
            decimal seniorDiscount = 0m;
            decimal pwdDiscount = 0m;

            foreach (PassengerInfo p in passengers)
            {
                int age = CalculateAge(p.DateOfBirth);
                bool isFreeInfant = age <= 3;
                bool isChild = age >= 4 && age <= 11;

                decimal paxBase = isFreeInfant ? 0m : unitRate;
                baseAmount += paxBase;

                decimal paxDiscount = 0m;
                p.AppliedDiscountAmount = 0m;
                p.AppliedDiscountLabel = "None";

                if (!isFreeInfant)
                {
                    if (isChild)
                    {
                        paxDiscount = Math.Round(unitRate * ChildDiscountRate, 2);
                        childDiscount += paxDiscount;
                        p.AppliedDiscountLabel = "Child Discount (" + (ChildDiscountRate * 100).ToString("0") + "%)";
                    }
                    else if (p.IsSeniorCitizen && !string.IsNullOrWhiteSpace(p.SeniorIdNumber))
                    {
                        paxDiscount = Math.Round(paxBase * SeniorDiscountRate, 2);
                        seniorDiscount += paxDiscount;
                        p.AppliedDiscountLabel = "Senior Citizen (" + (SeniorDiscountRate * 100).ToString("0") + "%)";
                    }
                    else if (p.IsPwd && !string.IsNullOrWhiteSpace(p.PwdIdNumber))
                    {
                        paxDiscount = Math.Round(paxBase * PwdDiscountRate, 2);
                        pwdDiscount += paxDiscount;
                        p.AppliedDiscountLabel = "PWD Discount (" + (PwdDiscountRate * 100).ToString("0") + "%)";
                    }
                }
                else
                {
                    p.AppliedDiscountLabel = "Infant (Ages 1-3 Free Base Fare)";
                }

                p.AppliedDiscountAmount = paxDiscount;
            }

            decimal seatUpgradeFees = 0m;
            if (reservedSeats != null)
            {
                seatUpgradeFees = reservedSeats.Sum(s => s.ExtraFee) * tripMultiplier;
            }

            decimal netBeforePromo = Math.Max(0m, baseAmount + seatUpgradeFees - childDiscount - seniorDiscount - pwdDiscount);
            decimal promoDiscount = string.Equals((promo ?? "").Trim(), PromoCode, StringComparison.OrdinalIgnoreCase)
                ? Math.Round(netBeforePromo * 0.10m, 2)
                : 0m;

            decimal netBase = Math.Max(0m, netBeforePromo - promoDiscount);
            decimal taxes = Math.Round(netBase * TaxRate, 2);
            decimal fees = ServiceFeePerPax * passengers.Count * tripMultiplier;

            return new FareBreakdown
            {
                BaseAmount = Math.Round(baseAmount, 2),
                SeatUpgradeFees = Math.Round(seatUpgradeFees, 2),
                ChildDiscount = Math.Round(childDiscount, 2),
                SeniorDiscount = Math.Round(seniorDiscount, 2),
                PwdDiscount = Math.Round(pwdDiscount, 2),
                Taxes = taxes,
                Fees = fees,
                PromoDiscount = promoDiscount
            };
        }

        public static bool ProcessPayment(string method, string reference, decimal amount, out string message)
        {
            if (amount < 0m)
            {
                message = "Invalid payment amount.";
                return false;
            }
            if (reference.Trim().StartsWith("FAIL", StringComparison.OrdinalIgnoreCase))
            {
                message = "Payment declined by the payment channel.";
                return false;
            }
            message = "Payment recorded and pending verification.";
            return true;
        }

        private static string GenerateUniqueReceiptNumber(DateTime stamp)
        {
            string dateTag = stamp.ToString("yyMMdd");
            string timeTag = stamp.ToString("HHmmssfff");
            int randSuffix = rng.Next(100, 999);
            return "RCP-" + dateTag + "-" + timeTag + randSuffix.ToString("D3");
        }

        public static BookingInfo SubmitReservationPendingApproval(string user, FlightInfo flight, FlightInfo returnFlight,
            List<SeatInfo> reservedSeats, List<PassengerInfo> passengers, FareBreakdown fare,
            string method, string reference, decimal amountPaid)
        {
            foreach (SeatInfo seat in reservedSeats)
            {
                seat.SeatStatus = "Booked";
                seat.LockedBy = null;
                seat.LockedUntil = null;
            }

            DateTime now = DateTime.Now;
            decimal totalFare = fare != null ? fare.Total : 0m;
            decimal paid = Math.Round(amountPaid, 2);
            decimal change = Math.Max(0m, Math.Round(paid - totalFare, 2));

            BookingInfo b = new BookingInfo
            {
                PnrCode = GeneratePnr(),
                BookingDate = now,
                ReviewDeadline = now.AddHours(24),
                ReservationStatus = "Pending Approval",
                TicketStatus = "Pending / Processing",
                Username = user,
                Flight = flight,
                ReturnFlight = returnFlight,
                IsRoundTrip = returnFlight != null,
                ReservedSeats = new List<SeatInfo>(reservedSeats),
                Passengers = new List<PassengerInfo>(passengers),
                Fare = fare,
                AmountPaid = paid,
                Change = change,
                PaymentMethod = method,
                PaymentReference = reference,
                PaymentStatus = "Pending Verification",
                ReceiptNumber = GenerateUniqueReceiptNumber(now),
                PaidAt = now
            };

            const int maxReceiptAttempts = 5;
            for (int attempt = 1; attempt <= maxReceiptAttempts; attempt++)
            {
                try
                {
                    b.ReceiptPdfPath = Receipt.GeneratePdf(b);
                    SaveBookingToDb(b);
                    return b;
                }
                catch (PostgresException ex) when (ex.SqlState == "23505" &&
                    ex.Message.IndexOf("bookings_receipt_number_key", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (attempt == maxReceiptAttempts)
                        throw;

                    b.ReceiptNumber = GenerateUniqueReceiptNumber(DateTime.Now);
                }
            }

            return b;
        }

        public static void ApproveReservationAndIssueTickets(BookingInfo b, string adminName)
        {
            if (b == null) return;

            b.ReservationStatus = "Approved";
            b.TicketStatus = "Ticket Issued";
            b.PaymentStatus = "Payment Verified";
            b.ApprovedBy = string.IsNullOrWhiteSpace(adminName) ? "Admin" : adminName;
            b.ApprovedAt = DateTime.Now;
            b.RejectionReason = null;

            string dateTag = DateTime.Now.ToString("yyMMdd");
            foreach (PassengerInfo p in b.Passengers)
            {
                if (string.IsNullOrWhiteSpace(p.TicketNumber))
                    p.TicketNumber = "TKT-" + dateTag + "-" + (nextTicketSeq++).ToString("D4");
            }

            Ticket.GenerateForBooking(b);

            SaveBookingToDb(b);
        }

        public static void RejectReservation(BookingInfo b, string reason)
        {
            if (b == null) return;

            b.ReservationStatus = "Rejected";
            b.TicketStatus = "Not Issued";
            b.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "Rejected by administrator." : reason.Trim();

            foreach (SeatInfo s in b.ReservedSeats)
            {
                s.SeatStatus = "Available";
                s.LockedBy = null;
                s.LockedUntil = null;
            }

            SaveBookingToDb(b);
        }

        public static void CancelReservation(BookingInfo b)
        {
            if (b == null) return;
            if (b.IsTicketReleased) return;
            if (string.Equals(b.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(b.ReservationStatus, "Rejected", StringComparison.OrdinalIgnoreCase))
                return;

            b.ReservationStatus = "Cancelled";
            b.TicketStatus = "Not Issued";
            b.RejectionReason = PassengerStore.PassengerCancelReason;

            foreach (SeatInfo s in b.ReservedSeats)
            {
                s.SeatStatus = "Available";
                s.LockedBy = null;
                s.LockedUntil = null;
            }

            SaveBookingToDb(b);
        }

        private static string GeneratePnr()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            string pnr;
            do
            {
                char[] buf = new char[6];
                for (int i = 0; i < buf.Length; i++) buf[i] = chars[rng.Next(chars.Length)];
                pnr = new string(buf);
            } while (Bookings.Any(x => x.PnrCode == pnr));
            return pnr;
        }

        public static List<BookingInfo> BookingsFor(string user)
        {
            RefreshFromDb();
            return Bookings.Where(b => string.Equals(b.Username, user, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(b => b.BookingDate)
                .ToList();
        }

        public static string Money(decimal value) { return "₱" + value.ToString("N2"); }
    }

    internal static class UiKit
    {
        public static readonly Color Navy = Color.FromArgb(13, 32, 68);
        public static readonly Color Gold = Color.FromArgb(217, 155, 38);
        public static readonly Color GoldBright = Color.FromArgb(250, 204, 21);
        public static readonly Color TextDark = Color.FromArgb(15, 23, 42);
        public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        public static readonly Color Bg = Color.FromArgb(244, 246, 250);
        public static readonly Color Border = Color.FromArgb(226, 232, 240);

        public static Label MakeLabel(string text, float size, FontStyle style, Color color, int x, int y)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", size, style),
                ForeColor = color,
                BackColor = Color.Transparent,
                AutoSize = true,
                UseMnemonic = false,
                Location = new Point(x, y)
            };
        }

        public static Button MakeButton(string text, int x, int y, int w, int h, bool primary)
        {
            Button b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = primary ? Navy : Color.White,
                ForeColor = primary ? Color.White : TextDark
            };
            b.FlatAppearance.BorderColor = primary ? Navy : Border;
            b.FlatAppearance.BorderSize = 1;
            return b;
        }

        public static void StyleInput(Control c)
        {
            c.Font = new Font("Segoe UI", 9.5F);
        }

        public static void StyleGrid(DataGridView g)
        {
            g.Font = new Font("Segoe UI", 9.5F);
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.ReadOnly = true;
            g.MultiSelect = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = Navy;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Navy;
            g.ColumnHeadersHeight = 36;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.RowTemplate.Height = 34;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(254, 243, 199);
            g.DefaultCellStyle.SelectionForeColor = TextDark;
            g.GridColor = Border;
        }
    }

    public class SearchFlightsTab : UserControl
    {
        public event Action<FlightInfo> ReserveRequested;

        private readonly ComboBox cboOrigin = new ComboBox();
        private readonly ComboBox cboDestination = new ComboBox();
        private readonly DateTimePicker dtpDate = new DateTimePicker();
        private readonly CheckBox chkDate = new CheckBox();
        private readonly DataGridView dgv = new DataGridView();
        private readonly Label lblDetails = new Label();
        private readonly Button btnReserve;

        public SearchFlightsTab()
        {
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            UiKit.StyleGrid(dgv);
            dgv.Dock = DockStyle.Fill;
            dgv.Columns.Add("flight", "Flight");
            dgv.Columns.Add("route", "Route");
            dgv.Columns.Add("cities", "Origin → Destination");
            dgv.Columns.Add("departure", "Departure");
            dgv.Columns.Add("arrival", "Arrival");
            dgv.Columns.Add("aircraft", "Aircraft");
            dgv.Columns.Add("fare", "Base Fare");
            dgv.Columns.Add("seats", "Seats Left");
            dgv.SelectionChanged += (s, e) => ShowDetails();

            Panel gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 0), BackColor = UiKit.Bg };
            gridHost.Controls.Add(dgv);

            Panel pnlDetails = new Panel { Dock = DockStyle.Bottom, Height = 132, BackColor = Color.White, Padding = new Padding(24, 12, 24, 12) };
            pnlDetails.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, 0, pnlDetails.Width, 0);
            };
            Label lblDetailsTitle = UiKit.MakeLabel("Flight Schedule & Fare Preview", 11F, FontStyle.Bold, UiKit.Navy, 24, 12);
            lblDetails.Font = new Font("Segoe UI", 9.5F);
            lblDetails.ForeColor = UiKit.TextMuted;
            lblDetails.Location = new Point(24, 40);
            lblDetails.Size = new Size(680, 78);
            lblDetails.Text = "Search and select a flight, then click \"Book Flight\" to start a reservation.";
            btnReserve = UiKit.MakeButton("Book Flight  →", 0, 42, 185, 44, true);
            btnReserve.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnReserve.Enabled = false;
            btnReserve.Click += (s, e) => RaiseReserve();
            pnlDetails.Resize += (s, e) => btnReserve.Left = pnlDetails.Width - btnReserve.Width - 24;
            pnlDetails.Controls.AddRange(new Control[] { lblDetailsTitle, lblDetails, btnReserve });

            Panel pnlFilter = new Panel { Dock = DockStyle.Top, Height = 104, BackColor = UiKit.Bg };

            pnlFilter.Controls.Add(UiKit.MakeLabel("From", 9F, FontStyle.Bold, UiKit.TextMuted, 24, 16));
            cboOrigin.Location = new Point(24, 38);
            cboOrigin.Width = 190;
            cboDestination.Location = new Point(230, 38);
            cboDestination.Width = 190;
            pnlFilter.Controls.Add(UiKit.MakeLabel("To", 9F, FontStyle.Bold, UiKit.TextMuted, 230, 16));
            foreach (ComboBox c in new[] { cboOrigin, cboDestination })
            {
                c.DropDownStyle = ComboBoxStyle.DropDownList;
                UiKit.StyleInput(c);
                c.Items.Add("Any");
                foreach (AirportInfo a in PassengerStore.Airports) c.Items.Add(a);
                c.SelectedIndex = 0;
            }

            chkDate.Text = "Departure date";
            chkDate.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            chkDate.ForeColor = UiKit.TextMuted;
            chkDate.AutoSize = true;
            chkDate.Location = new Point(436, 15);
            dtpDate.Location = new Point(436, 38);
            dtpDate.Width = 165;
            dtpDate.Format = DateTimePickerFormat.Short;
            dtpDate.MinDate = DateTime.Today;
            dtpDate.Enabled = false;
            UiKit.StyleInput(dtpDate);
            chkDate.CheckedChanged += (s, e) => dtpDate.Enabled = chkDate.Checked;

            Button btnSearch = UiKit.MakeButton("Search", 618, 34, 105, 36, true);
            Button btnClear = UiKit.MakeButton("Show All", 732, 34, 95, 36, false);
            btnSearch.Click += (s, e) => RunSearch();
            btnClear.Click += (s, e) =>
            {
                cboOrigin.SelectedIndex = 0;
                cboDestination.SelectedIndex = 0;
                chkDate.Checked = false;
                RunSearch();
            };

            pnlFilter.Controls.AddRange(new Control[] { cboOrigin, cboDestination, chkDate, dtpDate, btnSearch, btnClear });

            Controls.Add(gridHost);
            Controls.Add(pnlDetails);
            Controls.Add(pnlFilter);

            RunSearch();
        }

        public void RunSearch()
        {
            AirportInfo origin = cboOrigin.SelectedItem as AirportInfo;
            AirportInfo dest = cboDestination.SelectedItem as AirportInfo;
            DateTime? date = chkDate.Checked ? (DateTime?)dtpDate.Value.Date : null;

            List<FlightInfo> results = PassengerStore.SearchFlights(origin, dest, date);

            dgv.Rows.Clear();
            foreach (FlightInfo f in results)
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
                    f.AvailableSeats + "/" + totalSeats);
                dgv.Rows[idx].Tag = f;
            }

            dgv.ClearSelection();
            if (results.Count == 0)
                lblDetails.Text = "No flights found for your search. Try changing the route or date.";
            else
                lblDetails.Text = results.Count + " flight(s) available. Select a flight and click \"Book Flight\".";
            btnReserve.Enabled = false;
        }

        private FlightInfo SelectedFlight()
        {
            if (dgv.SelectedRows.Count == 0) return null;
            return dgv.SelectedRows[0].Tag as FlightInfo;
        }

        private void ShowDetails()
        {
            FlightInfo f = SelectedFlight();
            btnReserve.Enabled = f != null;
            if (f == null) return;

            int totalSeats = f.Seats != null && f.Seats.Count > 0 ? f.Seats.Count : PassengerStore.TotalSeats;
            TimeSpan dur = f.Duration;
            lblDetails.Text =
                f.FlightNumber + " (" + f.Airline + ")   " + f.Origin.City + " (" + f.Origin.Name + ")  →  " + f.Destination.City + " (" + f.Destination.Name + ")\r\n" +
                "Departs: " + f.Departure.ToString("dddd, MMM d yyyy h:mm tt") + "     Arrives: " + f.Arrival.ToString("h:mm tt") +
                "     Duration: " + (int)dur.TotalHours + "h " + dur.Minutes + "m\r\n" +
                "Base Fare: " + PassengerStore.Money(f.BaseFare) + "/pax   |   Available Seats: " + f.AvailableSeats + " / " + totalSeats;
        }

        private void RaiseReserve()
        {
            FlightInfo f = SelectedFlight();
            if (f == null) return;
            if (ReserveRequested != null) ReserveRequested(f);
        }
    }
}