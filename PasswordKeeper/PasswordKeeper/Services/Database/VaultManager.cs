using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PasswordKeeper.Results;

namespace PasswordKeeper.Services.Database;

/// <summary>
/// Turns a master password into the SQLCipher key for the vault and owns the
/// database connection string. <see cref="ConnectionString"/> is only valid
/// after <see cref="UnlockAsync"/> succeeds.
/// </summary>
public class VaultManager
{
    private const int KEY_SIZE_BYTES = 32;
    private const int PBKDF2_ITERATIONS = 200_000;

    // HKDF info that domain-separates the value encryption key from the database key
    private static readonly byte[] ValueKeyInfo = "PasswordKeeper.ValueEncryption"u8.ToArray();

    private string? _connectionString;
    public string ConnectionString =>
        _connectionString ?? throw new InvalidOperationException("The vault has not been unlocked");

    private byte[]? _valueKey;

    /// <summary>
    /// AES-256 key for encrypting individual password values. Only valid after
    /// <see cref="UnlockAsync"/> succeeds.
    /// </summary>
    public ReadOnlyMemory<byte> ValueKey =>
        _valueKey ?? throw new InvalidOperationException("The vault has not been unlocked");

    public string VaultDirectory { get; } =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PasswordKeeper"
        );

    public string DatabasePath => Path.Combine(VaultDirectory, "passwords.db");
    public string SaltPath => Path.Combine(VaultDirectory, "vault.salt");

    public bool IsFirstRun => !File.Exists(DatabasePath);

    public async Task<VaultUnlockResult> UnlockAsync(string masterPassword)
    {
        var exist = !IsFirstRun;
        byte[]? valueKey = null;

        try
        {
            Directory.CreateDirectory(VaultDirectory);

            var key = DeriveKey(masterPassword, GetOrCreateSalt());
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = DatabasePath,
                Password = $"x'{Convert.ToHexString(key)}'",
            };
            _connectionString = builder.ToString();

            valueKey = HKDF.DeriveKey(
                HashAlgorithmName.SHA256,
                key,
                KEY_SIZE_BYTES,
                info: ValueKeyInfo
            );

            CryptographicOperations.ZeroMemory(key);

            await using var probe = new VaultContext(
                new DbContextOptionsBuilder<VaultContext>()
                    .UseSqlite(_connectionString)
                    .UseSnakeCaseNamingConvention()
                    .Options,
                this
            );

            // Opens the database with the key: a wrong key fails here as "file is not a database"
            await probe.Database.EnsureCreatedAsync();

            _valueKey = valueKey;
            return VaultUnlockResult.Success(exist ? "Vault unlocked" : "Vault created");
        }
        catch (SqliteException)
        {
            _connectionString = null;
            if (valueKey is not null)
                CryptographicOperations.ZeroMemory(valueKey);

            return VaultUnlockResult.Failure(
                exist ? "Incorrect master password" : "Could not create the vault database"
            );
        }
    }

    private byte[] GetOrCreateSalt()
    {
        if (File.Exists(SaltPath))
            return File.ReadAllBytes(SaltPath);

        var salt = RandomNumberGenerator.GetBytes(KEY_SIZE_BYTES / 2);
        File.WriteAllBytes(SaltPath, salt);

        return salt;
    }

    private static byte[] DeriveKey(string masterPassword, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(
            masterPassword,
            salt,
            PBKDF2_ITERATIONS,
            HashAlgorithmName.SHA256,
            KEY_SIZE_BYTES
        );
}
