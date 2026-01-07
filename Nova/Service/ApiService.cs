using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Maui.Storage;

namespace Nova.Service
{
    // Esta clase actúa como un "Wrapper" para todas las llamadas a la API REST.
    // Centraliza la lógica de serialización, manejo de errores HTTP y gestión de tokens JWT.
    public class ApiService
    {
        private readonly HttpClient _http;

        // Configuración global para serializar JSON(asegura compatibilidad camelCase con APIs estándar)
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase // Produce camelCase en los payloads
        };

        // Inyección de dependencias: El contenedor de MAUI nos pasa una instancia configurada de HttpClient
        public ApiService(HttpClient http) => _http = http;

        // =========================================
        // ============  AUTH / REGISTRO ===========
        // =========================================

        // Envía una solicitud POST para crear un nuevo usuario en la base de datos.
        // Serializa el objeto anónimo a JSON antes de enviarlo.
        public async Task<bool> RegistrarseAsync(string nombreCompleto, string email, string password, DateTime? fechaRegistro = null)
        {
            var payload = new
            {
                nombreCompleto,
                email,
                password,
                
                 fechaRegistro = fechaRegistro?.ToString("yyyy-MM-dd")
            };

            var json = JsonSerializer.Serialize(payload, _jsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var path = "/api/auth/register";
            using var resp = await _http.PostAsync(path, content);
            // Lectura del cuerpo de la respuesta para el diagnóstico de errores
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"HTTP {(int)resp.StatusCode} - {resp.ReasonPhrase}\n{body}");

            return true;
        }

        // Realiza el Login obteniendo un JWT (JSON Web Token).
        // Si es exitoso, almacena el token de forma cifrada en el dispositivo.
        public async Task<LoginResponse?> LoginAsync(string email, string password)
        {
            var payload = new { email, password };
            var json = JsonSerializer.Serialize(payload, _jsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var path = "/api/auth/login";
            using var resp = await _http.PostAsync(path, content);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"HTTP {(int)resp.StatusCode} - {resp.ReasonPhrase}\n{body}");

            // Deserialización de la respuesta al DTO LoginResponse
            var login = JsonSerializer.Deserialize<LoginResponse>(body, _jsonOptions);

            // Persistencia del Token:
            // Usamos SecureStorage para guardar credenciales de forma segura (Keychain en iOS / Keystore en Android)
            if (!string.IsNullOrWhiteSpace(login?.Token))
            {
                await SecureStorage.SetAsync("auth_token", login!.Token);

                // Configuramos el header "Authorization" para futuras peticiones
                _http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", login.Token);
            }

            return login;
        }

        // Verifica si existe una sesión previa guardada en el dispositivo.
        // Vital para el "Auto-Login" al abrir la App.
        public async Task<bool> TryApplySavedTokenAsync()
        {
            var token = await SecureStorage.GetAsync("auth_token");
            if (string.IsNullOrWhiteSpace(token)) return false;

            // Re-hidratamos el cliente HTTP con el token guardado
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            return true;
        }

        // Cierra la sesión eliminando el token del almacenamiento seguro y limpiando cabeceras.
        public async Task LogoutAsync()
        {
            SecureStorage.Remove("auth_token");
            _http.DefaultRequestHeaders.Authorization = null;
            await Task.CompletedTask;
        }

        // =========================================
        // =================  PERFIL ===============
        // =========================================

        // Obtiene los datos del usuario actual mediante una petición GET autenticada.
        public async Task<PerfilResponse?> GetPerfilAsync()
        {
            var path = "/api/profile"; // Ajusta si tu API usa otro endpoint
            using var resp = await _http.GetAsync(path);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"HTTP {(int)resp.StatusCode} - {resp.ReasonPhrase}\n{body}");

