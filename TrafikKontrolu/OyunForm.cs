using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Threading;
using System.Windows.Forms;

namespace TrafikKontrolu
{
    public static class SesYoneticisi
    {
        private static bool calisiyor = false;
        private static Thread sesThread;
        private static readonly object kilit = new object();

        private static int[] efektFrekanslar = null;
        private static int efektNotaMs = 0;
        private static double efektCarpan = 0;

        public static void IsikSesi(bool yesilMi)
        {
            EfektEkle(new[] { yesilMi ? 500 : 380 }, 16, 0.22);
        }

        public static void AracGectiSesi(bool ambulansMi)
        {
            if (ambulansMi) EfektEkle(new[] { 880, 1046 }, 28, 0.26);
            else EfektEkle(new[] { 920 }, 16, 0.14);
        }

        public static void CanAzaldiSesi(int kalanCan)
        {
            if (kalanCan == 2) EfektEkle(new[] { 330, 247 }, 55, 0.55);
            else if (kalanCan == 1) EfektEkle(new[] { 294, 220, 294 }, 50, 0.65);
            else EfektEkle(new[] { 220, 165, 110 }, 75, 0.78);
        }

        public static void AsamaSesi()
        {
            EfektEkle(new[] { 523, 659, 784 }, 48, 0.40);
        }

        private static void EfektEkle(int[] frekanslar, int notaMs, double carpan)
        {
            if (!OyunAyarlari.SesAcik || OyunAyarlari.EfektSes <= 0) return;
            lock (kilit)
            {
                efektFrekanslar = frekanslar;
                efektNotaMs = notaMs;
                efektCarpan = carpan;
            }
        }

        public static void MuzigiBaslat()
        {
            if (calisiyor) return;
            calisiyor = true;
            sesThread = new Thread(() =>
            {
                int[] notalar = { 220, 262, 330, 262, 196, 247, 294, 247 };
                int notaIndex = 0;

                while (calisiyor)
                {
                    if (!OyunAyarlari.SesAcik)
                    {
                        Thread.Sleep(150);
                        continue;
                    }

                    int[] eFrek = null;
                    int eMs = 0;
                    double eCarp = 0;
                    lock (kilit)
                    {
                        if (efektFrekanslar != null)
                        {
                            eFrek = efektFrekanslar;
                            eMs = efektNotaMs;
                            eCarp = efektCarpan;
                            efektFrekanslar = null;
                        }
                    }

                    int muzikF = notalar[notaIndex % notalar.Length];
                    notaIndex++;

                    double muzikSes = (OyunAyarlari.MuzikSes / 100.0) * 0.045;
                    double efektSes = (OyunAyarlari.EfektSes / 100.0) * 0.16 * eCarp;

                    try
                    {
                        WavMikslenmisCal(muzikF, 260, muzikSes, eFrek, eMs, efektSes);
                    }
                    catch
                    {
                        Thread.Sleep(120);
                    }
                }
            })
            { IsBackground = true };
            sesThread.Start();
        }

        public static void MuzigiDurdur()
        {
            calisiyor = false;
        }

        private static void WavMikslenmisCal(int muzikF, int sureMs, double muzikSes, int[] eFrek, int eMs, double efektSes)
        {
            int sampleRate = 22050;
            int toplamSample = (sampleRate * sureMs) / 1000;
            int eNotaSample = eFrek != null ? (sampleRate * eMs) / 1000 : 0;
            int dataBoyut = toplamSample * 2;

            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write(new[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + dataBoyut);
                bw.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                bw.Write(16); bw.Write((short)1); bw.Write((short)1);
                bw.Write(sampleRate); bw.Write(sampleRate * 2); bw.Write((short)2); bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' }); bw.Write(dataBoyut);

                for (int i = 0; i < toplamSample; i++)
                {
                    double t = (double)i / sampleRate;
                    double mEnv = Math.Min(1.0, (double)i / 250.0) * Math.Min(1.0, (double)(toplamSample - i) / 400.0);
                    double sinyal = Math.Sin(2 * Math.PI * muzikF * t) * muzikSes * mEnv;

                    if (eFrek != null && eNotaSample > 0)
                    {
                        int idx = i / eNotaSample;
                        if (idx < eFrek.Length)
                        {
                            int pos = i % eNotaSample;
                            double eEnv = Math.Min(1.0, (double)pos / 80.0) * Math.Min(1.0, (double)(eNotaSample - pos) / 150.0);
                            sinyal += Math.Sin(2 * Math.PI * eFrek[idx] * t) * efektSes * eEnv;
                        }
                    }

                    if (sinyal > 0.95) sinyal = 0.95;
                    if (sinyal < -0.95) sinyal = -0.95;
                    bw.Write((short)(sinyal * 32767));
                }

                ms.Position = 0;
                using (SoundPlayer sp = new SoundPlayer(ms))
                    sp.PlaySync();
            }
        }
    }

