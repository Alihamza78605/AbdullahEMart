namespace AbdullahEMart.Services;

/// <summary>
/// Generates human-readable unique order numbers, e.g. AEM-20261215-483920.
/// Uniqueness is finally enforced by a unique database index; checkout
/// retries with a new suffix if a collision ever occurs.
/// </summary>
public static class OrderNumberGenerator
{
    public static string Generate(DateTime utcNow, int suffix)
        => $"AEM-{utcNow:yyyyMMdd}-{suffix:D6}";

    public static string Generate()
        => Generate(DateTime.UtcNow, Random.Shared.Next(0, 1_000_000));
}
