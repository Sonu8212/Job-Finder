namespace JobFinder.Domain.Enums
{
    /// <summary>
    /// Canonical role names used with ASP.NET Core Identity's IdentityRole.
    /// Keep these in sync with the roles seeded at startup.
    /// </summary>
    public static class UserRoles
    {
        public const string Admin = "Admin";
        public const string Employer = "Employer";
        public const string JobSeeker = "JobSeeker";

        public static readonly string[] All = { Admin, Employer, JobSeeker };
    }
}
