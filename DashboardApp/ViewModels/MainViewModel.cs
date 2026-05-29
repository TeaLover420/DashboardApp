using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DashboardApp.Models;
using DashboardApp.Services;
using DashboardApp.Views;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace DashboardApp.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly DashboardDataService _dataService;

        [ObservableProperty] private UserRole _currentUserRole = UserRole.Analyst;
        [ObservableProperty] private bool _isAdminVisible;
        [ObservableProperty] private bool _isAnalystVisible = true;
        [ObservableProperty] private string _lastUpdateStatus = "Данные не загружены";
        [ObservableProperty] private decimal _totalRevenue;
        [ObservableProperty] private ISeries[] _pieSeries = Array.Empty<ISeries>();

        [ObservableProperty] private string? _selectedCategory;

        public List<string> Categories { get; private set; } = new();

        public MainViewModel()
        {
            _databaseService = new DatabaseService();
            _dataService = new DashboardDataService(_databaseService);

            var savedSettings = _databaseService.LoadSettings();
            _databaseService.UpdateConnectionString(savedSettings);

            if (_databaseService.TestConnection(savedSettings).IsSuccess)
            {
                LoadInitialData();
            }
            else
            {
                LastUpdateStatus = "Не удалось подключиться к БД";
            }
        }

        private void LoadInitialData()
        {
            LoadCategoriesForFilter();
            LoadDashboardData();
        }

        private void LoadCategoriesForFilter()
        {
            try
            {
                Categories = _dataService.GetAllCategories();
                OnPropertyChanged(nameof(Categories));
            }
            catch { }
        }

        partial void OnSelectedCategoryChanged(string? value) => LoadDashboardData();

        private void LoadDashboardData()
        {
            try
            {
                TotalRevenue = _dataService.GetTotalRevenue(category: SelectedCategory);

                var categoryData = _dataService.GetRevenueByCategory(category: SelectedCategory);

                var sortedData = categoryData.OrderByDescending(x => x.Value).Take(5).ToList();

                var colors = new[] { SKColors.Red, SKColors.DodgerBlue, SKColors.LimeGreen, SKColors.Orange, SKColors.MediumPurple };

                var seriesList = new List<ISeries>();
                int colorIndex = 0;

                foreach (var kvp in sortedData)
                {
                    var series = new PieSeries<decimal>
                    {
                        Name = kvp.Key,
                        Values = new[] { kvp.Value },
                        InnerRadius = 0,
                        Pushout = 8,
                        Fill = new SolidColorPaint(colors[colorIndex % colors.Length]),
                        DataLabelsPaint = null,
                        MiniatureShapeSize = 28,
                    };

                    seriesList.Add(series);
                    colorIndex++;
                }

                PieSeries = seriesList.ToArray();
            }
            catch (Exception ex)
            {
                LastUpdateStatus = "Ошибка загрузки данных";
                Console.WriteLine($"ОШИБКА LoadDashboardData: {ex.Message}");
            }
        }

        [RelayCommand]
        private void SwitchRole(string role)
        {
            if (role == "Admin")
            {
                CurrentUserRole = UserRole.Administrator;
                IsAdminVisible = true;
                IsAnalystVisible = false;
            }
            else
            {
                CurrentUserRole = UserRole.Analyst;
                IsAdminVisible = false;
                IsAnalystVisible = true;
            }
        }

        [RelayCommand]
        private void OpenConnectionSettings()
        {
            var win = new ConnectionWindow(_databaseService) { Owner = Application.Current.MainWindow };
            if (win.ShowDialog() == true)
            {
                LoadDashboardData();
                LastUpdateStatus = $"Настройки обновлены: {DateTime.Now:HH:mm:ss}";
            }
        }

        [RelayCommand]
        private void RefreshData()
        {
            LoadDashboardData();
            LastUpdateStatus = $"Обновлено: {DateTime.Now:HH:mm:ss}";
        }

        [RelayCommand]
        private void ResetFilters()
        {
            SelectedCategory = null;
            LoadDashboardData();
            LastUpdateStatus = "Фильтры сброшены";
        }

        [RelayCommand]
        private void ExitApplication() => Application.Current.Shutdown();
    }
}