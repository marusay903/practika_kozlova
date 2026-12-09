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
using System.Windows.Forms.VisualStyles;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace practika_kozlova
{
    public partial class Заказы : Form
    {
        private int selectedId = 0;
        private const int PageSize = 15;
        private int currentPage = 1;
        private int totalPages = 1;
        private DataTable allData;
        public Заказы()
        {
            InitializeComponent();
        }

        private void Заказы_Load(object sender, EventArgs e)
        {
            if (DataBaseHelper.CurrentUserRole == 1 || DataBaseHelper.CurrentUserRole == 2) // Товаровед И АДМИН
            {
                button3.Enabled = false; // Удалить
                buttonChangeStatus.Enabled = false; // Изменить статус
                comboBoxStatus.Enabled = false;     // Выбор нового статуса
            }
            else if (DataBaseHelper.CurrentUserRole == 3) // Продавец
            {
                button2.Enabled = false; // Блокировка кнопки "Отчёт" для Продавца
            }
            LoadStatuses();
            LoadData();
        }
        private void LoadStatuses()
        {
            comboBoxStatus.DataSource = DataBaseHelper.GetTable("SELECT status_id, status_name FROM status_order");
            comboBoxStatus.DisplayMember = "status_name";
            comboBoxStatus.ValueMember = "status_id";
            comboBoxStatus.SelectedIndex = -1;
        }
        private void LoadData()
        {
            string q = @"SELECT o.order_id AS `ID`, 
                                o.order_id AS `№ Заказа`,
                                GROUP_CONCAT(CONCAT(p.products_name, ' (', oi.count, ' шт.)') SEPARATOR ', ') AS `Состав заказа`,
                                s.status_name AS `Статус`,
                                o.order_price AS `Итого`, 
                                u.users_fio AS `Пользователь`
                         FROM `order` o
                         LEFT JOIN users u ON o.users_id = u.users_id
                         LEFT JOIN status_order s ON o.status_id = s.status_id
                         LEFT JOIN order_items oi ON o.order_id = oi.order_id
                         LEFT JOIN products p ON oi.products_id = p.products_id
                         GROUP BY o.order_id, s.status_name, o.order_price, u.users_fio
                         ORDER BY o.order_id DESC";

            allData = DataBaseHelper.GetTable(q);
            totalPages = Math.Max(1, (int)Math.Ceiling(allData.Rows.Count / (double)PageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;

            RenderPage();
            if (dataGridView1.Columns["ID"] != null)
                dataGridView1.Columns["ID"].Visible = false;

            selectedId = 0;
            comboBoxStatus.SelectedIndex = -1;
            dataGridView1.ClearSelection();
            dataGridView1.CurrentCell = null;
        }
        private Image GetImageOrDefault(object dbValue)
        {
            if (dbValue != DBNull.Value && dbValue != null)
            {
                byte[] imgData = (byte[])dbValue;
                using (var ms = new System.IO.MemoryStream(imgData))
                {
                    return Image.FromStream(ms);
                }
            }
            return Properties.Resources.no_image;
        }

        private void RenderPage()
        {
            dataGridView1.Rows.Clear();

            if (dataGridView1.Columns.Count == 0)
            {
                foreach (DataColumn col in allData.Columns)
                {
                    dataGridView1.Columns.Add(col.ColumnName, col.ColumnName);
                }
            }

            int start = (currentPage - 1) * PageSize;
            int end = Math.Min(start + PageSize, allData.Rows.Count);

            for (int i = start; i < end; i++)
            {
                var row = allData.Rows[i];
                object[] values = new object[allData.Columns.Count];

                for (int c = 0; c < allData.Columns.Count; c++)
                {
                    values[c] = row[c];
                }
                dataGridView1.Rows.Add(values);
            }

            labelPageInfo.Text = $"Стр. {currentPage} из {totalPages}";
            btnPrevPage.Enabled = (currentPage > 1);
            btnNextPage.Enabled = (currentPage < totalPages);
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0 || dataGridView1.CurrentRow == null || dataGridView1.CurrentRow.Cells["ID"].Value == null)
                return;

            selectedId = Convert.ToInt32(dataGridView1.CurrentRow.Cells["ID"].Value);
            string currentStatus = dataGridView1.CurrentRow.Cells["Статус"].Value?.ToString();
            if (!string.IsNullOrEmpty(currentStatus))
            {
                int index = comboBoxStatus.FindStringExact(currentStatus);
                if (index != -1)
                    comboBoxStatus.SelectedIndex = index;
            }
        }

        private void btnPrevPage_Click(object sender, EventArgs e)
        {
            if (currentPage > 1) { currentPage--; RenderPage(); }
        }

        private void btnNextPage_Click(object sender, EventArgs e)
        {
            if (currentPage < totalPages) { currentPage++; RenderPage(); }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Сначала выберите заказ из таблицы!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show("Вы уверены, что хотите удалить этот заказ?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                DataBaseHelper.ExecuteNonQuery(
                    "DELETE FROM `order` WHERE order_id = @id",
                    new MySqlParameter("@id", selectedId));

                MessageBox.Show("Заказ успешно удален!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении заказа: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            ФормированиеОтчётаExcel reportForm = new ФормированиеОтчётаExcel();
            reportForm.Show();
            this.Hide();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            DataBaseHelper.ReturnToRoleForm(this);
        }

        private void buttonChangeStatus_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Сначала выберите заказ из таблицы!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string oldStatus = dataGridView1.CurrentRow.Cells["Статус"].Value?.ToString().Trim() ?? "";
            if (oldStatus == comboBoxStatus.Text.Trim())
            {
                MessageBox.Show("Вы не изменили статус заказа!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (comboBoxStatus.SelectedValue == null || comboBoxStatus.SelectedIndex == -1)
            {
                MessageBox.Show("Выберите новый статус заказа!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                DataBaseHelper.ExecuteNonQuery(
                    "UPDATE `order` SET status_id = @statusId WHERE order_id = @id",
                    new MySqlParameter("@statusId", comboBoxStatus.SelectedValue),
                    new MySqlParameter("@id", selectedId));

                MessageBox.Show("Статус заказа успешно изменён!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при изменении статуса заказа: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
