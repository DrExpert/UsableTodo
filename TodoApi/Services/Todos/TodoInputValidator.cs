namespace TodoApi.Services.Todos;

internal static class TodoInputValidator
{
    private const int NameLimit = 200;
    private const int DescriptionLimit = 4000;

    internal static bool IsValidDateRange(DateOnly? startDate, DateOnly? dueDate) =>
        startDate is null || dueDate is null || startDate.Value <= dueDate.Value;

    internal static bool IsScheduledInFuture(DateOnly? effectiveStartDate, DateOnly today) =>
        effectiveStartDate is DateOnly start && start > today;

    internal static bool TryNormalizeName(string? input, out string name)
    {
        name = input?.Trim() ?? string.Empty;
        return name.Length is > 0 and <= NameLimit;
    }

    internal static bool TryNormalizeDescription(string? input, out string? description)
    {
        description = string.IsNullOrWhiteSpace(input) ? null : input.Trim();
        return description is null || description.Length <= DescriptionLimit;
    }
}
