using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;

namespace AeroEase
{
    // Reports: summary cards, flight revenue/occupancy table, and passenger feedback.
    public class AdminReportsView : UserControl
    {
        private class ReportRow
        {
            public string Flight;
            public string Route;
            public int Bookings;
            public int Passengers;
            public int BookedSeats;
            public int TotalSeats;
            public decimal Revenue;

            public double Occupancy
            {
                get { return TotalSeats > 0 ? (double)BookedSeats / TotalSeats : 0.0; }
            }
        }

        private readonly DataGridView dgv = new DataGridView();
        private readonly DataGridView dgvFeedback = new DataGridView();
        private readonly Panel pnlDist = new Panel();

        private readonly Label lblRevenue = new Label();
        private readonly Label lblRevenueNote = new Label();
        private readonly Label lblBookings = new Label();
        private readonly Label lblBookingsNote = new Label();
        private readonly Label lblPassengers = new Label();
        private readonly Label lblPassengersNote = new Label();
        private readonly Label lblOccupancy = new Label();
        private readonly Label lblOccupancyNote = new Label();
        private readonly Label lblRating = new Label();
        private readonly Label lblRatingNote = new Label();

        private readonly List<ReportRow> rows = new List<ReportRow>();
        private List<FeedbackInfo> feedback = new List<FeedbackInfo>();
        private readonly int[] ratingCounts = new int[6];

        private decimal totalRevenue;
        private int totalBookings;
        private int totalPassengers;
        private int totalBookedSeats;
        private int totalSeats;
        private int pendingCount;
        private double avgRating;

        private int printIndex;
        private int printPage;
        private bool printTotalDone;

        public AdminReportsView()
        {
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            // ---------- header ----------
            Panel pnlHeader = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.White };
            pnlHeader.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
            };
            pnlHeader.Controls.Add(UiKit.MakeLabel("Reports & Analytics", 13F, FontStyle.Bold, UiKit.Navy, 24, 14));
            pnlHeader.Controls.Add(UiKit.MakeLabel("Revenue, seat occupancy and passenger feedback at a glance.", 9F, FontStyle.Regular, UiKit.TextMuted, 24, 44));

            Button btnPrint = UiKit.MakeButton("Print Report", 0, 20, 150, 38, true);
            btnPrint.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnPrint.Click += (s, e) => PrintReport();
            pnlHeader.Resize += (s, e) => btnPrint.Left = pnlHeader.Width - btnPrint.Width - 24;
            pnlHeader.Controls.Add(btnPrint);

