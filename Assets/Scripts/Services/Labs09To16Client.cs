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

        public async Task<ResultadoBusquedaRivalesCliente> BuscarRivalesAsync()
        {
            var resultado = await CloudCodeService.Instance.CallModuleEndpointAsync<ResultadoBusquedaRivalesCliente>(
                "Tienda",
                "BuscarRival",
                null
            );

            return resultado ?? new ResultadoBusquedaRivalesCliente();
        }

        public Task SincronizarTrofeosAsync() =>
            CloudCodeService.Instance.CallModuleEndpointAsync<object>("Tienda", "SincronizarTrofeos", null);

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
    }

    [Serializable]
    public sealed class RivalPublicoCliente
    {
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("nivel")] public int Nivel;
        [JsonProperty("defensa")] public DefensaPublicaCliente Defensa;
    }
}
