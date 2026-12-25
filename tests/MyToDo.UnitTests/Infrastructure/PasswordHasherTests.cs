using System.Security.Cryptography;
using MyToDo.Infrastructure;
using Xunit;

namespace MyToDo.UnitTests.Infrastructure;

public sealed class PasswordHasherTests
{
    private const string Password = "Passw0rd!23";

    [Fact]
    public void Constructor_NonPositiveIterations_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PasswordHasher(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PasswordHasher(-1));
    }

    [Fact]
    public void Hash_UsesVersionedFormatAndRandomSalt()
    {
        var hasher = new PasswordHasher(1_000);

        var (firstHash, firstSalt) = hasher.Hash(Password);
        var (secondHash, secondSalt) = hasher.Hash(Password);

        Assert.StartsWith("pbkdf2-sha256$1000$", firstHash);
        Assert.NotEqual(firstSalt, secondSalt);
        Assert.NotEqual(firstHash, secondHash);
        Assert.Equal(16, Convert.FromBase64String(firstSalt).Length);
        Assert.Equal(32, Convert.FromBase64String(firstHash.Split('$')[2]).Length);
    }

    [Fact]
    public void Verify_CorrectAndWrongPassword()
    {
        var hasher = new PasswordHasher(1_000);
        var (hash, salt) = hasher.Hash(Password);

        Assert.True(hasher.Verify(Password, hash, salt));
        Assert.False(hasher.Verify("wrong-password", hash, salt));
        Assert.False(hasher.NeedsRehash(hash));
    }

    [Fact]
    public void Verify_LegacyBareBase64Hash_AndMarksItForRehash()
    {
        // Legacy format: bare base64 hash created with 100 000 iterations.
        var salt = RandomNumberGenerator.GetBytes(16);
        var legacyHash = Convert.ToBase64String(
            Rfc2898DeriveBytes.Pbkdf2(Password, salt, 100_000, HashAlgorithmName.SHA256, 32));
        var hasher = new PasswordHasher(PasswordHasher.DefaultIterations);

        Assert.True(hasher.Verify(Password, legacyHash, Convert.ToBase64String(salt)));
        Assert.True(hasher.NeedsRehash(legacyHash));
    }

    [Fact]
    public void NeedsRehash_DetectsOlderIterations()
    {
        var (hash, _) = new PasswordHasher(1_000).Hash(Password);

        Assert.True(new PasswordHasher(2_000).NeedsRehash(hash));
        Assert.False(new PasswordHasher(1_000).NeedsRehash(hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-base64!")]
    [InlineData("pbkdf2-sha256$abc$AAAA")]
    [InlineData("pbkdf2-sha256$1000$not-base64!")]
    [InlineData("other-algorithm$1000$AAAA")]
    public void Verify_MalformedHash_ReturnsFalse(string hash)
    {
        var hasher = new PasswordHasher(1_000);
        var salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));

        Assert.False(hasher.Verify(Password, hash, salt));
        Assert.True(hasher.NeedsRehash(hash));
    }

    [Fact]
    public void Verify_MalformedSalt_ReturnsFalse()
    {
        var hasher = new PasswordHasher(1_000);
        var (hash, _) = hasher.Hash(Password);

        Assert.False(hasher.Verify(Password, hash, "not-base64!"));
    }
}
