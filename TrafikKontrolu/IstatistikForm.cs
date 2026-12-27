using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace TrafikKontrolu
{
    public partial class IstatistikForm : Form
    {
        private int _kullaniciId;
        private string _kullaniciAdi;
        private ComboBox cmbSeviyeFiltre;
        private Chart chartPuan, chartDagilim;
        private DataGridView dgvSkorlar;
        private Label lblOyun, lblEnYuksek, lblOrtalama, lblAmbulans;

        public IstatistikForm(int kullaniciId, string kullaniciAdi)
        {
            InitializeComponent();
            _kullaniciId = kullaniciId;
            _kullaniciAdi = kullaniciAdi;
            ArayuzuOlustur();
            VerileriYukle(0);
        }

        private void ArayuzuOlustur()
        {
            foreach (Control c in this.Controls) c.Visible = false;
            this.Text = "İstatistikler - " + _kullaniciAdi;
            this.Size = new Size(940, 660);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(245, 246, 248);

            Panel ustBar = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Color.White };
            ustBar.Paint += (s, e) => e.Graphics.DrawLine(new Pen(Color.FromArgb(225, 228, 232)), 0, ustBar.Height - 1, ustBar.Width, ustBar.Height - 1);
            this.Controls.Add(ustBar);

            ustBar.Controls.Add(new Label { Text = "Oyun İstatistikleri", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Color.FromArgb(30, 41, 59), Location = new Point(22, 10), AutoSize = true });
            ustBar.Controls.Add(new Label { Text = "Oyuncu: " + _kullaniciAdi, Font = new Font("Segoe UI", 9), ForeColor = Color.FromArgb(100, 116, 139), Location = new Point(24, 36), AutoSize = true });
            ustBar.Controls.Add(new Label { Text = "Seviye:", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.FromArgb(51, 65, 85), Location = new Point(688, 21), AutoSize = true });

            cmbSeviyeFiltre = new ComboBox { Location = new Point(740, 17), Size = new Size(160, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9) };
            cmbSeviyeFiltre.Items.AddRange(new object[] { "Tüm Seviyeler", "Seviye 1 (Kolay)", "Seviye 2 (Orta)", "Seviye 3 (Zor)" });
            cmbSeviyeFiltre.SelectedIndex = 0;
            cmbSeviyeFiltre.SelectedIndexChanged += (s, e) => VerileriYukle(cmbSeviyeFiltre.SelectedIndex);
            ustBar.Controls.Add(cmbSeviyeFiltre);

            lblOyun = OzetKutusuOlustur("Toplam Oyun", "0", new Point(22, 78));
            lblEnYuksek = OzetKutusuOlustur("En Yüksek Puan", "0", new Point(248, 78));
            lblOrtalama = OzetKutusuOlustur("Ortalama Puan", "0", new Point(474, 78));
            lblAmbulans = OzetKutusuOlustur("Kurtarılan Ambulans", "0", new Point(700, 78));

            Panel pnlPuan = IncePanelOlustur(new Point(22, 160), new Size(572, 232));
            chartPuan = new Chart { Dock = DockStyle.Fill, BackColor = Color.White };
            ChartArea caPuan = new ChartArea("PuanArea") { BackColor = Color.White };
            caPuan.AxisX.MajorGrid.Enabled = false;
            caPuan.AxisX.LineColor = Color.FromArgb(203, 213, 225);
            caPuan.AxisX.LabelStyle.Font = new Font("Segoe UI", 8.5f);
            caPuan.AxisY.MajorGrid.LineColor = Color.FromArgb(241, 245, 249);
            caPuan.AxisY.LineColor = Color.FromArgb(203, 213, 225);
            caPuan.AxisY.LabelStyle.Font = new Font("Segoe UI", 8.5f);
            chartPuan.ChartAreas.Add(caPuan);
            chartPuan.Titles.Add(new Title("Puan Gelişimi", Docking.Top, new Font("Segoe UI", 10, FontStyle.Bold), Color.FromArgb(30, 41, 59)));
            Series sPuan = new Series("Puan") { ChartType = SeriesChartType.Column, Color = Color.FromArgb(45, 95, 139), IsValueShownAsLabel = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            sPuan["PixelPointWidth"] = "38";
            chartPuan.Series.Add(sPuan);
            pnlPuan.Controls.Add(chartPuan);
            Panel pnlDagilim = IncePanelOlustur(new Point(608, 160), new Size(292, 232));
            chartDagilim = new Chart { Dock = DockStyle.Fill, BackColor = Color.White };
            chartDagilim.ChartAreas.Add(new ChartArea("DagilimArea") { BackColor = Color.White });
            chartDagilim.Titles.Add(new Title("Seviye Dağılımı", Docking.Top, new Font("Segoe UI", 10, FontStyle.Bold), Color.FromArgb(30, 41, 59)));
            chartDagilim.Legends.Add(new Legend("L") { Docking = Docking.Bottom, Alignment = StringAlignment.Center, Font = new Font("Segoe UI", 8.5f) });
            Series sDagilim = new Series("Dagilim") { ChartType = SeriesChartType.Doughnut, IsValueShownAsLabel = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), LabelForeColor = Color.White };
            sDagilim["DoughnutRadius"] = "55";
            chartDagilim.Series.Add(sDagilim);
            pnlDagilim.Controls.Add(chartDagilim);

            Panel pnlTablo = IncePanelOlustur(new Point(22, 406), new Size(878, 162));
            dgvSkorlar = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                GridColor = Color.FromArgb(226, 232, 240),
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 32,
                RowTemplate = { Height = 28 },
                Font = new Font("Segoe UI", 9f)
            };
            dgvSkorlar.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
            dgvSkorlar.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            dgvSkorlar.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvSkorlar.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvSkorlar.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            dgvSkorlar.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 41, 59);
            dgvSkorlar.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            pnlTablo.Controls.Add(dgvSkorlar);

            Button btnDisaAktar = new Button { Text = "Raporu Kaydet (.csv / .txt)", Location = new Point(22, 580), Size = new Size(200, 34), BackColor = Color.FromArgb(45, 95, 139), ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnDisaAktar.FlatAppearance.BorderSize = 0;
            btnDisaAktar.Click += BtnDisaAktar_Click;
            this.Controls.Add(btnDisaAktar);

            Button btnKapat = new Button { Text = "Kapat", Location = new Point(790, 580), Size = new Size(110, 34), BackColor = Color.White, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 9f, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnKapat.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnKapat.Click += (s, e) => this.Close();
            this.Controls.Add(btnKapat);
        }

        private Panel IncePanelOlustur(Point konum, Size boyut)
        {
            Panel p = new Panel { Location = konum, Size = boyut, BackColor = Color.White, Padding = new Padding(6) };
            p.Paint += (s, e) => e.Graphics.DrawRectangle(new Pen(Color.FromArgb(225, 228, 232)), 0, 0, p.Width - 1, p.Height - 1);
            this.Controls.Add(p);
            return p;
        }

        private Label OzetKutusuOlustur(string baslik, string deger, Point konum)
        {
            Panel kart = IncePanelOlustur(konum, new Size(200, 68));
            kart.Controls.Add(new Label { Text = baslik, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8.5f), Location = new Point(12, 10), Size = new Size(176, 18) });
            Label lblD = new Label { Text = deger, ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(12, 28), Size = new Size(176, 30) };
            kart.Controls.Add(lblD);
            return lblD;
        }

        private void VerileriYukle(int seviyeFiltre)
        {
            DataTable dt = new DataTable();
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT Seviye, Puan, GecirilenArac AS 'Geçirilen Araç', KurtarilanAmbulans AS 'Kurtarılan Ambulans', Tarih FROM OyunSkorlari WHERE KullaniciId = @uid";
                    if (seviyeFiltre > 0) query += " AND Seviye = @sev";
                    query += " ORDER BY Id ASC";

                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@uid", _kullaniciId);
                        if (seviyeFiltre > 0) cmd.Parameters.AddWithValue("@sev", seviyeFiltre);
                        using (var da = new SQLiteDataAdapter(cmd)) da.Fill(dt);
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Veriler yüklenirken hata: " + ex.Message); return; }

            dgvSkorlar.DataSource = dt;
            chartPuan.Series["Puan"].Points.Clear();
            chartDagilim.Series["Dagilim"].Points.Clear();

            int toplamOyun = dt.Rows.Count, enYuksek = 0, toplamPuan = 0, toplamAmbulans = 0, sv1 = 0, sv2 = 0, sv3 = 0;
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                int seviye = Convert.ToInt32(dt.Rows[i]["Seviye"]);
                int puan = Convert.ToInt32(dt.Rows[i]["Puan"]);
                int ambulans = Convert.ToInt32(dt.Rows[i]["Kurtarılan Ambulans"]);

                toplamPuan += puan; toplamAmbulans += ambulans;
                if (puan > enYuksek) enYuksek = puan;
                if (seviye == 1) sv1++; else if (seviye == 2) sv2++; else if (seviye == 3) sv3++;

                chartPuan.Series["Puan"].Points.AddXY("Oyun " + (i + 1) + " (Sv." + seviye + ")", puan);
            }

            if (sv1 > 0) { var p = chartDagilim.Series["Dagilim"].Points.Add(sv1); p.LegendText = "Kolay (" + sv1 + ")"; p.Label = sv1.ToString(); p.Color = Color.FromArgb(46, 125, 91); }
            if (sv2 > 0) { var p = chartDagilim.Series["Dagilim"].Points.Add(sv2); p.LegendText = "Orta (" + sv2 + ")"; p.Label = sv2.ToString(); p.Color = Color.FromArgb(202, 138, 4); }
            if (sv3 > 0) { var p = chartDagilim.Series["Dagilim"].Points.Add(sv3); p.LegendText = "Zor (" + sv3 + ")"; p.Label = sv3.ToString(); p.Color = Color.FromArgb(185, 68, 68); }

            lblOyun.Text = toplamOyun.ToString();
            lblEnYuksek.Text = enYuksek.ToString();
            lblOrtalama.Text = toplamOyun > 0 ? Math.Round((double)toplamPuan / toplamOyun).ToString() : "0";
            lblAmbulans.Text = toplamAmbulans.ToString();
        }

        private void BtnDisaAktar_Click(object sender, EventArgs e)
        {
            if (dgvSkorlar.Rows.Count == 0) { MessageBox.Show("Kaydedilecek skor bulunamadı."); return; }
            using (SaveFileDialog sfd = new SaveFileDialog { Title = "Skor Raporunu Kaydet", Filter = "CSV Dosyası (*.csv)|*.csv|Metin Dosyası (*.txt)|*.txt", FileName = _kullaniciAdi + "_skor_raporu_" + DateTime.Now.ToString("yyyyMMdd_HHmm") })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    string ayirici = sfd.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? ";" : " | ";
                    sb.AppendLine("Seviye" + ayirici + "Puan" + ayirici + "Geçirilen Araç" + ayirici + "Kurtarılan Ambulans" + ayirici + "Tarih");
                    foreach (DataGridViewRow r in dgvSkorlar.Rows)
                        sb.AppendLine(r.Cells["Seviye"].Value + ayirici + r.Cells["Puan"].Value + ayirici + r.Cells["Geçirilen Araç"].Value + ayirici + r.Cells["Kurtarılan Ambulans"].Value + ayirici + r.Cells["Tarih"].Value);
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("Rapor kaydedildi:\n" + sfd.FileName, "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }
    }
}