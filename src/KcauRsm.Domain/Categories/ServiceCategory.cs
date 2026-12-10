namespace KcauRsm.Domain.Categories;

public sealed class ServiceCategory
{
    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    private ServiceCategory()
    {
        // Reserved for Entity Framework Core materialization.
    }

    private ServiceCategory(string name)
    {
        Id = Guid.NewGuid();
        Name = name;
        IsActive = true;
    }

    public static ServiceCategory Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Category name is required.",
                nameof(name));
        }

        return new ServiceCategory(name.Trim());
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}