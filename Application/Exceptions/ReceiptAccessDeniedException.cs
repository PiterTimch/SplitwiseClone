namespace SplitwiseClone.Application.Exceptions;

public sealed class ReceiptAccessDeniedException(int expenseId)
    : Exception($"You do not have access to the receipt for expense {expenseId}.");
