using FluentValidation.TestHelper;
using InvoiceFlow.Payments.Application;
using Xunit;

namespace InvoiceFlow.Payments.Application.UnitTests;

public sealed class GetPaymentByNumberQueryValidatorTests
{
    private readonly GetPaymentByNumberQueryValidator _validator = new();
    private readonly GetPaymentByNumberQuery _validQuery = new(Guid.CreateVersion7(), "PAY-001");

    [Fact]
    public void Should_not_have_errors_when_query_is_valid()
    {
        var result = _validator.TestValidate(_validQuery);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_have_error_when_tenant_id_is_empty()
    {
        var result = _validator.TestValidate(_validQuery with { TenantId = Guid.Empty });

        result.ShouldHaveValidationErrorFor(x => x.TenantId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Should_have_error_when_payment_number_is_empty(string paymentNumber)
    {
        var result = _validator.TestValidate(_validQuery with { PaymentNumber = paymentNumber });

        result.ShouldHaveValidationErrorFor(x => x.PaymentNumber);
    }
}
