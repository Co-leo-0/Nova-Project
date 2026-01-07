using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nova.Service
{
    // --- INTERCEPTOR DE SEGURIDAD HTTP (MIDDLEWARE) ---
    // Su función es interceptar CADA solicitud saliente e inyectar automáticamente el Token JWT en la cabecera, evitando repetir esta lógica en cada llamada del ApiService.
    // Adjunta Authorization: Bearer <token> si existe en SecureStorage
    public class AuthHeaderHandler : DelegatingHandler
    {
        // Sobrescribe el método de envío para modificar la solicitud antes de que salga a la red.
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Acceso seguro al Keystore/Keychain del dispositivo para recuperar el token de sesión
            var token = await SecureStorage.GetAsync("auth_token");

            // Validación: Solo inyectamos credenciales si existe un token almacenado
            if (!string.IsNullOrWhiteSpace(token))
            {
                // Configuración del estándar de autorización OAuth2 / JWT
                // Header resultante -> Authorization: Bearer eyJhbGciOiJIUzI1Ni...
                request.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
            // Pasa la estafeta al siguiente manejador en la cadena (o envía la petición real)
            return await base.SendAsync(request, cancellationToken);
        }
    }
}
