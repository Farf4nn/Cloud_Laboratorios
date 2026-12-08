using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;
using Unity.Services.Leaderboards.Model;

namespace Tienda;

public sealed partial class TiendaModule
{
    [CloudCodeFunction("BuscarRival")]
    public async Task<ResultadoBusquedaRivales> BuscarRival(IExecutionContext context, string? filtro = null)
    {
        if (string.IsNullOrWhiteSpace(context.PlayerId))
        {
            _logger.LogWarning("BuscarRival no recibió PlayerId; se devuelve una lista vacía.");
            return ResultadoBusquedaRivales.Vacio("sesion_requerida", "Inicia sesión para buscar rivales.");
        }

        List<Item> ownItems;
        try
        {
            var own = await _api.CloudSaveData.GetPublicItemsAsync(context, context.ServiceToken, context.ProjectId,
                context.PlayerId, new List<string> { "nivel", "defensa" });
            ownItems = own?.Data?.Results ?? new List<Item>();
        }
        catch (ApiException ex) when (ex.Response?.StatusCode == HttpStatusCode.NotFound)
        {
            // Player Data may not exist yet for a newly migrated account. Search at level 1.
            _logger.LogInformation("BuscarRival: no hay datos públicos propios para {PlayerId}; se usará nivel 1.", context.PlayerId);
            ownItems = new List<Item>();
        }
        var ownLevel = ownItems.FirstOrDefault(i => i.Key == "nivel");
        // Un filtro de nivel público propio es opcional. Para jugadores nuevos o perfiles
        // todavía no publicados se busca usando nivel 1 y la respuesta puede ser vacía.
        var level = ownLevel == null ? 1 : ToInt(ownLevel.Value, 1);
        var found = new Dictionary<string, RivalPublico>(StringComparer.Ordinal);
        var queries = 0;
        var reads = ownItems.Count;
        foreach (var delta in new[] { 2, 4, 6, 8, 10 })
        {
            var query = new QueryIndexBody(new List<FieldFilter>
            {
                new("nivel", Math.Max(1, level - delta), FieldFilter.OpEnum.GE),
                new("nivel", level + delta, FieldFilter.OpEnum.LE)
            }, new List<string> { "nivel", "defensa" }, 0, 20, 0);
            queries++;
            ApiResponse<QueryIndexResponse> result;
            try
            {
                result = await _api.CloudSaveData.QueryPublicPlayerDataAsync(context, context.ServiceToken,
                    context.ProjectId, query);
            }
            catch (ApiException ex) when (ex.Response?.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity or HttpStatusCode.NotFound)
            {
                _logger.LogWarning(ex,
                    "BuscarRival: la consulta Public Player Data para Indexed Key 'nivel' falló ({StatusCode}); se usará el rival de demostración. Configure un índice Players/Public sobre 'nivel' en development.",
                    ex.Response?.StatusCode);
                return ResultadoDemo("No se pudo consultar Cloud Save Public Player Data (" +
                    ex.Response?.StatusCode + "). Se seleccionó un rival NPC de demostración. Configure un índice Players/Public sobre la Indexed Key 'nivel'.",
                    "demo_npc_indice_no_disponible", queries, reads);
            }

            var pageRows = result?.Data?.Results ?? new List<QueryIndexResponseResultsInner>();
            reads += pageRows.Count;
            foreach (var item in pageRows)
            {
                var playerId = item.Id?.ActualInstance?.ToString();
                if (string.IsNullOrWhiteSpace(playerId) || playerId == context.PlayerId || found.ContainsKey(playerId)) continue;
                var items = item.Data ?? new List<Item>();
                var token = items.FirstOrDefault(i => i.Key == "defensa")?.Value;
                if (token == null) continue;
                try
                {
                    var defense = ParseDefense(token);
                    if (defense.Equipo == null || defense.Equipo.Count is < 1 or > 3 ||
                        defense.Equipo.Any(string.IsNullOrWhiteSpace) ||
                        defense.Equipo.Distinct(StringComparer.Ordinal).Count() != defense.Equipo.Count)
                    {
                        _logger.LogWarning("BuscarRival: se omitió la defensa pública incompleta o inválida de {PlayerId}.", playerId);
                        continue;
                    }

                    found[playerId] = new RivalPublico { PlayerId = playerId,
                        Nivel = ToInt(items.FirstOrDefault(i => i.Key == "nivel")?.Value, 1),
                        Defensa = defense };
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "BuscarRival: se omitió una defensa pública inválida de {PlayerId}.", playerId);
                }
            }
            if (found.Count >= 2) break;
        }
        var rivals = found.Values.Take(5).ToList();
        var estado = "ok";
        var message = $"Se encontraron {rivals.Count} rivales públicos.";
        if (rivals.Count == 0)
        {
            return ResultadoDemo("No se encontraron otros jugadores con defensa pública. Se seleccionó un rival NPC de demostración.",
                "demo_npc", queries, reads);
        }
        _logger.LogInformation("BuscarRival: PlayerId={PlayerId}, nivel={Level}, queries={Queries}, lecturas={Reads}, rivales={Rivals}.",
            context.PlayerId, level, queries, reads, rivals.Count);
        return new ResultadoBusquedaRivales
        {
            Rivales = rivals, Queries = queries, LecturasConsumidas = reads,
            Estado = estado, Mensaje = message
        };
    }

    private static ResultadoBusquedaRivales ResultadoDemo(string mensaje, string estado, int queries, int lecturas)
    {
        var demo = CreateDemoRival();
        return new ResultadoBusquedaRivales
        {
            Rivales = new List<RivalPublico>
            {
                new()
                {
                    PlayerId = demo.Id,
                    Nivel = 1,
                    Tipo = "npc_demo",
                    Defensa = new DefensaPublica
                    {
                        Nombre = demo.Nombre,
                        NivelCuenta = 1,
                        Trofeos = 0,
                        Equipo = demo.Equipo?.Select(hero => hero.Id).ToList() ?? new List<string>(),
                        ActualizadaUtc = DateTime.UtcNow.ToString("o")
                    }
                }
            },
            Estado = estado,
            Mensaje = mensaje,
            Queries = queries,
            LecturasConsumidas = lecturas
        };
    }

    [CloudCodeFunction("SincronizarTrofeos")]
    public async Task<object> SincronizarTrofeos(IExecutionContext context)
    {
        if (string.IsNullOrWhiteSpace(context.PlayerId)) throw new Exception("Inicia sesión antes de sincronizar.");
        var progress = await ReadProtected<ProgresoJugador>(context, "progreso") ?? new ProgresoJugador();
        var saved = await _api.Leaderboards.AddLeaderboardPlayerScoreAsync(context, context.ServiceToken,
            Guid.Parse(context.ProjectId), "trofeos", context.PlayerId!, new AddLeaderboardScore(progress.Trofeos));
        return new { playerId = context.PlayerId, score = progress.Trofeos, saved.Data };
    }

    [CloudCodeFunction("ConsultarTrofeos")]
    public async Task<object> ConsultarTrofeos(IExecutionContext context)
    {
        var page = await _api.Leaderboards.GetLeaderboardScoresAsync(context, context.AccessToken,
            Guid.Parse(context.ProjectId), "trofeos", false, 0, 25);
        return page.Data;
    }

    private static int ToInt(object? value, int fallback)
    {
        if (value == null) return fallback;
        try { return Convert.ToInt32(value); } catch { }
        try { return JToken.FromObject(value).Value<int>(); } catch { return fallback; }
    }

    private static DefensaPublica ParseDefense(object value)
    {
        var token = value as JToken ?? JToken.FromObject(value);
        if (token.Type == JTokenType.String) token = JToken.Parse(token.Value<string>() ?? "{}");
        return token.ToObject<DefensaPublica>() ?? new DefensaPublica();
    }
}

