using BusinessLogic.Services.Interfaces;
using DataAccess;
using DataAccess.Models;
using DataAccess.Repositories.Interfaces;

namespace BusinessLogic.Services;

internal class UserService(IUserRepository userRepository) : IUserService
{
    public async Task<string> LoginAsync(string username, string password)
    {
        var user = await userRepository.GetByUsernameAsync(username);

        if (user == null || !PasswordHasher.VerifyPassword(password, user.PasswordHash))
        {
            return string.Empty;
        }

        // успешный вход
        return TokenGeneration.GenerateToken(user.Id);
    }

    public async Task<string> RegisterAsync(string username, string password)
    {
        var existing = await userRepository.GetByUsernameAsync(username);
        if (existing != null)
            return string.Empty;

        var hashedPassword = PasswordHasher.HashPassword(password);

        var user = new User
        {
            Name = username,
            PasswordHash = hashedPassword,
            Created = DateTime.UtcNow
        };

        string token = TokenGeneration.GenerateToken(user.Id);
        await userRepository.AddAsync(user);
        return token;
    }

    public async Task<IEnumerable<User>> GetAllAsync()
    {
        return await userRepository.GetAllAsync();
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        var user = await userRepository.GetByIdAsync(id);
        if (user is null)
            throw new Exception("User is not found");

        return user;
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        var user = await userRepository.GetByUsernameAsync(username);
        if (user is null)
            throw new Exception("User is not found");

        return user;
    }

    public async Task<bool> UpdateAsync(User user)
    {
        var existingUser = await userRepository.GetByIdAsync(user.Id);
        if (existingUser == null)
            return false;

        existingUser.Name = user.Name;
        existingUser.PasswordHash = user.PasswordHash;

        await userRepository.UpdateAsync(existingUser);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var user = await userRepository.GetByIdAsync(id);
        if (user == null)
            return false;

        await userRepository.DeleteAsync(id);
        return true;
    }
}
