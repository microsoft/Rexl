// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.IO;

using Microsoft.Rexl;
using Microsoft.Rexl.Harness;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RexlTest;

[TestClass]
public sealed class HttpStorageSecurityTests
{
    [TestMethod]
    public void HttpStorageRejectsPrivateAddress()
    {
        var storage = new TestStorage();
        Assert.ThrowsException<IOException>(() =>
            storage.LoadStream(null, Link.CreateHttp("http://127.0.0.1")));
    }

    private sealed class TestStorage : SimpleHarnessBase.LocalFileStorage
    {
    }
}
