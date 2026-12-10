using KcauRsm.API.Endpoints.Requests;

namespace KcauRsm.InfrastructureTests.Api;

public sealed class TrackRequestResponseTests
{
    [Fact]
    public void Response_exposes_only_permitted_tracking_fields()
    {
        var propertyNames = typeof(TrackRequestResponse)
            .GetProperties()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(
            new HashSet<string>(
                ["Reference", "Category", "Status", "CreatedAt", "UpdatedAt"],
                StringComparer.Ordinal),
            propertyNames);
    }
}
