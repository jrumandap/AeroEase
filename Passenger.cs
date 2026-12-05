using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Linq;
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

            reserveTab.BrowseFlightsRequested += () =>
            {
                searchTab.RunSearch();
                SelectSection(btnNavSearch, "Search Flights");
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
        public int Room { get; set; }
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
        public override string ToString()
        {
            return FlightNumber + "  |  " + Origin.City + " → " + Destination.City +
                   "  (" + Departure.ToString("MMM d, h:mm tt") + ")  -  " + PassengerStore.Money(BaseFare);
        }
    }

    public class PassengerInfo
    {
        public string PassengerType { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Nationality { get; set; }
        public string DocumentType { get; set; }
        public string DocumentNumber { get; set; }
        public SeatInfo AssignedSeat { get; set; }
        public string TicketNumber { get; set; }
        public string FullName { get { return FirstName + " " + LastName; } }
    }

    public class UserProfileInfo
    {
        public string Username { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Nationality { get; set; }
        public string DocumentType { get; set; }
        public string DocumentNumber { get; set; }
        public DateTime DateOfBirth { get; set; }
    }

    public class FareBreakdown
    {
        public decimal BaseAmount { get; set; }
        public decimal ChildDiscount { get; set; }
        public decimal Taxes { get; set; }
        public decimal Fees { get; set; }
        public decimal PromoDiscount { get; set; }
        public decimal Total { get { return Math.Max(0m, BaseAmount - ChildDiscount + Taxes + Fees - PromoDiscount); } }
    }

    public class BookingInfo
    {
        public int ReservationId { get; set; }
        public string PnrCode { get; set; }
        public DateTime BookingDate { get; set; }
        public string ReservationStatus { get; set; }
        public string Username { get; set; }
        public FlightInfo Flight { get; set; }
        public bool IsVipRoomBooking { get; set; }
        public int VipRoomNumber { get; set; }
        public List<SeatInfo> ReservedSeats { get; set; } = new List<SeatInfo>();
        public List<PassengerInfo> Passengers { get; set; } = new List<PassengerInfo>();
        public FareBreakdown Fare { get; set; } = new FareBreakdown();
        public string PaymentMethod { get; set; }
        public string PaymentReference { get; set; }
        public string PaymentStatus { get; set; }
        public string ReceiptNumber { get; set; }
        public DateTime PaidAt { get; set; }

        public int AdultCount { get { return Passengers.Count(p => p.PassengerType == "Adult"); } }
        public int ChildCount { get { return Passengers.Count(p => p.PassengerType == "Child"); } }
        public string SeatSummary
        {
            get
            {
                if (IsVipRoomBooking)
                    return "VIP Room " + VipRoomNumber + " (6 Seats: " + string.Join(", ", ReservedSeats.Select(s => s.SeatNumber).ToArray()) + ")";
                return string.Join(", ", Passengers.Where(p => p.AssignedSeat != null).Select(p => p.AssignedSeat.SeatNumber).ToArray());
            }
        }
    }

    public static class PassengerStore
    {
        public const decimal TaxRate = 0.12m;
        public const decimal ServiceFeePerPax = 350m;
        public const decimal VipMultiplier = 2.0m;
        public const decimal ChildDiscountRate = 0.20m;
        public const int TotalSeats = 160;
        public const int VipRooms = 4;
        public const int VipSeatsPerRoom = 6;
        public const int EconomyRows = 17;
        public const int EconomyColumns = 8;
        public const string PromoCode = "AERO10";

        private static readonly Random rng = new Random();

        public static List<AirportInfo> Airports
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

        public static FareBreakdown CalculateGroupFare(FlightInfo flight, bool isVipRoom, int adults, int children, string promo)
        {
            int totalPax = adults + children;
            if (totalPax <= 0) return new FareBreakdown();

            decimal unitRate = flight.BaseFare * (isVipRoom ? VipMultiplier : 1m);
            decimal baseAmount = isVipRoom ? (unitRate * VipSeatsPerRoom) : (unitRate * totalPax);
            decimal childDiscount = isVipRoom ? 0m : Math.Round(unitRate * children * ChildDiscountRate, 2);
            decimal netBase = baseAmount - childDiscount;

            decimal promoDiscount = string.Equals((promo ?? "").Trim(), PromoCode, StringComparison.OrdinalIgnoreCase)
                ? Math.Round(netBase * 0.10m, 2) : 0m;

            return new FareBreakdown
            {
                BaseAmount = baseAmount,
                ChildDiscount = childDiscount,
                Taxes = Math.Round(netBase * TaxRate, 2),
                Fees = ServiceFeePerPax * totalPax,
                PromoDiscount = promoDiscount
            };
        }

        public static bool ProcessPayment(string method, string reference, decimal amount, out string message)
        {
            if (reference.Trim().StartsWith("FAIL", StringComparison.OrdinalIgnoreCase))
            {
                message = "Payment declined by the payment gateway.";
                return false;
            }
            message = "Payment approved.";
            return true;
        }

        public static BookingInfo CompleteGroupBooking(string user, FlightInfo flight, bool isVipRoom, int vipRoomNumber,
            List<SeatInfo> reservedSeats, List<PassengerInfo> passengers, FareBreakdown fare, string method, string reference)
        {
            DateTime now = DateTime.Now;
            string dateTag = now.ToString("yyMMdd");
            string pnr = GenerateUniquePnr();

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
            dgv.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) RaiseReserve(); };

            Panel gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 0), BackColor = UiKit.Bg };
            gridHost.Controls.Add(dgv);

            Panel pnlDetails = new Panel { Dock = DockStyle.Bottom, Height = 132, BackColor = Color.White, Padding = new Padding(24, 12, 24, 12) };
            pnlDetails.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, 0, pnlDetails.Width, 0);
            };
            Label lblDetailsTitle = UiKit.MakeLabel("Step 1: Selected Flight Details", 11F, FontStyle.Bold, UiKit.Navy, 24, 12);
            lblDetails.Font = new Font("Segoe UI", 9.5F);
            lblDetails.ForeColor = UiKit.TextMuted;
            lblDetails.Location = new Point(24, 40);
            lblDetails.Size = new Size(680, 78);
            lblDetails.Text = "Select a flight (e.g., Manila → Boracay) from the list to view its schedule and fares.";
            btnReserve = UiKit.MakeButton("Proceed to Booking  →", 0, 42, 210, 44, true);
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
                int idx = dgv.Rows.Add(
                    f.FlightNumber,
                    f.Route,
                    f.Origin.City + " → " + f.Destination.City,
                    f.Departure.ToString("ddd, MMM d  h:mm tt"),
                    f.Arrival.ToString("h:mm tt"),
                    f.Aircraft,
                    PassengerStore.Money(f.BaseFare),
                    f.AvailableSeats + " left");
                dgv.Rows[idx].Tag = f;
            }

            dgv.ClearSelection();
            if (results.Count == 0)
                lblDetails.Text = "No flights found for your search. Try changing the route or date.";
            else
                lblDetails.Text = results.Count + " flight(s) available. Select a flight and click \"Proceed to Booking\".";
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

            TimeSpan dur = f.Arrival - f.Departure;
            lblDetails.Text =
                f.FlightNumber + "   " + f.Origin.City + " (" + f.Origin.Name + ")  →  " + f.Destination.City + " (" + f.Destination.Name + ")\r\n" +
                "Departs: " + f.Departure.ToString("dddd, MMM d yyyy h:mm tt") + "     Arrives: " + f.Arrival.ToString("h:mm tt") +
                "     Duration: " + (int)dur.TotalHours + "h " + dur.Minutes + "m\r\n" +
                "Economy Base Fare: " + PassengerStore.Money(f.BaseFare) + "/pax (20% off for Children)   |   Private VIP Room: 6-seat suite";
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
        public event Action BrowseFlightsRequested;

        private readonly string user;
        private FlightInfo current;
        private bool suppressFlightCombo;

        private bool isVipRoomMode;
        private int selectedVipRoom;
        private readonly List<SeatInfo> selectedSeats = new List<SeatInfo>();
        private readonly Dictionary<SeatInfo, SeatButton> seatButtons = new Dictionary<SeatInfo, SeatButton>();
        private readonly List<PassengerFormEntry> paxEntries = new List<PassengerFormEntry>();

        private readonly Panel pnlContent = new Panel();
        private readonly ComboBox cboFlightPicker = new ComboBox();
        private readonly Button btnBrowseFlights;

        private readonly NumericUpDown nudAdults = new NumericUpDown();
        private readonly NumericUpDown nudChildren = new NumericUpDown();
        private readonly Label lblTotalPaxBadge = new Label();
        private readonly Panel pnlPaxList = new Panel();

        private readonly Label lblSeatChosen = new Label();
        private readonly Panel pnlSeats = new Panel();

        private readonly Label lblBase = new Label();
        private readonly Label lblChildDisc = new Label();
        private readonly Label lblTaxes = new Label();
        private readonly Label lblFees = new Label();
        private readonly Label lblPromoDisc = new Label();
        private readonly Label lblTotal = new Label();
        private readonly TextBox txtPromo = new TextBox();
        private readonly ComboBox cboMethod = new ComboBox();
        private readonly TextBox txtReference = new TextBox();

        private class PassengerFormEntry
        {
            public int Index { get; set; }
            public string Type { get; set; }
            public TextBox FirstName { get; set; }
            public TextBox LastName { get; set; }
            public DateTimePicker Dob { get; set; }
            public TextBox Nationality { get; set; }
            public ComboBox DocType { get; set; }
            public TextBox DocNumber { get; set; }
            public Label SeatTag { get; set; }
        }

        public ReserveFlightTab(string username)
        {
            user = username;
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            pnlContent.Dock = DockStyle.Fill;
            pnlContent.AutoScroll = true;
            pnlContent.BackColor = UiKit.Bg;

            btnBrowseFlights = UiKit.MakeButton("Search / Filter Flights", 0, 10, 175, 34, false);
            btnBrowseFlights.BackColor = UiKit.GoldBright;
            btnBrowseFlights.ForeColor = UiKit.Navy;
            btnBrowseFlights.FlatAppearance.BorderColor = UiKit.GoldBright;
            btnBrowseFlights.Click += (s, e) =>
            {
                if (BrowseFlightsRequested != null) BrowseFlightsRequested();
            };

            BuildContent();
            Controls.Add(pnlContent);
        }

        public void EnsureFlightLoaded()
        {
            if (current == null)
            {
                List<FlightInfo> available = PassengerStore.SearchFlights(null, null, null);
                if (available.Count > 0)
                    StartReservation(available[0]);
            }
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
        }

        public void StartReservation(FlightInfo flight)
        {
            ReleaseSeats();
            FlightInfo fresh = PassengerStore.Flights.FirstOrDefault(x => x.FlightId == flight.FlightId) ?? flight;
            current = fresh;
            isVipRoomMode = false;
            selectedVipRoom = 0;

            RefreshFlightDropdown();

            nudAdults.Value = 2;
            nudChildren.Value = 3;
            txtPromo.Clear();
            txtReference.Clear();
            cboMethod.SelectedIndex = 0;

            RebuildPassengerForms();
            BuildSeatMap();
            UpdateFare();
        }

        public void ReleaseSeats()
        {
            PassengerStore.UnlockSeats(selectedSeats);
            selectedSeats.Clear();
            isVipRoomMode = false;
            selectedVipRoom = 0;
        }

        private int TotalPassengers()
        {
            return (int)nudAdults.Value + (int)nudChildren.Value;
        }

        private void OnPassengerQuantityChanged()
        {
            int total = TotalPassengers();
            if (total > 6)
            {
                MessageBox.Show("Maximum of 6 passengers per group booking (matching 1 full VIP room or up to 6 Economy seats).",
                    "Passenger Limit", MessageBoxButtons.OK, MessageBoxIcon.Information);
                if (nudChildren.Value > 0) nudChildren.Value--;
                else if (nudAdults.Value > 1) nudAdults.Value--;
                return;
            }

            if (!isVipRoomMode && selectedSeats.Count > total)
            {
                while (selectedSeats.Count > total)
                {
                    SeatInfo last = selectedSeats[selectedSeats.Count - 1];
                    PassengerStore.UnlockSeat(last);
                    selectedSeats.RemoveAt(selectedSeats.Count - 1);
                }
            }

            RebuildPassengerForms();
            SyncPassengerSeatAssignments();
            RefreshSeatColors();
            UpdateFare();
        }

        private void RebuildPassengerForms()
        {
            int adults = (int)nudAdults.Value;
            int children = (int)nudChildren.Value;
            int total = adults + children;
            lblTotalPaxBadge.Text = total + (total == 1 ? "\r\nPassenger" : "\r\nPassengers");

            UserProfileInfo profile = PassengerStore.GetProfile(user);
            Dictionary<int, PassengerFormEntry> oldValues = paxEntries.ToDictionary(x => x.Index);
            pnlPaxList.SuspendLayout();
            pnlPaxList.Controls.Clear();
            paxEntries.Clear();

            int y = 4;
            for (int i = 0; i < total; i++)
            {
                string pType = i < adults ? "Adult" : "Child";
                Panel card = new Panel
                {
                    Location = new Point(2, y),
                    Size = new Size(Math.Max(280, pnlPaxList.ClientSize.Width - 22), 188),
                    BackColor = Color.FromArgb(248, 250, 252)
                };
                card.Paint += (s, e) =>
                {
                    using (Pen pen = new Pen(UiKit.Border))
                        e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                };

                Label lblHeader = UiKit.MakeLabel("Passenger " + (i + 1) + " (" + pType + ")", 9.5F, FontStyle.Bold, UiKit.Navy, 10, 8);
                Label lblSeatTag = new Label
                {
                    Text = "Seat: Unassigned",
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    ForeColor = UiKit.Gold,
                    AutoSize = true,
                    Location = new Point(195, 9)
                };

                TextBox txtFirst = new TextBox { Location = new Point(10, 48), Width = 135 };
                TextBox txtLast = new TextBox { Location = new Point(155, 48), Width = 135 };
                DateTimePicker dtpDob = new DateTimePicker
                {
                    Location = new Point(10, 96),
                    Width = 135,
                    Format = DateTimePickerFormat.Short,
                    MaxDate = DateTime.Today,
                    Value = pType == "Adult" ? DateTime.Today.AddYears(-28) : DateTime.Today.AddYears(-7)
                };
                TextBox txtNat = new TextBox { Location = new Point(155, 96), Width = 135, Text = "Filipino" };
                ComboBox cboDoc = new ComboBox
                {
                    Location = new Point(10, 144),
                    Width = 135,
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                cboDoc.Items.AddRange(new object[] { "Passport", "National ID", "School ID / Birth Cert" });
                cboDoc.SelectedIndex = pType == "Child" ? 2 : 0;
                TextBox txtDoc = new TextBox { Location = new Point(155, 144), Width = 135 };

                UiKit.StyleInput(txtFirst);
                UiKit.StyleInput(txtLast);
                UiKit.StyleInput(dtpDob);
                UiKit.StyleInput(txtNat);
                UiKit.StyleInput(cboDoc);
                UiKit.StyleInput(txtDoc);

                if (oldValues.TryGetValue(i, out PassengerFormEntry prev))
                {
                    txtFirst.Text = prev.FirstName.Text;
                    txtLast.Text = prev.LastName.Text;
                    txtNat.Text = prev.Nationality.Text;
                    txtDoc.Text = prev.DocNumber.Text;
                }
                else if (i == 0 && profile != null)
                {
                    txtFirst.Text = profile.FirstName;
                    txtLast.Text = profile.LastName;
                    txtNat.Text = profile.Nationality;
                    txtDoc.Text = profile.DocumentNumber;
                    if (profile.DateOfBirth <= DateTime.Today) dtpDob.Value = profile.DateOfBirth;
                }

                card.Controls.AddRange(new Control[]
                {
                    lblHeader, lblSeatTag,
                    UiKit.MakeLabel("First Name", 8F, FontStyle.Bold, UiKit.TextMuted, 10, 31), txtFirst,
                    UiKit.MakeLabel("Last Name", 8F, FontStyle.Bold, UiKit.TextMuted, 155, 31), txtLast,
                    UiKit.MakeLabel("Date of Birth", 8F, FontStyle.Bold, UiKit.TextMuted, 10, 79), dtpDob,
                    UiKit.MakeLabel("Nationality", 8F, FontStyle.Bold, UiKit.TextMuted, 155, 79), txtNat,
                    UiKit.MakeLabel("ID Type", 8F, FontStyle.Bold, UiKit.TextMuted, 10, 127), cboDoc,
                    UiKit.MakeLabel("ID Number", 8F, FontStyle.Bold, UiKit.TextMuted, 155, 127), txtDoc
                });

                pnlPaxList.Controls.Add(card);
                paxEntries.Add(new PassengerFormEntry
                {
                    Index = i,
                    Type = pType,
                    FirstName = txtFirst,
                    LastName = txtLast,
                    Dob = dtpDob,
                    Nationality = txtNat,
                    DocType = cboDoc,
                    DocNumber = txtDoc,
                    SeatTag = lblSeatTag
                });

                y += 196;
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

        private void BuildSeatMap()
        {
            if (current == null) return;
            pnlSeats.SuspendLayout();
            pnlSeats.Controls.Clear();
            seatButtons.Clear();

            int y = 6;
            pnlSeats.Controls.Add(UiKit.MakeLabel("VIP SUITES  -  Fixed 6-Seat Private Room (Click any VIP seat to book the 6-seat room)", 8F, FontStyle.Bold, UiKit.Gold, 6, y));
            y += 24;

            for (int room = 1; room <= PassengerStore.VipRooms; room++)
            {
                int rc = (room - 1) % 2;
                int rr = (room - 1) / 2;
                Panel roomPanel = new Panel
                {
                    Location = new Point(6 + rc * 182, y + rr * 142),
                    Size = new Size(174, 134),
                    BackColor = Color.FromArgb(255, 251, 235)
                };
                roomPanel.Paint += (s, e) =>
                {
                    using (Pen pen = new Pen(UiKit.Gold, 1.5F))
                        e.Graphics.DrawRectangle(pen, 0, 0, roomPanel.Width - 1, roomPanel.Height - 1);
                };
                roomPanel.MouseEnter += (s, e) => pnlSeats.Focus();
                roomPanel.Controls.Add(UiKit.MakeLabel("VIP Room " + room + " (6 Seats)", 8.5F, FontStyle.Bold, UiKit.Navy, 8, 6));

                foreach (SeatInfo seat in current.Seats)
                {
                    if (seat.Room != room) continue;
                    SeatButton sb = new SeatButton(seat) { Size = new Size(48, 42) };
                    sb.Location = new Point(8 + (seat.Col % 3) * 54, 30 + (seat.Col / 3) * 48);
                    sb.Click += SeatClicked;
                    sb.MouseEnter += (s, e) => pnlSeats.Focus();
                    seatButtons[seat] = sb;
                    roomPanel.Controls.Add(sb);
                }
                pnlSeats.Controls.Add(roomPanel);
            }

            y += 2 * 142 + 10;
            pnlSeats.Controls.Add(UiKit.MakeLabel("ECONOMY CABIN  -  Pick " + TotalPassengers() + " individual seat(s)", 8.5F, FontStyle.Bold, UiKit.Navy, 6, y));
            y += 24;

            string letters = "ABCDEFGH";
            for (int c = 0; c < PassengerStore.EconomyColumns; c++)
            {
                Label h = new Label
                {
                    Text = letters[c].ToString(),
                    AutoSize = false,
                    Size = new Size(34, 18),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                    ForeColor = UiKit.TextMuted,
                    Location = new Point(32 + c * 38 + (c >= 4 ? 18 : 0), y)
                };
                pnlSeats.Controls.Add(h);
            }
            y += 20;

            foreach (SeatInfo seat in current.Seats)
            {
                if (seat.Room != 0) continue;
                if (seat.Col == 0)
                {
                    Label rowLabel = new Label
                    {
                        Text = seat.Row.ToString(),
                        AutoSize = false,
                        Size = new Size(24, 32),
                        TextAlign = ContentAlignment.MiddleCenter,
                        Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                        ForeColor = UiKit.TextMuted,
                        Location = new Point(4, y + (seat.Row - 1) * 38)
                    };
                    pnlSeats.Controls.Add(rowLabel);
                }

                SeatButton sb = new SeatButton(seat) { Size = new Size(34, 32) };
                sb.Location = new Point(32 + seat.Col * 38 + (seat.Col >= 4 ? 18 : 0), y + (seat.Row - 1) * 38);
                sb.Click += SeatClicked;
                sb.MouseEnter += (s, e) => pnlSeats.Focus();
                seatButtons[seat] = sb;
                pnlSeats.Controls.Add(sb);
            }

            pnlSeats.ResumeLayout(true);
            pnlSeats.AutoScrollPosition = new Point(0, 0);
            RefreshSeatColors();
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
            if (isVipRoomMode)
            {
                lblSeatChosen.Text = "VIP Room " + selectedVipRoom + " Locked (Full 6-Seat Private Suite for " + needed + " passenger/s)";
            }
            else
            {
                string chosenList = selectedSeats.Count == 0
                    ? "None"
                    : string.Join(", ", selectedSeats.Select(s => s.SeatNumber).ToArray());
                lblSeatChosen.Text = "Economy Seats: " + selectedSeats.Count + " / " + needed + " selected (" + chosenList + ")";
            }
        }

        private void SeatClicked(object sender, EventArgs e)
        {
            SeatButton clicked = (SeatButton)sender;
            if (clicked.Taken) return;
            SeatInfo seat = clicked.Seat;
            int needed = TotalPassengers();

            if (seat.SeatClass == "VIP")
            {
                if (isVipRoomMode && selectedVipRoom == seat.Room)
                {
                    ReleaseSeats();
                }
                else
                {
                    ReleaseSeats();
                    List<SeatInfo> roomSeats;
                    if (!PassengerStore.TryLockVipRoom(current, seat.Room, user, out roomSeats))
                    {
                        MessageBox.Show("VIP Room " + seat.Room + " is no longer completely available.",
                            "VIP Room Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        RefreshSeatColors();
                        return;
                    }
                    isVipRoomMode = true;
                    selectedVipRoom = seat.Room;
                    selectedSeats.AddRange(roomSeats);
                }
            }
            else
            {
                if (isVipRoomMode) ReleaseSeats();

                if (selectedSeats.Contains(seat))
                {
                    PassengerStore.UnlockSeat(seat);
                    selectedSeats.Remove(seat);
                }
                else
                {
                    if (selectedSeats.Count >= needed)
                    {
                        MessageBox.Show("You already selected " + needed + " seat(s) matching your passenger count. Deselect a seat first if you want to change it.",
                            "Seat Count Reached", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    if (!PassengerStore.TryLockSeat(seat, user))
                    {
                        MessageBox.Show("Sorry, that seat is no longer available.",
                            "Seat Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        RefreshSeatColors();
                        return;
                    }
                    selectedSeats.Add(seat);
                }
            }

            SyncPassengerSeatAssignments();
            RefreshSeatColors();
            UpdateFare();
        }

        private void UpdateFare()
        {
            if (current == null || selectedSeats.Count == 0)
            {
                lblBase.Text = lblChildDisc.Text = lblTaxes.Text = lblFees.Text = lblPromoDisc.Text = lblTotal.Text = "-";
                return;
            }

            FareBreakdown f = PassengerStore.CalculateGroupFare(
                current, isVipRoomMode, (int)nudAdults.Value, (int)nudChildren.Value, txtPromo.Text);

            lblBase.Text = PassengerStore.Money(f.BaseAmount);
            lblChildDisc.Text = f.ChildDiscount > 0 ? "-" + PassengerStore.Money(f.ChildDiscount) : PassengerStore.Money(0);
            lblTaxes.Text = PassengerStore.Money(f.Taxes);
            lblFees.Text = PassengerStore.Money(f.Fees);
            lblPromoDisc.Text = f.PromoDiscount > 0 ? "-" + PassengerStore.Money(f.PromoDiscount) : PassengerStore.Money(0);
            lblTotal.Text = PassengerStore.Money(f.Total);
        }

        private void ConfirmPayment()
        {
            string error = ValidateInputs();
            if (error != null)
            {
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
                {
                    PassengerType = entry.Type,
                    FirstName = entry.FirstName.Text.Trim(),
                    LastName = entry.LastName.Text.Trim(),
                    DateOfBirth = entry.Dob.Value.Date,
                    Nationality = entry.Nationality.Text.Trim(),
                    DocumentType = entry.DocType.SelectedItem.ToString(),
                    DocumentNumber = entry.DocNumber.Text.Trim(),
                    AssignedSeat = selectedSeats[i]
                });
            }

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

            selectedSeats.Clear();
            isVipRoomMode = false;
            selectedVipRoom = 0;

            using (BookingConfirmationForm confirm = new BookingConfirmationForm(booking))
                confirm.ShowDialog(this);

            if (current != null) StartReservation(current);
            if (BookingCompleted != null) BookingCompleted(booking);
        }

        private void CancelReservation()
        {
            if (current != null) StartReservation(current);
            if (ReservationCancelled != null) ReservationCancelled();
        }

        private string ValidateInputs()
        {
            if (current == null) return "Please select a flight first.";
            int needed = TotalPassengers();
            if (selectedSeats.Count == 0)
                return "Please select seats in Step 4 first.";

            if (!isVipRoomMode && selectedSeats.Count != needed)
                return "Please select " + needed + " individual Economy seats matching your passenger count (" + selectedSeats.Count + " selected).";

            for (int i = 0; i < paxEntries.Count; i++)
            {
                PassengerFormEntry p = paxEntries[i];
                string label = "Passenger " + (i + 1) + " (" + p.Type + ")";
                if (p.FirstName.Text.Trim().Length == 0) return "Enter the first name for " + label + ".";
                if (p.LastName.Text.Trim().Length == 0) return "Enter the last name for " + label + ".";
                if (p.Nationality.Text.Trim().Length == 0) return "Enter the nationality for " + label + ".";
                if (p.DocNumber.Text.Trim().Length < 4) return "Enter a valid ID/document number for " + label + ".";
            }

            if (txtReference.Text.Trim().Length < 4)
                return "Enter your payment reference or account number.";

            return null;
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
            Font = new Font("Segoe UI", 7.8F, FontStyle.Bold);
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
            Color fill, border, text;
            if (Selected)
            {
                fill = UiKit.GoldBright; border = UiKit.Gold; text = UiKit.Navy;
            }
            else if (Taken)
            {
                fill = Color.FromArgb(226, 232, 240); border = Color.FromArgb(203, 213, 225); text = Color.FromArgb(148, 163, 184);
            }
            else
            {
                fill = vip ? Color.FromArgb(254, 243, 199) : Color.FromArgb(239, 246, 255);
                border = vip ? UiKit.Gold : Color.FromArgb(147, 197, 253);
                text = UiKit.TextDark;
                if (hover) fill = vip ? Color.FromArgb(253, 230, 138) : Color.FromArgb(191, 219, 254);
            }

            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            int d = 10;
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
            pnlTop.Controls.Add(UiKit.MakeLabel("Your Confirmed Reservations & Tickets", 11F, FontStyle.Bold, UiKit.Navy, 24, 18));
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
            dgv.Columns.Add("pnr", "PNR");
            dgv.Columns.Add("flight", "Flight");
            dgv.Columns.Add("route", "Route");
            dgv.Columns.Add("departure", "Departure");
            dgv.Columns.Add("pax", "Passengers");
            dgv.Columns.Add("seats", "Seats");
            dgv.Columns.Add("total", "Total Paid");
            dgv.Columns.Add("status", "Status");
            dgv.SelectionChanged += (s, e) => ShowDetails();

            Panel gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 0), BackColor = UiKit.Bg };
            gridHost.Controls.Add(dgv);

            Panel pnlDetails = new Panel { Dock = DockStyle.Bottom, Height = 165, BackColor = Color.White };
            pnlDetails.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, 0, pnlDetails.Width, 0);
            };
            pnlDetails.Controls.Add(UiKit.MakeLabel("Group Booking Details, Individual Tickets & Consolidated Receipt", 11F, FontStyle.Bold, UiKit.Navy, 24, 12));
            lblDetails.Font = new Font("Segoe UI", 9.5F);
            lblDetails.ForeColor = UiKit.TextMuted;
            lblDetails.Location = new Point(24, 40);
            lblDetails.Size = new Size(710, 115);
            lblDetails.Text = "No bookings yet. Click \"+ Reserve New Flight\" above or \"Reserve Flight\" on the left menu to book.";

            btnTicket = UiKit.MakeButton("Print All Tickets", 0, 38, 185, 42, true);
            btnReceipt = UiKit.MakeButton("Print Group Receipt", 0, 90, 185, 42, false);
            btnTicket.Anchor = btnReceipt.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnTicket.Enabled = btnReceipt.Enabled = false;
            btnTicket.Click += (s, e) => PrintSelected(true);
            btnReceipt.Click += (s, e) => PrintSelected(false);
            pnlDetails.Resize += (s, e) => btnTicket.Left = btnReceipt.Left = pnlDetails.Width - 185 - 24;
            pnlDetails.Controls.AddRange(new Control[] { lblDetails, btnTicket, btnReceipt });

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
                string paxLabel = b.Passengers.Count + " Pax (" + b.AdultCount + "A, " + b.ChildCount + "C)";
                int idx = dgv.Rows.Add(
                    b.PnrCode,
                    b.Flight.FlightNumber,
                    b.Flight.Origin.City + " → " + b.Flight.Destination.City,
                    b.Flight.Departure.ToString("ddd, MMM d  h:mm tt"),
                    paxLabel,
                    b.SeatSummary,
                    PassengerStore.Money(b.Fare.Total),
                    b.ReservationStatus);
                dgv.Rows[idx].Tag = b;
                if (select != null && b.ReservationId == select.ReservationId) dgv.Rows[idx].Selected = true;
            }

            if (select == null) dgv.ClearSelection();
            if (dgv.Rows.Count == 0)
                lblDetails.Text = "No bookings yet. Click \"+ Reserve New Flight\" above or \"Reserve Flight\" on the left menu to book.";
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
            btnTicket.Enabled = btnReceipt.Enabled = b != null;
            if (b == null) return;

            string paxTickets = string.Join("   |   ", b.Passengers.Select(p =>
            {
                string seatCode = p.AssignedSeat != null ? p.AssignedSeat.SeatNumber : "-";
                return p.FullName + " [" + seatCode + " • " + p.TicketNumber + "]";
            }).ToArray());

            lblDetails.Text =
                "PNR: " + b.PnrCode + "     Receipt No: " + b.ReceiptNumber + "     Tickets Generated: " + b.Passengers.Count + " Individual E-Tickets\r\n" +
                "Flight: " + b.Flight.FlightNumber + "  " + b.Flight.Origin.City + " → " + b.Flight.Destination.City + "   (" + b.Flight.Departure.ToString("ddd, MMM d yyyy h:mm tt") + ")\r\n" +
                "Passengers: " + paxTickets + "\r\n" +
                "Consolidated Payment: " + b.PaymentMethod + " (" + b.PaymentStatus + ")     Total Paid: " + PassengerStore.Money(b.Fare.Total);
        }

        private void PrintSelected(bool tickets)
        {
            BookingInfo b = Selected();
            if (b == null) return;
            ShowPrintPreview(this, b, tickets);
        }

        public static void ShowPrintPreview(IWin32Window owner, BookingInfo b, bool tickets)
        {
            int pageIndex = 0;
            PrintDocument doc = new PrintDocument();
            doc.DocumentName = (tickets ? "Tickets " : "Receipt ") + b.PnrCode;
            doc.BeginPrint += (s, e) => pageIndex = 0;
            doc.PrintPage += (s, e) =>
            {
                if (tickets)
                {
                    PassengerInfo pax = b.Passengers[pageIndex];
                    DrawTicketPage(e.Graphics, e.MarginBounds, b, pax, pageIndex + 1, b.Passengers.Count);
                    pageIndex++;
                    e.HasMorePages = pageIndex < b.Passengers.Count;
                }
                else
                {
                    DrawReceiptPage(e.Graphics, e.MarginBounds, b);
                    e.HasMorePages = false;
                }
            };

            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 920;
                dlg.Height = 740;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ShowDialog(owner);
            }
        }

        private static string MaskedReference(string r)
        {
            if (string.IsNullOrEmpty(r) || r.Length <= 4) return r;
            return new string('*', r.Length - 4) + r.Substring(r.Length - 4);
        }

        private static void DrawTicketPage(Graphics g, Rectangle area, BookingInfo b, PassengerInfo pax, int index, int totalCount)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Font title = new Font("Segoe UI", 22F, FontStyle.Bold))
            using (Font sub = new Font("Segoe UI", 10F))
            using (Font label = new Font("Segoe UI", 9F, FontStyle.Bold))
            using (Font value = new Font("Segoe UI", 12F))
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
            AddStatBlock(pnlStats, "TICKETS ISSUED", lblStatTickets, 330);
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
            AddProfileField(pnlForm, "Mobile Number", txtPhone, 316, 152, 260);
            AddProfileField(pnlForm, "Nationality", txtNationality, 608, 152, 260);

            cboDocType.DropDownStyle = ComboBoxStyle.DropDownList;
            cboDocType.Items.AddRange(new object[] { "Passport", "National ID", "Driver's License" });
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
            cboDocType.SelectedItem = p.DocumentType;
            if (cboDocType.SelectedIndex < 0) cboDocType.SelectedIndex = 0;
            txtDocNo.Text = p.DocumentNumber;

            List<BookingInfo> list = PassengerStore.BookingsFor(user);
            lblStatBookings.Text = list.Count.ToString();
            lblStatTickets.Text = list.Sum(b => b.Passengers.Count).ToString();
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
            Text = "AeroEase - Group Booking Confirmed";
            Size = new Size(680, 680);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5F);

            Panel header = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = UiKit.Navy };
            header.Controls.Add(UiKit.MakeLabel("✔  Group Booking Confirmed", 16F, FontStyle.Bold, Color.White, 24, 14));
            header.Controls.Add(UiKit.MakeLabel("Booking Reference (PNR): " + b.PnrCode + "   •   " + b.Passengers.Count + " Individual Tickets Issued", 10.5F, FontStyle.Bold, UiKit.GoldBright, 26, 48));

            Panel body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(24), BackColor = Color.White };
            int y = 10;
            y = Section(body, "6. RESERVATION & FLIGHT SUMMARY", y,
                "Booking Reference", b.PnrCode,
                "Flight", b.Flight.FlightNumber + "   " + b.Flight.Origin.City + " → " + b.Flight.Destination.City,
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

            Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 70, BackColor = UiKit.Bg };
            Button btnTicket = UiKit.MakeButton("Print All " + b.Passengers.Count + " Tickets", 24, 14, 185, 40, true);
            Button btnReceipt = UiKit.MakeButton("Print Group Receipt", 219, 14, 175, 40, false);
            Button btnClose = UiKit.MakeButton("Done", 506, 14, 130, 40, false);
            btnTicket.Click += (s, e) => MyBookingsTab.ShowPrintPreview(this, b, true);
            btnReceipt.Click += (s, e) => MyBookingsTab.ShowPrintPreview(this, b, false);
            btnClose.Click += (s, e) => Close();
            footer.Controls.AddRange(new Control[] { btnTicket, btnReceipt, btnClose });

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
                parent.Controls.Add(UiKit.MakeLabel(pairs[i + 1], 9.5F, FontStyle.Bold, UiKit.TextDark, 165, y));
                y += 25;
            }
            return y + 12;
        }
    }
}