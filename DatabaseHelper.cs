using System;
using System.Collections.Generic;
using System.IO;
using MySqlConnector;
using Microsoft.Data.Sqlite;

namespace CybersecurityBot
{
    public class DatabaseHelper
    {
        private string mysqlConnectionString = "Server=localhost;Database=cybersecurity_bot;Uid=root;Pwd=;";
        private string sqliteConnectionString = "Data Source=cybersecurity_tasks.db";
        private bool useSqlite = false;

        public DatabaseHelper()
        {
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            // Try connecting to MySQL. If it fails, fall back to SQLite
            try
            {
                using (var conn = new MySqlConnection(mysqlConnectionString))
                {
                    conn.Open();
                    // Create Database if not exists (Requires root permissions or already created db)
                    // Note: Since connecting to mysqlConnectionString requires the database to exist, 
                    // we first try to connect to server without database to create it if it doesn't exist.
                    CreateMySqlDatabaseIfNotExists();
                }
                
                // Reconnect with database
                using (var conn = new MySqlConnection(mysqlConnectionString))
                {
                    conn.Open();
                    CreateTablesMySql(conn);
                }
                useSqlite = false;
                LogActionToConsole("Database: Connected to MySQL successfully.");
            }
            catch (Exception ex)
            {
                LogActionToConsole($"Database: MySQL connection failed ({ex.Message}). Falling back to SQLite.");
                useSqlite = true;
                InitializeSqlite();
            }
        }

