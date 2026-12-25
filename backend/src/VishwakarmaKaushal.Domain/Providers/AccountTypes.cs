namespace VishwakarmaKaushal.Domain.Providers;

/// <summary>
/// Who a provider account is (docs/architecture/business-accounts.md): one professional, or a business with a team
/// whose owner is verified and whose workers have no accounts. Changed only before approval.
/// </summary>
public static class AccountTypes
{
    public const string Individual = "individual";
    public const string Business = "business";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { Individual, Business };
}

/// <summary>The team size a business declares: a band, because the exact number changes every month.</summary>
public static class TeamSizeBands
{
    public static readonly IReadOnlyList<string> Ordered = ["1_10", "11_25", "26_50", "51_100", "100_plus"];

    public static readonly IReadOnlySet<string> All = new HashSet<string>(Ordered);
}
