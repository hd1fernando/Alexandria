using Alexandria.Data.Entities;
using Alexandria.Data.Repositories;
using Alexandria.Exceptions;
using Alexandria.Models;

namespace Alexandria.Services.Purchases;

public class PurchaseService : IPurchaseService
{
    private readonly ICountryRepository _countryRepository;
    private readonly IStateRepository _stateRepository;
    private readonly IBookRepository _bookRepository;
    private readonly IPurchaseRepository _purchaseRepository;
    private readonly ICouponRepository _couponRepository;

    public PurchaseService(
        ICountryRepository countryRepository,
        IStateRepository stateRepository,
        IBookRepository bookRepository,
        IPurchaseRepository purchaseRepository,
        ICouponRepository couponRepository)
    {
        _countryRepository = countryRepository;
        _stateRepository = stateRepository;
        _bookRepository = bookRepository;
        _purchaseRepository = purchaseRepository;
        _couponRepository = couponRepository;
    }

    public async Task<PurchaseResponse> PreviewAsync(
        CreatePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var (errors, profile) = await ValidateProfileAsync(request, cancellationToken);
        var coupon = await ValidateCouponAsync(request.CouponCode, errors, cancellationToken);

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        return new PurchaseResponse
        {
            Status = "Initiated",
            Email = profile.Email,
            FirstName = profile.FirstName,
            LastName = profile.LastName,
            Document = profile.Document,
            Address = profile.Address,
            AddressComplement = profile.AddressComplement,
            City = profile.City,
            CountryId = profile.CountryId,
            StateId = profile.StateId,
            PhoneNumber = profile.PhoneNumber,
            ZipCode = profile.ZipCode,
            CouponApplied = coupon is not null,
            Coupon = coupon is null ? null : MapCoupon(coupon)
        };
    }

    public async Task<PurchaseCreatedResponse> CreateAsync(
        FinalizePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var (errors, profile) = await ValidateProfileAsync(request, cancellationToken);
        var coupon = await ValidateCouponAsync(request.CouponCode, errors, cancellationToken);

        var cart = request.Cart;
        var cartItems = new List<PurchaseCartItemRequest>();
        decimal? sentTotal = null;

        if (cart is null)
        {
            errors["Cart"] = ["Cart is required"];
        }
        else
        {
            sentTotal = cart.Total;

            if (!cart.Total.HasValue)
            {
                errors["Cart.Total"] = ["Total is required"];
            }
            else if (cart.Total.Value <= 0)
            {
                errors["Cart.Total"] = ["Total must be greater than zero"];
            }

            if (cart.Items is null || cart.Items.Count == 0)
            {
                errors["Cart.Items"] = ["Cart must contain at least one item"];
            }
            else
            {
                cartItems = cart.Items;

                for (var i = 0; i < cartItems.Count; i++)
                {
                    var item = cartItems[i];

                    if (!item.BookId.HasValue)
                    {
                        errors[$"Cart.Items[{i}].BookId"] = ["BookId is required"];
                    }

                    if (!item.Quantity.HasValue)
                    {
                        errors[$"Cart.Items[{i}].Quantity"] = ["Quantity is required"];
                    }
                    else if (item.Quantity.Value <= 0)
                    {
                        errors[$"Cart.Items[{i}].Quantity"] = ["Quantity must be greater than zero"];
                    }
                }
            }
        }

        var requestedBookIds = cartItems
            .Where(item => item.BookId.HasValue)
            .Select(item => item.BookId!.Value)
            .Distinct()
            .ToList();

        var booksById = new Dictionary<long, Book>();
        if (requestedBookIds.Count > 0)
        {
            var books = await _bookRepository.GetByIdsAsync(requestedBookIds, cancellationToken);
            booksById = books.ToDictionary(book => book.Id);
        }

        for (var i = 0; i < cartItems.Count; i++)
        {
            var item = cartItems[i];
            if (item.BookId.HasValue
                && !booksById.ContainsKey(item.BookId.Value)
                && !errors.ContainsKey($"Cart.Items[{i}].BookId"))
            {
                errors[$"Cart.Items[{i}].BookId"] = ["Book does not exist"];
            }
        }

        var hasItemErrors = errors.Keys.Any(key =>
            key.StartsWith("Cart.Items", StringComparison.Ordinal));

        var calculatedTotal = cartItems
            .Where(item => item.BookId.HasValue
                && item.Quantity.HasValue
                && item.Quantity.Value > 0
                && booksById.ContainsKey(item.BookId.Value))
            .Sum(item => booksById[item.BookId!.Value].Price * item.Quantity!.Value);

        var finalTotal = coupon is null
            ? (decimal?)null
            : CalculateFinalTotal(calculatedTotal, coupon.DiscountPercentage);

        var matchesSentTotal = sentTotal.HasValue
            && (sentTotal.Value == calculatedTotal
                || (finalTotal.HasValue && sentTotal.Value == finalTotal.Value));

        if (!hasItemErrors
            && sentTotal.HasValue
            && sentTotal.Value > 0
            && !matchesSentTotal)
        {
            errors["Cart.Total"] = ["Cart total must match the calculated total"];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        var purchase = new Purchase
        {
            Status = "Initiated",
            Email = profile.Email,
            FirstName = profile.FirstName,
            LastName = profile.LastName,
            Document = profile.Document,
            Address = profile.Address,
            AddressComplement = profile.AddressComplement,
            City = profile.City,
            CountryId = profile.CountryId,
            StateId = profile.StateId,
            PhoneNumber = profile.PhoneNumber,
            ZipCode = profile.ZipCode,
            Total = calculatedTotal,
            CouponId = coupon?.Id,
            CouponCode = coupon?.Code,
            CouponDiscountPercentage = coupon?.DiscountPercentage,
            CouponExpirationDate = coupon?.ExpirationDate,
            FinalTotal = finalTotal,
            CreatedAt = DateTimeOffset.UtcNow,
            Items = cartItems
                .Select(item => new PurchaseItem
                {
                    BookId = item.BookId!.Value,
                    Quantity = item.Quantity!.Value,
                    UnitPrice = booksById[item.BookId.Value].Price
                })
                .ToList()
        };

        await _purchaseRepository.AddAsync(purchase, cancellationToken);

        return ToResponse(purchase);
    }

    public async Task<PurchaseCreatedResponse?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        var purchase = await _purchaseRepository.GetByIdAsync(id, cancellationToken);

        return purchase is null ? null : ToResponse(purchase);
    }

