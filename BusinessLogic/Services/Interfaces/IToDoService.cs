using DataAccess.Models;

namespace BusinessLogic.Services.Interfaces;

public interface IToDoService
{
    Task AddAsync(ToDo toDo);

    Task<bool> UpdateAsync(ToDo toDo);

    Task<bool> DeleteAsync(int id);

    Task<ToDo?> GetByIdAsync(int id);

    Task<IEnumerable<ToDo>> GetByUserIdAsync(int userId);
}
