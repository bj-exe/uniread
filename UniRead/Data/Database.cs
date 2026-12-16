using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace UniRead.Data
{
    public static class Database
    {
        // Set once at startup from appsettings.json (see Program.cs).
        public static string ConnectionString { get; set; }

        public static SqlParameter Param(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }

        public static DataTable Query(string procedure, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = CreateCommand(conn, procedure, parameters))
            {
                DataTable table = new DataTable();
                new SqlDataAdapter(cmd).Fill(table);
                return table;
            }
        }

        public static void Execute(string procedure, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = CreateCommand(conn, procedure, parameters))
            {
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public static int ScalarInt(string procedure, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = CreateCommand(conn, procedure, parameters))
            {
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static SqlCommand CreateCommand(SqlConnection conn, string procedure, SqlParameter[] parameters)
        {
            SqlCommand cmd = new SqlCommand(procedure, conn);
            cmd.CommandType = CommandType.StoredProcedure;
            if (parameters != null) cmd.Parameters.AddRange(parameters);
            return cmd;
        }

        public static string Text(DataRow row, string column)
        {
            return row[column] as string;
        }

        public static double? Number(DataRow row, string column)
        {
            return row[column] is DBNull ? (double?)null : Convert.ToDouble(row[column]);
        }

        public static decimal? Money(DataRow row, string column)
        {
            return row[column] is DBNull ? (decimal?)null : Convert.ToDecimal(row[column]);
        }
    }
}
