using KcauRsm.Application.Common.Services;
using System.Security.Cryptography;

namespace KcauRsm.Infrastructure.Services;

public sealed class RequestReferenceGenerator : IRequestReferenceGenerator
{
    public string Generate()
    {
        var year = DateTimeOffset.UtcNow.Year;

        var randomPart = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(8)
        );

        return $"KCAU-{year}-{randomPart}";
    }
}