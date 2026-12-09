using MySql.Data.MySqlClient;
using PR32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace practika_kozlova
{
    public partial class Пользователи : Form
    {
        private int selectedId = 0;
        private const int PageSize = 15;
        private int currentPage = 1;
        private int totalPages = 1;
        private DataTable allData;
        private bool isLoading = false;
        public Пользователи()
        {
            InitializeComponent();
            textBox7.UseSystemPasswordChar = true;
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            textBox1.TextChanged += CapitalizeWords_TextChanged;
            textBox7.UseSystemPasswordChar = true;
            textBox1.MaxLength = 60;
            textBox4.MaxLength = 25;
            textBox7.MaxLength = 25;

            textBox1.KeyPress += Fio_KeyPress;
            textBox4.KeyPress += Login_KeyPress;
            textBox7.KeyPress += Password_KeyPress;
            textBox2.MaxLength = 12; // Ограничение согласно БД varchar(12)
            textBox2.KeyPress += Phone_KeyPress;
            this.Shown += (s, e) =>
            {
                isLoading = true;
                dataGridView1.ClearSelection();
                dataGridView1.CurrentCell = null;
                ClearFormFields();
                isLoading = false;
            };

            ClearFormFields();
        }
        private void Phone_KeyPress(object sender, KeyPressEventArgs e)
        {
            char c = e.KeyChar;
            if (char.IsControl(c)) return;
            // Разрешаем цифры и '+' только в самом начале
            if (!char.IsDigit(c) && !(c == '+' && textBox2.SelectionStart == 0 && !textBox2.Text.Contains('+')))
                e.Handled = true;
        }
        private void Fio_KeyPress(object sender, KeyPressEventArgs e)
        {
            char c = e.KeyChar;
            if (char.IsControl(c)) return;
            bool isRu = (c >= 'А' && c <= 'я') || c == 'Ё' || c == 'ё';
            if (!isRu && c != ' ' && c != '-')
                e.Handled = true;
        }

        private void Login_KeyPress(object sender, KeyPressEventArgs e)
        {
            char c = e.KeyChar;
            if (char.IsControl(c)) return;
            bool isRu = (c >= 'А' && c <= 'я') || c == 'Ё' || c == 'ё';
            bool isEn = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
            if (!isRu && !isEn && !char.IsDigit(c) && c != '_' && c != '.' && c != '-')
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
                || c == '!' || c == '@' || c == ':' || c == ';' || c == ',';
            if (!isRu && !isEn && !isDigit && !isAllowedSpec)
                e.Handled = true;
        }
        private void ClearFormFields()
        {
            textBox1.Clear();
            textBox4.Clear();
            textBox2.Clear();
            textBox7.Clear();
            comboBox1.SelectedIndex = -1;
            comboBox1.Text = "";
            selectedId = 0;
        }

        private void CapitalizeWords_TextChanged(object sender, EventArgs e)
        {
            var tb = (TextBox)sender;
            if (string.IsNullOrEmpty(tb.Text)) return;

            int selectionStart = tb.SelectionStart;
            char[] chars = tb.Text.ToCharArray();

            for (int i = 0; i < chars.Length; i++)
            {
                // Первая буква в строке или первая буква после пробела/дефиса делается заглавной
                if (i == 0 || chars[i - 1] == ' ' || chars[i - 1] == '-')
                {
                    if (char.IsLower(chars[i]))
                        chars[i] = char.ToUpper(chars[i]);
                }
            }

            string updated = new string(chars);
            if (tb.Text != updated)
            {
                tb.Text = updated;
                tb.SelectionStart = selectionStart;
            }
        }
        private void Пользователи_Load(object sender, EventArgs e)
        {
            isLoading = true;
            LoadRoles();
            LoadData();
            dataGridView1.ClearSelection();
            dataGridView1.CurrentCell = null;
            ClearFormFields();
            isLoading = false;
        }
        private void LoadData()
        {
            isLoading = true;
            string q = @"SELECT u.users_id AS `ID`, 
                                u.users_fio AS `ФИО`,
                                u.users_phone AS `Телефон`, 
                                u.users_login AS `Логин`,
                                u.users_password AS `Пароль`,
                                r.role_name AS `Роль`
                         FROM users u
                         LEFT JOIN role r ON u.users_role_id = r.role_id
                         ORDER BY u.users_id";

            allData = DataBaseHelper.GetTable(q);
            totalPages = Math.Max(1, (int)Math.Ceiling(allData.Rows.Count / (double)PageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            RenderPage();
            isLoading = false;
            ClearFormFields();
        }
        private string MaskPassword(string password)
        {
            if (string.IsNullOrEmpty(password)) return "";
            return new string('*', password.Length);
        }
        // Маскировка большей части ФИО (оставляем только фамилию и инициалы со звёздочками)
        private string MaskFio(string fio)
        {
            if (string.IsNullOrWhiteSpace(fio)) return "";

            string[] parts = fio.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
            {
                string p = parts[0];
                return p.Length <= 2 ? new string('*', p.Length) : p.Substring(0, 2) + new string('*', p.Length - 2);
            }

            string surname = parts[0];
            string maskedSurname = surname.Length > 3
                ? surname.Substring(0, 3) + new string('*', surname.Length - 3)
                : surname;

            string maskedRest = string.Join(" ", parts.Skip(1).Select(p =>
                p.Length > 1 ? p[0] + new string('*', p.Length - 1) : "*"));

            return $"{maskedSurname} {maskedRest}";
        }
        private const string PasswordPlaceholder = "********";
        private void RenderPage()
        {
            dataGridView1.Rows.Clear();
            if (dataGridView1.Columns.Count == 0)
            {
                foreach (DataColumn col in allData.Columns)
                    dataGridView1.Columns.Add(col.ColumnName, col.ColumnName);
            }

            if (dataGridView1.Columns["ID"] != null)
                dataGridView1.Columns["ID"].Visible = false;

            int start = (currentPage - 1) * PageSize;
            int end = Math.Min(start + PageSize, allData.Rows.Count);
            for (int i = start; i < end; i++)
            {
                var row = allData.Rows[i];
                object[] vals = new object[allData.Columns.Count];
                for (int c = 0; c < allData.Columns.Count; c++)
                {
                    string colName = allData.Columns[c].ColumnName;
                    string rawValue = row[c]?.ToString() ?? "";

                    if (colName == "Пароль")
                        vals[c] = PasswordPlaceholder; // В таблице всегда показываем 8 звёздочек вместо хэша
                    else if (colName == "ФИО")
                        vals[c] = MaskFio(rawValue);
                    else
                        vals[c] = row[c];
                }
                dataGridView1.Rows.Add(vals);
            }
            dataGridView1.ClearSelection();
            labelPageInfo.Text = $"Стр. {currentPage} из {totalPages}";
            btnPrevPage.Enabled = (currentPage > 1);
            btnNextPage.Enabled = (currentPage < totalPages);
        }
        private void LoadRoles()
        {
            comboBox1.DataSource = DataBaseHelper.GetTable("SELECT role_id, role_name FROM role");
            comboBox1.DisplayMember = "role_name";
            comboBox1.ValueMember = "role_id";
        }
        private void button1_Click(object sender, EventArgs e)
        {
            // Проверка на пустоту
            if (string.IsNullOrWhiteSpace(textBox1.Text) ||
                string.IsNullOrWhiteSpace(textBox2.Text) || // <-- Добавить
                string.IsNullOrWhiteSpace(textBox4.Text) ||
                string.IsNullOrWhiteSpace(textBox7.Text) ||
                comboBox1.SelectedValue == null)
            {
                MessageBox.Show("Заполните все поля и выберите роль!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Проверка формата (например, минимум 11 символов: 89001112233 или +79001112233)
            string phone = textBox2.Text.Trim();
            if (phone.Length < 11 || phone.Length > 12)
            {
                MessageBox.Show("Введите корректный номер телефона (11–12 символов, например +79001112233)!",
                    "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (textBox1.Text.Trim().Length < 5)
            {
                MessageBox.Show("Поле «ФИО» должно содержать минимум 5 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (textBox4.Text.Trim().Length < 4 || textBox4.Text.Trim().Length > 25)
            {
                MessageBox.Show("Поле «Логин» должно содержать от 4 до 25 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (textBox7.Text.Trim() == PasswordPlaceholder || textBox7.Text.Trim().Length < 8 || textBox7.Text.Trim().Length > 25)
            {
                MessageBox.Show("Поле «Пароль» должно содержать от 8 до 25 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string checkLogin = textBox4.Text.Trim();
            var duplicateCheck = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM users WHERE users_login = @login",
                new MySqlParameter("@login", checkLogin));

            if (duplicateCheck.Rows.Count > 0 && Convert.ToInt32(duplicateCheck.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Пользователь с таким логином уже существует! Придумайте другой.", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Хэшируем пароль перед записью в БД
            string hashedPass = DataBaseHelper.HashPassword(textBox7.Text.Trim());

            DataBaseHelper.ExecuteNonQuery(
            @"INSERT INTO users (users_fio, users_phone, users_login, users_password, users_role_id)
              VALUES (@fio, @phone, @login, @pass, @role)",
            new MySqlParameter("@fio", textBox1.Text.Trim()),
            new MySqlParameter("@phone", phone),
            new MySqlParameter("@login", textBox4.Text.Trim()),
            new MySqlParameter("@pass", hashedPass),
            new MySqlParameter("@role", comboBox1.SelectedValue));

            MessageBox.Show("Пользователь успешно добавлен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Сначала выберите пользователя из таблицы!", "Внимание",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(textBox1.Text) ||
                string.IsNullOrWhiteSpace(textBox4.Text) ||
                string.IsNullOrWhiteSpace(textBox7.Text) ||
                comboBox1.SelectedValue == null)
            {
                MessageBox.Show("Заполните все поля и выберите роль!", "Ошибка ввода",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (textBox1.Text.Trim().Length < 5)
            {
                MessageBox.Show("Поле «ФИО» должно содержать минимум 5 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (textBox4.Text.Trim().Length < 4 || textBox4.Text.Trim().Length > 25)
            {
                MessageBox.Show("Поле «Логин» должно содержать от 4 до 25 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string enteredPass = textBox7.Text.Trim();
            bool isPasswordChanged = (enteredPass != PasswordPlaceholder);

            if (isPasswordChanged && (enteredPass.Length < 8 || enteredPass.Length > 25))
            {
                MessageBox.Show("Поле «Пароль» должно содержать от 8 до 25 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var duplicateCheck = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM users WHERE users_login = @login AND users_id != @id",
                new MySqlParameter("@login", textBox4.Text.Trim()),
                new MySqlParameter("@id", selectedId));

            if (duplicateCheck.Rows.Count > 0 && Convert.ToInt32(duplicateCheck.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Пользователь с таким логином уже существует! Придумайте другой.", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataRow orig = allData.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["ID"]) == selectedId);
            if (orig != null)
            {
                string oldFio = orig["ФИО"]?.ToString().Trim() ?? "";
                string oldLogin = orig["Логин"]?.ToString().Trim() ?? "";
                string oldPassHash = orig["Пароль"]?.ToString().Trim() ?? "";
                string oldRole = orig["Роль"]?.ToString().Trim() ?? "";

                bool samePassword = !isPasswordChanged || (DataBaseHelper.HashPassword(enteredPass) == oldPassHash);

                if (oldFio == textBox1.Text.Trim() &&
                    oldLogin == textBox4.Text.Trim() &&
                    samePassword &&
                    oldRole == comboBox1.Text.Trim())
                {
                    MessageBox.Show("Вы не внесли никаких изменений!", "Внимание",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            try
            {
                string finalPassHash = isPasswordChanged
                    ? DataBaseHelper.HashPassword(enteredPass)
                    : (orig?["Пароль"]?.ToString().Trim() ?? "");

                DataBaseHelper.ExecuteNonQuery(
                    @"UPDATE users SET users_fio=@fio, users_login=@login,
                               users_password=@pass, users_role_id=@role
              WHERE users_id=@id",
                    new MySqlParameter("@fio", textBox1.Text.Trim()),
                    new MySqlParameter("@login", textBox4.Text.Trim()),
                    new MySqlParameter("@pass", finalPassHash),
                    new MySqlParameter("@role", comboBox1.SelectedValue),
                    new MySqlParameter("@id", selectedId));

                MessageBox.Show("Пользователь успешно обновлен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при обновлении: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Сначала выберите пользователя из таблицы!", "Внимание",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (DataBaseHelper.CurrentUserId == selectedId)
            {
                MessageBox.Show("Вы не можете удалить самого себя!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var checkOrders = DataBaseHelper.GetTable(
            "SELECT COUNT(*) AS cnt FROM `order` WHERE users_id = @id",
            new MySqlParameter("@id", selectedId));

            if (checkOrders.Rows.Count > 0 && Convert.ToInt32(checkOrders.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Невозможно удалить пользователя, так как у него есть оформленные заказы!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (MessageBox.Show("Вы уверены, что хотите удалить пользователя?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                DataBaseHelper.ExecuteNonQuery(
                    "DELETE FROM users WHERE users_id=@id",
                    new MySqlParameter("@id", selectedId));

                MessageBox.Show("Пользователь удален!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                selectedId = 0;
                LoadData();
            }
            catch (MySqlException ex) when (ex.Number == 1451)
            {
                MessageBox.Show("Невозможно удалить пользователя, так как у него есть оформленные заказы!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {           
                MessageBox.Show("Ошибка при удалении: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            DataBaseHelper.ReturnToRoleForm(this);
        }

        private void btnPrevPage_Click(object sender, EventArgs e)
        {
            if (currentPage > 1) { currentPage--; RenderPage(); }
        }

        private void btnNextPage_Click(object sender, EventArgs e)
        {
            if (currentPage < totalPages) { currentPage++; RenderPage(); }
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (isLoading || dataGridView1.SelectedRows.Count == 0 || dataGridView1.CurrentRow == null || dataGridView1.CurrentRow.Cells["ID"].Value == null) return;
            var row = dataGridView1.CurrentRow;
            selectedId = Convert.ToInt32(row.Cells["ID"].Value);

            DataRow originalRow = allData.AsEnumerable()
                .FirstOrDefault(r => Convert.ToInt32(r["ID"]) == selectedId);
            if (originalRow != null)
            {
                textBox1.Text = originalRow["ФИО"]?.ToString();
                textBox2.Text = originalRow["Телефон"]?.ToString();
                textBox4.Text = originalRow["Логин"]?.ToString();
                textBox7.Text = PasswordPlaceholder; // Подставляем заглушку вместо хэша
                if (originalRow["Роль"] != null)
                    comboBox1.Text = originalRow["Роль"].ToString();
            }
        }
    }
}
