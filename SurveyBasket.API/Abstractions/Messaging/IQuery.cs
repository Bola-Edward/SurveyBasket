using MediatR;

namespace SurveyBasket.API.Abstractions.Messaging;

public interface IQuery<TResponse> : IRequest<TResponse>
{
}
