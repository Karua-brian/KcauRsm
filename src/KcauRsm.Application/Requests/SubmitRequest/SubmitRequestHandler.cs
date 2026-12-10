
using KcauRsm.Application.Common.Persistence;
using KcauRsm.Application.Common.Services;
using KcauRsm.Domain.Requests;

namespace KcauRsm.Application.Requests.SubmitRequest;

public sealed class SubmitRequestHandler
{
    private readonly IServiceRequestRepository _requests;
    private readonly IServiceCategoryRepository _categories;
    private readonly IRequestReferenceGenerator _references;

    public SubmitRequestHandler(
        IServiceRequestRepository requests,
        IServiceCategoryRepository categories,
        IRequestReferenceGenerator references)
    {
        _requests = requests;
        _categories = categories;
        _references = references;
    }

    public async Task<SubmitRequestResult> HandleAsync(
        SubmitRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.StudentId == Guid.Empty)
            throw new ArgumentException(
                "Student ID is required.",
                nameof(command));

        if (command.CategoryId == Guid.Empty)
            throw new ArgumentException(
                "Category ID is required.",
                nameof(command));

        if (string.IsNullOrWhiteSpace(command.Description))
            throw new ArgumentException(
                "Request description is required.",
                nameof(command));

        var categoryIsActive = await _categories.IsActiveAsync(
            command.CategoryId,
            cancellationToken);

        if (!categoryIsActive)
            throw new InvalidOperationException(
                "The selected service category is unavailable.");

        var now = DateTimeOffset.UtcNow;

        var request = ServiceRequest.Create(
            _references.Generate(),
            command.StudentId,
            command.CategoryId,
            command.Description,
            now);

        await _requests.AddAsync(request, cancellationToken);

        return new SubmitRequestResult(
            request.Id,
            request.Reference
        );
    }
}
