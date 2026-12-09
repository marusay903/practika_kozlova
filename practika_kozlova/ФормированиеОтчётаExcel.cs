using MySql.Data.MySqlClient;
using PR32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Excel = Microsoft.Office.Interop.Excel;
namespace practika_kozlova
{
    public partial class ФормированиеОтчётаExcel : Form
    {
        public ФормированиеОтчётаExcel()
        {
            InitializeComponent();
            // Контроль ввода дат
            dateTimePicker1.ValueChanged += DatePicker_ValueChanged;
            dateTimePicker2.ValueChanged += DatePicker_ValueChanged;
        }

        private void button5_Click(object sender, EventArgs e)
        {
            Заказы z = new Заказы();
            z.Show();
            this.Hide();
        }

        private void ФормированиеОтчётаExcel_Load(object sender, EventArgs e)
        {
            // Устанавливаем максимальные и минимальные даты
            DateTime today = DateTime.Today;
            DateTime oneYearAgo = today.AddYears(-1);

            // Настройка первого пикера (С какой даты)
            dateTimePicker1.MinDate = oneYearAgo;
            dateTimePicker1.MaxDate = today;
            dateTimePicker1.Value = today.AddDays(-30); // По умолчанию месяц назад

            // Настройка второго пикера (По какую дату)
            dateTimePicker2.MinDate = oneYearAgo;
            dateTimePicker2.MaxDate = today;
            dateTimePicker2.Value = today; // По умолчанию сегодня
        }

        private void DatePicker_ValueChanged(object sender, EventArgs e)
        {
            if (dateTimePicker1.Value > dateTimePicker2.Value)
            {
                dateTimePicker2.Value = dateTimePicker1.Value;
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            DateTime startDate = dateTimePicker1.Value.Date;
            DateTime endDate = dateTimePicker2.Value.Date;

            // SQL запрос: берем заказы за период, группируем по категориям и товарам
            string q = @"
                SELECT 
                    c.categories_name AS `Категория`,
                    p.products_name AS `Товар`,
                    SUM(oi.count) AS `Кол-во (шт)`,
                    SUM(oi.price) AS `Сумма (руб)`
                FROM `order` o
                INNER JOIN order_items oi ON o.order_id = oi.order_id
                LEFT JOIN products p ON oi.products_id = p.products_id
                LEFT JOIN categories c ON p.products_categories_id = c.categories_id
                WHERE o.order_date >= @start AND o.order_date <= @end
                GROUP BY c.categories_name, p.products_name
                ORDER BY c.categories_name, p.products_name";

            DataTable dt = DataBaseHelper.GetTable(q,
                new MySqlParameter("@start", startDate.ToString("yyyy-MM-dd")),
                new MySqlParameter("@end", endDate.ToString("yyyy-MM-dd")));

            if (dt.Rows.Count == 0)
            {
                MessageBox.Show("За выбранный период заказов не найдено.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Создаем Excel
            Excel.Application excelApp = new Excel.Application();
            excelApp.Visible = false;
            Excel.Workbook workbook = excelApp.Workbooks.Add();
            Excel.Worksheet worksheet = (Excel.Worksheet)workbook.Sheets[1];
            worksheet.Name = "Отчет о продажах";

            try
            {
                // === ОФОРМЛЕНИЕ ЗАГОЛОВКА ===
                worksheet.Cells[1, 1] = "МАГАЗИН ВЕЛОСИПЕДОВ";
                worksheet.Cells[2, 1] = "ОТЧЕТ О ПРОДАЖАХ";
                worksheet.Range["A1:D1"].Merge();
                worksheet.Range["A1:D1"].Font.Size = 16;
                worksheet.Range["A1:D1"].Font.Bold = true;
                worksheet.Range["A1:D1"].HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;

                worksheet.Cells[3, 1] = $"Отчетный период: с {startDate:dd.MM.yyyy} по {endDate:dd.MM.yyyy} гг.";
                worksheet.Range["A2:D2"].Merge();
                worksheet.Range["A2:D2"].Font.Size = 12;
                worksheet.Range["A2:D2"].Font.Italic = true;

                // === ШАПКА ТАБЛИЦЫ ===
                int startRow = 5;
                worksheet.Cells[startRow, 1] = "Категория товара";
                worksheet.Cells[startRow, 2] = "Товар";
                worksheet.Cells[startRow, 3] = "Кол-во продаж (шт)";
                worksheet.Cells[startRow, 4] = "Сумма (руб)";

                Excel.Range headerRange = worksheet.Range[worksheet.Cells[startRow, 1], worksheet.Cells[startRow, 4]];
                headerRange.Font.Bold = true;
                headerRange.Interior.Color = ColorTranslator.ToOle(Color.LightGreen);
                headerRange.Borders.LineStyle = Excel.XlLineStyle.xlContinuous;
                headerRange.HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;

                // === ЗАПОЛНЕНИЕ ДАННЫМИ ===
                int row = startRow + 1;
                decimal totalSum = 0;
                int totalCount = 0;

                foreach (DataRow dr in dt.Rows)
                {
                    worksheet.Cells[row, 1] = dr["Категория"].ToString();
                    worksheet.Cells[row, 2] = dr["Товар"].ToString();
                    worksheet.Cells[row, 3] = Convert.ToInt32(dr["Кол-во (шт)"]);
                    worksheet.Cells[row, 4] = Convert.ToDecimal(dr["Сумма (руб)"]);

                    totalSum += Convert.ToDecimal(dr["Сумма (руб)"]);
                    totalCount += Convert.ToInt32(dr["Кол-во (шт)"]);
                    row++;
                }

                // === ИТОГОВАЯ СТРОКА ===
                worksheet.Cells[row, 1] = "ИТОГО:";
                worksheet.Range[worksheet.Cells[row, 1], worksheet.Cells[row, 2]].Merge();
                worksheet.Cells[row, 3] = totalCount;
                worksheet.Cells[row, 4] = totalSum;

                Excel.Range totalRange = worksheet.Range[worksheet.Cells[row, 1], worksheet.Cells[row, 4]];
                totalRange.Font.Bold = true;
                totalRange.Borders.LineStyle = Excel.XlLineStyle.xlContinuous;

                // === РАМКИ ДЛЯ ВСЕЙ ТАБЛИЦЫ ===
                Excel.Range dataRange = worksheet.Range[worksheet.Cells[startRow, 1], worksheet.Cells[row, 4]];
                dataRange.Borders.LineStyle = Excel.XlLineStyle.xlContinuous;

                // Автоподбор ширины столбцов
                worksheet.Columns.AutoFit();

                // Показываем документ
                excelApp.Visible = true;

                // Освобождаем ресурсы COM (важно для Excel)
                Marshal.ReleaseComObject(worksheet);
                Marshal.ReleaseComObject(workbook);
                Marshal.ReleaseComObject(excelApp);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при создании отчета: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                excelApp.Quit();
            }
        }
    }
}