    public partial class OyunForm : Form
    {
        private int _kullaniciId, _seviye, asama = 1;
        private string _kullaniciAdi;
        private int puan = 0, can = 3, sure = 90, gecirilenArac = 0, kurtarilanAmbulans = 0;
        private bool duraklatildi = false, dikeyYesil = false, yatayYesil = true, sirenDurum = false;

        private System.Windows.Forms.Timer oyunTimer = new System.Windows.Forms.Timer();
        private System.Windows.Forms.Timer aracUretimTimer = new System.Windows.Forms.Timer();
        private System.Windows.Forms.Timer sureTimer = new System.Windows.Forms.Timer();
        private Random rnd = new Random();

        private Label lblBilgi = new Label(), lblCan = new Label(), lblKontrol = new Label();
        private Button btnDikeyIsik = new Button(), btnYatayIsik = new Button();
        private Button btnDuraklat = new Button(), btnAnaMenu = new Button(), btnAyarlar = new Button();
        private Panel dikeyKirmiziLamba = new Panel(), dikeyYesilLamba = new Panel();
        private Panel yatayKirmiziLamba = new Panel(), yatayYesilLamba = new Panel();

        private int[] dikeyYollar, yatayYollar;

        private class Arac
        {
            public Rectangle Bounds;
            public string Yon;
            public bool AmbulansMi, GectiMi;
            public int Hiz, SeritMerkez;
            public Color Renk;
        }
        private List<Arac> araclar = new List<Arac>();

        public OyunForm(int kullaniciId, string kullaniciAdi, int seviye)
        {
            InitializeComponent();
            _kullaniciId = kullaniciId;
            _kullaniciAdi = kullaniciAdi;
            _seviye = seviye;

            if (_seviye == 1) { dikeyYollar = new[] { 375 }; yatayYollar = new[] { 305 }; }
            else if (_seviye == 2) { dikeyYollar = new[] { 235, 515 }; yatayYollar = new[] { 305 }; }
            else { dikeyYollar = new[] { 235, 515 }; yatayYollar = new[] { 205, 415 }; }

            FormuHazirla();
            OyunuBaslat();
            SesYoneticisi.MuzigiBaslat();
        }
        private void YuvarlakYap(Control ctrl)
        {
            GraphicsPath path = new GraphicsPath();
            path.AddEllipse(0, 0, ctrl.Width, ctrl.Height);
            ctrl.Region = new Region(path);
        }

        private void TrafikIsigiOlustur(Control parent, Point konum, out Panel kirmizi, out Panel yesil, EventHandler click)
        {
            Panel kutu = new Panel { Size = new Size(28, 48), Location = konum, BackColor = Color.FromArgb(20, 20, 20), BorderStyle = BorderStyle.FixedSingle, Cursor = Cursors.Hand };
            kutu.Click += click;
            kirmizi = new Panel { Size = new Size(16, 16), Location = new Point(5, 4), BackColor = Color.Red, Cursor = Cursors.Hand };
            YuvarlakYap(kirmizi); kirmizi.Click += click;
            yesil = new Panel { Size = new Size(16, 16), Location = new Point(5, 25), BackColor = Color.FromArgb(30, 60, 30), Cursor = Cursors.Hand };
            YuvarlakYap(yesil); yesil.Click += click;
            kutu.Controls.Add(kirmizi); kutu.Controls.Add(yesil);
            parent.Controls.Add(kutu); kutu.BringToFront();
        }

        private void AltKontrolYazisiniGuncelle()
        {
            lblKontrol.Text = "Fare ile aşağıdaki butonlara tıklayarak veya klavyeden [" + OyunAyarlari.DikeyTus + "] Dikey  |  [" + OyunAyarlari.YatayTus + "] Yatay  |  [" + OyunAyarlari.DuraklatTus + "] Duraklat";
        }

        private void FormuHazirla()
        {
            this.Text = "Trafik Kontrolü - Seviye " + _seviye + " (" + _kullaniciAdi + ")";
            this.Size = new Size(760, 695);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(62, 138, 66);
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.KeyDown += OyunForm_KeyDown;

            lblBilgi.Size = new Size(760, 40); lblBilgi.Location = new Point(0, 0);
            lblBilgi.BackColor = Color.FromArgb(26, 30, 36); lblBilgi.ForeColor = Color.White;
            lblBilgi.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold); lblBilgi.TextAlign = ContentAlignment.MiddleCenter;
            this.Controls.Add(lblBilgi);

