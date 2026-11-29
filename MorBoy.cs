using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp1
{
    public class MorBoy : Form
    {
        const int N = 10;
        const int Cell = 30;
        const int Gap = 40;
        const int Width = Cell * N * 2 + Gap * 3;
        const int Height = Cell * N + 130;

        int[,] playerField = new int[N, N];
        int[,] enemyField = new int[N, N];
        int[,] enemyShots = new int[N, N];
        int[,] playerShots = new int[N, N];

        readonly int[] shipSizes = { 4, 3, 3, 2, 2, 2, 1, 1, 1, 1 };
        Random rnd = new Random();
        bool playerTurn = true;
        bool gameOver = false;

        int moveCount = 0;
        int bestRecord = 0;

        readonly Label statusLabel;
        readonly Label moveLabel;
        readonly Label recordLabel;
        readonly Panel enemyPanel;
        readonly Panel playerPanel;
        readonly Button restartBtn;
        Queue<Point> targetQueue = new Queue<Point>();

        public MorBoy()
        {
            Text = "Морской бой";
            BackColor = Color.FromArgb(18, 8, 12);
            ClientSize = new Size(Width, Height);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            DoubleBuffered = true;

            moveLabel = new Label
            {
                ForeColor = Color.LightSkyBlue,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(Gap, 10),
                Size = new Size(130, 30),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Ходы: 0"
            };

            recordLabel = new Label
            {
                ForeColor = Color.LightGreen,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(Width - 190, 10),
                Size = new Size(170, 30),
                TextAlign = ContentAlignment.MiddleRight,
                Text = "Рекорд: нет"
            };

            statusLabel = new Label
            {
                ForeColor = Color.FromArgb(255, 205, 60),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(180, 10),
                Size = new Size(350, 30),
                TextAlign = ContentAlignment.MiddleCenter
            };

            enemyPanel = new Panel
            {
                Location = new Point(Gap, 50),
                Size = new Size(Cell * N + 1, Cell * N + 1),
                BackColor = Color.FromArgb(40, 20, 28)
            };
            enemyPanel.Paint += (s, e) => DrawField(e.Graphics, enemyField, enemyShots, true);
            enemyPanel.MouseClick += EnemyPanel_MouseClick;

            playerPanel = new Panel
            {
                Location = new Point(Gap * 2 + Cell * N, 50),
                Size = new Size(Cell * N + 1, Cell * N + 1),
                BackColor = Color.FromArgb(40, 20, 28)
            };
            playerPanel.Paint += (s, e) => DrawField(e.Graphics, playerField, playerShots, false);

            restartBtn = new Button
            {
                Text = "Новая игра",
                Location = new Point((ClientSize.Width - 160) / 2, Cell * N + 65),
                Size = new Size(160, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(55, 25, 35),
                ForeColor = Color.FromArgb(255, 205, 60),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            restartBtn.FlatAppearance.BorderColor = Color.FromArgb(160, 110, 20);
            restartBtn.Click += (s, e) => NewGame();

            Controls.Add(statusLabel);
            Controls.Add(moveLabel);
            Controls.Add(recordLabel);
            Controls.Add(enemyPanel);
            Controls.Add(playerPanel);
            Controls.Add(restartBtn);

            LoadRecordFromDb();
            NewGame();
        }

        private void LoadRecordFromDb()
        {
            if (CurrentUser.Id == 0) return;
            try
            {
                string query = "SELECT Record_Mboy FROM Mboy WHERE Id_p = @Id_p";
                SqlParameter[] parameters = { new SqlParameter("@Id_p", CurrentUser.Id) };
                var dt = DbHelper.GetData(query, parameters);

                if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                {
                    bestRecord = Convert.ToInt32(dt.Rows[0][0]);
                    if (bestRecord > 0)
                        recordLabel.Text = $"Рекорд: {bestRecord} ходов";
                    else
                        recordLabel.Text = "Рекорд: нет";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке рекорда: " + ex.Message, "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveRecordToDb()
        {
            if (CurrentUser.Id == 0) return;

            if (bestRecord > 0 && moveCount >= bestRecord) return;

            try
            {
                string query = @"
                    IF EXISTS (SELECT 1 FROM Mboy WHERE Id_p = @playerId)
                    BEGIN
                        UPDATE Mboy 
                        SET Record_Mboy = @newRecord 
                        WHERE Id_p = @playerId AND (Record_Mboy > @newRecord OR Record_Mboy = 0 OR Record_Mboy IS NULL)
                    END
                    ELSE
                    BEGIN
                        INSERT INTO Mboy (Id_p, Record_Mboy) VALUES (@playerId, @newRecord)
                    END";

                SqlParameter[] parameters = {
                    new SqlParameter("@playerId", CurrentUser.Id),
                    new SqlParameter("@newRecord", moveCount)
                };

                int rows = DbHelper.Execute(query, parameters);
                if (rows > 0)
                {
                    bestRecord = moveCount;
                    recordLabel.Text = $"Рекорд: {bestRecord} ходов";
                    MessageBox.Show($"Новый рекорд! Флот уничтожен за {moveCount} ходов.", "Рекорд", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения рекорда: " + ex.Message);
            }
        }

        void NewGame()
        {
            playerField = new int[N, N];
            enemyField = new int[N, N];
            enemyShots = new int[N, N];
            playerShots = new int[N, N];
            targetQueue.Clear();
            playerTurn = true;
            gameOver = false;

            moveCount = 0;
            moveLabel.Text = "Ходы: 0";

            PlaceShipsRandomly(playerField);
            PlaceShipsRandomly(enemyField);

            SetStatus("Твой ход! Кликни по полю противника.");
            enemyPanel.Invalidate();
            playerPanel.Invalidate();
        }

        void PlaceShipsRandomly(int[,] field)
        {
            foreach (int size in shipSizes)
            {
                bool placed = false;
                while (!placed)
                {
                    bool horizontal = rnd.Next(2) == 0;
                    int r = rnd.Next(N);
                    int c = rnd.Next(N);

                    int dr = horizontal ? 0 : 1;
                    int dc = horizontal ? 1 : 0;

                    if (CanPlaceShip(field, r, c, dr, dc, size))
                    {
                        for (int k = 0; k < size; k++)
                            field[r + dr * k, c + dc * k] = 1;
                        placed = true;
                    }
                }
            }
        }

        bool CanPlaceShip(int[,] field, int r, int c, int dr, int dc, int size)
        {
            int endR = r + dr * (size - 1);
            int endC = c + dc * (size - 1);
            if (endR >= N || endC >= N) return false;

            for (int k = 0; k < size; k++)
            {
                int y = r + dr * k, x = c + dc * k;
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                    {
                        int ny = y + i, nx = x + j;
                        if (ny >= 0 && ny < N && nx >= 0 && nx < N && field[ny, nx] == 1)
                            return false;
                    }
            }
            return true;
        }

        void EnemyPanel_MouseClick(object sender, MouseEventArgs e)
        {
            if (!playerTurn || gameOver) return;

            int r = e.Y / Cell, c = e.X / Cell;
            if (r < 0 || r >= N || c < 0 || c >= N) return;
            if (enemyShots[r, c] != 0) return;

            moveCount++;
            moveLabel.Text = $"Ходы: {moveCount}";

            if (enemyField[r, c] == 1)
            {
                enemyShots[r, c] = 3;
                enemyPanel.Invalidate();
                if (IsFleetSunk(enemyField, enemyShots))
                {
                    EndGame(true);
                    return;
                }
                SetStatus("Попадание! Стреляй ещё.");
                return;
            }

            enemyShots[r, c] = 2;
            enemyPanel.Invalidate();
            playerTurn = false;
            SetStatus("Промах. Ход противника...");

            EnemyTurn();
        }

        void EnemyTurn()
        {
            while (!gameOver)
            {
                Point target = ChooseEnemyTarget();
                int r = target.Y, c = target.X;

                if (playerField[r, c] == 1)
                {
                    playerShots[r, c] = 3;
                    playerPanel.Invalidate();

                    foreach (var p in Neighbors(r, c))
                        if (playerShots[p.Y, p.X] == 0)
                            targetQueue.Enqueue(p);

                    if (IsFleetSunk(playerField, playerShots))
                    {
                        EndGame(false);
                        return;
                    }
                    SetStatus("Противник попал! Он ходит снова...");
                }
                else
                {
                    playerShots[r, c] = 2;
                    playerPanel.Invalidate();
                    playerTurn = true;
                    SetStatus("Ход противника окончен. Твой ход!");
                    return;
                }
            }
        }

        Point ChooseEnemyTarget()
        {
            while (targetQueue.Count > 0)
            {
                var p = targetQueue.Dequeue();
                if (playerShots[p.Y, p.X] == 0)
                    return p;
            }

            var free = new List<Point>();
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                    if (playerShots[r, c] == 0)
                        free.Add(new Point(c, r));

            return free[rnd.Next(free.Count)];
        }

        IEnumerable<Point> Neighbors(int r, int c)
        {
            int[][] d = { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { 0, 1 } };
            foreach (var dd in d)
            {
                int nr = r + dd[0], nc = c + dd[1];
                if (nr >= 0 && nr < N && nc >= 0 && nc < N)
                    yield return new Point(nc, nr);
            }
        }

        bool IsFleetSunk(int[,] field, int[,] shots)
        {
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                    if (field[r, c] == 1 && shots[r, c] != 3)
                        return false;
            return true;
        }

        void EndGame(bool playerWon)
        {
            gameOver = true;
            playerTurn = false;
            enemyPanel.Invalidate();
            playerPanel.Invalidate();
            SetStatus(playerWon ? " Ты победил!" : " Противник победил");

            if (playerWon)
                SaveRecordToDb();

            MessageBox.Show(playerWon ? $"Ты потопил весь флот противника за {moveCount} ходов!" : "Твой флот потоплен.", "Морской бой");
        }

        void SetStatus(string text) => statusLabel.Text = text;

        void DrawField(Graphics g, int[,] field, int[,] shots, bool hideShips)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                {
                    int x = c * Cell + 1, y = r * Cell + 1;
                    Color fill;

                    if (shots[r, c] == 3)
                        fill = Color.FromArgb(220, 60, 60);
                    else if (shots[r, c] == 2)
                        fill = Color.FromArgb(120, 140, 170);
                    else if (!hideShips && field[r, c] == 1)
                        fill = Color.FromArgb(255, 205, 60);
                    else
                        fill = Color.FromArgb(20, 60, 110);

                    using (var brush = new SolidBrush(fill))
                        g.FillRectangle(brush, x + 1, y + 1, Cell - 2, Cell - 2);

                    if (shots[r, c] == 2)
                        using (var dot = new SolidBrush(Color.White))
                            g.FillEllipse(dot, x + Cell / 2 - 3, y + Cell / 2 - 3, 6, 6);
                    if (shots[r, c] == 3)
                        using (var pen = new Pen(Color.White, 2))
                        {
                            g.DrawLine(pen, x + 6, y + 6, x + Cell - 6, y + Cell - 6);
                            g.DrawLine(pen, x + Cell - 6, y + 6, x + 6, y + Cell - 6);
                        }
                }
        }
    }
}