using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WinFormsApp1
{
    public class GuessWordForm : Form
    {
        private const int WordLength = 5;
        private const int MaxAttempts = 6;

        private static readonly string[] Words = new string[]
        {
            "АРБУЗ", "БАНАН", "ВИШНЯ", "ГРУША", "ЗЕБРА",
            "КНИГА", "ЛИМОН", "МЫШКА", "НОСОК", "СЛИВА",
            "ТЫКВА", "ФРУКТ", "ЧАШКА", "ШКОЛА", "ВЕТЕР",
            "ГОРОД", "ДОМИК", "ЗАМОК", "КОШКА", "РУЧКА",
            "ХОЛОД", "ЯГОДА", "АКТЕР", "БИЛЕТ", "ЖИРАФ",
            "КИОСК", "ПАРТА", "СТОЛБ", "КАРТА", "ТОЧКА",
            "МАРКА", "ПЕЧКА", "РЕЧКА", "СВЕЧА", "ТУМАН",
            "ШАПКА", "ЯКОРЬ", "БУКВА", "ВОЛНА", "ГРОЗА",
            "ДОСКА", "ИГРОК", "КАМИН", "ЛОДКА", "МЕТЛА",
            "НОРКА", "ОСИНА", "ПИРОГ", "РАДИО", "САХАР",
            "ТАЙНА", "УЛИЦА", "ФАКЕЛ", "ЦИФРА", "ЧЕРТА",
            "ШИШКА", "ЭКРАН", "ЮРИСТ", "АВТОР", "АГЕНТ",
            "АДРЕС", "АЛЛЕЯ", "АМБАР", "АНГЕЛ", "АРЕНА",
            "АРМИЯ", "АТЛАС", "АФИША", "БАГАЖ", "БАЛЕТ",
            "БАНДА", "БАНКА", "БАРАН", "БАШНЯ", "БЕДРО",
            "БЕРЕГ", "БЕТОН", "БЛОХА", "БОГАЧ", "БОКАЛ",
            "БОМБА", "БОЧКА", "БРАВО", "БРОВЬ", "БРОНЯ",
            "БУЛКА", "БУРАН", "ВАГОН", "ВАЛЕТ", "ВАЛУН",
            "ВАННА", "ВАФЛЯ", "ВЕДРО", "ВЕНИК", "ВЕНОК",
            "ВЕСЛО", "ВЕЧЕР", "ВИЛКА", "ВИРУС", "ВЛАГА",
            "ВОБЛА", "ВОДКА", "ВОЖДЬ", "ВОРОН", "ВЫБОР",
            "ВЫХОД", "ВЫШКА", "ГАЗОН", "ГАЙКА", "ГАЛКА",
            "ГАММА", "ГАРАЖ", "ГЕНИЙ", "ГЕРОЙ", "ГЛАВА",
            "ГЛИНА", "ГЛУБЬ", "ГОЛОС", "ГОНКА", "ГОРКА",
            "ГОРОХ", "ГОСТЬ", "ГРАНЬ", "ГРАФА", "ГРИВА",
            "ГРИПП", "ГРУДЬ", "ГРЯДА", "ГУБКА", "ДАМБА",
            "ДВЕРЬ", "ДЕВИЗ", "ДЖИНН", "ДИВАН", "ДИЕТА",
            "ДНИЩЕ", "ДОБРО", "ДОВОД", "ДОХОД", "ДРАКА",
            "ДРОВА", "ДУПЛО", "ЕГЕРЬ", "ЖИВОТ", "ЖИЗНЬ",
            "ЖИЛЕТ", "ЗАБОР", "ЗАВОД", "ЗАГАР", "ЗАКАТ",
            "ЗАКОН", "ЗАЛОГ", "ЗАПАД", "ЗАПАХ", "ЗАТЕЯ",
            "ЗВЕРЬ", "ЗЕМЛЯ", "ЗНАМЯ", "ИДЕАЛ", "ИКОНА",
            "ИСКРА", "ИСТОК", "КАБАН", "КАЗАН", "КАНАЛ",
            "КАНАТ", "КАПЛЯ", "КАССА", "КАТЕР", "КЕФИР",
            "КИСТЬ", "КЛАСС", "КЛОУН", "КНЯЗЬ", "КОБРА",
            "КОВЕР", "КОЛБА", "КОЛОС", "КОМАР", "КОМОД",
            "КОНЕЦ", "КОПЬЕ", "КОСТЬ", "КОФТА", "КРЕСТ",
            "КРОВЬ", "КРУПА", "КРЫЛО", "КРЫША", "КУБИК",
            "КУКЛА", "КУЛАК", "КУПОЛ", "КУСОК", "КУХНЯ",
            "ЛАВКА", "ЛАМПА", "ЛАПША", "ЛАРЕЦ", "ЛАСКА",
            "ЛЕЙКА", "ЛЕНТА", "ЛИЛИЯ", "ЛИНИЯ", "ЛОЖКА",
            "МАГИЯ", "МАЙКА", "МАНГО", "МАСКА", "МАСЛО",
            "МЕСТО", "МЕСЯЦ", "МЕТРО", "МЕШОК", "МИСКА",
            "МОЛОТ", "МОРОЗ", "МОТОР", "МУЗЕЙ", "НАВЕС", 
            "НАРОД", "НАСОС", "НЕВОД", "НИТКА", "НОЖИК",
            "ОБМАН", "ОБРАЗ", "ОБУВЬ", "ОВРАГ", "ОГОНЬ",
            "ОКЕАН", "ОЛЕНЬ", "ОСЕНЬ", "ОТВЕТ", "ОТДЫХ",
            "ОТРЯД", "ОХОТА", "ПАЛЕЦ", "ПАЛКА", "ПАПКА",
            "ПАСТА", "ПЕНАЛ", "ПЕПЕЛ", "ПЕРЕЦ", "ПЕСНЯ",
            "ПЕСОК", "ПЕТУХ", "ПИТОН", "ПЛАСТ", "ПЛЕМЯ",
            "ПЛЕЧО", "ПЛИТА", "ПОЕЗД", "ПОЖАР", "ПОЗОР",
            "ПОИСК", "ПОКОЙ", "ПОЛЕТ", "ПОЛКА", "ПОЛЮС",
            "ПОРОГ", "ПОРОХ", "ПОСОЛ", "ПОТОК", "ПОХОД",
            "ПОЧТА", "ПРАВО", "ПТИЦА", "ПУДРА", "ПУЛЬТ",
            "ПУНКТ", "ПУРГА", "ПЧЕЛА", "ПЯТКА", "ПЯТНО",
            "РАЗУМ", "РАЙОН", "РЕБУС", "РЕДИС", "РЕЖИМ",
            "РОБОТ", "РОМАН", "РОЯЛЬ", "РУБЛЬ", "РУЖЬЕ",
            "РУКАВ", "РУЛОН", "РУЧЕЙ", "РЫНОК", "САЛАТ",
            "САЛЮТ", "САПОГ", "СВИСТ", "СВЯЗЬ", "СЕДЛО",
            "СЕЗОН", "СЕМЬЯ", "СЕРИЯ", "СИРОП", "СИТЕЦ",
            "СКАЛА", "СКВЕР", "СКЛАД", "СЛАВА", "СЛЕЗА",
            "СЛОВО", "СЛУГА", "СМЕНА", "СМОЛА", "СОВЕТ",
            "СОКОЛ", "СОСНА", "СОСУД", "СПИНА", "СПОРТ",
            "СРЕДА", "ССОРА", "СТАДО", "СТАЛЬ", "СТАРТ",
            "СТВОЛ", "СТЕНА", "СТЕПЬ", "СТИЛЬ", "СТОПА",
            "СТРАХ", "СТРОЙ", "СУМКА", "СУТКИ", "СХЕМА",
            "СЦЕНА", "ТАЙГА", "ТАКСИ", "ТАЛИЯ", "ТАНЕЦ",
            "ТЕАТР", "ТЕКСТ", "ТЕПЛО", "ТЕРЕМ", "ТЕСТО",
            "ТКАНЬ", "ТОВАР", "ТОЛПА", "ТОПОР", "ТРАВА",
            "ТРУБА", "ТУФЛЯ", "УГОЛЬ", "УДАЧА", "УКРОП",
            "УСПЕХ", "ФЕРМА", "ФИЛЬМ", "ФИНИШ", "ФОКУС",
            "ФОРМА", "ХАЛАТ", "ХВОСТ", "ХОЛСТ", "ХОМЯК",
            "ЦЕНТР", "ЧАЙКА", "ЧАСТЬ", "ЧЕРЕП", "ЧЕСТЬ",
            "ЧИСЛО", "ЧУЛОК", "ШАШКА", "ШЕПОТ", "ШКУРА",
            "ШЛЯПА", "ШОССЕ", "ШПАГА", "ШТОРА", "ШТОРМ",
            "ШУТКА", "ЩЕНОК", "ЩЕТКА"
        };

        private Label lblAttempts;
        private Label lblRecord;
        private TextBox txtGuess;
        private Button btnCheck;
        private Button btnNewGame;
        private Panel gridPanel;

        private Random rnd = new Random();
        private string targetWord;
        private int attempts;
        private int bestRecord = 0;
        private List<string> guesses = new List<string>();
        private List<int[]> feedbacks = new List<int[]>();

        public GuessWordForm()
        {
            Text = "Угадай слово";
            BackColor = Color.FromArgb(18, 8, 12);
            ClientSize = new Size(400, 500);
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
            lblAttempts = new Label
            {
                Text = "Попыток: 0",
                ForeColor = Color.LightSkyBlue,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(20, 10),
                AutoSize = true
            };

            lblRecord = new Label
            {
                Text = "Рекорд: нет",
                ForeColor = Color.LightGreen,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(200, 10),
                AutoSize = true
            };

            gridPanel = new Panel
            {
                Location = new Point(20, 40),
                Size = new Size(360, 300),
                BackColor = Color.FromArgb(30, 14, 20)
            };
            gridPanel.Paint += GridPanel_Paint;

            txtGuess = new TextBox
            {
                Location = new Point(20, 360),
                Width = 200,
                Font = new Font("Segoe UI", 12),
                CharacterCasing = CharacterCasing.Upper,
                MaxLength = WordLength
            };

            btnCheck = new Button
            {
                Text = "Проверить",
                Location = new Point(240, 358),
                Size = new Size(120, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(55, 25, 35),
                ForeColor = Color.FromArgb(255, 205, 60),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCheck.FlatAppearance.BorderColor = Color.FromArgb(160, 110, 20);
            btnCheck.Click += BtnCheck_Click;

            btnNewGame = new Button
            {
                Text = "Новая игра",
                Location = new Point(140, 410),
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

            Controls.Add(lblAttempts);
            Controls.Add(lblRecord);
            Controls.Add(gridPanel);
            Controls.Add(txtGuess);
            Controls.Add(btnCheck);
            Controls.Add(btnNewGame);
        }

        private void LoadRecordFromDb()
        {
            if (CurrentUser.Id == 0) return;
            try
            {
                string query = "SELECT Record_Y_S FROM ygaday_slovo WHERE Id_p = @Id_p";
                SqliteParameter[] parameters = { new SqliteParameter("@Id_p", CurrentUser.Id) };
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
                if (DbHelper.SaveMinRecord("ygaday_slovo", "Record_Y_S", CurrentUser.Id, attempts))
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
            targetWord = Words[rnd.Next(Words.Length)];
            attempts = 0;
            guesses.Clear();
            feedbacks.Clear();
            lblAttempts.Text = "Попыток: 0";
            txtGuess.Text = "";
            txtGuess.Enabled = true;
            btnCheck.Enabled = true;
            btnNewGame.Visible = false;
            gridPanel.Invalidate();
            txtGuess.Focus();
        }

        private void BtnCheck_Click(object sender, EventArgs e)
        {
            string guess = txtGuess.Text.Trim().ToUpper();
            if (guess.Length != WordLength)
            {
                MessageBox.Show($"Слово должно состоять из {WordLength} букв!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!Words.Contains(guess))
            {
                MessageBox.Show("Такого слова нет в словаре. Попробуйте другое.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            attempts++;
            lblAttempts.Text = $"Попыток: {attempts}";

            int[] fb = new int[WordLength];
            bool[] targetUsed = new bool[WordLength];
            bool[] guessUsed = new bool[WordLength];

            for (int i = 0; i < WordLength; i++)
            {
                if (guess[i] == targetWord[i])
                {
                    fb[i] = 2;
                    targetUsed[i] = true;
                    guessUsed[i] = true;
                }
            }
            for (int i = 0; i < WordLength; i++)
            {
                if (guessUsed[i]) continue;
                for (int j = 0; j < WordLength; j++)
                {
                    if (!targetUsed[j] && guess[i] == targetWord[j])
                    {
                        fb[i] = 1;
                        targetUsed[j] = true;
                        break;
                    }
                }
            }

            guesses.Add(guess);
            feedbacks.Add(fb);
            gridPanel.Invalidate();

            if (guess == targetWord)
            {
                txtGuess.Enabled = false;
                btnCheck.Enabled = false;
                btnNewGame.Visible = true;
                SaveRecordToDb();
                MessageBox.Show($"Вы угадали слово {targetWord} за {attempts} попыток!", "Победа", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else if (attempts >= MaxAttempts)
            {
                txtGuess.Enabled = false;
                btnCheck.Enabled = false;
                btnNewGame.Visible = true;
                MessageBox.Show($"Вы не угадали. Загаданное слово: {targetWord}", "Поражение", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            txtGuess.Clear();
            txtGuess.Focus();
        }

        private void GridPanel_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int cellSize = 50;
            int offsetX = (gridPanel.Width - WordLength * cellSize) / 2;
            int offsetY = 10;

            for (int row = 0; row < MaxAttempts; row++)
            {
                for (int col = 0; col < WordLength; col++)
                {
                    int x = offsetX + col * cellSize;
                    int y = offsetY + row * cellSize;
                    Rectangle rect = new Rectangle(x, y, cellSize - 4, cellSize - 4);

                    Color fill = Color.FromArgb(40, 20, 28);
                    Color border = Color.FromArgb(80, 40, 50);

                    if (row < guesses.Count)
                    {
                        int fb = feedbacks[row][col];
                        if (fb == 2) fill = Color.FromArgb(0, 200, 80);
                        else if (fb == 1) fill = Color.FromArgb(220, 200, 0);
                        else fill = Color.FromArgb(80, 80, 80);
                        border = fill;
                    }

                    using (var brush = new SolidBrush(fill))
                        g.FillRectangle(brush, rect);
                    using (var pen = new Pen(border, 2))
                        g.DrawRectangle(pen, rect);

                    if (row < guesses.Count)
                    {
                        string letter = guesses[row][col].ToString();
                        using (var font = new Font("Segoe UI", 18, FontStyle.Bold))
                        using (var brush = new SolidBrush(Color.White))
                        {
                            var size = g.MeasureString(letter, font);
                            g.DrawString(letter, font, brush, x + (cellSize - size.Width) / 2, y + (cellSize - size.Height) / 2);
                        }
                    }
                }
            }
        }
    }
}