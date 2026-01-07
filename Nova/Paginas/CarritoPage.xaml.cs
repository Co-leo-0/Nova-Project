using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Nova.Service; // ApiService
using System.Collections.ObjectModel;

namespace Nova.paginas
{
    public partial class CarritoPage : ContentPage
    {
        private readonly ApiService _api;

        // Inyección de dependencias del servicio API
        public CarritoPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        // Se ejecuta al iniciar la página para cargar los datos del servidor
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CargarTienda();
        }

        // --- CARGAR RECOMPENSAS ---
        private async Task CargarTienda()
        {
            try
            {
                // Pide la lista de productos/cupones a la Base de Datos
                var listaPremios = await _api.GetRecompensasAsync();

                if (listaPremios != null && listaPremios.Count > 0)
                {
                    cvRecompensas.ItemsSource = listaPremios;
                }
                else
                {
                    await DisplayAlert("Tienda Vacía", "No hay recompensas disponibles por ahora.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", "No se pudo conectar a la tienda: " + ex.Message, "OK");
            }
        }

        // Evento que gestiona el canje de puntos por un producto seleccionado
        private async void OnCanjearClicked(object sender, EventArgs e)
        {
            var boton = sender as Button;

            // Obtenemos el ID oculto en el CommandParameter
            if (boton?.CommandParameter is int idRecompensa)
            {
                // Preguntar confirmación
                bool confirmar = await DisplayAlert("Confirmar Canje",
                    "¿Deseas gastar tus puntos en esta recompensa?", "Sí, Canjear", "Cancelar");

                if (!confirmar) return;

                // Llamar a la API para procesar el canje
                bool exito = await _api.CanjearRecompensaAsync(idRecompensa);

                // Dentro de OnCanjearClicked...
                if (exito)
                {
                    // Generamos un código aleatorio
                    var random = new Random();
                    string codigoCanje = $"NOVA-{DateTime.Now:MMdd}-{random.Next(100000, 999999)}";

                    await DisplayAlert("¡CANJE EXITOSO! 🎉",
                        $"Tu cupón es:\n\n🔥 {codigoCanje} 🔥\n\n⚠️ IMPORTANTE: Tómale captura o anótalo, este código es único y no se guardará en el historial.",
                        "ENTENDIDO");

                }
            }
        }

        // ============================
        // ======= NAVEGACIÓN =========
        // ============================

        private async void OnStarClicked(object sender, EventArgs e)
        {
            // Ir a Favoritos (Historial)
            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.paginas.FavoritosPage>();
            if (page != null) await Navigation.PushAsync(page);
        }

        private async void OnQrClicked(object sender, EventArgs e)
        {
            // Ir al Escáner
            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<MainPage>();
            if (page != null) await Navigation.PushAsync(page);
        }

        private async void OnHomeClicked(object sender, EventArgs e)
        {
            var sp = Application.Current?.Handler?.MauiContext?.Services;

            // "Paginas" con P Mayúscula para coincidir con el registro
            var page = sp?.GetService<Nova.Paginas.HomePage>();

            if (page != null)
            {
                await Navigation.PushAsync(page);
            }
            else
            {
                // Si no la encuentra, te avisa (
                await DisplayAlert("Error", "No encuentro la HomePage (Nova.Paginas)", "OK");
            }
        }

        private async void OnCartClicked(object sender, EventArgs e)
        {
            // Ya estás en el Carrito
            await DisplayAlert("Info", "Ya estás en la Tienda de Recompensas.", "OK");
        }

        private async void OnProfileClicked(object sender, EventArgs e)
        {
            // Ir al Perfil
            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.paginas.PerfilPage>();
            if (page != null) await Navigation.PushAsync(page);
        }
    }
}

