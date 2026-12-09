using MySql.Data.MySqlClient;
using PR32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static practika_kozlova.Продажи;
using Word = Microsoft.Office.Interop.Word;

namespace practika_kozlova
{
    public partial class Корзина : Form
    {
        // Путь к шаблону Word (лежит рядом с exe-файлом)
        string fileName = Directory.GetCurrentDirectory() + @"\check_template.docx";
        public Корзина()
        {
            InitializeComponent();
        }

        private void Корзина_Load(object sender, EventArgs e)
        {
            // Нельзя выбрать дату заказа меньше текущей
            dateTimePicker1.MinDate = DateTime.Today;
            dateTimePicker1.Value = DateTime.Today;

            // Пользователи
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox1.DataSource = DataBaseHelper.GetTable("SELECT users_id, users_fio FROM users");
            comboBox1.DisplayMember = "users_fio";
            comboBox1.ValueMember = "users_id";

            // Статус при оформлении всегда "новый" (status_id = 1)
            comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox2.DataSource = DataBaseHelper.GetTable("SELECT status_id, status_name FROM status_order WHERE status_id = 1");
            comboBox2.DisplayMember = "status_name";
            comboBox2.ValueMember = "status_id";
            comboBox2.SelectedValue = 1;
            comboBox2.Enabled = false;

            // Поля только для чтения
            textBox10.ReadOnly = true; // Цена без скидок из БД
            textBox3.ReadOnly = true;  // Скидка в %
            textBox2.ReadOnly = true;  // Итого с учётом скидки

            if (DataBaseHelper.CurrentUserRole == 1 || DataBaseHelper.CurrentUserRole == 2)
            {
                button1.Enabled = false; // Удалить
                button2.Enabled = false; // Чек
                button3.Enabled = false; // Оформить
                dateTimePicker1.Enabled = false;// Выбор даты
                comboBox1.Enabled = false;      // Выбор пользователя
            }

            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;
            LoadCart();
        }
        private void LoadCart()
        {
            // Временно отключаем событие выбора строки при перерисовке таблицы
            dataGridView1.SelectionChanged -= dataGridView1_SelectionChanged;

            dataGridView1.DataSource = null;
            dataGridView1.Columns.Clear();
            dataGridView1.AutoGenerateColumns = false;

            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Product", HeaderText = "Товар" });
            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Price", HeaderText = "Цена, шт" });
            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Count", HeaderText = "Кол-во" });
            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "DiscountPercent", HeaderText = "Скидка, %" });
            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "TotalWithDiscount", HeaderText = "Итого" });
            // Снимаем автоматическое выделение первой строки
            dataGridView1.ClearSelection();
            dataGridView1.CurrentCell = null;
            textBox10.Clear();
            textBox3.Clear();


            DataGridViewImageColumn imgCol = new DataGridViewImageColumn
            {
                DataPropertyName = "ProductImage",
                HeaderText = "Фото",
                ImageLayout = DataGridViewImageCellLayout.Zoom
            };
            dataGridView1.Columns.Add(imgCol);

            if (GlobalCart.Items != null && GlobalCart.Items.Count > 0)
            {
                dataGridView1.DataSource = GlobalCart.Items.ToList();
                decimal grandTotal = GlobalCart.Items.Sum(x => x.TotalWithDiscount);
                textBox2.Text = grandTotal.ToString("0.00");

                textBox10.Text = GlobalCart.Items[0].Price.ToString("0.00");
                textBox3.Text = GlobalCart.Items[0].DiscountPercent.ToString();
            }
            else
            {
                textBox2.Text = "0.00";
                textBox10.Clear();
                textBox3.Clear();
            }

            dataGridView1.RowTemplate.Height = 60;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.ReadOnly = true;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            // Включаем событие обратно
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;
        }
        private void button6_Click(object sender, EventArgs e)
        {
            Продажи z = new Продажи();
            z.Show();
            this.Hide();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0 || dataGridView1.CurrentRow == null)
            {
                MessageBox.Show("Выберите товар из таблицы для удаления!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (dataGridView1.CurrentRow.DataBoundItem is CartItem selectedItem)
            {
                if (MessageBox.Show($"Удалить «{selectedItem.Product}» из корзины?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

                GlobalCart.Items.Remove(selectedItem);
                LoadCart();
                MessageBox.Show("Товар удален из корзины!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (GlobalCart.Items.Count == 0)
            {
                MessageBox.Show("Корзина пуста! Нечего печатать.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!File.Exists(fileName))
            {
                MessageBox.Show($"Файл шаблона не найден:\n{fileName}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                Word.Application wordApp = new Word.Application();
                wordApp.Visible = false;
                Word.Document wordDocument = wordApp.Documents.Open(fileName);

                decimal totalSum = GlobalCart.Items.Sum(item => item.TotalWithDiscount);

                ReplaceWord("{date}", dateTimePicker1.Value.ToString("dd.MM.yyyy"), wordDocument);
                ReplaceWord("{total}", totalSum.ToString("0.00") + " руб.", wordDocument);

                if (wordDocument.Tables.Count > 0)
                {
                    Word.Table table = wordDocument.Tables[1];
                    int totalRowIndex = -1;

                    for (int i = 1; i <= table.Rows.Count; i++)
                    {
                        if (table.Cell(i, 1).Range.Text.Contains("ИТОГО"))
                        {
                            totalRowIndex = i;
                            break;
                        }
                    }

                    if (totalRowIndex != -1)
                    {
                        foreach (var item in GlobalCart.Items)
                        {
                            Word.Row newRow = table.Rows.Add(table.Rows[totalRowIndex]);

                            // Добавляем скидку в процентах в чек
                            newRow.Cells[1].Range.Text = $"{item.Product} (x{item.Count}) — скидка {item.DiscountPercent}%";

                            if (newRow.Cells.Count >= 2)
                                newRow.Cells[2].Range.Text = $"{item.TotalWithDiscount:0.00} руб.";

                            totalRowIndex++;
                        }
                    }
                    else
                    {
                        MessageBox.Show("В шаблоне Word не найдена строка со словом 'ИТОГО'!", "Ошибка шаблона", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                wordApp.Visible = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при создании чека в Word: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // Вспомогательный метод для замены текста (взят из твоего FORM.cs)
        void ReplaceWord(string src, string dest, Word.Document doc)
        {
            Word.Range range = doc.Content;
            range.Find.ClearFormatting();
            range.Find.Execute(FindText: src, ReplaceWith: dest, Replace: Word.WdReplace.wdReplaceAll);
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null || dataGridView1.CurrentRow.DataBoundItem == null)
                return;

            if (dataGridView1.CurrentRow.DataBoundItem is CartItem item)
            {
                textBox10.Text = item.Price.ToString("0.00");
                textBox3.Text = item.DiscountPercent.ToString();
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (GlobalCart.Items.Count == 0)
            {
                MessageBox.Show("Корзина пуста! Добавьте товары на форме «Продажи».", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (comboBox1.SelectedValue == null)
            {
                MessageBox.Show("Выберите пользователя!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (dateTimePicker1.Value.Date < DateTime.Today)
            {
                MessageBox.Show("Дата заказа не может быть меньше текущей!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                decimal grandTotal = GlobalCart.Items.Sum(x => x.TotalWithDiscount);

                // 1. Создаём шапку заказа (1 запись в order) и получаем её order_id
                string qOrder = @"INSERT INTO `order` (order_date, order_price, users_id, status_id)
                                  VALUES (@date, @price, @user, @status);
                                  SELECT LAST_INSERT_ID();";

                var dtId = DataBaseHelper.GetTable(
                    qOrder,
                    new MySqlParameter("@date", dateTimePicker1.Value.ToString("yyyy-MM-dd")),
                    new MySqlParameter("@price", grandTotal),
                    new MySqlParameter("@user", comboBox1.SelectedValue),
                    new MySqlParameter("@status", 1)); // Всегда статус "новый"

                int newOrderId = Convert.ToInt32(dtId.Rows[0][0]);

                // 2. Записываем каждый товар корзины отдельной атомарной строкой в order_items
                foreach (var item in GlobalCart.Items)
                {
                    DataBaseHelper.ExecuteNonQuery(
                        @"INSERT INTO `order_items` (order_id, products_id, count, price)
                          VALUES (@orderId, @productId, @count, @price)",
                        new MySqlParameter("@orderId", newOrderId),
                        new MySqlParameter("@productId", item.ProductID),
                        new MySqlParameter("@count", item.Count),
                        new MySqlParameter("@price", item.TotalWithDiscount));
                }

                MessageBox.Show($"Заказ №{newOrderId} успешно оформлен со статусом «новый»!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);

                GlobalCart.Items.Clear();
                LoadCart();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при оформлении заказа: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
