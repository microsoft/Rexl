// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Linq;

using Microsoft.Rexl;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RexlTest;

[TestClass]
public sealed class TensorDeserializationTests
{
    [TestMethod]
    public void TensorDeserializationRejectsUnsupportedCount()
    {
        var deserializer = new TensorDeserializer((long)int.MaxValue + 1);
        Assert.ThrowsException<InvalidOperationException>(() =>
            Tensor<long>.Deserialize(deserializer, new object()));
    }

    [DataTestMethod]
    [DataRow(0)]
    [DataRow(3)]
    public void TensorDeserializationAcceptsSupportedCount(int count)
    {
        var tensor = Tensor<long>.Deserialize(new TensorDeserializer(count), new object());
        Assert.AreEqual(Shape.Create(count), tensor.Shape);
        CollectionAssert.AreEqual(Enumerable.Repeat(42L, count).ToArray(), tensor.GetValues().ToArray());
    }

    private sealed class TensorDeserializer : Tensor<long>.Deserializer<object>
    {
        private readonly long _count;

        public TensorDeserializer(long count)
        {
            _count = count;
        }

        public override byte ReadByte(object src) => 0x91;

        public override long ReadI8(object src) => _count;

        // Match the declared count so a shape mismatch cannot mask the count limit.
        public override Shape ReadShape(object src) => Shape.Create(_count);

        public override long ReadValue(object src) => 42;

        public override void Check(bool cond, string msg = null)
        {
            if (!cond)
                throw new InvalidOperationException(msg);
        }
    }
}
