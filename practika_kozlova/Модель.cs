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
    public partial class Модель : Form
    {
        private int selectedId = 0;
        private bool isLoading = false;

        public Модель()
        {
            InitializeComponent();
            textBox1.KeyPress += OnlyValidChars_KeyPress;
            textBox1.TextChanged += textBox1_TextChanged;

            ClearFormFields();
        }
        private void ClearFormFields()
        {
            textBox1.Clear();
            selectedId = 0;
        }
        private void Модели_Load(object sender, EventArgs e)
        {
            LoadData();
        }
        private void LoadData()
        {
            isLoading = true;
            DataTable dt = DataBaseHelper.GetTable("SELECT models_id, models_name FROM models ORDER BY models_name");

            dataGridView1.DataSource = dt;
            if (dataGridView1.Columns["models_id"] != null)
                dataGridView1.Columns["models_id"].Visible = false; // Скрываем ID!
            if (dataGridView1.Columns["models_name"] != null)
                dataGridView1.Columns["models_name"].HeaderText = "Название модели";

            isLoading = false;
            ClearFormFields();
            dataGridView1.ClearSelection();
            dataGridView1.CurrentCell = null;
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
            if (tb.Text.Length > 25)
            {
                tb.Text = tb.Text.Substring(0, 25);
                tb.SelectionStart = tb.Text.Length;
            }
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (isLoading || dataGridView1.SelectedRows.Count == 0 || dataGridView1.CurrentRow == null) return;

            selectedId = Convert.ToInt32(dataGridView1.CurrentRow.Cells["models_id"].Value);
            textBox1.Text = dataGridView1.CurrentRow.Cells["models_name"].Value?.ToString();
        }

        private void buttonEdit_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Выберите модель из таблицы!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // --- ПРОВЕРКА, БЫЛИ ЛИ ВНЕСЕНЫ ИЗМЕНЕНИЯ ---
            string oldName = dataGridView1.CurrentRow.Cells["models_name"].Value?.ToString().Trim() ?? "";
            string newName = textBox1.Text.Trim();

            if (oldName == newName)
            {
                MessageBox.Show("Вы не внесли никаких изменений!", "Внимание",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            // -------------------------------------------
            var duplicateCheck = DataBaseHelper.GetTable(
    "SELECT COUNT(*) AS cnt FROM models WHERE models_name = @name AND models_id != @id",
    new MySqlParameter("@name", newName),
    new MySqlParameter("@id", selectedId));

            if (duplicateCheck.Rows.Count > 0 && Convert.ToInt32(duplicateCheck.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Модель с таким наименованием уже существует!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (newName.Length < 5)
            {
                MessageBox.Show("Наименование модели должно содержать минимум 5 символов!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataBaseHelper.ExecuteNonQuery("UPDATE models SET models_name=@name WHERE models_id=@id",
                new MySqlParameter("@name", newName),
                new MySqlParameter("@id", selectedId));

            MessageBox.Show("Модель успешно обновлена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Выберите модель для удаления!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Проверяем, используется ли модель в таблице products
            var check = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM products WHERE products_models_id = @id",
                new MySqlParameter("@id", selectedId));

            if (check.Rows.Count > 0 && Convert.ToInt32(check.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Невозможно удалить модель, так как она используется в товарах!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (MessageBox.Show("Удалить выбранную модель?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            DataBaseHelper.ExecuteNonQuery("DELETE FROM models WHERE models_id=@id", new MySqlParameter("@id", selectedId));
            MessageBox.Show("Модель удалена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            DataBaseHelper.ReturnToRoleForm(this);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string modelName = textBox1.Text.Trim();

            if (string.IsNullOrWhiteSpace(modelName))
            {
                MessageBox.Show("Заполните наименование модели!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (modelName.Length < 5)
            {
                MessageBox.Show("Наименование модели должно содержать минимум 5 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // --- ПРОВЕРКА НА ДУБЛИКАТ ---
            var duplicateCheck = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM models WHERE models_name = @name",
                new MySqlParameter("@name", modelName));

            if (duplicateCheck.Rows.Count > 0 && Convert.ToInt32(duplicateCheck.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Модель с таким наименованием уже существует!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataBaseHelper.ExecuteNonQuery("INSERT INTO models (models_name) VALUES (@name)",
                new MySqlParameter("@name", modelName));

            MessageBox.Show("Модель успешно добавлена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }
    }
}