            return JsonSerializer.Deserialize<PerfilResponse>(body, _jsonOptions);
        }

        // =========================================
        // =================  PUNTOS ===============
        // =========================================

        // Consume el endpoint de resumen para mostrar el saldo total en el Dashboard.
        public async Task<PuntosResumen?> GetPuntosResumenAsync()
        {
            var path = "/api/points/summary";
            using var resp = await _http.GetAsync(path);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"HTTP {(int)resp.StatusCode} - {resp.ReasonPhrase}\n{body}");

            return JsonSerializer.Deserialize<PuntosResumen>(body, _jsonOptions);
        }

        // Obtiene la lista histórica de transacciones (ingresos y egresos de puntos).
        public async Task<List<PuntosHistorialItem>?> GetPuntosHistorialAsync()
        {
            var path = "/api/points/history";
            using var resp = await _http.GetAsync(path);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"HTTP {(int)resp.StatusCode} - {resp.ReasonPhrase}\n{body}");

            return JsonSerializer.Deserialize<List<PuntosHistorialItem>>(body, _jsonOptions);
        }

        // =========================================
        // ==================  SCAN ================
        // =========================================

        // Envía el string del código QR al backend para su validación y procesamiento.
        public async Task<bool> EnviarScanAsync(string codigoQr)
        {
            // Creamos un objeto anónimo que coincida con el DTO del backend (ScanRequestDto)
            var payload = new { codigoQR = codigoQr }; // coincide con ScanRequestDto.CodigoQR
            var json = JsonSerializer.Serialize(payload, _jsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var path = "/api/scan";
            using var resp = await _http.PostAsync(path, content);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"HTTP {(int)resp.StatusCode} - {resp.ReasonPhrase}\n{body}");

            return true;
        }

        // =========================================
        // =============== RECOMPENSAS =============
        // =========================================

        // Obtiene el catálogo de premios disponibles para canje.
        public async Task<List<Recompensa>?> GetRecompensasAsync()
        {
            var path = "/api/rewards";
            using var resp = await _http.GetAsync(path);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"HTTP {(int)resp.StatusCode} - {resp.ReasonPhrase}\n{body}");

            // Si tu API devuelve "costoEnPuntos", el atributo de Recompensa mapea a "costoPuntos"
            return JsonSerializer.Deserialize<List<Recompensa>>(body, _jsonOptions);
        }

        // Procesa la transacción de canje enviando el ID de la recompensa seleccionada.
        public async Task<bool> CanjearRecompensaAsync(int recompensaId)
        {
            var payload = new { recompensaId };
            var json = JsonSerializer.Serialize(payload, _jsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var path = "/api/rewards/redeem";
            using var resp = await _http.PostAsync(path, content);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"HTTP {(int)resp.StatusCode} - {resp.ReasonPhrase}\n{body}");

            return true;
        }
    }

    // =========================================
    // ================ MODELOS =================
    // =========================================

    // Estas clases (Data Transfer Objects) mapean exactamente la estructura JSON 
    // que la API devuelve, facilitando la deserialización tipada.
    public class LoginResponse
    {
        public string Token { get; set; } = "";
    }

    public class PerfilResponse
    {
        [JsonPropertyName("nombreCompleto")]
        public string Nombre { get; set; } = "";

        [JsonPropertyName("correo")]
        public string Email { get; set; } = "";
        public int Puntos { get; set; }
    }

    public class PuntosResumen
    {
        [JsonPropertyName("puntosActuales")]
        public int Total { get; set; }
        public int Ultimos30Dias { get; set; }
    }

    public class PuntosHistorialItem
    {
        public DateTime Fecha { get; set; }
        public int Puntos { get; set; }
        public string Descripcion { get; set; } = "";
    }

    public class Recompensa
    {
        public int Id { get; set; }

        // La API manda "Titulo", así que le decimos que lo meta en "Nombre"
        [JsonPropertyName("titulo")]
        public string Nombre { get; set; } = "";

        public string Descripcion { get; set; } = "";

        [JsonPropertyName("puntosNecesarios")]
        public int CostoPuntos { get; set; }
        // Mapeo manual: Si el JSON viene como "costoPuntos" o "costoEnPuntos",
        // esta propiedad recibirá el valor correctamente.
    }
}
