using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace AeroEase
{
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
        private readonly TextBox txtAmountPaid = new TextBox();
        private readonly Label lblChange = new Label();
        private readonly TextBox txtReference = new TextBox();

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

                Color fill = active ? UiKit.GoldBright : (done ? Color.FromArgb(30, 64, 124) : Color.FromArgb(23, 46, 89));
                Color fg = active ? UiKit.Navy : Color.White;

                Rectangle pill = new Rectangle(startX + i * stepW, 14, stepW - 8, 36);
                using (SolidBrush b = new SolidBrush(fill))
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
                "Select a flight for this reservation.");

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

        private void AttachFocusGlow(ComboBox cbo, Panel parentCard)
        {
            bool isFocused = false;
            Color lightBlueFill = Color.FromArgb(219, 234, 254);
            Color lightBlueBorder = Color.FromArgb(59, 130, 246);

            cbo.GotFocus += (s, e) =>
            {
                isFocused = true;
                cbo.BackColor = lightBlueFill;
                parentCard.Invalidate();
            };

            cbo.LostFocus += (s, e) =>
            {
                isFocused = false;
                cbo.BackColor = Color.White;
                parentCard.Invalidate();
            };

            parentCard.Paint += (s, e) =>
            {
                if (!isFocused) return;
                Rectangle ring = new Rectangle(cbo.Left - 3, cbo.Top - 3, cbo.Width + 6, cbo.Height + 6);
                using (Pen glowPen = new Pen(lightBlueBorder, 2.5F))
                    e.Graphics.DrawRectangle(glowPen, ring);
            };
        }

        private void EnableEnterNavigation(Control currentControl, Control nextControl, Action onLastEnter = null)
        {
            currentControl.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;

                e.SuppressKeyPress = true;
                e.Handled = true;

                if (nextControl != null && nextControl.Enabled && nextControl.CanFocus)
                {
                    pnlPaxList.ScrollControlIntoView(nextControl);
                    nextControl.Focus();

                    TextBox tb = nextControl as TextBox;
                    if (tb != null)
                        tb.SelectAll();
                }
                else if (onLastEnter != null)
                {
                    onLastEnter();
                }
            };
        }

        private void BuildStep3()
        {
            step3Panel = CreateStepContainer("Step 3 – Traveller Information",
                "Enter or fill in the required details. Press Enter to move and highlight the next field.");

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
                "Select available seats for your trip.");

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
                "Choose a payment method, enter the amount paid, and provide your reference number.");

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

            step6Panel.Controls.Add(UiKit.MakeLabel("Amount Paid", 9F, FontStyle.Bold, UiKit.TextMuted, 280, 112));
            txtAmountPaid.Location = new Point(280, 134);
            txtAmountPaid.Width = 188;
            txtAmountPaid.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != '.')
                    e.Handled = true;
                if (e.KeyChar == '.' && txtAmountPaid.Text.Contains("."))
                    e.Handled = true;
            };
            txtAmountPaid.TextChanged += (s, e) => UpdateChangeDisplay();
            UiKit.StyleInput(txtAmountPaid);

            lblChange.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblChange.ForeColor = UiKit.Navy;
            lblChange.AutoSize = true;
            lblChange.Location = new Point(484, 136);
            lblChange.Text = "Change: " + PassengerStore.Money(0m);

            step6Panel.Controls.Add(UiKit.MakeLabel("Payment Reference No.", 9F, FontStyle.Bold, UiKit.TextMuted, 24, 174));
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

            Button btnSubmitPay = UiKit.MakeButton("Submit Payment & Generate Receipt", 24, 246, 290, 44, true);
            btnSubmitPay.Click += (s, e) => ConfirmPayment();

            step6Panel.Controls.AddRange(new Control[]
            {
                lblPaymentAmountDue, cboMethod, txtAmountPaid, lblChange, lblPrefix, txtReference, btnSubmitPay
            });

            pnlWizardBody.Controls.Add(step6Panel);
        }

        private void UpdateChangeDisplay()
        {
            if (current == null)
            {
                lblChange.Text = "Change: " + PassengerStore.Money(0m);
                return;
            }

            FareBreakdown f = GetCurrentFare();
            decimal paid;
            if (!string.IsNullOrWhiteSpace(txtAmountPaid.Text) &&
                decimal.TryParse(txtAmountPaid.Text.Trim(), out paid) &&
                paid >= f.Total)
            {
                lblChange.Text = "Change: " + PassengerStore.Money(paid - f.Total);
            }
            else
            {
                lblChange.Text = "Change: " + PassengerStore.Money(0m);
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
                UpdateChangeDisplay();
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
        }

        public void StartReservation(FlightInfo flight)
        {
            ReleaseSeats();
            current = flight;
            selectedReturnFlight = null;

            nudAdults.Value = 1;
            nudChildren.Value = 0;
            txtPromo.Clear();
            txtAmountPaid.Clear();
            lblChange.Text = "Change: " + PassengerStore.Money(0m);
            txtReference.Clear();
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

                AttachFocusGlow(cboGender, card);
                AttachFocusGlow(cboDoc, card);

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

                PassengerFormEntry prev;
                if (oldValues.TryGetValue(i, out prev))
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

            for (int i = 0; i < paxEntries.Count; i++)
            {
                PassengerFormEntry cur = paxEntries[i];
                PassengerFormEntry nextPax = (i + 1 < paxEntries.Count) ? paxEntries[i + 1] : null;
                Control afterDoc = nextPax != null ? (Control)nextPax.FirstName : btnNext;

                EnableEnterNavigation(cur.FirstName, cur.MiddleName);
                EnableEnterNavigation(cur.MiddleName, cur.LastName);
                EnableEnterNavigation(cur.LastName, cur.Dob);
                EnableEnterNavigation(cur.Dob, cur.Gender);
                EnableEnterNavigation(cur.Gender, cur.Nationality);
                EnableEnterNavigation(cur.Nationality, cur.DocType);
                EnableEnterNavigation(cur.DocType, cur.DocNumber);

                EnableEnterNavigation(cur.DocNumber, null, () =>
                {
                    if (cur.SeniorCitizen.Checked && cur.SeniorId.Enabled)
                    {
                        pnlPaxList.ScrollControlIntoView(cur.SeniorId);
                        cur.SeniorId.Focus();
                    }
                    else if (cur.Pwd.Checked && cur.PwdId.Enabled)
                    {
                        pnlPaxList.ScrollControlIntoView(cur.PwdId);
                        cur.PwdId.Focus();
                    }
                    else if (afterDoc != null && afterDoc.CanFocus)
                    {
                        if (nextPax != null)
                            pnlPaxList.ScrollControlIntoView(afterDoc);
                        afterDoc.Focus();
                    }
                });

                EnableEnterNavigation(cur.SeniorId, afterDoc);
                EnableEnterNavigation(cur.PwdId, afterDoc);
            }

            if (paxEntries.Count > 0)
            {
                BeginInvoke((Action)(() =>
                {
                    if (paxEntries[0].FirstName.CanFocus)
                        paxEntries[0].FirstName.Focus();
                }));
            }

            pnlPaxList.ResumeLayout(true);
            SyncPassengerSeatAssignments();
        }

        private void SyncPassengerSeatAssignments()
        {
            for (int i = 0; i < paxEntries.Count; i++)
            {
                if (i < selectedSeats.Count)
                    paxEntries[i].SeatTag.Text = "Seat: " + selectedSeats[i].SeatNumber;
                else
                    paxEntries[i].SeatTag.Text = "Seat: Unassigned";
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
                if (selectedSeats.Count >= needed)
                {
                    MessageBox.Show("You have already selected " + needed + " seat(s). Unselect one first to change.",
                        "Seat Limit Reached", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (!PassengerStore.TryLockSeat(seat, user))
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
                string stepErr = ValidateCurrentStep(s);
                if (stepErr != null)
                {
                    MessageBox.Show(stepErr, "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    GoToStep(s);
                    return;
                }
            }

            List<PassengerInfo> passengers = BuildPassengerListFromForm();
            FareBreakdown fare = PassengerStore.CalculateDetailedFare(
                current, selectedReturnFlight, selectedSeats, passengers, txtPromo.Text);

            decimal amountPaid;
            if (string.IsNullOrWhiteSpace(txtAmountPaid.Text) ||
                !decimal.TryParse(txtAmountPaid.Text.Trim(), out amountPaid) ||
                amountPaid < fare.Total)
            {
                MessageBox.Show(
                    "Please enter a valid payment amount at least equal to " + PassengerStore.Money(fare.Total) + ".",
                    "Payment Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!Regex.IsMatch(txtReference.Text.Trim(), @"^\d{9}$"))
            {
                MessageBox.Show("Enter 9 digits only after +639 (example: 171234567).", "Reference Number Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string method = cboMethod.SelectedItem.ToString();
            string reference = "+639" + txtReference.Text.Trim();

            string msg;
            if (!PassengerStore.ProcessPayment(method, reference, fare.Total, out msg))
            {
                MessageBox.Show(msg, "Payment Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal change = amountPaid - fare.Total;
            MessageBox.Show(
                "Payment details accepted. Change: " + PassengerStore.Money(change) + "\r\nSubmitting reservation for approval...",
                "Payment Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

            BookingInfo booking = PassengerStore.SubmitReservationPendingApproval(
                user, current, selectedReturnFlight, selectedSeats, passengers, fare, method, reference, amountPaid);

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

    public class BookingConfirmationForm : Form
    {
        public BookingConfirmationForm(BookingInfo booking)
        {
            Text = "Booking Receipt & Status — " + booking.PnrCode;
            Size = new Size(640, 500);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5F);

            Panel pnlBanner = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = UiKit.Navy };
            pnlBanner.Controls.Add(UiKit.MakeLabel("RESERVATION SUBMITTED — PENDING APPROVAL", 13F, FontStyle.Bold, UiKit.GoldBright, 20, 16));
            pnlBanner.Controls.Add(UiKit.MakeLabel("PNR: " + booking.PnrCode + "   |   Receipt No.: " + booking.ReceiptNumber, 9.5F, FontStyle.Bold, Color.White, 20, 44));

            string paxSummary = string.Join("\r\n", booking.Passengers.Select((p, idx) =>
                "  " + (idx + 1) + ". " + p.FullName + " (" + p.PassengerType + ") — Seat " +
                (p.AssignedSeat != null ? p.AssignedSeat.SeatNumber : "-") + " — " + p.AppliedDiscountLabel).ToArray());

            string flightLine = booking.Flight != null
                ? booking.Flight.FlightNumber + " (" + booking.Flight.Origin.Code + " → " + booking.Flight.Destination.Code + ") on " + booking.Flight.Departure.ToString("MMM dd, yyyy hh:mm tt")
                : "N/A";

            Label lblBody = new Label
            {
                Location = new Point(20, 90),
                Size = new Size(585, 290),
                ForeColor = UiKit.TextDark,
                Font = new Font("Segoe UI", 9.5F),
                Text =
                    "Flight:             " + flightLine + "\r\n" +
                    "Reservation Status: " + booking.ReservationStatus + "\r\n" +
                    "Payment Status:     " + booking.PaymentStatus + " (" + booking.PaymentMethod + " • " + booking.PaymentReference + ")\r\n" +
                    "Ticket Status:      " + booking.TicketStatus + "\r\n" +
                    "24h Review Target:  " + booking.ReviewDeadline.ToString("MMM dd, yyyy hh:mm tt") + "\r\n\r\n" +
                    "Passengers:\r\n" + paxSummary + "\r\n\r\n" +
                    "Total Amount:       " + PassengerStore.Money(booking.Fare.Total) + "\r\n" +
                    "Amount Paid:        " + PassengerStore.Money(booking.AmountPaid) + "\r\n" +
                    "Change:             " + PassengerStore.Money(booking.Change)
            };

            Button btnReceipt = UiKit.MakeButton("Open Receipt PDF", 20, 400, 175, 40, false);
            btnReceipt.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(booking.ReceiptPdfPath) || !File.Exists(booking.ReceiptPdfPath))
                    booking.ReceiptPdfPath = Receipt.GeneratePdf(booking);
                Passenger.OpenPdfFile(booking.ReceiptPdfPath);
            };

            Button btnTicketPending = UiKit.MakeButton("Ticket: Pending / Processing", 205, 400, 225, 40, false);
            btnTicketPending.Enabled = false;

            Button btnClose = UiKit.MakeButton("Done", 440, 400, 165, 40, true);
            btnClose.Click += (s, e) =>
            {
                FeedbackDialog.AskAfterBooking(this, booking);
                Close();
            };

            Controls.AddRange(new Control[] { pnlBanner, lblBody, btnReceipt, btnTicketPending, btnClose });
        }
    }
}