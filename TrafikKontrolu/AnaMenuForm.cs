using System;
using System.Drawing;
using System.Windows.Forms;

namespace TrafikKontrolu
{
    public partial class AnaMenuForm : Form
    {
        private int _kullaniciId;
        private string _kullaniciAdi;

        public AnaMenuForm(int kullaniciId, string kullaniciAdi)
        {
            InitializeComponent();
            _kullaniciId = kullaniciId;
            _kullaniciAdi = kullaniciAdi;
            ArayuzuGuzellestir();
        }

        private void ArayuzuGuzellestir()
        {
            this.Text = "Trafik Kontrolü - Ana Menü";
            this.Size = new Size(460, 510);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(24, 28, 36);

            foreach (Control c in this.Controls)
            {
                if (c is MenuStrip) c.Visible = false;
            }

            lblHosgeldin.Text = "Hoş geldin, " + _kullaniciAdi + "!";
            lblHosgeldin.Font = new Font("Segoe UI", 15, FontStyle.Bold);
            lblHosgeldin.ForeColor = Color.White;
            lblHosgeldin.AutoSize = false;
            lblHosgeldin.Size = new Size(420, 40);
            lblHosgeldin.Location = new Point(12, 20);
            lblHosgeldin.TextAlign = ContentAlignment.MiddleCenter;

            Label lblAlt = new Label
            {
                Text = "Bir zorluk seviyesi seç ve trafiği yönetmeye başla",
                Font = new Font("Segoe UI", 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(160, 174, 192),
                AutoSize = false,
                Size = new Size(420, 22),
                Location = new Point(12, 60),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(lblAlt);

            ButonStili(btnSeviye1, "KOLAY  •  Seviye 1", new Point(65, 100), new Size(315, 48), Color.FromArgb(34, 197, 94));
            ButonStili(btnSeviye2, "ORTA  •  Seviye 2", new Point(65, 160), new Size(315, 48), Color.FromArgb(245, 158, 11));

            Button btnSeviye3 = new Button();
            ButonStili(btnSeviye3, "ZOR  •  Seviye 3", new Point(65, 220), new Size(315, 48), Color.FromArgb(239, 68, 68));
            btnSeviye3.Click += (s, e) => OyunuBaslat(3);
            this.Controls.Add(btnSeviye3);

            ButonStili(btnIstatistik, "İSTATİSTİKLER & SKORLAR", new Point(65, 290), new Size(315, 44), Color.FromArgb(59, 130, 246));

            Button btnAyarlar = new Button();
            ButonStili(btnAyarlar, "AYARLAR", new Point(65, 346), new Size(315, 40), Color.FromArgb(100, 116, 139));
            btnAyarlar.Click += (s, e) => new AyarlarForm().ShowDialog();
            this.Controls.Add(btnAyarlar);

            Button btnOturumKapat = new Button();
            ButonStili(btnOturumKapat, "Oturumu Kapat", new Point(65, 400), new Size(150, 40), Color.FromArgb(71, 85, 105));
            btnOturumKapat.Click += (s, e) => OturumuKapat();
            this.Controls.Add(btnOturumKapat);

            Button btnCikis = new Button();
            ButonStili(btnCikis, "Çıkış", new Point(230, 400), new Size(150, 40), Color.FromArgb(51, 65, 85));
            btnCikis.Click += (s, e) => Application.Exit();
            this.Controls.Add(btnCikis);
        }

        private void ButonStili(Button btn, string yazi, Point konum, Size boyut, Color renk)
        {
            btn.Text = yazi;
            btn.Location = konum;
            btn.Size = boyut;
            btn.BackColor = renk;
            btn.ForeColor = Color.White;
            btn.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Cursor = Cursors.Hand;
        }

        private void OyunuBaslat(int seviye)
        {
            OyunForm oyun = new OyunForm(_kullaniciId, _kullaniciAdi, seviye);
            oyun.ShowDialog();
        }

        private void IstatistikleriAc()
        {
            IstatistikForm istatistik = new IstatistikForm(_kullaniciId, _kullaniciAdi);
            istatistik.ShowDialog();
        }

        private void OturumuKapat()
        {
            LoginForm login = new LoginForm();
            login.Show();
            this.Close();
        }

        private void btnSeviye1_Click(object sender, EventArgs e) { OyunuBaslat(1); }
        private void btnSeviye2_Click(object sender, EventArgs e) { OyunuBaslat(2); }
        private void btnIstatistik_Click(object sender, EventArgs e) { IstatistikleriAc(); }
        private void seviye1BaşlatToolStripMenuItem_Click(object sender, EventArgs e) { OyunuBaslat(1); }
        private void seviye2BaşlatToolStripMenuItem_Click(object sender, EventArgs e) { OyunuBaslat(2); }
        private void grafiklerVeSkorlarToolStripMenuItem_Click(object sender, EventArgs e) { IstatistikleriAc(); }
        private void oturumuKapatToolStripMenuItem_Click(object sender, EventArgs e) { OturumuKapat(); }
        private void uygulamadanÇıkToolStripMenuItem_Click(object sender, EventArgs e) { Application.Exit(); }

        private void btnSeviye2_Click_1(object sender, EventArgs e) { OyunuBaslat(2); }
        private void btnIstatistik_Click_1(object sender, EventArgs e) { IstatistikleriAc(); }
        private void seviye1BaşlatToolStripMenuItem_Click_1(object sender, EventArgs e) { OyunuBaslat(1); }
        private void seviye2BaşlatToolStripMenuItem_Click_1(object sender, EventArgs e) { OyunuBaslat(2); }
        private void grafiklerVeSkorlarToolStripMenuItem_Click_1(object sender, EventArgs e) { IstatistikleriAc(); }
        private void oturumuKapatToolStripMenuItem_Click_1(object sender, EventArgs e) { OturumuKapat(); }
        private void uygulamadanÇıkToolStripMenuItem_Click_1(object sender, EventArgs e) { Application.Exit(); }
        private void lblHosgeldin_Click(object sender, EventArgs e) { }
    }
}