using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp1
{
    public class CheckersForm : Form
    {
        private const int N = 8, CellSize = 60;
        private int[,] board = new int[N, N];
        private int selectedR = -1, selectedC = -1;
        private int bestRecordTime = 0;
        private int elapsedSeconds = 0;
        private bool isPlayerTurn = true;
        private Random rnd = new Random();

        private System.Windows.Forms.Timer gameTimer;
        private Label lblInfo;

        public CheckersForm()
        {
            Text = "Шашки (Против ИИ)";
            BackColor = Color.FromArgb(18, 8, 12);
            ClientSize = new Size(N * CellSize + 40, N * CellSize + 80);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            DoubleBuffered = true;

            lblInfo = new Label { ForeColor = Color.FromArgb(255, 205, 60), Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(20, N * CellSize + 10), AutoSize = true };
            Controls.Add(lblInfo);

            gameTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            gameTimer.Tick += (s, e) => { elapsedSeconds++; UpdateInfo(); };

            LoadRecordFromDb();
            StartGame();
        }

        private void StartGame()
        {
            board = new int[N, N];
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < N; c++)
                    if ((r + c) % 2 != 0) board[r, c] = -1;

            for (int r = 5; r < 8; r++)
                for (int c = 0; c < N; c++)
                    if ((r + c) % 2 != 0) board[r, c] = 1;

            isPlayerTurn = true;
            selectedR = selectedC = -1;
            elapsedSeconds = 0;
            gameTimer.Start();
            UpdateInfo();
            Invalidate();
        }

        private void LoadRecordFromDb()
        {
            if (CurrentUser.Id == 0) return;
            try
            {
                var dt = DbHelper.GetData("SELECT Record_HAH FROM shashki WHERE Id_p = @Id_p", new SqlParameter("@Id_p", CurrentUser.Id));
                if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                    bestRecordTime = Convert.ToInt32(dt.Rows[0][0]);
            }
            catch { }
        }

        private void SaveWinToDb()
        {
            gameTimer.Stop();
            if (CurrentUser.Id == 0) return;

            if (bestRecordTime == 0 || elapsedSeconds < bestRecordTime)
            {
                try
                {
                    string query = @"
                        IF EXISTS (SELECT 1 FROM shashki WHERE Id_p = @playerId)
                        BEGIN
                            UPDATE shashki 
                            SET Record_HAH = @newRecord 
                            WHERE Id_p = @playerId AND (Record_HAH > @newRecord OR Record_HAH = 0 OR Record_HAH IS NULL)
                        END
                        ELSE
                        BEGIN
                            INSERT INTO shashki (Id_p, Record_HAH) VALUES (@playerId, @newRecord)
                        END";

                    SqlParameter[] parameters = {
                        new SqlParameter("@playerId", CurrentUser.Id),
                        new SqlParameter("@newRecord", elapsedSeconds)
                    };

                    DbHelper.Execute(query, parameters);
                    bestRecordTime = elapsedSeconds;
                    MessageBox.Show($"Новый рекорд! Победа за {elapsedSeconds} сек.", "Успех");
                }
                catch (Exception ex) { MessageBox.Show("Ошибка сохранения: " + ex.Message); }
            }
            UpdateInfo();
        }

        private void UpdateInfo()
        {
            string recordStr = bestRecordTime > 0 ? $"{bestRecordTime} сек." : "нет";
            lblInfo.Text = $"Время: {elapsedSeconds} сек. | Рекорд: {recordStr} | {(isPlayerTurn ? "Ваш ход" : "Ход ИИ...")}";
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (!isPlayerTurn || !gameTimer.Enabled) return;

            int c = e.X / CellSize;
            int r = e.Y / CellSize;
            if (r < 0 || r >= N || c < 0 || c >= N) return;

            if (selectedR == -1)
            {
                if (board[r, c] == 1 || board[r, c] == 2) { selectedR = r; selectedC = c; Invalidate(); }
            }
            else
            {
                if (IsValidMove(selectedR, selectedC, r, c))
                {
                    MakeMove(selectedR, selectedC, r, c);
                    selectedR = selectedC = -1;
                    isPlayerTurn = false;
                    UpdateInfo();
                    Invalidate();

                    if (!HasAnyMoves(1, 2)) { MessageBox.Show("Вы победили!"); SaveWinToDb(); StartGame(); return; }

                    System.Windows.Forms.Timer aiTimer = new System.Windows.Forms.Timer { Interval = 500 };
                    aiTimer.Tick += (s, ev) => { aiTimer.Stop(); MakeAIMove(); };
                    aiTimer.Start();
                }
                else
                {
                    if (board[r, c] == 1 || board[r, c] == 2) { selectedR = r; selectedC = c; Invalidate(); }
                }
            }
        }

        private bool IsValidMove(int r1, int c1, int r2, int c2)
        {
            if (r2 < 0 || r2 >= N || c2 < 0 || c2 >= N || board[r2, c2] != 0) return false;
            int piece = board[r1, c1];
            if (piece == 0) return false;

            int dr = r2 - r1, dc = c2 - c1;
            int absR = Math.Abs(dr), absC = Math.Abs(dc);

            if (absR != absC) return false;

            bool isKing = Math.Abs(piece) == 2;

            if (!isKing)
            {
                if (absR == 1)
                {
                    if (piece == 1 && dr == -1) return true;
                    if (piece == -1 && dr == 1) return true;
                }
                else if (absR == 2)
                {
                    int midR = (r1 + r2) / 2, midC = (c1 + c2) / 2;
                    int midPiece = board[midR, midC];
                    if (piece > 0 && midPiece < 0) return true;
                    if (piece < 0 && midPiece > 0) return true;
                }
            }
            else
            {
                int stepR = Math.Sign(dr), stepC = Math.Sign(dc);
                int curR = r1 + stepR, curC = c1 + stepC;
                int enemiesFound = 0;

                while (curR != r2 && curC != c2)
                {
                    if (board[curR, curC] != 0)
                    {
                        if (Math.Sign(board[curR, curC]) == Math.Sign(piece)) return false;
                        enemiesFound++;
                        if (enemiesFound > 1) return false;
                    }
                    curR += stepR; curC += stepC;
                }

                return true;
            }
            return false;
        }

        private void MakeMove(int r1, int c1, int r2, int c2)
        {
            int piece = board[r1, c1];
            board[r1, c1] = 0;

            int stepR = Math.Sign(r2 - r1), stepC = Math.Sign(c2 - c1);
            int curR = r1 + stepR, curC = c1 + stepC;
            while (curR != r2 && curC != c2)
            {
                if (board[curR, curC] != 0) board[curR, curC] = 0;
                curR += stepR; curC += stepC;
            }

            if (piece == 1 && r2 == 0) piece = 2;
            if (piece == -1 && r2 == 7) piece = -2;

            board[r2, c2] = piece;
        }

        private void MakeAIMove()
        {
            var moves = new List<(int r1, int c1, int r2, int c2, int score)>();
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                    if (board[r, c] < 0)
                    {
                        for (int tr = 0; tr < N; tr++)
                            for (int tc = 0; tc < N; tc++)
                                if (IsValidMove(r, c, tr, tc))
                                {
                                    int score = Math.Abs(tr - r) >= 2 ? 10 : 1;
                                    if (Math.Abs(board[r, c]) == 2) score += 2;
                                    moves.Add((r, c, tr, tc, score));
                                }
                    }

            if (moves.Count > 0)
            {
                var bestMoves = moves.OrderByDescending(m => m.score).ToList();
                var best = bestMoves[rnd.Next(Math.Min(3, bestMoves.Count))];
                MakeMove(best.r1, best.c1, best.r2, best.c2);
            }

            isPlayerTurn = true;
            UpdateInfo();
            Invalidate();

            if (!HasAnyMoves(1, 2)) { MessageBox.Show("ИИ победил!"); gameTimer.Stop(); StartGame(); }
            else if (!HasAnyMoves(-1, -2)) { MessageBox.Show("Вы победили!"); SaveWinToDb(); StartGame(); }
        }

        private bool HasAnyMoves(int p1, int p2)
        {
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                    if (board[r, c] == p1 || board[r, c] == p2)
                        for (int tr = 0; tr < N; tr++)
                            for (int tc = 0; tc < N; tc++)
                                if (IsValidMove(r, c, tr, tc)) return true;
            return false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            for (int r = 0; r < N; r++)
            {
                for (int c = 0; c < N; c++)
                {
                    Color bg = (r + c) % 2 == 0 ? Color.FromArgb(240, 220, 180) : Color.FromArgb(100, 60, 40);
                    using (var b = new SolidBrush(bg)) g.FillRectangle(b, c * CellSize, r * CellSize, CellSize, CellSize);

                    if (selectedR == r && selectedC == c)
                        using (var p = new Pen(Color.Yellow, 4)) g.DrawRectangle(p, c * CellSize + 2, r * CellSize + 2, CellSize - 4, CellSize - 4);

                    if (board[r, c] != 0)
                    {
                        bool isWhite = board[r, c] > 0;
                        bool isKing = Math.Abs(board[r, c]) == 2;
                        Color pieceColor = isWhite ? Color.White : Color.FromArgb(30, 30, 30);

                        g.FillEllipse(new SolidBrush(pieceColor), c * CellSize + 8, r * CellSize + 8, CellSize - 16, CellSize - 16);
                        g.DrawEllipse(new Pen(Color.Gold, 3), c * CellSize + 8, r * CellSize + 8, CellSize - 16, CellSize - 16);

                        if (isKing) g.DrawString("K", new Font("Arial", 20, FontStyle.Bold), Brushes.Gold, c * CellSize + 20, r * CellSize + 16);
                    }
                }
            }
        }
    }
}