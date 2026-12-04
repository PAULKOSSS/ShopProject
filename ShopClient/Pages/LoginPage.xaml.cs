using ShopClient.Models;
using ShopClient.Services;
using System;
using System.Windows;
using System.Windows.Controls;

namespace ShopClient.Pages
{
    public partial class LoginPage : Page
    {
        private bool _isRegisterMode = false;

        public LoginPage()
        {
            InitializeComponent();
        }

        private void BtnSwitchMode_Click(object sender, RoutedEventArgs e)
        {
            _isRegisterMode = !_isRegisterMode;
            if (_isRegisterMode)
            {
                TxtTitle.Text = "Регистрация";
                PanelRegisterExtra.Visibility = Visibility.Visible;
                BtnSubmit.Content = "Зарегистрироваться";
                BtnSwitchMode.Content = "Уже есть аккаунт? Войти";
            }
            else
            {
                TxtTitle.Text = "Вход в GMWOG";
                PanelRegisterExtra.Visibility = Visibility.Collapsed;
                BtnSubmit.Content = "Войти";
                BtnSwitchMode.Content = "Нет аккаунта? Зарегистрироваться";
            }
        }

        private async void BtnSubmit_Click(object sender, RoutedEventArgs e)
        {
            string login = TxtLogin.Text.Trim();
            string password = PwdPassword.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            BtnSubmit.IsEnabled = false;
            try
            {
                if (_isRegisterMode)
                {
                    string confirm = PwdConfirm.Password;
                    string phone = TxtPhone.Text.Trim();
                    string? address = string.IsNullOrWhiteSpace(TxtAddress.Text) ? null : TxtAddress.Text.Trim();

                    if (password != confirm)
                    {
                        MessageBox.Show("Пароли не совпадают!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    if (string.IsNullOrWhiteSpace(phone))
                    {
                        MessageBox.Show("Укажите номер телефона.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    var regError = await ApiService.RegisterAsync(new RegisterRequest(login, password, confirm, phone, address));
                    if (regError != null)
                    {
                        MessageBox.Show(regError, "Ошибка регистрации", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    MessageBox.Show("Регистрация прошла успешно! Выполняется вход...", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                // Вход (и после успешной регистрации тоже сразу входим)
                var loginError = await ApiService.LoginAsync(login, password);
                if (loginError != null)
                {
                    MessageBox.Show(loginError, "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                MainWindow.Instance.UpdateHeaderState();
                MainWindow.Instance.NavigateTo(new CatalogPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось связаться с сервером. Убедитесь, что ShopApi запущен.\n\nДетали: {ex.Message}",
                    "Ошибка сети", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnSubmit.IsEnabled = true;
            }
        }

        private void BtnGuest_Click(object sender, RoutedEventArgs e)
        {
            UserSession.Clear();
            MainWindow.Instance.UpdateHeaderState();
            MainWindow.Instance.NavigateTo(new CatalogPage());
        }
    }
}