using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudCode;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.CloudSave.Models.Data.Player;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
using Unity.Services.RemoteConfig;
using UnityEngine;

namespace Cloud2026.Services
{
    [Serializable]
    public sealed class DefensaPublicaCliente
    {
        [JsonProperty("nombre")] public string Nombre = "Defensa";
        [JsonProperty("nivelCuenta")] public int NivelCuenta = 1;
        [JsonProperty("trofeos")] public int Trofeos;
        [JsonProperty("equipo")] public List<string> Equipo = new() { "HEROE_GUERRERO" };
        [JsonProperty("actualizadaUtc")] public string ActualizadaUtc = DateTime.UtcNow.ToString("o");
    }

    public sealed class Labs09To16Client : MonoBehaviour
    {
        public const string LeaderboardId = "trofeos";
        public const string ReceiptSetKey = "labs13.analytics.receipts";
        public const string RivalFallbackId = "demo_publico";

        public async Task PublicarDefensaAsync(string displayName, int nivel, int trofeos, List<string> equipo)
        {
            var defense = new DefensaPublicaCliente
            {
                Nombre = displayName,
                NivelCuenta = Mathf.Max(1, nivel),
                Trofeos = trofeos,
                Equipo = equipo ?? new List<string>(),
                ActualizadaUtc = DateTime.UtcNow.ToString("o")
            };

            var payload = new Dictionary<string, SaveItem>
            {
                ["defensa"] = new SaveItem(JsonConvert.SerializeObject(defense), null),
                ["nivel"] = new SaveItem(defense.NivelCuenta, null)
            };

            await CloudSaveService.Instance.Data.Player.SaveAsync(
                payload,
                new Unity.Services.CloudSave.Models.Data.Player.SaveOptions(new PublicWriteAccessClassOptions())
            );
        }

        /// <summary>
        /// Lee únicamente la defensa pública del jugador indicado. Devuelve null si no existe,
        /// no es accesible o su JSON no cumple el formato esperado.
        /// </summary>
        public async Task<DefensaPublicaCliente> LeerDefensaDeAsync(string targetPlayerId)
        {
            if (string.IsNullOrWhiteSpace(targetPlayerId))
            {
                Debug.LogWarning("[Lab09] No se puede leer la defensa pública: targetPlayerId está vacío.");
                return null;
            }

            try
            {
                var items = await CloudSaveService.Instance.Data.Player.LoadAsync(
                    new HashSet<string> { "defensa" },
                    new LoadOptions(new PublicReadAccessClassOptions(targetPlayerId))
                );

                if (items == null || !items.TryGetValue("defensa", out var item) || item?.Value == null)
                    return null;

                var json = item.Value.GetAs<string>();
                if (string.IsNullOrWhiteSpace(json)) return null;

                var defense = JsonConvert.DeserializeObject<DefensaPublicaCliente>(
                    json,
                    new JsonSerializerSettings
                    {
                        TypeNameHandling = TypeNameHandling.None,
                        MissingMemberHandling = MissingMemberHandling.Ignore,
                        CheckAdditionalContent = true
                    }
                );
                if (defense == null) return null;

                defense.Nombre = string.IsNullOrWhiteSpace(defense.Nombre) ? "Defensa" : defense.Nombre;
                defense.NivelCuenta = Mathf.Max(1, defense.NivelCuenta);
                defense.Equipo ??= new List<string>();
                defense.Equipo.RemoveAll(string.IsNullOrWhiteSpace);
                defense.ActualizadaUtc ??= string.Empty;
                return defense;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Lab09] No se pudo leer o deserializar la defensa pública de {targetPlayerId}: {ex.Message}");
                return null;
            }
        }

        public async Task<ResultadoBusquedaRivalesCliente> BuscarRivalesAsync()
        {
            Debug.Log("[Lab09] Llamando Tienda.BuscarRival con filtro vacío.");
            try
            {
                var resultado = await CloudCodeService.Instance.CallModuleEndpointAsync<ResultadoBusquedaRivalesCliente>(
                    "Tienda",
                    "BuscarRival",
                    new Dictionary<string, object> { ["filtro"] = string.Empty }
                );
                resultado ??= ResultadoBusquedaRivalesCliente.Vacio("respuesta_vacia", "Cloud Code devolvió una respuesta vacía.");
                resultado.Rivales ??= new List<RivalPublicoCliente>();
                GarantizarRivalFallback(resultado, "sin_rivales");
                Debug.Log($"[Lab09] BuscarRival devolvió estado={resultado.Estado}, rivales={resultado.Rivales.Count}, queries={resultado.Queries}, lecturas={resultado.LecturasConsumidas}. Mensaje: {resultado.Mensaje}");
                return resultado;
            }
            catch (CloudCodeException ex) when (IsEmptyOrBadRequest422(ex))
            {
                Debug.LogWarning($"[Lab09] Cloud Code rechazó BuscarRival con 422; se usará el rival local de respaldo. Revisa la versión desplegada y el contrato del endpoint. {ex.Message}");
                var resultado = ResultadoBusquedaRivalesCliente.Vacio("endpoint_422",
                    "BuscarRival respondió 422. Se usó el rival local de respaldo; revisa el contrato desplegado del endpoint.");
                GarantizarRivalFallback(resultado, "endpoint_422");
                return resultado;
            }
            catch (CloudCodeException ex) when (IsNotFound(ex))
            {
                var resultado = ResultadoBusquedaRivalesCliente.Vacio("recurso_no_encontrado",
                    "Tienda.BuscarRival respondió 404. Se usó el rival local de respaldo; revisa el despliegue de Tienda en development. " + ex.Message);
                GarantizarRivalFallback(resultado, "recurso_no_encontrado");
                return resultado;
            }
        }

