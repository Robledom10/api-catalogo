using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace semillero_catalogo_api.Shared.Middleware;

/// <summary>
/// Dice qué réplica atendió la petición. En las rutas /api agrega:
/// los headers X-Served-By-IP y X-Served-By-Host, y el campo "servedBy" al final del JSON.
/// Con 3 o 5 réplicas en Docker Swarm, así se ve cómo se reparten las peticiones.
/// </summary>
public sealed class ServidoPorMiddleware
{
    public const string HeaderIp = "X-Served-By-IP";
    public const string HeaderHost = "X-Served-By-Host";
    public const string CampoJson = "servedBy";

    // Sin esto, "Catálogo" saldría como "Cat\u00E1logo". El texto es el mismo, pero así se lee mejor.
    private static readonly JsonSerializerOptions OpcionesJson = new JsonSerializerOptions
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly RequestDelegate _siguiente;

    // El nombre y la IP de la máquina no cambian mientras la API corre: se calculan una sola vez.
    // En Docker, el nombre de la máquina es el hostname del contenedor (por ejemplo api-1).
    private readonly string _host;
    private readonly string? _ip;

    public ServidoPorMiddleware(RequestDelegate siguiente)
    {
        _siguiente = siguiente;
        _host = Environment.MachineName;
        _ip = BuscarIpDeLaMaquina();
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        // Solo las rutas /api. /health y /swagger pasan sin cambios.
        if (!contexto.Request.Path.StartsWithSegments("/api"))
        {
            await _siguiente(contexto);
            return;
        }

        // El controller escribe su JSON en memoria y no directamente al cliente, para poder agregarle servedBy.
        Stream cuerpoOriginal = contexto.Response.Body;
        using MemoryStream cajaEnMemoria = new MemoryStream();
        contexto.Response.Body = cajaEnMemoria;

        try
        {
            await _siguiente(contexto);
        }
        finally
        {
            contexto.Response.Body = cuerpoOriginal;
        }

        string ip = ObtenerIp(contexto);

        // Todavía no se ha enviado nada al cliente, así que aún se pueden agregar headers.
        contexto.Response.Headers[HeaderIp] = ip;
        contexto.Response.Headers[HeaderHost] = _host;

        string texto = Encoding.UTF8.GetString(cajaEnMemoria.ToArray());

        // Solo a los objetos JSON ({ ... }) se les agrega "servedBy".
        bool esJson = contexto.Response.ContentType is not null && contexto.Response.ContentType.Contains("json");
        if (esJson && texto.StartsWith('{'))
        {
            JsonObject? respuesta = JsonNode.Parse(texto) as JsonObject;
            if (respuesta is not null)
            {
                JsonObject servidoPor = new JsonObject();
                servidoPor["ip"] = ip;
                servidoPor["host"] = _host;

                // Add pone la propiedad al final del objeto: el reto pide servedBy como último campo.
                respuesta.Add(CampoJson, servidoPor);
                texto = respuesta.ToJsonString(OpcionesJson);
            }
        }

        // El tamaño cambió: hay que calcular de nuevo el Content-Length.
        byte[] bytes = Encoding.UTF8.GetBytes(texto);
        contexto.Response.ContentLength = bytes.Length;
        await contexto.Response.Body.WriteAsync(bytes, contexto.RequestAborted);
    }

    /// <summary>
    /// La IP de la máquina en la red, o la IP por la que llegó la petición si la máquina solo tiene IPs locales.
    /// </summary>
    private string ObtenerIp(HttpContext contexto)
    {
        if (_ip is not null)
        {
            return _ip;
        }

        IPAddress? ipConexion = contexto.Connection.LocalIpAddress;
        if (ipConexion is not null)
        {
            return ipConexion.MapToIPv4().ToString();
        }

        return "desconocida";
    }

    /// <summary>
    /// Busca la primera IPv4 de la máquina que no sea local (127.x.x.x).
    /// En un contenedor es la IP que le dio Docker, por ejemplo 10.0.1.5.
    /// </summary>
    private static string? BuscarIpDeLaMaquina()
    {
        IPAddress[] direcciones = Dns.GetHostAddresses(Dns.GetHostName());
        foreach (IPAddress direccion in direcciones)
        {
            if (direccion.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(direccion))
            {
                return direccion.ToString();
            }
        }

        return null;
    }
}
