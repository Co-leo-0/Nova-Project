using Nova.paginas;
using Nova.Service;

namespace Nova.Paginas
{
    public partial class HomePage : ContentPage
    {
        private readonly ApiService _apiService;
        public HomePage(ApiService service)
        {
            InitializeComponent();
            _apiService = service;
        }


        private async void OnStarClicked(object sender, EventArgs e)
        {

            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.paginas.FavoritosPage>();
            if (page is not null)
                await Navigation.PushAsync(page);
            else
                await DisplayAlert("Error", "No se pudo abrir la página de Favoritos.", "OK");

        }


        private async void OnQrClicked(object sender, EventArgs e)
        {
            try
            {
                // En lugar de pedirle a la App que la busque (GetService),
                // la creamos nosotros mismos y le pasamos la conexión (_apiService).

                var paginaQr = new Nova.MainPage(_apiService);

                await Navigation.PushAsync(paginaQr);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", "Revisa el constructor de MainPage: " + ex.Message, "OK");
            }

        }

        private async void OnHomeClicked(object sender, EventArgs e)
        {
            await DisplayAlert("Info", "Ya estás en la página de inicio.", "OK");
        }

        private async void OnCartClicked(object sender, EventArgs e)
        {

            var sp = Application.Current?.Handler?.MauiContext?.Services;
            var page = sp?.GetService<Nova.paginas.CarritoPage>();
            if (page is not null)
                await Navigation.PushAsync(new Nova.paginas.CarritoPage(_apiService));
            else
                await DisplayAlert("Error", "No se pudo abrir la página del carrito.", "OK");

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
}