        public static void GarantizarRivalFallback(ResultadoBusquedaRivalesCliente resultado, string causa)
        {
            if (resultado == null) return;
            resultado.Rivales ??= new List<RivalPublicoCliente>();
            if (resultado.Rivales.Count > 0) return;

            var displayCause = causa == "recurso_no_encontrado"
                ? "404 Not Found de Tienda.BuscarRival"
                : "búsqueda sin rivales en Cloud Save (" + causa + ")";
            resultado.Rivales.Add(new RivalPublicoCliente
            {
                PlayerId = RivalFallbackId,
                Nivel = 1,
                Tipo = "npc_demo",
                Defensa = new DefensaPublicaCliente
                {
                    Nombre = "Rival local de respaldo",
                    NivelCuenta = 1,
                    Trofeos = 0,
                    Equipo = new List<string> { "HEROE_GUERRERO" },
                    ActualizadaUtc = DateTime.UtcNow.ToString("o")
                }
            });
            resultado.Estado = "fallback_local";
            resultado.Mensaje = "Se seleccionó rival_fallback_01 (ID compatible " + RivalFallbackId + ") porque hubo " +
                                displayCause + ". El combate usa el NPC de demostración del servidor.";
            Debug.LogWarning("[Lab09] " + resultado.Mensaje);
        }

        private static bool IsEmptyOrBadRequest422(CloudCodeException exception)
        {
            var details = exception.Reason + " " + exception.Message;
            return details.Contains("422", StringComparison.OrdinalIgnoreCase) ||
                   details.Contains("Unprocessable Entity", StringComparison.OrdinalIgnoreCase) ||
                   details.Contains("Bad Request", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsNotFound(CloudCodeException exception)
        {
            var details = exception.Reason + " " + exception.Message;
            return details.Contains("404", StringComparison.OrdinalIgnoreCase) ||
                   details.Contains("Not Found", StringComparison.OrdinalIgnoreCase);
        }

        public Task SincronizarTrofeosAsync() =>
            CloudCodeService.Instance.CallModuleEndpointAsync<object>("Tienda", "SincronizarTrofeos", new Dictionary<string, object>());

        public async Task<string> LeerLiveOpsAsync()
        {
            var config = await RemoteConfigService.Instance.FetchConfigsAsync(
                new AtributosUsuario(),
                new AtributosApp { canal = "beta" }
            );

            return "catalogo_economia=" + config.GetJson("catalogo_economia", "{}") +
                   "\nliveops_overrides=" + config.GetJson("liveops_overrides", "{\"activo\":false}");
        }

        public Task<LeaderboardScoresPage> ConsultarRankingAsync() =>
            LeaderboardsService.Instance.GetScoresAsync(LeaderboardId);

        public bool TryRecordReceipt(string receiptId)
        {
            if (string.IsNullOrWhiteSpace(receiptId)) return false;

            var values = new HashSet<string>(
                PlayerPrefs.GetString(ReceiptSetKey, "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries),
                StringComparer.Ordinal
            );

            if (!values.Add(receiptId)) return false;

            PlayerPrefs.SetString(ReceiptSetKey, string.Join("\n", values));
            PlayerPrefs.Save();
            return true;
        }

        public async Task<bool> TryWriteProtectedAsync(string key = "audit_client_write")
        {
            try
            {
                await CloudSaveService.Instance.Data.Player.SaveAsync(
                    new Dictionary<string, SaveItem>
                    {
                        [key] = new SaveItem(DateTime.UtcNow.ToString("O"), null)
                    },
                    new Unity.Services.CloudSave.Models.Data.Player.SaveOptions()
                );
                return true;
            }
            catch (Exception ex)
            {
                Debug.Log("[Lab16] Escritura Protected directa rechazada: " + ex.Message);
                return false;
            }
        }
    }

    [Serializable]
    public sealed class ResultadoBusquedaRivalesCliente
    {
        [JsonProperty("rivales")] public List<RivalPublicoCliente> Rivales = new();
        [JsonProperty("queries")] public int Queries;
        [JsonProperty("lecturasConsumidas")] public int LecturasConsumidas;
        [JsonProperty("estado")] public string Estado = "ok";
        [JsonProperty("mensaje")] public string Mensaje = "";

        public static ResultadoBusquedaRivalesCliente Vacio(string estado, string mensaje) =>
            new() { Estado = estado, Mensaje = mensaje, Rivales = new List<RivalPublicoCliente>() };
    }

    [Serializable]
    public sealed class RivalPublicoCliente
    {
        [JsonProperty("playerId")] public string PlayerId = "";
        [JsonProperty("nivel")] public int Nivel;
        [JsonProperty("tipo")] public string Tipo = "jugador";
        [JsonProperty("defensa")] public DefensaPublicaCliente Defensa = new();
    }
}

