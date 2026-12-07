using System.IO;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace WinFormsApp1
{
    internal static class DbInitializer
    {
        public static void EnsureCreated()
        {
            SQLitePCL.Batteries.Init();

            string dbPath = Path.Combine(System.AppContext.BaseDirectory, "minigames.db");
            using var conn = new SqliteConnection($"Data Source={dbPath}");
            conn.Open();

            string sql = @"
                CREATE TABLE IF NOT EXISTS polzovately (
                    Id_p     INTEGER PRIMARY KEY AUTOINCREMENT,
                    Login    TEXT NOT NULL UNIQUE COLLATE NOCASE,
                    password TEXT NOT NULL COLLATE NOCASE
                );
                CREATE TABLE IF NOT EXISTS zmeyka       (Id_p INTEGER PRIMARY KEY, Record_zmey   INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE IF NOT EXISTS saper        (Id_p INTEGER PRIMARY KEY, Record_sap    INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE IF NOT EXISTS Mboy         (Id_p INTEGER PRIMARY KEY, Record_Mboy   INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE IF NOT EXISTS BB           (Id_p INTEGER PRIMARY KEY, Record_BB     INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE IF NOT EXISTS Ludka        (Id_p INTEGER PRIMARY KEY, Record_Ludka  INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE IF NOT EXISTS ygaday_slovo (Id_p INTEGER PRIMARY KEY, Record_Y_S    INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE IF NOT EXISTS ygaday_cislo (Id_p INTEGER PRIMARY KEY, Record_Y_CH   INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE IF NOT EXISTS tetriss      (Id_p INTEGER PRIMARY KEY, Record_tet    INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE IF NOT EXISTS shashki      (Id_p INTEGER PRIMARY KEY, Record_shahki INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE IF NOT EXISTS Shamati      (Id_p INTEGER PRIMARY KEY, Record_shamati INTEGER NOT NULL DEFAULT 0);
            ";

            using var cmd = new SqliteCommand(sql, conn);
            cmd.ExecuteNonQuery();
        }
    }
}