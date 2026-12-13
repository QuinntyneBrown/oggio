using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public sealed record GetForecast(string Id, int Days) : IQuery<OutingDay[]>;
