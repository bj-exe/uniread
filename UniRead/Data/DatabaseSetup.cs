using System;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace UniRead.Data
{
    public static class DatabaseSetup
    {
        public static void Run(string scriptPath, string connectionString)
        {
            try
            {
                if (string.IsNullOrEmpty(scriptPath) || !File.Exists(scriptPath)) return;

                // The script creates UniReadDb itself, so connect to master first.
                SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(connectionString);
                builder.InitialCatalog = "master";

                string[] batches = Regex.Split(File.ReadAllText(scriptPath), @"^\s*GO\s*$",
                    RegexOptions.Multiline | RegexOptions.IgnoreCase);

                using (SqlConnection conn = new SqlConnection(builder.ConnectionString))
                {
                    conn.Open();
                    foreach (string batch in batches)
                    {
                        if (string.IsNullOrWhiteSpace(batch)) continue;
                        using (SqlCommand cmd = new SqlCommand(batch, conn))
                        {
                            cmd.CommandTimeout = 60;
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("UniRead database setup failed: " + ex);
            }
        }
    }
}
