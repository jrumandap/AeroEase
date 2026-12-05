using System;
using System.Windows.Forms;
using Npgsql;

namespace AeroEase
{
    public partial class Customer : Form
    {
        private readonly string activeUser;

        public Customer() : this("customer")
        {
        }

        public Customer(string username)
        {
            InitializeComponent();
            activeUser = string.IsNullOrWhiteSpace(username) ? "customer" : username;
            lblWelcome.Text = LoadCustomerGreeting(activeUser);
        }

        private static string LoadCustomerGreeting(string username)
        {
            const string sql = @"
                SELECT first_name, last_name, account_status
                FROM clients
                WHERE LOWER(username) = LOWER(@username)
                LIMIT 1;";

            try
            {
                using (var conn = DbConfig.CreateConnection())
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@username", username);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string fullName = $"{reader.GetString(0)} {reader.GetString(1)}".Trim();
                            string status = reader.IsDBNull(2) ? "Active" : reader.GetString(2);
                            return $"Welcome, {fullName} (@{username} • {status})";
                        }
                    }
                }
            }
            catch
            {
                // Keep basic greeting when DB connection is unavailable during UI checks.
            }

            return "Welcome, " + username + " (Customer)";
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            Login loginForm = new Login();
            loginForm.FormClosed += (s, args) => this.Close();
            loginForm.Show();
            this.Hide();
        }
    }
}