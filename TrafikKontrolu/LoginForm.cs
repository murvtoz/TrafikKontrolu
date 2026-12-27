using System;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace TrafikKontrolu
{
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();
            ArayuzuGuzellestir();
        }

        private void ArayuzuGuzellestir()
        {
            this.Text = "Trafik Kontrolü - Giriş";
            this.Size = new Size(440, 400);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(24, 28, 36);

            Label lblBaslik = new Label
            {
                Text = "TRAFİK KONTROLÜ",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(400, 42),
                Location = new Point(12, 22),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(lblBaslik);

            Label lblAlt = new Label
            {
                Text = "Devam etmek için hesabınızla giriş yapın",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(160, 174, 192),
                AutoSize = false,
                Size = new Size(400, 22),
                Location = new Point(12, 62),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(lblAlt);

            Panel kart = new Panel
            {
                Size = new Size(340, 220),
                Location = new Point(42, 100),
                BackColor = Color.FromArgb(36, 42, 54),
                BorderStyle = BorderStyle.FixedSingle
            };
            this.Controls.Add(kart);

            kart.Controls.Add(new Label { Text = "Kullanıcı Adı", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.FromArgb(203, 213, 225), Location = new Point(28, 22), AutoSize = true });
            txtKullaniciAdi.Parent = kart;
            txtKullaniciAdi.Location = new Point(28, 44);
            txtKullaniciAdi.Size = new Size(282, 28);
            txtKullaniciAdi.Font = new Font("Segoe UI", 10);
            txtKullaniciAdi.BackColor = Color.FromArgb(24, 28, 36);
            txtKullaniciAdi.ForeColor = Color.White;
            txtKullaniciAdi.BorderStyle = BorderStyle.FixedSingle;

            kart.Controls.Add(new Label { Text = "Şifre", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.FromArgb(203, 213, 225), Location = new Point(28, 82), AutoSize = true });
            txtSifre.Parent = kart;
            txtSifre.Location = new Point(28, 104);
            txtSifre.Size = new Size(282, 28);
            txtSifre.Font = new Font("Segoe UI", 10);
            txtSifre.BackColor = Color.FromArgb(24, 28, 36);
            txtSifre.ForeColor = Color.White;
            txtSifre.BorderStyle = BorderStyle.FixedSingle;
            txtSifre.PasswordChar = '●';

            btnGiris.Parent = kart;
            btnGiris.Text = "GİRİŞ YAP";
            btnGiris.Location = new Point(28, 148);
            btnGiris.Size = new Size(136, 38);
            btnGiris.BackColor = Color.FromArgb(34, 197, 94);
            btnGiris.ForeColor = Color.White;
            btnGiris.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btnGiris.FlatStyle = FlatStyle.Flat;
            btnGiris.FlatAppearance.BorderSize = 0;
            btnGiris.Cursor = Cursors.Hand;

            btnKayitOl.Parent = kart;
            btnKayitOl.Text = "KAYIT OL";
            btnKayitOl.Location = new Point(174, 148);
            btnKayitOl.Size = new Size(136, 38);
            btnKayitOl.BackColor = Color.FromArgb(59, 130, 246);
            btnKayitOl.ForeColor = Color.White;
            btnKayitOl.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btnKayitOl.FlatStyle = FlatStyle.Flat;
            btnKayitOl.FlatAppearance.BorderSize = 0;
            btnKayitOl.Cursor = Cursors.Hand;

            this.AcceptButton = btnGiris;
            KeyEventHandler enterBas = (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    btnGiris.PerformClick();
                }
            };
            txtKullaniciAdi.KeyDown += enterBas;
            txtSifre.KeyDown += enterBas;

            foreach (Control c in this.Controls)
            {
                if (c is Label && c != lblBaslik && c != lblAlt)
                    c.Visible = false;
            }
        }

        private void btnGiris_Click(object sender, EventArgs e)
        {
            string kullaniciAdi = txtKullaniciAdi.Text.Trim();
            string sifre = txtSifre.Text;

            if (string.IsNullOrEmpty(kullaniciAdi) || string.IsNullOrEmpty(sifre))
            {
                MessageBox.Show("Lütfen kullanıcı adı ve şifrenizi girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string hashedSifre = DatabaseHelper.HashSifre(sifre);
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("SELECT Id, KullaniciAdi FROM Kullanicilar WHERE KullaniciAdi = @kadi AND Sifre = @sifre", conn))
                {
                    cmd.Parameters.AddWithValue("@kadi", kullaniciAdi);
                    cmd.Parameters.AddWithValue("@sifre", hashedSifre);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            new AnaMenuForm(Convert.ToInt32(reader["Id"]), reader["KullaniciAdi"].ToString()).Show();
                            this.Hide();
                        }
                        else
                        {
                            MessageBox.Show("Kullanıcı adı veya şifre hatalı!", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
        }

        private void btnKayitOl_Click(object sender, EventArgs e)
        {
            new RegisterForm().ShowDialog();
        }

        private void btnKayitOl_Click_1(object sender, EventArgs e)
        {
            new RegisterForm().ShowDialog();
        }
    }
}