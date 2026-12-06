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
        private Home homeForm;
        private Panel homeContainer;
        private SearchFlightsTab searchTab;
        private ReserveFlightTab reserveTab;
        private MyBookingsTab bookingsTab;
        private MyProfileTab profileTab;
        private Button activeNavButton;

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

            SetupSidebarNavigation();
            LoadViews();
            SelectSection(btnNavHome, "Home");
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

            btnNavHome.Click += (s, e) => SelectSection(btnNavHome, "Home");
            btnNavSearch.Click += (s, e) =>
            {
                searchTab.RunSearch();
                SelectSection(btnNavSearch, "Search Flights");
            };
            btnNavReserve.Click += (s, e) =>
            {
                reserveTab.EnsureFlightLoaded();
                SelectSection(btnNavReserve, "Reserve Flight");
            };
            btnNavBookings.Click += (s, e) =>
            {
                bookingsTab.RefreshList(null);
                SelectSection(btnNavBookings, "My Bookings");
            };
            btnNavProfile.Click += (s, e) =>
            {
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

            Color textColor = selected ? UiKit.Navy : Color.FromArgb(205, 218, 238);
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
                reserveTab.EnsureFlightLoaded();
                SelectSection(btnNavReserve, "Reserve Flight");
            };

            profileTab.StartBookingRequested += () =>
            {
                reserveTab.EnsureFlightLoaded();
                SelectSection(btnNavReserve, "Reserve Flight");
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
        public List<SeatInfo> Seats { get; set; } = new List<SeatInfo>();

        public int AvailableSeats { get { return Seats.Count(s => s.SeatStatus == "Available"); } }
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
<<<<<<< HEAD
        public FlightInfo ReturnFlight { get; set; }
        public bool IsRoundTrip { get; set; }
        public List<SeatInfo> ReservedSeats { get; set; }
        public List<PassengerInfo> Passengers { get; set; }
        public FareBreakdown Fare { get; set; }
=======
        public bool IsVipRoomBooking { get; set; }
        public int VipRoomNumber { get; set; }
        public List<SeatInfo> ReservedSeats { get; set; } = new List<SeatInfo>();
        public List<PassengerInfo> Passengers { get; set; } = new List<PassengerInfo>();
        public FareBreakdown Fare { get; set; } = new FareBreakdown();
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
        public string PaymentMethod { get; set; }
        public string PaymentReference { get; set; }
        public string PaymentStatus { get; set; }
        public string PaymentProofPath { get; set; }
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
<<<<<<< HEAD
=======
                if (IsVipRoomBooking)
                    return "VIP Room " + VipRoomNumber + " (6 Seats: " + string.Join(", ", ReservedSeats.Select(s => s.SeatNumber).ToArray()) + ")";
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
                return string.Join(", ", Passengers.Where(p => p.AssignedSeat != null).Select(p => p.AssignedSeat.SeatNumber).ToArray());
            }
        }
    }

    public static class PassengerStore
    {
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

<<<<<<< HEAD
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
=======
        public static List<AirportInfo> Airports
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
        {
            get { return LoadAirports(); }
        }

        public static List<FlightInfo> Flights
        {
            get { return LoadFlightsWithSeats(); }
        }

        public static List<BookingInfo> Bookings
        {
            get { return LoadBookings(null); }
        }

        public static List<AirportInfo> LoadAirports()
        {
            List<AirportInfo> result = new List<AirportInfo>();
            const string sql = "SELECT code, city, name FROM airports ORDER BY airport_id;";

            using (var conn = DbConfig.CreateConnection())
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
<<<<<<< HEAD
                    FlightId = id,
                    FlightNumber = "AE" + (100 + id * 7),
                    Airline = "AeroEase Airlines",
                    Origin = Airports.First(a => a.Code == (string)s[0]),
                    Destination = Airports.First(a => a.Code == (string)s[1]),
                    Departure = dep,
                    Arrival = dep.AddMinutes((int)s[4]),
                    BaseFare = (decimal)s[5],
                    Aircraft = (string)s[6],
                    Status = "Scheduled",
                    Seats = BuildSeats(id)
                };
                Flights.Add(f);
                id++;
=======
                    while (reader.Read())
                    {
                        result.Add(new AirportInfo
                        {
                            Code = reader.GetString(0),
                            City = reader.GetString(1),
                            Name = reader.GetString(2)
                        });
                    }
                }
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
            }
            return result;
        }

        public static List<FlightInfo> LoadFlightsWithSeats()
        {
            Dictionary<string, AirportInfo> airportMap = LoadAirports()
                .ToDictionary(a => a.Code, StringComparer.OrdinalIgnoreCase);

            List<FlightInfo> flights = new List<FlightInfo>();
            Dictionary<int, FlightInfo> flightById = new Dictionary<int, FlightInfo>();

            const string flightSql = @"
        SELECT flight_id, flight_number, origin_code, destination_code,
               departure, arrival, base_fare, aircraft, status
        FROM flights
        ORDER BY departure ASC, flight_id ASC;";

            using (var conn = DbConfig.CreateConnection())
            {
                conn.Open();

                using (var releaseCmd = new NpgsqlCommand(@"
            UPDATE seats
            SET seat_status = 'Available', locked_by = NULL, locked_until = NULL
            WHERE seat_status = 'Locked' AND locked_until IS NOT NULL AND locked_until < CURRENT_TIMESTAMP;", conn))
                {
                    releaseCmd.ExecuteNonQuery();
                }

                using (var cmd = new NpgsqlCommand(flightSql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int id = reader.GetInt32(0);
                        string origCode = reader.GetString(2);
                        string destCode = reader.GetString(3);

                        AirportInfo orig = airportMap.TryGetValue(origCode, out var o)
                            ? o : new AirportInfo { Code = origCode, City = origCode, Name = origCode };
                        AirportInfo dest = airportMap.TryGetValue(destCode, out var d)
                            ? d : new AirportInfo { Code = destCode, City = destCode, Name = destCode };

                        FlightInfo f = new FlightInfo
                        {
                            FlightId = id,
                            FlightNumber = reader.GetString(1),
                            Origin = orig,
                            Destination = dest,
                            Departure = reader.GetDateTime(4),
                            Arrival = reader.GetDateTime(5),
                            BaseFare = reader.GetDecimal(6),
                            Aircraft = reader.GetString(7),
                            Status = reader.GetString(8),
                            Seats = new List<SeatInfo>()
                        };
                        flights.Add(f);
                        flightById[id] = f;
                    }
                }

                const string seatSql = @"
            SELECT seat_id, flight_id, seat_number, seat_class, room, row_num, col_num,
                   seat_status, locked_by, locked_until
            FROM seats
            ORDER BY seat_id ASC;";

                using (var scmd = new NpgsqlCommand(seatSql, conn))
                using (var sreader = scmd.ExecuteReader())
                {
                    while (sreader.Read())
                    {
                        int fid = sreader.GetInt32(1);
                        if (!flightById.TryGetValue(fid, out FlightInfo targetFlight)) continue;

                        targetFlight.Seats.Add(new SeatInfo
                        {
                            SeatId = sreader.GetInt32(0),
                            SeatNumber = sreader.GetString(2),
                            SeatClass = sreader.GetString(3),
                            Room = sreader.GetInt32(4),
                            Row = sreader.GetInt32(5),
                            Col = sreader.GetInt32(6),
                            SeatStatus = sreader.GetString(7),
                            LockedBy = sreader.IsDBNull(8) ? null : sreader.GetString(8),
                            LockedUntil = sreader.IsDBNull(9) ? (DateTime?)null : sreader.GetDateTime(9)
                        });
                    }
                }
            }

            return flights;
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
                string clean = new string(upper.Where(char.IsLetterOrDigit).ToArray());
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
            const string sql = @"
        SELECT c.username,
               COALESCE(pp.first_name, c.first_name) AS first_name,
               COALESCE(pp.last_name, c.last_name) AS last_name,
               COALESCE(pp.email, c.email) AS email,
               COALESCE(pp.phone, c.contact_number, '') AS phone,
               COALESCE(pp.nationality, 'Filipino') AS nationality,
               COALESCE(pp.document_type, 'Passport') AS document_type,
               COALESCE(pp.document_number, '') AS document_number,
               COALESCE(pp.date_of_birth, CURRENT_DATE - INTERVAL '24 years') AS date_of_birth
        FROM clients c
        LEFT JOIN passenger_profiles pp ON pp.client_id = c.client_id
        WHERE LOWER(c.username) = LOWER(@username)
        LIMIT 1;";

            using (var conn = DbConfig.CreateConnection())
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
<<<<<<< HEAD
                    Username = username,
                    FirstName = "Juan",
                    MiddleName = "",
                    LastName = "Dela Cruz",
                    Email = username.ToLower() + "@aeroease.ph",
                    Phone = "9171234567",
                    Gender = "Male",
                    Nationality = "Filipino",
                    DocumentType = "Passport",
                    DocumentNumber = "P1234567",
                    DateOfBirth = DateTime.Today.AddYears(-24)
                };
                profiles[username] = p;
=======
                    cmd.Parameters.AddWithValue("@username", username);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new UserProfileInfo
                            {
                                Username = reader.GetString(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                Email = reader.GetString(3),
                                Phone = reader.GetString(4),
                                Nationality = reader.GetString(5),
                                DocumentType = reader.GetString(6),
                                DocumentNumber = reader.GetString(7),
                                DateOfBirth = reader.GetDateTime(8)
                            };
                        }
                    }
                }
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
            }

            return new UserProfileInfo
            {
                Username = username,
                FirstName = username,
                LastName = "Passenger",
                Email = "",
                Phone = "",
                Nationality = "Filipino",
                DocumentType = "Passport",
                DocumentNumber = "",
                DateOfBirth = DateTime.Today.AddYears(-24)
            };
        }

        public static void SaveProfile(UserProfileInfo profile)
        {
<<<<<<< HEAD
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
=======
            const string sql = @"
        WITH client_row AS (
            SELECT client_id, username
            FROM clients
            WHERE LOWER(username) = LOWER(@username)
            LIMIT 1
        )
        INSERT INTO passenger_profiles (
            client_id, username, first_name, last_name, email, phone,
            nationality, document_type, document_number, date_of_birth, updated_at
        )
        SELECT client_id, username, @first_name, @last_name, @email, @phone,
               @nationality, @document_type, @document_number, @date_of_birth, CURRENT_TIMESTAMP
        FROM client_row
        ON CONFLICT (client_id) DO UPDATE SET
            first_name = EXCLUDED.first_name,
            last_name = EXCLUDED.last_name,
            email = EXCLUDED.email,
            phone = EXCLUDED.phone,
            nationality = EXCLUDED.nationality,
            document_type = EXCLUDED.document_type,
            document_number = EXCLUDED.document_number,
            date_of_birth = EXCLUDED.date_of_birth,
            updated_at = CURRENT_TIMESTAMP;";

            using (var conn = DbConfig.CreateConnection())
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@username", profile.Username);
                    cmd.Parameters.AddWithValue("@first_name", profile.FirstName);
                    cmd.Parameters.AddWithValue("@last_name", profile.LastName);
                    cmd.Parameters.AddWithValue("@email", (object)profile.Email ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@phone", (object)profile.Phone ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@nationality", profile.Nationality);
                    cmd.Parameters.AddWithValue("@document_type", profile.DocumentType);
                    cmd.Parameters.AddWithValue("@document_number", profile.DocumentNumber);
                    cmd.Parameters.AddWithValue("@date_of_birth", profile.DateOfBirth.Date);
                    cmd.ExecuteNonQuery();
                }
            }
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
        }

        public static List<FlightInfo> SearchFlights(AirportInfo origin, AirportInfo destination, DateTime? date)
        {
            return LoadFlightsWithSeats()
                .Where(f => f.Status == "Scheduled" && f.Departure > DateTime.Now)
                .Where(f => origin == null || f.Origin.Code == origin.Code)
                .Where(f => destination == null || f.Destination.Code == destination.Code)
                .Where(f => !date.HasValue || f.Departure.Date == date.Value.Date)
                .OrderBy(f => f.Departure)
                .ToList();
        }

        public static bool TryLockSeat(SeatInfo seat, string user)
        {
            if (seat == null) return false;
            DateTime lockUntil = DateTime.Now.AddMinutes(10);

            const string sql = @"
        UPDATE seats
        SET seat_status = 'Locked', locked_by = @user, locked_until = @locked_until
        WHERE seat_id = @seat_id
          AND (
              seat_status = 'Available'
              OR (seat_status = 'Locked' AND locked_by = @user)
              OR (seat_status = 'Locked' AND locked_until IS NOT NULL AND locked_until < CURRENT_TIMESTAMP)
          );";

            using (var conn = DbConfig.CreateConnection())
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@seat_id", seat.SeatId);
                    cmd.Parameters.AddWithValue("@user", user);
                    cmd.Parameters.AddWithValue("@locked_until", lockUntil);
                    int rows = cmd.ExecuteNonQuery();
                    if (rows > 0)
                    {
                        seat.SeatStatus = "Locked";
                        seat.LockedBy = user;
                        seat.LockedUntil = lockUntil;
                        return true;
                    }
                }
            }
            return false;
        }

<<<<<<< HEAD
=======
        public static bool TryLockVipRoom(FlightInfo flight, int roomNumber, string user, out List<SeatInfo> roomSeats)
        {
            roomSeats = flight.Seats.Where(s => s.Room == roomNumber).OrderBy(s => s.Col).ToList();
            if (roomSeats.Count == 0) return false;

            DateTime lockUntil = DateTime.Now.AddMinutes(10);

            using (var conn = DbConfig.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    const string checkSql = @"
                SELECT COUNT(*)
                FROM seats
                WHERE flight_id = @flight_id AND room = @room
                  AND NOT (
                      seat_status = 'Available'
                      OR (seat_status = 'Locked' AND locked_by = @user)
                      OR (seat_status = 'Locked' AND locked_until IS NOT NULL AND locked_until < CURRENT_TIMESTAMP)
                  );";

                    using (var checkCmd = new NpgsqlCommand(checkSql, conn, tx))
                    {
                        checkCmd.Parameters.AddWithValue("@flight_id", flight.FlightId);
                        checkCmd.Parameters.AddWithValue("@room", roomNumber);
                        checkCmd.Parameters.AddWithValue("@user", user);
                        long blockedCount = (long)checkCmd.ExecuteScalar();
                        if (blockedCount > 0)
                        {
                            tx.Rollback();
                            return false;
                        }
                    }

                    const string lockSql = @"
                UPDATE seats
                SET seat_status = 'Locked', locked_by = @user, locked_until = @locked_until
                WHERE flight_id = @flight_id AND room = @room;";

                    using (var lockCmd = new NpgsqlCommand(lockSql, conn, tx))
                    {
                        lockCmd.Parameters.AddWithValue("@flight_id", flight.FlightId);
                        lockCmd.Parameters.AddWithValue("@room", roomNumber);
                        lockCmd.Parameters.AddWithValue("@user", user);
                        lockCmd.Parameters.AddWithValue("@locked_until", lockUntil);
                        lockCmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                }
            }

            foreach (SeatInfo s in roomSeats)
            {
                s.SeatStatus = "Locked";
                s.LockedBy = user;
                s.LockedUntil = lockUntil;
            }
            return true;
        }

