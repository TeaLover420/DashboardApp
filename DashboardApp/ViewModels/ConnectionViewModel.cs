using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DashboardApp.Models;
using DashboardApp.Services;
using System.Windows;

namespace DashboardApp.ViewModels
{
    public partial class ConnectionViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly Window _window;

        [ObservableProperty]
        private DbConnectionSettings _settings;

        [ObservableProperty]
        private string _statusMessage = "";

        public ConnectionViewModel(DatabaseService databaseService, Window window)
        {
            _databaseService = databaseService;
            _window = window;
            Settings = _databaseService.LoadSettings();
        }

        [RelayCommand]
        private void TestConnection()
        {
            var result = _databaseService.TestConnection(Settings);
            StatusMessage = result.IsSuccess ? result.ErrorMessage : $"Ошибка: {result.ErrorMessage}";
        }

        [RelayCommand]
        private void Save()
        {
            var result = _databaseService.TestConnection(Settings);
            if (result.IsSuccess)
            {
                _databaseService.SaveSettings(Settings);
                _window.DialogResult = true;
                _window.Close();
            }
            else
            {
                StatusMessage = "Нельзя сохранить: " + result.ErrorMessage;
            }
        }
    }
}