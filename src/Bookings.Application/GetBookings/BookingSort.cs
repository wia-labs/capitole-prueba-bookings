namespace Bookings.Application.GetBookings;

public enum BookingSortField
{
    Start,
    End,
    CreatedAt,
    ResourceId,
    Status,
}

/// <summary>Ordenación del listado. En la API se expresa como <c>campo</c> (ascendente) o <c>-campo</c> (descendente).</summary>
public readonly record struct BookingSort(BookingSortField Field, bool Descending)
{
    public static BookingSort Default { get; } = new(BookingSortField.Start, false);

    public static string AllowedValues { get; } =
        string.Join(", ", Enum.GetNames<BookingSortField>().Select(name => char.ToLowerInvariant(name[0]) + name[1..]));

    public static bool TryParse(string? value, out BookingSort sort)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            sort = Default;
            return true;
        }

        var descending = text.StartsWith('-');
        var name = descending ? text[1..] : text;

        var field = Enum.GetValues<BookingSortField>()
            .Cast<BookingSortField?>()
            .FirstOrDefault(candidate => string.Equals(candidate.ToString(), name, StringComparison.OrdinalIgnoreCase));

        if (field is { } parsed)
        {
            sort = new BookingSort(parsed, descending);
            return true;
        }

        sort = default;
        return false;
    }
}
