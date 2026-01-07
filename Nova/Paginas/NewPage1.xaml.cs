
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Nova.Service; // ApiService

namespace Nova.paginas
{
    public partial class NewPage1 : ContentPage
    {
        private readonly ApiService _api;

        // Recibe ApiService por DI (regístralo en MauiProgram)
        public NewPage1(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        // Evento para el botón Iniciar Sesión
        private async void OnLoginClicked(object sender, EventArgs e)
        {
            if (this.FindByName<Button>("LoginButton") is Button btn)
                btn.IsEnabled = false;

            string correo = CorreoEntry.Text?.Trim() ?? string.Empty;
            string password = PasswordEntry.Text ?? string.Empty;

            if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(password))
            {
                await DisplayAlert("Error", "Por favor, ingrese correo y contraseña.", "OK");
                if (this.FindByName<Button>("LoginButton") is Button btn2) btn2.IsEnabled = true;
                return;
            }

            // Validar formato de correo
            if (!Regex.IsMatch(correo, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                await DisplayAlert("Error", "Ingrese un correo válido.", "OK");
                if (this.FindByName<Button>("LoginButton") is Button btn3) btn3.IsEnabled = true;
                return;
            }

            try
            {
                // Llamar a la API: { email, password }
                var resp = await _api.LoginAsync(correo, password);

                // Dentro de OnLoginClicked...

                if (resp is not null && !string.IsNullOrWhiteSpace(resp.Token))
                {
                    await DisplayAlert("Éxito", $"Bienvenido {correo}", "OK");


                    // Lo mandamos al HomePage (Menú Principal) pasándole la conexión (_api)
                    var home = new Nova.Paginas.HomePage(_api);

                    // Cambiamos la pantalla principal para que no pueda volver atrás al login
                    Application.Current.MainPage = new NavigationPage(home);
                }
            }
            catch (HttpRequestException httpEx)
            {
                await DisplayAlert("Error de red", httpEx.Message, "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
            finally
            {
                if (this.FindByName<Button>("LoginButton") is Button btn4)
                    btn4.IsEnabled = true;
            }
        }

        // Evento para el botón Registrarse
        private async void OnRegisterClicked(object sender, EventArgs e)
        {
            // Resolver la página por DI para que reciba ApiService
            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.paginas.RegistroPage>();
            if (page is not null)
                await Navigation.PushAsync(page);
            else
                await DisplayAlert("Error", "No se pudo abrir la página de registro.", "OK");
        }

        // (Opcional) Si quieres intentar sesión automáticamente si ya hay token guardado:
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            var ok = await _api.TryApplySavedTokenAsync();
            if (ok)
            {
                // Ya hay token, navegar directo a Home
                // await Shell.Current.GoToAsync("//home");

                var sp = Application.Current?.Handler?.MauiContext?.Services;
                var page = sp?.GetService<Nova.MainPage>();
                if (page is not null)
                    await Navigation.PushAsync(page);

            }
        }
    }
}

