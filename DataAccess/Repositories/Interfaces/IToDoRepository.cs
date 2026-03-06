using DataAccess.Models;

namespace DataAccess.Repositories.Interfaces;

public interface IToDoRepository
{
    Task AddAsync(ToDo toDo);

    Task UpdateAsync(ToDo toDo);

    Task DeleteAsync(int id);

    Task<ToDo?> GetByIdAsync(int id);

    Task<IEnumerable<ToDo>> GetByUserIdAsync(int userId);
}
