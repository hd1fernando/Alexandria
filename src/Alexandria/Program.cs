using Alexandria.Configuration;
using Alexandria.Data;
using Alexandria.Data.Repositories;
using Alexandria.Middleware;
using Alexandria.Services.Authors;
using Alexandria.Services.Books;
using Alexandria.Services.Categories;
using Alexandria.Services.Countries;
using Alexandria.Services.Coupons;
using Alexandria.Services.Purchases;
using Alexandria.Services.States;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Logging básico usando o logger nativo do .NET
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// Controllers e documentação Swagger/OpenAPI
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Get connection string with environment variable substitution
var connectionString = DatabaseConfig.GetConnectionString(builder.Configuration);

// Configure DbContext with PostgreSQL
builder.Services.AddDbContext<AlexandriaDbContext>(options =>
    options.UseNpgsql(connectionString));

// Configure FluentMigrator runner
builder.Services.AddFluentMigrator(connectionString);

// Register services and repositories
builder.Services.AddScoped<IAuthorRepository, AuthorRepository>();
builder.Services.AddScoped<IAuthorService, AuthorService>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddScoped<ICountryRepository, CountryRepository>();
builder.Services.AddScoped<ICountryService, CountryService>();
builder.Services.AddScoped<ICouponRepository, CouponRepository>();
builder.Services.AddScoped<ICouponService, CouponService>();
builder.Services.AddScoped<IStateRepository, StateRepository>();
builder.Services.AddScoped<IStateService, StateService>();
builder.Services.AddScoped<IPurchaseRepository, PurchaseRepository>();
builder.Services.AddScoped<IPurchaseService, PurchaseService>();

var app = builder.Build();

// Middleware global de tratamento de exceções
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

// Run migrations on startup if configured
if (DatabaseConfig.IsMigrationEnabled(builder.Configuration))
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    DatabaseConfig.RunMigrations(app.Services, logger);
}

app.Run();

public partial class Program { }
