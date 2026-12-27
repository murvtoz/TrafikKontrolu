using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TrafikKontrolu
{
    public partial class RegisterForm : Form
    {
        public RegisterForm()
        {
            InitializeComponent();
            ArayuzuGuzellestir();
        }

        private void ArayuzuGuzellestir()
        {
            this.Text = "Trafik Kontrolü - Kayıt Ol";
            this.Size = new Size(440, 460);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(24, 28, 36);

            // Eski etiketleri ve tasarımcı kontrollerini gizle
            foreach (Control c in this.Controls)
                c.Visible = false;

            Label lblBaslik = new Label
            {
                Text = "Yeni Hesap Oluştur",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(400, 38),
                Location = new Point(12, 24),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(lblBaslik);

            Label lblAlt = new Label
            {
                Text = "Skorlarını kaydetmek için bilgilerini gir",
                Font = new Font("Segoe UI", 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(160, 174, 192),
                AutoSize = false,
                Size = new Size(400, 22),
                Location = new Point(12, 62),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(lblAlt);

            // Kullanıcı Adı
            this.Controls.Add(EtiketOlustur("Kullanıcı Adı", new Point(56, 108)));
            txtKullaniciAdi.Visible = true;
            txtKullaniciAdi.Location = new Point(56, 130);
            txtKullaniciAdi.Size = new Size(310, 28);
            txtKullaniciAdi.Font = new Font("Segoe UI", 10.5f);
            txtKullaniciAdi.BackColor = Color.FromArgb(36, 42, 54);
            txtKullaniciAdi.ForeColor = Color.White;
            txtKullaniciAdi.BorderStyle = BorderStyle.FixedSingle;
            txtKullaniciAdi.BringToFront();

            // Şifre
            this.Controls.Add(EtiketOlustur("Şifre", new Point(56, 176)));
            txtSifre.Visible = true;
            txtSifre.Location = new Point(56, 198);
            txtSifre.Size = new Size(310, 28);
            txtSifre.Font = new Font("Segoe UI", 10.5f);
            txtSifre.BackColor = Color.FromArgb(36, 42, 54);
            txtSifre.ForeColor = Color.White;
            txtSifre.BorderStyle = BorderStyle.FixedSingle;
            txtSifre.UseSystemPasswordChar = true;
            txtSifre.BringToFront();

            // Şifre Tekrar (mevcut txtSifreTekrar kontrolünü kullanır)
            this.Controls.Add(EtiketOlustur("Şifre Tekrar", new Point(56, 244)));
            txtSifreTekrar.Visible = true;
            txtSifreTekrar.Location = new Point(56, 266);
            txtSifreTekrar.Size = new Size(310, 28);
            txtSifreTekrar.Font = new Font("Segoe UI", 10.5f);
            txtSifreTekrar.BackColor = Color.FromArgb(36, 42, 54);
            txtSifreTekrar.ForeColor = Color.White;
            txtSifreTekrar.BorderStyle = BorderStyle.FixedSingle;
            txtSifreTekrar.UseSystemPasswordChar = true;
            txtSifreTekrar.BringToFront();

            // Kayıt Ol Butonu
            btnKaydet.Visible = true;
            btnKaydet.Text = "KAYIT OL";
            btnKaydet.Location = new Point(56, 318);
            btnKaydet.Size = new Size(310, 44);
            btnKaydet.BackColor = Color.FromArgb(34, 197, 94);
            btnKaydet.ForeColor = Color.White;
            btnKaydet.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            btnKaydet.FlatStyle = FlatStyle.Flat;
            btnKaydet.FlatAppearance.BorderSize = 0;
            btnKaydet.Cursor = Cursors.Hand;
            btnKaydet.BringToFront();

            // Geri Dön Butonu
            Button btnGeri = new Button
            {
                Text = "Geri Dön",
                Location = new Point(56, 370),
                Size = new Size(310, 36),
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnGeri.FlatAppearance.BorderSize = 0;
            btnGeri.Click += (s, e) => this.Close();
            this.Controls.Add(btnGeri);
        }

        private Label EtiketOlustur(string yazi, Point konum)
        {
            return new Label
            {
                Text = yazi,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = konum,
                AutoSize = true
            };
        }

        private void label1_Click(object sender, EventArgs e)
        {
        }

        private void RegisterForm_Load(object sender, EventArgs e)
        {
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            string kullaniciAdi = txtKullaniciAdi.Text.Trim();
            string sifre = txtSifre.Text;
            string sifreTekrar = txtSifreTekrar.Text;

            if (string.IsNullOrEmpty(kullaniciAdi) || string.IsNullOrEmpty(sifre))
            {
                MessageBox.Show("Lütfen kullanıcı adı ve şifre alanlarını doldurun.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (sifre != sifreTekrar)
            {
                MessageBox.Show("Girdiğiniz şifreler birbiriyle eşleşmiyor.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string hashedSifre = DatabaseHelper.HashSifre(sifre);

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "INSERT INTO Kullanicilar (KullaniciAdi, Sifre, KayitTarihi) VALUES (@kadi, @sifre, @tarih)";
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@kadi", kullaniciAdi);
                        cmd.Parameters.AddWithValue("@sifre", hashedSifre);
                        cmd.Parameters.AddWithValue("@tarih", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Kayıt başarılı! Giriş yapabilirsiniz.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            catch (SQLiteException ex)
            {
                MessageBox.Show("SQLite Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Bir hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}