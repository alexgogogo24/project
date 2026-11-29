using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp1
{
    public partial class Kazic : Form
    {
        private static readonly string[] Symbols = { "7", "BAR", "ВИШНЯ", "ЛИМОН", "ЗВЕЗДА" };
        private static readonly Dictionary<string, decimal> Payouts = new Dictionary<string, decimal>
        {
            { "7", 50m }, { "BAR", 20m }, { "ЗВЕЗДА", 10m }, { "ВИШНЯ", 5m }, { "ЛИМОН", 3m }
        };

        private readonly Random rnd = new Random();

        private string[] reels = { "7", "BAR", "ВИШНЯ" };
        private decimal balance = 100m;
        private decimal bet = 10m;
        private decimal lastWin = 0m;
        private string resultText = "Добро пожаловать!";
        private bool spinning = false;
        private int spinTicks = 0;
        private bool isWin = false;
        private int animTick = 0;
        private decimal bestRecord = 0m;

        private readonly System.Windows.Forms.Timer spinTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer animTimer = new System.Windows.Forms.Timer();

        private const decimal MinBet = 1m;
        private const decimal MaxBet = 100m;
        private const decimal MaxDeposit = 1_000_000m;

        private Button btnSpin, btnDeposit, btnBetPlus, btnBetMinus;
        private Panel canvas;

        private readonly Font normFont = new Font("Segoe UI", 10, FontStyle.Bold);
        private readonly Font titleFont = new Font("Impact", 22, FontStyle.Regular);
        private readonly StringFormat center = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        private static readonly Color Gold = Color.FromArgb(255, 205, 60);
        private static readonly Color GoldDark = Color.FromArgb(160, 110, 20);
        private static readonly Color Felt1 = Color.FromArgb(10, 110, 60);
        private static readonly Color Felt2 = Color.FromArgb(0, 35, 22);
        private static readonly Color Neon = Color.FromArgb(255, 60, 140);

        public Kazic()
        {
            Text = "Casino Slots";
            BackColor = Color.FromArgb(18, 8, 12);
            ClientSize = new Size(580, 560);
            MinimumSize = Size;
            DoubleBuffered = true;
            StartPosition = FormStartPosition.CenterScreen;

            canvas = new Panel { Dock = DockStyle.Fill };
            canvas.Paint += Canvas_Paint;
            canvas.Resize += (s, e) => canvas.Invalidate();
            SetDoubleBuffered(canvas, true);

            BuildControls();
            LoadRecordFromDb();

            spinTimer.Interval = 50;
            spinTimer.Tick += SpinTimer_Tick;

            animTimer.Interval = 40;
            animTimer.Tick += (s, e) => { animTick++; canvas.Invalidate(); };
            animTimer.Start();

            FormClosed += (s, e) =>
            {
                spinTimer.Stop();
                animTimer.Stop();
                SaveRecordToDb();
            };

            UpdateButtons();
            canvas.Invalidate();
        }

        private void LoadRecordFromDb()
        {
            if (CurrentUser.Id == 0) return;
            try
            {
                string query = "SELECT Record_Ludka FROM Ludka WHERE Id_p = @Id_p";
                SqlParameter[] parameters = { new SqlParameter("@Id_p", CurrentUser.Id) };
                var dt = DbHelper.GetData(query, parameters);

                if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                {
                    decimal savedBalance = Convert.ToDecimal(dt.Rows[0][0]);
                    balance = savedBalance;
                    bestRecord = savedBalance;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки баланса: " + ex.Message);
            }
        }

        private void SaveRecordToDb()
        {
            if (CurrentUser.Id == 0) return;
            try
            {
                int balanceInt = (int)balance;

                string query = @"
                    IF EXISTS (SELECT 1 FROM Ludka WHERE Id_p = @playerId)
                    BEGIN
                        UPDATE Ludka SET Record_Ludka = @newBalance WHERE Id_p = @playerId
                    END
                    ELSE
                    BEGIN
                        INSERT INTO Ludka (Id_p, Record_Ludka) VALUES (@playerId, @newBalance)
                    END";

                SqlParameter[] parameters = {
                    new SqlParameter("@playerId", CurrentUser.Id),
                    new SqlParameter("@newBalance", balanceInt)
                };

                DbHelper.Execute(query, parameters);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения баланса казино: " + ex.Message);
            }
        }

        private static void SetDoubleBuffered(Control c, bool enable)
        {
            var prop = typeof(Control).GetProperty("DoubleBuffered",
                BindingFlags.Instance | BindingFlags.NonPublic);
            prop?.SetValue(c, enable, null);
        }

        private void BuildControls()
        {
            var bottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 74,
                BackColor = Color.FromArgb(30, 12, 18)
            };
            bottom.Paint += (s, e) =>
            {
                using (var pen = new Pen(GoldDark, 2))
                    e.Graphics.DrawLine(pen, 0, 0, bottom.Width, 0);
            };

            btnBetMinus = MakeButton("−", 14, 18, 48);
            btnBetPlus = MakeButton("+", 68, 18, 48);
            btnSpin = MakeButton("SPIN", 190, 10, 200);
            btnSpin.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            btnSpin.ForeColor = Color.White;
            btnSpin.BackColor = Color.FromArgb(200, 25, 40);
            btnSpin.FlatAppearance.BorderColor = Color.FromArgb(255, 120, 120);
            btnSpin.Size = new Size(200, 54);
            btnDeposit = MakeButton("+ Пополнить", 410, 18, 150);

            btnBetMinus.Click += (s, e) => ChangeBet(-5m);
            btnBetPlus.Click += (s, e) => ChangeBet(5m);
            btnSpin.Click += (s, e) => Spin();
            btnDeposit.Click += (s, e) => DepositDialog();

            bottom.Controls.AddRange(new Control[] { btnBetMinus, btnBetPlus, btnSpin, btnDeposit });
            Controls.Add(canvas);
            Controls.Add(bottom);
            bottom.BringToFront();
            canvas.BringToFront();
        }

        private Button MakeButton(string text, int x, int y, int w)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(55, 25, 35),
                ForeColor = Gold,
                Font = normFont,
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = GoldDark;
            b.FlatAppearance.BorderSize = 2;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(90, 40, 55);
            return b;
        }

        private void UpdateButtons()
        {
            if (btnSpin == null) return;
            btnSpin.Enabled = !spinning && bet <= balance && balance > 0;
            btnBetMinus.Enabled = !spinning && bet > MinBet;
            btnBetPlus.Enabled = !spinning && bet < MaxBet;
            btnDeposit.Enabled = !spinning;
        }

        public bool Deposit(decimal amount)
        {
            if (amount <= 0)
            {
                resultText = "Сумма депозита должна быть больше нуля";
                canvas.Invalidate();
                return false;
            }
            if (amount > MaxDeposit)
            {
                resultText = $"Максимальный депозит: {MaxDeposit:N0}";
                canvas.Invalidate();
                return false;
            }

            balance += amount;
            resultText = $"Баланс пополнен на {amount:N2}";
            UpdateButtons();
            canvas.Invalidate();
            return true;
        }

        public bool SetBet(decimal newBet)
        {
            if (newBet < MinBet || newBet > MaxBet)
            {
                resultText = $"Ставка от {MinBet} до {MaxBet}";
                canvas.Invalidate();
                return false;
            }
            if (newBet > balance)
            {
                resultText = "Недостаточно средств для ставки";
                canvas.Invalidate();
                return false;
            }

            bet = newBet;
            UpdateButtons();
            canvas.Invalidate();
            return true;
        }

        private void ChangeBet(decimal delta) => SetBet(bet + delta);

        private void DepositDialog()
        {
            string input = Microsoft.VisualBasic.Interaction.InputBox(
                "Введите сумму пополнения:", "Пополнение баланса", "100");
            if (decimal.TryParse(input, out decimal amount))
                Deposit(amount);
        }

        private void Spin()
        {
            if (spinning) return;
            if (bet > balance)
            {
                resultText = "Недостаточно средств для ставки";
                canvas.Invalidate();
                return;
            }

            balance -= bet;
            lastWin = 0m;
            isWin = false;
            spinning = true;
            spinTicks = 0;
            resultText = "Вращение...";
            UpdateButtons();
            spinTimer.Start();
        }

        private void SpinTimer_Tick(object sender, EventArgs e)
        {
            spinTicks++;

            if (spinTicks < 25)
            {
                for (int i = 0; i < 3; i++)
                    reels[i] = Symbols[rnd.Next(Symbols.Length)];
            }
            else if (spinTicks == 25 || spinTicks == 35 || spinTicks == 45)
            {
                int idx = (spinTicks - 25) / 10;
                reels[idx] = Symbols[rnd.Next(Symbols.Length)];
            }

            if (spinTicks >= 45)
            {
                spinTimer.Stop();
                FinishSpin();
            }
            canvas.Invalidate();
        }

        private void FinishSpin()
        {
            spinning = false;
            decimal win = CalculateWin(reels, bet);

            if (win > 0)
            {
                balance += win;
                lastWin = win;
                isWin = true;
                resultText = $"ВЫИГРЫШ: +{win:N2}!";
            }
            else
            {
                resultText = "Не повезло, попробуйте ещё";
            }

            UpdateButtons();
            canvas.Invalidate();
        }

        private decimal CalculateWin(string[] r, decimal stake)
        {
            if (r[0] == r[1] && r[1] == r[2])
            {
                if (Payouts.TryGetValue(r[0], out decimal mult))
                    return stake * mult;
            }
            int cherries = 0;
            foreach (var s in r) if (s == "ВИШНЯ") cherries++;
            if (cherries == 2) return stake * 2m;
            return 0m;
        }

        private void Canvas_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            int w = canvas.ClientSize.Width;
            int h = canvas.ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            DrawBackground(g, w, h);
            DrawTitle(g, w);
            DrawBalanceBoard(g, w);
            DrawMachine(g, w, h);
            DrawInfo(g, w, h);
        }

        private void DrawBackground(Graphics g, int w, int h)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(-w * 0.3f, -h * 0.2f, w * 1.6f, h * 1.4f);
                using (var pgb = new PathGradientBrush(path))
                {
                    pgb.CenterColor = Felt1;
                    pgb.SurroundColors = new[] { Felt2 };
                    g.FillRectangle(pgb, 0, 0, w, h);
                }
            }

            using (var pen = new Pen(Color.FromArgb(12, 255, 255, 255), 1))
            {
                for (int x = -h; x < w; x += 14)
                    g.DrawLine(pen, x, 0, x + h, h);
            }
        }

        private void DrawTitle(Graphics g, int w)
        {
            RectangleF rect = new RectangleF(0, 6, w, 52);
            string text = "★ CASINO ★";

            float pulse = (float)(0.5 + 0.5 * Math.Sin(animTick * 0.15));
            for (int i = 6; i >= 1; i--)
            {
                int alpha = (int)(18 * pulse) + 6;
                using (var glowBrush = new SolidBrush(Color.FromArgb(alpha, Neon)))
                    g.DrawString(text, titleFont, glowBrush,
                        new RectangleF(rect.X - i, rect.Y - i / 2f, rect.Width, rect.Height), center);
            }

            using (var path = new GraphicsPath())
            {
                path.AddString(text, titleFont.FontFamily, (int)FontStyle.Bold,
                    g.DpiY * titleFont.Size / 72f, rect, center);
                using (var br = new LinearGradientBrush(rect, Color.FromArgb(255, 245, 170), GoldDark, 90f))
                    g.FillPath(br, path);
            }
        }

        private void DrawBalanceBoard(Graphics g, int w)
        {
            Rectangle r = new Rectangle(24, 66, w - 48, 40);
            DrawRoundedPanel(g, r, Color.FromArgb(12, 4, 6), GoldDark, 10, 2);

            using (var lf = new Font("Segoe UI", 9, FontStyle.Bold))
            using (var lb = new SolidBrush(Color.FromArgb(180, 180, 180)))
                g.DrawString("БАЛАНС", lf, lb, new RectangleF(r.X + 14, r.Y, 100, r.Height),
                    new StringFormat { LineAlignment = StringAlignment.Center });

            using (var f = new Font("Consolas", 16, FontStyle.Bold))
            {
                string val = $"{balance:N2}";
                var fmt = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
                using (var glow = new SolidBrush(Color.FromArgb(70, 80, 255, 120)))
                    g.DrawString(val, f, glow, new RectangleF(r.X, r.Y + 1, r.Width - 16, r.Height), fmt);
                using (var vb = new SolidBrush(Color.FromArgb(120, 255, 150)))
                    g.DrawString(val, f, vb, new RectangleF(r.X, r.Y, r.Width - 16, r.Height), fmt);
            }
        }

        private void DrawMachine(Graphics g, int w, int h)
        {
            Rectangle body = new Rectangle(20, 120, w - 40, Math.Max(200, (int)(h * 0.46)));
            DrawRoundedPanel(g, body, Color.FromArgb(40, 10, 20), Gold, 22, 3);

            Rectangle inner = Rectangle.Inflate(body, -16, -16);
            using (var br = new LinearGradientBrush(inner, Color.FromArgb(30, 5, 12), Color.FromArgb(70, 15, 30), 90f))
            using (var path = RoundedRect(inner, 14))
                g.FillPath(br, path);

            int gap = 14;
            int reelW = (inner.Width - 2 * 16 - 2 * gap) / 3;
            int reelH = inner.Height - 32;
            int reelY = inner.Y + 16;
            float bigSize = Math.Max(14, Math.Min(reelH / 2.6f, reelW / 3.2f));
            bool glow = isWin && (animTick / 6) % 2 == 0;

            using (var bigFont = new Font("Consolas", bigSize, FontStyle.Bold))
            {
                for (int i = 0; i < 3; i++)
                {
                    Rectangle r = new Rectangle(inner.X + 16 + i * (reelW + gap), reelY, reelW, reelH);
                    DrawReel(g, r, reels != null && i < reels.Length ? reels[i] : "", bigFont, glow, spinning, i);
                }
            }

            DrawLamps(g, body, isWin);
        }

        private void DrawReel(Graphics g, Rectangle r, string symbol, Font font, bool glow, bool spin, int index)
        {
            using (var path = RoundedRect(r, 12))
            using (var br = new LinearGradientBrush(r, Color.FromArgb(255, 255, 250), Color.FromArgb(205, 200, 185), 90f))
                g.FillPath(br, path);

            Rectangle shine = new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height / 2 - 4);
            using (var path = RoundedRect(shine, 10))
            using (var sb = new LinearGradientBrush(shine, Color.FromArgb(150, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                g.FillPath(sb, path);

            if (spin)
            {
                using (var pen = new Pen(Color.FromArgb(40, 0, 0, 0), 2))
                {
                    int offset = (animTick * 8 + index * 13) % 20;
                    for (int y = r.Y - 20 + offset; y < r.Bottom; y += 20)
                        g.DrawLine(pen, r.X + 6, y, r.Right - 6, y);
                }
            }

            using (var path = RoundedRect(r, 12))
            using (var pen = new Pen(glow ? Color.Yellow : GoldDark, glow ? 4 : 2))
                g.DrawPath(pen, path);

            Color c = SymbolColor(symbol);
            RectangleF shadowRect = new RectangleF(r.X + 2, r.Y + 3, r.Width, r.Height);
            using (var shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
                g.DrawString(symbol, font, shadow, shadowRect, center);
            using (var sb = new SolidBrush(c))
                g.DrawString(symbol, font, sb, r, center);
        }

        private void DrawLamps(Graphics g, Rectangle body, bool win)
        {
            int count = 10;
            for (int i = 0; i < count; i++)
            {
                int x = body.X + 30 + i * ((body.Width - 60) / (count - 1));
                int y = body.Bottom - 14;
                bool on = win ? ((animTick / 3 + i) % 2 == 0) : ((animTick / 10 + i) % 4 == 0);
                Color lamp = on ? Color.FromArgb(255, 230, 80) : Color.FromArgb(70, 60, 20);
                using (var br = new SolidBrush(lamp))
                    g.FillEllipse(br, x - 5, y - 5, 10, 10);
            }
        }

        private void DrawInfo(Graphics g, int w, int h)
        {
            int y = (int)(h * 0.80);
            using (var f = new Font("Segoe UI", 11, FontStyle.Bold))
            using (var b = new SolidBrush(Color.FromArgb(230, 230, 230)))
                g.DrawString($"Ставка: {bet:N2}", f, b, new RectangleF(0, y, w, 24), center);

            Color resColor = isWin ? Color.Yellow : Color.FromArgb(220, 220, 220);
            using (var f = new Font("Segoe UI", 12, FontStyle.Bold))
            using (var b = new SolidBrush(resColor))
                g.DrawString(resultText ?? "", f, b, new RectangleF(10, y + 28, w - 20, 30), center);
        }

        private static void DrawRoundedPanel(Graphics g, Rectangle r, Color fill, Color border, int radius, int borderWidth)
        {
            using (var path = RoundedRect(r, radius))
            {
                using (var br = new SolidBrush(fill))
                    g.FillPath(br, path);
                using (var pen = new Pen(border, borderWidth))
                    g.DrawPath(pen, path);
            }
        }

        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Color SymbolColor(string s)
        {
            switch (s)
            {
                case "7": return Color.FromArgb(220, 20, 40);
                case "BAR": return Color.FromArgb(30, 30, 40);
                case "ВИШНЯ": return Color.FromArgb(180, 0, 30);
                case "ЛИМОН": return Color.FromArgb(230, 180, 0);
                case "ЗВЕЗДА": return Color.FromArgb(140, 60, 220);
                default: return Color.Black;
            }
        }
    }
}