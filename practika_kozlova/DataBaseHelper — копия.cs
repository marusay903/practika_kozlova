using MySql.Data.MySqlClient;
using System;
using System.Configuration;
using System.Windows.Forms;

namespace PR32
{
    public static class DataBaseHelper
    {
        // Открывает форму роли и закрывает текущую форму
        public static void ReturnToRoleForm(System.Windows.Forms.Form currentForm)
        {
            System.Windows.Forms.Form roleForm = null;

            switch (CurrentUserRole)
            {
                case 1: roleForm = new practika_kozlova.Админ(); break;
                case 2: roleForm = new practika_kozlova.Товаровед(); break;
                case 3: roleForm = new practika_kozlova.Продавец(); break;
                default:
                    roleForm = new practika_kozlova.Авторизация();
                    break;
            }

            roleForm.Show();
            currentForm.Hide();
        }
        public static System.Data.DataTable GetTable(string query)
        {
            var dt = new System.Data.DataTable();
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    using (var adapter = new MySqlDataAdapter(query, connection))
                    {
                        adapter.Fill(dt);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return dt;
        }

        public static int ExecuteNonQuery(string query, params MySqlParameter[] parameters)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        if (parameters != null)
                            cmd.Parameters.AddRange(parameters);
                        return cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка выполнения: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 0;
            }
        }
        private static readonly string ConnectionString =
            "server=localhost;" +
            "port=3306;" +
            "user=root;" +
            "password=root;" +
            "database=mydb;";
        public static string connectionString
        {
            get { return ConnectionString; }
        }
        public static bool TestConnection()
        {
            try
            {
                using (var connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
        public static System.Data.DataTable GetTable(string query, params MySqlParameter[] parameters)
        {
            var dt = new System.Data.DataTable();
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        if (parameters != null)
                            cmd.Parameters.AddRange(parameters);
                        using (var adapter = new MySqlDataAdapter(cmd))
                            adapter.Fill(dt);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return dt;
        }
        public static MySqlConnection GetConnection()
        {
            return new MySqlConnection(ConnectionString);
        }

        public static string CurrentUserFullName { get; private set; } = "";
        public static int CurrentUserRole { get; private set; } = 0;

        public static bool AuthenticateUser(string login, string password)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();

                    // Один запрос: и проверка, и получение ФИО + роли
                    string query = "SELECT users_fio, users_role_id FROM users " +
                                   "WHERE users_login = @login AND users_password = @password";

                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@login", login);
                        cmd.Parameters.AddWithValue("@password", password);

                        using (var r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                CurrentUserFullName = r["users_fio"].ToString().Trim();
                                CurrentUserRole = Convert.ToInt32(r["users_role_id"]);
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка авторизации: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return false;
        }

        public static void ClearCurrentUser()
        {
            CurrentUserFullName = "";
            CurrentUserRole = 0;
        }
    }
}