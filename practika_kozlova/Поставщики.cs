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
    public partial class Поставщики : Form
    {
        private int selectedId = 0;
        private const int PageSize = 15;
        private int currentPage = 1;
        private int totalPages = 1;
        private DataTable allData;
        private bool isLoading = false;

        public Поставщики()
        {
            InitializeComponent();
            ClearFormFields();
        }
        private void ClearFormFields()
        {
            textBox1.Clear();
            textBox3.Clear();
            selectedId = 0;
        }
        private void Поставщики_Load(object sender, EventArgs e)
        {
            textBox1.MaxLength = 30;
            textBox3.MaxLength = 50;

            textBox1.KeyPress += SupplierName_KeyPress;
            textBox3.KeyPress += PhoneContact_KeyPress;
            LoadData();
        }
        private void SupplierName_KeyPress(object sender, KeyPressEventArgs e)
        {
            char c = e.KeyChar;
            if (char.IsControl(c)) return;
            bool isLetter = (c >= 'А' && c <= 'я') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == 'Ё' || c == 'ё';
            if (!isLetter && !char.IsDigit(c) && c != ' ' && c != '-' && c != '"' && c != '«' && c != '»')
                e.Handled = true;
        }

        private void PhoneContact_KeyPress(object sender, KeyPressEventArgs e)
        {
            char c = e.KeyChar;
            if (char.IsControl(c)) return;
            if (!char.IsDigit(c) && c != '+' && c != '-' && c != '(' && c != ')' && c != ' ')
                e.Handled = true;
        }
        private void LoadData()
        {
            isLoading = true;

            string q = @"SELECT supplier_id AS `ID`, supplier_name AS `Наименование`,
                        supplier_contact AS `Контакт`
                 FROM supplier ORDER BY supplier_id";
            allData = DataBaseHelper.GetTable(q);
            totalPages = Math.Max(1, (int)Math.Ceiling(allData.Rows.Count / (double)PageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            RenderPage();
            ClearFormFields();

            isLoading = false;
        }
        private void RenderPage()
        {
            dataGridView1.Rows.Clear();
            if (dataGridView1.Columns.Count == 0)
                foreach (DataColumn col in allData.Columns)
                    dataGridView1.Columns.Add(col.ColumnName, col.ColumnName);
            if (dataGridView1.Columns["ID"] != null)
                dataGridView1.Columns["ID"].Visible = false;
            int start = (currentPage - 1) * PageSize;
            int end = Math.Min(start + PageSize, allData.Rows.Count);
            for (int i = start; i < end; i++)
            {
                var row = allData.Rows[i];
                object[] vals = new object[allData.Columns.Count];
                for (int c = 0; c < allData.Columns.Count; c++)
                    vals[c] = row[c];
                dataGridView1.Rows.Add(vals);
            }

            labelPageInfo.Text = $"Стр. {currentPage} из {totalPages}";
            btnPrevPage.Enabled = (currentPage > 1);
            btnNextPage.Enabled = (currentPage < totalPages);
            dataGridView1.ClearSelection();
            dataGridView1.CurrentCell = null;
        }
        private void button1_Click(object sender, EventArgs e)
        {
            if (textBox1.Text.Trim().Length < 5 || textBox1.Text.Trim().Length > 30)
            {
                MessageBox.Show("Наименование поставщика должно содержать от 5 до 30 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (textBox3.Text.Trim().Length < 15 || textBox3.Text.Trim().Length > 50)
            {
                MessageBox.Show("Контактная информация (телефон) должна содержать от 15 до 50 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(textBox1.Text) ||
        string.IsNullOrWhiteSpace(textBox3.Text))
            {
                MessageBox.Show("Заполните наименование и контакт!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // --- ПРОВЕРКА НА ДУБЛИКАТ ---
            string checkName = textBox1.Text.Trim();
            var duplicateCheck = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM supplier WHERE supplier_name = @n",
                new MySqlParameter("@n", checkName));

            if (duplicateCheck.Rows.Count > 0 && Convert.ToInt32(duplicateCheck.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Поставщик с таким наименованием уже существует!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DataBaseHelper.ExecuteNonQuery(
                "INSERT INTO supplier (supplier_name, supplier_contact) VALUES (@n, @c)",
                new MySqlParameter("@n", textBox1.Text),
                new MySqlParameter("@c", textBox3.Text));
            LoadData();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Сначала выберите поставщика из таблицы!", "Внимание",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // --- ПРОВЕРКА, БЫЛИ ЛИ ВНЕСЕНЫ ИЗМЕНЕНИЯ ---
            string oldName = dataGridView1.CurrentRow.Cells["Наименование"].Value?.ToString().Trim() ?? "";
            string oldContact = dataGridView1.CurrentRow.Cells["Контакт"].Value?.ToString().Trim() ?? "";

            string newName = textBox1.Text.Trim();
            string newContact = textBox3.Text.Trim();

            if (oldName == newName && oldContact == newContact)
            {
                MessageBox.Show("Вы не внесли никаких изменений!", "Внимание",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            // -------------------------------------------

            if (newName.Length < 5 || newName.Length > 30)
            {
                MessageBox.Show("Наименование поставщика должно содержать от 5 до 30 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (newContact.Length < 15 || newContact.Length > 50)
            {
                MessageBox.Show("Контактная информация (телефон) должна содержать от 15 до 50 символов!", "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(newName) || string.IsNullOrWhiteSpace(newContact))
            {
                MessageBox.Show("Заполните наименование и контакт!", "Ошибка ввода",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Проверка на дубликат (исключая текущего)
            var duplicateCheck = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM supplier WHERE supplier_name = @n AND supplier_id != @id",
                new MySqlParameter("@n", newName),
                new MySqlParameter("@id", selectedId));

            if (duplicateCheck.Rows.Count > 0 && Convert.ToInt32(duplicateCheck.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Поставщик с таким наименованием уже существует!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                DataBaseHelper.ExecuteNonQuery(
                    "UPDATE supplier SET supplier_name=@n, supplier_contact=@c WHERE supplier_id=@id",
                    new MySqlParameter("@n", newName),
                    new MySqlParameter("@c", newContact),
                    new MySqlParameter("@id", selectedId));

                MessageBox.Show("Поставщик успешно обновлен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                MessageBox.Show("Сначала выберите поставщика из таблицы!", "Внимание",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Проверяем, используется ли поставщик в таблице products
            var check = DataBaseHelper.GetTable(
                "SELECT COUNT(*) AS cnt FROM products WHERE products_supplier_id = @id",
                new MySqlParameter("@id", selectedId));

            if (check.Rows.Count > 0 && Convert.ToInt32(check.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Невозможно удалить поставщика, так как он привязан к товарам!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (MessageBox.Show("Вы уверены, что хотите удалить поставщика?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            DataBaseHelper.ExecuteNonQuery(
                "DELETE FROM supplier WHERE supplier_id=@id",
                new MySqlParameter("@id", selectedId));

            MessageBox.Show("Поставщик удален!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            selectedId = 0;
            LoadData();
        }

        private void button5_Click(object sender, EventArgs e)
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
            if (isLoading || dataGridView1.SelectedRows.Count == 0 || dataGridView1.CurrentRow == null) return;
            var row = dataGridView1.CurrentRow;
            selectedId = Convert.ToInt32(row.Cells["ID"].Value);
            textBox1.Text = row.Cells["Наименование"].Value?.ToString();
            textBox3.Text = row.Cells["Контакт"].Value?.ToString();
        }
    }
}
