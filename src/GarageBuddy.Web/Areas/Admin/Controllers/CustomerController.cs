using GarageBuddy.Vehicles.Customers;

namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class CustomerController(CustomerService customers, UserService users) : RecordController<CustomerInput>("customer")
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await customers.ListAsync(cancellationToken));

    protected override Task<CustomerInput?> FindAsync(Guid id, CancellationToken cancellationToken) => customers.FindAsync(id, cancellationToken);

    protected override Task<Result<Guid>> AddAsync(CustomerInput input, CancellationToken cancellationToken) =>
        customers.CreateAsync(input, cancellationToken);

    protected override Task<Result> UpdateAsync(Guid id, CustomerInput input, CancellationToken cancellationToken) =>
        customers.UpdateAsync(id, input, cancellationToken);

    protected override async Task FillListsAsync(CustomerInput input, CancellationToken cancellationToken) =>
        ViewBag.Users = await users.GetCustomerOptionsAsync(input.UserId, cancellationToken);
}
