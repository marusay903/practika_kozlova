using MySql.Data.MySqlClient;
using PR32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace practika_kozlova
{
    public partial class Импорт : Form
    {
        private static readonly Dictionary<string, List<string>> AllTables = new Dictionary<string, List<string>>
        {
            { "categories",   new List<string> { "categories_name" } },
            { "countries",    new List<string> { "country_name" } },
            { "models",       new List<string> { "models_name" } },
            { "role",         new List<string> { "role_name" } },
            { "status_order", new List<string> { "status_name" } },
            { "manifacturer", new List<string> { "manifacturer_name", "country_id" } },
            { "supplier",     new List<string> { "supplier_name", "supplier_contact" } },
            { "users",        new List<string> { "users_fio", "users_phone", "users_login", "users_password", "users_role_id" } },
            { "products",     new List<string> { "products_name", "products_price", "products_stock_quantity", "products_max_speed", "products_manifacturer_id", "products_categories_id", "products_supplier_id", "product_discount", "products_image", "products_models_id" } },
            { "order",        new List<string> { "order_date", "order_price", "users_id", "status_id" } },
            { "order_items",  new List<string> { "order_id", "products_id", "count", "price" } }
        };
        public Импорт()
        {
            InitializeComponent();
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox1.Items.AddRange(AllTables.Keys.ToArray());
            comboBox1.SelectedIndex = 0;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "CSV файлы (*.csv)|*.csv|Все файлы (*.*)|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                    textBox1.Text = ofd.FileName;
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text) || !File.Exists(textBox1.Text))
            {
                MessageBox.Show("Выберите существующий CSV-файл!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string table = comboBox1.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(table) || !AllTables.TryGetValue(table, out var columns))
                return;

            try
            {
                int inserted = ImportCsv(table, columns, textBox1.Text);
                MessageBox.Show($"Импорт в таблицу «{table}» завершён.\nДобавлено записей: {inserted}.",
                    "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка импорта: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private int ImportCsv(string table, List<string> targetColumns, string filePath)

        {
            // 1. Проверка на пустой файл (размер 0 байт или нет непустых строк)
            FileInfo fi = new FileInfo(filePath);
            if (fi.Length == 0)
                throw new Exception("Выбранный CSV-файл пуст!");

            string[] lines = ReadAllLinesAutoEncoding(filePath)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToArray();

            if (lines.Length == 0)
                throw new Exception("Выбранный CSV-файл не содержит данных!");

            if (lines.Length < 2)
                throw new Exception("В CSV-файле есть только заголовок, но отсутствуют строки с данными!");

            // 2. Проверка соответствия заголовков CSV выбранной таблице
            List<string> headerFields = ParseCsvLine(lines[0].Trim());
            string firstHeader = headerFields.FirstOrDefault()?.Trim() ?? "";

            bool hasLeadingId = firstHeader.EndsWith("_id", StringComparison.OrdinalIgnoreCase) ||
                                firstHeader.Equals("id", StringComparison.OrdinalIgnoreCase);

            if (hasLeadingId && !firstHeader.Equals("id", StringComparison.OrdinalIgnoreCase))
            {
                string expectedIdPrefix = table == "manifacturer" ? "manifacturer_id" :
                                          table == "order" ? "order_id" :
                                          table == "status_order" ? "status_id" :
                                          table == "countries" ? "country_id" :
                                          table == "role" ? "role_id" :
                                          table == "supplier" ? "supplier_id" :
                                          $"{table}_id";

                if (!firstHeader.Equals(expectedIdPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception($"Структура файла не соответствует таблице «{table}» (ожидался столбец «{expectedIdPrefix}», найден «{firstHeader}»)!");
                }
            }

            List<string> dataHeaders = hasLeadingId ? headerFields.Skip(1).ToList() : headerFields;

            if (dataHeaders.Count != targetColumns.Count)
            {
                throw new Exception($"Неверное количество столбцов для таблицы «{table}»: в файле {dataHeaders.Count}, ожидается {targetColumns.Count}!");
            }

            for (int i = 0; i < targetColumns.Count; i++)
            {
                if (!dataHeaders[i].Trim().Equals(targetColumns[i], StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception($"Файл не подходит для таблицы «{table}»: ожидался столбец «{targetColumns[i]}», а в файле указан «{dataHeaders[i]}»!");
                }
            }

            // 3. Импорт строк в БД
            int inserted = 0;
            string colsSql = string.Join(", ", targetColumns.Select(c => $"`{c}`"));
            string paramsSql = string.Join(", ", targetColumns.Select((c, idx) => $"@p{idx}"));
            string insertSql = $"INSERT IGNORE INTO `{table}` ({colsSql}) VALUES ({paramsSql})";

            for (int r = 1; r < lines.Length; r++)
            {
                List<string> fields = ParseCsvLine(lines[r].Trim());
                if (hasLeadingId && fields.Count == targetColumns.Count + 1)
                    fields.RemoveAt(0);

                if (fields.Count != targetColumns.Count)
                    throw new Exception($"Ошибка в строке {r + 1}: неверное количество значений ({fields.Count} вместо {targetColumns.Count}).");

                var parameters = new List<MySqlParameter>();
                for (int c = 0; c < targetColumns.Count; c++)
                {
                    string val = fields[c]?.Trim() ?? "";
                    if (targetColumns[c].Contains("price") && val.Contains(","))
                        val = val.Replace(",", ".");

                    // Хэшируем пароль при импорте таблицы users
                    if (table == "users" && targetColumns[c] == "users_password" && !string.IsNullOrEmpty(val) && val.Length != 64)
                        val = DataBaseHelper.HashPassword(val);

                    parameters.Add(new MySqlParameter($"@p{c}", string.IsNullOrEmpty(val) ? (object)DBNull.Value : val));
                }

                DataBaseHelper.ExecuteNonQuery(insertSql, parameters.ToArray());
                inserted++;
            }

            if (inserted == 0)
                throw new Exception("Не удалось импортировать ни одной записи.");

            return inserted;
        }
        private static List<string> ParseCsvLine(string line)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            char separator = line.Contains(';') ? ';' : ',';

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else sb.Append(c);
                }
                else
                {
                    if (c == '"') inQuotes = true;
                    else if (c == separator) { result.Add(sb.ToString()); sb.Clear(); }
                    else sb.Append(c);
                }
            }
            result.Add(sb.ToString());
            return result;
        }

        private static string[] ReadAllLinesAutoEncoding(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            try
            {
                var strictUtf8 = new UTF8Encoding(false, true);
                strictUtf8.GetString(bytes);
                return File.ReadAllLines(path, Encoding.UTF8);
            }
            catch
            {
                return File.ReadAllLines(path, Encoding.GetEncoding(1251));
            }
        }
        private void button3_Click(object sender, EventArgs e)
        {
            СпецВозможности spec = new СпецВозможности();
            spec.Show();
            this.Hide();
        }
    }
}
