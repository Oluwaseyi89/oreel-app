using System.Security.Cryptography;
using Oreel.Orders.Application;

namespace Oreel.Orders.Infrastructure;

/// <summary>"OR" + 8 Crockford base32 characters: ~10^12 combinations, no I/L/O/U to misread.</summary>
internal sealed class RandomOrderNumberGenerator : IOrderNumberGenerator
{
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    public string Next() => "OR" + RandomNumberGenerator.GetString(Alphabet, 8);
}
