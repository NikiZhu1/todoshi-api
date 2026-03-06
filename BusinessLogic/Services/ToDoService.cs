using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using DataAccess.Repositories.Interfaces;

namespace BusinessLogic.Services;

internal class ToDoService(IToDoRepository toDoRepository) : IToDoService
{
    public async Task AddAsync(ToDo toDo)
    {
        await toDoRepository.AddAsync(toDo);
    }

    public async Task<bool> UpdateAsync(ToDo toDo)
    {
        var existingToDo = await toDoRepository.GetByIdAsync(toDo.Id);
        if (existingToDo == null)
            return false;

        await toDoRepository.UpdateAsync(toDo);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existingToDo = await toDoRepository.GetByIdAsync(id);
        if (existingToDo == null)
            return false;

        await toDoRepository.DeleteAsync(id);
        return true;
    }

    public async Task<ToDo?> GetByIdAsync(int id)
    {
        var todo = await toDoRepository.GetByIdAsync(id);
        if (todo is null)
            throw new Exception("ToDo is not found");
        
        return todo;
    }

    public async Task<IEnumerable<ToDo>> GetByUserIdAsync(int userId)
    {
        return await toDoRepository.GetByUserIdAsync(userId);
    }
}