            // ---------- summary cards ----------
            Panel pnlCards = new Panel { Dock = DockStyle.Top, Height = 132, BackColor = UiKit.Bg, Padding = new Padding(24, 18, 24, 0) };
            TableLayoutPanel tblCards = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = UiKit.Bg
            };
            for (int i = 0; i < 5; i++) tblCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            tblCards.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            AddCard(tblCards, 0, "TOTAL REVENUE", lblRevenue, lblRevenueNote);
            AddCard(tblCards, 1, "RESERVATIONS", lblBookings, lblBookingsNote);
            AddCard(tblCards, 2, "PASSENGERS", lblPassengers, lblPassengersNote);
            AddCard(tblCards, 3, "SEAT OCCUPANCY", lblOccupancy, lblOccupancyNote);
            AddCard(tblCards, 4, "PASSENGER RATING", lblRating, lblRatingNote);
            pnlCards.Controls.Add(tblCards);

            // ---------- body: flight table (left) + feedback (right) ----------
            TableLayoutPanel tblBody = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(24, 18, 24, 24),
                BackColor = UiKit.Bg
            };
            tblBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 63F));
            tblBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37F));
            tblBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Panel cardFlights = MakeSectionCard("Flight Revenue & Occupancy", "Active reservations only (cancelled and rejected are excluded).");
            cardFlights.Margin = new Padding(0, 0, 8, 0);
            BuildFlightGrid();
            cardFlights.Controls.Add(dgv);
            cardFlights.Controls.Add(MakeSectionHeader("Flight Revenue & Occupancy", "Active reservations only (cancelled and rejected are excluded)."));

            Panel cardFeedback = MakeSectionCard("Passenger Feedback", "");
            cardFeedback.Margin = new Padding(8, 0, 0, 0);
            BuildFeedbackGrid();
            cardFeedback.Controls.Add(dgvFeedback);

            pnlDist.Dock = DockStyle.Top;
            pnlDist.Height = 128;
            pnlDist.BackColor = Color.White;
            pnlDist.Paint += PaintRatingBars;
            cardFeedback.Controls.Add(pnlDist);
            cardFeedback.Controls.Add(MakeSectionHeader("Passenger Feedback", "How easy was the booking? Ratings and comments from passengers."));

            tblBody.Controls.Add(cardFlights, 0, 0);
            tblBody.Controls.Add(cardFeedback, 1, 0);

            Controls.Add(tblBody);
            Controls.Add(pnlCards);
            Controls.Add(pnlHeader);

            RefreshData();
        }

        // ------------------------------------------------------------------ layout helpers

        private void AddCard(TableLayoutPanel host, int col, string title, Label value, Label note)
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(col == 0 ? 0 : 8, 0, col == 4 ? 0 : 8, 0)
            };
            card.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
                using (SolidBrush b = new SolidBrush(UiKit.Gold))
                    e.Graphics.FillRectangle(b, 0, 0, 5, card.Height);
            };

            card.Controls.Add(UiKit.MakeLabel(title, 8.5F, FontStyle.Bold, UiKit.TextMuted, 20, 16));

            value.Font = new Font("Segoe UI", 19F, FontStyle.Bold);
            value.ForeColor = UiKit.Navy;
            value.AutoSize = true;
            value.BackColor = Color.Transparent;
            value.Location = new Point(18, 40);
            value.Text = "-";

            note.Font = new Font("Segoe UI", 8.5F);
            note.ForeColor = UiKit.TextMuted;
            note.AutoSize = true;
            note.BackColor = Color.Transparent;
            note.Location = new Point(20, 88);
            note.Text = "";

            card.Controls.Add(value);
            card.Controls.Add(note);
            host.Controls.Add(card, col, 0);
        }

        private Panel MakeSectionCard(string title, string subtitle)
        {
            Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            card.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
            };
            return card;
        }

        private Panel MakeSectionHeader(string title, string subtitle)
        {
            Panel header = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Color.White };
            header.Controls.Add(UiKit.MakeLabel(title, 11F, FontStyle.Bold, UiKit.Navy, 18, 12));
            header.Controls.Add(UiKit.MakeLabel(subtitle, 8.5F, FontStyle.Regular, UiKit.TextMuted, 18, 36));
            return header;
        }

        private void BuildFlightGrid()
        {
            UiKit.StyleGrid(dgv);
            dgv.Dock = DockStyle.Fill;
            dgv.Columns.Add("flight", "Flight");
            dgv.Columns.Add("route", "Route");
            dgv.Columns.Add("bookings", "Reservations");
            dgv.Columns.Add("pax", "Passengers");
            dgv.Columns.Add("seats", "Seats");
            dgv.Columns.Add("occ", "Occupancy");
            dgv.Columns.Add("revenue", "Revenue");

            dgv.Columns["flight"].FillWeight = 70;
            dgv.Columns["route"].FillWeight = 120;
            dgv.Columns["bookings"].FillWeight = 70;
            dgv.Columns["pax"].FillWeight = 70;
            dgv.Columns["seats"].FillWeight = 60;
            dgv.Columns["occ"].FillWeight = 120;
            dgv.Columns["revenue"].FillWeight = 90;

            foreach (string name in new[] { "bookings", "pax", "seats", "revenue" })
            {
                dgv.Columns[name].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                dgv.Columns[name].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            dgv.Columns["flight"].DefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            dgv.Columns["revenue"].DefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            dgv.Columns["flight"].DefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
            dgv.Columns["flight"].HeaderCell.Style.Padding = new Padding(8, 0, 0, 0);
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;

            dgv.CellPainting += PaintOccupancyCell;
        }

        private void BuildFeedbackGrid()
        {
            UiKit.StyleGrid(dgvFeedback);
            dgvFeedback.Dock = DockStyle.Fill;
            dgvFeedback.Columns.Add("rating", "Rating");
            dgvFeedback.Columns.Add("comment", "Comment");
            dgvFeedback.Columns.Add("when", "Date");
            dgvFeedback.Columns["rating"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            dgvFeedback.Columns["rating"].Width = 96;
            dgvFeedback.Columns["when"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            dgvFeedback.Columns["when"].Width = 92;
            dgvFeedback.Columns["comment"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            dgvFeedback.Columns["comment"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvFeedback.Columns["rating"].DefaultCellStyle.ForeColor = UiKit.Gold;
            dgvFeedback.Columns["rating"].DefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
            dgvFeedback.Columns["rating"].HeaderCell.Style.Padding = new Padding(8, 0, 0, 0);
            dgvFeedback.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            dgvFeedback.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgvFeedback.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvFeedback.DefaultCellStyle.Padding = new Padding(0, 4, 0, 4);
        }

        // ------------------------------------------------------------------ custom painting

        private void PaintOccupancyCell(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || dgv.Columns[e.ColumnIndex].Name != "occ") return;
            if (!(dgv.Rows[e.RowIndex].Tag is double)) return;

            double pct = (double)dgv.Rows[e.RowIndex].Tag;
            e.Handled = true;
            e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) != 0);

            int barWidth = Math.Max(30, e.CellBounds.Width - 70);
            Rectangle bar = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + (e.CellBounds.Height - 10) / 2, barWidth, 10);
            using (SolidBrush back = new SolidBrush(Color.FromArgb(226, 232, 240)))
                e.Graphics.FillRectangle(back, bar);

            int fill = (int)Math.Round(bar.Width * Math.Min(1.0, pct));
            if (fill > 0)
            {
                using (SolidBrush fb = new SolidBrush(pct >= 0.85 ? Color.FromArgb(22, 163, 74) : UiKit.Gold))
                    e.Graphics.FillRectangle(fb, bar.X, bar.Y, fill, bar.Height);
            }

            TextRenderer.DrawText(
                e.Graphics,
                Math.Round(pct * 100).ToString("0") + "%",
                dgv.Font,
                new Rectangle(bar.Right + 6, e.CellBounds.Y, 56, e.CellBounds.Height),
                UiKit.TextDark,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        private void PaintRatingBars(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int total = ratingCounts.Sum();
            using (Font fBig = new Font("Segoe UI", 20F, FontStyle.Bold))
            using (Font fSmall = new Font("Segoe UI", 8.5F))
            using (Font fLabel = new Font("Segoe UI", 9F, FontStyle.Bold))
            using (SolidBrush navy = new SolidBrush(UiKit.Navy))
            using (SolidBrush muted = new SolidBrush(UiKit.TextMuted))
            using (SolidBrush track = new SolidBrush(Color.FromArgb(226, 232, 240)))
            using (SolidBrush gold = new SolidBrush(UiKit.Gold))
            {
                g.DrawString(total > 0 ? avgRating.ToString("0.0") : "-", fBig, navy, 18, 10);
                g.DrawString(total > 0 ? "out of 5" : "no ratings yet", fSmall, muted, 20, 50);
                g.DrawString(total + (total == 1 ? " response" : " responses"), fSmall, muted, 20, 68);

                int barX = 130;
                int barW = Math.Max(60, pnlDist.Width - barX - 64);
                for (int star = 5; star >= 1; star--)
                {
                    int y = 14 + (5 - star) * 21;
                    g.DrawString(star + " \u2605", fLabel, muted, barX - 40, y - 2);
                    g.FillRectangle(track, barX, y + 2, barW, 10);
                    int count = ratingCounts[star];
                    if (total > 0 && count > 0)
                        g.FillRectangle(gold, barX, y + 2, (int)Math.Round(barW * (double)count / total), 10);
                    g.DrawString(count.ToString(), fSmall, muted, barX + barW + 8, y - 1);
                }
            }
        }

        // ------------------------------------------------------------------ data

        public void RefreshData()
        {
            PassengerStore.RefreshFromDb();

            rows.Clear();
            totalRevenue = 0m;
            totalBookings = 0;
            totalPassengers = 0;
            totalBookedSeats = 0;
            totalSeats = 0;
            pendingCount = 0;

            foreach (FlightInfo f in PassengerStore.Flights)
            {
                List<BookingInfo> fBookings = PassengerStore.Bookings
                    .Where(b => b.Flight != null && b.Flight.FlightId == f.FlightId &&
                                b.ReservationStatus != "Cancelled" && b.ReservationStatus != "Rejected")
                    .ToList();

                int seatCount = f.Seats != null && f.Seats.Count > 0 ? f.Seats.Count : PassengerStore.TotalSeats;
                int booked = f.Seats != null ? f.Seats.Count(s => s.SeatStatus == "Booked") : 0;
                decimal revenue = fBookings
                    .Where(b => string.Equals(b.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(b.PaymentStatus, "Payment Verified", StringComparison.OrdinalIgnoreCase))
                    .Sum(b => b.Fare.Total);

                ReportRow row = new ReportRow
                {
                    Flight = f.FlightNumber,
                    Route = f.Origin.City + " \u2192 " + f.Destination.City,
                    Bookings = fBookings.Count,
                    Passengers = fBookings.Sum(b => b.Passengers.Count),
                    BookedSeats = booked,
                    TotalSeats = seatCount,
                    Revenue = revenue
                };
                rows.Add(row);

                totalRevenue += row.Revenue;
                totalBookings += row.Bookings;
                totalPassengers += row.Passengers;
                totalBookedSeats += row.BookedSeats;
                totalSeats += row.TotalSeats;
                pendingCount += fBookings.Count(b => string.Equals(b.ReservationStatus, "Pending Approval", StringComparison.OrdinalIgnoreCase));
            }

            // ----- flight table -----
            dgv.Rows.Clear();
            foreach (ReportRow r in rows)
            {
                int idx = dgv.Rows.Add(
                    r.Flight,
                    r.Route,
                    r.Bookings,
                    r.Passengers,
                    r.BookedSeats + " / " + r.TotalSeats,
                    Math.Round(r.Occupancy * 100) + "%",
                    PassengerStore.Money(r.Revenue));
                dgv.Rows[idx].Tag = r.Occupancy;
            }

            if (rows.Count > 0)
            {
                int tIdx = dgv.Rows.Add(
                    "TOTAL",
                    "",
                    totalBookings,
                    totalPassengers,
                    totalBookedSeats + " / " + totalSeats,
                    "",
                    PassengerStore.Money(totalRevenue));
                DataGridViewRow tRow = dgv.Rows[tIdx];
                tRow.DefaultCellStyle.BackColor = Color.FromArgb(254, 243, 199);
                tRow.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            }
            dgv.ClearSelection();

            // ----- feedback -----
            feedback = FeedbackStore.GetAll();
            Array.Clear(ratingCounts, 0, ratingCounts.Length);
            foreach (FeedbackInfo fb in feedback)
            {
                if (fb.Rating >= 1 && fb.Rating <= 5) ratingCounts[fb.Rating]++;
            }
            int responses = ratingCounts.Sum();
            avgRating = responses > 0
                ? Enumerable.Range(1, 5).Sum(s => s * ratingCounts[s]) / (double)responses
                : 0.0;

            dgvFeedback.Rows.Clear();
            if (feedback.Count == 0)
            {
                dgvFeedback.Rows.Add("", "No feedback yet. It appears here after passengers finish a booking.", "");
            }
            else
            {
                foreach (FeedbackInfo fb in feedback.Take(50))
                {
                    string stars = new string('\u2605', Math.Max(0, Math.Min(5, fb.Rating))) +
                                   new string('\u2606', 5 - Math.Max(0, Math.Min(5, fb.Rating)));
                    string comment = string.IsNullOrWhiteSpace(fb.Comment)
                        ? "(no comment)  - " + fb.Username
                        : fb.Comment + "  - " + fb.Username;
                    dgvFeedback.Rows.Add(stars, comment, fb.CreatedAt.ToString("MMM dd, yyyy"));
                }
            }
            dgvFeedback.ClearSelection();
            pnlDist.Invalidate();

            // ----- cards -----
            double occ = totalSeats > 0 ? (double)totalBookedSeats / totalSeats : 0.0;
            lblRevenue.Text = PassengerStore.Money(totalRevenue);
            lblRevenueNote.Text = "From verified / paid reservations";
            lblBookings.Text = totalBookings.ToString();
            lblBookingsNote.Text = pendingCount + " awaiting approval";
            lblPassengers.Text = totalPassengers.ToString();
            lblPassengersNote.Text = "Across " + rows.Count + " flight" + (rows.Count == 1 ? "" : "s");
            lblOccupancy.Text = Math.Round(occ * 100).ToString("0") + "%";
            lblOccupancyNote.Text = totalBookedSeats + " of " + totalSeats + " seats booked";
            lblRating.Text = responses > 0 ? avgRating.ToString("0.0") + " / 5" : "-";
            lblRatingNote.Text = responses + (responses == 1 ? " response" : " responses");
        }

        // ------------------------------------------------------------------ printing

        private void PrintReport()
        {
            PrintDocument doc = new PrintDocument();
            doc.DocumentName = "AeroEase Admin Report";
            doc.DefaultPageSettings.Landscape = true;
            doc.BeginPrint += (s, e) =>
            {
                printIndex = 0;
                printPage = 0;
                printTotalDone = false;
            };
            doc.PrintPage += (s, e) => DrawReportPage(e);

            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 1000;
                dlg.Height = 720;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ShowDialog(this);
            }
        }

        private static void DrawCell(Graphics g, string text, Font font, Brush brush, float x, float y, float w, float h, bool right)
        {
            using (StringFormat sf = new StringFormat
            {
                Alignment = right ? StringAlignment.Far : StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            })
            {
                g.DrawString(text, font, brush, new RectangleF(x + 6, y, w - 12, h), sf);
            }
        }

        private void DrawReportPage(PrintPageEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle m = e.MarginBounds;
            float x = m.Left;
            float y = m.Top;
            float w = m.Width;
            const float rowH = 26F;
            printPage++;

            using (Font fTitle = new Font("Segoe UI", 18F, FontStyle.Bold))
            using (Font fSub = new Font("Segoe UI", 9.5F))
            using (Font fCap = new Font("Segoe UI", 8F, FontStyle.Bold))
            using (Font fVal = new Font("Segoe UI", 14F, FontStyle.Bold))
            using (Font fHead = new Font("Segoe UI", 9.5F, FontStyle.Bold))
            using (Font fRow = new Font("Segoe UI", 9.5F))
            using (Font fRowBold = new Font("Segoe UI", 9.5F, FontStyle.Bold))
            using (SolidBrush navy = new SolidBrush(UiKit.Navy))
            using (SolidBrush gold = new SolidBrush(UiKit.GoldBright))
            using (SolidBrush dark = new SolidBrush(UiKit.TextDark))
            using (SolidBrush muted = new SolidBrush(UiKit.TextMuted))
            using (SolidBrush altFill = new SolidBrush(Color.FromArgb(248, 250, 252)))
            using (SolidBrush totalFill = new SolidBrush(Color.FromArgb(254, 243, 199)))
            using (Pen border = new Pen(UiKit.Border))
            {
                if (printPage == 1)
                {
                    g.FillRectangle(navy, x, y, w, 64);
                    g.DrawString("AeroEase \u2014 Admin Operations Report", fTitle, Brushes.White, x + 16, y + 10);
                    g.DrawString("Generated on " + DateTime.Now.ToString("MMM dd, yyyy hh:mm tt"), fSub, gold, x + 18, y + 40);
                    y += 80;

                    string[] caps = { "TOTAL REVENUE", "RESERVATIONS", "PASSENGERS", "SEAT OCCUPANCY", "PASSENGER RATING" };
                    string[] vals =
                    {
                        lblRevenue.Text, lblBookings.Text, lblPassengers.Text, lblOccupancy.Text, lblRating.Text
                    };
                    float boxW = (w - 4 * 10) / 5F;
                    for (int i = 0; i < 5; i++)
                    {
                        float bx = x + i * (boxW + 10);
                        g.DrawRectangle(border, bx, y, boxW, 62);
                        g.FillRectangle(gold, bx, y, 4, 62);
                        g.DrawString(caps[i], fCap, muted, bx + 12, y + 8);
                        g.DrawString(vals[i], fVal, navy, bx + 12, y + 28);
                    }
                    y += 80;
                }

                float[] frac = { 0.12F, 0.26F, 0.11F, 0.11F, 0.14F, 0.10F, 0.16F };
                string[] heads = { "Flight", "Route", "Reservations", "Passengers", "Seats", "Occupancy", "Revenue" };

                // table header
                g.FillRectangle(navy, x, y, w, rowH + 2);
                float cx = x;
                for (int c = 0; c < heads.Length; c++)
                {
                    float cw = w * frac[c];
                    DrawCell(g, heads[c], fHead, Brushes.White, cx, y, cw, rowH + 2, c >= 2);
                    cx += cw;
                }
                y += rowH + 2;

                float bottom = m.Bottom - 30;
                while (printIndex < rows.Count && y + rowH <= bottom)
                {
                    ReportRow r = rows[printIndex];
                    if (printIndex % 2 == 1) g.FillRectangle(altFill, x, y, w, rowH);

                    string[] cells =
                    {
                        r.Flight, r.Route, r.Bookings.ToString(), r.Passengers.ToString(),
                        r.BookedSeats + " / " + r.TotalSeats,
                        Math.Round(r.Occupancy * 100).ToString("0") + "%",
                        PassengerStore.Money(r.Revenue)
                    };
                    cx = x;
                    for (int c = 0; c < cells.Length; c++)
                    {
                        float cw = w * frac[c];
                        DrawCell(g, cells[c], c == 0 || c == 6 ? fRowBold : fRow, dark, cx, y, cw, rowH, c >= 2);
                        cx += cw;
                    }
                    g.DrawLine(border, x, y + rowH, x + w, y + rowH);
                    y += rowH;
                    printIndex++;
                }

                bool more = false;
                if (printIndex < rows.Count)
                {
                    more = true;
                }
                else if (!printTotalDone)
                {
                    if (y + rowH <= bottom)
                    {
                        g.FillRectangle(totalFill, x, y, w, rowH + 2);
                        string[] totals =
                        {
                            "TOTAL", "", totalBookings.ToString(), totalPassengers.ToString(),
                            totalBookedSeats + " / " + totalSeats, "", PassengerStore.Money(totalRevenue)
                        };
                        cx = x;
                        for (int c = 0; c < totals.Length; c++)
                        {
                            float cw = w * frac[c];
                            DrawCell(g, totals[c], fRowBold, dark, cx, y, cw, rowH + 2, c >= 2);
                            cx += cw;
                        }
                        printTotalDone = true;
                    }
                    else
                    {
                        more = true;
                    }
                }

                g.DrawString("Page " + printPage, fSub, muted, x + w - 50, m.Bottom - 16);
                e.HasMorePages = more;
            }
        }
    }
}