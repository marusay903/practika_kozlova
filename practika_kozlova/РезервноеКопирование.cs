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
using static System.ActivationContext;

namespace practika_kozlova
{
    public partial class РезервноеКопирование : Form
    {
        // Порядок таблиц с учётом внешних ключей (сначала справочники, потом зависимые таблицы)
        private static readonly string[] OrderedTables = new[]
        {
            "role", "status_order", "categories", "countries", "models",
            "manifacturer", "supplier", "users", "products", "order", "order_items"
        };
        public РезервноеКопирование()
        {
            InitializeComponent();
        }
        private bool EnsureServerConnection()
        {
            if (DataBaseHelper.TestServerConnection())
                return true;

            MessageBox.Show("Не удалось подключиться к серверу MySQL (неверный пароль или параметры сервера).\nУкажите актуальные настройки подключения.",
                "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Warning);

            using (var connectForm = new ФормаНастройкиПодключения())
            {
                return connectForm.ShowDialog(this) == DialogResult.OK && connectForm.IsConnected;
            }

        }
        private void button1_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "SQL дамп (*.sql)|*.sql";
                sfd.FileName = $"mydb_backup_{DateTime.Now:yyyyMMdd_HHmm}.sql";
                if (sfd.ShowDialog() == DialogResult.OK)
                    textBox1.Text = sfd.FileName;
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            string filePath = textBox1.Text?.Trim();
            if (string.IsNullOrEmpty(filePath) || Path.GetExtension(filePath).ToLowerInvariant() != ".sql")
            {
                MessageBox.Show("Укажите путь для сохранения файла с расширением .sql!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!EnsureServerConnection())
                return;

            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("-- Резервная копия базы данных mydb");
                sb.AppendLine($"-- Дата создания: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine("USE `mydb`;");
                sb.AppendLine("SET FOREIGN_KEY_CHECKS = 0;\n");

                foreach (string table in OrderedTables)
                {
                    DataTable dtCreate = DataBaseHelper.GetTable($"SHOW CREATE TABLE `{table}`");
                    if (dtCreate.Rows.Count > 0)
                    {
                        sb.AppendLine($"DROP TABLE IF EXISTS `{table}`;");
                        sb.AppendLine(dtCreate.Rows[0][1].ToString() + ";\n");
                    }

                    DataTable dtData = DataBaseHelper.GetTable($"SELECT * FROM `{table}`");
                    if (dtData.Rows.Count > 0)
                    {
                        string cols = string.Join(", ", dtData.Columns.Cast<DataColumn>().Select(c => $"`{c.ColumnName}`"));
                        foreach (DataRow row in dtData.Rows)
                        {
                            var vals = row.ItemArray.Select(v =>
                            {
                                if (v == null || v == DBNull.Value) return "NULL";
                                if (v is int || v is long || v is short || v is byte) return v.ToString();
                                if (v is decimal || v is double || v is float)
                                    return Convert.ToDecimal(v).ToString(System.Globalization.CultureInfo.InvariantCulture);
                                return "'" + v.ToString().Replace("\\", "\\\\").Replace("'", "\\'") + "'";
                            });
                            sb.AppendLine($"INSERT INTO `{table}` ({cols}) VALUES ({string.Join(", ", vals)});");
                        }
                        sb.AppendLine();
                    }
                }

                sb.AppendLine("SET FOREIGN_KEY_CHECKS = 1;");
                File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);

                MessageBox.Show("Резервная копия базы данных успешно создана!", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при создании резервной копии: " + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            СпецВозможности spec = new СпецВозможности();
            spec.Show();
            this.Hide();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            string filePath = textBox1.Text?.Trim();

            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Filter = "SQL дамп (*.sql)|*.sql";
                    ofd.Title = "Выберите файл резервной копии для восстановления";
                    if (ofd.ShowDialog() != DialogResult.OK)
                        return;

                    filePath = ofd.FileName;
                    textBox1.Text = filePath;
                }
            }

            if (Path.GetExtension(filePath).ToLowerInvariant() != ".sql")
            {
                MessageBox.Show("Выберите файл с расширением .sql!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string sqlScript = File.ReadAllText(filePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(sqlScript))
            {
                MessageBox.Show("Выбранный файл резервной копии пуст!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Проверяем пароль/подключение до выполнения восстановления; если пароль неверный — откроется ConnectForm
            if (!EnsureServerConnection())
                return;

            if (MessageBox.Show("База данных будет восстановлена из резервной копии (существующие данные будут перезаписаны).\nПродолжить?",
                "Подтверждение восстановления", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                var builder = new MySqlConnectionStringBuilder(DataBaseHelper.ConnectionString);
                string dbName = string.IsNullOrWhiteSpace(builder.Database) ? "mydb" : builder.Database;
                builder.Database = "";

                using (MySqlConnection conn = new MySqlConnection(builder.ConnectionString))
                {
                    conn.Open();

                    using (MySqlCommand cmdCheck = new MySqlCommand(
                        "SELECT COUNT(*) FROM INFORMATION_SCHEMA.SCHEMATA WHERE SCHEMA_NAME = @dbName", conn))
                    {
                        cmdCheck.Parameters.AddWithValue("@dbName", dbName);
                        int exists = Convert.ToInt32(cmdCheck.ExecuteScalar());

                        if (exists == 0)
                        {
                            using (MySqlCommand cmdCreate = new MySqlCommand(
                                $"CREATE DATABASE `{dbName}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;", conn))
                            {
                                cmdCreate.ExecuteNonQuery();
                            }
                        }
                    }

                    conn.ChangeDatabase(dbName);
                    MySqlScript script = new MySqlScript(conn, sqlScript);
                    script.Execute();
                }

                MessageBox.Show($"База данных «{dbName}» успешно восстановлена из резервной копии!\nОбновите схемы в MySQL Workbench (кнопка Refresh), чтобы увидеть изменения.",
                    "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (MySqlException ex) when (ex.Number == 1045 || ex.Number == 1042)
            {
                // На случай если пароль сменился в процессе
                if (EnsureServerConnection())
                    button4_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при восстановлении базы данных: " + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
