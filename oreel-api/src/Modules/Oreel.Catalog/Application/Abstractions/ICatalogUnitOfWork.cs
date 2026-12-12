namespace Oreel.Catalog.Application;

public interface ICatalogUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
