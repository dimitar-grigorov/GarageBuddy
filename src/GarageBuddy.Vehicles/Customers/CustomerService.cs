using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Vehicles;

public sealed record CustomerListItem(
    Guid Id, string Name, string? Address, string? Email, string? Phone, string? CompanyName, string? ImageUrl, string? Description, string? UserName, bool IsActive);

/// <summary>The customers of the garage.</summary>
public sealed class CustomerService(DbContext db, TimeProvider clock)
{
    private DbSet<Customer> Customers => db.Set<Customer>();

    public Task<List<CustomerListItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        return Customers
            .OrderBy(c => c.Name).ThenBy(c => c.Phone)
            .Select(c => new CustomerListItem(
                c.Id,
                c.Name,
                c.Address,
                c.Email,
                c.Phone,
                c.CompanyName,
                c.ImageUrl,
                c.Description,
                db.Set<User>().Where(u => u.Id == c.UserId).Select(u => u.Email).FirstOrDefault(),
                c.DeactivatedAt == null))
            .ToListAsync(cancellationToken);
    }

    /// <summary>Customers for a drop-down list. A deactivated one is included only if it is already chosen.</summary>
    public Task<List<Option>> GetOptionsAsync(Guid? chosen = null, CancellationToken cancellationToken = default)
    {
        return Customers
            .Where(c => c.DeactivatedAt == null || c.Id == chosen)
            .OrderBy(c => c.Name).ThenBy(c => c.Phone)
            .Select(c => new Option(c.Id, c.Phone == null ? c.Name : c.Name + " (" + c.Phone + ")"))
            .ToListAsync(cancellationToken);
    }

    public Task<CustomerInput?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Customers
            .Where(c => c.Id == id)
            .Select(c => new CustomerInput
            {
                Name = c.Name,
                Address = c.Address,
                Email = c.Email,
                Phone = c.Phone,
                CompanyName = c.CompanyName,
                ImageUrl = c.ImageUrl,
                Description = c.Description,
                UserId = c.UserId,
                IsDeactivated = c.DeactivatedAt != null,
                Version = c.Version,
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Result<Guid>> CreateAsync(CustomerInput input, CancellationToken cancellationToken = default)
    {
        if (await CheckAsync(input, cancellationToken) is { Count: > 0 } errors)
        {
            return Result<Guid>.Failure(errors);
        }

        var customer = new Customer();
        Apply(input, customer);
        Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        return customer.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, CustomerInput input, CancellationToken cancellationToken = default)
    {
        if (await Customers.SingleOrDefaultAsync(c => c.Id == id, cancellationToken) is not { } customer)
        {
            return Error.NotFound("customer");
        }

        if (await CheckAsync(input, cancellationToken) is { Count: > 0 } errors)
        {
            return Result.Failure(errors);
        }

        Apply(input, customer);
        return await db.SaveIfUnchangedAsync(customer, input.Version, cancellationToken);
    }

    private async Task<IReadOnlyList<Error>> CheckAsync(CustomerInput input, CancellationToken cancellationToken)
    {
        var errors = input.Validate();
        return errors.Count == 0 && input.UserId is { } userId && !await db.Set<User>().AnyAsync(u => u.Id == userId, cancellationToken)
            ? [Error.NotFound("user", nameof(input.UserId))]
            : errors;
    }

    private void Apply(CustomerInput input, Customer customer)
    {
        customer.Name = input.Name.Trim();
        customer.Address = input.Address.TrimToNull();
        customer.Email = input.Email.TrimToNull();
        customer.Phone = input.Phone.TrimToNull();
        customer.CompanyName = input.CompanyName.TrimToNull();
        customer.ImageUrl = input.ImageUrl.TrimToNull();
        customer.Description = input.Description.TrimToNull();
        customer.UserId = input.UserId;
        customer.SetActive(!input.IsDeactivated, clock);
    }
}