        private void CreateMySqlDatabaseIfNotExists()
        {
            string connectionWithoutDb = "Server=localhost;Uid=root;Pwd=;";
            try
            {
                using (var conn = new MySqlConnection(connectionWithoutDb))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("CREATE DATABASE IF NOT EXISTS cybersecurity_bot;", conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch
            {
                // If we can't create it, we'll catch the error during subsequent steps and fall back to SQLite
            }
        }

        private void CreateTablesMySql(MySqlConnection conn)
        {
            string createTasksTable = @"
                CREATE TABLE IF NOT EXISTS tasks (
                    id INT AUTO_INCREMENT PRIMARY KEY,
                    title VARCHAR(255) NOT NULL,
                    description TEXT,
                    reminder_date DATETIME NULL,
                    is_completed TINYINT(1) DEFAULT 0
                );";

            string createLogTable = @"
                CREATE TABLE IF NOT EXISTS activity_log (
                    id INT AUTO_INCREMENT PRIMARY KEY,
                    action_description TEXT NOT NULL,
                    timestamp DATETIME NOT NULL
                );";

            using (var cmd = new MySqlCommand(createTasksTable, conn))
            {
                cmd.ExecuteNonQuery();
            }
            using (var cmd = new MySqlCommand(createLogTable, conn))
            {
                cmd.ExecuteNonQuery();
            }
        }

        private void InitializeSqlite()
        {
            try
            {
                using (var conn = new SqliteConnection(sqliteConnectionString))
                {
                    conn.Open();
                    string createTasksTable = @"
                        CREATE TABLE IF NOT EXISTS tasks (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            title TEXT NOT NULL,
                            description TEXT,
                            reminder_date TEXT,
                            is_completed INTEGER DEFAULT 0
                        );";

                    string createLogTable = @"
                        CREATE TABLE IF NOT EXISTS activity_log (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            action_description TEXT NOT NULL,
                            timestamp TEXT NOT NULL
                        );";

                    using (var cmd = new SqliteCommand(createTasksTable, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                    using (var cmd = new SqliteCommand(createLogTable, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
                LogActionToConsole("Database: SQLite database initialized.");
            }
            catch (Exception ex)
            {
                LogActionToConsole($"Database: SQLite initialization failed! {ex.Message}");
            }
        }

        private void LogActionToConsole(string message)
        {
            System.Diagnostics.Debug.WriteLine(message);
        }

        // ==========================================
        // CRUD Operations for Tasks
        // ==========================================

        public int AddTask(string title, string description, DateTime? reminderDate)
        {
            int insertedId = 0;
            if (useSqlite)
            {
                using (var conn = new SqliteConnection(sqliteConnectionString))
                {
                    conn.Open();
                    string query = "INSERT INTO tasks (title, description, reminder_date, is_completed) VALUES (@title, @desc, @reminder, 0); SELECT last_insert_rowid();";
                    using (var cmd = new SqliteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@title", title);
                        cmd.Parameters.AddWithValue("@desc", description);
                        cmd.Parameters.AddWithValue("@reminder", reminderDate.HasValue ? (object)reminderDate.Value.ToString("yyyy-MM-dd HH:mm:ss") : DBNull.Value);
                        insertedId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            else
            {
                using (var conn = new MySqlConnection(mysqlConnectionString))
                {
                    conn.Open();
                    string query = "INSERT INTO tasks (title, description, reminder_date, is_completed) VALUES (@title, @desc, @reminder, 0); SELECT LAST_INSERT_ID();";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@title", title);
                        cmd.Parameters.AddWithValue("@desc", description);
                        cmd.Parameters.AddWithValue("@reminder", reminderDate.HasValue ? (object)reminderDate.Value : DBNull.Value);
                        insertedId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            LogActivity($"Task Added: '{title}'" + (reminderDate.HasValue ? $" (Reminder set for {reminderDate.Value:yyyy-MM-dd})" : ""));
            return insertedId;
        }

        public void UpdateTaskReminder(int taskId, DateTime reminderDate)
        {
            if (useSqlite)
            {
                using (var conn = new SqliteConnection(sqliteConnectionString))
                {
                    conn.Open();
                    string query = "UPDATE tasks SET reminder_date = @reminder WHERE id = @id;";
                    using (var cmd = new SqliteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@reminder", reminderDate.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmd.Parameters.AddWithValue("@id", taskId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            else
            {
                using (var conn = new MySqlConnection(mysqlConnectionString))
                {
                    conn.Open();
                    string query = "UPDATE tasks SET reminder_date = @reminder WHERE id = @id;";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@reminder", reminderDate);
                        cmd.Parameters.AddWithValue("@id", taskId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            // Find task title first for log
            var tasks = GetAllTasks();
            var task = tasks.Find(t => t.Id == taskId);
            string taskTitle = task != null ? task.Title : "Unknown";
            LogActivity($"Reminder set: '{taskTitle}' on {reminderDate:yyyy-MM-dd HH:mm}");
        }

        public List<CybersecurityTask> GetAllTasks()
        {
            var tasks = new List<CybersecurityTask>();
            if (useSqlite)
            {
                using (var conn = new SqliteConnection(sqliteConnectionString))
                {
                    conn.Open();
                    string query = "SELECT id, title, description, reminder_date, is_completed FROM tasks;";
                    using (var cmd = new SqliteCommand(query, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int id = reader.GetInt32(0);
                                string title = reader.GetString(1);
                                string description = reader.IsDBNull(2) ? "" : reader.GetString(2);
                                DateTime? reminderDate = null;
                                if (!reader.IsDBNull(3))
                                {
                                    if (DateTime.TryParse(reader.GetString(3), out DateTime parsedDate))
                                    {
                                        reminderDate = parsedDate;
                                    }
                                }
                                bool isCompleted = reader.GetInt32(4) == 1;

                                tasks.Add(new CybersecurityTask(id, title, description, reminderDate, isCompleted));
                            }
                        }
                    }
                }
            }
            else
            {
                using (var conn = new MySqlConnection(mysqlConnectionString))
                {
                    conn.Open();
                    string query = "SELECT id, title, description, reminder_date, is_completed FROM tasks;";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int id = reader.GetInt32(0);
                                string title = reader.GetString(1);
                                string description = reader.IsDBNull(2) ? "" : reader.GetString(2);
                                DateTime? reminderDate = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3);
                                bool isCompleted = reader.GetBoolean(4);

                                tasks.Add(new CybersecurityTask(id, title, description, reminderDate, isCompleted));
                            }
                        }
                    }
                }
            }
            return tasks;
        }

        public void DeleteTask(int taskId)
        {
            string taskTitle = "";
            // Find task title first for log
            var tasks = GetAllTasks();
            var task = tasks.Find(t => t.Id == taskId);
            if (task != null) taskTitle = task.Title;

            if (useSqlite)
            {
                using (var conn = new SqliteConnection(sqliteConnectionString))
                {
                    conn.Open();
                    string query = "DELETE FROM tasks WHERE id = @id;";
                    using (var cmd = new SqliteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", taskId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            else
            {
                using (var conn = new MySqlConnection(mysqlConnectionString))
                {
                    conn.Open();
                    string query = "DELETE FROM tasks WHERE id = @id;";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", taskId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            if (!string.IsNullOrEmpty(taskTitle))
            {
                LogActivity($"Task Deleted: '{taskTitle}'");
            }
        }

        public void ToggleTaskCompleted(int taskId, bool isCompleted)
        {
            string taskTitle = "";
            var tasks = GetAllTasks();
            var task = tasks.Find(t => t.Id == taskId);
            if (task != null) taskTitle = task.Title;

            if (useSqlite)
            {
                using (var conn = new SqliteConnection(sqliteConnectionString))
                {
                    conn.Open();
                    string query = "UPDATE tasks SET is_completed = @isCompleted WHERE id = @id;";
                    using (var cmd = new SqliteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@isCompleted", isCompleted ? 1 : 0);
                        cmd.Parameters.AddWithValue("@id", taskId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            else
            {
                using (var conn = new MySqlConnection(mysqlConnectionString))
                {
                    conn.Open();
                    string query = "UPDATE tasks SET is_completed = @isCompleted WHERE id = @id;";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@isCompleted", isCompleted);
                        cmd.Parameters.AddWithValue("@id", taskId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            if (!string.IsNullOrEmpty(taskTitle))
            {
                LogActivity($"Task Completed Toggled: '{taskTitle}' (Status: {(isCompleted ? "Completed" : "Active")})");
            }
        }

        // ==========================================
        // CRUD Operations for Activity Log
        // ==========================================

        public void LogActivity(string description)
        {
            try
            {
                if (useSqlite)
                {
                    using (var conn = new SqliteConnection(sqliteConnectionString))
                    {
                        conn.Open();
                        string query = "INSERT INTO activity_log (action_description, timestamp) VALUES (@desc, @time);";
                        using (var cmd = new SqliteCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@desc", description);
                            cmd.Parameters.AddWithValue("@time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                else
                {
                    using (var conn = new MySqlConnection(mysqlConnectionString))
                    {
                        conn.Open();
                        string query = "INSERT INTO activity_log (action_description, timestamp) VALUES (@desc, @time);";
                        using (var cmd = new MySqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@desc", description);
                            cmd.Parameters.AddWithValue("@time", DateTime.Now);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogActionToConsole($"Database: Failed to write activity log. {ex.Message}");
            }
        }

        public List<ActivityLogEntry> GetRecentActivityLogs(int count = 10)
        {
            var logs = new List<ActivityLogEntry>();
            try
            {
                if (useSqlite)
                {
                    using (var conn = new SqliteConnection(sqliteConnectionString))
                    {
                        conn.Open();
                        string query = $"SELECT action_description, timestamp FROM activity_log ORDER BY id DESC LIMIT {count};";
                        using (var cmd = new SqliteCommand(query, conn))
                        {
                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    string desc = reader.GetString(0);
                                    DateTime timestamp = DateTime.Now;
                                    if (DateTime.TryParse(reader.GetString(1), out DateTime parsedTime))
                                    {
                                        timestamp = parsedTime;
                                    }
                                    logs.Add(new ActivityLogEntry(desc, timestamp));
                                }
                            }
                        }
                    }
                }
                else
                {
                    using (var conn = new MySqlConnection(mysqlConnectionString))
                    {
                        conn.Open();
                        string query = $"SELECT action_description, timestamp FROM activity_log ORDER BY id DESC LIMIT {count};";
                        using (var cmd = new MySqlCommand(query, conn))
                        {
                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    string desc = reader.GetString(0);
                                    DateTime timestamp = reader.GetDateTime(1);
                                    logs.Add(new ActivityLogEntry(desc, timestamp));
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogActionToConsole($"Database: Failed to retrieve activity logs. {ex.Message}");
            }
            return logs;
        }

        public bool IsSqliteActive() => useSqlite;
    }

    public class CybersecurityTask
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime? ReminderDate { get; set; }
        public bool IsCompleted { get; set; }

        public CybersecurityTask(int id, string title, string description, DateTime? reminderDate, bool isCompleted)
        {
            Id = id;
            Title = title;
            Description = description;
            ReminderDate = reminderDate;
            IsCompleted = isCompleted;
        }
    }

    public class ActivityLogEntry
    {
        public string Description { get; set; }
        public DateTime Timestamp { get; set; }

        public ActivityLogEntry(string description, DateTime timestamp)
        {
            Description = description;
            Timestamp = timestamp;
        }

        public override string ToString()
        {
            return $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] {Description}";
        }
    }
}
