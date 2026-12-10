namespace VishwakarmaKaushal.Domain.Providers;

/// <summary>A professional's portfolio: past work as projects with photos, shown on their public page.</summary>
public static class PortfolioRules
{
    public const int MaxProjects = 20;
    public const int MaxPhotosPerProject = 6;
    public const int MinTitleLength = 3;
    public const int MaxTitleLength = 100;
    public const int MaxDescriptionLength = 1000;
    public const int MaxPlaceLength = 80;
    public const int MaxCaptionLength = 200;
    public const int MaxHiddenReasonLength = 500;
    public const int MinYear = 1950;
}

public static class PortfolioStatuses
{
    public const string Published = "published";
    public const string Hidden = "hidden";
}
