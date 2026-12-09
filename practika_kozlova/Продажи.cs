using MySql.Data.MySqlClient;
using PR32;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;


namespace practika_kozlova
{
    public partial class Продажи : Form
    {
        private const int PageSize = 15;
        private int currentPage = 1;
        private int totalPages = 1;
        private DataTable allData;
        private string currentSearch = "";
        private string currentSort = "Без сортировки";
        private string currentFilterModel = "Все модели";
        private decimal currentPrice = 0;
        private int currentDiscount = 0;
        private bool isLoading = false;
        public Продажи()
        {
            InitializeComponent();
            textBox1.KeyPress += OnlyDigits_KeyPress;
            textBox1.TextChanged += textBoxDigits2_TextChanged;
            comboBox3.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox4.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox5.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox3.SelectedIndexChanged += comboBox3_SelectedIndexChanged;
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged_1;
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            textBox2.MaxLength = 25; // Поиск: от 1 до 25 символов
            textBox1.MaxLength = 2;  // Количество: от 1 до 2 символов


            ClearFormFields();
        }
        private void ClearFormFields()
        {
            textBox1.Text = "1";
            comboBox3.SelectedIndex = -1;
            pictureBox1.Image = null;
            currentPrice = 0;
            currentDiscount = 0;
        }

