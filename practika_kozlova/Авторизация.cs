using PR32;
using System;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace practika_kozlova
{
    public partial class Авторизация : Form
    {
        private int failedAttempts = 0;
        private bool captchaPassed = false;

        public Авторизация()
        {
            InitializeComponent();
            textBox7.UseSystemPasswordChar = true;
            textBox4.MaxLength = 25;
            textBox7.MaxLength = 25;

            textBox4.KeyPress += Login_KeyPress;
            textBox7.KeyPress += Password_KeyPress;
        }
        private void Login_KeyPress(object sender, KeyPressEventArgs e)
        {
            char c = e.KeyChar;
            if (char.IsControl(c)) return;
            bool isRu = (c >= 'А' && c <= 'я') || c == 'Ё' || c == 'ё';
            bool isEn = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
            bool isDigit = char.IsDigit(c);
            bool isAllowedSpec = c == '_' || c == '.' || c == '-'|| c == '@';
            if (!isRu && !isEn && !isDigit && !isAllowedSpec)
                e.Handled = true;
        }

        private void Password_KeyPress(object sender, KeyPressEventArgs e)
        {
            char c = e.KeyChar;
            if (char.IsControl(c)) return;
            bool isRu = (c >= 'А' && c <= 'я') || c == 'а' || c == 'я';
            bool isEn = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
            bool isDigit = char.IsDigit(c);
            bool isAllowedSpec = c == '_' || c == '.' || c == '-'
                || c=='!' || c == '@'|| c == ':'||c == ';'|| c == ',';
            if (!isRu && !isEn && !isDigit && !isAllowedSpec)
                e.Handled = true;
        }
        // Кнопка "Войти"
        private void button3_Click_1(object sender, EventArgs e)
        {
            string login = textBox4.Text.Trim();
            string password = textBox7.Text.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Пожалуйста, введите логин и пароль", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Если уже была неудачная попытка и капча ещё не пройдена
            if (failedAttempts >= 1 && !captchaPassed)
            {
                if (!ShowCaptchaDialog())
                    return; // пользователь закрыл капчу — прерываем
            }

            // --- РЕЗЕРВНЫЙ ВХОД ВО ВСЕ 3 РОЛИ (работает даже без подключения к БД) ---
            if (login == "admin_res" && password == "admin1234")
            {
                DataBaseHelper.CurrentUserId = 0;
                DataBaseHelper.CurrentUserRole = 1; // Администратор
                DataBaseHelper.CurrentUserFullName = "Резервный Администратор";
                failedAttempts = 0;
                captchaPassed = false;

                MessageBox.Show("Выполнен резервный вход под ролью: Администратор", "Резервный вход",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenFormByRole(1);
                return;
            }
            else if (login == "tovar_res" && password == "tovar1234")
            {
                DataBaseHelper.CurrentUserId = 0;
                DataBaseHelper.CurrentUserRole = 2; // Товаровед
                DataBaseHelper.CurrentUserFullName = "Резервный Товаровед";
                failedAttempts = 0;
                captchaPassed = false;

                MessageBox.Show("Выполнен резервный вход под ролью: Товаровед", "Резервный вход",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenFormByRole(2);
                return;
            }
            else if (login == "prod_res" && password == "prod1234")
            {
                DataBaseHelper.CurrentUserId = 0;
                DataBaseHelper.CurrentUserRole = 3; // Продавец
                DataBaseHelper.CurrentUserFullName = "Резервный Продавец";
                failedAttempts = 0;
                captchaPassed = false;

                MessageBox.Show("Выполнен резервный вход под ролью: Продавец", "Резервный вход",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenFormByRole(3);
                return;
            }
            // -------------------------------------------------------------------------

            // Проверка логина/пароля
            if (DataBaseHelper.AuthenticateUser(login, password))
            {
                failedAttempts = 0;
                captchaPassed = false;

                this.Hide();
                OpenFormByRole(DataBaseHelper.CurrentUserRole);
            }
            else
            {
                failedAttempts++;
                captchaPassed = false;

                MessageBox.Show("Неверный логин или пароль", "Ошибка авторизации",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

                textBox4.Clear();
                textBox7.Clear();
                ShowCaptchaDialog();
            }
        }

        private void OpenFormByRole(int roleId)
        {
            Form nextForm = null;

            switch (roleId)
            {
                case 1:
                    nextForm = new Админ();
                    break;
                case 2:
                    nextForm = new Товаровед();
                    break;
                case 3:
                    nextForm = new Продавец();
                    break;
                default:
                    MessageBox.Show($"Неизвестная роль: {roleId}", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
            }

            nextForm.Show();
            this.Hide();
        }

        private bool ShowCaptchaDialog()
        {
            using (var captchaForm = new Капча())
            {
                var result = captchaForm.ShowDialog(this);
                if (result == DialogResult.OK && captchaForm.IsCaptchaPassed)
                {
                    captchaPassed = true;
                    return true;
                }
                return false;
            }
        }


        // Кнопка "Выход"
        private void button1_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
    }
}