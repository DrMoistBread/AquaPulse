using AquaPulse.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Formatting.Json;

namespace AquaPulse.Infrastructure;

public static class AdmissionRegistration
{
    public static void AddAdmissions(this IServiceCollection services, string directory, TimeSpan lifetime)
    {
        services.AddSingleton(_ => new LoggerConfiguration()
            .WriteTo.File(new JsonFormatter(), Path.Combine(directory, "audit.jsonl"),
                fileSizeLimitBytes: null, retainedFileCountLimit: null)
            .CreateLogger());
        services.AddSingleton<IAdmissionStore>(provider =>
        {
            var logger = provider.GetRequiredService<Serilog.Core.Logger>();
            var factory = new Serilog.Extensions.Logging.SerilogLoggerFactory(logger);
            return new JsonAdmissionStore(directory, factory.CreateLogger<JsonAdmissionStore>());
        });
        services.AddSingleton(provider => new AdmissionService(provider.GetRequiredService<IAdmissionStore>(),
            provider.GetRequiredService<TimeProvider>(), lifetime));
    }
}
