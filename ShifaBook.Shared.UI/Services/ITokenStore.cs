namespace ShifaBook.Shared.UI.Services;

public interface ITokenStore
{
    Task<string?> GetTokenAsync();
    Task SetTokenAsync(string? token);
}
