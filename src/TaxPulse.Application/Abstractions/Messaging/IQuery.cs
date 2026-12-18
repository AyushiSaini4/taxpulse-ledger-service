using MediatR;
using TaxPulse.Domain.Common;

namespace TaxPulse.Application.Abstractions.Messaging;

public interface IQuery<TResponse> : IRequest<Result<TResponse>>
{
}
