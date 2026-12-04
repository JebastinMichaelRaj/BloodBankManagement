namespace BloodBankManagement.Infrastructure;

/// <summary>A domain/validation failure whose message is safe to show to the user.</summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
    public BusinessRuleException(string message, Exception inner) : base(message, inner) { }
}
