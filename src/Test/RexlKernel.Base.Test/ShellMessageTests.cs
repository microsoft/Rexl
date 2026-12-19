// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Text;

using Microsoft.Rexl.Kernel;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RexlTest;

[TestClass]
public sealed class ShellMessageTests
{
    private sealed class TestHost : ChannelHost
    {
        public override string Session => "test";
        public override string User => "test";
        public override Logger Logger { get; } = new Logger("test", LogLevel.None);
        public override SignatureHandler Sig { get; } = new SignatureHandler("fixture-key", "hmac-sha256");
    }

    [TestMethod]
    public void DispatchesOnlyAuthenticatedRequestsAndRecoversAfterRejection()
    {
        var host = new TestHost();
        var received = new List<Message>();
        var handlers = new Dictionary<string, Action<Shell, Message>>
        {
            [MessageContent.Names.KernelInfoRequest] = (_, message) => received.Add(message),
        };
        using var shell = new Shell(host, "shell", "inproc://test", handlers);
        var enc = Encoding.UTF8;
        var header = enc.GetBytes("{\"msg_id\":\"info\",\"msg_type\":\"kernel_info_request\",\"version\":\"5.3\"}");
        var parent = enc.GetBytes("{}");
        var metadata = enc.GetBytes("{\"source\":\"test\"}");
        var content = enc.GetBytes("{}");
        var signature = host.Sig.CreateSignature(header, parent, metadata, content);

        void Process(string sig)
        {
            shell.ProcessFrames(new List<byte[]>
            {
                enc.GetBytes("client"), enc.GetBytes("<IDS|MSG>"), enc.GetBytes(sig),
                header, parent, metadata, content,
            });
        }

        Process(new string('0', signature.Length));
        Process("not-hex");
        Assert.AreEqual(0, received.Count);

        Process(signature);
        Assert.AreEqual(1, received.Count);
        Assert.AreEqual("info", received[0].Header.MessageId);
        Assert.AreEqual("test", received[0].MetaData["source"]);
        Assert.AreEqual(MessageContent.Names.KernelInfoRequest, received[0].Content.GetKind());
    }
}
