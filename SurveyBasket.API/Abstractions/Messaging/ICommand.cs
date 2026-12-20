using MediatR;

namespace SurveyBasket.API.Abstractions.Messaging;

public interface ICommand<TResponse> : IRequest<TResponse>
{
}
