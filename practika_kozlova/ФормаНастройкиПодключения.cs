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
//форма настройки подключения
namespace practika_kozlova
{
    public partial class ФормаНастройкиПодключения : Form
    {
        public bool IsConnected { get; private set; } = false;
        public ФормаНастройкиПодключения()
        {
            InitializeComponent();
            textBox5.UseSystemPasswordChar = true;
            LoadCurrentSettings();
        }
        private void LoadCurrentSettings()
        {
            try
            {
                var builder = new MySqlConnectionStringBuilder(DataBaseHelper.ConnectionString);
                textBox1.Text = builder.Server;
                textBox3.Text = string.IsNullOrWhiteSpace(builder.Database) ? "mydb" : builder.Database;
                textBox4.Text = builder.UserID;
                textBox5.Text = builder.Password;
            }
            catch
            {
                textBox1.Text = "localhost";
                textBox3.Text = "mydb";
                textBox4.Text = "root";
                textBox5.Text = "";
            }
        }

        private string BuildConnectionString()
        {
            var builder = new MySqlConnectionStringBuilder
            {
                Server = textBox1.Text.Trim(),
                Port = 3306,
                Database = textBox3.Text.Trim(),
                UserID = textBox4.Text.Trim(),
                Password = textBox5.Text,
                CharacterSet = "utf8"
            };
            return builder.ConnectionString;
        }
        //кнопка для установления подключения
        private void button1_Click(object sender, EventArgs e)
        {
            if(string.IsNullOrWhiteSpace(textBox1.Text) ||
                string.IsNullOrWhiteSpace(textBox3.Text) ||
                string.IsNullOrWhiteSpace(textBox4.Text))
            {
                MessageBox.Show("Заполните сервер, название БД и имя пользователя!", "Внимание",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string newConnString = BuildConnectionString();

            if (DataBaseHelper.TestServerConnection(newConnString))
            {
                DataBaseHelper.SaveConnectionString(newConnString);
                IsConnected = true;

                MessageBox.Show("Подключение к MySQL успешно установлено и сохранено!", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                MessageBox.Show("Не удалось подключиться к серверу MySQL.\nПроверьте правильность пароля и убедитесь, что служба MySQL запущена.",
                    "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        //кнопка для выхода
        private void button2_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
