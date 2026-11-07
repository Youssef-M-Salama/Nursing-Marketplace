namespace NursingMarketplace.Business.Common;

public static class AppRoles
{
    public const string Client = "Client";
    public const string Nurse = "Nurse";
    public const string Admin = "Admin";

    public static readonly string[] AssignableOnRegistration =
    [
        Client,
        Nurse
    ];
}
