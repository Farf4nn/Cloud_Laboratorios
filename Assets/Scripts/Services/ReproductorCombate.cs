using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;

namespace Cloud2026.Services
{
    [Serializable]
    public class BattleHeroCliente
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("vida")] public int Vida;
        [JsonProperty("vidaRestante")] public int VidaRestante;
        [JsonProperty("ataque")] public int Ataque;
        [JsonProperty("defensa")] public int Defensa;
        [JsonProperty("velocidad")] public int Velocidad;
    }

    [Serializable]
    public class AccionCombateCliente
    {
        [JsonProperty("turno")] public int Turno;
        [JsonProperty("atacante")] public string Atacante;
        [JsonProperty("objetivo")] public string Objetivo;
        [JsonProperty("dano")] public int Dano;
        [JsonProperty("vidaRestante")] public int VidaRestante;
    }

    [Serializable]
    public class ProgresoHeroeCliente
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("nivel")] public int Nivel;
        [JsonProperty("experiencia")] public int Experiencia;
    }

    [Serializable]
    public class ProgresoJugadorCliente
    {
        [JsonProperty("ganados")] public int Ganados;
        [JsonProperty("perdidos")] public int Perdidos;
        [JsonProperty("trofeos")] public int Trofeos;
        [JsonProperty("experienciaTotal")] public int ExperienciaTotal;
        [JsonProperty("nivelCuenta")] public int NivelCuenta;
        [JsonProperty("experienciaSiguienteNivel")] public int ExperienciaSiguienteNivel;
        [JsonProperty("heroes")] public List<ProgresoHeroeCliente> Heroes = new List<ProgresoHeroeCliente>();
    }

    [Serializable]
    public class ResultadoCombateCliente
    {
        [JsonProperty("semilla")] public int Semilla;
        [JsonProperty("idRival")] public string IdRival;
        [JsonProperty("equipoPropio")] public List<BattleHeroCliente> EquipoPropio = new List<BattleHeroCliente>();
        [JsonProperty("equipoRival")] public List<BattleHeroCliente> EquipoRival = new List<BattleHeroCliente>();
        [JsonProperty("victoria")] public bool Victoria;
        [JsonProperty("turnos")] public int Turnos;
        [JsonProperty("battleLog")] public List<AccionCombateCliente> BattleLog = new List<AccionCombateCliente>();
        [JsonProperty("recompensaOro")] public int RecompensaOro;
        [JsonProperty("recompensaExperiencia")] public int RecompensaExperiencia;
        [JsonProperty("progreso")] public ProgresoJugadorCliente Progreso;
        [JsonProperty("progresoAnterior")] public ProgresoJugadorCliente ProgresoAnterior;
        [JsonProperty("saldoResultante")] public int SaldoResultante;
        [JsonProperty("inventarioHeroes")] public List<string> InventarioHeroes = new List<string>();
        [JsonProperty("repeticion")] public bool Repeticion;
        [JsonProperty("fechaUtc")] public string FechaUtc;
    }

    /// <summary>
    /// El cliente solo solicita el combate y reproduce la secuencia autoritativa que devuelve
    /// Cloud Code. No recalcula daño, iniciativa ni resultado.
    /// </summary>
    public sealed class ReproductorCombate : MonoBehaviour
    {
        [Header("Vista opcional")]
        [SerializeField] private TextMeshProUGUI registroText;
        [SerializeField] private ScrollRect registroScroll;
        [SerializeField] private TextMeshProUGUI resultadoText;
        [SerializeField] private Slider[] barrasEquipoPropio = Array.Empty<Slider>();
        [SerializeField] private Slider[] barrasEquipoRival = Array.Empty<Slider>();
        [SerializeField, Min(0f)] private float segundosPorAccion = 0.6f;

        public event Action<AccionCombateCliente> AccionReproducida;
        public event Action<ResultadoCombateCliente> CombateTerminado;

        private ResultadoCombateCliente _ultimoResultado;

        public async Task<ResultadoCombateCliente> PelearAsync(List<string> equipo, string idRival)
        {
            if (equipo == null || equipo.Count < 1 || equipo.Count > 3)
                throw new ArgumentException("El equipo debe contener entre uno y tres héroes.", nameof(equipo));
            var args = new Dictionary<string, object>
            {
                { "equipo", equipo },
                { "idRival", idRival }
            };

            try
            {
                var result = await CloudCodeService.Instance.CallModuleEndpointAsync<ResultadoCombateCliente>(
                    "Tienda", "ResolverCombate", args);
                await ReproducirAsync(result);
                _ultimoResultado = result;
                return result;
            }
            catch (CloudCodeException ex)
            {
                Debug.LogError($"[Combate] Cloud Code rechazó la solicitud ({ex.Reason}): {ex.Message}");
                throw;
            }
            catch (RequestFailedException ex)
            {
                Debug.LogError($"[Combate] Falló la solicitud ({ex.ErrorCode}): {ex.Message}");
                throw;
            }
        }

        public async Task<ResultadoCombateCliente> RepetirAsync()
        {
            try
            {
                var result = await CloudCodeService.Instance.CallModuleEndpointAsync<ResultadoCombateCliente>(
                    "Tienda", "RepetirCombate", new Dictionary<string, object>());
                if (_ultimoResultado != null && !MismoBattleLog(_ultimoResultado.BattleLog, result.BattleLog))
                    Debug.LogError("[Combate] La repetición no coincide con el battle log recibido anteriormente.");
                else if (_ultimoResultado != null)
                    Debug.Log("[Combate] Repetición determinista: mismo battle log.");

                await ReproducirAsync(result);
                return result;
            }
            catch (CloudCodeException ex)
            {
                Debug.LogError($"[Combate] No se pudo repetir ({ex.Reason}): {ex.Message}");
                throw;
            }
            catch (RequestFailedException ex)
            {
                Debug.LogError($"[Combate] Falló la repetición ({ex.ErrorCode}): {ex.Message}");
                throw;
            }
        }

        /// <summary>Intento de laboratorio: los datos de combate extra no forman parte de la firma del endpoint.</summary>
        public async Task<ResultadoCombateCliente> IntentarTrampaAsync(List<string> equipo, string idRival)
        {
            var args = new Dictionary<string, object>
            {
                { "equipo", equipo }, { "idRival", idRival },
                { "dano", 9999 }, { "victoria", true }, { "semilla", 856593371 }
            };
            try
            {
                var result = await CloudCodeService.Instance.CallModuleEndpointAsync<ResultadoCombateCliente>(
                    "Tienda", "ResolverCombate", args);
                Debug.Log($"[Trampa S08] daño/victoria/semilla enviados como extras. El servidor resolvió con semilla {result.Semilla}; victoria={result.Victoria}.");
                await ReproducirAsync(result);
                _ultimoResultado = result;
                return result;
            }
            catch (CloudCodeException ex)
            {
                Debug.LogError($"[Trampa S08] El servidor rechazó la solicitud ({ex.Reason}): {ex.Message}");
                return null;
            }
            catch (RequestFailedException ex)
            {
                Debug.LogError($"[Trampa S08] Error de solicitud ({ex.ErrorCode}): {ex.Message}");
                return null;
            }
        }

        /// <summary>Ejecuta cuatro validaciones negativas. Ninguna debe guardar estado.</summary>
        public async Task EjecutarIntentosInvalidosAsync(List<string> equipoValido)
        {
            await ProbarRechazo("héroe no poseído", new List<string> { "HEROE_COLOSO" }, "bandidos");
            if (equipoValido != null && equipoValido.Count > 0)
                await ProbarRechazo("héroe duplicado", new List<string> { equipoValido[0], equipoValido[0] }, "bandidos");
            await ProbarRechazo("más de tres héroes", new List<string> { "HEROE_GUERRERO", "HEROE_ARQUERA", "HEROE_MAGO", "HEROE_COLOSO" }, "bandidos");
            await ProbarRechazo("rival inexistente", equipoValido, "rival_inexistente");
        }

        private static async Task ProbarRechazo(string nombre, List<string> equipo, string idRival)
        {
            try
            {
                var args = new Dictionary<string, object> { { "equipo", equipo }, { "idRival", idRival } };
                await CloudCodeService.Instance.CallModuleEndpointAsync<ResultadoCombateCliente>(
                    "Tienda", "ResolverCombate", args);
                Debug.LogError($"[Validación S08] El caso '{nombre}' no fue rechazado por el servidor.");
            }
            catch (CloudCodeException ex)
            {
                Debug.Log($"[Validación S08] '{nombre}' rechazado por el servidor ({ex.Reason}): {ex.Message}");
            }
            catch (RequestFailedException ex)
            {
                Debug.LogError($"[Validación S08] Error no esperado en '{nombre}' ({ex.ErrorCode}): {ex.Message}");
            }
        }

        public static bool MismoBattleLog(
            IReadOnlyList<AccionCombateCliente> a, IReadOnlyList<AccionCombateCliente> b)
        {
            if (a == null || b == null || a.Count != b.Count) return false;
            for (var i = 0; i < a.Count; i++)
            {
                if (a[i].Turno != b[i].Turno || a[i].Atacante != b[i].Atacante ||
                    a[i].Objetivo != b[i].Objetivo || a[i].Dano != b[i].Dano ||
                    a[i].VidaRestante != b[i].VidaRestante)
                    return false;
            }
            return true;
        }

        private async Task ReproducirAsync(ResultadoCombateCliente result)
        {
            if (result == null) throw new InvalidOperationException("Cloud Code devolvió un combate vacío.");
            InicializarBarras(barrasEquipoPropio, result.EquipoPropio);
            InicializarBarras(barrasEquipoRival, result.EquipoRival);
            if (registroText != null) registroText.text = string.Empty;
            if (resultadoText != null) resultadoText.text = "Reproduciendo combate...";

            var log = new StringBuilder();
            foreach (var accion in result.BattleLog ?? new List<AccionCombateCliente>())
            {
                AplicarVida(barrasEquipoPropio, result.EquipoPropio, accion.Objetivo, accion.VidaRestante);
                AplicarVida(barrasEquipoRival, result.EquipoRival, accion.Objetivo, accion.VidaRestante);
                log.AppendLine($"Turno {accion.Turno}: {accion.Atacante} causa {accion.Dano} a {accion.Objetivo} (vida {accion.VidaRestante}).");
                if (registroText != null)
                {
                    registroText.text = log.ToString();
                    if (registroScroll != null)
                    {
                        Canvas.ForceUpdateCanvases();
                        registroScroll.verticalNormalizedPosition = 0f;
                    }
                }
                AccionReproducida?.Invoke(accion);
                await Task.Delay(TimeSpan.FromSeconds(Math.Max(0f, segundosPorAccion)));
            }

            if (resultadoText != null)
                resultadoText.text = result.Victoria
                    ? $"Victoria · +{result.RecompensaOro} ORO · saldo {result.SaldoResultante}"
                    : $"Derrota · saldo {result.SaldoResultante} ORO";
            CombateTerminado?.Invoke(result);
        }

        private static void InicializarBarras(Slider[] sliders, List<BattleHeroCliente> equipo)
        {
            if (sliders == null || equipo == null) return;
            for (var i = 0; i < sliders.Length && i < equipo.Count; i++)
            {
                if (sliders[i] == null) continue;
                sliders[i].maxValue = Math.Max(1, equipo[i].Vida);
                sliders[i].value = equipo[i].Vida;
            }
        }

        private static void AplicarVida(
            Slider[] sliders, List<BattleHeroCliente> equipo, string objetivo, int vidaRestante)
        {
            if (sliders == null || equipo == null) return;
            var index = equipo.FindIndex(h => h.Id == objetivo);
            if (index >= 0 && index < sliders.Length && sliders[index] != null)
                sliders[index].value = Mathf.Clamp(vidaRestante, 0, sliders[index].maxValue);
        }
    }
}

