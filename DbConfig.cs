using System;
using Npgsql;

namespace AeroEase
{
    public static class DbConfig
    {
        private const string Host = "localhost";
        private const string Port = "5432";
        private const string Database = "aeroease_db";
        private const string Username = "postgres";
        private const string Password = "1234";

        public static string ConnectionString
        {
            get
            {
                return string.Format(
                    "Host={0};Port={1};Database={2};Username={3};Password={4};",
                    Host,
                    Port,
                    Database,
                    Username,
                    Password
                );
            }
        }

        public static NpgsqlConnection GetConnection()
        {
            return new NpgsqlConnection(ConnectionString);
        }

        public static bool TestConnection(out string errorMessage)
        {
            try
            {
                using (NpgsqlConnection conn = GetConnection())
                {
                    conn.Open();
                    errorMessage = null;
                    return true;
                }
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }
    }
}