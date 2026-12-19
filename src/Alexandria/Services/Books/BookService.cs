using Alexandria.Data.Entities;
using Alexandria.Data.Repositories;
using Alexandria.Exceptions;
using Alexandria.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Alexandria.Services.Books;

public class BookService : IBookService
{
    private readonly IBookRepository _bookRepository;
    private readonly IAuthorRepository _authorRepository;
    private readonly ICategoryRepository _categoryRepository;

    public BookService(
        IBookRepository bookRepository,
        IAuthorRepository authorRepository,
        ICategoryRepository categoryRepository)
    {
        _bookRepository = bookRepository;
        _authorRepository = authorRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<BookResponse> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken)
    {
        var title = request.Title!.Trim();
        var isbn = request.Isbn!.Trim();
        var errors = new Dictionary<string, string[]>();

        if (request.Price!.Value < 20m)
        {
            errors["Price"] = ["Price must be at least 20"];
        }

        if (request.Pages!.Value < 100)
        {
            errors["Pages"] = ["Pages must be at least 100"];
        }

        if (request.PublicationDate!.Value <= DateTimeOffset.UtcNow)
        {
            errors["PublicationDate"] = ["Publication date must be in the future"];
        }

        if (!await _categoryRepository.ExistsByIdAsync(request.CategoryId!.Value, cancellationToken))
        {
            errors["CategoryId"] = ["Category does not exist"];
        }

        if (!await _authorRepository.ExistsByIdAsync(request.AuthorId!.Value, cancellationToken))
        {
            errors["AuthorId"] = ["Author does not exist"];
        }

        if (await _bookRepository.ExistsByTitleAsync(title, cancellationToken))
        {
            errors["Title"] = ["A book with this title already exists"];
        }

        if (await _bookRepository.ExistsByIsbnAsync(isbn, cancellationToken))
        {
            errors["Isbn"] = ["A book with this ISBN already exists"];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        var book = new Book
        {
            Title = title,
            Summary = request.Summary!,
            TableOfContents = request.TableOfContents,
            Price = request.Price.Value,
            Pages = request.Pages.Value,
            Isbn = isbn,
            PublicationDate = request.PublicationDate.Value,
            CategoryId = request.CategoryId.Value,
            AuthorId = request.AuthorId.Value
        };

        try
        {
            await _bookRepository.AddAsync(book, cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex, "UX_Books_Title"))
        {
            throw new ValidationException("Title", "A book with this title already exists");
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex, "UX_Books_Isbn"))
        {
            throw new ValidationException("Isbn", "A book with this ISBN already exists");
        }

        return ToResponse(book);
    }

    public async Task<IReadOnlyList<BookListItemResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var books = await _bookRepository.GetAllAsync(cancellationToken);

        return books
            .Select(book => new BookListItemResponse
            {
                Id = book.Id,
                Title = book.Title
            })
            .ToList();
    }

    public async Task<BookResponse?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        var book = await _bookRepository.GetByIdAsync(id, cancellationToken);

        return book is null ? null : ToResponse(book);
    }

    private static BookResponse ToResponse(Book book)
    {
        return new BookResponse
        {
            Id = book.Id,
            Title = book.Title,
            Summary = book.Summary,
            TableOfContents = book.TableOfContents,
            Price = book.Price,
            Pages = book.Pages,
            Isbn = book.Isbn,
            PublicationDate = book.PublicationDate,
            CategoryId = book.CategoryId,
            AuthorId = book.AuthorId
        };
    }

    private static bool IsUniqueViolation(DbUpdateException exception, string constraintName)
    {
        return exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        } postgresException && postgresException.ConstraintName == constraintName;
    }
}
