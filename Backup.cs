using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace AeroEase
{
    [Serializable]
    public class BackupSnapshot
    {
        public DateTime CreatedAt { get; set; }
        public List<FlightInfo> Flights { get; set; }
        public List<BookingInfo> Bookings { get; set; }
    }

    // One "Backup" button. Every backup is saved automatically in the backup folder and
    // listed below, with Restore and Delete beside each file.
    public class AdminBackupView : UserControl
    {
        public event Action Restored;

        private readonly DataGridView dgv = new DataGridView();
        private readonly Label lblStatus = new Label();
        private readonly Label lblEmpty = new Label();

        public static string BackupFolder
        {
            get
            {
                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AeroEaseBackups");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public AdminBackupView()
        {
            Font = new Font("Segoe UI", 9.5F);
            BackColor = UiKit.Bg;
            Dock = DockStyle.Fill;

            Panel pnlTop = new Panel { Dock = DockStyle.Top, Height = 104, BackColor = Color.White };
            pnlTop.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UiKit.Border))
                    e.Graphics.DrawLine(p, 0, pnlTop.Height - 1, pnlTop.Width, pnlTop.Height - 1);
            };
            pnlTop.Controls.Add(UiKit.MakeLabel("Backup & Restore", 13F, FontStyle.Bold, UiKit.Navy, 24, 14));
            pnlTop.Controls.Add(UiKit.MakeLabel("Back up flights and reservations, then restore or delete any saved backup below.", 9F, FontStyle.Regular, UiKit.TextMuted, 24, 42));

            Button btnBackup = UiKit.MakeButton("Backup", 24, 56, 150, 38, true);
            btnBackup.Click += (s, e) => CreateBackup();

            lblStatus.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblStatus.ForeColor = UiKit.TextMuted;
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(190, 66);
            lblStatus.Text = "";

            pnlTop.Controls.AddRange(new Control[] { btnBackup, lblStatus });

            UiKit.StyleGrid(dgv);
            dgv.Dock = DockStyle.Fill;
            dgv.Columns.Add("file", "Backup File");
            dgv.Columns.Add("created", "Created");
            dgv.Columns.Add("size", "Size");
            dgv.Columns.Add("flights", "Flights");
            dgv.Columns.Add("bookings", "Reservations");

            DataGridViewButtonColumn colRestore = new DataGridViewButtonColumn
            {
                Name = "restore",
                HeaderText = "",
                Text = "Restore",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 110
            };
            DataGridViewButtonColumn colDelete = new DataGridViewButtonColumn
            {
                Name = "delete",
                HeaderText = "",
                Text = "Delete",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 110
            };
            colDelete.DefaultCellStyle.ForeColor = Color.Firebrick;
            dgv.Columns.Add(colRestore);
            dgv.Columns.Add(colDelete);
            dgv.Columns["file"].FillWeight = 160;
            dgv.Columns["created"].FillWeight = 100;
            dgv.Columns["size"].FillWeight = 50;
            dgv.Columns["flights"].FillWeight = 50;
            dgv.Columns["bookings"].FillWeight = 60;
            dgv.CellContentClick += Dgv_CellContentClick;

            lblEmpty.Dock = DockStyle.Fill;
            lblEmpty.TextAlign = ContentAlignment.MiddleCenter;
            lblEmpty.Font = new Font("Segoe UI", 10.5F);
            lblEmpty.ForeColor = UiKit.TextMuted;
            lblEmpty.BackColor = Color.White;
            lblEmpty.Text = "No backups yet.\r\nClick Backup to save your first backup file.";

            Panel host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 18, 24, 24), BackColor = UiKit.Bg };
            host.Controls.Add(dgv);
            host.Controls.Add(lblEmpty);

            Controls.Add(host);
            Controls.Add(pnlTop);

            RefreshData();
        }

        public void RefreshData()
        {
            dgv.Rows.Clear();

            List<FileInfo> files = new List<FileInfo>();
            try
            {
                files = new DirectoryInfo(BackupFolder)
                    .GetFiles("AeroEase_Backup_*.xml")
                    .OrderByDescending(f => f.LastWriteTime)
                    .ToList();
            }
            catch
            {
            }

            foreach (FileInfo fi in files)
            {
                int flightCount = 0;
                int bookingCount = 0;
                try
                {
                    XDocument doc = XDocument.Load(fi.FullName);
                    XElement fl = doc.Root.Element("Flights");
                    XElement bk = doc.Root.Element("Bookings");
                    flightCount = fl != null ? fl.Elements().Count() : 0;
                    bookingCount = bk != null ? bk.Elements().Count() : 0;
                }
                catch
                {
                }

                int idx = dgv.Rows.Add(
                    fi.Name,
                    fi.LastWriteTime.ToString("MMM dd, yyyy  hh:mm tt"),
                    FormatSize(fi.Length),
                    flightCount,
                    bookingCount);
                dgv.Rows[idx].Tag = fi.FullName;
            }

            bool any = dgv.Rows.Count > 0;
            dgv.Visible = any;
            lblEmpty.Visible = !any;
            if (any) dgv.ClearSelection();
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.#") + " KB";
            return (bytes / 1024.0 / 1024.0).ToString("0.#") + " MB";
        }

        private void Dgv_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            string path = dgv.Rows[e.RowIndex].Tag as string;
            if (string.IsNullOrEmpty(path)) return;

            string col = dgv.Columns[e.ColumnIndex].Name;
            if (col == "restore") RestoreBackup(path);
            else if (col == "delete") DeleteBackup(path);
        }

        private void CreateBackup()
        {
            try
            {
                PassengerStore.RefreshFromDb();

                BackupSnapshot snap = new BackupSnapshot
                {
                    CreatedAt = DateTime.Now,
                    Flights = PassengerStore.Flights,
                    Bookings = PassengerStore.Bookings
                };

                string xml;
                XmlSerializer serializer = new XmlSerializer(typeof(BackupSnapshot));
                using (StringWriter sw = new StringWriter())
                {
                    serializer.Serialize(sw, snap);
                    xml = sw.ToString();
                }

                string name = "AeroEase_Backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xml";
                string path = Path.Combine(BackupFolder, name);
                File.WriteAllText(path, xml, Encoding.UTF8);

                RefreshData();
                foreach (DataGridViewRow row in dgv.Rows)
                {
                    if ((row.Tag as string) == path)
                    {
                        row.Selected = true;
                        break;
                    }
                }
                lblStatus.Text = "Backup saved: " + name;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to create backup: " + ex.Message, "Backup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RestoreBackup(string path)
        {
            DialogResult confirm = MessageBox.Show(
                "Restore \"" + Path.GetFileName(path) + "\"?\r\n\r\n" +
                "All current reservations will be replaced by the reservations in this backup. " +
                "Flights from the backup are restored too.",
                "Confirm Restore", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                BackupSnapshot snap;
                XmlSerializer serializer = new XmlSerializer(typeof(BackupSnapshot));
                using (StringReader sr = new StringReader(File.ReadAllText(path, Encoding.UTF8)))
                {
                    snap = serializer.Deserialize(sr) as BackupSnapshot;
                }

                if (snap == null || snap.Flights == null || snap.Bookings == null)
                {
                    MessageBox.Show("This backup file is not valid.", "Restore Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int restored = PassengerStore.RestoreFromBackup(snap.Flights, snap.Bookings);

                lblStatus.Text = "Restored from: " + Path.GetFileName(path);
                if (Restored != null) Restored();
                MessageBox.Show("Backup restored. " + restored + " reservation(s) are back.", "Restore Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to restore backup: " + ex.Message, "Restore Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteBackup(string path)
        {
            DialogResult confirm = MessageBox.Show(
                "Delete \"" + Path.GetFileName(path) + "\"? This cannot be undone.",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                File.Delete(path);
                lblStatus.Text = "Deleted: " + Path.GetFileName(path);
                RefreshData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to delete backup: " + ex.Message, "Delete Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}