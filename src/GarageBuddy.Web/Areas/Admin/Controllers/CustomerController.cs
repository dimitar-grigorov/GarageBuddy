namespace GarageBuddy.Web.Areas.Admin.Controllers;

public sealed class CustomerController(CustomerService customers, UserService users) : RecordController<CustomerInput>("customer")
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation) => View(await customers.ListAsync(cancellation));

    protected override Task<CustomerInput?> FindAsync(Guid id, CancellationToken cancellation) => customers.FindAsync(id, cancellation);

    protected override Task<Result<Guid>> AddAsync(CustomerInput input, CancellationToken cancellation) =>
        customers.CreateAsync(input, cancellation);

    protected override Task<Result> UpdateAsync(Guid id, CustomerInput input, CancellationToken cancellation) =>
        customers.UpdateAsync(id, input, cancellation);

    protected override async Task FillListsAsync(CustomerInput input, CancellationToken cancellation) =>
        ViewBag.Users = await users.CustomerOptionsAsync(input.UserId, cancellation);
}
