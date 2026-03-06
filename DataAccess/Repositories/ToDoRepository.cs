using DataAccess.Models;
using DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

internal class ToDoRepository(AppContext context) : IToDoRepository
{
    public async Task AddAsync(ToDo toDo)
    {
        await context.ToDos.AddAsync(toDo);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ToDo toDo)
    {
        context.ToDos.Update(toDo);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var toDo = await context.ToDos.FindAsync(id);
        if (toDo != null)
        {
            context.ToDos.Remove(toDo);
            await context.SaveChangesAsync();
        }
    }

    public async Task<ToDo?> GetByIdAsync(int id)
    {
        return await context.ToDos
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<IEnumerable<ToDo>> GetByUserIdAsync(int userId)
    {
        return await context.ToDos
            .Where(x => x.UserId == userId)
            .ToListAsync();
    }
}
