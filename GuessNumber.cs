using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp1
{
    public class GuessNumberForm : Form
    {
        private const int MinNumber = 1;
        private const int MaxNumber = 100;

        private Label lblInfo;
        private Label lblAttempts;
        private Label lblRecord;
        private TextBox txtGuess;
        private Button btnCheck;
        private Button btnNewGame;
        private Label lblHint;

        private Random rnd = new Random();
        private int targetNumber;
        private int attempts;
        private int bestRecord = 0;

        public GuessNumberForm()
        {
            Text = "Угадай число";
            BackColor = Color.FromArgb(18, 8, 12);
            ClientSize = new Size(400, 300);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            DoubleBuffered = true;

            InitializeUI();
            LoadRecordFromDb();
            StartNewGame();
        }

        private void InitializeUI()
        {
            lblInfo = new Label
            {
                Text = $"Угадай число от {MinNumber} до {MaxNumber}",
                ForeColor = Color.FromArgb(255, 205, 60),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Location = new Point(20, 20),
                AutoSize = true
            };

            lblAttempts = new Label
            {
                Text = "Попыток: 0",
                ForeColor = Color.LightSkyBlue,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(20, 60),
                AutoSize = true
            };

            lblRecord = new Label
            {
                Text = "Рекорд: нет",
                ForeColor = Color.LightGreen,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(200, 60),
                AutoSize = true
            };

            txtGuess = new TextBox
            {
                Location = new Point(20, 100),
                Width = 200,
                Font = new Font("Segoe UI", 12)
            };

            btnCheck = new Button
            {
                Text = "Проверить",
                Location = new Point(240, 98),
                Size = new Size(120, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(55, 25, 35),
                ForeColor = Color.FromArgb(255, 205, 60),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCheck.FlatAppearance.BorderColor = Color.FromArgb(160, 110, 20);
            btnCheck.Click += BtnCheck_Click;

            lblHint = new Label
            {
                Text = "",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Location = new Point(20, 150),
                Size = new Size(360, 30),
                TextAlign = ContentAlignment.MiddleCenter
            };

            btnNewGame = new Button
            {
                Text = "Новая игра",
                Location = new Point(140, 200),
                Size = new Size(120, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(55, 25, 35),
                ForeColor = Color.FromArgb(255, 205, 60),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false
            };
            btnNewGame.FlatAppearance.BorderColor = Color.FromArgb(160, 110, 20);
            btnNewGame.Click += (s, e) => StartNewGame();

            Controls.Add(lblInfo);
            Controls.Add(lblAttempts);
            Controls.Add(lblRecord);
            Controls.Add(txtGuess);
            Controls.Add(btnCheck);
            Controls.Add(lblHint);
            Controls.Add(btnNewGame);
        }

        private void LoadRecordFromDb()
        {
            if (CurrentUser.Id == 0) return;
            try
            {
                string query = "SELECT Record_Y_CH FROM ygaday_cislo WHERE Id_p = @Id_p";
                SqlParameter[] parameters = { new SqlParameter("@Id_p", CurrentUser.Id) };
                var dt = DbHelper.GetData(query, parameters);

                if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                {
                    bestRecord = Convert.ToInt32(dt.Rows[0][0]);
                    if (bestRecord > 0)
                        lblRecord.Text = $"Рекорд: {bestRecord} попыток";
                    else
                        lblRecord.Text = "Рекорд: нет";
                }
                else
                {
                    lblRecord.Text = "Рекорд: нет";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки рекорда: " + ex.Message, "Ошибка БД");
            }
        }

        private void SaveRecordToDb()
        {
            if (CurrentUser.Id == 0) return;
            if (bestRecord > 0 && attempts >= bestRecord) return;

            try
            {
                string query = @"
                    IF EXISTS (SELECT 1 FROM ygaday_cislo WHERE Id_p = @playerId)
                    BEGIN
                        UPDATE ygaday_cislo 
                        SET Record_Y_CH = @newRecord 
                        WHERE Id_p = @playerId AND (Record_Y_CH > @newRecord OR Record_Y_CH = 0 OR Record_Y_CH IS NULL)
                    END
                    ELSE
                    BEGIN
                        INSERT INTO ygaday_cislo (Id_p, Record_Y_CH) VALUES (@playerId, @newRecord)
                    END";

                SqlParameter[] parameters = {
                    new SqlParameter("@playerId", CurrentUser.Id),
                    new SqlParameter("@newRecord", attempts)
                };

                int rows = DbHelper.Execute(query, parameters);
                if (rows > 0)
                {
                    bestRecord = attempts;
                    lblRecord.Text = $"Рекорд: {bestRecord} попыток";
                    MessageBox.Show($"Новый рекорд: {attempts} попыток!", "Успех");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения рекорда: " + ex.Message, "Ошибка БД");
            }
        }

        private void StartNewGame()
        {
            targetNumber = rnd.Next(MinNumber, MaxNumber + 1);
            attempts = 0;
            lblAttempts.Text = "Попыток: 0";
            lblHint.Text = "";
            txtGuess.Text = "";
            txtGuess.Enabled = true;
            btnCheck.Enabled = true;
            btnNewGame.Visible = false;
            txtGuess.Focus();
        }

        private void BtnCheck_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtGuess.Text)) return;
            if (!int.TryParse(txtGuess.Text, out int guess))
            {
                MessageBox.Show("Введите число!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (guess < MinNumber || guess > MaxNumber)
            {
                MessageBox.Show($"Число должно быть от {MinNumber} до {MaxNumber}!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            attempts++;
            lblAttempts.Text = $"Попыток: {attempts}";

            if (guess == targetNumber)
            {
                lblHint.Text = "Угадал!";
                lblHint.ForeColor = Color.LightGreen;
                txtGuess.Enabled = false;
                btnCheck.Enabled = false;
                btnNewGame.Visible = true;
                SaveRecordToDb();
                MessageBox.Show($"Вы угадали число {targetNumber} за {attempts} попыток!", "Победа", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else if (guess < targetNumber)
            {
                lblHint.Text = "Больше";
                lblHint.ForeColor = Color.Orange;
            }
            else
            {
                lblHint.Text = "Меньше";
                lblHint.ForeColor = Color.Orange;
            }

            txtGuess.Clear();
            txtGuess.Focus();
        }
    }
}