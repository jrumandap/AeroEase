using System;
using System.Windows.Forms;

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
            lblWelcome.Text = "Welcome, " + activeUser + " (Customer)";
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