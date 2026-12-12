namespace Oreel.Orders.Contracts;

/// <summary>Lets other modules ask whether a shopper has actually received a product (e.g. for verified reviews).</summary>
public interface IPurchaseVerifier
{
    Task<bool> HasReceivedAsync(Guid userId, Guid productId, CancellationToken cancellationToken);
}
