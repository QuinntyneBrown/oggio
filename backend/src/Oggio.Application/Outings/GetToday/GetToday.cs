using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Outings;

/// <param name="IgnoringTodayPlans">The morning email does not use today plans (L2-241 criterion 12).</param>
public sealed record GetToday(string Id, bool IgnoringTodayPlans = false) : IRequest<OutingDay>;
