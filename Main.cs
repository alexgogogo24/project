using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp1
{
    public class MainForm : Form
    {
        private DataGridView dgvLeaderboard;

        public MainForm()
        {
            this.Text = "Главное меню - Мини-игры";
            this.Size = new Size(850, 480);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(18, 8, 12);

            this.FormClosed += (s, e) => Application.Exit();

            InitializeUI();
            LoadLeaderboard();
        }

        private void InitializeUI()
        {
            string[] gameNames = {
                "Тетрис", "Сапер",
                "Угадай слово", "Угадай число",
                "Шашки", "Шаматы",
                "Морской бой", "Блок бласт",
                "Змейка", "Казик"
            };

            int buttonWidth = 190;
            int buttonHeight = 45;
            int spacing = 15;
            int startX = 20;
            int startY = 20;

            for (int i = 0; i < gameNames.Length; i++)
            {
                Button btn = new Button
                {
                    Text = gameNames[i],
                    Size = new Size(buttonWidth, buttonHeight),
                    Location = new Point(
                        startX + (i % 2) * (buttonWidth + spacing),
                        startY + (i / 2) * (buttonHeight + spacing)
                    ),
                    Font = new Font("Arial", 11, FontStyle.Bold),
                    BackColor = Color.FromArgb(55, 25, 35),
                    ForeColor = Color.FromArgb(255, 205, 60),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderColor = Color.FromArgb(160, 110, 20);

                if (gameNames[i] == "Змейка") btn.Click += (s, e) => OpenGame(new SnakeForm());
                else if (gameNames[i] == "Сапер") btn.Click += (s, e) => OpenGame(new SaperForm());
                else if (gameNames[i] == "Морской бой") btn.Click += (s, e) => OpenGame(new MorBoy());
                else if (gameNames[i] == "Блок бласт") btn.Click += (s, e) => OpenGame(new BlockBlastForm());
                else if (gameNames[i] == "Казик") btn.Click += (s, e) => OpenGame(new Kazic());
                else if (gameNames[i] == "Угадай слово") btn.Click += (s, e) => OpenGame(new GuessWordForm());
                else if (gameNames[i] == "Угадай число") btn.Click += (s, e) => OpenGame(new GuessNumberForm());
                else if (gameNames[i] == "Тетрис") btn.Click += (s, e) => OpenGame(new TetrisForm());
                else if (gameNames[i] == "Шашки") btn.Click += (s, e) => OpenGame(new CheckersForm());
                else if (gameNames[i] == "Шахматы") btn.Click += (s, e) => OpenGame(new ChessForm());

                this.Controls.Add(btn);
            }

            Button btnLogout = new Button
            {
                Text = "Выйти из аккаунта",
                Size = new Size(395, 40),
                Location = new Point(20, 390),
                Font = new Font("Arial", 10, FontStyle.Bold),
                ForeColor = Color.LightCoral,
                BackColor = Color.FromArgb(30, 14, 20),
                FlatStyle = FlatStyle.Flat
            };
            btnLogout.FlatAppearance.BorderColor = Color.FromArgb(100, 40, 40);
            btnLogout.Click += BtnLogout_Click;
            this.Controls.Add(btnLogout);

            dgvLeaderboard = new DataGridView
            {
                Location = new Point(430, 20),
                Size = new Size(385, 410),
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.FromArgb(30, 14, 20),
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10, FontStyle.Regular),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            dgvLeaderboard.DefaultCellStyle.BackColor = Color.FromArgb(40, 20, 28);
            dgvLeaderboard.DefaultCellStyle.ForeColor = Color.White;
            dgvLeaderboard.DefaultCellStyle.SelectionBackColor = Color.FromArgb(80, 40, 50);
            dgvLeaderboard.DefaultCellStyle.SelectionForeColor = Color.FromArgb(255, 205, 60);
            dgvLeaderboard.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(18, 8, 12);
            dgvLeaderboard.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(255, 205, 60);
            dgvLeaderboard.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            dgvLeaderboard.EnableHeadersVisualStyles = false;

            dgvLeaderboard.Columns.Add("Game", "Игра");
            dgvLeaderboard.Columns.Add("Player", "Игрок");
            dgvLeaderboard.Columns.Add("Record", "Рекорд");

            dgvLeaderboard.Columns["Game"].FillWeight = 40;
            dgvLeaderboard.Columns["Player"].FillWeight = 35;
            dgvLeaderboard.Columns["Record"].FillWeight = 25;

            this.Controls.Add(dgvLeaderboard);
        }

        private void LoadLeaderboard()
        {
            dgvLeaderboard.Rows.Clear();

            var games = new[]
            {
                new { Name = "Змейка", Table = "zmeyka", Col = "Record_zmey", IsAscending = false, Unit = "очк." },
                new { Name = "Сапер", Table = "saper", Col = "Record_sap", IsAscending = true, Unit = "сек." },
                new { Name = "Морской бой", Table = "Mboy", Col = "Record_Mboy", IsAscending = true, Unit = "ходов" },
                new { Name = "Блок бласт", Table = "BB", Col = "Record_BB", IsAscending = false, Unit = "очк." },
                new { Name = "Казик", Table = "Ludka", Col = "Record_Ludka", IsAscending = false, Unit = "монет" },
                new { Name = "Угадай слово", Table = "ygaday_slovo", Col = "Record_Y_S", IsAscending = true, Unit = "попыток" },
                new { Name = "Угадай число", Table = "ygaday_cislo", Col = "Record_Y_CH", IsAscending = true, Unit = "попыток" },
                new { Name = "Тетрис", Table = "tetriss", Col = "Record_tet", IsAscending = false, Unit = "очк." },
                new { Name = "Шашки", Table = "shashki", Col = "Record_HAH", IsAscending = true, Unit = "сек." },
                new { Name = "Шахматы", Table = "Shamati", Col = "Record_shamati", IsAscending = true, Unit = "ходов" }
            };

            foreach (var game in games)
            {
                string playerName = "Нет данных";
                string recordValue = "-";

                try
                {
                    string sortOrder = game.IsAscending ? "ASC" : "DESC";

                    string query = $@"
                        SELECT TOP 1 p.Login, t.{game.Col} 
                        FROM [{game.Table}] t
                        JOIN polzovately p ON t.Id_p = p.Id_p
                        WHERE t.{game.Col} > 0
                        ORDER BY t.{game.Col} {sortOrder}";

                    var dt = DbHelper.GetData(query);

                    if (dt.Rows.Count > 0)
                    {
                        playerName = dt.Rows[0][0].ToString();
                        recordValue = $"{dt.Rows[0][1]} {game.Unit}";
                    }
                }
                catch
                {
                    playerName = "Ошибка БД";
                }

                dgvLeaderboard.Rows.Add(game.Name, playerName, recordValue);
            }
        }

        private void OpenGame(Form gameForm)
        {
            this.Hide();
            gameForm.ShowDialog();
            LoadLeaderboard();
            this.Show();
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            CurrentUser.Id = 0;
            LoginForm login = new LoginForm();
            login.Show();
            this.Close();
        }
    }
}