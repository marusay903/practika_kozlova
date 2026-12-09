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
    public partial class Категория : Form
    {
        private int selectedId = 0;
        private bool isLoading = false;
        public Категория()
        {
            InitializeComponent();
            textBox1.KeyPress += OnlyLetters_KeyPress;
            textBox1.TextChanged += textBox1_TextChanged;
            ClearFormFields();
        }
        private void ClearFormFields()
        {
            textBox1.Clear();
            selectedId = 0;
        }

        private void Категории_Load(object sender, EventArgs e)
        {
            LoadData();
        }
        private void LoadData()
        {
            isLoading = true;
            DataTable dt = DataBaseHelper.GetTable("SELECT categories_id, categories_name FROM categories ORDER BY categories_name");

            dataGridView1.DataSource = dt;
            if (dataGridView1.Columns["categories_id"] != null)
                dataGridView1.Columns["categories_id"].Visible = false; // Скрываем ID!
            if (dataGridView1.Columns["categories_name"] != null)
                dataGridView1.Columns["categories_name"].HeaderText = "Название категории";

            isLoading = false;
            ClearFormFields();
            dataGridView1.ClearSelection();
            dataGridView1.CurrentCell = null;
        }
        private void OnlyLetters_KeyPress(object sender, KeyPressEventArgs e)
        {
            char c = e.KeyChar;
            if (char.IsControl(c)) return;

            bool isLetter = (c >= 'А' && c <= 'я') || c == 'Ё' || c == 'ё';

            if (!isLetter)
                e.Handled = true; // Блокируем ввод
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

            selectedId = Convert.ToInt32(dataGridView1.CurrentRow.Cells["categories_id"].Value);
            textBox1.Text = dataGridView1.CurrentRow.Cells["categories_name"].Value?.ToString();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if(selectedId == 0)
    {
                MessageBox.Show("Выберите категорию из таблицы!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string oldName = dataGridView1.CurrentRow.Cells["categories_name"].Value?.ToString().Trim() ?? "";
            string newName = textBox1.Text.Trim();

            if (string.IsNullOrWhiteSpace(newName))
            {
                MessageBox.Show("Заполните название категории!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (oldName == newName)
            {
                MessageBox.Show("Вы не внесли никаких изменений!", "Внимание",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (newName.Length < 5)
            {
                MessageBox.Show("Название категории должно содержать минимум 5 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // --- ПРОВЕРКА НА ДУБЛИКАТ (исключая текущую запись) ---
            var duplicateCheck = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM categories WHERE categories_name = @name AND categories_id != @id",
                new MySqlParameter("@name", newName),
                new MySqlParameter("@id", selectedId));

            if (duplicateCheck.Rows.Count > 0 && Convert.ToInt32(duplicateCheck.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Категория с таким названием уже существует!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataBaseHelper.ExecuteNonQuery("UPDATE categories SET categories_name=@name WHERE categories_id=@id",
                new MySqlParameter("@name", newName),
                new MySqlParameter("@id", selectedId));

            MessageBox.Show("Категория успешно обновлена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Выберите категорию для удаления!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Проверяем, используется ли категория в таблице products
            var check = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM products WHERE products_categories_id = @id",
                new MySqlParameter("@id", selectedId));

            if (check.Rows.Count > 0 && Convert.ToInt32(check.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Невозможно удалить категорию, так как она используется в товарах!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (MessageBox.Show("Удалить выбранную категорию?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            DataBaseHelper.ExecuteNonQuery("DELETE FROM categories WHERE categories_id=@id", new MySqlParameter("@id", selectedId));
            MessageBox.Show("Категория удалена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            DataBaseHelper.ReturnToRoleForm(this);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string catName = textBox1.Text.Trim();

            if (string.IsNullOrWhiteSpace(catName))
            {
                MessageBox.Show("Заполните название категории!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (catName.Length < 5)
            {
                MessageBox.Show("Название категории должно содержать минимум 5 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // --- ПРОВЕРКА НА ДУБЛИКАТ ---
            var duplicateCheck = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM categories WHERE categories_name = @name",
                new MySqlParameter("@name", catName));

            if (duplicateCheck.Rows.Count > 0 && Convert.ToInt32(duplicateCheck.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Категория с таким названием уже существует!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataBaseHelper.ExecuteNonQuery("INSERT INTO categories (categories_name) VALUES (@name)",
                new MySqlParameter("@name", catName));

            MessageBox.Show("Категория успешно добавлена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }
    }
}
