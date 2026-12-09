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
    public partial class СпецВозможности : Form
    {
        public СпецВозможности()
        {
            InitializeComponent();
        }

        private void button6_Click(object sender, EventArgs e)
        {
            DataBaseHelper.ReturnToRoleForm(this);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Экспорт f = new Экспорт();
            f.Show();
            this.Hide();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            Импорт f = new Импорт();
            f.Show();
            this.Hide();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            РезервноеКопирование f = new РезервноеКопирование();
            f.Show();
            this.Hide();
        }
    }
}
