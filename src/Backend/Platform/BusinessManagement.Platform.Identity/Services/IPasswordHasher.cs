namespace BusinessManagement.Platform.Identity.Services;

/// <summary>
/// Cryptographic password hashing and verification abstraction.
/// </summary>
public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hashedPassword);
}
