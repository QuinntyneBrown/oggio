using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed class SavePlanHandler(IHouseholds store) : ICommandHandler<SavePlan, Commitment>
{
    public async ValueTask<Commitment> Handle(SavePlan request, CancellationToken token)
    {
        var family = await store.Require(request.Id, token);
        var input = request.Input;
        var plan = new Commitment(request.Key ?? Guid.NewGuid(), input.Name?.Trim() ?? "", input.Day, input.Start, input.End,
            input.Who, input.Where?.Trim() ?? "");
        if (plan.Who != "Everyone" && !family.Answers.Any(pair =>
            (pair.Key == "name" || pair.Key.EndsWith("-name", StringComparison.Ordinal)) && pair.Value.Contains(plan.Who)))
            throw new ArgumentException("Choose a household member or Everyone.");
        if (!plan.IsValid()) throw new ArgumentException("Enter an activity, weekday and an end time after the start.");
        var updated = family.Plans.ToList();
        if (request.Key == null) updated.Add(plan);
        else
        {
            var index = updated.FindIndex(x => x.Id == request.Key);
            if (index < 0) throw new KeyNotFoundException();
            updated[index] = plan;
        }
        await store.Save(request.Id, family with { Plans = updated.ToArray() }, token);
        return plan;
    }
}
