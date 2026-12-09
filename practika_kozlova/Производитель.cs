using MySql.Data.MySqlClient;
using PR32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace practika_kozlova
{
    public partial class Производитель : Form
    {
        private int selectedId = 0;
        private bool isLoading = false;
        public Производитель()
        {
            InitializeComponent();
            textBox1.KeyPress += OnlyValidChars_KeyPress;
            textBox1.TextChanged += textBox1_TextChanged;
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;

            ClearFormFields();
        }
        private void ClearFormFields()
        {
            textBox1.Clear();
            comboBox1.SelectedIndex = -1;
            selectedId = 0;
        }
        private void LoadCountries()
        {
            comboBox1.DataSource = DataBaseHelper.GetTable("SELECT country_id, country_name FROM countries ORDER BY country_name");
            comboBox1.DisplayMember = "country_name";
            comboBox1.ValueMember = "country_id";
            comboBox1.SelectedIndex = -1;
        }

        private void Производители_Load(object sender, EventArgs e)
        {
            LoadCountries();
            LoadData();
            isLoading = true;
            dataGridView1.ClearSelection();
            dataGridView1.CurrentCell = null;
            ClearFormFields();
            isLoading = false;
        }

        private void LoadData()
        {
            isLoading = true;
            string q = @"SELECT m.manifacturer_id, 
                        m.manifacturer_name AS `Наименование`, 
                        c.country_name AS `Страна`
                 FROM manifacturer m
                 LEFT JOIN countries c ON m.country_id = c.country_id
                 ORDER BY m.manifacturer_name";

            DataTable dt = DataBaseHelper.GetTable(q);
            dataGridView1.DataSource = dt;

            // Скрываем ID от пользователя
            if (dataGridView1.Columns["manifacturer_id"] != null)
                dataGridView1.Columns["manifacturer_id"].Visible = false;

            dataGridView1.ClearSelection();
            dataGridView1.CurrentCell = null;
            ClearFormFields();
            isLoading = false;
        }
        private void OnlyValidChars_KeyPress(object sender, KeyPressEventArgs e)
        {
            char c = e.KeyChar;
            if (char.IsControl(c)) return;

            bool isLetter = (c >= 'А' && c <= 'я') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == 'Ё' || c == 'ё';
            bool isDigit = char.IsDigit(c);
            bool isSpecial = c == '-' || c == '"' || c == '\'' || c == '«' || c == '»';

            if (!isLetter && !isDigit && !isSpecial)
                e.Handled = true;
        }
        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            var tb = (TextBox)sender;
            if (tb.Text.Length > 50) // Максимум 50
            {
                tb.Text = tb.Text.Substring(0, 50);
                tb.SelectionStart = tb.Text.Length;
            }
        }
        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (isLoading || dataGridView1.SelectedRows.Count == 0 || dataGridView1.CurrentRow == null) return;

            selectedId = Convert.ToInt32(dataGridView1.CurrentRow.Cells["manifacturer_id"].Value);
            textBox1.Text = dataGridView1.CurrentRow.Cells["Наименование"].Value?.ToString();
            if (comboBox1 != null && dataGridView1.CurrentRow.Cells["Страна"].Value != null)
                comboBox1.Text = dataGridView1.CurrentRow.Cells["Страна"].Value.ToString();
        }
        private void button2_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Выберите производителя из таблицы!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string oldName = dataGridView1.CurrentRow.Cells["Наименование"].Value?.ToString().Trim() ?? "";
            string oldCountry = dataGridView1.CurrentRow.Cells["Страна"].Value?.ToString().Trim() ?? "";
            string newName = textBox1.Text.Trim();
            string newCountry = comboBox1.Text.Trim();

            if (string.IsNullOrWhiteSpace(newName) || comboBox1.SelectedValue == null)
            {
                MessageBox.Show("Заполните наименование производителя и выберите страну!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (oldName == newName && oldCountry == newCountry)
            {
                MessageBox.Show("Вы не внесли никаких изменений!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (newName.Length < 3)
            {
                MessageBox.Show("Наименование производителя должно содержать минимум 3 символа!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Проверка на дубликат (исключая текущую запись)
            var dup = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM manifacturer WHERE manifacturer_name = @name AND manifacturer_id != @id",
                new MySqlParameter("@name", newName),
                new MySqlParameter("@id", selectedId));
            if (dup.Rows.Count > 0 && Convert.ToInt32(dup.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Производитель с таким наименованием уже существует!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataBaseHelper.ExecuteNonQuery(
                "UPDATE manifacturer SET manifacturer_name=@name, country_id=@countryId WHERE manifacturer_id=@id",
                new MySqlParameter("@name", newName),
                new MySqlParameter("@countryId", comboBox1.SelectedValue),
                new MySqlParameter("@id", selectedId));

            MessageBox.Show("Производитель успешно обновлён!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Выберите производителя для удаления!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Проверяем, используется ли производитель в таблице products
            var check = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM products WHERE products_manifacturer_id = @id",
                new MySqlParameter("@id", selectedId));

            if (check.Rows.Count > 0 && Convert.ToInt32(check.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Невозможно удалить производителя, так как он используется в товарах!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (MessageBox.Show("Удалить выбранного производителя?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            DataBaseHelper.ExecuteNonQuery("DELETE FROM manifacturer WHERE manifacturer_id=@id", new MySqlParameter("@id", selectedId));
            MessageBox.Show("Производитель удалён!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            DataBaseHelper.ReturnToRoleForm(this);

        }

        private void button1_Click(object sender, EventArgs e)
        {
            string name = textBox1.Text.Trim();

            if (string.IsNullOrWhiteSpace(name) || comboBox1.SelectedValue == null)
            {
                MessageBox.Show("Заполните наименование производителя и выберите страну!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (name.Length < 3)
            {
                MessageBox.Show("Наименование производителя должно содержать минимум 3 символа!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Проверка на дубликат
            var dup = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM manifacturer WHERE manifacturer_name = @name",
                new MySqlParameter("@name", name));
            if (dup.Rows.Count > 0 && Convert.ToInt32(dup.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Производитель с таким наименованием уже существует!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataBaseHelper.ExecuteNonQuery(
                "INSERT INTO manifacturer (manifacturer_name, country_id) VALUES (@name, @countryId)",
                new MySqlParameter("@name", name),
                new MySqlParameter("@countryId", comboBox1.SelectedValue));

            MessageBox.Show("Производитель успешно добавлен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }
    }
}
