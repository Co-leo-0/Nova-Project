using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using ZXing.Net.Maui;
using Nova.Service; // ApiService
using Nova.paginas;
using Nova.Paginas;

namespace Nova
{
    // Esta clase gestiona la lectura de códigos QR, la validación de duplicados
    // y la comunicación con la API para registrar puntos.
    public partial class MainPage : ContentPage
    {
        private readonly ApiService _api;

        // Variables para control de "Debounce" (evitar lecturas múltiples instantáneas)
        private string? _ultimoCodigo;
        private DateTime _ultimoEnvio = DateTime.MinValue;
        private readonly TimeSpan _debounce = TimeSpan.FromSeconds(2);

        // Inyección de dependencias del servicio API en el constructor
        public MainPage(ApiService service)
        {
            InitializeComponent();
            _api = service;

            // Configuración de las opciones de lectura (Solo QR, rotación automática)
            cameraView.Options = new BarcodeReaderOptions
            {
                Formats = BarcodeFormat.QrCode,
                AutoRotate = true,
                Multiple = false
            };
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // Activamos la detección de cámara al entrar a la vista para ahorrar recursos
            if (cameraView != null)
                cameraView.IsDetecting = true;
            // Verificamos la persistencia del Token de autenticación
            var hasToken = await _api.TryApplySavedTokenAsync();
            if (!hasToken)
            {
                await DisplayAlert("Sesión requerida", "Inicia sesión para escanear y cargar tus puntos.", "OK");

                // Redirección al Login si no hay token válido
                var sp = Application.Current?.Handler?.MauiContext?.Services;
                var loginPage = sp?.GetService<Nova.paginas.NewPage1>();
                if (loginPage is not null)
                    await Navigation.PushAsync(loginPage);
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            // Desactivamos la cámara al salir de la vista para liberar hardware
            if (cameraView != null)
                cameraView.IsDetecting = false;
        }

        // --- LÓGICA DE DETECCIÓN DE CÓDIGOS ---
        private async void OnBarcodesDetected(object sender, BarcodeDetectionEventArgs e)
        {
            var result = e.Results?.FirstOrDefault();
            if (result == null) return;

            var codigo = result.Value?.Trim();
            if (string.IsNullOrWhiteSpace(codigo)) return;

            // Implementación de patrón Debounce:
            // Filtra lecturas repetidas si ocurren en menos de 2 segundos
            var ahora = DateTime.UtcNow;
            if (_ultimoCodigo == codigo && (ahora - _ultimoEnvio) < _debounce)
                return;

            _ultimoCodigo = codigo;
            _ultimoEnvio = ahora;

            // === AQUÍ EMPIEZA LA MAGIA ===
            // Las actualizaciones de UI y Navegación deben ejecutarse en el Hilo Principal
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                // Feedback visual inmediato al usuario
                resultLabel.Text = $"Contenido QR: {codigo}";

                // Llamada asíncrona al Backend para registrar el código
                try
                {
                    var ok = await _api.EnviarScanAsync(codigo);

                    if (ok)
                    {
                        await DisplayAlert("Escaneo exitoso", "Se registró tu QR y sumaste puntos.", "OK");

                        // Navegación hacia el historial (FavoritosPage) tras éxito
                        var sp = Application.Current?.Handler?.MauiContext?.Services;
                        var favoritosPage = sp?.GetService<Nova.paginas.FavoritosPage>();

                        if (favoritosPage is not null)
                            await Navigation.PushAsync(favoritosPage);
                        else
                            await Navigation.PushAsync(new FavoritosPage(_api));
                    }
                    else
                    {
                        await DisplayAlert("Error", "No se pudo registrar el escaneo. Verifica si el código es válido.", "OK");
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
            });
        }

        // ============================
        // ======= Navegación =========
        // ============================
        private async void OnStarClicked(object sender, EventArgs e)
        {
            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.paginas.FavoritosPage>();
            if (page is not null) await Navigation.PushAsync(page);
            else await Navigation.PushAsync(new FavoritosPage(_api));
        }

        private async void OnQrClicked(object sender, EventArgs e)
        {
            await DisplayAlert("Info", "Ya estás en la página de inicio (QR).", "OK");
        }

        private async void OnHomeClicked(object sender, EventArgs e)
        {
            var sp = Application.Current?.Handler?.MauiContext?.Services;

            // Se escribe "Paginas" con P Mayúscula para coincidir con el registro
            var page = sp?.GetService<Nova.Paginas.HomePage>();

            if (page != null)
            {
                await Navigation.PushAsync(page);
            }
            else
            {
                await DisplayAlert("Error", "No encuentro la HomePage (Nova.Paginas)", "OK");
            }
        }

        private async void OnCartClicked(object sender, EventArgs e)
        {
            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.paginas.CarritoPage>();
            if (page is not null) await Navigation.PushAsync(page);
            else await Navigation.PushAsync(new CarritoPage(_api));
        }

        private async void OnProfileClicked(object sender, EventArgs e)
        {
            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.paginas.PerfilPage>();
            if (page is not null) await Navigation.PushAsync(page);
            else await Navigation.PushAsync(new PerfilPage(_api));
        }
    }
}
