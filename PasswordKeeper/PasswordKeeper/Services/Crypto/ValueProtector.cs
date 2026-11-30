using System;
using System.Security.Cryptography;
using System.Text;

namespace PasswordKeeper.Services.Crypto;

/// <summary>
/// Encrypts secret values with AES-256-GCM before they are written to the
/// vault and decrypts them on read, so plaintext never reaches the database.
/// </summary>
public static class ValueProtector
{
    // Stored payload layout: version || nonce || tag || ciphertext, Base64-encoded
    private const byte VERSION = 1;
    private const int NONCE_SIZE = 12; // standard AES-GCM nonce size
    private const int TAG_SIZE = 16; // full-size GCM authentication tag
    private const int HEADER_SIZE = 1 + NONCE_SIZE + TAG_SIZE;

    public static string Protect(string plaintext, ReadOnlyMemory<byte> key)
    {
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var payload = new byte[HEADER_SIZE + plaintextBytes.Length];

        payload[0] = VERSION;
        var nonce = payload.AsSpan(1, NONCE_SIZE);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(key.Span, TAG_SIZE);
        aes.Encrypt(
            nonce,
            plaintextBytes,
            payload.AsSpan(HEADER_SIZE),
            payload.AsSpan(1 + NONCE_SIZE, TAG_SIZE)
        );

        CryptographicOperations.ZeroMemory(plaintextBytes);
        return Convert.ToBase64String(payload);
    }

    public static string Unprotect(string stored, ReadOnlyMemory<byte> key)
    {
        if (!TryParsePayload(stored, out var payload))
            return stored; // row saved before value encryption existed

        var plaintextBytes = new byte[payload.Length - HEADER_SIZE];

        using var aes = new AesGcm(key.Span, TAG_SIZE);
        aes.Decrypt(
            payload.AsSpan(1, NONCE_SIZE),
            payload.AsSpan(HEADER_SIZE),
            payload.AsSpan(1 + NONCE_SIZE, TAG_SIZE),
            plaintextBytes
        );

        var plaintext = Encoding.UTF8.GetString(plaintextBytes);
        CryptographicOperations.ZeroMemory(plaintextBytes);
        return plaintext;
    }

    private static bool TryParsePayload(string stored, out byte[] payload)
    {
        payload = [];

        var decoded = new byte[stored.Length / 4 * 3]; // upper bound of the decoded size
        if (!Convert.TryFromBase64String(stored, decoded, out var written))
            return false;

        var span = decoded.AsSpan(0, written);
        if (span.Length < HEADER_SIZE || span[0] != VERSION)
            return false;

        payload = span.ToArray();
        return true;
    }
}
