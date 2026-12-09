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
    public partial class Админ : Form
    {
        public Админ()
        {
            InitializeComponent();
        }
        private void Админ_Load(object sender, EventArgs e)
        {
            DataBaseHelper.AskConnectionSetup(this);
        }
        private void button6_Click(object sender, EventArgs e)
        {
            Авторизация auth = new Авторизация();
            auth.Show();
            this.Hide();
        }

        private void button7_Click(object sender, EventArgs e)
        {
            Товары auth = new Товары();
            auth.Show();
            this.Hide();
        }

        private void button11_Click(object sender, EventArgs e)
        {
            Пользователи auth = new Пользователи();
            auth.Show();
            this.Hide();
        }

        private void button8_Click(object sender, EventArgs e)
        {
            Поставщики auth = new Поставщики();
            auth.Show();
            this.Hide();
        }

        private void button9_Click(object sender, EventArgs e)
        {
            Заказы auth = new Заказы();
            auth.Show();
            this.Hide();
        }

        private void button10_Click(object sender, EventArgs e)
        {
            СпецВозможности auth = new СпецВозможности();
            auth.Show();
            this.Hide();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Продажи auth = new Продажи();
            auth.Show();
            this.Hide();
        }
    }
}
