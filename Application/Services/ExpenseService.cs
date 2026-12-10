namespace SplitwiseClone.Application.Services;

using SplitwiseClone.Application.DTOs.Expenses;
using SplitwiseClone.Application.Exceptions;
using SplitwiseClone.Application.Interfaces;
using SplitwiseClone.Application.Interfaces.Repositories;
using SplitwiseClone.Domain.Entities;
using Microsoft.Extensions.Options;

public sealed class ExpenseService(IUnitOfWork unitOfWork, IExchangeRateProvider exchangeRateProvider, ICurrencyRepository currencies, IOptions<ExpenseOptions> settings) : IExpenseService
{
    public IReadOnlyCollection<ExpenseSplitMode> GetSplitModes() => Enum.GetValues<ExpenseSplitMode>();

    public async Task<IEnumerable<ExpenseResponseDto>> GetAllAsync(int currentUserId, CancellationToken cancellationToken = default)
    {
        var memberships = await unitOfWork.GroupMembers.GetByUserIdAsync(currentUserId, cancellationToken);
        var expenses = new List<Expense>();
        foreach (var membership in memberships)
        {
            expenses.AddRange(await unitOfWork.Expenses.GetByGroupIdAsync(membership.GroupId, cancellationToken));
        }
        expenses.AddRange(await unitOfWork.Expenses.GetUngroupedByUserIdAsync(currentUserId, cancellationToken));

        return expenses.DistinctBy(expense => expense.Id).Select(Map).ToList();
    }

    public async Task<ExpenseResponseDto> GetByIdAsync(int id, int currentUserId, CancellationToken cancellationToken = default)
    {
        var expense = await unitOfWork.Expenses.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new EntityNotFoundException("Expense", id);
        if (expense.GroupId is int groupId)
        {
            await EnsureMemberAsync(groupId, currentUserId, cancellationToken);
        }
        else
        {
            EnsureUngroupedExpenseIsVisible(expense, currentUserId);
        }

        return Map(expense);
    }

    public async Task<IEnumerable<ExpenseResponseDto>> GetByGroupAsync(int groupId, int currentUserId, CancellationToken cancellationToken = default)
    {
        await EnsureMemberAsync(groupId, currentUserId, cancellationToken);
        var expenses = await unitOfWork.Expenses.GetByGroupIdAsync(groupId, cancellationToken);
        return expenses.Select(Map).ToList();
    }

