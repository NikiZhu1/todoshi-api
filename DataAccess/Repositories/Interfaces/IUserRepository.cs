using DataAccess.Models;

namespace DataAccess.Repositories.Interfaces;

public interface IUserRepository
{
    Task AddAsync(User user);

    Task UpdateAsync(User user);

    Task DeleteAsync(int id);

    Task<User?> GetByUsernameAsync(string username);

    Task<User?> GetByIdAsync(int id);

    Task<IEnumerable<User>> GetAllAsync();
}
