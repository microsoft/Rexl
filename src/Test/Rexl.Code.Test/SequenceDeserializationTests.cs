// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

using Microsoft.Rexl;
using Microsoft.Rexl.Code;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RexlTest;

[TestClass]
public sealed class SequenceDeserializationTests
{
    private readonly TestEnumTypeManager _tm = new TestEnumTypeManager();
    private readonly DType _type = DType.I8Req.ToSequence();

    [DataTestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void RejectsUnsupportedCountAtSequenceHeader(bool rbin, bool chunked)
    {
        using var stream = new MemoryStream();
        Write(stream, new long[] { 4, 7 }, rbin, chunked);

        // TopHead followed by SeqHead or SeqChkd precedes the fixed-width item count.
        var bytes = stream.GetBuffer().AsSpan(0, (int)stream.Length);
        int header = bytes.IndexOf(new byte[] { 0xA0, chunked ? (byte)0xC4 : (byte)0xC1 });
        Assert.IsTrue(header >= 0);
        var count = bytes.Slice(header + 2, sizeof(long));
        Assert.AreEqual(2L, BinaryPrimitives.ReadInt64LittleEndian(count));
        BinaryPrimitives.WriteInt64LittleEndian(count, (long)int.MaxValue + 1);

        stream.Position = 0;
        var error = Assert.ThrowsException<TargetInvocationException>(() =>
        {
            if (rbin)
            {
                using var reader = _tm.CreateReader(stream, null);
            }
            else
                _tm.TryRead(stream, _type, out _, out _);
        });
        Assert.IsInstanceOfType(error.InnerException, typeof(InvalidDataException));
        Assert.AreEqual(header + 2L + sizeof(long), stream.Position);
    }

    [DataTestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void RoundTripsEmptyAndPopulatedSequences(bool rbin, bool chunked)
    {
        foreach (var values in new[] { Array.Empty<long>(), new long[] { 4, 7 } })
        {
            using var stream = new MemoryStream();
            Write(stream, values, rbin, chunked);
            stream.Position = 0;
            object result;
            if (rbin)
            {
                using var reader = _tm.CreateReader(stream, null);
                result = reader.Run();
            }
            else
                Assert.IsTrue(_tm.TryRead(stream, _type, out _, out result));
            CollectionAssert.AreEqual(values, ((IEnumerable<long>)result).ToArray());
        }
    }

    private void Write(Stream stream, long[] values, bool rbin, bool chunked)
    {
        if (rbin)
        {
            var settings = new TypeManager.RbinSettings(-1, chunked ? 1 : -1, 0);
            Assert.IsTrue(_tm.TryWriteFull(stream, _type, values, settings));
        }
        else
            Assert.IsTrue(_tm.TryWrite(stream, _type, values));
    }
}
