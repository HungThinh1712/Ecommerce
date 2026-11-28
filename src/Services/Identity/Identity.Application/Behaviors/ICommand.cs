using FluentValidation;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Domain.Common;
using MediatR;

namespace Identity.Application.Behaviors;

public interface ICommand<out TResponse> : IRequest<TResponse>;
