namespace GarageBuddy.Web.Areas.Admin.Controllers;

[Authorize(Policies.ManageUsers)]
public sealed class UserController(UserService users) : RecordController<UserInput>("user")
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation) => View(await users.ListAsync(cancellation));

    protected override Task<UserInput?> FindAsync(Guid id, CancellationToken cancellation) => users.FindAsync(id);

    protected override Task<Result<Guid>> AddAsync(UserInput input, CancellationToken cancellation) => users.CreateAsync(input, cancellation);

    protected override Task<Result> UpdateAsync(Guid id, UserInput input, CancellationToken cancellation) => users.UpdateAsync(id, input, cancellation);
}
