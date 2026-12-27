using System;
using System.Data.SQLite;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace TrafikKontrolu
{
    public static class DatabaseHelper
    {
        private static readonly string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "trafik_oyunu.db");
        private static readonly string connectionString = $"Data Source={dbPath};Version=3;";

        public static SQLiteConnection GetConnection()
        {
            return new SQLiteConnection(connectionString);
        }

        public static void InitializeDatabase()
        {
            if (!File.Exists(dbPath))
            {
                SQLiteConnection.CreateFile(dbPath);
            }

            using (var conn = GetConnection())
            {
                conn.Open();

                string createKullanicilar = @"
                    CREATE TABLE IF NOT EXISTS Kullanicilar (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        KullaniciAdi TEXT UNIQUE NOT NULL,
                        Sifre TEXT NOT NULL,
                        KayitTarihi TEXT NOT NULL
                    );";

                string createSkorlar = @"
                    CREATE TABLE IF NOT EXISTS OyunSkorlari (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        KullaniciId INTEGER NOT NULL,
                        Seviye INTEGER NOT NULL,
                        Puan INTEGER NOT NULL,
                        GecirilenArac INTEGER NOT NULL,
                        KurtarilanAmbulans INTEGER NOT NULL,
                        Tarih TEXT NOT NULL,
                        FOREIGN KEY (KullaniciId) REFERENCES Kullanicilar(Id)
                    );";

                using (var cmd = new SQLiteCommand(createKullanicilar, conn))
                {
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new SQLiteCommand(createSkorlar, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static string HashSifre(string sifre)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(sifre));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("x2"));
                }
                return builder.ToString();
            }
        }
    }
}