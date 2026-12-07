using System;
using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;

namespace WinFormsApp1
{
    public static class DbHelper
    {
        private static readonly string DbPath = Path.Combine(AppContext.BaseDirectory, "minigames.db");

        private static string ConnectionString => $"Data Source={DbPath}";

        public static int Execute(string query, params SqliteParameter[] parameters)
        {
            using var connection = new SqliteConnection(ConnectionString);
            using var command = new SqliteCommand(query, connection);
            if (parameters != null) command.Parameters.AddRange(parameters);
            connection.Open();
            return command.ExecuteNonQuery();
        }

        public static DataTable GetData(string query, params SqliteParameter[] parameters)
        {
            var dt = new DataTable();
            using var connection = new SqliteConnection(ConnectionString);
            using var command = new SqliteCommand(query, connection);

            if (parameters != null)
                command.Parameters.AddRange(parameters);

            connection.Open();

            using var reader = command.ExecuteReader();
            dt.Load(reader);

            return dt;
        }

        public static bool SaveGameRecord(string tableName, string columnName, int playerId, int newRecord)
            => SaveRecordCore(tableName, columnName, playerId, newRecord, minimize: false);

        public static bool SaveMinRecord(string tableName, string columnName, int playerId, int newRecord)
            => SaveRecordCore(tableName, columnName, playerId, newRecord, minimize: true);

        private static bool SaveRecordCore(string tableName, string columnName, int playerId, int newRecord, bool minimize)
        {
            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var tx = conn.BeginTransaction();

            object current;
            using (var sel = new SqliteCommand($"SELECT [{columnName}] FROM [{tableName}] WHERE Id_p = @p", conn, tx))
            {
                sel.Parameters.AddWithValue("@p", playerId);
                current = sel.ExecuteScalar();
            }

            bool improved;
            if (current == null || current == DBNull.Value)
            {
                using var ins = new SqliteCommand(
                    $"INSERT INTO [{tableName}] (Id_p, [{columnName}]) VALUES (@p, @r)", conn, tx);
                ins.Parameters.AddWithValue("@p", playerId);
                ins.Parameters.AddWithValue("@r", newRecord);
                ins.ExecuteNonQuery();
                improved = true;
            }
            else
            {
                int cur = Convert.ToInt32(current);
                improved = minimize
                    ? (cur <= 0 || newRecord < cur)
                    : (newRecord > cur);
                if (improved)
                {
                    using var upd = new SqliteCommand(
                        $"UPDATE [{tableName}] SET [{columnName}] = @r WHERE Id_p = @p", conn, tx);
                    upd.Parameters.AddWithValue("@r", newRecord);
                    upd.Parameters.AddWithValue("@p", playerId);
                    upd.ExecuteNonQuery();
                }
            }

            tx.Commit();
            return improved;
        }
    }
}