public sealed class RivalPublico
{
    [JsonProperty("playerId")] public string PlayerId { get; set; } = "";
    [JsonProperty("nivel")] public int Nivel { get; set; }
    [JsonProperty("tipo")] public string Tipo { get; set; } = "jugador";
    [JsonProperty("defensa")] public DefensaPublica Defensa { get; set; } = new();
}
public sealed class DefensaPublica
{
    [JsonProperty("nombre")] public string Nombre { get; set; } = "";
    [JsonProperty("nivelCuenta")] public int NivelCuenta { get; set; } = 1;
    [JsonProperty("trofeos")] public int Trofeos { get; set; }
    [JsonProperty("equipo")] public List<string> Equipo { get; set; } = new();
    [JsonProperty("actualizadaUtc")] public string ActualizadaUtc { get; set; } = "";
}


public sealed partial class TiendaModule
{
    private static CatalogoEconomia? ApplyLiveOps(CatalogoEconomia? baseCatalog, LiveOpsOverrides? overrides)
    {
        if (baseCatalog == null || overrides?.Activo != true) return baseCatalog;
        var merged = Newtonsoft.Json.JsonConvert.DeserializeObject<CatalogoEconomia>(
            Newtonsoft.Json.JsonConvert.SerializeObject(baseCatalog)) ?? new CatalogoEconomia();
        foreach (var item in overrides.Ofertas ?? new())
        {
            var offer = merged.Compras?.FirstOrDefault(x => x.Id == item.Id);
            if (offer != null && item.CuestaCantidad is > 0) offer.CuestaCantidad = item.CuestaCantidad.Value;
        }
        return merged;
    }

    private static void ApplyLootOverrides(TablaRivales? baseTable, LiveOpsOverrides? overrides)
    {
        if (baseTable?.Rivales == null || overrides?.Activo != true) return;
        foreach (var item in overrides.Loot ?? new())
        {
            var rival = baseTable.Rivales.FirstOrDefault(x => x.Id == item.Id);
            if (rival == null) continue;
            if (item.RecompensaOro is >= 0) rival.RecompensaOro = item.RecompensaOro.Value;
            if (item.RecompensaTrofeos is >= 0) rival.RecompensaTrofeos = item.RecompensaTrofeos.Value;
        }
    }
}


public sealed class ResultadoBusquedaRivales
{
    [JsonProperty("rivales")] public List<RivalPublico> Rivales { get; set; } = new();
    [JsonProperty("queries")] public int Queries { get; set; }
    [JsonProperty("lecturasConsumidas")] public int LecturasConsumidas { get; set; }
    [JsonProperty("estado")] public string Estado { get; set; } = "ok";
    [JsonProperty("mensaje")] public string Mensaje { get; set; } = "";

    public static ResultadoBusquedaRivales Vacio(string estado, string mensaje, int queries = 0, int lecturas = 0) =>
        new() { Estado = estado, Mensaje = mensaje, Queries = queries, LecturasConsumidas = lecturas };
}


