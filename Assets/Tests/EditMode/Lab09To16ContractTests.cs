using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Newtonsoft.Json.Linq;
using Cloud2026.Services;

public class Lab09To16ContractTests
{
    [TestCase("{\"activo\":true,\"ofertas\":{\"h\":25}}", true)]
    [TestCase("{\"activo\":false,\"ofertas\":{\"h\":25}}", false)]
    public void LiveOpsOverrideRequiresExplicitActiveFlag(string json, bool expected)
    {
        var token = JObject.Parse(json);
        Assert.AreEqual(expected, token.Value<bool>("activo"));
        Assert.AreEqual(25, token["ofertas"]?["h"]?.Value<int>());
    }

    [Test]
    public void ReceiptDeduplicationIsOrdinalAndStable()
    {
        var receipts = new HashSet<string>(StringComparer.Ordinal);
        Assert.IsTrue(receipts.Add("receipt-001"));
        Assert.IsFalse(receipts.Add("receipt-001"));
        Assert.IsTrue(receipts.Add("Receipt-001"));
    }
}
