using AquaPulse.Domain;

namespace AquaPulse.Application;

public interface IAdmissionStore
{
    Task<T> ExecuteAsync<T>(Func<AdmissionState, T> operation, CancellationToken cancellation);
}
