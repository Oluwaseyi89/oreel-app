using Oreel.SharedKernel;

namespace Oreel.Social.Domain;

public static class SocialErrors
{
    public static readonly Error TitleRequired = Error.Validation("social.pick.title_required", "Give your pick a title.");
    public static readonly Error ProductCount = Error.Validation("social.pick.product_count", $"A pick holds 1 to {Pick.MaxProducts} products.");

    public static Error ProductUnknown(string slug) => Error.Validation("social.pick.product_unknown", $"No product '{slug}' to pick.");

    public static Error PickNotFound(string slug) => Error.NotFound("social.pick.not_found", $"No pick '{slug}'.");

    public static Error ProductNotFound(string slug) => Error.NotFound("social.product.not_found", $"No product '{slug}'.");
}
