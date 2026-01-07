using Microsoft.Extensions.Logging;
using CommunityToolkit;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;
using CommunityToolkit.Maui;
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection; // necesario para AddHttpClient
using Nova;            // App en Nova
using Nova.Service;
using Nova.Paginas;    // ApiService, AuthHeaderHandler
using SkiaSharp.Views.Maui.Controls.Hosting; // Para las animaciones SkiaSharp 

namespace Nova
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                // Aquí registramos los servicios y las librerías externas como SkiaSharp
                .UseMauiApp<App>()          // App en namespace Nova
                .UseMauiCommunityToolkit()
                .UseSkiaSharp()            
                .UseBarcodeReader()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            // ===== BaseAddress por plataforma =====
            Uri baseUri;
#if ANDROID
            baseUri = new Uri("https://nvk4tbkl-7295.usw3.devtunnels.ms/"); // Configuración de la URL base para la comunicación HTTP con la API REST (vía DevTunnels)

#elif WINDOWS || MACCATALYST || IOS
            baseUri = new Uri("https://localhost:7295/");
#else
            baseUri = new Uri("https://localhost:7295/");
#endif

            // Handler para adjuntar "Authorization: Bearer <token>"
            builder.Services.AddTransient<AuthHeaderHandler>(); 

#if DEBUG
            // Solo DEV: Para aceptar el certificado de desarrollo de ASP.NET (NO producción)
            var devHandler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (msg, cert, chain, errors) => true
            };
#endif

            builder.Services.AddHttpClient<ApiService>(client =>
            {
                client.BaseAddress = baseUri;
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.Accept.Add(
                    new MediaTypeWithQualityHeaderValue("application/json"));
            })
#if DEBUG
            .ConfigurePrimaryHttpMessageHandler(() => devHandler)
#endif
            .AddHttpMessageHandler<AuthHeaderHandler>();

            // Registro de Vistas (Pages) en el contenedor de Inyección de Dependencias (DI)
            builder.Services.AddTransient<Nova.paginas.NewPage1>();      // Login
            builder.Services.AddTransient<Nova.paginas.RegistroPage>();  // Registro
            builder.Services.AddTransient<Nova.paginas.CarritoPage>();   // Tienda
            builder.Services.AddTransient<Nova.paginas.FavoritosPage>(); // Historial
            builder.Services.AddTransient<Nova.paginas.PerfilPage>();    // Perfil

            //  Paginas que viven en la Raíz o tienen namespace "Nova" (SIN .paginas)
            builder.Services.AddTransient<Nova.Paginas.HomePage>();

            // Registro de la página principal que contiene la lógica del escáner QR (ZXing)
            builder.Services.AddTransient<Nova.MainPage>();

            return builder.Build();
        }
    }
}
