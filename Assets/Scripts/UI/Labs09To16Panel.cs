using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Cloud2026.Services;
using Unity.Services.CloudCode;

namespace Cloud2026.UI
{
    public sealed class Labs09To16Panel : MonoBehaviour
    {
        [SerializeField] private UGSAuthService auth;
        [SerializeField] private Labs09To16Client labs;
        [SerializeField] private ReproductorCombate combat;
        [SerializeField] private Lab13AnalyticsConsent consent;
        [SerializeField] private TextMeshProUGUI output;
        private readonly List<string> team = new() { "HEROE_GUERRERO" };
        private string rivalPlayerId;

        public void Login() => Run(async () => { await auth.SignInAnonymouslyAsync(); Show("PlayerId: " + auth.PlayerId); });
        public void PublishDefense() => Run(async () => { await labs.PublicarDefensaAsync("Defensa Lab09", 1, 0, team); Show("Defensa y nivel publicados en Cloud Save Public."); });
        public void SearchRivals() => Run(async () => { var rivals=await labs.BuscarRivalesAsync(); rivalPlayerId=rivals.Rivales.Count>0?rivals.Rivales[0].PlayerId:null; Show("Rivales públicos: " + JsonUtility.ToJson(rivals,true)+"\nSeleccionado: "+(rivalPlayerId??"sin rival")); });
        public void FightPvp() => Run(async () => { if(string.IsNullOrWhiteSpace(rivalPlayerId)) throw new InvalidOperationException("Busca rivales antes de combatir."); var r=await combat.PelearAsync(team,rivalPlayerId); Show("PvP autoritativo contra "+rivalPlayerId+" victoria="+r.Victoria+"\n"+JsonUtility.ToJson(r,true)); });
        public void Fight() => Run(async () => { var r=await combat.PelearAsync(team,"bandidos"); var oldLevel=r.ProgresoAnterior?.Heroes?.Find(h=>h.Id=="HEROE_GUERRERO")?.Nivel??1; var newLevel=r.Progreso?.Heroes?.Find(h=>h.Id=="HEROE_GUERRERO")?.Nivel??oldLevel; Show("Combate: victoria="+r.Victoria+" ORO="+r.SaldoResultante+" XP="+r.RecompensaExperiencia+" nivel Guerrero="+oldLevel+" → "+newLevel+"\n"+JsonUtility.ToJson(r,true)); });
        public void Repeat() => Run(async () => { var r=await combat.RepetirAsync(); Show("Repetición determinista\n"+JsonUtility.ToJson(r,true)); });
        public void Ranking() => Run(async () => { await labs.SincronizarTrofeosAsync(); var page=await labs.ConsultarRankingAsync(); Show("Ranking trofeos actualizado\n"+JsonUtility.ToJson(page,true)); });
        public void LiveOps() => Run(async () => { var status=await labs.LeerLiveOpsAsync(); Show("Remote Config base + override:\n"+status); });
        public void GrantConsent() { consent.GrantConsent(); Show("Consentimiento de Analytics concedido explícitamente."); }
        public void RevokeConsent() { consent.RevokeConsent(); Show("Consentimiento revocado; Analytics permanece desactivado."); }
        public void EmitSampleEvents() { foreach(var e in new[]{"battle_started","battle_completed","pvp_defense_published","rival_search","purchase_completed","liveops_offer_viewed","liveops_event_started","leaderboard_viewed","protected_write_rejected"}) consent.RecordTypedEvent(e,"lab","Lab13","count",1); Show("9 eventos tipados solicitados (solo con consentimiento y SDK Analytics instalado)."); }
        public void ReceiptDedup() { var first=labs.TryRecordReceipt("LAB13-RECIBO-DEMO-001"); var second=labs.TryRecordReceipt("LAB13-RECIBO-DEMO-001"); if(first) consent.RecordTypedEvent("purchase_completed","lab","Lab13","count",1); Show($"Recibo: primer registro={first}, duplicado aceptado={second}. Evento de compra emitido una vez."); }
        public void ProtectedAuditBeforeInitialization() => Run(async () => { var ok=await labs.TryWriteProtectedAsync("audit_before_init"); Show("Antes de inicializar UGS: "+(ok?"inesperadamente aceptada":"fallo controlado esperado")); });
        public void ProtectedAuditAfterLogin() => Run(async () => { if(!auth.IsSignedIn) throw new InvalidOperationException("Inicia sesión para verificar permisos Protected."); var ok=await labs.TryWriteProtectedAsync("audit_after_login"); Show("Con sesión iniciada, cliente escribe Protected: "+(ok?"INESPERADAMENTE ACEPTADA":"rechazada como se esperaba")); });
        private async void Run(Func<System.Threading.Tasks.Task> fn) { try { await fn(); } catch(Exception e) { Show("Error: "+e.Message); } }
        private void Show(string value) { if(output) output.text=value; Debug.Log("[Labs09-16] "+value); }
    }
}








