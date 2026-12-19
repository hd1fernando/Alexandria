using Alexandria.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Alexandria.Data.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly AlexandriaDbContext _dbContext;

    public CategoryRepository(AlexandriaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Category> AddAsync(Category category, CancellationToken cancellationToken)
    {
        _dbContext.Set<Category>().Add(category);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return category;
    }

    public Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Category>().AnyAsync(c => c.Name == name, cancellationToken);
    }

    public Task<bool> ExistsByIdAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Category>().AnyAsync(c => c.Id == id, cancellationToken);
    }
}
