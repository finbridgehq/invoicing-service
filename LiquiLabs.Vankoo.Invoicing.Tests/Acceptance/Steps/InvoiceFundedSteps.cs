using LiquiLabs.Vankoo.Invoicing.Application.Commands.InvoicePublication.MarkInvoiceAsFunded;
using LiquiLabs.Vankoo.Invoicing.Application.Commands.InvoicePublication.MarkInvoiceAsPublished;
using LiquiLabs.Vankoo.Invoicing.Domain.Exceptions;
using LiquiLabs.Vankoo.Invoicing.Domain.ValueObjects;
using LiquiLabs.Vankoo.Invoicing.Tests.Acceptance.Support;
using LiquiLabs.Vankoo.Invoicing.Tests.TestData;
using Reqnroll;

namespace LiquiLabs.Vankoo.Invoicing.Tests.Acceptance.Steps;

[Binding]
public sealed class InvoiceFundedSteps
{
    private readonly InvoicingTestHost _host;
    private InvoiceId _invoiceId = null!;
    private DateTime _firstFundingUpdatedAt;
    private InvalidInvoiceStateException? _invalidState;

    public InvoiceFundedSteps(InvoicingTestHost host)
    {
        _host = host;
    }

    [Given("an invoice has been published for funding")]
    public async Task GivenAnInvoiceHasBeenPublishedForFunding()
    {
        var invoice = InvoiceTestData.CreateConsistencyPassed();
        _invoiceId = invoice.Id;
        await _host.Invoices.SaveAsync(invoice);
        await _host.SendAsync(new MarkInvoiceAsPublishedCommand(_invoiceId.Value));
        Assert.Equal(InvoiceStatus.PUBLISHED, (await _host.Invoices.GetByIdAsync(_invoiceId))!.Status);
    }

    [Given("an invoice has passed consistency but has not been published")]
    public async Task GivenAnInvoiceHasNotBeenPublished()
    {
        var invoice = InvoiceTestData.CreateConsistencyPassed();
        Assert.Equal(InvoiceStatus.CONSISTENCY_PASSED, invoice.Status);
        _invoiceId = invoice.Id;
        await _host.Invoices.SaveAsync(invoice);
    }

    [When("the funding event is received")]
    public async Task WhenTheFundingEventIsReceived()
    {
        await _host.SendAsync(new MarkInvoiceAsFundedCommand(_invoiceId.Value));
    }

    [When("the same funding event is received twice")]
    public async Task WhenTheSameFundingEventIsReceivedTwice()
    {
        var command = new MarkInvoiceAsFundedCommand(_invoiceId.Value);
        await _host.SendAsync(command);
        _firstFundingUpdatedAt = (await _host.Invoices.GetByIdAsync(_invoiceId))!.UpdatedAt;
        await _host.SendAsync(command);
    }

    [When("the funding event is attempted")]
    public async Task WhenTheFundingEventIsAttempted()
    {
        _invalidState = await Assert.ThrowsAsync<InvalidInvoiceStateException>(() =>
            _host.SendAsync(new MarkInvoiceAsFundedCommand(_invoiceId.Value)));
    }

    [Then("the invoice is stored as FUNDED")]
    public async Task ThenTheInvoiceIsStoredAsFunded()
    {
        var stored = await _host.Invoices.GetByIdAsync(_invoiceId);
        Assert.NotNull(stored);
        Assert.Equal(InvoiceStatus.FUNDED, stored.Status);
    }

    [Then("the duplicate funding event does not change the invoice update time")]
    public async Task ThenTheDuplicateDoesNotChangeTheUpdateTime()
    {
        var stored = await _host.Invoices.GetByIdAsync(_invoiceId);
        Assert.NotNull(stored);
        Assert.Equal(_firstFundingUpdatedAt, stored.UpdatedAt);
    }

    [Then("funding is rejected with InvalidInvoiceStateException")]
    public void ThenFundingIsRejectedWithInvalidInvoiceStateException()
    {
        Assert.NotNull(_invalidState);
        Assert.Equal("INVOICE_INVALID_STATE", _invalidState.ErrorCode);
        Assert.Equal(InvoiceStatus.CONSISTENCY_PASSED, _invalidState.CurrentStatus);
        Assert.Equal(InvoiceStatus.PUBLISHED, _invalidState.ExpectedStatus);
    }

    [Then("the invoice remains CONSISTENCY_PASSED")]
    public async Task ThenTheInvoiceRemainsConsistencyPassed()
    {
        var stored = await _host.Invoices.GetByIdAsync(_invoiceId);
        Assert.NotNull(stored);
        Assert.Equal(InvoiceStatus.CONSISTENCY_PASSED, stored.Status);
    }
}
