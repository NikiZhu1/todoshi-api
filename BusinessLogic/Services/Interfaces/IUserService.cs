using DataAccess.Models;

namespace BusinessLogic.Services.Interfaces;

public interface IUserService
{
    Task<IEnumerable<User>> GetAllAsync();

    Task<string> LoginAsync(string username, string password);

    Task<string> RegisterAsync(string username, string password);

    Task<bool> UpdateAsync(User user);

    Task<bool> DeleteAsync(int id);

    Task<User?> GetByUsernameAsync(string username);

    Task<User?> GetByIdAsync(int id);
}
