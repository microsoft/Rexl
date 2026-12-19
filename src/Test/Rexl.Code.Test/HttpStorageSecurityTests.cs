// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Rexl;
using Microsoft.Rexl.Harness;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RexlTest;

[TestClass]
public sealed class HttpStorageSecurityTests
{
    [DataTestMethod]
    [DataRow("http://127.0.0.1/", false)]
    [DataRow("http://127.0.0.1/", true)]
    [DataRow("https://[::1]/", false)]
    [DataRow("https://[::1]/", true)]
    [DataRow("http://10.0.0.1/", false)]
    [DataRow("http://10.0.0.1/", true)]
    [DataRow("https://[fd00::1]/", false)]
    [DataRow("https://[fd00::1]/", true)]
    [DataRow("https://mixed.test/", false)]
    [DataRow("https://mixed.test/", true)]
    [DataRow("https://empty.test/", false)]
    [DataRow("https://empty.test/", true)]
    public async Task RejectsRestrictedDestinationBeforeSending(string url, bool useAsync)
    {
        using var storage = new TestStorage();
        var link = Link.CreateHttp(url);
        await Assert.ThrowsExceptionAsync<IOException>(() => storage.ReadAsync(useAsync, link));
        Assert.AreEqual(0, storage.Handler.Requests);
    }

    [DataTestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RejectsRestrictedRedirectWithoutFollowingIt(bool useAsync)
    {
        using var storage = new TestStorage();
        storage.Handler.Status = HttpStatusCode.Redirect;
        storage.Handler.Location = new Uri("https://mixed.test/");
        await Assert.ThrowsExceptionAsync<IOException>(() => storage.ReadAsync(useAsync));
        Assert.AreEqual(1, storage.Handler.Requests);
    }

    [DataTestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task ReportsHttpErrors(bool useAsync)
    {
        using var storage = new TestStorage();
        storage.Handler.Status = HttpStatusCode.NotFound;
        await Assert.ThrowsExceptionAsync<HttpRequestException>(() => storage.ReadAsync(useAsync));
        Assert.AreEqual(1, storage.Handler.Requests);
    }

    [DataTestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task ReadsAllowedResponse(bool useAsync)
    {
        using var storage = new TestStorage();
        Assert.AreEqual("fixture", await storage.ReadAsync(useAsync));
        Assert.AreEqual(1, storage.Handler.Requests);
    }

    [TestMethod]
    public async Task ReadsLocalFileWithoutHttp()
    {
        using var storage = new TestStorage();
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "local");
            var link = Link.CreateGeneric(path);
            Assert.AreEqual("local", await storage.ReadAsync(false, link));
            Assert.AreEqual("local", await storage.ReadAsync(true, link));
            Assert.AreEqual(0, storage.Handler.Requests);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private sealed class TestStorage : SimpleHarnessBase.LocalFileStorage, IDisposable
    {
        public readonly TestHandler Handler = new TestHandler();

        protected override HttpMessageHandler CreateHttpHandler() => Handler;

        protected override IPAddress[] ResolveHost(string host)
        {
            var allowed = IPAddress.Parse("1.1.1.1");
            return host switch
            {
                "public.test" => new[] { allowed },
                "mixed.test" => new[] { allowed, IPAddress.Loopback },
                "empty.test" => Array.Empty<IPAddress>(),
                _ => throw new AssertFailedException($"Unexpected host: {host}"),
            };
        }

        public async Task<string> ReadAsync(bool useAsync, Link link = null)
        {
            link ??= Link.CreateHttp("https://public.test/");
            var result = useAsync ? await LoadStreamAsync(null, link) : LoadStream(null, link);
            using var reader = new StreamReader(result.stream);
            Assert.AreEqual(link.Path, result.full.Path);
            return reader.ReadToEnd();
        }

        public void Dispose() => EnsureHttp().Dispose();
    }

    private sealed class TestHandler : HttpMessageHandler
    {
        public int Requests;
        public HttpStatusCode Status = HttpStatusCode.OK;
        public Uri Location;

        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return new HttpResponseMessage(Status)
            {
                Content = new StringContent("fixture"),
                Headers = { Location = Location },
            };
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(Send(request, cancellationToken));
        }
    }
}
