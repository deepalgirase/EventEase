using System.Data.SqlClient;

namespace EventEase.Data
{
    public static class DbHelper
    {
        public static string ConnectionString = @"Data Source=localhost; Initial Catalog=EventEaseDB; Integrated Security=True; TrustServerCertificate=True;";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
        }
    }
}