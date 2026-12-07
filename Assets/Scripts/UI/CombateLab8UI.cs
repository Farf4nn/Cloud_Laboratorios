using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Services.CloudCode;
using Newtonsoft.Json;
using Cloud2026.Services;

namespace Cloud2026.UI
{
    public sealed class CombateLab8UI : MonoBehaviour
    {
        [SerializeField] private UGSAuthService auth;
        [SerializeField] private ReproductorCombate reproductor;
        [SerializeField] private Button loginButton;
        [SerializeField] private Button pelearButton;
        [SerializeField] private Button repetirButton;
        [SerializeField] private Button trampaButton;
        [SerializeField] private Button invalidosButton;
        [SerializeField] private Button comprarButton;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI estadoText;
        private readonly List<string> equipo = new List<string> { "HEROE_GUERRERO" };
        private bool busy;

        private void Awake()
        {
            loginButton.onClick.AddListener(Login);
            pelearButton.onClick.AddListener(() => Run(() => reproductor.PelearAsync(equipo, "bandidos")));
            repetirButton.onClick.AddListener(() => Run(() => reproductor.RepetirAsync()));
            trampaButton.onClick.AddListener(() => Run(() => reproductor.IntentarTrampaAsync(equipo, "guardia_real")));
            invalidosButton.onClick.AddListener(() => RunInvalidos());
            comprarButton.onClick.AddListener(ComprarGuerrero);
            reproductor.CombateTerminado += MostrarResultado;
            auth.OnSignedIn += OnSignedIn;
            auth.OnSignInFailed += OnLoginFailed;
            statusText.text = "Inicializando Unity Gaming Services…";
            estadoText.text = "Equipo de prueba: Guerrero, Arquera y Mago. Tras el primer combate verás el saldo y el inventario que devuelve el servidor.";
        }

        private void OnDestroy()
        {
            if (reproductor != null) reproductor.CombateTerminado -= MostrarResultado;
            if (auth != null) { auth.OnSignedIn -= OnSignedIn; auth.OnSignInFailed -= OnLoginFailed; }
        }

        private async void Login()
        {
            SetBusy(true, "Iniciando sesión anónima…");
            try { if (await auth.SignInAnonymouslyAsync()) statusText.text = "Sesión anónima iniciada. PlayerId: " + auth.PlayerId; }
            catch (Exception ex) { statusText.text = "Error de inicio de sesión: " + ex.Message; }
            finally { SetBusy(false); }
        }

        private void OnSignedIn(string playerId) => statusText.text = "Sesión anónima iniciada. PlayerId: " + playerId;
        private void OnLoginFailed(string message) => statusText.text = message;

        private async void ComprarGuerrero()
        {
            if (busy) return;
            SetBusy(true, "Preparando el héroe inicial mediante ComprarHeroe…");
            try
            {
                var args = new Dictionary<string, object>
                {
                    { "idCompra", "COMPRA_GUERRERO" }, { "idOperacion", Guid.NewGuid().ToString() }
                };
                var result = await CloudCodeService.Instance.CallModuleEndpointAsync<CompraCliente>("Tienda", "ComprarHeroe", args);
                estadoText.text = result.Aceptada
                    ? $"{result.IdItem} añadido al inventario · ORO restante: {result.SaldoResultante}"
                    : result.Mensaje + " Usa el guerrero que ya tienes, si está en el inventario.";
                statusText.text = "Preparación terminada. Combate disponible con HEROE_GUERRERO.";
            }
            catch (Exception ex) { statusText.text = "No se pudo preparar el guerrero: " + ex.Message; }
            finally { SetBusy(false); }
        }

        private async void Run(Func<System.Threading.Tasks.Task<ResultadoCombateCliente>> action)
        {
            if (busy) return;
            SetBusy(true, "Solicitando operación a Cloud Code…");
            try { await action(); statusText.text = "Operación completada."; }
            catch (Exception ex) { statusText.text = "Solicitud rechazada o fallida: " + ex.Message; }
            finally { SetBusy(false); }
        }

        private async void RunInvalidos()
        {
            if (busy) return;
            SetBusy(true, "Enviando casos inválidos; revisa el registro de errores de servidor…");
            try { await reproductor.EjecutarIntentosInvalidosAsync(equipo); statusText.text = "Casos inválidos enviados. Sus rechazos están en Console."; }
            finally { SetBusy(false); }
        }

        private void MostrarResultado(ResultadoCombateCliente r)
        {
            var heroes = r.InventarioHeroes == null || r.InventarioHeroes.Count == 0 ? "(vacío)" : string.Join(", ", r.InventarioHeroes);
            estadoText.text = $"ORO: {r.SaldoResultante}   |   Inventario de héroes: {heroes}\n" +
                              $"Rival: {r.IdRival}   |   Semilla: {r.Semilla}   |   Acciones: {r.BattleLog?.Count ?? 0}   |   Repetición: {r.Repeticion}";
            statusText.text = r.Repeticion ? "Repetición reproducida; verifica que coincide con la pelea anterior." : "Combate reproducido desde el JSON autoritativo del servidor.";
        }

        private void SetBusy(bool value, string message = null)
        {
            busy = value;
            if (!string.IsNullOrEmpty(message)) statusText.text = message;
            pelearButton.interactable = repetirButton.interactable = trampaButton.interactable = invalidosButton.interactable = comprarButton.interactable = !value;
            loginButton.interactable = !value;
        }

        [Serializable] private sealed class CompraCliente
        {
            [JsonProperty("aceptada")]
            public bool Aceptada { get; set; }
            [JsonProperty("repetida")]
            public bool Repetida { get; set; }
            [JsonProperty("idOperacion")]
            public string IdOperacion { get; set; }
            [JsonProperty("mensaje")]
            public string Mensaje { get; set; }
            [JsonProperty("idItem")]
            public string IdItem { get; set; }
            [JsonProperty("saldoResultante")]
            public int SaldoResultante { get; set; }
        }
    }
}
