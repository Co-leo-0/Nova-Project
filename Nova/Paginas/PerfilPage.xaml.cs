
using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Nova.Service; // ApiService

namespace Nova.paginas
{
    public partial class PerfilPage : ContentPage
    {
        private readonly ApiService _apiService;

        // Recibe ApiService por DI
        public PerfilPage(ApiService service)
        {
            InitializeComponent();
            _apiService = service;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // 1) Si hay token guardado, aplícalo al HttpClient (mantener sesión)
            var hasToken = await _apiService.TryApplySavedTokenAsync();
            if (!hasToken)
            {
                await DisplayAlert("Sesión", "No has iniciado sesión.", "OK");
                // Navegar a login
                var sp = Application.Current?.Handler?.MauiContext?.Services;
                var loginPage = sp?.GetService<Nova.paginas.NewPage1>();
                if (loginPage is not null)
                    await Navigation.PushAsync(loginPage);
                else
                    await Navigation.PushAsync(new NewPage1(_apiService)); // fallback si no está DI
                return;
            }

            // 2) Cargar perfil desde la API
            await CargarPerfilAsync();
        }

        private async Task CargarPerfilAsync()
        {
            try
            {
                var perfil = await _apiService.GetPerfilAsync(); // { Nombre, Email, Puntos }
                if (perfil is null)
                {
                    await DisplayAlert("Error", "No se pudo obtener el perfil.", "OK");
                    return;
                }

                // (Opcional) Número de miembro: lo generamos con formato #XXXX a partir de puntos o hash simple
                // Si tu API te devuelve el ID de usuario, úsalo aquí. Por ahora lo derivamos con un hash simple.
                var numeroMiembro = $"#{Math.Abs((perfil.Email ?? "").GetHashCode() % 100000):D5}";

                // (Opcional) Fecha de registro: si no viene en la API, mostramos la fecha local actual como placeholder
                var fechaRegistro = DateTime.Now.ToString("dd/MM/yyyy");

                // Enlazar a la vista (tu XAML debe tener Labels con {Binding ...})
                BindingContext = new PerfilVm
                {
                    Nombre = perfil.Nombre,
                    NumeroMiembro = numeroMiembro,
                    Correo = perfil.Email,
                    FechaRegistro = fechaRegistro,
                    Puntos = perfil.Puntos
                };
            }
            catch (HttpRequestException httpEx)
            {
                await DisplayAlert("Error de red", httpEx.Message, "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
        }

        // ============================
        // ======= Navegación =========
        // ============================
        private async void OnStarClicked(object sender, EventArgs e)
        {
            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.paginas.FavoritosPage>();
            if (page is not null) await Navigation.PushAsync(page);
            else await Navigation.PushAsync(new FavoritosPage(_apiService));
        }

        private async void OnQrClicked(object sender, EventArgs e)
        {

            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.MainPage>();
            if (page is not null)
                await Navigation.PushAsync(page);
            else
                await DisplayAlert("Error", "No se pudo abrir la página de QR.", "OK");
            // Página QR
        }

        private async void OnHomeClicked(object sender, EventArgs e)
        {
            var sp = Application.Current?.Handler?.MauiContext?.Services;

            // OJO AQUÍ: Debe decir "Paginas" con P Mayúscula para coincidir con el registro
            var page = sp?.GetService<Nova.Paginas.HomePage>();

            if (page != null)
            {
                await Navigation.PushAsync(page);
            }
            else
            {
                // Si no la encuentra, te avisa (útil para pruebas)
                await DisplayAlert("Error", "No encuentro la HomePage (Nova.Paginas)", "OK");
            }
        }

        private async void OnCartClicked(object sender, EventArgs e)
        {
            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.paginas.CarritoPage>();
            if (page is not null) await Navigation.PushAsync(page);
            else await Navigation.PushAsync(new CarritoPage(_apiService));
        }

        private async void OnProfileClicked(object sender, EventArgs e)
        {
            await DisplayAlert("Info", "Ya estás en Perfil.", "OK");
        }

        private async void OnLogoutClicked(object sender, EventArgs e)
        {
            await _apiService.LogoutAsync();
            await DisplayAlert("Sesión", "Has cerrado sesión.", "OK");
            Application.Current!.MainPage = new NavigationPage(new Nova.paginas.PerfilPage(_apiService));

        }
    }

    // ViewModel simple para el BindingContext
    public class PerfilVm
    {
        public string Nombre { get; set; } = "";
        public string NumeroMiembro { get; set; } = "";
        public string Correo { get; set; } = "";
        public string FechaRegistro { get; set; } = "";
        public int Puntos { get; set; }
    }
}
