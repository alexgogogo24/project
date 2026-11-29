using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp1
{
    public class BlockBlastForm : Form
    {
        const int Size = 8;
        const int Cell = 40;
        const int BoardOffset = 20;

        int[,] board = new int[Size, Size];
        int score = 0;
        int bestRecord = 0;
        Random rnd = new Random();
        List<int[,]> hand = new List<int[,]>();
        int selected = -1;
        Point hoverCell = new Point(-1, -1);

        readonly int[][,] Shapes = new int[][,]
        {
            new int[,] { {1} },
            new int[,] { {1,1} },
            new int[,] { {1},{1} },
            new int[,] { {1,1,1} },
            new int[,] { {1},{1},{1} },
            new int[,] { {1,1},{1,1} },
            new int[,] { {1,0},{1,1} },
            new int[,] { {1,1,1},{0,1,0} },
            new int[,] { {1,1,0},{0,1,1} },
        };

        readonly Label scoreLabel;
        readonly Label recordLabel;
        readonly Panel boardPanel;
        readonly Panel handPanel;

        public BlockBlastForm()
        {
            Text = "Блок Бласт";
            BackColor = Color.FromArgb(18, 8, 12);
            ClientSize = new Size(560, 520);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            DoubleBuffered = true;

            scoreLabel = new Label
            {
                ForeColor = Color.FromArgb(255, 205, 60),
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Location = new Point(20, 10),
                AutoSize = true
            };

            recordLabel = new Label
            {
                ForeColor = Color.LightGreen,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Location = new Point(380, 12),
                AutoSize = true
            };

            boardPanel = new Panel
            {
                Location = new Point(BoardOffset, 50),
                Size = new Size(Size * Cell + 1, Size * Cell + 1),
                BackColor = Color.FromArgb(40, 20, 28)
            };
            boardPanel.Paint += BoardPanel_Paint;
            boardPanel.MouseMove += BoardPanel_MouseMove;
            boardPanel.MouseLeave += (s, e) => { hoverCell = new Point(-1, -1); boardPanel.Invalidate(); };
            boardPanel.MouseClick += BoardPanel_MouseClick;

            handPanel = new Panel
            {
                Location = new Point(20, 400),
                Size = new Size(520, 100),
                BackColor = Color.FromArgb(30, 14, 20)
            };
            handPanel.Paint += HandPanel_Paint;
            handPanel.MouseClick += HandPanel_MouseClick;

            Controls.Add(scoreLabel);
            Controls.Add(recordLabel);
            Controls.Add(boardPanel);
            Controls.Add(handPanel);

            LoadRecordFromDb();
            NewHand();
            UpdateScore();
        }

        private void LoadRecordFromDb()
        {
            if (CurrentUser.Id == 0) return;
            try
            {
                string query = "SELECT Record_BB FROM BB WHERE Id_p = @Id_p";
                SqlParameter[] parameters = { new SqlParameter("@Id_p", CurrentUser.Id) };
                var dt = DbHelper.GetData(query, parameters);

                if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                {
                    bestRecord = Convert.ToInt32(dt.Rows[0][0]);
                    recordLabel.Text = $"Рекорд: {bestRecord}";
                }
                else
                {
                    recordLabel.Text = "Рекорд: 0";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки рекорда: " + ex.Message, "Ошибка БД");
            }
        }

        private void SaveRecordToDb()
        {
            if (CurrentUser.Id == 0 || score <= bestRecord) return;
            try
            {
                bool isNew = DbHelper.SaveGameRecord("BB", "Record_BB", CurrentUser.Id, score);
                if (isNew)
                {
                    bestRecord = score;
                    recordLabel.Text = $"Рекорд: {bestRecord}";
                    MessageBox.Show($"Новый рекорд: {score} очков!", "Успех");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения рекорда: " + ex.Message, "Ошибка БД");
            }
        }

        void NewHand()
        {
            hand.Clear();
            for (int i = 0; i < 3; i++)
                hand.Add(Shapes[rnd.Next(Shapes.Length)]);
            selected = -1;
            handPanel.Invalidate();
            if (!AnyFits())
            {
                GameOver();
            }
        }

        bool CanPlace(int[,] shape, int r, int c)
        {
            for (int i = 0; i < shape.GetLength(0); i++)
                for (int j = 0; j < shape.GetLength(1); j++)
                {
                    if (shape[i, j] == 0) continue;
                    int y = r + i, x = c + j;
                    if (y < 0 || y >= Size || x < 0 || x >= Size || board[y, x] != 0)
                        return false;
                }
            return true;
        }

        bool AnyFits()
        {
            foreach (var shape in hand)
                for (int r = 0; r < Size; r++)
                    for (int c = 0; c < Size; c++)
                        if (CanPlace(shape, r, c)) return true;
            return false;
        }

        void Place(int[,] shape, int r, int c)
        {
            int cells = 0;
            for (int i = 0; i < shape.GetLength(0); i++)
                for (int j = 0; j < shape.GetLength(1); j++)
                    if (shape[i, j] == 1)
                    {
                        board[r + i, c + j] = 1;
                        cells++;
                    }
            score += cells;
        }

        int ClearLines()
        {
            var rows = new List<int>();
            var cols = new List<int>();
            for (int i = 0; i < Size; i++)
            {
                bool row = true, col = true;
                for (int j = 0; j < Size; j++)
                {
                    if (board[i, j] == 0) row = false;
                    if (board[j, i] == 0) col = false;
                }
                if (row) rows.Add(i);
                if (col) cols.Add(i);
            }

            int cleared = rows.Count + cols.Count;
            if (cleared == 0) return 0;

            foreach (int r in rows)
                for (int j = 0; j < Size; j++) board[r, j] = 0;
            foreach (int c in cols)
                for (int i = 0; i < Size; i++) board[i, c] = 0;

            score += cleared * 10 * cleared;
            return cleared;
        }

        void UpdateScore()
        {
            scoreLabel.Text = $"Очки: {score}";
        }

        void BoardPanel_MouseMove(object sender, MouseEventArgs e)
        {
            var cell = new Point(e.X / Cell, e.Y / Cell);
            if (cell != hoverCell)
            {
                hoverCell = cell;
                boardPanel.Invalidate();
            }
        }

        void BoardPanel_MouseClick(object sender, MouseEventArgs e)
        {
            if (selected < 0 || selected >= hand.Count) return;
            int c = e.X / Cell, r = e.Y / Cell;
            if (r < 0 || r >= Size || c < 0 || c >= Size) return;

            var shape = hand[selected];
            if (!CanPlace(shape, r, c)) return;

            Place(shape, r, c);
            hand.RemoveAt(selected);
            selected = -1;

            int cleared = ClearLines();
            UpdateScore();
            boardPanel.Invalidate();

            if (hand.Count == 0) NewHand();
            else if (!AnyFits())
            {
                GameOver();
            }
            handPanel.Invalidate();
        }

        void HandPanel_MouseClick(object sender, MouseEventArgs e)
        {
            int slot = e.X / 170;
            if (slot < 0 || slot >= hand.Count) return;
            selected = slot;
            handPanel.Invalidate();
        }

        private void GameOver()
        {
            SaveRecordToDb();

            DialogResult result = MessageBox.Show(
                $"Игра окончена!\nВаш счёт: {score}\n\nХотите сыграть ещё раз?",
                "Блок Бласт",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                RestartGame();
            }
            else
            {
                Close();
            }
        }

        private void RestartGame()
        {
            board = new int[Size, Size];
            score = 0;

            UpdateScore();
            boardPanel.Invalidate();

            NewHand();
        }

        void BoardPanel_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            for (int r = 0; r < Size; r++)
                for (int c = 0; c < Size; c++)
                {
                    Color fill = board[r, c] == 1
                        ? Color.FromArgb(0, 200, 230)
                        : Color.FromArgb(55, 30, 40);

                    if (selected >= 0 && hoverCell.Y >= 0)
                    {
                        var shape = hand[selected];
                        int i = r - hoverCell.Y, j = c - hoverCell.X;
                        if (i >= 0 && j >= 0 && i < shape.GetLength(0) && j < shape.GetLength(1) && shape[i, j] == 1)
                            fill = CanPlace(shape, hoverCell.Y, hoverCell.X)
                                ? Color.FromArgb(120, 255, 160)
                                : Color.FromArgb(255, 90, 90);
                    }

                    using var brush = new SolidBrush(fill);
                    g.FillRectangle(brush, c * Cell + 2, r * Cell + 2, Cell - 4, Cell - 4);
                }
        }

        void HandPanel_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            for (int h = 0; h < hand.Count; h++)
            {
                var shape = hand[h];
                int ox = h * 170 + 20, oy = 20;

                if (h == selected)
                    using (var pen = new Pen(Color.FromArgb(255, 205, 60), 2))
                        g.DrawRectangle(pen, h * 170 + 5, 5, 160, 85);

                for (int i = 0; i < shape.GetLength(0); i++)
                    for (int j = 0; j < shape.GetLength(1); j++)
                        if (shape[i, j] == 1)
                        {
                            using var brush = new SolidBrush(Color.FromArgb(255, 205, 60));
                            g.FillRectangle(brush, ox + j * 25, oy + i * 25, 23, 23);
                        }
            }
        }
    }
}