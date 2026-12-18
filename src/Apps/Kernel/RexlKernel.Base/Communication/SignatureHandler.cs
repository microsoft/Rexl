// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Security.Cryptography;
using System.Text;

namespace Microsoft.Rexl.Kernel;

/// <summary>
/// Signature handler for creating and verifying signatures.
/// </summary>
public sealed class SignatureHandler
{
    private readonly Encoding _enc;
    private readonly HMAC _gen;
    private readonly object _lock;

    public SignatureHandler(string key, string algorithm)
    {
        _enc = new UTF8Encoding();

        _gen = HMAC.Create(algorithm.Replace("-", "").ToUpperInvariant());
        _gen.Key = _enc.GetBytes(key);
        _lock = new object();
    }

    public Encoding Enc { get { return _enc; } }

    public string CreateSignature(params byte[][] data)
    {
        // This is stateful so we need to lock.
        lock (_lock)
        {
            byte[] hash = ComputeHash(data);
            // Convert the hash, remove '-', and map to lower case.
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }
    }

    public bool VerifySignature(string signature, params byte[][] data)
    {
        if (string.IsNullOrEmpty(signature))
            return false;

        lock (_lock)
        {
            byte[] supplied;
            try
            {
                supplied = Convert.FromHexString(signature);
            }
            catch (FormatException)
            {
                return false;
            }

            if (supplied.Length != _gen.HashSize / 8)
                return false;

            byte[] expected = ComputeHash(data);
            return CryptographicOperations.FixedTimeEquals(supplied, expected);
        }
    }

    private byte[] ComputeHash(params byte[][] data)
    {
        _gen.Initialize();

        foreach (byte[] item in data)
            _gen.TransformBlock(item, 0, item.Length, null, 0);

        _gen.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return _gen.Hash;
    }
}
