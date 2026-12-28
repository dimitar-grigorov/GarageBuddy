namespace GarageBuddy.Web.Areas.Admin.Controllers;

[Authorize(Policies.ManageUsers)]
public sealed class UserController(UserService users) : RecordController<UserInput>("user")
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await users.ListAsync(cancellationToken));

    protected override Task<UserInput?> FindAsync(Guid id, CancellationToken cancellationToken) => users.FindAsync(id);

    protected override Task<Result<Guid>> AddAsync(UserInput input, CancellationToken cancellationToken) => users.CreateAsync(input, cancellationToken);

    protected override Task<Result> UpdateAsync(Guid id, UserInput input, CancellationToken cancellationToken) => users.UpdateAsync(id, input, cancellationToken);
}
