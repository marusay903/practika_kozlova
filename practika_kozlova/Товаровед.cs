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
    public partial class Товаровед : Form
    {
        public Товаровед()
        {
            InitializeComponent();
        }

        private void Товаровед_Load(object sender, EventArgs e)
        {

        }

        private void button6_Click(object sender, EventArgs e)
        {
            Авторизация auth = new Авторизация();
            auth.Show();
            this.Hide();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Товары auth = new Товары();
            auth.Show();
            this.Hide();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Поставщики auth = new Поставщики();
            auth.Show();
            this.Hide();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            Заказы auth = new Заказы();
            auth.Show();
            this.Hide();
        }

        private void button6_Click_1(object sender, EventArgs e)
        {
            Авторизация auth = new Авторизация();
            auth.Show();
            this.Hide();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            Производитель auth = new Производитель();
            auth.Show();
            this.Hide();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            Модель auth = new Модель();
            auth.Show();
            this.Hide();
        }

        private void button7_Click(object sender, EventArgs e)
        {
            Категория auth = new Категория();
            auth.Show();
            this.Hide();
        }

        private void button8_Click(object sender, EventArgs e)
        {
            Продажи auth = new Продажи();
            auth.Show();
            this.Hide();
        }
    }
}
