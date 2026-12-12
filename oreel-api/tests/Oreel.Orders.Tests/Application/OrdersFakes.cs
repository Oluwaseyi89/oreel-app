using Microsoft.Extensions.Options;
using Oreel.Catalog.Contracts;
using Oreel.Orders.Application;
using Oreel.Orders.Domain;
using Oreel.Payments.Contracts;
using Oreel.SharedKernel;

namespace Oreel.Orders.Tests.Application;

internal sealed class MutableClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = now;
}

internal sealed class FakeCatalog : ICatalogLookup
{
    public Dictionary<Guid, VariantSnapshot> Variants { get; } = [];

    public VariantSnapshot Add(long priceCents, int available = 5, bool hazmat = false, bool purchasable = true, string department = "fashion")
    {
        var id = Guid.CreateVersion7();
        var snapshot = new VariantSnapshot(id, Guid.CreateVersion7(), $"product-{Variants.Count}", $"Product {Variants.Count}", "Maison",
            $"SKU-{Variants.Count}", "Black", "M", priceCents, null, available, purchasable, department, department == "hair" ? 14 : 30,
            hazmat, "dress", "#000000");
        Variants[id] = snapshot;
        return snapshot;
    }

    public Task<IReadOnlyList<VariantSnapshot>> GetVariantsAsync(IReadOnlyCollection<Guid> variantIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<VariantSnapshot>>(variantIds.Where(Variants.ContainsKey).Select(id => Variants[id]).ToList());

    public Task<IReadOnlyList<ProductSummary>> GetProductsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ProductSummary>>([]);

    public Task<ProductSummary?> FindProductAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult<ProductSummary?>(null);
}

internal sealed class FakeInventory : IInventory
{
    public Result NextReservation { get; set; } = Result.Success();
    public Dictionary<Guid, IReadOnlyList<StockRequest>> Reserved { get; } = [];
    public List<Guid> Committed { get; } = [];
    public List<Guid> Released { get; } = [];

    public Task<Result> ReserveAsync(Guid orderId, IReadOnlyList<StockRequest> lines, CancellationToken cancellationToken)
    {
        if (NextReservation.IsSuccess)
        {
            Reserved[orderId] = lines;
        }

        return Task.FromResult(NextReservation);
    }

    public Task CommitAsync(Guid orderId, CancellationToken cancellationToken)
    {
        Committed.Add(orderId);
        return Task.CompletedTask;
    }

    public Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken)
    {
        Released.Add(orderId);
        return Task.CompletedTask;
    }
}

internal sealed class FakePayments : IPaymentService
{
    public bool FailStart { get; set; }
    public List<PaymentRequest> Started { get; } = [];
    public List<Guid> Refunded { get; } = [];

    public Task<Result<PaymentSession>> StartAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        Started.Add(request);
        return Task.FromResult(FailStart
            ? Result<PaymentSession>.Failure(Error.Conflict("payments.provider_unavailable", "Provider down."))
            : Result<PaymentSession>.Success(new PaymentSession(Guid.CreateVersion7(), "sandbox", $"ref-{request.OrderNumber}", "https://pay.test/x")));
    }

    public Task<Result> RefundAsync(Guid orderId, CancellationToken cancellationToken)
    {
        Refunded.Add(orderId);
        return Task.FromResult(Result.Success());
    }
}

internal sealed class SequentialNumbers : IOrderNumberGenerator
{
    private int _next = 1000;

    public string Next() => $"OR{_next++}";
}

internal sealed class InMemoryOrdersStore : ICartRepository, IOrderRepository, IFxRateRepository, IOrdersUnitOfWork
{
    public List<Cart> Carts { get; } = [];
    public List<Order> Orders { get; } = [];
    public Dictionary<string, decimal> Rates { get; } = new() { ["USD"] = 1m, ["NGN"] = 1550m, ["EUR"] = 0.92m, ["GBP"] = 0.79m };
    public int Commits { get; private set; }

    public Task<Cart?> FindAsync(Guid cartId, CancellationToken cancellationToken) =>
        Task.FromResult(Carts.FirstOrDefault(c => c.Id == cartId));

    public Task<Cart?> FindByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        Task.FromResult(Carts.FirstOrDefault(c => c.OwnerId == ownerId));

    public void Add(Cart cart) => Carts.Add(cart);

    public void Remove(Cart cart) => Carts.Remove(cart);

    public Task<Order?> FindByIdAsync(Guid orderId, CancellationToken cancellationToken) =>
        Task.FromResult(Orders.FirstOrDefault(o => o.Id == orderId));

    public Task<Order?> FindByNumberAsync(string number, CancellationToken cancellationToken) =>
        Task.FromResult(Orders.FirstOrDefault(o => o.Number == number));

    public Task<(IReadOnlyList<Order> Items, int Total)> ListAsync(Guid? userId, OrderStatus? status, int skip, int take, CancellationToken cancellationToken)
    {
        var query = Orders.Where(o => (userId == null || o.UserId == userId) && (status == null || o.Status == status))
            .OrderByDescending(o => o.PlacedAt).ToList();
        return Task.FromResult<(IReadOnlyList<Order>, int)>((query.Skip(skip).Take(take).ToList(), query.Count));
    }

    public Task<IReadOnlyList<Order>> ListAwaitingPaymentSinceAsync(DateTimeOffset placedBefore, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Order>>(Orders
            .Where(o => o.PlacedAt < placedBefore && o.Status is OrderStatus.Pending or OrderStatus.PaymentProcessing).ToList());

    public void Add(Order order) => Orders.Add(order);

    public Task<decimal?> GetRateAsync(string currency, CancellationToken cancellationToken) =>
        Task.FromResult(Rates.TryGetValue(currency, out var rate) ? rate : (decimal?)null);

    public Task<IReadOnlyList<FxRateDto>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<FxRateDto>>(Rates.Select(r => new FxRateDto(r.Key, r.Value, DateTimeOffset.UnixEpoch)).ToList());

    public Task UpsertAsync(string currency, decimal rate, DateTimeOffset at, CancellationToken cancellationToken)
    {
        Rates[currency] = rate;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Commits++;
        return Task.CompletedTask;
    }
}

internal sealed class OrdersHarness
{
    public MutableClock Clock { get; } = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
    public InMemoryOrdersStore Store { get; } = new();
    public FakeCatalog Catalog { get; } = new();
    public FakeInventory Inventory { get; } = new();
    public FakePayments Payments { get; } = new();
    public ShippingOptions Shipping { get; } = new() { FlatRateCents = 1500, FreeOverCents = 50000, HazmatCountries = ["NG", "GB", "US"] };
    public OrderOptions Orders { get; } = new() { PaymentWindowMinutes = 30 };

    private ConfiguredShippingPolicy ShippingPolicy => new(Options.Create(Shipping));

    public CartService Carts => new(Store, Store, new CartViewBuilder(Catalog, ShippingPolicy), Catalog);

    public PlaceOrder Checkout => new(Store, Store, Store, Store, Catalog, Inventory, Payments, ShippingPolicy, ShippingPolicy, new SequentialNumbers(), Clock);

    public OrderQueries Queries => new(Store);

    public OrderLifecycle Lifecycle => new(Store, Store, Inventory, Payments, Clock);

    public PaymentOutcomeHandlers PaymentOutcomes => new(Store, Store, Inventory, Clock);

    public ExpireStaleOrders Expiry => new(Store, Store, Inventory, Clock, Options.Create(Orders));

    public static readonly ShippingAddress Lagos = new("Ada Obi", "+2348000000000", "12 Admiralty Way", null, "Lekki", "Lagos", null, "NG");
}
