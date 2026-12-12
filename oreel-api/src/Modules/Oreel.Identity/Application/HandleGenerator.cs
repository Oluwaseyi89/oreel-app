using System.Security.Cryptography;
using Oreel.SharedKernel;

namespace Oreel.Identity.Application;

/// <summary>Derives a unique public handle from a display name.</summary>
public sealed class HandleGenerator(IUserRepository users)
{
    private const int MaxBaseLength = 24;

    public async Task<string> GenerateAsync(string displayName, CancellationToken cancellationToken)
    {
        var slug = Slug.From(displayName);
        var root = string.IsNullOrEmpty(slug) ? "member" : slug[..Math.Min(slug.Length, MaxBaseLength)].TrimEnd('-');

        if (!await users.HandleExistsAsync(root, cancellationToken))
        {
            return root;
        }

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var candidate = $"{root}-{RandomNumberGenerator.GetInt32(1000, 10000)}";
            if (!await users.HandleExistsAsync(candidate, cancellationToken))
            {
                return candidate;
            }
        }

        return $"{root}-{Guid.CreateVersion7():N}"[..(root.Length + 13)];
    }
}