    public async Task<ExpenseResponseDto> CreateAsync(int currentUserId, CreateExpenseDto dto, CancellationToken cancellationToken = default)
    {
        Group? group = null;
        if (dto.GroupId is int groupId)
        {
            group = await GetGroupAsync(groupId, cancellationToken);
            EnsureMembersInSplit(group, dto.Splits!, currentUserId);
        }
        else
        {
            await EnsureValidParticipantsAsync(dto.Splits!, cancellationToken);
        }

        var originalCurrency = (dto.Currency ?? group?.CurrencyCode ?? settings.Value.DefaultCurrency).ToUpperInvariant();
        var groupCurrency = group?.CurrencyCode ?? settings.Value.DefaultCurrency.ToUpperInvariant();
        foreach (var currencyCode in new[] { originalCurrency, groupCurrency }.Distinct())
        {
            if (await currencies.GetByCodeAsync(currencyCode, cancellationToken) is null)
                throw new CurrencyNotFoundException(currencyCode);
        }
        var date = dto.Date ?? DateTime.UtcNow;
        if (date == default) throw new EntityConflictException("Expense date must be a valid date.");
        var expenseDate = DateOnly.FromDateTime(date);
        var rateDate = expenseDate > GetKyivToday() ? GetKyivToday() : expenseDate;
        var rate = originalCurrency == groupCurrency ? 1m : await GetCrossRateAsync(originalCurrency, groupCurrency, rateDate, cancellationToken);
        var convertedCost = decimal.Round(dto.TotalCost * rate, 2, MidpointRounding.AwayFromZero);
        var splits = ExpenseSplitCalculator.Calculate(dto.TotalCost, dto.SplitMode, dto.Splits!);
        if (rate != 1m)
        {
            ConvertShares(splits, convertedCost, rate, true);
            ConvertShares(splits, convertedCost, rate, false);
        }

        var expense = new Expense
        {
            Description = dto.Description.Trim(),
            TotalCost = convertedCost,
            OriginalAmount = dto.TotalCost,
            OriginalCurrencyCode = originalCurrency,
            ExchangeRate = decimal.Round(rate, 6, MidpointRounding.AwayFromZero),
            GroupCurrencyCode = groupCurrency,
            Date = date,
            GroupId = group?.Id,
            CreatedByUserId = currentUserId,
            IsPayment = dto.IsPayment,
            CreatedAt = DateTime.UtcNow,
            Splits = splits.ToList()
        };

        await unitOfWork.Expenses.AddAsync(expense, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(await unitOfWork.Expenses.GetByIdWithDetailsAsync(expense.Id, cancellationToken) ?? expense);
    }

    public async Task UpdateAsync(int id, int currentUserId, UpdateExpenseDto dto, CancellationToken cancellationToken = default)
    {
        var expense = await unitOfWork.Expenses.GetByIdWithSplitsAsync(id, cancellationToken)
            ?? throw new EntityNotFoundException("Expense", id);
        if (expense.GroupId is int groupId)
        {
            await EnsureMemberAsync(groupId, currentUserId, cancellationToken);
        }
        else
        {
            EnsureUngroupedExpenseIsVisible(expense, currentUserId);
        }

        if (expense.CreatedByUserId != currentUserId)
        {
            throw new ExpenseNotOwnedException(id);
        }

        if (expense.GroupId is int existingGroupId)
        {
            var group = await GetGroupAsync(existingGroupId, cancellationToken);
            EnsureMembersInSplit(group, dto.Splits, currentUserId);
        }
        else
        {
            await EnsureValidParticipantsAsync(dto.Splits, cancellationToken);
        }

        var splits = ExpenseSplitCalculator.Calculate(dto.TotalCost, dto.SplitMode, dto.Splits);
        expense.Description = dto.Description.Trim();
        expense.TotalCost = dto.TotalCost;
        expense.Date = dto.Date;
        expense.IsPayment = dto.IsPayment;
        foreach (var oldSplit in expense.Splits.ToList())
        {
            unitOfWork.ExpenseSplits.Delete(oldSplit);
        }

        foreach (var split in splits)
        {
            expense.Splits.Add(split);
        }

        unitOfWork.Expenses.Update(expense);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, int currentUserId, CancellationToken cancellationToken = default)
    {
        var expense = await unitOfWork.Expenses.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new EntityNotFoundException("Expense", id);
        if (expense.GroupId is int groupId)
        {
            await EnsureMemberAsync(groupId, currentUserId, cancellationToken);
        }
        else
        {
            EnsureUngroupedExpenseIsVisible(expense, currentUserId);
        }

        if (expense.CreatedByUserId != currentUserId)
        {
            throw new ExpenseNotOwnedException(id);
        }

        unitOfWork.Expenses.Delete(expense);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Group> GetGroupAsync(int groupId, CancellationToken cancellationToken) =>
        await unitOfWork.Groups.GetByIdWithDetailsAsync(groupId, cancellationToken)
        ?? throw new EntityNotFoundException("Group", groupId);

    private async Task EnsureMemberAsync(int groupId, int currentUserId, CancellationToken cancellationToken)
    {
        var group = await GetGroupAsync(groupId, cancellationToken);
        if (group.Members.All(member => member.UserId != currentUserId))
        {
            throw new GroupAccessDeniedException(currentUserId, groupId);
        }
    }

    private async Task EnsureValidParticipantsAsync(IReadOnlyCollection<CreateExpenseSplitDto> splits, CancellationToken cancellationToken)
    {
        EnsureUniqueParticipants(splits);
        foreach (var split in splits)
        {
            if (await unitOfWork.Users.GetByIdAsync(split.UserId, cancellationToken) is null)
            {
                throw new EntityNotFoundException("User", split.UserId);
            }
        }
    }

    private static void EnsureMembersInSplit(Group group, IReadOnlyCollection<CreateExpenseSplitDto> splits, int currentUserId)
    {
        EnsureUniqueParticipants(splits);
        var memberIds = group.Members.Select(member => member.UserId).ToHashSet();
        if (splits.Any(split => !memberIds.Contains(split.UserId)))
        {
            var invalidUserId = splits.First(split => !memberIds.Contains(split.UserId)).UserId;
            throw new GroupAccessDeniedException(invalidUserId, group.Id);
        }

        if (!memberIds.Contains(currentUserId))
        {
            throw new GroupAccessDeniedException(currentUserId, group.Id);
        }
    }

    private static void EnsureUniqueParticipants(IReadOnlyCollection<CreateExpenseSplitDto> splits)
    {
        if (splits.Select(split => split.UserId).Distinct().Count() != splits.Count)
        {
            throw new EntityConflictException("An expense can contain only one split per participant.");
        }
    }

    private static void EnsureUngroupedExpenseIsVisible(Expense expense, int currentUserId)
    {
        if (expense.CreatedByUserId != currentUserId && expense.Splits.All(split => split.UserId != currentUserId))
        {
            throw new EntityNotFoundException("Expense", expense.Id);
        }
    }

    private static ExpenseResponseDto Map(Expense expense) => new(
        expense.Id,
        expense.Description,
        expense.TotalCost,
        expense.OriginalAmount,
        expense.OriginalCurrencyCode,
        expense.ExchangeRate,
        expense.GroupCurrencyCode,
        expense.Date,
        expense.GroupId,
        expense.Group?.Name,
        expense.CreatedByUserId,
        expense.CreatedByUser?.FullName,
        expense.IsPayment,
        expense.CreatedAt,
        expense.Splits.Select(split => new ExpenseSplitResponseDto(
            split.Id,
            split.UserId,
            split.User?.FullName,
            split.PaidShare,
            split.OwedShare)).ToList(),
        expense.ReceiptKey is not null);

    private async Task<decimal> GetCrossRateAsync(string source, string target, DateOnly date, CancellationToken cancellationToken)
    {
        var sourceRate = await exchangeRateProvider.GetHryvniaRateAsync(source, date, cancellationToken);
        var targetRate = await exchangeRateProvider.GetHryvniaRateAsync(target, date, cancellationToken);
        return decimal.Round(sourceRate / targetRate, 6, MidpointRounding.AwayFromZero);
    }

    private static void ConvertShares(IReadOnlyList<ExpenseSplit> splits, decimal total, decimal rate, bool paid)
    {
        foreach (var split in splits)
        {
            if (paid) split.PaidShare = decimal.Round(split.PaidShare * rate, 2, MidpointRounding.AwayFromZero);
            else split.OwedShare = decimal.Round(split.OwedShare * rate, 2, MidpointRounding.AwayFromZero);
        }
        var difference = total - splits.Sum(split => paid ? split.PaidShare : split.OwedShare);
        var largest = splits.OrderByDescending(split => paid ? split.PaidShare : split.OwedShare).First();
        if (paid) largest.PaidShare += difference;
        else largest.OwedShare += difference;
    }

    private static DateOnly GetKyivToday()
    {
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Kyiv"); }
        catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.FindSystemTimeZoneById("FLE Standard Time"); }
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
    }
}
