using Alexandria.Data.Entities;
using Alexandria.Data.Repositories;
using Alexandria.Exceptions;
using Alexandria.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Alexandria.Services.Categories;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<CategoryResponse> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name!.Trim();

        if (await _categoryRepository.ExistsByNameAsync(name, cancellationToken))
        {
            throw CreateDuplicateNameException();
        }

        var category = new Category
        {
            Name = name
        };

        try
        {
            await _categoryRepository.AddAsync(category, cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "UX_Categories_Name"
        })
        {
            throw CreateDuplicateNameException();
        }

        return new CategoryResponse
        {
            Id = category.Id,
            Name = category.Name
        };
    }

    private static ValidationException CreateDuplicateNameException()
    {
        return new ValidationException("Name", "A category with this name already exists");
    }
}
