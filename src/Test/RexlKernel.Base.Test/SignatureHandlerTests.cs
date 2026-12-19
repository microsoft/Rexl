// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Security.Cryptography;
using System.Text;

using Microsoft.Rexl.Kernel;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RexlTest;

[TestClass]
public sealed class SignatureHandlerTests
{
    private const string Key = "fixture-key";
    private readonly SignatureHandler _handler = new SignatureHandler(Key, "hmac-sha256");
    private readonly byte[][] _frames =
    {
        Encoding.UTF8.GetBytes("{\"id\":1}"),
        Encoding.UTF8.GetBytes("{}"),
        Encoding.UTF8.GetBytes("{\"n\":2}"),
        Encoding.UTF8.GetBytes("{\"value\":3}"),
    };

    [TestMethod]
    public void SignAndVerifyMatchIndependentHmac()
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(Key));
        var bytes = Encoding.UTF8.GetBytes("{\"id\":1}{}{\"n\":2}{\"value\":3}");
        var expected = Convert.ToHexString(hmac.ComputeHash(bytes)).ToLowerInvariant();

        Assert.AreEqual(expected, _handler.CreateSignature(_frames));
        Assert.IsTrue(_handler.VerifySignature(expected, _frames));
    }

    [DataTestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("abc")]
    [DataRow("zz")]
    [DataRow("00")]
    public void RejectsMalformedSignature(string signature)
    {
        Assert.IsFalse(_handler.VerifySignature(signature, _frames));
    }

    [DataTestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    public void RejectsChangeToAnySignedFrame(int index)
    {
        var signature = _handler.CreateSignature(_frames);
        _frames[index] = Encoding.UTF8.GetBytes("{\"changed\":true}");
        Assert.IsFalse(_handler.VerifySignature(signature, _frames));
    }
}
