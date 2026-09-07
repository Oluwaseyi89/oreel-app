# ModuleRegistration

Each module (Identity, Catalog, Social, Orders, Payments, Reviews,
Notifications) exposes a `IServiceCollection`/`IEndpointRouteBuilder`
extension method (e.g. `AddIdentityModule()`, `MapIdentityModuleEndpoints()`)
that Program.cs calls. Real registration extensions land alongside each
module's first feature branch (see Plan.md §7.3) rather than being stubbed
here ahead of any actual module code.
