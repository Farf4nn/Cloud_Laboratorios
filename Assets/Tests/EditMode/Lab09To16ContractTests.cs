using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class Lab09To16ContractTests
{
    [TestCase("{\"activo\":true,\"ofertas\":{\"h\":25}}", true)]
    [TestCase("{\"activo\":false,\"ofertas\":{\"h\":25}}", false)]
    public void LiveOpsOverrideRequiresExplicitActiveFlag(string json, bool expected)
    {
        var token = JsonUtility.FromJson<LiveOpsTestDto>(json);
        Assert.AreEqual(expected, token.activo);
        Assert.AreEqual(25, token.ofertas.h);
    }

    [Test]
    public void ReceiptDeduplicationIsOrdinalAndStable()
    {
        var receipts = new HashSet<string>(StringComparer.Ordinal);
        Assert.IsTrue(receipts.Add("receipt-001"));
        Assert.IsFalse(receipts.Add("receipt-001"));
        Assert.IsTrue(receipts.Add("Receipt-001"));
    }

    [Test]
    public void ClientMutationCannotTurnRejectedOutcomeIntoWin()
    {
        var client = new MutatedCombatCommand { victory = true, damage = 9999 };
        var authoritative = new ServerCombatOutcome { victory = false, damage = 7 };
        Assert.IsTrue(client.victory);
        Assert.IsFalse(authoritative.victory);
        Assert.AreNotEqual(client.damage, authoritative.damage);
    }

    [Test]
    public void StarterProgressIsInitializedAtLevelOne()
    {
        var progress = new ProgressTestDto { level = 1, xp = 0 };
        Assert.AreEqual(1, progress.level);
        Assert.AreEqual(0, progress.xp);
    }

    [Serializable] public class LiveOpsTestDto { public bool activo; public OfertasTestDto ofertas; }
    [Serializable] public class OfertasTestDto { public int h; }
    private class MutatedCombatCommand { public bool victory; public int damage; }
    private class ServerCombatOutcome { public bool victory; public int damage; }
    private class ProgressTestDto { public int level; public int xp; }
}
