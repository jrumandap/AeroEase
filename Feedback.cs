using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Npgsql;

namespace AeroEase
{
    public class FeedbackInfo
    {
        public int FeedbackId { get; set; }
        public string Username { get; set; }
        public string PnrCode { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // Saves and reads passenger feedback. The table is created automatically if it does not exist yet.
    public static class FeedbackStore
    {
        private static bool tableReady = false;

        private static void EnsureTable(NpgsqlConnection conn)
        {
            if (tableReady) return;

            const string sql = @"CREATE TABLE IF NOT EXISTS feedback (
                feedback_id SERIAL PRIMARY KEY,
                username    VARCHAR(100) NOT NULL,
                pnr_code    VARCHAR(20),
                rating      INT NOT NULL CHECK (rating BETWEEN 1 AND 5),
                comment     TEXT,
                created_at  TIMESTAMP NOT NULL DEFAULT NOW()
            )";
            using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
            {
                cmd.ExecuteNonQuery();
            }
            tableReady = true;
        }

        public static bool Save(string username, string pnrCode, int rating, string comment, out string error)
        {
            error = null;
            try
            {
                using (NpgsqlConnection conn = DbConfig.GetConnection())
                {
                    conn.Open();
                    EnsureTable(conn);

                    const string sql = @"INSERT INTO feedback (username, pnr_code, rating, comment)
                        VALUES (@user, @pnr, @rating, @comment)";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@user", username ?? "");
                        cmd.Parameters.AddWithValue("@pnr", string.IsNullOrWhiteSpace(pnrCode) ? (object)DBNull.Value : pnrCode);
                        cmd.Parameters.AddWithValue("@rating", rating);
                        cmd.Parameters.AddWithValue("@comment", string.IsNullOrWhiteSpace(comment) ? (object)DBNull.Value : comment.Trim());
                        cmd.ExecuteNonQuery();
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        // Newest first. Returns an empty list if the table or database is not available.
        public static List<FeedbackInfo> GetAll()
        {
            List<FeedbackInfo> list = new List<FeedbackInfo>();
            try
            {
                using (NpgsqlConnection conn = DbConfig.GetConnection())
                {
                    conn.Open();
                    EnsureTable(conn);

                    const string sql = @"SELECT feedback_id, username, pnr_code, rating, comment, created_at
                        FROM feedback ORDER BY created_at DESC, feedback_id DESC";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                    using (NpgsqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new FeedbackInfo
                            {
                                FeedbackId = r.GetInt32(0),
                                Username = r.GetString(1),
                                PnrCode = r.IsDBNull(2) ? "" : r.GetString(2),
                                Rating = r.GetInt32(3),
                                Comment = r.IsDBNull(4) ? "" : r.GetString(4),
                                CreatedAt = r.GetDateTime(5)
                            });
                        }
                    }
                }
            }
            catch
            {
            }
            return list;
        }
    }

    // Five clickable stars.
    public class StarRatingControl : Control
    {
        private const int StarSize = 50;
        private int current;
        private int hover;

        public event Action ValueChanged;

        public int Value
        {
            get { return current; }
            set
            {
                current = Math.Max(0, Math.Min(5, value));
                Invalidate();
                if (ValueChanged != null) ValueChanged();
            }
        }

        public StarRatingControl()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            Size = new Size(StarSize * 5, StarSize + 4);
            TabStop = false;
        }

        private int StarAt(int x)
        {
            int idx = x / StarSize + 1;
            return Math.Max(1, Math.Min(5, idx));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = StarAt(e.X);
            if (idx != hover)
            {
                hover = idx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = 0;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Value = StarAt(e.X);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            int shown = hover > 0 ? hover : current;

            using (Font f = new Font("Segoe UI Symbol", 28F))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int i = 1; i <= 5; i++)
                {
                    Color c = i <= shown ? UiKit.GoldBright : Color.FromArgb(203, 213, 225);
                    using (SolidBrush b = new SolidBrush(c))
                    {
                        e.Graphics.DrawString("\u2605", f, b, new RectangleF((i - 1) * StarSize, 0, StarSize, StarSize), sf);
                    }
                }
            }
        }
    }

    // Shown after the passenger clicks "Done" on the booking confirmation.
    // Rating is required, the comment is optional.
    public class FeedbackDialog : Form
    {
        private static readonly string[] RatingText =
        {
            "Tap a star to rate",
            "Very hard to use",
            "Needs a lot of improvement",
            "It was okay",
            "Easy to use",
            "Very easy to use"
        };

        private readonly BookingInfo booking;
        private readonly StarRatingControl stars = new StarRatingControl();
        private readonly Label lblRatingText = new Label();
        private readonly TextBox txtComment = new TextBox();

        public static void AskAfterBooking(IWin32Window owner, BookingInfo booking)
        {
            if (booking == null) return;
            using (FeedbackDialog dlg = new FeedbackDialog(booking))
            {
                dlg.ShowDialog(owner);
            }
        }

        public FeedbackDialog(BookingInfo b)
        {
            booking = b;

            Text = "Your Feedback";
            ClientSize = new Size(460, 410);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5F);

            Panel pnlBanner = new Panel { Dock = DockStyle.Top, Height = 74, BackColor = UiKit.Navy };
            pnlBanner.Controls.Add(UiKit.MakeLabel("How was your booking experience?", 13F, FontStyle.Bold, UiKit.GoldBright, 20, 14));
            pnlBanner.Controls.Add(UiKit.MakeLabel("Your feedback helps us improve AeroEase.", 9.5F, FontStyle.Regular, Color.White, 20, 42));

            Label lblAsk = UiKit.MakeLabel("How easy was it to use the website?", 9.5F, FontStyle.Bold, UiKit.TextDark, 24, 92);

            stars.Location = new Point((460 - stars.Width) / 2, 120);
            stars.ValueChanged += () => lblRatingText.Text = RatingText[stars.Value];

            lblRatingText.AutoSize = false;
            lblRatingText.TextAlign = ContentAlignment.MiddleCenter;
            lblRatingText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblRatingText.ForeColor = UiKit.TextMuted;
            lblRatingText.SetBounds(0, 176, 460, 26);
            lblRatingText.Text = RatingText[0];

            Label lblComment = UiKit.MakeLabel("Comments (optional)", 9F, FontStyle.Bold, UiKit.TextMuted, 24, 212);

            txtComment.Multiline = true;
            txtComment.ScrollBars = ScrollBars.Vertical;
            txtComment.SetBounds(24, 236, 412, 100);
            txtComment.MaxLength = 1000;
            txtComment.PlaceholderText = "Anything we should improve? Did you get an error or find something confusing?";
            UiKit.StyleInput(txtComment);

            Button btnSkip = UiKit.MakeButton("Skip", 214, 356, 100, 40, false);
            Button btnSubmit = UiKit.MakeButton("Submit", 326, 356, 110, 40, true);
            btnSkip.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            btnSubmit.Click += (s, e) => Submit();

            Controls.AddRange(new Control[] { pnlBanner, lblAsk, stars, lblRatingText, lblComment, txtComment, btnSkip, btnSubmit });
            AcceptButton = btnSubmit;
        }

        private void Submit()
        {
            if (stars.Value < 1)
            {
                MessageBox.Show("Please choose a star rating first.", "Rating Needed", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string error;
            if (!FeedbackStore.Save(booking.Username, booking.PnrCode, stars.Value, txtComment.Text, out error))
            {
                MessageBox.Show("Your feedback could not be saved.\r\n" + error, "Feedback Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show("Thank you for your feedback!", "Feedback Sent", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}