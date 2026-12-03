using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp1
{
    public class SnakeForm : Form
    {
        private const int CellSize = 22;
        private const int GridWidth = 28;
        private const int GridHeight = 28;
        private const int GameSpeed = 130;

        private Label lblScore;
        private Label lblRecord;
        private Label lblGameOver;
        private Button btnRestart;
        private Button btnBackToMenu;

        private List<Point> snake;
        private Point food;
        private Direction currentDirection;
        private Direction nextDirection;
        private int score;
        private int currentRecord = 0;
        private bool isGameOver;
        private Random rnd = new Random();

        private enum Direction { Up, Down, Left, Right }

        private readonly Color BgColor = Color.FromArgb(18, 8, 12);
        private readonly Color BoardColor = Color.FromArgb(25, 12, 18);
        private readonly Color GridColor = Color.FromArgb(35, 18, 25);
        private readonly Color Gold = Color.FromArgb(255, 205, 60);
        private readonly Color GoldDark = Color.FromArgb(160, 110, 20);
        private readonly Color NeonCyan = Color.FromArgb(0, 200, 230);

        public SnakeForm()
        {
            this.Text = "Игра: Змейка";
            this.ClientSize = new Size(GridWidth * CellSize + 20, GridHeight * CellSize + 90);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;
            this.BackColor = BgColor;
            this.KeyPreview = true;

            InitializeUI();
            InitializeGame();
        }

        private void InitializeUI()
        {
            lblScore = new Label
            {
                Text = "Счет: 0",
                Location = new Point(15, 15),
                AutoSize = true,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Gold
            };

            lblRecord = new Label
            {
                Text = "Рекорд: 0",
                Location = new Point(150, 15),
                AutoSize = true,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.LightGreen
            };

            lblGameOver = new Label
            {
                Text = "ИГРА ОКОНЧЕНА",
                Location = new Point(GridWidth * CellSize / 2 - 80, GridHeight * CellSize / 2 + 20),
                AutoSize = true,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.LightCoral,
                BackColor = Color.FromArgb(150, 18, 8, 12),
                Visible = false
            };

            btnRestart = new Button
            {
                Text = "Начать заново",
                Location = new Point(10, GridHeight * CellSize + 45),
                Size = new Size(150, 35),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(55, 25, 35),
                ForeColor = Gold,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Visible = false,
                Cursor = Cursors.Hand
            };
            btnRestart.FlatAppearance.BorderColor = GoldDark;
            btnRestart.Click += BtnRestart_Click;

            btnBackToMenu = new Button
            {
                Text = "В главное меню",
                Location = new Point(170, GridHeight * CellSize + 45),
                Size = new Size(150, 35),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(55, 25, 35),
                ForeColor = Gold,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Visible = false,
                Cursor = Cursors.Hand
            };
            btnBackToMenu.FlatAppearance.BorderColor = GoldDark;
            btnBackToMenu.Click += BtnBackToMenu_Click;

            this.Controls.Add(lblScore);
            this.Controls.Add(lblRecord);
            this.Controls.Add(lblGameOver);
            this.Controls.Add(btnRestart);
            this.Controls.Add(btnBackToMenu);

            this.Paint += SnakeForm_Paint;
            this.KeyDown += SnakeForm_KeyDown;
        }

        private void InitializeGame()
        {
            snake = new List<Point> { new Point(14, 14), new Point(13, 14), new Point(12, 14) };
            currentDirection = Direction.Right;
            nextDirection = Direction.Right;
            score = 0;
            isGameOver = false;
            lblScore.Text = "Счет: 0";
            lblGameOver.Visible = false;
            btnRestart.Visible = false;
            btnBackToMenu.Visible = false;
            GenerateFood();

            LoadRecordFromDb();
            _ = StartGameLoopAsync();
            this.Focus();
        }

        private void LoadRecordFromDb()
        {
            if (CurrentUser.Id == 0) return;

            try
            {
                string query = "SELECT Record_zmey FROM zmeyka WHERE Id_p = @Id_p";
                SqlParameter[] parameters = { new SqlParameter("@Id_p", CurrentUser.Id) };
                var dt = DbHelper.GetData(query, parameters);

                if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                    currentRecord = Convert.ToInt32(dt.Rows[0][0]);
                else
                    currentRecord = 0;

                lblRecord.Text = $"Рекорд: {currentRecord}";
            }
            catch { }
        }

        private void GenerateFood()
        {
            while (true)
            {
                food = new Point(rnd.Next(0, GridWidth), rnd.Next(0, GridHeight));
                if (!snake.Contains(food)) break;
            }
        }

        private async Task StartGameLoopAsync()
        {
            while (!isGameOver)
            {
                currentDirection = nextDirection;
                Point head = snake[0];
                Point newHead = head;

                switch (currentDirection)
                {
                    case Direction.Up: newHead.Y--; break;
                    case Direction.Down: newHead.Y++; break;
                    case Direction.Left: newHead.X--; break;
                    case Direction.Right: newHead.X++; break;
                }

                if (newHead.X < 0 || newHead.X >= GridWidth || newHead.Y < 0 || newHead.Y >= GridHeight || snake.Contains(newHead))
                {
                    EndGame();
                    break;
                }

                snake.Insert(0, newHead);

                if (newHead == food)
                {
                    score += 10;
                    lblScore.Text = $"Счет: {score}";

                    if (score > currentRecord)
                    {
                        currentRecord = score;
                        lblRecord.Text = $"Рекорд: {currentRecord}";
                    }
                    GenerateFood();
                }
                else
                {
                    snake.RemoveAt(snake.Count - 1);
                }

                this.Invalidate();
                await Task.Delay(GameSpeed);
            }
        }

        private void SnakeForm_KeyDown(object sender, KeyEventArgs e)
        {
            if ((e.KeyCode == Keys.W || e.KeyCode == Keys.Up) && currentDirection != Direction.Down) nextDirection = Direction.Up;
            else if ((e.KeyCode == Keys.S || e.KeyCode == Keys.Down) && currentDirection != Direction.Up) nextDirection = Direction.Down;
            else if ((e.KeyCode == Keys.A || e.KeyCode == Keys.Left) && currentDirection != Direction.Right) nextDirection = Direction.Left;
            else if ((e.KeyCode == Keys.D || e.KeyCode == Keys.Right) && currentDirection != Direction.Left) nextDirection = Direction.Right;
        }

        private void SnakeForm_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int offsetY = 45;

            g.FillRectangle(new SolidBrush(BoardColor), 10, offsetY, GridWidth * CellSize, GridHeight * CellSize);

            using (Pen gridPen = new Pen(GridColor, 1))
            {
                for (int i = 0; i <= GridWidth; i++)
                    g.DrawLine(gridPen, 10 + i * CellSize, offsetY, 10 + i * CellSize, offsetY + GridHeight * CellSize);
                for (int i = 0; i <= GridHeight; i++)
                    g.DrawLine(gridPen, 10, offsetY + i * CellSize, 10 + GridWidth * CellSize, offsetY + i * CellSize);
            }

            using (Brush foodBrush = new SolidBrush(Color.FromArgb(255, 60, 140)))
            {
                g.FillEllipse(foodBrush, 10 + food.X * CellSize + 2, offsetY + food.Y * CellSize + 2, CellSize - 4, CellSize - 4);
            }

            for (int i = 0; i < snake.Count; i++)
            {
                Brush snakeBrush = (i == 0) ? new SolidBrush(Gold) : new SolidBrush(GoldDark);

                if (i == 0)
                {
                    using (Brush glowBrush = new SolidBrush(Color.FromArgb(60, NeonCyan)))
                        g.FillRectangle(glowBrush, 10 + snake[i].X * CellSize - 2, offsetY + snake[i].Y * CellSize - 2, CellSize + 4, CellSize + 4);
                }

                g.FillRectangle(snakeBrush, 10 + snake[i].X * CellSize + 1, offsetY + snake[i].Y * CellSize + 1, CellSize - 2, CellSize - 2);
                snakeBrush.Dispose();
            }
        }

        private void EndGame()
        {
            isGameOver = true;
            lblGameOver.Visible = true;
            btnRestart.Visible = true;
            btnBackToMenu.Visible = true;

            if (CurrentUser.Id > 0)
            {
                try
                {
                    bool isNewRecord = DbHelper.SaveGameRecord("zmeyka", "Record_zmey", CurrentUser.Id, score);
                    if (isNewRecord)
                    {
                        MessageBox.Show($"Новый рекорд сохранен в БД: {score} очков!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при сохранении рекорда: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void BtnRestart_Click(object sender, EventArgs e)
        {
            InitializeGame();
            this.Focus();
        }

        private void BtnBackToMenu_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}