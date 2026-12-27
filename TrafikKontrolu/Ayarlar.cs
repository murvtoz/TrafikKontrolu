using System;
using System.Drawing;
using System.Windows.Forms;

namespace TrafikKontrolu
{
    public static class OyunAyarlari
    {
        public static bool SesAcik = true;
        public static int MuzikSes = 40;   // 0 - 100
        public static int EfektSes = 70;   // 0 - 100
        public static Keys DikeyTus = Keys.W;
        public static Keys YatayTus = Keys.D;
        public static Keys DuraklatTus = Keys.Space;
    }

    public class AyarlarForm : Form
    {
        private CheckBox chkSes;
        private TrackBar trkMuzik, trkEfekt;
        private Button btnDikey, btnYatay, btnDuraklat;
        private string bekleyenAtama = null;

        public AyarlarForm()
        {
            this.Text = "Ayarlar";
            this.Size = new Size(380, 350);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(24, 28, 36);
            this.ForeColor = Color.White;
            this.KeyPreview = true;
            this.KeyDown += AyarlarForm_KeyDown;

            Label lblBaslik = new Label { Text = "OYUN AYARLARI", Font = new Font("Segoe UI", 13, FontStyle.Bold), Location = new Point(20, 14), AutoSize = true };
            this.Controls.Add(lblBaslik);

            chkSes = new CheckBox { Text = "Sesler Açık", Checked = OyunAyarlari.SesAcik, Location = new Point(22, 52), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            chkSes.CheckedChanged += (s, e) => OyunAyarlari.SesAcik = chkSes.Checked;
            this.Controls.Add(chkSes);

            this.Controls.Add(new Label { Text = "Müzik Sesi:", Location = new Point(22, 86), AutoSize = true, Font = new Font("Segoe UI", 9) });
            trkMuzik = new TrackBar { Minimum = 0, Maximum = 100, Value = OyunAyarlari.MuzikSes, TickFrequency = 10, Location = new Point(120, 80), Size = new Size(220, 30) };
            trkMuzik.Scroll += (s, e) => OyunAyarlari.MuzikSes = trkMuzik.Value;
            this.Controls.Add(trkMuzik);

            this.Controls.Add(new Label { Text = "Efekt Sesi:", Location = new Point(22, 122), AutoSize = true, Font = new Font("Segoe UI", 9) });
            trkEfekt = new TrackBar { Minimum = 0, Maximum = 100, Value = OyunAyarlari.EfektSes, TickFrequency = 10, Location = new Point(120, 116), Size = new Size(220, 30) };
            trkEfekt.Scroll += (s, e) => OyunAyarlari.EfektSes = trkEfekt.Value;
            this.Controls.Add(trkEfekt);

            this.Controls.Add(new Label { Text = "Tuş Atamaları (değiştirmek için tıklayıp tuşa bas)", Location = new Point(22, 158), AutoSize = true, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(160, 174, 192) });

            btnDikey = TusButonuOlustur("Dikey Işık: " + OyunAyarlari.DikeyTus, new Point(22, 182), "Dikey");
            btnYatay = TusButonuOlustur("Yatay Işık: " + OyunAyarlari.YatayTus, new Point(22, 218), "Yatay");
            btnDuraklat = TusButonuOlustur("Duraklat: " + OyunAyarlari.DuraklatTus, new Point(22, 254), "Duraklat");

            Button btnKaydet = new Button { Text = "Tamam", Location = new Point(240, 254), Size = new Size(100, 30), BackColor = Color.FromArgb(34, 197, 94), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
            btnKaydet.FlatAppearance.BorderSize = 0;
            btnKaydet.Click += (s, e) => this.Close();
            this.Controls.Add(btnKaydet);
        }

        private Button TusButonuOlustur(string yazi, Point konum, string hedef)
        {
            Button b = new Button { Text = yazi, Location = konum, Size = new Size(200, 30), BackColor = Color.FromArgb(45, 55, 72), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (s, e) => { bekleyenAtama = hedef; b.Text = "Bir tuşa basın..."; b.BackColor = Color.DarkOrange; };
            this.Controls.Add(b);
            return b;
        }

        private void AyarlarForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (bekleyenAtama == null) return;
            e.SuppressKeyPress = true;
            if (bekleyenAtama == "Dikey") { OyunAyarlari.DikeyTus = e.KeyCode; btnDikey.Text = "Dikey Işık: " + e.KeyCode; btnDikey.BackColor = Color.FromArgb(45, 55, 72); }
            else if (bekleyenAtama == "Yatay") { OyunAyarlari.YatayTus = e.KeyCode; btnYatay.Text = "Yatay Işık: " + e.KeyCode; btnYatay.BackColor = Color.FromArgb(45, 55, 72); }
            else if (bekleyenAtama == "Duraklat") { OyunAyarlari.DuraklatTus = e.KeyCode; btnDuraklat.Text = "Duraklat: " + e.KeyCode; btnDuraklat.BackColor = Color.FromArgb(45, 55, 72); }
            bekleyenAtama = null;
        }
    }
}