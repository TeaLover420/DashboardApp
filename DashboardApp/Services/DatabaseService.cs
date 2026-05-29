using System;
using System.IO;
using System.Text.Json;
using Npgsql;
using DashboardApp.Models;

namespace DashboardApp.Services
{
    public class DatabaseService
    {
        private static readonly string ConfigPath =
            Path.Combine(AppContext.BaseDirectory, "db_config.json");

        private string _connectionString = "";

        public DbConnectionSettings LoadSettings()
        {
            if (!File.Exists(ConfigPath))
            {
                SaveEmptySettings();
                return new DbConnectionSettings();
            }

            try
            {
                string json = File.ReadAllText(ConfigPath);
                var encryptedSettings = JsonSerializer.Deserialize<DbConnectionSettings>(json);

                if (encryptedSettings == null)
                    return new DbConnectionSettings();

                return new DbConnectionSettings
                {
                    Host = EncryptionService.Decrypt(encryptedSettings.Host),
                    Port = encryptedSettings.Port,
                    Database = EncryptionService.Decrypt(encryptedSettings.Database),
                    Username = EncryptionService.Decrypt(encryptedSettings.Username),
                    Password = EncryptionService.Decrypt(encryptedSettings.Password)
                };
            }
            catch
            {
                return new DbConnectionSettings();
            }
        }

        private void SaveEmptySettings()
        {
            var emptySettings = new DbConnectionSettings();
            SaveSettings(emptySettings);
        }

        public void SaveSettings(DbConnectionSettings settings)
        {
            try
            {
                var encryptedSettings = new DbConnectionSettings
                {
                    Host = EncryptionService.Encrypt(settings.Host ?? ""),
                    Port = settings.Port,
                    Database = EncryptionService.Encrypt(settings.Database ?? ""),
                    Username = EncryptionService.Encrypt(settings.Username ?? ""),
                    Password = EncryptionService.Encrypt(settings.Password ?? "")
                };

                string json = JsonSerializer.Serialize(encryptedSettings, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                File.WriteAllText(ConfigPath, json);
                UpdateConnectionString(settings);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка сохранения настроек: {ex.Message}");
            }
        }

        public (bool IsSuccess, string ErrorMessage) TestConnection(DbConnectionSettings settings)
        {
            if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.Database))
                return (false, "Не заполнены обязательные поля (Хост и База данных)");

            string connStr = $"Host={settings.Host};Port={settings.Port};Database={settings.Database};" +
                             $"Username={settings.Username};Password={settings.Password};" +
                             $"Timeout=10;Include Error Detail=true;";

            try
            {
                using var conn = new NpgsqlConnection(connStr);
                conn.Open();
                return (true, "Успешно: Подключение установлено!");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка подключения: {ex.Message}");
            }
        }

        public void UpdateConnectionString(DbConnectionSettings settings)
        {
            _connectionString = $"Host={settings.Host};Port={settings.Port};Database={settings.Database};" +
                                $"Username={settings.Username};Password={settings.Password};";
        }
    }
}