>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
        public static void UnlockSeat(SeatInfo seat)
        {
            if (seat == null) return;
            const string sql = @"
        UPDATE seats
        SET seat_status = 'Available', locked_by = NULL, locked_until = NULL
        WHERE seat_id = @seat_id AND seat_status = 'Locked';";

            using (var conn = DbConfig.CreateConnection())
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@seat_id", seat.SeatId);
                    cmd.ExecuteNonQuery();
                }
            }

            seat.SeatStatus = "Available";
            seat.LockedBy = null;
            seat.LockedUntil = null;
        }
        public static void UnlockSeats(IEnumerable<SeatInfo> seats)
        {
            if (seats == null) return;
            foreach (SeatInfo s in seats) UnlockSeat(s);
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

        public static BookingInfo SubmitReservationPendingApproval(string user, FlightInfo flight, FlightInfo returnFlight,
            List<SeatInfo> reservedSeats, List<PassengerInfo> passengers, FareBreakdown fare,
            string method, string reference, string proofPath)
        {
            DateTime now = DateTime.Now;
            string dateTag = now.ToString("yyMMdd");
            string pnr = GenerateUniquePnr();

<<<<<<< HEAD
            int resId = nextReservationId++;
            DateTime now = DateTime.Now;
            string dateTag = now.ToString("yyMMdd");

            BookingInfo b = new BookingInfo
            {
                ReservationId = resId,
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
                PaymentMethod = method,
                PaymentReference = reference,
                PaymentStatus = "Pending Verification",
                PaymentProofPath = proofPath,
                ReceiptNumber = "RCP-" + dateTag + "-" + resId.ToString("D4"),
                PaidAt = now
            };

            b.ReceiptPdfPath = Receipt.GeneratePdf(b);

            Bookings.Add(b);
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

                p.TicketPdfPath = Ticket.GeneratePdf(b, p);
            }
        }

        public static void RejectReservation(BookingInfo b, string reason)
        {
            if (b == null) return;

            b.ReservationStatus = "Rejected";
            b.TicketStatus = "Not Issued";
            b.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "Rejected by administrator." : reason.Trim();

            UnlockSeats(b.ReservedSeats);
            foreach (SeatInfo s in b.ReservedSeats)
            {
                s.SeatStatus = "Available";
            }
        }

        private static string GeneratePnr()
