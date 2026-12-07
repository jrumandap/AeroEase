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
            btnMarkPaid.Click += (s, e) => SetPaymentStatus("Payment Verified");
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
            PassengerStore.RefreshFromDb();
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

                if (string.Equals(b.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(b.PaymentStatus, "Payment Verified", StringComparison.OrdinalIgnoreCase))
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
            if (string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(status, "Payment Verified", StringComparison.OrdinalIgnoreCase))
                b.PaidAt = DateTime.Now;
            PassengerStore.SaveBookingToDb(b);
            RefreshData();
            if (DataChanged != null) DataChanged();
        }
    }
}