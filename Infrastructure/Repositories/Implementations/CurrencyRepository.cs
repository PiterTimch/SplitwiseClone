namespace SplitwiseClone.Infrastructure.Repositories.Implementations;

using Microsoft.EntityFrameworkCore;
using SplitwiseClone.Application.Interfaces.Repositories;
using SplitwiseClone.Domain.Entities;
using SplitwiseClone.Infrastructure.Data;

public sealed class CurrencyRepository(SplitwiseDbContext dbContext) : ICurrencyRepository
{
    public Task<Currency?> GetByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        dbContext.Currencies.SingleOrDefaultAsync(currency => currency.Code == code, cancellationToken);

    public async Task<IReadOnlyList<Currency>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Currencies.OrderBy(currency => currency.Code).ToListAsync(cancellationToken);
}
