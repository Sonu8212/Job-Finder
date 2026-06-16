namespace JobFinder.Domain.Enums
{
    /// <summary>
    /// Initial job-search credit allocation, granted once at account
    /// creation and decremented by 1 per successful search.
    /// </summary>
    public static class SearchPointsDefaults
    {
        public const int Standard = 10; // JobSeeker / Employer
        public const int Admin = 20;

        public static int ForRole(string role) => role == UserRoles.Admin ? Admin : Standard;
    }
}