            lblCan.Size = new Size(150, 32); lblCan.Location = new Point(12, 48);
            lblCan.BackColor = Color.FromArgb(26, 30, 36); lblCan.ForeColor = Color.Crimson;
            lblCan.Font = new Font("Segoe UI", 11, FontStyle.Bold); lblCan.TextAlign = ContentAlignment.MiddleCenter;
            lblCan.BorderStyle = BorderStyle.FixedSingle;
            this.Controls.Add(lblCan);

            // Alt kısımda tamamen mouse ile rahat oynanabilen geniş kontrol paneli
            Panel altPanel = new Panel
            {
                Size = new Size(760, 76),
                Location = new Point(0, 580),
                BackColor = Color.FromArgb(24, 28, 34)
            };
            this.Controls.Add(altPanel);

            EventHandler dikeyDeg = (s, e) => { dikeyYesil = !dikeyYesil; SesYoneticisi.IsikSesi(dikeyYesil); IsiklariGuncelle(); };
            EventHandler yatayDeg = (s, e) => { yatayYesil = !yatayYesil; SesYoneticisi.IsikSesi(yatayYesil); IsiklariGuncelle(); };

            // Dikey Işık (Büyük buton + lamba)
            TrafikIsigiOlustur(altPanel, new Point(14, 10), out dikeyKirmiziLamba, out dikeyYesilLamba, dikeyDeg);
            btnDikeyIsik.Size = new Size(170, 48); btnDikeyIsik.Location = new Point(48, 10);
            btnDikeyIsik.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold); btnDikeyIsik.ForeColor = Color.White;
            btnDikeyIsik.FlatStyle = FlatStyle.Flat; btnDikeyIsik.Cursor = Cursors.Hand; btnDikeyIsik.Click += dikeyDeg;
            altPanel.Controls.Add(btnDikeyIsik);

