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

namespace practika_kozlova
{
    public partial class Экспорт : Form
    {
        private static readonly Dictionary<string, List<string>> Tables = new Dictionary<string, List<string>>
        {
            { "categories",   new List<string> { "categories_id", "categories_name" } },
            { "countries",    new List<string> { "country_id", "country_name" } },
            { "models",       new List<string> { "models_id", "models_name" } },
            { "manifacturer", new List<string> { "manifacturer_id", "manifacturer_name", "country_id" } },
            { "supplier",     new List<string> { "supplier_id", "supplier_name", "supplier_contact" } },
            { "role",         new List<string> { "role_id", "role_name" } },
            { "status_order", new List<string> { "status_id", "status_name" } },
            { "users",        new List<string> { "users_id", "users_fio", "users_phone", "users_login", "users_role_id" } },
            { "products",     new List<string> { "products_id", "products_name", "products_price", "products_stock_quantity", "products_max_speed", "products_manifacturer_id", "products_categories_id", "products_supplier_id", "product_discount", "products_models_id" } },
            { "order",        new List<string> { "order_id", "order_date", "order_price", "users_id", "status_id" } },
            { "order_items",  new List<string> { "item_id", "order_id", "products_id", "count", "price" } }
        };
        public Экспорт()
        {
            InitializeComponent();
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox1.Items.AddRange(Tables.Keys.ToArray());
            comboBox1.SelectedIndex = 0;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV файлы (*.csv)|*.csv";
                sfd.FileName = $"{comboBox1.SelectedItem}_{DateTime.Now:yyyyMMdd}.csv";
                if (sfd.ShowDialog() == DialogResult.OK)
                    textBox1.Text = sfd.FileName;
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            string filePath = textBox1.Text?.Trim();
            if (string.IsNullOrEmpty(filePath) || Path.GetExtension(filePath).ToLowerInvariant() != ".csv")
            {
                MessageBox.Show("Укажите корректный путь к CSV-файлу!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string table = comboBox1.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(table) || !Tables.TryGetValue(table, out var columns))
                return;

            try
            {
                int exported = ExportCsv(table, columns, filePath);
                MessageBox.Show($"Экспорт таблицы «{table}» завершён.\nЗаписано строк: {exported}.",
                    "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка экспорта: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private int ExportCsv(string table, List<string> columns, string filePath)
        {
            int written = 0;
            string columnsList = string.Join(", ", columns.Select(c => $"`{c}`"));
            var dt = DataBaseHelper.GetTable($"SELECT {columnsList} FROM `{table}`");

            using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                writer.WriteLine(string.Join(";", columns.Select(EscapeCsvValue)));

                foreach (System.Data.DataRow row in dt.Rows)
                {
                    var rowValues = new List<string>();
                    for (int i = 0; i < columns.Count; i++)
                    {
                        string val = row[i] == DBNull.Value ? "" : row[i]?.ToString() ?? "";
                        rowValues.Add(EscapeCsvValue(val));
                    }
                    writer.WriteLine(string.Join(";", rowValues));
                    written++;
                }
            }
            return written;
        }

        private static string EscapeCsvValue(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (!value.Contains('"') && !value.Contains(';') && !value.Contains(',') && !value.Contains('\n'))
                return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private void button3_Click(object sender, EventArgs e)
        {
            СпецВозможности spec = new СпецВозможности();
            spec.Show();
            this.Hide();
        }
    }
}