        private void Продажи_Load(object sender, EventArgs e)
        {
            if (DataBaseHelper.CurrentUserRole == 1 || DataBaseHelper.CurrentUserRole == 2)
            {
                button6.Enabled = false; // Добавить в корзину
                comboBox3.Enabled = false; // Выбор товара
                textBox1.Enabled = false;  // Количество
            }

            LoadCombos();
            LoadData();
            InitSort();
            InitFilter();
            isLoading = true;
            dataGridView1.ClearSelection();
            dataGridView1.CurrentCell = null;
            ClearFormFields();
            isLoading = false;
        }
        private void LoadData()
        {
            isLoading = true;
            string q = @"SELECT p.products_id AS `ID`, 
                                p.products_name AS `Товар`,
                                p.products_price AS `Цена, шт`, 
                                p.product_discount AS `Скидка, %`,
                                p.products_stock_quantity AS `Остаток`,
                                c.categories_name AS `Категория`,
                                p.products_image AS `Фото`
                         FROM products p
                         LEFT JOIN categories c ON p.products_categories_id = c.categories_id
                         LEFT JOIN models m ON p.products_models_id = m.models_id
                         WHERE 1=1 ";

            var parameters = new List<MySqlParameter>();
            if (!string.IsNullOrWhiteSpace(currentSearch))
            {
                q += " AND p.products_name LIKE @search ";
                parameters.Add(new MySqlParameter("@search", "%" + currentSearch + "%"));
            }

            if (currentFilterModel != "Все модели" && !string.IsNullOrEmpty(currentFilterModel))
            {
                q += " AND m.models_name = @model ";
                parameters.Add(new MySqlParameter("@model", currentFilterModel));
            }

            if (currentSort == "По цене (возрастание)")
                q += " ORDER BY p.products_price ASC ";
            else if (currentSort == "По цене (убывание)")
                q += " ORDER BY p.products_price DESC ";
            else
                q += " ORDER BY p.products_id ASC ";

            allData = DataBaseHelper.GetTable(q, parameters.ToArray());
            totalPages = Math.Max(1, (int)Math.Ceiling(allData.Rows.Count / (double)PageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;

            RenderPage();
            if (dataGridView1.Columns["ID"] != null)
                dataGridView1.Columns["ID"].Visible = false;

            isLoading = false;
            ClearFormFields();
        }
        private Image GetImageOrDefault(object dbValue)
        {
            if (dbValue != DBNull.Value && dbValue != null)
            {
                string relPath = dbValue.ToString();
                if (!string.IsNullOrWhiteSpace(relPath))
                {
                    string fullPath = Path.IsPathRooted(relPath)
                        ? relPath
                        : Path.Combine(Application.StartupPath, relPath);

                    if (File.Exists(fullPath))
                    {
                        byte[] bytes = File.ReadAllBytes(fullPath);
                        using (var ms = new MemoryStream(bytes))
                        {
                            return Image.FromStream(ms);
                        }
                    }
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
                    if (col.ColumnName == "Фото")
                    {
                        DataGridViewImageColumn imgCol = new DataGridViewImageColumn
                        {
                            Name = "Фото",
                            HeaderText = "Фото",
                            ImageLayout = DataGridViewImageCellLayout.Zoom
                        };
                        dataGridView1.Columns.Add(imgCol);
                    }
                    else
                    {
                        dataGridView1.Columns.Add(col.ColumnName, col.ColumnName);
                    }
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
                    values[c] = (allData.Columns[c].ColumnName == "Фото")
                        ? GetImageOrDefault(row[c])
                        : row[c];
                }
                int rowIndex = dataGridView1.Rows.Add(values);
                // Условное форматирование: если остаток < 5 — выделяем строку красным
                if (row["Остаток"] != DBNull.Value && Convert.ToInt32(row["Остаток"]) < 5)
                {
                    dataGridView1.Rows[rowIndex].DefaultCellStyle.BackColor = Color.LightCoral;
                    dataGridView1.Rows[rowIndex].DefaultCellStyle.ForeColor = Color.White;
                }
            }

            labelPageInfo.Text = $"Стр. {currentPage} из {totalPages}";
            btnPrevPage.Enabled = (currentPage > 1);
            btnNextPage.Enabled = (currentPage < totalPages);
            dataGridView1.ClearSelection();
            dataGridView1.CurrentCell = null;
        }
        private void btnPrevPage_Click(object sender, EventArgs e)
        {
            if (currentPage > 1) { currentPage--; RenderPage(); }
        }

        private void btnNextPage_Click(object sender, EventArgs e)
        {
            if (currentPage < totalPages) { currentPage++; RenderPage(); }
        }
        private void LoadCombos()
        {
            comboBox3.DataSource = DataBaseHelper.GetTable("SELECT products_id, products_name FROM products");
            comboBox3.DisplayMember = "products_name";
            comboBox3.ValueMember = "products_id";
        }
        // ================= ОГРАНИЧЕНИЯ ВВОДА =================

        // Только цифры
        private void OnlyDigits_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        }

        // Ограничение в 2 символа (Количество и Скидка)
        private void textBoxDigits2_TextChanged(object sender, EventArgs e)
        {
            var tb = (TextBox)sender;
            if (tb.Text.Length > 2)
            {
                tb.Text = tb.Text.Substring(0, 2);
                tb.SelectionStart = tb.Text.Length;
            }
        }
        private void button4_Click(object sender, EventArgs e)
        {
            Корзина k = new Корзина();
            k.Show();
            this.Hide();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            DataBaseHelper.ReturnToRoleForm(this);
        }
        private void dataGridView1_SelectionChanged_1(object sender, EventArgs e)
        {
            if (isLoading || dataGridView1.SelectedRows.Count == 0 || dataGridView1.CurrentRow == null) return;
            var row = dataGridView1.CurrentRow;

            if (row.Cells["ID"].Value != null)
            {
                int productId = Convert.ToInt32(row.Cells["ID"].Value);
                comboBox3.SelectedValue = productId;
            }
        }

        private void btnPrevPage_Click_1(object sender, EventArgs e)
        {
            if (currentPage > 1) { currentPage--; RenderPage(); }
        }

        private void btnNextPage_Click_1(object sender, EventArgs e)
        {
            if (currentPage < totalPages) { currentPage++; RenderPage(); }
        }

        private void button6_Click(object sender, EventArgs e)
        {
            if (comboBox3.SelectedValue == null || comboBox3.SelectedIndex == -1)
            {
                MessageBox.Show("Выберите товар!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (textBox1.Text.Length < 1 || textBox1.Text.Length > 2 || !int.TryParse(textBox1.Text, out int count) || count <= 0)
            { 
                MessageBox.Show("Количество должно содержать от 1 до 2 цифр (больше 0)!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int productId = Convert.ToInt32(comboBox3.SelectedValue);
            decimal totalWithDiscount = currentPrice * count * (100m - currentDiscount) / 100m;

            var existingItem = GlobalCart.Items.FirstOrDefault(x => x.ProductID == productId);
            if (existingItem != null)
            {
                existingItem.Count += count;
                existingItem.TotalWithDiscount = existingItem.Price * existingItem.Count * (100m - existingItem.DiscountPercent) / 100m;
                MessageBox.Show("Количество товара в корзине обновлено!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                GlobalCart.Items.Add(new CartItem
                {
                    ProductID = productId,
                    Product = comboBox3.Text,
                    Price = currentPrice,
                    DiscountPercent = currentDiscount,
                    Count = count,
                    TotalWithDiscount = totalWithDiscount,
                    ProductImage = pictureBox1.Image
                });
                MessageBox.Show("Товар добавлен в корзину!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

        }
        // ===== КЛАССЫ ДЛЯ КОРЗИНЫ (НЕ УДАЛЯТЬ!) =====
        public class CartItem
        {
            public int ProductID { get; set; }
            public string Product { get; set; }
            public decimal Price { get; set; }
            public int DiscountPercent { get; set; }
            public int Count { get; set; }
            public decimal TotalWithDiscount { get; set; }
            public Image ProductImage { get; set; }
        }

        public static class GlobalCart
        {
            public static List<CartItem> Items = new List<CartItem>();
        }
        private void comboBox3_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox3.SelectedValue == null || comboBox3.SelectedIndex == -1) return;
            if (!int.TryParse(comboBox3.SelectedValue.ToString(), out int productId)) return;

            string q = "SELECT products_price, product_discount, products_image FROM products WHERE products_id = @id";
            var dt = DataBaseHelper.GetTable(q, new MySqlParameter("@id", productId));

            if (dt.Rows.Count > 0)
            {
                currentPrice = Convert.ToDecimal(dt.Rows[0]["products_price"]);
                currentDiscount = Convert.ToInt32(dt.Rows[0]["product_discount"]);
                pictureBox1.Image = GetImageOrDefault(dt.Rows[0]["products_image"]);

                if (string.IsNullOrWhiteSpace(textBox1.Text))
                    textBox1.Text = "1";
            }
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            currentSearch = textBox2.Text.Trim();
            currentPage = 1;
            LoadData();
        }
        private void InitSort()
        {
            comboBox4.Items.Clear();
            comboBox4.Items.AddRange(new object[]
            {
                "Без сортировки",
                "По цене (возрастание)",
                "По цене (убывание)"
            });
            comboBox4.SelectedIndex = 0;

            // Событие при смене сортировки
            comboBox4.SelectedIndexChanged += (s, ev) =>
            {
                currentPage = 1;
                UpdateSortAndLoad();
            };
        }

        // --- Инициализация ComboBox для фильтрации ---
        private void InitFilter()
        {
            comboBox5.Items.Clear();

            // Достаем все уникальные модели из базы
            var dtModels = DataBaseHelper.GetTable("SELECT models_name FROM models ORDER BY models_name");

            comboBox5.Items.Add("Все модели");
            foreach (DataRow row in dtModels.Rows)
            {
                comboBox5.Items.Add(row["models_name"].ToString());
            }

            comboBox5.SelectedIndex = 0;

            // Событие при смене фильтра
            comboBox5.SelectedIndexChanged += (s, ev) =>
            {
                currentPage = 1;
                UpdateFilterAndLoad();
            };
        }
        private void UpdateSortAndLoad()
        {
            currentSort = comboBox4.SelectedItem?.ToString() ?? "Без сортировки";
            LoadData();
        }

        private void UpdateFilterAndLoad()
        {
            currentFilterModel = comboBox5.SelectedItem?.ToString() ?? "Все модели";
            LoadData();
        }
    }
}