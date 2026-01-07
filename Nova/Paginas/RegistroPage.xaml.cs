using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Nova.Service; // ApiService vive aquí


namespace Nova.paginas
{
    public partial class RegistroPage : ContentPage
    {
        private readonly ApiService _api;

        // Recibe ApiService por inyección de dependencias 
        public RegistroPage(ApiService api)
        {
            InitializeComponent();
            _api = api;

            // Esto hace que no se puedan seleccionar días antes de HOY
            fechaPicker.MinimumDate = DateTime.Today;

            // Fecha por defecto: hoy
            fechaPicker.Date = DateTime.Today;
        }

        // Evento del botón "REGISTRARSE" definido en el XAML: Clicked="OnRegisterClicked"
        private async void OnRegisterClicked(object sender, EventArgs e)
        {
            string email = correoEntry.Text?.Trim() ?? string.Empty;
            string password = contraseñaEntry.Text ?? string.Empty;
            string nombreCompleto = nombreEntry.Text?.Trim() ?? string.Empty;
            var fechaRegistro = fechaPicker.Date;

            // Validaciones mínimas
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(nombreCompleto))
            {
                await DisplayAlert("Error", "Por favor, complete todos los campos.", "OK");
                return;
            }

            // Validación simple de correo (formato)
            if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                await DisplayAlert("Error", "Correo no válido.", "OK");
                return;
            }

            if (password.Length < 6)
            {
                await DisplayAlert("Error", "La contraseña debe tener al menos 6 caracteres.", "OK");
                return;
            }

            try
            {
                // Llamada a la API: { nombreCompleto, email, password }
                var ok = await _api.RegistrarseAsync(nombreCompleto, email, password, fechaRegistro);

                if (ok)
                {
                    await DisplayAlert(
                        "Registro Exitoso",
                        $"Correo: {email}\nNombre: {nombreCompleto}\nFecha: {fechaRegistro:dd/MM/yyyy}",
                        "OK");

                    // (Opcional) Ir a Login:
                    // Asegúrate de tener la ruta "//login" registrada en tu Shell
                    // Opción A: Simplemente regresa a la pantalla anterior (Login)
                    await Navigation.PopAsync();
                }
                else
                {
                    await DisplayAlert("Error", "No se pudo registrar. Intenta de nuevo.", "OK");
                }
            }
            catch (HttpRequestException httpEx)
            {
                // Muestra texto devuelto por la API para depurar (e.g., 400: correo ya registrado)
                await DisplayAlert("Error de red", httpEx.Message, "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
        }
    }
}

