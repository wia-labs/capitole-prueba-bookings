using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.Clock;
using Bookings.Infrastructure.Clock;
using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bookings.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Bookings";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Falta la cadena de conexión '{ConnectionStringName}'.");

        services.AddDbContext<BookingsDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<BookingsDbContext>());
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IBookingReadStore, BookingReadStore>();
        services.AddScoped<IDateTimeOffsetProvider, DateTimeOffsetProvider>();

        services.AddHealthChecks().AddDbContextCheck<BookingsDbContext>("database");

        return services;
    }

    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<BookingsDbContext>();
        await context.Database.MigrateAsync(cancellationToken);
    }
}
