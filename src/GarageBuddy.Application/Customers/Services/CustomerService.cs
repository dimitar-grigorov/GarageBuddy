using GarageBuddy.Application.Customers.Models;
using GarageBuddy.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Application.Customers.Services;

/// <summary>Lists, creates and changes the customers of the garage.</summary>
public sealed class CustomerService(IGarageDbContext db, IIdentityService identityService, TimeProvider clock)
{
    public async Task<List<CustomerListItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        // All of them: a garage has hundreds, and the table in the browser searches and sorts them. The catalogue has thousands, so it comes in pages.
        var customers = await db.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name).ThenBy(c => c.Phone)
            .ToListAsync(cancellationToken);

        var userIds = customers.Select(c => c.UserId).OfType<Guid>().Distinct().ToList();
        var emails = await identityService.GetUserEmailsAsync(userIds, cancellationToken);

        return [.. customers.Select(c => new CustomerListItem(
            c.Id,
            c.Name,
            c.Address,
            c.Email,
            c.Phone,
            c.CompanyName,
            c.ImageUrl,
            c.Description,
            c.UserId is null ? null : emails.GetValueOrDefault(c.UserId.Value),
            c.DeactivatedAt is null))];
    }

    /// <summary>With the phone, which tells two people with one name apart.</summary>
    public Task<List<SelectOption>> GetOptionsAsync(Guid? selectedId = null, CancellationToken cancellationToken = default)
    {
        return db.Customers
            .WhereActive(selectedId)
            .OrderBy(c => c.Name).ThenBy(c => c.Phone)
            .Select(c => new SelectOption(c.Id, c.Phone == null ? c.Name : c.Name + " (" + c.Phone + ")"))
            .ToListAsync(cancellationToken);
    }

    public Task<CustomerInput?> GetForEditAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.Customers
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
        var errors = await ValidateAsync(input, cancellationToken);
        if (errors.Count > 0)
        {
            return errors;
        }

        var customer = new Customer();
        Apply(input, customer);
        customer.SetActive(!input.IsDeactivated, clock);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        return customer.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, CustomerInput input, CancellationToken cancellationToken = default)
    {
        var customer = await db.Customers.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (customer is null)
        {
            return Error.NotFound("customer");
        }

        var errors = await ValidateAsync(input, cancellationToken);
        if (errors.Count > 0)
        {
            return errors;
        }

        Apply(input, customer);
        customer.SetActive(!input.IsDeactivated, clock);
        return await db.SaveIfUnchangedAsync(customer, input.Version, cancellationToken);
    }

    private async Task<List<Error>> ValidateAsync(CustomerInput input, CancellationToken cancellationToken)
    {
        var errors = InputValidator.Validate(input);
        if (errors.Count == 0 && input.UserId is not null && !await identityService.UserExistsAsync(input.UserId.Value, cancellationToken))
        {
            errors.Add(Error.NotFound("user", nameof(input.UserId)));
        }

        return errors;
    }

    private static void Apply(CustomerInput input, Customer customer)
    {
        customer.Name = input.Name;
        customer.Address = input.Address;
        customer.Email = input.Email;
        customer.Phone = input.Phone;
        customer.CompanyName = input.CompanyName;
        customer.ImageUrl = input.ImageUrl;
        customer.Description = input.Description;
        customer.UserId = input.UserId;
    }
}
