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
    public partial class Продавец : Form
    {
        public Продавец()
        {
            InitializeComponent();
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

        private void button3_Click(object sender, EventArgs e)
        {
            Заказы auth = new Заказы();
            auth.Show();
            this.Hide();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Продажи auth = new Продажи();
            auth.Show();
            this.Hide();
        }
    }
}
