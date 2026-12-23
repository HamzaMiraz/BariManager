namespace BariManager.Api.Models;

public enum ResidentType
{
    Owner,
    Tenant,
    Manager // looks after the flat for the owner (e.g. owner lives elsewhere)
}

public enum CollectionType
{
    Monthly,
    Special
}

public enum PaymentMethod
{
    Cash,
    Bkash,
    Bank
}

public enum UtilityType
{
    Electricity,
    Water,
    Gas
}

public enum ExpenseCategory
{
    Salary,
    Utility,
    Repair,
    Cleaning,
    Other
}
