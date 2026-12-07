using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Tienda;

public sealed class BattleHero
{
    [JsonProperty("id")]
    public string Id { get; set; } = "";
    [JsonProperty("vida")] public int Vida { get; set; }
    [JsonProperty("vidaRestante")] public int VidaRestante { get; set; }
    [JsonProperty("ataque")] public int Ataque { get; set; }
    [JsonProperty("defensa")] public int Defensa { get; set; }
    [JsonProperty("velocidad")] public int Velocidad { get; set; }
}
public sealed class AccionCombate
{
    [JsonProperty("turno")] public int Turno { get; set; }
    [JsonProperty("atacante")] public string Atacante { get; set; } = "";
    [JsonProperty("objetivo")] public string Objetivo { get; set; } = "";
    [JsonProperty("dano")] public int Dano { get; set; }
    [JsonProperty("vidaRestante")] public int VidaRestante { get; set; }
}
public sealed class SimulacionCombate
{
    public bool Victoria { get; set; } public int Turnos { get; set; }
    public List<AccionCombate> BattleLog { get; set; } = new();
}
public sealed class ResultadoCombate
{
    [JsonProperty("semilla")] public int Semilla { get; set; }
    [JsonProperty("idRival")] public string IdRival { get; set; } = "";
    [JsonProperty("equipoPropio")] public List<BattleHero> EquipoPropio { get; set; } = new();
    [JsonProperty("equipoRival")] public List<BattleHero> EquipoRival { get; set; } = new();
    [JsonProperty("victoria")] public bool Victoria { get; set; }
    [JsonProperty("turnos")] public int Turnos { get; set; }
    [JsonProperty("battleLog")] public List<AccionCombate> BattleLog { get; set; } = new();
    [JsonProperty("recompensaOro")] public int RecompensaOro { get; set; }
    [JsonProperty("recompensaExperiencia")] public int RecompensaExperiencia { get; set; }
    [JsonProperty("progreso")] public ProgresoJugador Progreso { get; set; } = new();
    [JsonProperty("progresoAnterior")] public ProgresoJugador ProgresoAnterior { get; set; } = new();
    [JsonProperty("saldoResultante")] public int SaldoResultante { get; set; }
    [JsonProperty("inventarioHeroes")] public List<string> InventarioHeroes { get; set; } = new();
    [JsonProperty("repeticion")] public bool Repeticion { get; set; }
    [JsonProperty("fechaUtc")] public string FechaUtc { get; set; } = "";
    public ResultadoCombate Clone() => JsonConvert.DeserializeObject<ResultadoCombate>(JsonConvert.SerializeObject(this))!;
}
public sealed class CombateGuardado
{
    public int Semilla { get; set; } public string IdRival { get; set; } = "";
    public List<BattleHero> EquipoPropio { get; set; } = new(); public List<BattleHero> EquipoRival { get; set; } = new();
    public ResultadoCombate Resultado { get; set; } = new();
}

/// <summary>Simulación pura y reproducible: sus argumentos nunca se mutan.</summary>
public static class SimuladorCombate
{
    public const int MaxTurnos = 100;

    public static SimulacionCombate Simular(
        IReadOnlyList<BattleHero> ownInput, IReadOnlyList<BattleHero> enemyInput, int seed)
    {
        var own = ownInput.Select(Clone).ToList();
        var enemy = enemyInput.Select(Clone).ToList();
        var random = new Random(seed);
        var log = new List<AccionCombate>();
        var turn = 0;
        while (turn < MaxTurnos && own.Any(IsAlive) && enemy.Any(IsAlive))
        {
            turn++;
            var order = own.Where(IsAlive).Concat(enemy.Where(IsAlive))
                .OrderByDescending(h => h.Velocidad).ToList(); // LINQ ordering is stable for ties.
            foreach (var attacker in order)
            {
                if (!IsAlive(attacker)) continue;
                var attackerIsOwn = own.Contains(attacker);
                var targets = (attackerIsOwn ? enemy : own).Where(IsAlive).ToList();
                if (targets.Count == 0) break;
                var target = targets[random.Next(targets.Count)];
                var damage = Math.Max(1, attacker.Ataque + random.Next(-2, 3) - target.Defensa);
                target.VidaRestante = Math.Max(0, target.VidaRestante - damage);
                log.Add(new AccionCombate
                {
                    Turno = turn, Atacante = attacker.Id, Objetivo = target.Id,
                    Dano = damage, VidaRestante = target.VidaRestante
                });
                if (!own.Any(IsAlive) || !enemy.Any(IsAlive)) break;
            }
        }
        return new SimulacionCombate { Victoria = own.Any(IsAlive) && !enemy.Any(IsAlive), Turnos = turn, BattleLog = log };
    }

    private static bool IsAlive(BattleHero hero) => hero.VidaRestante > 0;
    private static BattleHero Clone(BattleHero hero) => new()
    {
        Id = hero.Id, Vida = hero.Vida, VidaRestante = hero.VidaRestante,
        Ataque = hero.Ataque, Defensa = hero.Defensa, Velocidad = hero.Velocidad
    };
}