=======
            using (var conn = DbConfig.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    int clientId;
                    string dbUsername;
                    const string getClientSql = "SELECT client_id, username FROM clients WHERE LOWER(username) = LOWER(@username) LIMIT 1;";
                    using (var ccmd = new NpgsqlCommand(getClientSql, conn, tx))
                    {
                        ccmd.Parameters.AddWithValue("@username", user);
                        using (var creader = ccmd.ExecuteReader())
                        {
                            if (!creader.Read())
                                throw new InvalidOperationException($"Client account '{user}' was not found in the database.");
                            clientId = creader.GetInt32(0);
                            dbUsername = creader.GetString(1);
                        }
                    }

                    foreach (SeatInfo seat in reservedSeats)
                    {
                        const string bookSeatSql = @"
                    UPDATE seats
                    SET seat_status = 'Booked', locked_by = NULL, locked_until = NULL
                    WHERE seat_id = @seat_id
                      AND (seat_status = 'Available' OR (seat_status = 'Locked' AND locked_by = @user));";
                        using (var bscmd = new NpgsqlCommand(bookSeatSql, conn, tx))
                        {
                            bscmd.Parameters.AddWithValue("@seat_id", seat.SeatId);
                            bscmd.Parameters.AddWithValue("@user", dbUsername);
                            if (bscmd.ExecuteNonQuery() == 0)
                                throw new InvalidOperationException($"Seat {seat.SeatNumber} is no longer available.");
                        }
                        seat.SeatStatus = "Booked";
                        seat.LockedBy = null;
                        seat.LockedUntil = null;
                    }

                    int reservationId;
                    string receiptNo = "RCP-" + dateTag + "-" + rng.Next(1000, 9999);

                    const string insertBookingSql = @"
                INSERT INTO bookings (
                    pnr_code, booking_date, reservation_status, client_id, username, flight_id,
                    is_vip_room_booking, vip_room_number, base_amount, child_discount,
                    taxes, fees, promo_discount, total_amount, payment_method,
                    payment_reference, payment_status, receipt_number, paid_at
                )
                VALUES (
                    @pnr_code, @booking_date, 'Confirmed', @client_id, @username, @flight_id,
                    @is_vip, @vip_room, @base_amount, @child_discount,
                    @taxes, @fees, @promo_discount, @total_amount, @payment_method,
                    @payment_reference, 'Paid', @receipt_number, @paid_at
                )
                RETURNING reservation_id;";

                    using (var bcmd = new NpgsqlCommand(insertBookingSql, conn, tx))
                    {
                        bcmd.Parameters.AddWithValue("@pnr_code", pnr);
                        bcmd.Parameters.AddWithValue("@booking_date", now);
                        bcmd.Parameters.AddWithValue("@client_id", clientId);
                        bcmd.Parameters.AddWithValue("@username", dbUsername);
                        bcmd.Parameters.AddWithValue("@flight_id", flight.FlightId);
                        bcmd.Parameters.AddWithValue("@is_vip", isVipRoom);
                        bcmd.Parameters.AddWithValue("@vip_room", vipRoomNumber);
                        bcmd.Parameters.AddWithValue("@base_amount", fare.BaseAmount);
                        bcmd.Parameters.AddWithValue("@child_discount", fare.ChildDiscount);
                        bcmd.Parameters.AddWithValue("@taxes", fare.Taxes);
                        bcmd.Parameters.AddWithValue("@fees", fare.Fees);
                        bcmd.Parameters.AddWithValue("@promo_discount", fare.PromoDiscount);
                        bcmd.Parameters.AddWithValue("@total_amount", fare.Total);
                        bcmd.Parameters.AddWithValue("@payment_method", method);
                        bcmd.Parameters.AddWithValue("@payment_reference", (object)reference ?? DBNull.Value);
                        bcmd.Parameters.AddWithValue("@receipt_number", receiptNo);
                        bcmd.Parameters.AddWithValue("@paid_at", now);

                        reservationId = (int)bcmd.ExecuteScalar();
                    }

                    receiptNo = "RCP-" + dateTag + "-" + reservationId.ToString("D4");
                    using (var rcmd = new NpgsqlCommand("UPDATE bookings SET receipt_number = @rcp WHERE reservation_id = @id;", conn, tx))
                    {
                        rcmd.Parameters.AddWithValue("@rcp", receiptNo);
                        rcmd.Parameters.AddWithValue("@id", reservationId);
                        rcmd.ExecuteNonQuery();
                    }

                    for (int i = 0; i < passengers.Count; i++)
                    {
                        PassengerInfo p = passengers[i];
                        SeatInfo assignedSeat = i < reservedSeats.Count ? reservedSeats[i] : null;
                        p.AssignedSeat = assignedSeat;
                        p.TicketNumber = $"TKT-{dateTag}-{reservationId:D3}-{i + 1:D2}";

                        const string insertPaxSql = @"
                    INSERT INTO booking_passengers (
                        reservation_id, seat_id, passenger_type, first_name, last_name,
                        date_of_birth, nationality, document_type, document_number, ticket_number
                    )
                    VALUES (
                        @reservation_id, @seat_id, @passenger_type, @first_name, @last_name,
                        @date_of_birth, @nationality, @document_type, @document_number, @ticket_number
                    );";

                        using (var pcmd = new NpgsqlCommand(insertPaxSql, conn, tx))
                        {
                            pcmd.Parameters.AddWithValue("@reservation_id", reservationId);
                            pcmd.Parameters.AddWithValue("@seat_id", assignedSeat != null ? (object)assignedSeat.SeatId : DBNull.Value);
                            pcmd.Parameters.AddWithValue("@passenger_type", p.PassengerType);
                            pcmd.Parameters.AddWithValue("@first_name", p.FirstName);
                            pcmd.Parameters.AddWithValue("@last_name", p.LastName);
                            pcmd.Parameters.AddWithValue("@date_of_birth", p.DateOfBirth.Date);
                            pcmd.Parameters.AddWithValue("@nationality", p.Nationality);
                            pcmd.Parameters.AddWithValue("@document_type", p.DocumentType);
                            pcmd.Parameters.AddWithValue("@document_number", p.DocumentNumber);
                            pcmd.Parameters.AddWithValue("@ticket_number", p.TicketNumber);
                            pcmd.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();

                    return new BookingInfo
                    {
                        ReservationId = reservationId,
                        PnrCode = pnr,
                        BookingDate = now,
                        ReservationStatus = "Confirmed",
                        Username = dbUsername,
                        Flight = flight,
                        IsVipRoomBooking = isVipRoom,
                        VipRoomNumber = vipRoomNumber,
                        ReservedSeats = new List<SeatInfo>(reservedSeats),
                        Passengers = new List<PassengerInfo>(passengers),
                        Fare = fare,
                        PaymentMethod = method,
                        PaymentReference = reference,
                        PaymentStatus = "Paid",
                        ReceiptNumber = receiptNo,
                        PaidAt = now
                    };
                }
            }
        }
        private static string GenerateUniquePnr()
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            using (var conn = DbConfig.CreateConnection())
            {
                conn.Open();
                for (int attempt = 0; attempt < 25; attempt++)
                {
                    char[] buf = new char[6];
                    for (int i = 0; i < buf.Length; i++) buf[i] = chars[rng.Next(chars.Length)];
                    string candidate = new string(buf);

                    using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM bookings WHERE pnr_code = @pnr;", conn))
                    {
                        cmd.Parameters.AddWithValue("@pnr", candidate);
                        if ((long)cmd.ExecuteScalar() == 0) return candidate;
                    }
                }
            }
            return Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
        }

        public static List<BookingInfo> LoadBookings(string usernameFilter)
        {
            List<BookingInfo> list = new List<BookingInfo>();
            Dictionary<int, BookingInfo> byId = new Dictionary<int, BookingInfo>();

            string sql = @"
        SELECT b.reservation_id, b.pnr_code, b.booking_date, b.reservation_status, b.username,
               b.flight_id, b.is_vip_room_booking, b.vip_room_number,
               b.base_amount, b.child_discount, b.taxes, b.fees, b.promo_discount, b.total_amount,
               b.payment_method, b.payment_reference, b.payment_status, b.receipt_number, b.paid_at,
               f.flight_number, f.origin_code, ao.city, ao.name,
               f.destination_code, ad.city, ad.name, f.departure, f.arrival, f.base_fare, f.aircraft, f.status
        FROM bookings b
        INNER JOIN flights f ON f.flight_id = b.flight_id
        INNER JOIN airports ao ON ao.code = f.origin_code
        INNER JOIN airports ad ON ad.code = f.destination_code"
                + (string.IsNullOrWhiteSpace(usernameFilter) ? "" : " WHERE LOWER(b.username) = LOWER(@username)")
                + " ORDER BY b.booking_date DESC, b.reservation_id DESC;";

            using (var conn = DbConfig.CreateConnection())
            {
                conn.Open();

                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    if (!string.IsNullOrWhiteSpace(usernameFilter))
                        cmd.Parameters.AddWithValue("@username", usernameFilter);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int resId = reader.GetInt32(0);
                            BookingInfo b = new BookingInfo
                            {
                                ReservationId = resId,
                                PnrCode = reader.GetString(1),
                                BookingDate = reader.GetDateTime(2),
                                ReservationStatus = reader.GetString(3),
                                Username = reader.GetString(4),
                                IsVipRoomBooking = reader.GetBoolean(6),
                                VipRoomNumber = reader.GetInt32(7),
                                Fare = new FareBreakdown
                                {
                                    BaseAmount = reader.GetDecimal(8),
                                    ChildDiscount = reader.GetDecimal(9),
                                    Taxes = reader.GetDecimal(10),
                                    Fees = reader.GetDecimal(11),
                                    PromoDiscount = reader.GetDecimal(12)
                                },
                                PaymentMethod = reader.GetString(14),
                                PaymentReference = reader.IsDBNull(15) ? "" : reader.GetString(15),
                                PaymentStatus = reader.GetString(16),
                                ReceiptNumber = reader.GetString(17),
                                PaidAt = reader.GetDateTime(18),
                                Flight = new FlightInfo
                                {
                                    FlightId = reader.GetInt32(5),
                                    FlightNumber = reader.GetString(19),
                                    Origin = new AirportInfo { Code = reader.GetString(20), City = reader.GetString(21), Name = reader.GetString(22) },
                                    Destination = new AirportInfo { Code = reader.GetString(23), City = reader.GetString(24), Name = reader.GetString(25) },
                                    Departure = reader.GetDateTime(26),
                                    Arrival = reader.GetDateTime(27),
                                    BaseFare = reader.GetDecimal(28),
                                    Aircraft = reader.GetString(29),
                                    Status = reader.GetString(30)
                                }
                            };
                            list.Add(b);
                            byId[resId] = b;
                        }
                    }
                }

                if (byId.Count > 0)
                {
                    const string paxSql = @"
                SELECT bp.reservation_id, bp.passenger_type, bp.first_name, bp.last_name,
                       bp.date_of_birth, bp.nationality, bp.document_type, bp.document_number, bp.ticket_number,
                       s.seat_id, s.seat_number, s.seat_class, s.room, s.row_num, s.col_num, s.seat_status
                FROM booking_passengers bp
                LEFT JOIN seats s ON s.seat_id = bp.seat_id
                WHERE bp.reservation_id = ANY(@res_ids)
                ORDER BY bp.booking_passenger_id ASC;";

                    using (var pcmd = new NpgsqlCommand(paxSql, conn))
                    {
                        pcmd.Parameters.AddWithValue("@res_ids", byId.Keys.ToArray());
                        using (var preader = pcmd.ExecuteReader())
                        {
                            while (preader.Read())
                            {
                                int resId = preader.GetInt32(0);
                                if (!byId.TryGetValue(resId, out BookingInfo booking)) continue;

                                SeatInfo seat = null;
                                if (!preader.IsDBNull(9))
                                {
                                    seat = new SeatInfo
                                    {
                                        SeatId = preader.GetInt32(9),
                                        SeatNumber = preader.GetString(10),
                                        SeatClass = preader.GetString(11),
                                        Room = preader.GetInt32(12),
                                        Row = preader.GetInt32(13),
                                        Col = preader.GetInt32(14),
                                        SeatStatus = preader.GetString(15)
                                    };
                                    booking.ReservedSeats.Add(seat);
                                }

                                booking.Passengers.Add(new PassengerInfo
                                {
                                    PassengerType = preader.GetString(1),
                                    FirstName = preader.GetString(2),
                                    LastName = preader.GetString(3),
                                    DateOfBirth = preader.GetDateTime(4),
                                    Nationality = preader.GetString(5),
                                    DocumentType = preader.GetString(6),
                                    DocumentNumber = preader.GetString(7),
                                    TicketNumber = preader.GetString(8),
                                    AssignedSeat = seat
                                });
                            }
                        }
                    }
                }
            }

            return list;
        }

        public static List<BookingInfo> BookingsFor(string user)
        {
            return LoadBookings(user);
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
                try
                {
                    foreach (AirportInfo a in PassengerStore.Airports) c.Items.Add(a);
                }
                catch { }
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

            List<FlightInfo> results;
            try
            {
                results = PassengerStore.SearchFlights(origin, dest, date);
            }
            catch (Exception ex)
            {
                dgv.Rows.Clear();
                lblDetails.Text = "Unable to load flights from database: " + ex.Message;
                btnReserve.Enabled = false;
                return;
            }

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

    public class ReserveFlightTab : UserControl
    {
        public event Action<BookingInfo> BookingCompleted;
        public event Action ReservationCancelled;

        private readonly string user;
        private FlightInfo current;
        private FlightInfo selectedReturnFlight;
        private int currentStep = 1;

        private readonly List<SeatInfo> selectedSeats = new List<SeatInfo>();
        private readonly Dictionary<SeatInfo, SeatButton> seatButtons = new Dictionary<SeatInfo, SeatButton>();
        private readonly List<PassengerFormEntry> paxEntries = new List<PassengerFormEntry>();

        private readonly Panel pnlWizardBody = new Panel();
        private readonly Panel pnlStepIndicator = new Panel();
        private readonly Panel pnlFooterNav = new Panel();
        private readonly Button btnBack;
        private readonly Button btnNext;
        private readonly Button btnCancelWizard;

        private readonly DateTimePicker dtpStepDepart = new DateTimePicker();
        private readonly Button btnStepFindFlights;
        private readonly Button btnStepAllFlights;
        private readonly DataGridView dgvStepFlights = new DataGridView();
        private readonly Label lblStep1FlightInfo = new Label();

        private readonly NumericUpDown nudAdults = new NumericUpDown();
        private readonly NumericUpDown nudChildren = new NumericUpDown();
        private readonly Label lblTotalPaxBadge = new Label();
        private readonly Label lblAgeRules = new Label();

        private readonly Panel pnlPaxList = new Panel();

        private readonly Label lblSeatChosen = new Label();
        private readonly Panel pnlSeats = new Panel();

        private readonly Label lblSummaryText = new Label();
        private readonly TextBox txtPromo = new TextBox();
        private readonly Label lblPromoStatus = new Label();

        private readonly Label lblPaymentAmountDue = new Label();
        private readonly ComboBox cboMethod = new ComboBox();
        private readonly TextBox txtReference = new TextBox();
        private readonly TextBox txtProofPath = new TextBox();
        private readonly PictureBox picProofPreview = new PictureBox();

        private class PassengerFormEntry
        {
            public int Index { get; set; }
            public string Type { get; set; }
            public TextBox FirstName { get; set; }
            public TextBox MiddleName { get; set; }
            public TextBox LastName { get; set; }
            public DateTimePicker Dob { get; set; }
            public ComboBox Gender { get; set; }
            public TextBox Nationality { get; set; }
            public ComboBox DocType { get; set; }
            public TextBox DocNumber { get; set; }
            public CheckBox SeniorCitizen { get; set; }
            public TextBox SeniorId { get; set; }
            public CheckBox Pwd { get; set; }
            public TextBox PwdId { get; set; }
            public Label SeatTag { get; set; }
        }

        public ReserveFlightTab(string username)
        {
            user = username;
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            pnlStepIndicator.Dock = DockStyle.Top;
            pnlStepIndicator.Height = 64;
            pnlStepIndicator.BackColor = UiKit.Navy;
            pnlStepIndicator.Paint += StepIndicator_Paint;

            pnlWizardBody.Dock = DockStyle.Fill;
            pnlWizardBody.BackColor = UiKit.Bg;
            pnlWizardBody.Padding = new Padding(24, 16, 24, 12);

            pnlFooterNav.Dock = DockStyle.Bottom;
            pnlFooterNav.Height = 64;
            pnlFooterNav.BackColor = Color.White;
            pnlFooterNav.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, 0, pnlFooterNav.Width, 0);
            };

            btnCancelWizard = UiKit.MakeButton("Cancel / Reset", 24, 14, 140, 36, false);
            btnCancelWizard.Click += (s, e) => CancelReservation();

            btnBack = UiKit.MakeButton("← Back", 0, 14, 130, 36, false);
            btnBack.Click += (s, e) => GoToStep(currentStep - 1);

            btnNext = UiKit.MakeButton("Next Step →", 0, 14, 175, 36, true);
            btnNext.Click += (s, e) => HandleNextClicked();

            pnlFooterNav.Controls.AddRange(new Control[] { btnCancelWizard, btnBack, btnNext });
            pnlFooterNav.Resize += (s, e) =>
            {
                btnNext.Left = pnlFooterNav.Width - btnNext.Width - 24;
                btnBack.Left = btnNext.Left - btnBack.Width - 12;
            };

            btnStepFindFlights = UiKit.MakeButton("Find Flights", 0, 14, 115, 32, true);
            btnStepAllFlights = UiKit.MakeButton("All Flights", 0, 14, 100, 32, false);

            BuildStep1();
            BuildStep2();
            BuildStep3();
            BuildStep4();
            BuildStep5();
            BuildStep6();

            Controls.Add(pnlWizardBody);
            Controls.Add(pnlFooterNav);
            Controls.Add(pnlStepIndicator);

            GoToStep(1);
        }

        private void StepIndicator_Paint(object sender, PaintEventArgs e)
        {
            string[] steps =
            {
                "1. Flight",
                "2. Passengers",
                "3. Traveller Info",
                "4. Seats",
                "5. Summary",
                "6. Payment"
            };

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = pnlStepIndicator.Width - 48;
            int stepW = Math.Max(110, w / steps.Length);
            int startX = 24;

            for (int i = 0; i < steps.Length; i++)
            {
                int stepNum = i + 1;
                bool active = stepNum == currentStep;
                bool done = stepNum < currentStep;

                Color bg = active ? UiKit.GoldBright : (done ? Color.FromArgb(30, 64, 124) : Color.FromArgb(23, 46, 89));
                Color fg = active ? UiKit.Navy : Color.White;

                Rectangle pill = new Rectangle(startX + i * stepW, 14, stepW - 8, 36);
                using (SolidBrush b = new SolidBrush(bg))
                    g.FillRectangle(b, pill);

                using (Font f = new Font("Segoe UI", 9F, active ? FontStyle.Bold : FontStyle.Regular))
                using (SolidBrush tb = new SolidBrush(fg))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    string label = (done ? "✓ " : "") + steps[i];
                    g.DrawString(label, f, tb, pill, sf);
                }
            }
        }

        private Panel CreateStepContainer(string title, string subtitle)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Visible = false };
            p.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
            p.Controls.Add(UiKit.MakeLabel(title, 13F, FontStyle.Bold, UiKit.Navy, 20, 14));
            p.Controls.Add(UiKit.MakeLabel(subtitle, 9F, FontStyle.Regular, UiKit.TextMuted, 20, 40));
            return p;
        }

        private Panel step1Panel, step2Panel, step3Panel, step4Panel, step5Panel, step6Panel;

        private void BuildStep1()
        {
            step1Panel = CreateStepContainer("Step 1 – Flight Selection",
                "Select a flight for this reservation (maximum 15 passengers per reservation).");

            dtpStepDepart.Size = new Size(138, 28);
            dtpStepDepart.Format = DateTimePickerFormat.Short;
            dtpStepDepart.MinDate = DateTime.Today;
            UiKit.StyleInput(dtpStepDepart);

            btnStepFindFlights.Click += (s, e) => PopulateStep1Flights(false);
            btnStepAllFlights.Click += (s, e) => PopulateStep1Flights(true);

            UiKit.StyleGrid(dgvStepFlights);
            dgvStepFlights.Location = new Point(20, 74);
            dgvStepFlights.Columns.Add("num", "Flight No.");
            dgvStepFlights.Columns.Add("airline", "Airline");
            dgvStepFlights.Columns.Add("route", "Route");
            dgvStepFlights.Columns.Add("dep", "Departure");
            dgvStepFlights.Columns.Add("arr", "Arrival");
            dgvStepFlights.Columns.Add("dur", "Duration");
            dgvStepFlights.Columns.Add("fare", "Fare");
            dgvStepFlights.Columns.Add("seats", "Available Seats");
            dgvStepFlights.SelectionChanged += (s, e) => OnStep1FlightSelected();

            lblStep1FlightInfo.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblStep1FlightInfo.ForeColor = UiKit.Navy;
            lblStep1FlightInfo.AutoSize = true;
            lblStep1FlightInfo.Location = new Point(20, 440);
            lblStep1FlightInfo.Text = "No flight selected yet.";

            step1Panel.Controls.AddRange(new Control[]
            {
                dtpStepDepart, btnStepFindFlights, btnStepAllFlights,
                dgvStepFlights, lblStep1FlightInfo
            });

            step1Panel.Resize += (s, e) =>
            {
                int rightEdge = step1Panel.Width - 20;
                btnStepAllFlights.Location = new Point(rightEdge - btnStepAllFlights.Width, 16);
                btnStepFindFlights.Location = new Point(btnStepAllFlights.Left - btnStepFindFlights.Width - 8, 16);
                dtpStepDepart.Location = new Point(btnStepFindFlights.Left - dtpStepDepart.Width - 10, 18);

                dgvStepFlights.Size = new Size(Math.Max(600, step1Panel.Width - 40), Math.Max(180, step1Panel.Height - 134));
                lblStep1FlightInfo.Top = dgvStepFlights.Bottom + 10;
            };

            pnlWizardBody.Controls.Add(step1Panel);
            PopulateStep1Flights(true);
        }

        private void PopulateStep1Flights(bool ignoreDate = false)
        {
            DateTime? depDate = ignoreDate ? null : (DateTime?)dtpStepDepart.Value.Date;

            List<FlightInfo> list = PassengerStore.SearchFlights(null, null, depDate);
            if (list.Count == 0 && !ignoreDate)
            {
                list = PassengerStore.SearchFlights(null, null, null);
            }

            dgvStepFlights.Rows.Clear();
            foreach (FlightInfo f in list)
            {
                TimeSpan d = f.Duration;
                int totalSeats = f.Seats != null && f.Seats.Count > 0 ? f.Seats.Count : PassengerStore.TotalSeats;
                int rowIdx = dgvStepFlights.Rows.Add(
                    f.FlightNumber,
                    f.Airline,
                    f.Route,
                    f.Departure.ToString("ddd, MMM d  h:mm tt"),
                    f.Arrival.ToString("h:mm tt"),
                    (int)d.TotalHours + "h " + d.Minutes + "m",
                    PassengerStore.Money(f.BaseFare),
                    f.AvailableSeats + "/" + totalSeats);
                dgvStepFlights.Rows[rowIdx].Tag = f;

                if (current != null && f.FlightId == current.FlightId)
                    dgvStepFlights.Rows[rowIdx].Selected = true;
            }
        }

        private void OnStep1FlightSelected()
        {
            if (dgvStepFlights.SelectedRows.Count == 0) return;
            FlightInfo f = dgvStepFlights.SelectedRows[0].Tag as FlightInfo;
            if (f == null) return;

            if (current == null || current.FlightId != f.FlightId)
            {
                ReleaseSeats();
                current = f;
                BuildSeatMap();
            }

            selectedReturnFlight = null;

            lblStep1FlightInfo.Text = "Selected: " + f.FlightNumber + " (" + f.Airline + ")  •  " +
                f.Origin.City + " → " + f.Destination.City + "  •  " +
                f.Departure.ToString("MMM dd, yyyy hh:mm tt") + "  •  " + PassengerStore.Money(f.BaseFare);
        }

        private void BuildStep2()
        {
            step2Panel = CreateStepContainer("Step 2 – Passenger Selection",
                "Maximum 15 passengers per reservation. Choose the number of adults and children.");

            Panel adultCard = new Panel
            {
                Location = new Point(24, 76),
                Size = new Size(370, 142),
                BackColor = Color.FromArgb(248, 250, 252)
            };
            adultCard.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(p, 0, 0, adultCard.Width - 1, adultCard.Height - 1);
            };
            adultCard.Controls.Add(UiKit.MakeLabel("ADULTS  •  Ages 12+", 10.5F, FontStyle.Bold, UiKit.Navy, 18, 16));
            adultCard.Controls.Add(UiKit.MakeLabel("Full fare (Senior / PWD discount eligible)", 8.5F, FontStyle.Regular, UiKit.TextMuted, 18, 42));

            Button btnAdultMinus = UiKit.MakeButton("-", 18, 78, 44, 38, false);
            nudAdults.Location = new Point(72, 80);
            nudAdults.Size = new Size(88, 34);
            nudAdults.Minimum = 1;
            nudAdults.Maximum = PassengerStore.MaxPassengersPerBooking;
            nudAdults.Value = 1;
            nudAdults.TextAlign = HorizontalAlignment.Center;
            UiKit.StyleInput(nudAdults);
            Button btnAdultPlus = UiKit.MakeButton("+", 170, 78, 44, 38, true);

            btnAdultMinus.Click += (s, e) => { if (nudAdults.Value > 1) nudAdults.Value--; };
            btnAdultPlus.Click += (s, e) =>
            {
                if (TotalPassengers() < PassengerStore.MaxPassengersPerBooking) nudAdults.Value++;
                else ShowMaxPaxMessage();
            };

            adultCard.Controls.AddRange(new Control[] { btnAdultMinus, nudAdults, btnAdultPlus });

            Panel childCard = new Panel
            {
                Location = new Point(414, 76),
                Size = new Size(370, 142),
                BackColor = Color.FromArgb(248, 250, 252)
            };
            childCard.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(p, 0, 0, childCard.Width - 1, childCard.Height - 1);
            };
            childCard.Controls.Add(UiKit.MakeLabel("CHILDREN  •  Ages 1–11", 10.5F, FontStyle.Bold, UiKit.Navy, 18, 16));
            childCard.Controls.Add(UiKit.MakeLabel("Ages 1–3 free base fare  |  Ages 4–11 " + (PassengerStore.ChildDiscountRate * 100).ToString("0") + "% off", 8.5F, FontStyle.Regular, UiKit.TextMuted, 18, 42));

            Button btnChildMinus = UiKit.MakeButton("-", 18, 78, 44, 38, false);
            nudChildren.Location = new Point(72, 80);
            nudChildren.Size = new Size(88, 34);
            nudChildren.Minimum = 0;
            nudChildren.Maximum = PassengerStore.MaxPassengersPerBooking - 1;
            nudChildren.Value = 0;
            nudChildren.TextAlign = HorizontalAlignment.Center;
            UiKit.StyleInput(nudChildren);
            Button btnChildPlus = UiKit.MakeButton("+", 170, 78, 44, 38, true);

            btnChildMinus.Click += (s, e) => { if (nudChildren.Value > 0) nudChildren.Value--; };
            btnChildPlus.Click += (s, e) =>
            {
                if (TotalPassengers() < PassengerStore.MaxPassengersPerBooking) nudChildren.Value++;
                else ShowMaxPaxMessage();
            };

            childCard.Controls.AddRange(new Control[] { btnChildMinus, nudChildren, btnChildPlus });

            lblTotalPaxBadge.Location = new Point(24, 238);
            lblTotalPaxBadge.Size = new Size(760, 46);
            lblTotalPaxBadge.BackColor = Color.FromArgb(241, 245, 249);
            lblTotalPaxBadge.ForeColor = UiKit.Navy;
            lblTotalPaxBadge.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblTotalPaxBadge.TextAlign = ContentAlignment.MiddleCenter;
            lblTotalPaxBadge.Text = "Total Passengers: 1 / 15  (Maximum 15 passengers per reservation)";

            nudAdults.ValueChanged += (s, e) => OnPassengerQuantityChanged();
            nudChildren.ValueChanged += (s, e) => OnPassengerQuantityChanged();

            lblAgeRules.Font = new Font("Segoe UI", 9.5F);
            lblAgeRules.ForeColor = UiKit.TextMuted;
            lblAgeRules.AutoSize = true;
            lblAgeRules.Location = new Point(24, 304);
            lblAgeRules.Text =
                "• Maximum 15 passengers per reservation only.\r\n" +
                "• Ages 1–3: Free base fare   |   Ages 4–11: " + (PassengerStore.ChildDiscountRate * 100).ToString("0") + "% child discount\r\n" +
                "• Ages 12+: Eligible for Senior Citizen or PWD discount (" + (PassengerStore.SeniorDiscountRate * 100).ToString("0") + "%).";

            step2Panel.Controls.AddRange(new Control[] { adultCard, childCard, lblTotalPaxBadge, lblAgeRules });
            step2Panel.Resize += (s, e) =>
            {
                int availW = Math.Max(740, step2Panel.Width - 48);
                int halfW = (availW - 18) / 2;
                adultCard.Width = halfW;
                childCard.Location = new Point(24 + halfW + 18, 76);
                childCard.Width = halfW;
                lblTotalPaxBadge.Width = availW;
            };

            pnlWizardBody.Controls.Add(step2Panel);
        }

        private void ShowMaxPaxMessage()
        {
            MessageBox.Show("Maximum 15 passengers per reservation only.",
                "Maximum 15 Passengers", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ApplyAutoDashToTextBox(TextBox tb, Func<string> docTypeProvider)
        {
            bool guard = false;
            tb.TextChanged += (s, e) =>
            {
                if (guard) return;
                guard = true;
                string formatted = PassengerStore.FormatIdAutoDash(docTypeProvider(), tb.Text);
                if (tb.Text != formatted)
                {
                    tb.Text = formatted;
                    tb.SelectionStart = tb.Text.Length;
                }
                guard = false;
            };
        }

        private void BuildStep3()
        {
            step3Panel = CreateStepContainer("Step 3 – Traveller Information",
                "Enter numbers/characters only—dashes (-) and prefixes are applied automatically per ID type.");

            pnlPaxList.Location = new Point(20, 68);
            pnlPaxList.AutoScroll = true;
            pnlPaxList.BackColor = Color.White;
            step3Panel.Controls.Add(pnlPaxList);

            step3Panel.Resize += (s, e) =>
            {
                pnlPaxList.Size = new Size(Math.Max(600, step3Panel.Width - 40), Math.Max(220, step3Panel.Height - 86));
            };

            pnlWizardBody.Controls.Add(step3Panel);
        }

        private void BuildStep4()
        {
            step4Panel = CreateStepContainer("Step 4 – Seat Selection",
                "Rows 1–2: VIP Seat #1 & #2 (selecting a VIP block reserves all 6 seats in that block)   |   Rows 3–5: Preferred   |   Rows 6+: Standard");

            lblSeatChosen.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblSeatChosen.ForeColor = UiKit.Gold;
            lblSeatChosen.AutoSize = true;
            lblSeatChosen.Location = new Point(20, 68);
            lblSeatChosen.Text = "Select seats matching your passenger count";

            pnlSeats.Location = new Point(20, 96);
            pnlSeats.AutoScroll = true;
            pnlSeats.BackColor = Color.White;
            pnlSeats.MouseEnter += (s, e) => pnlSeats.Focus();

            Label legend = UiKit.MakeLabel(
                "Gold Tint = VIP (Rows 1–2, 6 Seats/Block)   |   Blue Tint = Preferred (Rows 3–5)   |   White/Slate = Standard (Rows 6+)   |   Bright Gold = Selected   |   Gray = Taken",
                8.5F, FontStyle.Bold, UiKit.TextMuted, 20, 0);

            step4Panel.Controls.AddRange(new Control[] { lblSeatChosen, pnlSeats, legend });
            step4Panel.Resize += (s, e) =>
            {
                pnlSeats.Size = new Size(Math.Max(600, step4Panel.Width - 40), Math.Max(200, step4Panel.Height - 135));
                legend.Top = step4Panel.Height - 28;
            };

            pnlWizardBody.Controls.Add(step4Panel);
        }

        private void BuildStep5()
        {
            step5Panel = CreateStepContainer("Step 5 – Booking Summary",
                "Review flight, passengers, seats, discounts, taxes, and promo code before payment.");

            lblSummaryText.Font = new Font("Segoe UI", 9.5F);
            lblSummaryText.ForeColor = UiKit.TextDark;
            lblSummaryText.AutoSize = true;
            lblSummaryText.Location = new Point(20, 72);

            Label lblPromo = UiKit.MakeLabel("Promo Code (Try - helloworld):", 9F, FontStyle.Bold, UiKit.Navy, 20, 0);
            txtPromo.Width = 220;
            UiKit.StyleInput(txtPromo);
            txtPromo.TextChanged += (s, e) => RefreshBookingSummary();

            lblPromoStatus.Font = new Font("Segoe UI", 8.8F, FontStyle.Bold);
            lblPromoStatus.ForeColor = UiKit.TextMuted;
            lblPromoStatus.AutoSize = true;
            lblPromoStatus.Left = 250;

            step5Panel.Controls.AddRange(new Control[] { lblSummaryText, lblPromo, txtPromo, lblPromoStatus });
            step5Panel.Resize += (s, e) =>
            {
                lblPromo.Top = step5Panel.Height - 68;
                txtPromo.Top = step5Panel.Height - 44;
                txtPromo.Left = 20;
                lblPromoStatus.Top = step5Panel.Height - 38;
                lblPromoStatus.Left = 250;
            };

            pnlWizardBody.Controls.Add(step5Panel);
        }

        private void BuildStep6()
        {
            step6Panel = CreateStepContainer("Step 6 – Payment",
                "Select payment method, enter 9-digit reference number (+639), and attach optional proof image.");

            lblPaymentAmountDue.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblPaymentAmountDue.ForeColor = UiKit.Navy;
            lblPaymentAmountDue.AutoSize = true;
            lblPaymentAmountDue.Location = new Point(24, 72);

            step6Panel.Controls.Add(UiKit.MakeLabel("Payment Method", 9F, FontStyle.Bold, UiKit.TextMuted, 24, 112));
            cboMethod.Location = new Point(24, 134);
            cboMethod.Width = 240;
            cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
            cboMethod.Items.AddRange(new object[] { "GCash", "Maya", "Bank Transfer", "Cash" });
            cboMethod.SelectedIndex = 0;
            UiKit.StyleInput(cboMethod);

            step6Panel.Controls.Add(UiKit.MakeLabel("Payment Reference No. (+639 + 9 digits only)", 9F, FontStyle.Bold, UiKit.TextMuted, 24, 174));
            Label lblPrefix = new Label
            {
                Text = "+639",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = UiKit.Navy,
                BackColor = Color.FromArgb(241, 245, 249),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(24, 196),
                Size = new Size(48, 25)
            };
            txtReference.Location = new Point(74, 196);
            txtReference.Width = 190;
            txtReference.MaxLength = 9;
            txtReference.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                    e.Handled = true;
            };
            UiKit.StyleInput(txtReference);

            step6Panel.Controls.Add(UiKit.MakeLabel("Payment Proof Image", 9F, FontStyle.Bold, UiKit.TextMuted, 24, 236));
            txtProofPath.Location = new Point(24, 258);
            txtProofPath.Width = 340;
            txtProofPath.ReadOnly = true;
            UiKit.StyleInput(txtProofPath);

            Button btnBrowseProof = UiKit.MakeButton("Select Image...", 370, 256, 98, 28, false);
            btnBrowseProof.Click += (s, e) =>
            {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp";
                    if (ofd.ShowDialog(this) == DialogResult.OK)
                    {
                        txtProofPath.Text = ofd.FileName;
                        LoadProofImage(ofd.FileName);
                    }
                }
            };

            picProofPreview.Location = new Point(495, 112);
            picProofPreview.Size = new Size(270, 210);
            picProofPreview.BorderStyle = BorderStyle.FixedSingle;
            picProofPreview.SizeMode = PictureBoxSizeMode.Zoom;
            picProofPreview.BackColor = Color.FromArgb(248, 250, 252);

            step6Panel.Controls.Add(UiKit.MakeLabel("Proof Preview", 9F, FontStyle.Bold, UiKit.TextMuted, 495, 90));

            Button btnSubmitPay = UiKit.MakeButton("Submit Payment & Generate Receipt", 24, 306, 290, 44, true);
            btnSubmitPay.Click += (s, e) => ConfirmPayment();

            step6Panel.Controls.AddRange(new Control[]
            {
                lblPaymentAmountDue, cboMethod, lblPrefix, txtReference,
                txtProofPath, btnBrowseProof, picProofPreview, btnSubmitPay
            });

            pnlWizardBody.Controls.Add(step6Panel);
        }

        private void LoadProofImage(string path)
        {
            if (picProofPreview.Image != null)
            {
                picProofPreview.Image.Dispose();
                picProofPreview.Image = null;
            }
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                using (Image temp = Image.FromFile(path))
                {
                    picProofPreview.Image = new Bitmap(temp);
                }
            }
        }

        private void GoToStep(int step)
        {
            if (step < 1) step = 1;
            if (step > 6) step = 6;
            currentStep = step;

            step1Panel.Visible = currentStep == 1;
            step2Panel.Visible = currentStep == 2;
            step3Panel.Visible = currentStep == 3;
            step4Panel.Visible = currentStep == 4;
            step5Panel.Visible = currentStep == 5;
            step6Panel.Visible = currentStep == 6;

            btnBack.Enabled = currentStep > 1;
            btnNext.Visible = currentStep < 6;
            btnNext.Text = currentStep == 5 ? "Proceed to Payment →" : "Next Step →";

            if (currentStep == 2) OnPassengerQuantityChanged();
            if (currentStep == 3) RebuildPassengerForms();
            if (currentStep == 4) { BuildSeatMap(); RefreshSeatColors(); }
            if (currentStep == 5) RefreshBookingSummary();
            if (currentStep == 6)
            {
                FareBreakdown f = GetCurrentFare();
                lblPaymentAmountDue.Text = "Final Payment Amount Due: " + PassengerStore.Money(f.Total);
            }

            pnlStepIndicator.Invalidate();
        }

        private void HandleNextClicked()
        {
            string err = ValidateCurrentStep(currentStep);
            if (err != null)
            {
                MessageBox.Show(err, "Step " + currentStep + " Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            GoToStep(currentStep + 1);
        }

        private string ValidateCurrentStep(int step)
        {
            if (step == 1)
            {
                if (current == null) return "Please select a flight first.";
            }
            else if (step == 2)
            {
                int total = TotalPassengers();
                if (total <= 0) return "Select at least 1 passenger.";
                if (total > PassengerStore.MaxPassengersPerBooking)
                    return "Maximum 15 passengers per reservation only.";
            }
            else if (step == 3)
            {
                for (int i = 0; i < paxEntries.Count; i++)
                {
                    PassengerFormEntry p = paxEntries[i];
                    string tag = "Passenger " + (i + 1);
                    if (string.IsNullOrWhiteSpace(p.FirstName.Text)) return tag + ": First Name is required.";
                    if (string.IsNullOrWhiteSpace(p.LastName.Text)) return tag + ": Last Name is required.";
                    if (string.IsNullOrWhiteSpace(p.Nationality.Text)) return tag + ": Nationality is required.";

                    string docType = p.DocType.SelectedItem != null ? p.DocType.SelectedItem.ToString() : "Passport";
                    string hint;
                    if (!PassengerStore.ValidateIdFormat(docType, p.DocNumber.Text, out hint))
                        return tag + ": Invalid " + docType + " number. " + hint;

                    if (p.SeniorCitizen.Checked)
                    {
                        string scHint;
                        if (!PassengerStore.ValidateIdFormat("Senior Citizen ID", p.SeniorId.Text, out scHint))
                            return tag + ": Invalid Senior ID. " + scHint;
                    }

                    if (p.Pwd.Checked)
                    {
                        string pwdHint;
                        if (!PassengerStore.ValidateIdFormat("PWD ID", p.PwdId.Text, out pwdHint))
                            return tag + ": Invalid PWD ID. " + pwdHint;
                    }
                }
            }
            else if (step == 4)
            {
                int needed = TotalPassengers();
                if (selectedSeats.Count < needed)
                    return "Please select at least " + needed + " seat(s) for your passengers (" + selectedSeats.Count + " selected).";
            }
            return null;
        }

        public void EnsureFlightLoaded()
        {
            if (current == null)
            {
                List<FlightInfo> available = PassengerStore.SearchFlights(null, null, null);
                if (available.Count > 0)
                    StartReservation(available[0]);
            }
<<<<<<< HEAD
=======
            else
            {
                RefreshFlightDropdown();
            }
        }

        private void RefreshFlightDropdown()
        {
            suppressFlightCombo = true;
            cboFlightPicker.Items.Clear();
            List<FlightInfo> available = PassengerStore.SearchFlights(null, null, null);
            foreach (FlightInfo f in available) cboFlightPicker.Items.Add(f);
            if (current != null)
            {
                for (int i = 0; i < cboFlightPicker.Items.Count; i++)
                {
                    if (((FlightInfo)cboFlightPicker.Items[i]).FlightId == current.FlightId)
                    {
                        cboFlightPicker.SelectedIndex = i;
                        break;
                    }
                }
            }
            suppressFlightCombo = false;
        }

        private void BuildContent()
        {
            Panel bannerCard = new Panel
            {
                Location = new Point(20, 14),
                Size = new Size(1060, 54),
                BackColor = UiKit.Navy
            };
            Label lblSelectFlight = UiKit.MakeLabel("1. Select Flight:", 10.5F, FontStyle.Bold, UiKit.GoldBright, 16, 16);

            cboFlightPicker.Location = new Point(148, 13);
            cboFlightPicker.Size = new Size(680, 30);
            cboFlightPicker.DropDownStyle = ComboBoxStyle.DropDownList;
            UiKit.StyleInput(cboFlightPicker);
            cboFlightPicker.SelectedIndexChanged += (s, e) =>
            {
                if (suppressFlightCombo) return;
                FlightInfo chosen = cboFlightPicker.SelectedItem as FlightInfo;
                if (chosen != null && (current == null || chosen.FlightId != current.FlightId))
                    StartReservation(chosen);
            };

            bannerCard.Controls.AddRange(new Control[] { lblSelectFlight, cboFlightPicker, btnBrowseFlights });
            pnlContent.Controls.Add(bannerCard);

            Panel pnlLeftCol = MakeCard(0, 0, 360, 645, "2. Passenger Quantity & 3. Passenger Info");

            Panel pnlQtyBox = new Panel
            {
                Location = new Point(16, 42),
                Size = new Size(328, 86),
                BackColor = Color.FromArgb(248, 250, 252)
            };
            pnlQtyBox.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(p, 0, 0, pnlQtyBox.Width - 1, pnlQtyBox.Height - 1);
            };

            pnlQtyBox.Controls.Add(UiKit.MakeLabel("Adults (12+ yrs)", 8.5F, FontStyle.Bold, UiKit.TextDark, 12, 10));
            nudAdults.Location = new Point(12, 32);
            nudAdults.Size = new Size(85, 28);
            nudAdults.Minimum = 1;
            nudAdults.Maximum = 6;
            nudAdults.Value = 2;
            UiKit.StyleInput(nudAdults);

            pnlQtyBox.Controls.Add(UiKit.MakeLabel("Children (2-11 yrs)", 8.5F, FontStyle.Bold, UiKit.TextDark, 112, 10));
            nudChildren.Location = new Point(112, 32);
            nudChildren.Size = new Size(85, 28);
            nudChildren.Minimum = 0;
            nudChildren.Maximum = 5;
            nudChildren.Value = 3;
            UiKit.StyleInput(nudChildren);

            lblTotalPaxBadge.Location = new Point(212, 24);
            lblTotalPaxBadge.Size = new Size(104, 42);
            lblTotalPaxBadge.BackColor = UiKit.GoldBright;
            lblTotalPaxBadge.ForeColor = UiKit.Navy;
            lblTotalPaxBadge.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblTotalPaxBadge.TextAlign = ContentAlignment.MiddleCenter;
            lblTotalPaxBadge.Text = "5 Passengers";

            pnlQtyBox.Controls.AddRange(new Control[] { nudAdults, nudChildren, lblTotalPaxBadge });
            pnlLeftCol.Controls.Add(pnlQtyBox);

            nudAdults.ValueChanged += (s, e) => OnPassengerQuantityChanged();
            nudChildren.ValueChanged += (s, e) => OnPassengerQuantityChanged();

            pnlPaxList.Location = new Point(16, 138);
            pnlPaxList.Size = new Size(328, 490);
            pnlPaxList.AutoScroll = true;
            pnlPaxList.BackColor = Color.White;
            pnlLeftCol.Controls.Add(pnlPaxList);

            Panel pnlSeatCard = MakeCard(0, 0, 410, 645, "4. Seat Selection");
            lblSeatChosen.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblSeatChosen.ForeColor = UiKit.Gold;
            lblSeatChosen.AutoSize = true;
            lblSeatChosen.Location = new Point(16, 40);
            lblSeatChosen.Text = "Select seats for your passengers";
            pnlSeatCard.Controls.Add(lblSeatChosen);

            pnlSeats.Location = new Point(14, 66);
            pnlSeats.Size = new Size(382, 535);
            pnlSeats.AutoScroll = true;
            pnlSeats.BackColor = Color.White;
            pnlSeats.MouseEnter += (s, e) => pnlSeats.Focus();
            pnlSeatCard.Controls.Add(pnlSeats);

            Label legend = UiKit.MakeLabel("Blue = Economy   Cream = VIP (6-Seat Suite)   Gold = Selected   Gray = Taken", 7.8F, FontStyle.Regular, UiKit.TextMuted, 14, 613);
            pnlSeatCard.Controls.Add(legend);

            Panel pnlPay = MakeCard(0, 0, 310, 645, "5. Consolidated Payment");
            int fy = 44;
            AddFareRow(pnlPay, "Base fare", lblBase, ref fy);
            AddFareRow(pnlPay, "Child discount (20%)", lblChildDisc, ref fy);
            AddFareRow(pnlPay, "Taxes (12%)", lblTaxes, ref fy);
            AddFareRow(pnlPay, "Service fees", lblFees, ref fy);
            AddFareRow(pnlPay, "Promo discount", lblPromoDisc, ref fy);

            Panel line = new Panel { Location = new Point(16, fy), Size = new Size(276, 1), BackColor = UiKit.Border };
            pnlPay.Controls.Add(line);
            fy += 10;

            AddFareRow(pnlPay, "TOTAL GROUP FARE", lblTotal, ref fy);
            lblTotal.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblTotal.ForeColor = UiKit.Navy;

            fy += 10;
            pnlPay.Controls.Add(UiKit.MakeLabel("Promo code (try AERO10)", 8.5F, FontStyle.Bold, UiKit.TextMuted, 16, fy));
            txtPromo.Location = new Point(16, fy + 20);
            txtPromo.Width = 276;
            UiKit.StyleInput(txtPromo);
            txtPromo.TextChanged += (s, e) => UpdateFare();
            pnlPay.Controls.Add(txtPromo);
            fy += 58;

            pnlPay.Controls.Add(UiKit.MakeLabel("Payment method (One payment)", 8.5F, FontStyle.Bold, UiKit.TextMuted, 16, fy));
            cboMethod.Location = new Point(16, fy + 20);
            cboMethod.Width = 276;
            cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
            cboMethod.Items.AddRange(new object[] { "GCash", "Maya", "Credit / Debit Card", "Online Banking" });
            cboMethod.SelectedIndex = 0;
            UiKit.StyleInput(cboMethod);
            pnlPay.Controls.Add(cboMethod);
            fy += 58;

            pnlPay.Controls.Add(UiKit.MakeLabel("Account / Reference number", 8.5F, FontStyle.Bold, UiKit.TextMuted, 16, fy));
            txtReference.Location = new Point(16, fy + 20);
            txtReference.Width = 276;
            UiKit.StyleInput(txtReference);
            pnlPay.Controls.Add(txtReference);
            fy += 66;

            Button btnPay = UiKit.MakeButton("Pay & Generate Tickets", 16, fy, 276, 46, true);
            btnPay.Click += (s, e) => ConfirmPayment();
            Button btnCancel = UiKit.MakeButton("Reset Form", 16, fy + 56, 276, 38, false);
            btnCancel.Click += (s, e) => CancelReservation();
            pnlPay.Controls.Add(btnPay);
            pnlPay.Controls.Add(btnCancel);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                ColumnCount = 3,
                RowCount = 1,
                Location = new Point(20, 78),
                BackColor = UiKit.Bg
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Panel[] cards = { pnlLeftCol, pnlSeatCard, pnlPay };
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Dock = DockStyle.Fill;
                cards[i].Margin = new Padding(0, 0, i == cards.Length - 1 ? 0 : 14, 0);
                layout.Controls.Add(cards[i], i, 0);
            }

            pnlContent.Controls.Add(layout);
            pnlContent.AutoScrollMinSize = new Size(1060, 745);

            Action fitLayout = () =>
            {
                int w = Math.Max(1020, pnlContent.ClientSize.Width - 40);
                int h = Math.Max(645, pnlContent.ClientSize.Height - 96);
                bannerCard.Width = w;
                btnBrowseFlights.Left = bannerCard.Width - btnBrowseFlights.Width - 16;
                cboFlightPicker.Width = Math.Max(300, btnBrowseFlights.Left - cboFlightPicker.Left - 14);
                layout.Size = new Size(w, h);
                pnlQtyBox.Width = pnlLeftCol.Width - 32;
                lblTotalPaxBadge.Left = pnlQtyBox.Width - lblTotalPaxBadge.Width - 10;
                pnlPaxList.Size = new Size(pnlLeftCol.Width - 32, pnlLeftCol.Height - 154);
                pnlSeats.Size = new Size(pnlSeatCard.Width - 28, pnlSeatCard.Height - 116);
                legend.Top = pnlSeatCard.Height - 30;
                line.Width = pnlPay.Width - 32;
                txtPromo.Width = pnlPay.Width - 32;
                cboMethod.Width = pnlPay.Width - 32;
                txtReference.Width = pnlPay.Width - 32;
                btnPay.Width = pnlPay.Width - 32;
                btnCancel.Width = pnlPay.Width - 32;
            };
            pnlContent.Resize += (s, e) => fitLayout();
            pnlLeftCol.Resize += (s, e) => fitLayout();
            pnlSeatCard.Resize += (s, e) => fitLayout();
            pnlPay.Resize += (s, e) => fitLayout();
            fitLayout();
        }

        private Panel MakeCard(int x, int y, int w, int h, string title)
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

        private void AddFareRow(Panel parent, string label, Label value, ref int y)
        {
            parent.Controls.Add(UiKit.MakeLabel(label, 9F, FontStyle.Regular, UiKit.TextMuted, 16, y));
            value.AutoSize = false;
            value.TextAlign = ContentAlignment.TopRight;
            value.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            value.ForeColor = UiKit.TextDark;
            value.Size = new Size(135, 22);
            value.Location = new Point(155, y);
            value.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            value.Text = "-";
            parent.Controls.Add(value);
            y += 28;
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
        }

        public void StartReservation(FlightInfo flight)
        {
            ReleaseSeats();
<<<<<<< HEAD
            current = flight;
            selectedReturnFlight = null;
=======
            FlightInfo fresh = PassengerStore.Flights.FirstOrDefault(x => x.FlightId == flight.FlightId) ?? flight;
            current = fresh;
            isVipRoomMode = false;
            selectedVipRoom = 0;
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf

            nudAdults.Value = 1;
            nudChildren.Value = 0;
            txtPromo.Clear();
            txtReference.Clear();
            txtProofPath.Clear();
            LoadProofImage(null);
            cboMethod.SelectedIndex = 0;

            PopulateStep1Flights(true);
            RebuildPassengerForms();
            BuildSeatMap();
            GoToStep(1);
        }

        public void ReleaseSeats()
        {
            PassengerStore.UnlockSeats(selectedSeats);
            selectedSeats.Clear();
        }

        private int TotalPassengers()
        {
            return (int)nudAdults.Value + (int)nudChildren.Value;
        }

        private void OnPassengerQuantityChanged()
        {
            int total = TotalPassengers();
            if (total > PassengerStore.MaxPassengersPerBooking)
            {
                ShowMaxPaxMessage();
                if (nudChildren.Value > 0) nudChildren.Value--;
                else if (nudAdults.Value > 1) nudAdults.Value--;
                return;
            }

            if (nudChildren.Value > PassengerStore.MaxPassengersPerBooking - nudAdults.Value)
                nudChildren.Value = PassengerStore.MaxPassengersPerBooking - nudAdults.Value;

            while (selectedSeats.Count > total && selectedSeats.Count > 0)
            {
                SeatInfo last = selectedSeats[selectedSeats.Count - 1];
                PassengerStore.UnlockSeat(last);
                selectedSeats.RemoveAt(selectedSeats.Count - 1);
            }

            lblTotalPaxBadge.Text = "Total Passengers: " + total + " / 15  (Maximum 15 passengers per reservation)";
            SyncPassengerSeatAssignments();
            RefreshSeatColors();
        }

        private void RebuildPassengerForms()
        {
            int adults = (int)nudAdults.Value;
            int children = (int)nudChildren.Value;
            int total = adults + children;

            UserProfileInfo profile = PassengerStore.GetProfile(user);
            Dictionary<int, PassengerFormEntry> oldValues = paxEntries.ToDictionary(x => x.Index);
            pnlPaxList.SuspendLayout();
            pnlPaxList.Controls.Clear();
            paxEntries.Clear();

            int y = 4;
            int cardWidth = Math.Max(560, pnlPaxList.ClientSize.Width - 24);

            for (int i = 0; i < total; i++)
            {
                string pType = i < adults ? "Adult (12+)" : "Child (1-11)";
                Panel card = new Panel
                {
                    Location = new Point(2, y),
                    Size = new Size(cardWidth, 232),
                    BackColor = Color.FromArgb(248, 250, 252)
                };
                card.Paint += (s, e) =>
                {
                    using (Pen pen = new Pen(UiKit.Border))
                        e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                };

                Label lblHeader = UiKit.MakeLabel("Passenger " + (i + 1) + "  •  " + pType, 9.5F, FontStyle.Bold, UiKit.Navy, 12, 8);
                Label lblSeatTag = new Label
                {
                    Text = "Seat: Unassigned",
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    ForeColor = UiKit.Gold,
                    AutoSize = true,
                    Location = new Point(cardWidth - 150, 9)
                };

                TextBox txtFirst = new TextBox { Location = new Point(12, 48), Width = 175 };
                TextBox txtMiddle = new TextBox { Location = new Point(197, 48), Width = 155 };
                TextBox txtLast = new TextBox { Location = new Point(362, 48), Width = 185 };

                DateTimePicker dtpDob = new DateTimePicker
                {
                    Location = new Point(12, 96),
                    Width = 145,
                    Format = DateTimePickerFormat.Short,
                    MaxDate = DateTime.Today,
                    Value = i < adults ? DateTime.Today.AddYears(-28) : DateTime.Today.AddYears(-7)
                };

                ComboBox cboGender = new ComboBox
                {
                    Location = new Point(167, 96),
                    Width = 135,
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                cboGender.Items.AddRange(new object[] { "Male", "Female", "Other" });
                cboGender.SelectedIndex = 0;

                TextBox txtNat = new TextBox { Location = new Point(312, 96), Width = 145, Text = "Filipino" };

                ComboBox cboDoc = new ComboBox
                {
                    Location = new Point(12, 144),
                    Width = 175,
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                cboDoc.Items.AddRange(new object[] { "Passport", "National ID", "Driver's License", "School ID", "Birth Cert" });
                cboDoc.SelectedIndex = i < adults ? 0 : 3;

                TextBox txtDoc = new TextBox { Location = new Point(197, 144), Width = 185 };
                Label lblDocFormat = UiKit.MakeLabel("", 8F, FontStyle.Regular, UiKit.TextMuted, 392, 148);
                Action updateDocHint = () =>
                {
                    string selectedDoc = cboDoc.SelectedItem != null ? cboDoc.SelectedItem.ToString() : "Passport";
                    string hint;
                    PassengerStore.ValidateIdFormat(selectedDoc, "", out hint);
                    lblDocFormat.Text = hint;
                    txtDoc.Text = PassengerStore.FormatIdAutoDash(selectedDoc, txtDoc.Text);
                };
                cboDoc.SelectedIndexChanged += (s, e) => updateDocHint();
                ApplyAutoDashToTextBox(txtDoc, () => cboDoc.SelectedItem != null ? cboDoc.SelectedItem.ToString() : "Passport");
                updateDocHint();

                CheckBox chkSenior = new CheckBox
                {
                    Text = "Senior Citizen ID",
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    ForeColor = UiKit.Navy,
                    AutoSize = true,
                    Location = new Point(12, 192)
                };
                TextBox txtSeniorId = new TextBox
                {
                    Location = new Point(136, 190),
                    Width = 135,
                    Enabled = false
                };
                ApplyAutoDashToTextBox(txtSeniorId, () => "Senior Citizen ID");

                CheckBox chkPwd = new CheckBox
                {
                    Text = "PWD ID",
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    ForeColor = UiKit.Navy,
                    AutoSize = true,
                    Location = new Point(286, 192)
                };
                TextBox txtPwdId = new TextBox
                {
                    Location = new Point(368, 190),
                    Width = 185,
                    Enabled = false
                };
                ApplyAutoDashToTextBox(txtPwdId, () => "PWD ID");

                chkSenior.CheckedChanged += (s, e) =>
                {
                    txtSeniorId.Enabled = chkSenior.Checked;
                    if (chkSenior.Checked && chkPwd.Checked)
                    {
                        chkPwd.Checked = false;
                        txtPwdId.Clear();
                        txtPwdId.Enabled = false;
                    }
                    if (!chkSenior.Checked) txtSeniorId.Clear();
                    else txtSeniorId.Focus();
                };

                chkPwd.CheckedChanged += (s, e) =>
                {
                    txtPwdId.Enabled = chkPwd.Checked;
                    if (chkPwd.Checked && chkSenior.Checked)
                    {
                        chkSenior.Checked = false;
                        txtSeniorId.Clear();
                        txtSeniorId.Enabled = false;
                    }
                    if (!chkPwd.Checked) txtPwdId.Clear();
                    else txtPwdId.Focus();
                };

                foreach (Control c in new Control[] { txtFirst, txtMiddle, txtLast, dtpDob, cboGender, txtNat, cboDoc, txtDoc, txtSeniorId, txtPwdId })
                    UiKit.StyleInput(c);

                if (oldValues.TryGetValue(i, out PassengerFormEntry prev))
                {
                    txtFirst.Text = prev.FirstName.Text;
                    txtMiddle.Text = prev.MiddleName.Text;
                    txtLast.Text = prev.LastName.Text;
                    txtNat.Text = prev.Nationality.Text;
                    cboDoc.SelectedItem = prev.DocType.SelectedItem;
                    txtDoc.Text = prev.DocNumber.Text;
                    chkSenior.Checked = prev.SeniorCitizen.Checked;
                    txtSeniorId.Text = prev.SeniorId.Text;
                    chkPwd.Checked = prev.Pwd.Checked;
                    txtPwdId.Text = prev.PwdId.Text;
                    updateDocHint();
                }
                else if (i == 0 && profile != null)
                {
                    txtFirst.Text = profile.FirstName;
                    txtMiddle.Text = profile.MiddleName;
                    txtLast.Text = profile.LastName;
                    txtNat.Text = profile.Nationality;
                    if (cboDoc.Items.Contains(profile.DocumentType))
                        cboDoc.SelectedItem = profile.DocumentType;
                    else if (string.Equals(profile.DocumentType, "Birth Cert / School ID", StringComparison.OrdinalIgnoreCase))
                        cboDoc.SelectedItem = "School ID";
                    if (cboDoc.SelectedIndex < 0) cboDoc.SelectedIndex = 0;
                    txtDoc.Text = profile.DocumentNumber;
                    if (profile.DateOfBirth <= DateTime.Today) dtpDob.Value = profile.DateOfBirth;
                    updateDocHint();
                }

                card.Controls.AddRange(new Control[]
                {
                    lblHeader, lblSeatTag,
                    UiKit.MakeLabel("First Name *", 8F, FontStyle.Bold, UiKit.TextMuted, 12, 31), txtFirst,
                    UiKit.MakeLabel("Middle Name", 8F, FontStyle.Bold, UiKit.TextMuted, 197, 31), txtMiddle,
                    UiKit.MakeLabel("Last Name *", 8F, FontStyle.Bold, UiKit.TextMuted, 362, 31), txtLast,
                    UiKit.MakeLabel("Date of Birth *", 8F, FontStyle.Bold, UiKit.TextMuted, 12, 79), dtpDob,
                    UiKit.MakeLabel("Gender", 8F, FontStyle.Bold, UiKit.TextMuted, 167, 79), cboGender,
                    UiKit.MakeLabel("Nationality *", 8F, FontStyle.Bold, UiKit.TextMuted, 312, 79), txtNat,
                    UiKit.MakeLabel("ID Type *", 8F, FontStyle.Bold, UiKit.TextMuted, 12, 127), cboDoc,
                    UiKit.MakeLabel("ID Number *", 8F, FontStyle.Bold, UiKit.TextMuted, 197, 127), txtDoc, lblDocFormat,
                    chkSenior, txtSeniorId, chkPwd, txtPwdId
                });

                pnlPaxList.Controls.Add(card);
                paxEntries.Add(new PassengerFormEntry
                {
                    Index = i,
                    Type = pType,
                    FirstName = txtFirst,
                    MiddleName = txtMiddle,
                    LastName = txtLast,
                    Dob = dtpDob,
                    Gender = cboGender,
                    Nationality = txtNat,
                    DocType = cboDoc,
                    DocNumber = txtDoc,
                    SeniorCitizen = chkSenior,
                    SeniorId = txtSeniorId,
                    Pwd = chkPwd,
                    PwdId = txtPwdId,
                    SeatTag = lblSeatTag
                });

                y += 242;
            }

            pnlPaxList.ResumeLayout(true);
            SyncPassengerSeatAssignments();
        }

        private void SyncPassengerSeatAssignments()
        {
            for (int i = 0; i < paxEntries.Count; i++)
            {
                paxEntries[i].SeatTag.Text = i < selectedSeats.Count
                    ? "Seat: " + selectedSeats[i].SeatNumber
                    : "Seat: Unassigned";
            }
        }

        private int SeatX(int baseSeatX, int col)
        {
            int aisleGap = col >= 3 ? 44 : 0;
            return baseSeatX + col * 62 + aisleGap;
        }

        private void BuildSeatMap()
        {
            if (current == null || current.Seats == null) return;
            pnlSeats.SuspendLayout();
            pnlSeats.Controls.Clear();
            seatButtons.Clear();

            int fuselageW = 442;
            int fuselageX = Math.Max(20, (pnlSeats.ClientSize.Width - fuselageW) / 2);
            int baseSeatX = fuselageX + 16;
            int sectionW = fuselageW - 32;
            int y = 20;

            string[] colLetters = { "A", "B", "C", "D", "E", "F" };
            for (int c = 0; c < 6; c++)
            {
                pnlSeats.Controls.Add(new Label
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

            pnlSeats.Controls.Add(new Label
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

            List<SeatInfo> vipLeftSeats = current.Seats
                .Where(s => s.Row >= 1 && s.Row <= 2 && s.Col >= 0 && s.Col <= 2)
                .OrderBy(s => s.Row)
                .ThenBy(s => s.Col)
                .ToList();

            List<SeatInfo> vipRightSeats = current.Seats
                .Where(s => s.Row >= 1 && s.Row <= 2 && s.Col >= 3 && s.Col <= 5)
                .OrderBy(s => s.Row)
                .ThenBy(s => s.Col)
                .ToList();

            int vipBoxW = 3 * 62 + 10;
            int vipBoxH = 100;
            int leftBoxX = SeatX(baseSeatX, 0) - 9;
            int rightBoxX = SeatX(baseSeatX, 3) - 9;

            pnlSeats.Controls.Add(BuildPassengerVipBox("VIP SEAT #1 (6 SEATS)", vipLeftSeats, leftBoxX, y, vipBoxW, vipBoxH, 0));
            pnlSeats.Controls.Add(BuildPassengerVipBox("VIP SEAT #2 (6 SEATS)", vipRightSeats, rightBoxX, y, vipBoxW, vipBoxH, 3));

            y += vipBoxH + 18;

            int maxRow = current.Seats.Count > 0 ? current.Seats.Max(s => s.Row) : PassengerStore.SeatRows;

            for (int row = 3; row <= maxRow; row++)
            {
                List<SeatInfo> rowSeats = current.Seats
                    .Where(s => s.Row == row && s.Col >= 0 && s.Col < 6)
                    .OrderBy(s => s.Col)
                    .ToList();

                if (row == 3)
                {
                    AddPassengerSectionDivider(baseSeatX, y, sectionW,
                        "PREFERRED  •  Rows 3–5  (+" + PassengerStore.Money(PassengerStore.PreferredSeatFee) + ")",
                        UiKit.Navy);
                    y += 28;
                }
                else if (row == 6)
                {
                    y += 8;
                    AddPassengerSectionDivider(baseSeatX, y, sectionW,
                        "STANDARD  •  Rows 6+  (Included)",
                        UiKit.TextMuted);
                    y += 28;
                }

                foreach (SeatInfo seat in rowSeats)
                {
                    SeatButton sb = new SeatButton(seat)
                    {
                        Size = new Size(54, 30),
                        Location = new Point(SeatX(baseSeatX, seat.Col), y)
                    };
                    sb.Click += SeatClicked;
                    sb.MouseEnter += (s, e) => pnlSeats.Focus();
                    seatButtons[seat] = sb;
                    pnlSeats.Controls.Add(sb);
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
            pnlSeats.Controls.Add(fuselage);
            fuselage.SendToBack();

            pnlSeats.ResumeLayout(true);
            pnlSeats.AutoScrollPosition = new Point(0, 0);
            RefreshSeatColors();
        }

        private void AddPassengerSectionDivider(int x, int y, int width, string text, Color color)
        {
            Panel strip = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(width, 22),
                BackColor = Color.FromArgb(241, 245, 249)
            };
            strip.Controls.Add(UiKit.MakeLabel(text, 8F, FontStyle.Bold, color, 8, 3));
            pnlSeats.Controls.Add(strip);
        }

        private Panel BuildPassengerVipBox(string title, List<SeatInfo> seats, int x, int y, int w, int h, int colOffset)
        {
            bool anyTaken = seats.Any(s =>
                s.SeatStatus == "Booked" ||
                (s.SeatStatus == "Locked" && s.LockedBy != user && s.LockedUntil.HasValue && s.LockedUntil.Value > DateTime.Now));
            bool allSelected = seats.Count > 0 && seats.All(s => selectedSeats.Contains(s));

            Panel vipBox = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                Cursor = anyTaken ? Cursors.Default : Cursors.Hand,
                BackColor = anyTaken ? Color.FromArgb(241, 245, 249) : (allSelected ? Color.FromArgb(254, 249, 195) : Color.FromArgb(255, 251, 235))
            };
            vipBox.Paint += (s, e) =>
            {
                Color border = anyTaken ? Color.FromArgb(148, 163, 184) : Color.FromArgb(217, 119, 6);
                using (Pen borderPen = new Pen(border, 2F))
                    e.Graphics.DrawRectangle(borderPen, 0, 0, vipBox.Width - 1, vipBox.Height - 1);
            };

            string statusTag = anyTaken ? " • TAKEN" : (allSelected ? " • YOURS (6)" : " • CLICK FOR 6");
            Label lblVipTitle = UiKit.MakeLabel(
                title + statusTag,
                7.6F, FontStyle.Bold,
                anyTaken ? Color.FromArgb(71, 85, 105) : Color.FromArgb(146, 64, 14),
                9, 5);
            lblVipTitle.Cursor = vipBox.Cursor;

            Action toggleVipBlock = () =>
            {
                if (seats.Count > 0)
                    ToggleVipBlockSelection(seats[0]);
            };
            vipBox.Click += (s, e) => toggleVipBlock();
            lblVipTitle.Click += (s, e) => toggleVipBlock();
            vipBox.Controls.Add(lblVipTitle);

            foreach (SeatInfo seat in seats)
            {
                int localCol = seat.Col - colOffset;
                int rowY = 26 + (seat.Row - 1) * 36;
                SeatButton sb = new SeatButton(seat)
                {
                    Size = new Size(54, 30),
                    Location = new Point(9 + localCol * 62, rowY)
                };
                sb.Click += SeatClicked;
                sb.MouseEnter += (s, e) => pnlSeats.Focus();
                seatButtons[seat] = sb;
                vipBox.Controls.Add(sb);
            }

            return vipBox;
        }

        private void ToggleVipBlockSelection(SeatInfo triggerSeat)
        {
            if (current == null || triggerSeat == null) return;

            bool isLeftSide = triggerSeat.Col <= 2;
            List<SeatInfo> vipBlock = current.Seats
                .Where(s => s.Row >= 1 && s.Row <= 2 && (isLeftSide ? s.Col <= 2 : s.Col >= 3))
                .OrderBy(s => s.Row)
                .ThenBy(s => s.Col)
                .ToList();

            bool blockSelected = vipBlock.Count > 0 && vipBlock.All(s => selectedSeats.Contains(s));

            if (blockSelected)
            {
                foreach (SeatInfo s in vipBlock)
                {
                    PassengerStore.UnlockSeat(s);
                    selectedSeats.Remove(s);
                }
            }
            else
            {
                foreach (SeatInfo s in vipBlock)
                {
                    bool lockedByOther = s.SeatStatus == "Locked" && s.LockedBy != user &&
                                         s.LockedUntil.HasValue && s.LockedUntil.Value > DateTime.Now;
                    if (s.SeatStatus == "Booked" || lockedByOther || !PassengerStore.TryLockSeat(s, user))
                    {
                        MessageBox.Show("One or more seats in this 6-seat VIP block are already taken.",
                            "VIP Block Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        BuildSeatMap();
                        return;
                    }
                    if (!selectedSeats.Contains(s))
                        selectedSeats.Add(s);
                }
            }

            SyncPassengerSeatAssignments();
            BuildSeatMap();
        }

        private void RefreshSeatColors()
        {
            if (current == null) return;
            foreach (KeyValuePair<SeatInfo, SeatButton> kv in seatButtons)
            {
                SeatInfo seat = kv.Key;
                SeatButton b = kv.Value;

                bool lockedByOther = seat.SeatStatus == "Locked" && seat.LockedBy != user &&
                                     seat.LockedUntil.HasValue && seat.LockedUntil.Value > DateTime.Now;

                b.Selected = selectedSeats.Contains(seat);
                b.Taken = !b.Selected && (seat.SeatStatus == "Booked" || lockedByOther);
                b.Cursor = b.Taken ? Cursors.Default : Cursors.Hand;
                b.Invalidate();
            }

            int needed = TotalPassengers();
            string chosenList = selectedSeats.Count == 0
                ? "None"
                : string.Join(", ", selectedSeats.Select(s => s.SeatNumber + (s.ExtraFee > 0 ? " (+" + PassengerStore.Money(s.ExtraFee) + ")" : "")).ToArray());
            lblSeatChosen.Text = "Seats Selected: " + selectedSeats.Count + " (Min " + needed + " pax)  •  " + chosenList;
        }

        private void SeatClicked(object sender, EventArgs e)
        {
            SeatButton clicked = (SeatButton)sender;
            if (clicked.Taken || current == null) return;
            SeatInfo seat = clicked.Seat;

            if (seat.Row <= 2)
            {
                ToggleVipBlockSelection(seat);
                return;
            }

            int needed = TotalPassengers();

            if (selectedSeats.Contains(seat))
            {
                PassengerStore.UnlockSeat(seat);
                selectedSeats.Remove(seat);
            }
            else
            {
<<<<<<< HEAD
                if (selectedSeats.Count >= needed)
                {
                    MessageBox.Show("You have already selected " + needed + " seat(s). Unselect one first to change.",
                        "Seat Limit Reached", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (!PassengerStore.TryLockSeat(seat, user))
=======
                if (isVipRoomMode) ReleaseSeats();

                if (selectedSeats.Contains(seat))
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
                {
                    MessageBox.Show("Seat is no longer available.", "Seat Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    RefreshSeatColors();
                    return;
                }
                selectedSeats.Add(seat);
            }

            SyncPassengerSeatAssignments();
            RefreshSeatColors();
        }

        private List<PassengerInfo> BuildPassengerListFromForm()
        {
            List<PassengerInfo> list = new List<PassengerInfo>();
            for (int i = 0; i < paxEntries.Count; i++)
            {
                PassengerFormEntry entry = paxEntries[i];
                list.Add(new PassengerInfo
                {
                    PassengerType = PassengerStore.ClassifyPassengerAge(entry.Dob.Value.Date),
                    FirstName = entry.FirstName.Text.Trim(),
                    MiddleName = entry.MiddleName.Text.Trim(),
                    LastName = entry.LastName.Text.Trim(),
                    DateOfBirth = entry.Dob.Value.Date,
                    Gender = entry.Gender.SelectedItem != null ? entry.Gender.SelectedItem.ToString() : "Other",
                    Nationality = entry.Nationality.Text.Trim(),
                    DocumentType = entry.DocType.SelectedItem != null ? entry.DocType.SelectedItem.ToString() : "Passport",
                    DocumentNumber = PassengerStore.FormatIdAutoDash(
                        entry.DocType.SelectedItem != null ? entry.DocType.SelectedItem.ToString() : "Passport",
                        entry.DocNumber.Text).Trim().ToUpperInvariant(),
                    IsSeniorCitizen = entry.SeniorCitizen.Checked,
                    SeniorIdNumber = PassengerStore.FormatIdAutoDash("Senior Citizen ID", entry.SeniorId.Text).Trim().ToUpperInvariant(),
                    IsPwd = entry.Pwd.Checked,
                    PwdIdNumber = PassengerStore.FormatIdAutoDash("PWD ID", entry.PwdId.Text).Trim().ToUpperInvariant(),
                    AssignedSeat = i < selectedSeats.Count ? selectedSeats[i] : null
                });
            }
            return list;
        }

        private FareBreakdown GetCurrentFare()
        {
            List<PassengerInfo> pax = BuildPassengerListFromForm();
            return PassengerStore.CalculateDetailedFare(
                current, selectedReturnFlight, selectedSeats, pax, txtPromo.Text);
        }

        private void RefreshBookingSummary()
        {
            if (current == null) return;
            List<PassengerInfo> pax = BuildPassengerListFromForm();
            FareBreakdown fare = PassengerStore.CalculateDetailedFare(
                current, selectedReturnFlight, selectedSeats, pax, txtPromo.Text);

            bool promoApplied = string.Equals((txtPromo.Text ?? "").Trim(), PassengerStore.PromoCode, StringComparison.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(txtPromo.Text))
                lblPromoStatus.Text = "";
            else if (promoApplied)
                lblPromoStatus.Text = "✓ HELLOWORLD applied (10% discount)";
            else
                lblPromoStatus.Text = "Invalid promo code";

            string paxLines = string.Join("\r\n", pax.Select((p, idx) =>
                "  " + (idx + 1) + ". " + p.FullName + " [" + p.PassengerType + "] — Seat: " +
                (p.AssignedSeat != null ? p.AssignedSeat.SeatNumber + " (" + p.AssignedSeat.SeatClass + ")" : "None") +
                " — " + p.AppliedDiscountLabel).ToArray());

            string reservedAll = selectedSeats.Count > 0
                ? string.Join(", ", selectedSeats.Select(s => s.SeatNumber).ToArray())
                : "None";

            lblSummaryText.Text =
                "FLIGHT: " + current.FlightNumber + " (" + current.Airline + ")  |  " + current.Origin.City + " → " + current.Destination.City +
                "  |  " + current.Departure.ToString("MMM dd, yyyy hh:mm tt") +
                "\r\nRESERVED SEATS (" + selectedSeats.Count + "): " + reservedAll +
                "\r\n\r\nPASSENGERS:\r\n" + paxLines +
                "\r\n\r\nFARE SUMMARY:\r\n" +
                "  Base Fare:             " + PassengerStore.Money(fare.BaseAmount) + "\r\n" +
                "  Seat Fees:             " + PassengerStore.Money(fare.SeatUpgradeFees) + "\r\n" +
                "  Child Discount:        -" + PassengerStore.Money(fare.ChildDiscount) + "\r\n" +
                "  Senior Discount:       -" + PassengerStore.Money(fare.SeniorDiscount) + "\r\n" +
                "  PWD Discount:          -" + PassengerStore.Money(fare.PwdDiscount) + "\r\n" +
                "  Promo Discount:        -" + PassengerStore.Money(fare.PromoDiscount) + "\r\n" +
                "  Taxes & Service Fees:  " + PassengerStore.Money(fare.Taxes + fare.Fees) + "\r\n" +
                "  TOTAL PAYABLE:         " + PassengerStore.Money(fare.Total);
        }

        private void ConfirmPayment()
        {
            for (int s = 1; s <= 4; s++)
            {
<<<<<<< HEAD
                string stepErr = ValidateCurrentStep(s);
                if (stepErr != null)
=======
                MessageBox.Show(error, "Incomplete Booking Details", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            FareBreakdown fare = PassengerStore.CalculateGroupFare(
                current, isVipRoomMode, (int)nudAdults.Value, (int)nudChildren.Value, txtPromo.Text);
            string method = cboMethod.SelectedItem.ToString();
            string reference = txtReference.Text.Trim();

            if (!PassengerStore.ProcessPayment(method, reference, fare.Total, out string message))
            {
                DialogResult r = MessageBox.Show(message + "\r\n\r\nRetry payment, or cancel the reservation?",
                    "Payment Failed", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning);
                if (r == DialogResult.Cancel) CancelReservation();
                return;
            }

            List<PassengerInfo> passengers = new List<PassengerInfo>();
            for (int i = 0; i < paxEntries.Count; i++)
            {
                PassengerFormEntry entry = paxEntries[i];
                passengers.Add(new PassengerInfo
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
                {
                    MessageBox.Show(stepErr, "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    GoToStep(s);
                    return;
                }
            }

<<<<<<< HEAD
            if (!Regex.IsMatch(txtReference.Text.Trim(), @"^\d{9}$"))
            {
                MessageBox.Show("Enter 9 digits only after +639 (example: 171234567).", "Reference Number Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            List<PassengerInfo> passengers = BuildPassengerListFromForm();
            FareBreakdown fare = PassengerStore.CalculateDetailedFare(
                current, selectedReturnFlight, selectedSeats, passengers, txtPromo.Text);

            string method = cboMethod.SelectedItem.ToString();
            string reference = "+639" + txtReference.Text.Trim();
            string proof = txtProofPath.Text.Trim();

            string msg;
            if (!PassengerStore.ProcessPayment(method, reference, fare.Total, out msg))
            {
                MessageBox.Show(msg, "Payment Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            BookingInfo booking = PassengerStore.SubmitReservationPendingApproval(
                user, current, selectedReturnFlight, selectedSeats, passengers, fare, method, reference, proof);
=======
            BookingInfo booking;
            try
            {
                booking = PassengerStore.CompleteGroupBooking(
                    user, current, isVipRoomMode, selectedVipRoom, selectedSeats, passengers, fare, method, reference);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not complete booking in database: " + ex.Message,
                    "Booking Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf

            selectedSeats.Clear();

            using (BookingConfirmationForm dlg = new BookingConfirmationForm(booking))
                dlg.ShowDialog(this);

            if (current != null) StartReservation(current);
            if (BookingCompleted != null) BookingCompleted(booking);
        }

        private void CancelReservation()
        {
            if (current != null) StartReservation(current);
            if (ReservationCancelled != null) ReservationCancelled();
        }
    }

    public class SeatButton : Control
    {
        public SeatInfo Seat { get; private set; }
        public bool Selected { get; set; }
        public bool Taken { get; set; }
        private bool hover;

        public SeatButton(SeatInfo seat)
        {
            Seat = seat;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.2F, FontStyle.Bold);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);

            bool vip = Seat.SeatClass == "VIP";
            bool pref = Seat.SeatClass == "Preferred";

            Color fill, border, text;
            if (Selected)
            {
                fill = UiKit.GoldBright;
                border = UiKit.Gold;
                text = UiKit.Navy;
            }
            else if (Taken)
            {
                fill = Color.FromArgb(226, 232, 240);
                border = Color.FromArgb(203, 213, 225);
                text = Color.FromArgb(148, 163, 184);
            }
            else if (vip)
            {
                fill = hover ? Color.FromArgb(253, 230, 138) : Color.FromArgb(254, 243, 199);
                border = UiKit.Gold;
                text = UiKit.Navy;
            }
            else if (pref)
            {
                fill = hover ? Color.FromArgb(191, 219, 254) : Color.FromArgb(239, 246, 255);
                border = Color.FromArgb(96, 165, 250);
                text = UiKit.Navy;
            }
            else
            {
                fill = hover ? Color.FromArgb(241, 245, 249) : Color.White;
                border = Color.FromArgb(148, 163, 184);
                text = UiKit.TextDark;
            }

            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            int d = 8;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(r.X, r.Y, d, d, 180, 90);
                path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                using (Pen p = new Pen(border, 1.5F)) g.DrawPath(p, path);
            }

            using (SolidBrush tb = new SolidBrush(text))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(Seat.SeatNumber, Font, tb, new RectangleF(0, 0, Width, Height), sf);
        }
    }

    public class MyBookingsTab : UserControl
    {
        public event Action NewBookingRequested;

        private readonly string user;
        private readonly DataGridView dgv = new DataGridView();
        private readonly Label lblDetails = new Label();
        private readonly Button btnTicket;
        private readonly Button btnReceipt;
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

            Panel pnlDetails = new Panel { Dock = DockStyle.Bottom, Height = 165, BackColor = Color.White };
            pnlDetails.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, 0, pnlDetails.Width, 0);
            };
            pnlDetails.Controls.Add(UiKit.MakeLabel("Booking Details, Receipt PDF & Ticket Button", 11F, FontStyle.Bold, UiKit.Navy, 24, 12));
            lblDetails.Font = new Font("Segoe UI", 9.5F);
            lblDetails.ForeColor = UiKit.TextMuted;
            lblDetails.Location = new Point(24, 40);
            lblDetails.Size = new Size(690, 115);
            lblDetails.Text = "No bookings yet. Click \"+ Reserve New Flight\" to start a reservation.";

            btnReceipt = UiKit.MakeButton("Open Receipt PDF", 0, 36, 215, 38, false);
            btnTicket = UiKit.MakeButton("Ticket: Pending / Processing", 0, 82, 215, 38, true);

            btnReceipt.Anchor = btnTicket.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnReceipt.Enabled = btnTicket.Enabled = false;

            btnReceipt.Click += (s, e) => OpenReceiptPdf();
            btnTicket.Click += (s, e) => OpenTicketPdfs();

            pnlDetails.Resize += (s, e) =>
            {
                int rx = pnlDetails.Width - 215 - 24;
                btnReceipt.Left = btnTicket.Left = rx;
            };
            pnlDetails.Controls.AddRange(new Control[] { lblDetails, btnReceipt, btnTicket });

            Controls.Add(gridHost);
            Controls.Add(pnlDetails);
            Controls.Add(pnlTop);

            RefreshList(null);
        }

        public void RefreshList(BookingInfo select)
        {
            dgv.Rows.Clear();
            List<BookingInfo> items = PassengerStore.BookingsFor(user);
            foreach (BookingInfo b in items)
            {
                string paxLabel = b.Passengers.Count + " Pax";
                string statusText = b.ReservationStatus + " (" + b.TicketStatus + ")";

                int idx = dgv.Rows.Add(
                    b.PnrCode,
                    b.Flight.FlightNumber,
                    b.Flight.Origin.City + " → " + b.Flight.Destination.City,
                    b.Flight.Departure.ToString("ddd, MMM d  h:mm tt"),
                    paxLabel,
                    PassengerStore.Money(b.Fare.Total),
                    b.PaymentStatus,
                    statusText);
                dgv.Rows[idx].Tag = b;
                if (select != null && b.ReservationId == select.ReservationId) dgv.Rows[idx].Selected = true;
            }

            if (select == null) dgv.ClearSelection();
            ShowDetails();
        }

        private BookingInfo Selected()
        {
            if (dgv.SelectedRows.Count == 0) return null;
            return dgv.SelectedRows[0].Tag as BookingInfo;
        }

        private void ShowDetails()
        {
            BookingInfo b = Selected();
            if (b == null)
            {
                btnReceipt.Enabled = btnTicket.Enabled = false;
                btnTicket.Text = "Ticket: Pending / Processing";
                return;
            }

            btnReceipt.Enabled = !string.IsNullOrWhiteSpace(b.ReceiptPdfPath);

            if (b.IsTicketReleased)
            {
                btnTicket.Enabled = true;
                btnTicket.Text = "View Ticket PDF";
            }
            else if (string.Equals(b.ReservationStatus, "Rejected", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(b.ReservationStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                btnTicket.Enabled = false;
                btnTicket.Text = "Ticket: Not Issued";
            }
            else
            {
                btnTicket.Enabled = false;
                btnTicket.Text = "Ticket: Pending / Processing";
            }

            string paxSummary = string.Join(" | ", b.Passengers.Select(p =>
                p.FullName + " (" + p.PassengerType + ")" + (b.IsTicketReleased && !string.IsNullOrWhiteSpace(p.TicketNumber) ? " [" + p.TicketNumber + "]" : "")).ToArray());

<<<<<<< HEAD
=======
            string paxTickets = string.Join("   |   ", b.Passengers.Select(p =>
            {
                string seatCode = p.AssignedSeat != null ? p.AssignedSeat.SeatNumber : "-";
                return p.FullName + " [" + seatCode + " • " + p.TicketNumber + "]";
            }).ToArray());

>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
            lblDetails.Text =
                "PNR: " + b.PnrCode + "   |   Receipt: " + b.ReceiptNumber + "   |   24h Review Target By: " + b.ReviewDeadline.ToString("MMM dd hh:mm tt") + "\r\n" +
                "Reservation Status: " + b.ReservationStatus + "   |   Payment Status: " + b.PaymentStatus + "   |   Ticket Status: " + b.TicketStatus + "\r\n" +
                "Passengers: " + paxSummary + "\r\n" +
                (string.Equals(b.ReservationStatus, "Rejected", StringComparison.OrdinalIgnoreCase)
                    ? "Rejection Reason: " + b.RejectionReason
                    : (!b.IsTicketReleased ? "Ticket is Pending / Processing until admin confirms the reservation." : "Ticket is ready."));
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

            foreach (PassengerInfo p in b.Passengers)
            {
<<<<<<< HEAD
                if (string.IsNullOrWhiteSpace(p.TicketPdfPath) || !File.Exists(p.TicketPdfPath))
                    p.TicketPdfPath = Ticket.GeneratePdf(b, p);
                Passenger.OpenPdfFile(p.TicketPdfPath);
            }
        }
=======
                int x = area.Left, y = area.Top, w = area.Width;

                g.FillRectangle(navy, x, y, w, 72);
                g.DrawString("✈ AeroEase", title, Brushes.White, x + 16, y + 14);
                g.DrawString("E-TICKET (" + index + " OF " + totalCount + ")", label, gold, x + w - 185, y + 26);
                y += 92;

                g.DrawString("BOOKING REFERENCE (PNR)", label, muted, x, y);
                g.DrawString(b.PnrCode, big, dark, x, y + 18);
                g.DrawString("INDIVIDUAL TICKET NO", label, muted, x + w / 2, y);
                g.DrawString(pax.TicketNumber, value, dark, x + w / 2, y + 20);
                y += 70;
                g.DrawLine(line, x, y, x + w, y); y += 16;

                g.DrawString(b.Flight.Origin.Code + "  →  " + b.Flight.Destination.Code, big, navy, x, y);
                g.DrawString(b.Flight.Origin.City + " to " + b.Flight.Destination.City, sub, muted, x, y + 32);
                y += 70;

                DrawPair(g, label, value, muted, dark, x, y, "PASSENGER", pax.FullName + " (" + pax.PassengerType + ")");
                DrawPair(g, label, value, muted, dark, x + w / 2, y, "FLIGHT", b.Flight.FlightNumber + "  (" + b.Flight.Aircraft + ")");
                y += 60;
                DrawPair(g, label, value, muted, dark, x, y, "DEPARTURE", b.Flight.Departure.ToString("ddd, MMM d yyyy  h:mm tt"));
                DrawPair(g, label, value, muted, dark, x + w / 2, y, "ARRIVAL", b.Flight.Arrival.ToString("h:mm tt"));
                y += 60;
                string seatCode = pax.AssignedSeat != null ? pax.AssignedSeat.SeatNumber : "-";
                string seatText = b.IsVipRoomBooking
                    ? seatCode + " (VIP Room " + b.VipRoomNumber + ")"
                    : seatCode + (pax.AssignedSeat != null ? " (" + pax.AssignedSeat.SeatClass + ")" : "");
                DrawPair(g, label, value, muted, dark, x, y, "ASSIGNED SEAT", seatText);
                DrawPair(g, label, value, muted, dark, x + w / 2, y, "TRAVEL DOCUMENT", pax.DocumentType + "  " + pax.DocumentNumber);
                y += 60;
                DrawPair(g, label, value, muted, dark, x, y, "STATUS", b.ReservationStatus);
                DrawPair(g, label, value, muted, dark, x + w / 2, y, "BOOKED ON", b.BookingDate.ToString("MMM d yyyy h:mm tt"));
                y += 80;

                g.DrawString("Please arrive at the airport at least 2 hours before departure and present this individual ticket with valid ID.", sub, muted, x, y);
            }
        }

        private static void DrawReceiptPage(Graphics g, Rectangle area, BookingInfo b)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Font title = new Font("Segoe UI", 22F, FontStyle.Bold))
            using (Font sub = new Font("Segoe UI", 9.5F))
            using (Font label = new Font("Segoe UI", 9F, FontStyle.Bold))
            using (Font value = new Font("Segoe UI", 11F))
            using (Font big = new Font("Segoe UI", 16F, FontStyle.Bold))
            using (SolidBrush navy = new SolidBrush(UiKit.Navy))
            using (SolidBrush gold = new SolidBrush(UiKit.GoldBright))
            using (SolidBrush muted = new SolidBrush(UiKit.TextMuted))
            using (SolidBrush dark = new SolidBrush(UiKit.TextDark))
            using (Pen line = new Pen(UiKit.Border, 1.5F))
            {
                int x = area.Left, y = area.Top, w = area.Width;

                g.FillRectangle(navy, x, y, w, 72);
                g.DrawString("✈ AeroEase", title, Brushes.White, x + 16, y + 14);
                g.DrawString("CONSOLIDATED RECEIPT", label, gold, x + w - 190, y + 26);
                y += 90;

                DrawPair(g, label, value, muted, dark, x, y, "RECEIPT NO", b.ReceiptNumber);
                DrawPair(g, label, value, muted, dark, x + w / 2, y, "DATE PAID", b.PaidAt.ToString("MMM d yyyy h:mm tt"));
                y += 56;
                DrawPair(g, label, value, muted, dark, x, y, "BOOKING CODE (PNR)", b.PnrCode);
                DrawPair(g, label, value, muted, dark, x + w / 2, y, "FLIGHT", b.Flight.FlightNumber + "  " + b.Flight.Origin.City + " → " + b.Flight.Destination.City);
                y += 56;
                DrawPair(g, label, value, muted, dark, x, y, "PAYMENT METHOD", b.PaymentMethod);
                DrawPair(g, label, value, muted, dark, x + w / 2, y, "REFERENCE", MaskedReference(b.PaymentReference));
                y += 62;

                g.DrawLine(line, x, y, x + w, y); y += 12;
                g.DrawString("PASSENGERS & TICKETS COVERED (" + b.Passengers.Count + " PASSENGERS)", label, navy, x, y);
                y += 24;

                foreach (PassengerInfo p in b.Passengers)
                {
                    string seatCode = p.AssignedSeat != null ? p.AssignedSeat.SeatNumber : "-";
                    g.DrawString("• " + p.FullName + " (" + p.PassengerType + ")  —  Seat " + seatCode + "  —  " + p.TicketNumber, sub, dark, x + 8, y);
                    y += 22;
                }

                y += 10;
                g.DrawLine(line, x, y, x + w, y); y += 14;

                DrawAmount(g, value, dark, x, y, w, "Base fare (" + (b.IsVipRoomBooking ? "VIP Room " + b.VipRoomNumber + " - 6 Seats" : b.Passengers.Count + " Passengers") + ")", PassengerStore.Money(b.Fare.BaseAmount)); y += 28;
                DrawAmount(g, value, dark, x, y, w, "Child discount", "-" + PassengerStore.Money(b.Fare.ChildDiscount)); y += 28;
                DrawAmount(g, value, dark, x, y, w, "Taxes (12%)", PassengerStore.Money(b.Fare.Taxes)); y += 28;
                DrawAmount(g, value, dark, x, y, w, "Service fees", PassengerStore.Money(b.Fare.Fees)); y += 28;
                DrawAmount(g, value, dark, x, y, w, "Promo discount", "-" + PassengerStore.Money(b.Fare.PromoDiscount)); y += 36;
                g.DrawLine(line, x, y, x + w, y); y += 12;
                DrawAmount(g, big, navy, x, y, w, "TOTAL PAID", PassengerStore.Money(b.Fare.Total)); y += 56;

                g.DrawString("One consolidated receipt issued for your group booking. Thank you for flying with AeroEase.", sub, muted, x, y);
            }
        }

        private static void DrawPair(Graphics g, Font label, Font value, Brush labelBrush, Brush valueBrush, int x, int y, string l, string v)
        {
            g.DrawString(l, label, labelBrush, x, y);
            g.DrawString(v, value, valueBrush, x, y + 18);
        }

        private static void DrawAmount(Graphics g, Font f, Brush brush, int x, int y, int w, string label, string amount)
        {
            g.DrawString(label, f, brush, x, y);
            using (StringFormat right = new StringFormat { Alignment = StringAlignment.Far })
                g.DrawString(amount, f, brush, new RectangleF(x, y, w, 30), right);
        }
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf
    }

    public class MyProfileTab : UserControl
    {
        public event Action StartBookingRequested;

        private readonly string user;
        private readonly TextBox txtFirst = new TextBox();
        private readonly TextBox txtLast = new TextBox();
        private readonly TextBox txtEmail = new TextBox();
        private readonly TextBox txtPhone = new TextBox();
        private readonly TextBox txtNationality = new TextBox();
        private readonly DateTimePicker dtpDob = new DateTimePicker();
        private readonly ComboBox cboDocType = new ComboBox();
        private readonly TextBox txtDocNo = new TextBox();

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

            pnlForm.Controls.Add(UiKit.MakeLabel("Passenger Profile & Default Booking Details", 11.5F, FontStyle.Bold, UiKit.Navy, 24, 18));
            pnlForm.Controls.Add(UiKit.MakeLabel("Saved details automatically pre-fill Passenger 1 whenever you reserve a flight.", 9F, FontStyle.Regular, UiKit.TextMuted, 24, 44));

            AddProfileField(pnlForm, "First Name", txtFirst, 24, 82, 260);
            AddProfileField(pnlForm, "Last Name", txtLast, 316, 82, 260);
            dtpDob.Format = DateTimePickerFormat.Short;
            dtpDob.MaxDate = DateTime.Today;
            AddProfileField(pnlForm, "Date of Birth", dtpDob, 608, 82, 260);

            AddProfileField(pnlForm, "Email Address", txtEmail, 24, 152, 260);
            AddProfileField(pnlForm, "Mobile Number (+639 + 9 digits)", txtPhone, 316, 152, 260);
            AddProfileField(pnlForm, "Nationality", txtNationality, 608, 152, 260);

            cboDocType.DropDownStyle = ComboBoxStyle.DropDownList;
            cboDocType.Items.AddRange(new object[] { "Passport", "National ID", "Driver's License", "School ID", "Birth Cert" });
            AddProfileField(pnlForm, "Default ID Type", cboDocType, 24, 222, 260);
            AddProfileField(pnlForm, "Default ID Number", txtDocNo, 316, 222, 260);

            Button btnSave = UiKit.MakeButton("Save Profile Changes", 24, 292, 210, 42, true);
            btnSave.Click += (s, e) => SaveProfile();
            pnlForm.Controls.Add(btnSave);

            Controls.AddRange(new Control[] { pnlHero, pnlStats, pnlForm });

            Resize += (s, e) =>
            {
                int w = Math.Max(820, ClientSize.Width - 48);
                pnlHero.Width = w;
                pnlStats.Width = w;
                pnlForm.Width = w;
            };

            RefreshProfile();
        }

        private void AddStatBlock(Panel parent, string title, Label valLabel, int x)
        {
            parent.Controls.Add(UiKit.MakeLabel(title, 8.5F, FontStyle.Bold, UiKit.TextMuted, x, 18));
            valLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            valLabel.ForeColor = UiKit.Navy;
            valLabel.AutoSize = true;
            valLabel.Location = new Point(x, 42);
            valLabel.Text = "0";
            parent.Controls.Add(valLabel);
        }

        private void AddProfileField(Panel parent, string label, Control input, int x, int y, int w)
        {
            parent.Controls.Add(UiKit.MakeLabel(label, 8.5F, FontStyle.Bold, UiKit.TextMuted, x, y));
            input.Location = new Point(x, y + 20);
            input.Width = w;
            UiKit.StyleInput(input);
            parent.Controls.Add(input);
        }

        public void RefreshProfile()
        {
            UserProfileInfo p = PassengerStore.GetProfile(user);
            lblProfileName.Text = p.FirstName + " " + p.LastName;
            lblProfileHandle.Text = "@" + p.Username + "   •   Verified AeroEase Passenger";

            txtFirst.Text = p.FirstName;
            txtLast.Text = p.LastName;
            txtEmail.Text = p.Email;
            txtPhone.Text = p.Phone;
            txtNationality.Text = p.Nationality;
            if (p.DateOfBirth <= DateTime.Today) dtpDob.Value = p.DateOfBirth;
            if (cboDocType.Items.Contains(p.DocumentType))
                cboDocType.SelectedItem = p.DocumentType;
            else if (string.Equals(p.DocumentType, "Birth Cert / School ID", StringComparison.OrdinalIgnoreCase))
                cboDocType.SelectedItem = "School ID";
            if (cboDocType.SelectedIndex < 0) cboDocType.SelectedIndex = 0;
            txtDocNo.Text = p.DocumentNumber;

            List<BookingInfo> list = PassengerStore.BookingsFor(user);
            lblStatBookings.Text = list.Count.ToString();
            lblStatTickets.Text = list.Where(b => b.IsTicketReleased).Sum(b => b.Passengers.Count).ToString();
            lblStatSpent.Text = PassengerStore.Money(list.Sum(b => b.Fare.Total));
        }

        private void SaveProfile()
        {
            if (txtFirst.Text.Trim().Length == 0 || txtLast.Text.Trim().Length == 0)
            {
                MessageBox.Show("Please enter your first and last name.", "Profile Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            UserProfileInfo p = PassengerStore.GetProfile(user);
            p.FirstName = txtFirst.Text.Trim();
            p.LastName = txtLast.Text.Trim();
            p.Email = txtEmail.Text.Trim();
            p.Phone = txtPhone.Text.Trim();
            p.Nationality = txtNationality.Text.Trim();
            p.DateOfBirth = dtpDob.Value.Date;
            p.DocumentType = cboDocType.SelectedItem.ToString();
            p.DocumentNumber = txtDocNo.Text.Trim();

            try
            {
                PassengerStore.SaveProfile(p);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to save profile in database: " + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            RefreshProfile();
            MessageBox.Show("Profile updated! Your details will now pre-fill Passenger 1 on new reservations.",
                "Profile Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    public class BookingConfirmationForm : Form
    {
        public BookingConfirmationForm(BookingInfo b)
        {
            Text = "AeroEase - Payment Submitted (Pending Approval)";
            Size = new Size(680, 560);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5F);

            Panel header = new Panel { Dock = DockStyle.Top, Height = 88, BackColor = UiKit.Navy };
            header.Controls.Add(UiKit.MakeLabel("✔  Payment Submitted — Pending Admin Approval", 15F, FontStyle.Bold, Color.White, 24, 14));
            header.Controls.Add(UiKit.MakeLabel("PNR: " + b.PnrCode + "   •   Receipt: " + b.ReceiptNumber + "   •   24h Review Target", 10F, FontStyle.Bold, UiKit.GoldBright, 26, 48));

            Panel body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(24), BackColor = Color.White };
            int y = 10;
            y = Section(body, "RESERVATION & PAYMENT SUMMARY", y,
                "Booking Reference", b.PnrCode,
                "Flight", b.Flight.FlightNumber + "   " + b.Flight.Origin.City + " → " + b.Flight.Destination.City,
<<<<<<< HEAD
                "Reservation Status", b.ReservationStatus,
                "Payment Status", b.PaymentStatus + " (" + b.PaymentMethod + ")",
                "Total Paid", PassengerStore.Money(b.Fare.Total),
                "Receipt PDF", b.ReceiptPdfPath,
                "Ticket Status", b.TicketStatus + " (Available after admin confirmation)");
=======
                "Departure", b.Flight.Departure.ToString("ddd, MMM d yyyy h:mm tt"),
                "Cabin / Seats", b.SeatSummary);

            body.Controls.Add(UiKit.MakeLabel("INDIVIDUAL E-TICKETS GENERATED (" + b.Passengers.Count + " TICKETS)", 8.5F, FontStyle.Bold, UiKit.Gold, 24, y));
            y += 22;
            foreach (PassengerInfo p in b.Passengers)
            {
                string seatCode = p.AssignedSeat != null ? p.AssignedSeat.SeatNumber : "-";
                body.Controls.Add(UiKit.MakeLabel(p.TicketNumber, 9.5F, FontStyle.Bold, UiKit.Navy, 24, y));
                body.Controls.Add(UiKit.MakeLabel(p.FullName + " (" + p.PassengerType + ")  —  Seat " + seatCode, 9.5F, FontStyle.Regular, UiKit.TextDark, 165, y));
                y += 24;
            }
            y += 14;

            Section(body, "7. CONSOLIDATED GROUP RECEIPT", y,
                "Receipt No", b.ReceiptNumber,
                "Payment", b.PaymentMethod + " — " + b.PaymentStatus,
                "Total Paid", PassengerStore.Money(b.Fare.Total));
>>>>>>> 8bd5319666d7b0d8f8d1ef38161cc6756bbaddaf

            Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 70, BackColor = UiKit.Bg };
            Button btnOpenReceipt = UiKit.MakeButton("Open Receipt PDF", 24, 14, 185, 40, true);
            Button btnClose = UiKit.MakeButton("Go to My Bookings", 476, 14, 165, 40, false);
            btnOpenReceipt.Click += (s, e) => Passenger.OpenPdfFile(b.ReceiptPdfPath);
            btnClose.Click += (s, e) => Close();
            footer.Controls.AddRange(new Control[] { btnOpenReceipt, btnClose });

            Controls.Add(body);
            Controls.Add(footer);
            Controls.Add(header);
        }

        private static int Section(Panel parent, string title, int y, params string[] pairs)
        {
            parent.Controls.Add(UiKit.MakeLabel(title, 8.5F, FontStyle.Bold, UiKit.Gold, 24, y));
            y += 22;
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                parent.Controls.Add(UiKit.MakeLabel(pairs[i], 9.5F, FontStyle.Regular, UiKit.TextMuted, 24, y));
                parent.Controls.Add(UiKit.MakeLabel(pairs[i + 1], 9.5F, FontStyle.Bold, UiKit.TextDark, 175, y));
                y += 28;
            }
            return y + 10;
        }
    }
}