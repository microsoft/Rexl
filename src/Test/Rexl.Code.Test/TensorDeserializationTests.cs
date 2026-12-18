// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;

using Microsoft.Rexl;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RexlTest;

[TestClass]
public sealed class TensorDeserializationTests
{
    [TestMethod]
    public void TensorDeserializationRejectsUnsupportedCount()
    {
        var deserializer = new OversizedTensorDeserializer();
        Assert.ThrowsException<InvalidOperationException>(() =>
            Tensor<long>.Deserialize(deserializer, new object()));
    }

    private sealed class OversizedTensorDeserializer : Tensor<long>.Deserializer<object>
    {
        public override byte ReadByte(object src) => 0x91;

        public override long ReadI8(object src) => (long)int.MaxValue + 1;

        public override Shape ReadShape(object src) => Shape.Scalar;

        public override long ReadValue(object src) => 0;

        public override void Check(bool cond, string msg = null)
        {
            if (!cond)
                throw new InvalidOperationException(msg);
        }
    }
}