    private static PurchaseCreatedResponse ToResponse(Purchase purchase)
    {
        return new PurchaseCreatedResponse
        {
            Id = purchase.Id,
            Status = purchase.Status,
            Email = purchase.Email,
            FirstName = purchase.FirstName,
            LastName = purchase.LastName,
            Document = purchase.Document,
            Address = purchase.Address,
            AddressComplement = purchase.AddressComplement,
            City = purchase.City,
            CountryId = purchase.CountryId,
            StateId = purchase.StateId,
            PhoneNumber = purchase.PhoneNumber,
            ZipCode = purchase.ZipCode,
            Total = purchase.Total,
            CouponApplied = purchase.CouponId.HasValue,
            FinalTotal = purchase.FinalTotal,
            Coupon = MapCoupon(purchase),
            Items = purchase.Items
                .Select(item => new PurchaseItemResponse
                {
                    BookId = item.BookId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice
                })
                .ToList()
        };
    }

    private async Task<(Dictionary<string, string[]> Errors, PurchaseProfile Profile)> ValidateProfileAsync(
        CreatePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (!DocumentValidator.TryNormalize(request.Document, out var document))
        {
            errors["Document"] = ["Document must be a valid CPF or CNPJ"];
        }

        var countryId = request.CountryId!.Value;

        if (!await _countryRepository.ExistsByIdAsync(countryId, cancellationToken))
        {
            errors["CountryId"] = ["Country does not exist"];
        }
        else if (request.StateId.HasValue)
        {
            if (!await _stateRepository.ExistsByIdAndCountryIdAsync(
                    request.StateId.Value,
                    countryId,
                    cancellationToken))
            {
                errors["StateId"] = ["State does not exist for the selected country"];
            }
        }
        else if (await _stateRepository.ExistsByCountryIdAsync(countryId, cancellationToken))
        {
            errors["StateId"] = ["State is required when the selected country has states"];
        }

        var profile = new PurchaseProfile(
            request.Email!.Trim(),
            request.FirstName!.Trim(),
            request.LastName!.Trim(),
            document,
            request.Address!.Trim(),
            request.AddressComplement!.Trim(),
            request.City!.Trim(),
            countryId,
            request.StateId,
            request.PhoneNumber!.Trim(),
            request.ZipCode!.Trim());

        return (errors, profile);
    }

    private async Task<Coupon?> ValidateCouponAsync(
        string? couponCode,
        Dictionary<string, string[]> errors,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(couponCode))
        {
            return null;
        }

        var coupon = await _couponRepository.GetByCodeAsync(couponCode.Trim(), cancellationToken);

        if (coupon is null)
        {
            errors["CouponCode"] = ["Coupon does not exist"];
            return null;
        }

        if (coupon.ExpirationDate <= DateTimeOffset.UtcNow)
        {
            errors["CouponCode"] = ["Coupon has expired"];
            return null;
        }

        return coupon;
    }

    private static decimal CalculateFinalTotal(decimal total, decimal discountPercentage)
    {
        return decimal.Round(total * (100m - discountPercentage) / 100m, 2, MidpointRounding.AwayFromZero);
    }

    private static PurchaseCouponResponse MapCoupon(Coupon coupon)
    {
        return new PurchaseCouponResponse
        {
            Id = coupon.Id,
            Code = coupon.Code,
            DiscountPercentage = coupon.DiscountPercentage,
            ExpirationDate = coupon.ExpirationDate
        };
    }

    private static PurchaseCouponResponse? MapCoupon(Purchase purchase)
    {
        if (!purchase.CouponId.HasValue
            || purchase.CouponCode is null
            || !purchase.CouponDiscountPercentage.HasValue
            || !purchase.CouponExpirationDate.HasValue)
        {
            return null;
        }

        return new PurchaseCouponResponse
        {
            Id = purchase.CouponId.Value,
            Code = purchase.CouponCode,
            DiscountPercentage = purchase.CouponDiscountPercentage.Value,
            ExpirationDate = purchase.CouponExpirationDate.Value
        };
    }

    private sealed record PurchaseProfile(
        string Email,
        string FirstName,
        string LastName,
        string Document,
        string Address,
        string AddressComplement,
        string City,
        long CountryId,
        long? StateId,
        string PhoneNumber,
        string ZipCode);
}
