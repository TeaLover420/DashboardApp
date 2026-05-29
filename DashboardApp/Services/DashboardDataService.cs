using System;
using System.Collections.Generic;
using Npgsql;
using DashboardApp.Models;

namespace DashboardApp.Services
{
    public class DashboardDataService
    {
        private readonly DatabaseService _dbConfigService;

        public DashboardDataService(DatabaseService dbConfigService)
        {
            _dbConfigService = dbConfigService;
        }

        private string GetConnectionString()
        {
            var settings = _dbConfigService.LoadSettings();
            return $"Host={settings.Host};Port={settings.Port};Database={settings.Database};" +
                   $"Username={settings.Username};Password={settings.Password};";
        }

        // ====================== ОБЩАЯ ВЫРУЧКА ======================
        public decimal GetTotalRevenue(string? period = null, string? category = null)
        {
            using var conn = new NpgsqlConnection(GetConnectionString());
            conn.Open();

            string query = @"
                SELECT SUM(Amount) 
                FROM amazon_sales 
                WHERE Status != 'Cancelled'";

            var conditions = new List<string>();
            var parameters = new List<NpgsqlParameter>();

            // Фильтр по категории
            if (!string.IsNullOrWhiteSpace(category))
            {
                conditions.Add("Category = @category");
                parameters.Add(new NpgsqlParameter("@category", category));
            }

            // Фильтр по периоду
            if (!string.IsNullOrWhiteSpace(period))
            {
                DateTime now = DateTime.Now;
                DateTime startDate = period switch
                {
                    "Сегодня" => now.Date,
                    "Эта неделя" => now.AddDays(-7),
                    "Этот месяц" => new DateTime(now.Year, now.Month, 1),
                    "Этот год" => new DateTime(now.Year, 1, 1),
                    _ => DateTime.MinValue
                };

                if (startDate != DateTime.MinValue)
                {
                    conditions.Add("Date >= @startDate");
                    parameters.Add(new NpgsqlParameter("@startDate", startDate));
                }
            }

            if (conditions.Count > 0)
            {
                query += " AND " + string.Join(" AND ", conditions);
            }

            using var cmd = new NpgsqlCommand(query, conn);
            cmd.Parameters.AddRange(parameters.ToArray());

            var result = cmd.ExecuteScalar();
            return result != DBNull.Value ? Convert.ToDecimal(result) : 0m;
        }

        // ====================== ВЫРУЧКА ПО КАТЕГОРИЯМ ======================
        public Dictionary<string, decimal> GetRevenueByCategory(string? period = null, string? category = null)
        {
            var data = new Dictionary<string, decimal>();

            using var conn = new NpgsqlConnection(GetConnectionString());
            conn.Open();

            string query = @"
                SELECT Category, SUM(Amount) as Total 
                FROM amazon_sales 
                WHERE Status != 'Cancelled'";

            var conditions = new List<string>();
            var parameters = new List<NpgsqlParameter>();

            if (!string.IsNullOrWhiteSpace(category))
            {
                conditions.Add("Category = @category");
                parameters.Add(new NpgsqlParameter("@category", category));
            }

            if (!string.IsNullOrWhiteSpace(period))
            {
                DateTime now = DateTime.Now;
                DateTime startDate = period switch
                {
                    "Сегодня" => now.Date,
                    "Эта неделя" => now.AddDays(-7),
                    "Этот месяц" => new DateTime(now.Year, now.Month, 1),
                    "Этот год" => new DateTime(now.Year, 1, 1),
                    _ => DateTime.MinValue
                };

                if (startDate != DateTime.MinValue)
                {
                    conditions.Add("Date >= @startDate");
                    parameters.Add(new NpgsqlParameter("@startDate", startDate));
                }
            }

            if (conditions.Count > 0)
            {
                query += " AND " + string.Join(" AND ", conditions);
            }

            query += @"
                GROUP BY Category 
                ORDER BY Total DESC 
                LIMIT 5;";

            using var cmd = new NpgsqlCommand(query, conn);
            cmd.Parameters.AddRange(parameters.ToArray());

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string cat = reader.GetString(0);
                decimal total = reader.GetDecimal(1);
                data[cat] = total;
            }

            return data;
        }

        // ====================== СПИСОК КАТЕГОРИЙ ДЛЯ ФИЛЬТРА ======================
        public List<string> GetAllCategories()
        {
            var categories = new List<string>();

            try
            {
                using var conn = new NpgsqlConnection(GetConnectionString());
                conn.Open();

                string query = @"
                    SELECT DISTINCT Category 
                    FROM amazon_sales 
                    WHERE Status != 'Cancelled' 
                    ORDER BY Category;";

                using var cmd = new NpgsqlCommand(query, conn);
                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    categories.Add(reader.GetString(0));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения категорий: {ex.Message}");
            }

            return categories;
        }
    }
}