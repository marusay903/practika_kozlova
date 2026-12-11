using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
//Форма Капча
namespace practika_kozlova
{
    public partial class Капча : Form
    {
        private static readonly Dictionary<string, string> CaptchaAnswers =
            new Dictionary<string, string>
        {
            { "captcha1", "A7KM" },
            { "captcha2", "B78Q" },
            { "captcha3", "B5NT" },
            { "captcha4", "P3XQ" },
            { "captcha5", "F4WZ" },
            { "captcha6", "B5Q9" }
        };

        private string currentCaptchaAnswer = null;
        private int blockSecondsLeft = 0;

        public bool IsCaptchaPassed { get; private set; } = false;

        public Капча()
        {
            InitializeComponent();
            ShowCaptcha();

            // На всякий случай привяжем обработчик (если в дизайнере не привязан)
            timer1.Tick -= timerBlock_Tick;   // защита от двойной привязки
            timer1.Tick += timerBlock_Tick;
            timer1.Interval = 1000;
        }

        private void ShowCaptcha()
        {
            var rnd = new Random();
            int index = rnd.Next(CaptchaAnswers.Count);

            string resourceName = null;
            int i = 0;
            foreach (var key in CaptchaAnswers.Keys)
            {
                if (i == index) { resourceName = key; break; }
                i++;
            }

            currentCaptchaAnswer = CaptchaAnswers[resourceName];

            if (pictureBox1.Image != null)
                pictureBox1.Image.Dispose();

            pictureBox1.Image =
                (Image)Properties.Resources.ResourceManager.GetObject(resourceName);
        }
        private void BlockLogin(int seconds)
        {
            blockSecondsLeft = seconds;

            button1.Enabled = false;   // Отправить
            textBox1.Enabled = false;  // поле ввода капчи

            labelBlock.Text = $"Попробуйте снова через {blockSecondsLeft} сек.";
            labelBlock.Visible = true;

            timer1.Start();
        }

        private void timerBlock_Tick(object sender, EventArgs e)
        {
            blockSecondsLeft--;

            if (blockSecondsLeft <= 0)
            {
                timer1.Stop();
                labelBlock.Visible = false;

                button1.Enabled = true;
                textBox1.Enabled = true;

                textBox1.Clear();
                textBox1.Focus();

                ShowCaptcha();   // новая картинка
            }
            else
            {
                labelBlock.Text = $"Попробуйте снова через {blockSecondsLeft} сек.";
            }
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text))
            {
                MessageBox.Show("Введите код с картинки.", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return;
            }

            if (!string.Equals(textBox1.Text.Trim(), currentCaptchaAnswer,
                               StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Капча введена неверно. Попробуйте снова!", "Ошибка!",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);

                // ❗ Блокировка на 10 секунд ЗДЕСЬ, на форме Капчи
                BlockLogin(10);
                return;
            }

            // Верно → закрываем с успехом
            IsCaptchaPassed = true;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}