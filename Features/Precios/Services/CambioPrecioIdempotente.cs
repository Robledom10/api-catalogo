using System.Globalization;
using Newtonsoft.Json;
using Optiplant.Core.Exceptions.Base;
using Optiplant.Core.Services.Redis.Interfaces;
using semillero_catalogo_api.Features.Precios.Dtos;
using semillero_catalogo_api.Features.Precios.Exceptions;
using semillero_catalogo_api.Features.Precios.Interfaces;
using semillero_catalogo_api.Features.Precios.Models;
using StackExchange.Redis;

namespace semillero_catalogo_api.Features.Precios.Services;

/// <summary>
/// Patrón Decorator: envuelve a CambioPrecioService y le agrega la idempotencia sin cambiarlo.
/// Implementa la misma interfaz, así el controller no sabe si habla con el decorador o con el servicio real.
///
/// Idempotencia: si la misma petición llega dos veces con la misma Idempotency-Key
/// (por ejemplo, el cliente reintenta porque se cortó la red), el precio se cambia UNA sola vez
/// y la segunda vez se devuelve la respuesta guardada.
/// Se guarda en Redis, que comparten todas las réplicas de Docker Swarm: funciona aunque cada intento caiga en una réplica distinta.
/// </summary>
public sealed class CambioPrecioIdempotente : ICambioPrecioService
{
    private const string Prefijo = "precios:idempotencia";

    // Mientras se procesa, la clave se reserva por 30 segundos. Si la API se cae a mitad, la reserva vence sola.
    private static readonly TimeSpan DuracionReserva = TimeSpan.FromSeconds(30);

    // La respuesta terminada se guarda 24 horas: durante ese tiempo, repetir la petición devuelve lo mismo.
    private static readonly TimeSpan DuracionRespuesta = TimeSpan.FromHours(24);

    private readonly ICambioPrecioService _servicioReal;
    private readonly IRedisCacheStore _redis;

    public CambioPrecioIdempotente(ICambioPrecioService servicioReal, IRedisCacheStore redis)
    {
        _servicioReal = servicioReal;
        _redis = redis;
    }

    public CambioPrecioResponseDto CambiarPrecio(int productoId, CambioPrecioRequestDto solicitud, string claveIdempotencia)
    {
        string huella = CrearHuella(productoId, solicitud);

        // 1. Intentar reservar la clave. Solo lo logra la PRIMERA petición que llega con esa clave.
        RegistroIdempotencia reserva = new RegistroIdempotencia();
        reserva.Huella = huella;
        reserva.Estado = RegistroIdempotencia.EnProceso;

        bool reservada = Guardar(claveIdempotencia, reserva, DuracionReserva, true);
        if (!reservada)
        {
            // La clave ya existía: es una repetición.
            return ResponderRepeticion(claveIdempotencia, huella);
        }

        // 2. Somos la primera: se hace el cambio real.
        CambioPrecioResponseDto respuesta;
        try
        {
            respuesta = _servicioReal.CambiarPrecio(productoId, solicitud, claveIdempotencia);
        }
        catch (BusinessRuleException)
        {
            // Si una regla falló, no se cambió nada: se libera la clave para que pueda reintentarse corregida.
            Borrar(claveIdempotencia);
            throw;
        }

        // 3. Guardar la respuesta para devolverla si la petición se repite.
        RegistroIdempotencia terminado = new RegistroIdempotencia();
        terminado.Huella = huella;
        terminado.Estado = RegistroIdempotencia.Terminado;
        terminado.Respuesta = respuesta;
        Guardar(claveIdempotencia, terminado, DuracionRespuesta, false);

        return respuesta;
    }

    // La simulación no cambia nada, así que no necesita idempotencia: pasa directo al servicio real.
    public CambioPrecioResponseDto SimularCambio(int productoId, CambioPrecioRequestDto solicitud)
    {
        return _servicioReal.SimularCambio(productoId, solicitud);
    }

    /// <summary>Decide qué responder cuando la clave ya existía.</summary>
    private CambioPrecioResponseDto ResponderRepeticion(string claveIdempotencia, string huella)
    {
        RegistroIdempotencia? registro = Leer(claveIdempotencia);

        // La reserva venció justo ahora: que el cliente reintente.
        if (registro is null)
        {
            throw new OperacionEnProcesoException();
        }

        // La misma clave con otros datos: es un error del cliente.
        if (registro.Huella != huella)
        {
            throw new ClaveIdempotenciaReutilizadaException();
        }

        // La primera petición todavía no termina.
        if (registro.Estado == RegistroIdempotencia.EnProceso || registro.Respuesta is null)
        {
            throw new OperacionEnProcesoException();
        }

        // Ya terminó: se devuelve la misma respuesta, marcada como repetida.
        registro.Respuesta.Repetida = true;
        return registro.Respuesta;
    }

    /// <summary>
    /// Resume la petición en un texto. Ejemplo: "707|40.00|2026-12-26".
    /// </summary>
    private static string CrearHuella(int productoId, CambioPrecioRequestDto solicitud)
    {
        string desde = "hoy";
        if (solicitud.Desde is not null)
        {
            desde = solicitud.Desde.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return productoId + "|" + solicitud.Precio.ToString(CultureInfo.InvariantCulture) + "|" + desde;
    }

    /// <summary>
    /// Guarda el registro en Redis como JSON.
    /// Con soloSiNoExiste = true usa When.NotExists (el comando SET NX de Redis): si la clave ya existe no la pisa y devuelve false.
    /// Redis ejecuta un comando a la vez, así que si dos peticiones llegan juntas solo una recibe true.
    /// </summary>
    private bool Guardar(string claveIdempotencia, RegistroIdempotencia registro, TimeSpan duracion, bool soloSiNoExiste)
    {
        string json = JsonConvert.SerializeObject(registro);

        When condicion = When.Always;
        if (soloSiNoExiste)
        {
            condicion = When.NotExists;
        }

        return _redis.ExecuteRedis(Prefijo, new { Clave = claveIdempotencia }, (baseRedis, llave) =>
        {
            return baseRedis.StringSet(llave, json, duracion, condicion);
        });
    }

    /// <summary>Lee el registro de Redis. Devuelve null si la clave no existe (o ya venció).</summary>
    private RegistroIdempotencia? Leer(string claveIdempotencia)
    {
        string? json = _redis.ExecuteRedis(Prefijo, new { Clave = claveIdempotencia }, (baseRedis, llave) =>
        {
            RedisValue valor = baseRedis.StringGet(llave);
            if (valor.IsNull)
            {
                return null;
            }

            return valor.ToString();
        });

        if (json is null)
        {
            return null;
        }

        return JsonConvert.DeserializeObject<RegistroIdempotencia>(json);
    }

    private void Borrar(string claveIdempotencia)
    {
        _redis.ExecuteRedis(Prefijo, new { Clave = claveIdempotencia }, (baseRedis, llave) =>
        {
            return baseRedis.KeyDelete(llave);
        });
    }
}
