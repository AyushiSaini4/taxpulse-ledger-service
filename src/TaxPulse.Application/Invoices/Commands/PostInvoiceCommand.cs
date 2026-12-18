using TaxPulse.Application.Abstractions.Messaging;
using TaxPulse.Application.Invoices.Dtos;

namespace TaxPulse.Application.Invoices.Commands;

public sealed record PostInvoiceCommand(PostInvoiceRequest Request) : ICommand<PostInvoiceResponse>;
