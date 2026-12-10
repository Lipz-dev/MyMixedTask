using AuthenticationAPI.Data;
using Microsoft.EntityFrameworkCore;

namespace AuthenticationAPI.Services;

public class VerifyRequest
{
    private readonly AuthContext _db;

    public VerifyRequest(AuthContext db)
    {
        _db = db;
    }

    public async Task<bool> UserExistsAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);
        return await _db.Users.AnyAsync(u => u.Email == email && u.Password == hashedPassword,
        cancellationToken);
    }

    public async Task<bool> WorkPageExistsAsync(int workPageId)
    {
        return await _db.WorkPages.AnyAsync(wp => wp.Id == workPageId);
    }

    public async Task<bool> AlreadyExistsByIdAsync(string Value, CancellationToken cancellationToken)
    {
        if (Value.GetType() != typeof(string))
            return false;

        if (string.IsNullOrEmpty(Value))
            return false;
        //"No value atributed";

        if (await _db.Users.AnyAsync(u => u.Email == Value, cancellationToken))
            return false; //"Email already exists";

        else if (await _db.Users.AnyAsync(u => u.Name == Value, cancellationToken))
            return false; //"Name already exists";

        return true; // "Value is available";
    }
}