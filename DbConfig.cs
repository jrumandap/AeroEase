using Npgsql;

namespace AeroEase
{
    public static class DbConfig
    {
        public const string ConnectionString =
            "Host=localhost;Port=5432;Database=aeroease_db;Username=postgres;Password=byoku1405;";

        public static NpgsqlConnection CreateConnection()
        {
            return new NpgsqlConnection(ConnectionString);
        }
    }
}