namespace BloodBankManagement.Helpers;

public static class BadgeHelper
{
    public static string Urgency(string urgency) => urgency switch
    {
        "Emergency" => "bg-danger",
        "Urgent" => "bg-warning text-dark",
        _ => "bg-secondary"
    };

    public static string RequestStatus(string status) => status switch
    {
        "Fulfilled" => "bg-success",
        "PartiallyIssued" => "bg-info text-dark",
        "Cancelled" => "bg-secondary",
        _ => "bg-warning text-dark"
    };

    public static string Unit(string status) => status switch
    {
        "Available" => "bg-success",
        "Issued" => "bg-primary",
        "Expired" => "bg-danger",
        _ => "bg-secondary"
    };
}
