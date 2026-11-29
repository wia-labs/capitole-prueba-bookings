using System.Diagnostics;

namespace Bookings.Api.IntegrationTests;

internal static class DockerAvailability
{
    private static readonly Lazy<bool> Available = new(Probe);

    public static bool Required =>
        string.Equals(Environment.GetEnvironmentVariable("TESTCONTAINERS_REQUIRED"), "true", StringComparison.OrdinalIgnoreCase);

    public static bool IsAvailable => Available.Value;

    // Con TESTCONTAINERS_REQUIRED=true (CI) nunca se omite: si Docker falta, el test debe fallar.
    public static bool ShouldSkip => !Required && !IsAvailable;

    private static bool Probe()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("docker", "info --format {{.ServerVersion}}")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });

            if (process is null)
            {
                return false;
            }

            if (!process.WaitForExit(TimeSpan.FromSeconds(15)))
            {
                process.Kill(entireProcessTree: true);
                return false;
            }

            return process.ExitCode == 0;
        }
        catch (Exception)
        {
            return false;
        }
    }
}

public sealed class DockerFactAttribute : FactAttribute
{
    public DockerFactAttribute()
    {
        if (DockerAvailability.ShouldSkip)
        {
            Skip = "Docker no está disponible.";
        }
    }
}

public sealed class DockerTheoryAttribute : TheoryAttribute
{
    public DockerTheoryAttribute()
    {
        if (DockerAvailability.ShouldSkip)
        {
            Skip = "Docker no está disponible.";
        }
    }
}
