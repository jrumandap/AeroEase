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

            if (f != null && f.Seats != null)
            {
                PassengerStore.SaveFlightSeatsToDb(f.FlightId, f.Seats);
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

            PassengerStore.SaveFlightSeatsToDb(f.FlightId, f.Seats);

            RenderFlightSeats();
            if (DataChanged != null) DataChanged();
        }
    }
}