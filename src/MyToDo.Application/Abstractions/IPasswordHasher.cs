namespace MyToDo.Application.Abstractions;

public interface IPasswordHasher
{
    (string Hash, string Salt) Hash(string password);
    bool Verify(string password, string hash, string salt);

    /// <summary>True when the stored hash uses fewer iterations than the current policy.</summary>
    bool NeedsRehash(string hash);
}
