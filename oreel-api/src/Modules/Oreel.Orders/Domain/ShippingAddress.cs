using Oreel.SharedKernel;

namespace Oreel.Orders.Domain;

/// <summary>Where an order ships. <see cref="Country"/> is an ISO 3166-1 alpha-2 code (e.g. NG).</summary>
public sealed record ShippingAddress(
    string FullName,
    string Phone,
    string Line1,
    string? Line2,
    string City,
    string? Region,
    string? PostalCode,
    string Country)
{
    public Result Validate()
    {
        if (string.IsNullOrWhiteSpace(FullName) || string.IsNullOrWhiteSpace(Phone)
            || string.IsNullOrWhiteSpace(Line1) || string.IsNullOrWhiteSpace(City))
        {
            return OrdersErrors.AddressInvalid("Name, phone, street and city are required.");
        }

        return Country is { Length: 2 } && Country.All(char.IsAsciiLetterUpper)
            ? Result.Success()
            : OrdersErrors.AddressInvalid("Country must be a two-letter code such as NG.");
    }
}