            // Yatay Işık (Hemen yanında büyük buton + lamba)
            TrafikIsigiOlustur(altPanel, new Point(236, 10), out yatayKirmiziLamba, out yatayYesilLamba, yatayDeg);
            btnYatayIsik.Size = new Size(170, 48); btnYatayIsik.Location = new Point(270, 10);
            btnYatayIsik.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold); btnYatayIsik.ForeColor = Color.White;
            btnYatayIsik.FlatStyle = FlatStyle.Flat; btnYatayIsik.Cursor = Cursors.Hand; btnYatayIsik.Click += yatayDeg;
            altPanel.Controls.Add(btnYatayIsik);

            // Sağ tarafta Duraklat, Ayarlar, Ana Menü (yan yana, kolay tıklanır)
            btnDuraklat.Size = new Size(96, 48); btnDuraklat.Location = new Point(458, 10);
            btnDuraklat.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold); btnDuraklat.BackColor = Color.FromArgb(51, 65, 85);
            btnDuraklat.ForeColor = Color.White; btnDuraklat.FlatStyle = FlatStyle.Flat; btnDuraklat.Text = "Duraklat";
            btnDuraklat.Cursor = Cursors.Hand; btnDuraklat.Click += (s, e) => DuraklatDegistir();
            altPanel.Controls.Add(btnDuraklat);

            btnAyarlar.Size = new Size(88, 48); btnAyarlar.Location = new Point(560, 10);
            btnAyarlar.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold); btnAyarlar.BackColor = Color.FromArgb(30, 64, 175);
            btnAyarlar.ForeColor = Color.White; btnAyarlar.FlatStyle = FlatStyle.Flat; btnAyarlar.Text = "Ayarlar";
            btnAyarlar.Cursor = Cursors.Hand;
            btnAyarlar.Click += (s, e) =>
            {
                bool onceki = duraklatildi;
                if (!onceki) DuraklatDegistir();
                new AyarlarForm().ShowDialog();
                AltKontrolYazisiniGuncelle();
                if (!onceki) DuraklatDegistir();
            };
            altPanel.Controls.Add(btnAyarlar);

            btnAnaMenu.Size = new Size(90, 48); btnAnaMenu.Location = new Point(654, 10);
            btnAnaMenu.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold); btnAnaMenu.BackColor = Color.FromArgb(185, 28, 28);
            btnAnaMenu.ForeColor = Color.White; btnAnaMenu.FlatStyle = FlatStyle.Flat; btnAnaMenu.Text = "Ana Menü";
            btnAnaMenu.Cursor = Cursors.Hand; btnAnaMenu.Click += (s, e) => AnaMenuyeDon();
            altPanel.Controls.Add(btnAnaMenu);

            lblKontrol.Size = new Size(760, 18); lblKontrol.Location = new Point(0, 58);
            lblKontrol.BackColor = Color.Transparent; lblKontrol.ForeColor = Color.LightGray;
            lblKontrol.Font = new Font("Segoe UI", 8.2f); lblKontrol.TextAlign = ContentAlignment.MiddleCenter;
            AltKontrolYazisiniGuncelle();
            altPanel.Controls.Add(lblKontrol);

            this.FormClosing += (s, e) => { oyunTimer.Stop(); aracUretimTimer.Stop(); sureTimer.Stop(); SesYoneticisi.MuzigiDurdur(); };
            IsiklariGuncelle(); BilgiGuncelle();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Brush acikCim = new SolidBrush(Color.FromArgb(72, 150, 74)))
            {
                for (int y = 40; y < 580; y += 36)
                    g.FillRectangle(acikCim, 0, y, 760, 18);
            }

            YesilAlanlariCiz(g);

            using (Brush kaldirim = new SolidBrush(Color.FromArgb(186, 190, 196)))
            {
                foreach (int y in yatayYollar) g.FillRectangle(kaldirim, 0, y - 48, 760, 96);
                foreach (int x in dikeyYollar) g.FillRectangle(kaldirim, x - 48, 40, 96, 540);
            }
            using (Brush asfalt = new SolidBrush(Color.FromArgb(62, 66, 72)))
            {
                foreach (int y in yatayYollar) g.FillRectangle(asfalt, 0, y - 40, 760, 80);
                foreach (int x in dikeyYollar) g.FillRectangle(asfalt, x - 40, 40, 80, 540);
            }
            using (Brush kavsak = new SolidBrush(Color.FromArgb(52, 56, 62)))
                foreach (int x in dikeyYollar)
                    foreach (int y in yatayYollar)
                        g.FillRectangle(kavsak, x - 40, y - 40, 80, 80);

            using (Pen serit = new Pen(Color.FromArgb(225, 225, 225), 2.5f) { DashPattern = new float[] { 6, 6 } })
            {
                foreach (int y in yatayYollar) g.DrawLine(serit, 0, y, 760, y);
                foreach (int x in dikeyYollar) g.DrawLine(serit, x, 40, x, 580);
            }

            using (Brush beyaz = new SolidBrush(Color.FromArgb(230, 230, 230)))
                foreach (int x in dikeyYollar)
                    foreach (int y in yatayYollar)
                    {
                        for (int dy = -34; dy <= 28; dy += 16) { g.FillRectangle(beyaz, x - 52, y + dy, 10, 8); g.FillRectangle(beyaz, x + 42, y + dy, 10, 8); }
                        for (int dx = -34; dx <= 28; dx += 16) { g.FillRectangle(beyaz, x + dx, y - 52, 8, 10); g.FillRectangle(beyaz, x + dx, y + 42, 8, 10); }
                    }

            foreach (var a in araclar) AracCiz(g, a);
        }

        private void YesilAlanlariCiz(Graphics g)
        {
            if (_seviye == 1)
            {
                BinaCiz(g, 200, 75, 92, 68, Color.FromArgb(182, 88, 72));
                AgacCiz(g, 55, 195, 1.0f); AgacCiz(g, 115, 210, 0.85f); AgacCiz(g, 165, 190, 1.1f);
                CicekKumesiCiz(g, 250, 210); CicekKumesiCiz(g, 285, 225);

                GoletCiz(g, 465, 115, 110, 70);
                AgacCiz(g, 465, 220, 0.9f); AgacCiz(g, 600, 215, 1.1f); AgacCiz(g, 695, 200, 0.95f);
                CicekKumesiCiz(g, 535, 210);

                using (Brush patika = new SolidBrush(Color.FromArgb(204, 188, 152)))
                    g.FillRectangle(patika, 60, 415, 210, 18);
                BankCiz(g, 110, 405, true); BankCiz(g, 200, 405, true);
                AgacCiz(g, 50, 465, 1.05f); AgacCiz(g, 150, 490, 1.15f); AgacCiz(g, 265, 480, 0.95f);
                CicekKumesiCiz(g, 220, 530); CicekKumesiCiz(g, 280, 425);

                BinaCiz(g, 465, 395, 95, 72, Color.FromArgb(74, 118, 156));
                BinaCiz(g, 595, 445, 90, 68, Color.FromArgb(196, 150, 76));
                AgacCiz(g, 465, 520, 1.0f); AgacCiz(g, 535, 535, 0.85f); AgacCiz(g, 710, 405, 0.95f);
                CicekKumesiCiz(g, 590, 405);
            }
            else if (_seviye == 2)
            {
                AgacCiz(g, 45, 205, 1.0f); AgacCiz(g, 120, 195, 0.9f); CicekKumesiCiz(g, 85, 230);
                AgacCiz(g, 610, 205, 1.05f); AgacCiz(g, 695, 200, 0.95f); CicekKumesiCiz(g, 650, 230);

                GoletCiz(g, 320, 95, 110, 68);
                BankCiz(g, 355, 185, true);
                AgacCiz(g, 325, 210, 0.85f); AgacCiz(g, 425, 210, 0.9f);
                CicekKumesiCiz(g, 375, 225);

                BinaCiz(g, 325, 395, 100, 72, Color.FromArgb(182, 88, 72));
                AgacCiz(g, 325, 515, 0.95f); AgacCiz(g, 425, 520, 1.0f);
                CicekKumesiCiz(g, 375, 505);

                AgacCiz(g, 55, 425, 1.05f); AgacCiz(g, 130, 455, 0.9f);
                BinaCiz(g, 605, 410, 95, 68, Color.FromArgb(74, 118, 156));
                AgacCiz(g, 620, 525, 0.9f); AgacCiz(g, 705, 520, 1.05f);
            }
            else
            {
                GoletCiz(g, 328, 65, 94, 52);
                AgacCiz(g, 315, 135, 0.7f); AgacCiz(g, 435, 135, 0.7f);
                CicekKumesiCiz(g, 375, 132);

                AgacCiz(g, 45, 305, 0.95f); AgacCiz(g, 125, 295, 0.85f); CicekKumesiCiz(g, 90, 330);
                BinaCiz(g, 320, 276, 110, 68, Color.FromArgb(196, 150, 76));
                AgacCiz(g, 615, 305, 0.95f); AgacCiz(g, 695, 315, 0.9f); CicekKumesiCiz(g, 655, 285);

                AgacCiz(g, 130, 515, 0.9f);
                BinaCiz(g, 325, 488, 100, 62, Color.FromArgb(74, 118, 156));
                AgacCiz(g, 615, 515, 0.9f); AgacCiz(g, 695, 520, 1.0f);
                CicekKumesiCiz(g, 655, 540);
            }
        }

        private void BinaCiz(Graphics g, int x, int y, int w, int h, Color catiRenk)
        {
            using (Brush golge = new SolidBrush(Color.FromArgb(65, 0, 0, 0))) g.FillRectangle(golge, x + 6, y + 6, w, h);
            using (Brush cati = new SolidBrush(catiRenk)) g.FillRectangle(cati, x, y, w, h);
            using (Pen kenar = new Pen(Color.FromArgb(60, 0, 0, 0), 2)) g.DrawRectangle(kenar, x, y, w, h);
            using (Pen cizgi = new Pen(Color.FromArgb(70, 255, 255, 255), 2)) g.DrawLine(cizgi, x + 6, y + h / 2, x + w - 6, y + h / 2);
            using (Brush kutu = new SolidBrush(Color.FromArgb(200, 210, 220))) g.FillRectangle(kutu, x + 12, y + 10, 16, 12);
        }

        private void GoletCiz(Graphics g, int x, int y, int w, int h)
        {
            using (Brush kiyi = new SolidBrush(Color.FromArgb(196, 182, 148))) g.FillEllipse(kiyi, x - 5, y - 5, w + 10, h + 10);
            using (Brush su = new SolidBrush(Color.FromArgb(56, 152, 212))) g.FillEllipse(su, x, y, w, h);
            using (Brush parilti = new SolidBrush(Color.FromArgb(110, 195, 240))) g.FillEllipse(parilti, x + 12, y + 10, w / 3, h / 4);
        }

        private void BankCiz(Graphics g, int x, int y, bool yatay)
        {
            int w = yatay ? 34 : 10, h = yatay ? 10 : 34;
            using (Brush golge = new SolidBrush(Color.FromArgb(50, 0, 0, 0))) g.FillRectangle(golge, x + 2, y + 2, w, h);
            using (Brush ahsap = new SolidBrush(Color.FromArgb(148, 96, 54))) g.FillRectangle(ahsap, x, y, w, h);
            using (Pen cerceve = new Pen(Color.FromArgb(80, 48, 24), 1)) g.DrawRectangle(cerceve, x, y, w, h);
        }

        private void CicekKumesiCiz(Graphics g, int x, int y)
        {
            using (Brush cali = new SolidBrush(Color.FromArgb(46, 120, 52))) g.FillEllipse(cali, x - 12, y - 8, 24, 16);
            using (Brush pembe = new SolidBrush(Color.FromArgb(244, 114, 182)))
            using (Brush sari = new SolidBrush(Color.FromArgb(250, 204, 21)))
            {
                g.FillEllipse(pembe, x - 8, y - 4, 5, 5);
                g.FillEllipse(sari, x - 1, y - 6, 5, 5);
                g.FillEllipse(pembe, x + 5, y - 2, 5, 5);
            }
        }

        private void AgacCiz(Graphics g, int x, int y, float olcek)
        {
            int r = (int)(16 * olcek);
            using (Brush golge = new SolidBrush(Color.FromArgb(55, 0, 0, 0))) g.FillEllipse(golge, x - r + 4, y - r + 6, r * 2, r * 2);
            using (Brush dis = new SolidBrush(Color.FromArgb(30, 96, 38))) g.FillEllipse(dis, x - r, y - r, r * 2, r * 2);
            using (Brush orta = new SolidBrush(Color.FromArgb(46, 130, 52))) g.FillEllipse(orta, x - (int)(r * 0.78), y - (int)(r * 0.85), (int)(r * 1.55), (int)(r * 1.55));
            using (Brush ic = new SolidBrush(Color.FromArgb(74, 168, 76))) g.FillEllipse(ic, x - (int)(r * 0.55), y - (int)(r * 0.65), (int)(r * 0.95), (int)(r * 0.95));
        }

        private void AracCiz(Graphics g, Arac a)
        {
            Rectangle r = a.Bounds;
            using (Brush govde = new SolidBrush(a.AmbulansMi ? Color.White : a.Renk)) g.FillRectangle(govde, r);
            using (Pen cerceve = new Pen(Color.FromArgb(30, 30, 30), 1.5f)) g.DrawRectangle(cerceve, r);
            using (Brush cam = new SolidBrush(Color.FromArgb(140, 210, 245)))
            {
                if (a.Yon == "D") g.FillRectangle(cam, r.Right - 13, r.Top + 4, 7, r.Height - 8);
                else if (a.Yon == "B") g.FillRectangle(cam, r.Left + 6, r.Top + 4, 7, r.Height - 8);
                else if (a.Yon == "G") g.FillRectangle(cam, r.Left + 4, r.Bottom - 13, r.Width - 8, 7);
                else g.FillRectangle(cam, r.Left + 4, r.Top + 6, r.Width - 8, 7);
            }
            if (a.AmbulansMi)
                using (Brush siren = new SolidBrush(sirenDurum ? Color.Red : Color.DodgerBlue))
                    g.FillEllipse(siren, r.Left + r.Width / 2 - 4, r.Top + r.Height / 2 - 4, 8, 8);
        }

        private void AnaMenuyeDon()
        {
            bool oncekiDurum = duraklatildi;
            if (!oncekiDurum) DuraklatDegistir();
            if (MessageBox.Show("Ana menüye dönmek istiyor musunuz?\n(Mevcut oyun kaydedilmeyecek.)", "Ana Menüye Dön", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                oyunTimer.Stop(); aracUretimTimer.Stop(); sureTimer.Stop(); SesYoneticisi.MuzigiDurdur(); this.Close();
            }
            else if (!oncekiDurum) DuraklatDegistir();
        }

        private void OyunForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == OyunAyarlari.DuraklatTus) DuraklatDegistir();
            else if (e.KeyCode == OyunAyarlari.DikeyTus) { dikeyYesil = !dikeyYesil; SesYoneticisi.IsikSesi(dikeyYesil); IsiklariGuncelle(); }
            else if (e.KeyCode == OyunAyarlari.YatayTus) { yatayYesil = !yatayYesil; SesYoneticisi.IsikSesi(yatayYesil); IsiklariGuncelle(); }
        }

        private void DuraklatDegistir()
        {
            duraklatildi = !duraklatildi;
            if (duraklatildi) { oyunTimer.Stop(); aracUretimTimer.Stop(); sureTimer.Stop(); btnDuraklat.Text = "Devam Et"; btnDuraklat.BackColor = Color.DarkOrange; }
            else { oyunTimer.Start(); aracUretimTimer.Start(); sureTimer.Start(); btnDuraklat.Text = "Duraklat"; btnDuraklat.BackColor = Color.FromArgb(51, 65, 85); }
        }

        private void IsiklariGuncelle()
        {
            dikeyKirmiziLamba.BackColor = dikeyYesil ? Color.FromArgb(70, 20, 20) : Color.Red;
            dikeyYesilLamba.BackColor = dikeyYesil ? Color.Lime : Color.FromArgb(20, 60, 20);
            btnDikeyIsik.BackColor = dikeyYesil ? Color.ForestGreen : Color.Firebrick;
            btnDikeyIsik.Text = dikeyYesil ? "Dikey: YEŞİL" : "Dikey: KIRMIZI";

            yatayKirmiziLamba.BackColor = yatayYesil ? Color.FromArgb(70, 20, 20) : Color.Red;
            yatayYesilLamba.BackColor = yatayYesil ? Color.Lime : Color.FromArgb(20, 60, 20);
            btnYatayIsik.BackColor = yatayYesil ? Color.ForestGreen : Color.Firebrick;
            btnYatayIsik.Text = yatayYesil ? "Yatay: YEŞİL" : "Yatay: KIRMIZI";
        }

        private void BilgiGuncelle()
        {
            string kalpler = "";
            for (int i = 0; i < 3; i++) kalpler += (i < can) ? "♥ " : "♡ ";
            lblCan.Text = "Can: " + kalpler.Trim();
            lblBilgi.Text = "Seviye: " + _seviye + " (Aşama " + asama + ")  |  Puan: " + puan + "  |  Süre: " + sure + " sn  |  Araç: " + gecirilenArac + "  |  Ambulans: " + kurtarilanAmbulans;
        }

        private void OyunuBaslat()
        {
            oyunTimer.Interval = 30; oyunTimer.Tick += OyunTimer_Tick;
            aracUretimTimer.Interval = _seviye == 1 ? 1800 : (_seviye == 2 ? 1200 : 850);
            aracUretimTimer.Tick += AracUretimTimer_Tick;
            sureTimer.Interval = 1000;
            sureTimer.Tick += (s, e) => { sure--; sirenDurum = !sirenDurum; BilgiGuncelle(); if (sure <= 0) OyunuBitir("Süre doldu! Tebrikler."); };
            oyunTimer.Start(); aracUretimTimer.Start(); sureTimer.Start();
        }

        private void AracUretimTimer_Tick(object sender, EventArgs e)
        {
            string[] yonler = { "K", "G", "D", "B" };
            string secilenYon = yonler[rnd.Next(yonler.Length)];
            bool ambulans = rnd.Next(100) < (_seviye == 1 ? 20 : 30);
            int hiz = (_seviye == 1 ? 4 : (_seviye == 2 ? 5 : 6)) + (asama - 1) + (ambulans ? 1 : 0);

            Rectangle rect; int merkez;
            if (secilenYon == "D") { merkez = yatayYollar[rnd.Next(yatayYollar.Length)]; rect = new Rectangle(-45, merkez + 8, 40, 22); }
            else if (secilenYon == "B") { merkez = yatayYollar[rnd.Next(yatayYollar.Length)]; rect = new Rectangle(760, merkez - 30, 40, 22); }
            else if (secilenYon == "G") { merkez = dikeyYollar[rnd.Next(dikeyYollar.Length)]; rect = new Rectangle(merkez - 30, 40, 22, 40); }
            else { merkez = dikeyYollar[rnd.Next(dikeyYollar.Length)]; rect = new Rectangle(merkez + 8, 540, 22, 40); }

            araclar.Add(new Arac
            {
                Bounds = rect,
                Yon = secilenYon,
                AmbulansMi = ambulans,
                Hiz = hiz,
                GectiMi = false,
                SeritMerkez = merkez,
                Renk = Color.FromArgb(rnd.Next(60, 220), rnd.Next(60, 220), rnd.Next(60, 220))
            });
        }

        private bool OndeAracVarMi(Arac m)
        {
            foreach (var d in araclar)
            {
                if (d == m || d.Yon != m.Yon || d.SeritMerkez != m.SeritMerkez) continue;
                if (m.Yon == "D" && d.Bounds.Left > m.Bounds.Left && (d.Bounds.Left - m.Bounds.Right) < 12) return true;
                if (m.Yon == "B" && d.Bounds.Left < m.Bounds.Left && (m.Bounds.Left - d.Bounds.Right) < 12) return true;
                if (m.Yon == "G" && d.Bounds.Top > m.Bounds.Top && (d.Bounds.Top - m.Bounds.Bottom) < 12) return true;
                if (m.Yon == "K" && d.Bounds.Top < m.Bounds.Top && (m.Bounds.Top - d.Bounds.Bottom) < 12) return true;
            }
            return false;
        }

        private void OyunTimer_Tick(object sender, EventArgs e)
        {
            for (int i = araclar.Count - 1; i >= 0; i--)
            {
                var a = araclar[i]; bool dur = false;
                if (a.Yon == "D" && !yatayYesil) foreach (int x in dikeyYollar) if (a.Bounds.Right >= x - 56 && a.Bounds.Right <= x - 40) dur = true;
                if (a.Yon == "B" && !yatayYesil) foreach (int x in dikeyYollar) if (a.Bounds.Left <= x + 56 && a.Bounds.Left >= x + 40) dur = true;
                if (a.Yon == "G" && !dikeyYesil) foreach (int y in yatayYollar) if (a.Bounds.Bottom >= y - 56 && a.Bounds.Bottom <= y - 40) dur = true;
                if (a.Yon == "K" && !dikeyYesil) foreach (int y in yatayYollar) if (a.Bounds.Top <= y + 56 && a.Bounds.Top >= y + 40) dur = true;
                if (!dur && OndeAracVarMi(a)) dur = true;

                if (!dur)
                {
                    if (a.Yon == "D") a.Bounds.X += a.Hiz;
                    else if (a.Yon == "B") a.Bounds.X -= a.Hiz;
                    else if (a.Yon == "G") a.Bounds.Y += a.Hiz;
                    else if (a.Yon == "K") a.Bounds.Y -= a.Hiz;
                }

                if (!a.GectiMi && (a.Bounds.Left > 780 || a.Bounds.Right < -60 || a.Bounds.Top > 590 || a.Bounds.Bottom < 20))
                {
                    a.GectiMi = true; gecirilenArac++;
                    if (a.AmbulansMi) { kurtarilanAmbulans++; puan += 50; SesYoneticisi.AracGectiSesi(true); }
                    else { puan += 10; SesYoneticisi.AracGectiSesi(false); }
                    araclar.RemoveAt(i);

                    int yeniAsama = 1 + (puan / 150);
                    if (yeniAsama > asama)
                    {
                        asama = yeniAsama;
                        SesYoneticisi.AsamaSesi();
                        if (aracUretimTimer.Interval > 550) aracUretimTimer.Interval -= 120;
                    }
                    BilgiGuncelle();
                }
            }

            for (int i = 0; i < araclar.Count; i++)
            {
                for (int j = i + 1; j < araclar.Count; j++)
                {
                    var a1 = araclar[i]; var a2 = araclar[j];
                    if (((a1.Yon == "K" || a1.Yon == "G") != (a2.Yon == "K" || a2.Yon == "G")) && a1.Bounds.IntersectsWith(a2.Bounds))
                    {
                        can--;
                        SesYoneticisi.CanAzaldiSesi(can);
                        araclar.RemoveAt(j); araclar.RemoveAt(i); BilgiGuncelle();
                        if (can <= 0) OyunuBitir("Kaza! Canların tükendi.");
                        this.Invalidate();
                        return;
                    }
                }
            }
            this.Invalidate();
        }

        private void OyunuBitir(string mesaj)
        {
            oyunTimer.Stop(); aracUretimTimer.Stop(); sureTimer.Stop(); SesYoneticisi.MuzigiDurdur();
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "INSERT INTO OyunSkorlari (KullaniciId, Seviye, Puan, GecirilenArac, KurtarilanAmbulans, Tarih) VALUES (@uid, @sev, @puan, @arac, @amb, @tarih)";
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@uid", _kullaniciId);
                        cmd.Parameters.AddWithValue("@sev", _seviye);
                        cmd.Parameters.AddWithValue("@puan", puan);
                        cmd.Parameters.AddWithValue("@arac", gecirilenArac);
                        cmd.Parameters.AddWithValue("@amb", kurtarilanAmbulans);
                        cmd.Parameters.AddWithValue("@tarih", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Skor kaydedilirken hata: " + ex.Message); }

            MessageBox.Show(mesaj + "\n\nUlaşılan Aşama: " + asama + "\nToplam Puan: " + puan + "\nGeçirilen Araç: " + gecirilenArac + "\nKurtarılan Ambulans: " + kurtarilanAmbulans, "Oyun Bitti", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.Close();
        }
    }
}