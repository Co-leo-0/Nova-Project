using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Nova.Service; // ApiService con métodos: GetPuntosResumenAsync y GetPuntosHistorialAsync

namespace Nova.paginas
{
    public partial class FavoritosPage : ContentPage
    {
        private readonly ApiService _api;

        // Colección enlazada a la CollectionView del XAML (usa {Binding Descripcion} y {Binding Valor})
        private readonly ObservableCollection<Movimiento> Movimientos = new();

        // Puntos totales actuales (se muestran en lblPuntos)
        private int puntosTotales = 0;

        // Recibe ApiService por DI (regístralo en MauiProgram)
        public FavoritosPage(ApiService api)
        {
            InitializeComponent();
            _api = api;

            // Enlazar la colección al control
            HistorialList.ItemsSource = Movimientos;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CargarPuntosYHistorialAsync();
        }

        /// <summary>
        /// Carga puntos totales y lista de movimientos desde la API y actualiza la UI.
        /// </summary>
        private async Task CargarPuntosYHistorialAsync()
        {
            try
            {
                // 1) Puntos totales
                var resumen = await _api.GetPuntosResumenAsync();
                puntosTotales = resumen?.Total ?? 0;
                lblPuntos.Text = puntosTotales.ToString("D4"); // muestra 4 dígitos (0000)

                // 2) Historial de puntos
                var historial = await _api.GetPuntosHistorialAsync();

                Movimientos.Clear();

                if (historial != null && historial.Count > 0)
                {
                    // Ordenar por fecha descendente (más reciente primero)
                    foreach (var item in historial.OrderByDescending(h => h.Fecha))
                    {
                        Movimientos.Add(new Movimiento
                        {
                            // Si prefieres solo la descripción sin fecha, usa: Descripcion = item.Descripcion
                            Descripcion = $"{item.Descripcion} ({item.Fecha:dd/MM/yyyy})",
                            Valor = item.Puntos >= 0 ? $"+{item.Puntos}" : item.Puntos.ToString()
                        });
                    }
                }
                else
                {
                    // Si no hay movimientos, muestra un registro informativo
                    Movimientos.Add(new Movimiento
                    {
                        Descripcion = "Sin movimientos aún",
                        Valor = "0"
                    });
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
        }

        // ======= Métodos auxiliares opcionales =======

        /// <summary>
        /// Agrega un movimiento localmente (útil para pruebas o para reflejar un escaneo sin recargar la API).
        /// </summary>
        public void AgregarMovimiento(string descripcion, int puntos)
        {
            Movimientos.Add(new Movimiento
            {
                Descripcion = descripcion,
                Valor = puntos >= 0 ? $"+{puntos}" : puntos.ToString()
            });

            puntosTotales += puntos;
            lblPuntos.Text = puntosTotales.ToString("D4");
        }

        // ============================
        // ======= Navegación =========
        // ============================
        private async void OnStarClicked(object sender, EventArgs e)
        {
            await DisplayAlert("Info", "Ya estás en Favoritos.", "OK");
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
            // Si CarritoPage también usa ApiService por DI, pásalo
            await Navigation.PushAsync(new CarritoPage(_api));
        }

        private async void OnProfileClicked(object sender, EventArgs e)
        {

            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.paginas.PerfilPage>();
            if (page is not null)
                await Navigation.PushAsync(page);
            else
                await DisplayAlert("Error", "No se pudo abrir la página de Perfil.", "OK");

        }
    }

    /// <summary>
    /// Modelo de UI para la CollectionView (coincide con tu XAML: Descripcion y Valor).
    /// </summary>
    public class Movimiento
    {
        public string Descripcion { get; set; } = string.Empty;
        public string Valor { get; set; } = "0";
    }
}
