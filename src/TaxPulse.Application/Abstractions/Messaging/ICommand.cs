using MediatR;
using TaxPulse.Domain.Common;

namespace TaxPulse.Application.Abstractions.Messaging;

/// <summary>Marker for a write operation that returns no value beyond success/failure.</summary>
public interface ICommand : IRequest<Result>
{
}

/// <summary>Marker for a write operation that returns a value on success.</summary>
public interface ICommand<TResponse> : IRequest<Result<TResponse>>
{
}
