using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudSave.Model;
using Unity.Services.Leaderboards.Model;

namespace Tienda;

public sealed partial class TiendaModule
{
    [CloudCodeFunction("BuscarRival")]
    public async Task<ResultadoBusquedaRivales> BuscarRival(IExecutionContext context)
    {
        if (string.IsNullOrWhiteSpace(context.PlayerId)) throw new Exception("Inicia sesión antes de buscar rivales.");
        var own = await _api.CloudSaveData.GetPublicItemsAsync(context, context.ServiceToken, context.ProjectId,
            context.PlayerId, new List<string> { "nivel", "defensa" });
        var ownItems = own.Data.Results ?? new List<Item>();
        var level = ToInt(ownItems.FirstOrDefault(i => i.Key == "nivel")?.Value, 1);
        var found = new Dictionary<string, RivalPublico>(StringComparer.Ordinal);
        var queries = 1;
        var reads = ownItems.Count;
        foreach (var delta in new[] { 2, 4, 6, 8, 10 })
        {
            var query = new QueryIndexBody(new List<FieldFilter>
            {
                new("nivel", Math.Max(1, level - delta), FieldFilter.OpEnum.GE),
                new("nivel", level + delta, FieldFilter.OpEnum.LE)
            }, new List<string> { "nivel", "defensa" }, 0, 20, 0);
            queries++;
            var result = await _api.CloudSaveData.QueryPublicPlayerDataAsync(context, context.ServiceToken,
                context.ProjectId, query);
            var pageRows = result.Data.Results ?? new List<QueryIndexResponseResultsInner>();
            reads += pageRows.Count;
            foreach (var item in pageRows)
            {
                var playerId = item.Id?.ActualInstance?.ToString();
                if (string.IsNullOrWhiteSpace(playerId) || playerId == context.PlayerId || found.ContainsKey(playerId)) continue;
                var items = item.Data ?? new List<Item>();
                var token = items.FirstOrDefault(i => i.Key == "defensa")?.Value;
                if (token == null) continue;
                found[playerId] = new RivalPublico { PlayerId = playerId,
                    Nivel = ToInt(items.FirstOrDefault(i => i.Key == "nivel")?.Value, 1),
                    Defensa = ParseDefense(token) };
            }
            if (found.Count >= 2) break;
        }
        return new ResultadoBusquedaRivales { Rivales = found.Values.Take(5).ToList(), Queries = queries, LecturasConsumidas = reads };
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
    public string PlayerId { get; set; } = "";
    public int Nivel { get; set; }
    public DefensaPublica Defensa { get; set; } = new();
}
public sealed class DefensaPublica
{
    public string Nombre { get; set; } = "";
    public int NivelCuenta { get; set; } = 1;
    public int Trofeos { get; set; }
    public List<string> Equipo { get; set; } = new();
    public string ActualizadaUtc { get; set; } = "";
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


public sealed class ResultadoBusquedaRivales { public List<RivalPublico> Rivales { get; set; } = new(); public int Queries { get; set; } public int LecturasConsumidas { get; set; } }

