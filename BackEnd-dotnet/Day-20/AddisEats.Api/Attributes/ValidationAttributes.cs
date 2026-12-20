using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace AddisEats.Api.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class EthiopianMobileAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is string phone &&
        (Regex.IsMatch(phone, @"^09\d{8}$") ||
         Regex.IsMatch(phone, @"^07\d{8}$") ||
         Regex.IsMatch(phone, @"^\+251(9|7)\d{8}$"));
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class EtbAmountAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is not decimal amount || amount <= 0)
            return false;

        return decimal.Round(amount, 2) == amount;
    }
}
