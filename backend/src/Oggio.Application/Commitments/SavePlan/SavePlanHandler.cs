using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed class SavePlanHandler(IHouseholds store, TimeProvider clock) : IRequestHandler<SavePlan, Commitment>
{
    public async Task<Commitment> Handle(SavePlan request, CancellationToken token)
    {
        var family = await store.Require(request.Id, token);
        if (request.Key is null && family.Plans.Length >= 30)
            throw new ArgumentException("You can keep up to 30 weekly plans.");
        var input = request.Input;
        var plan = new Commitment(request.Key ?? Guid.NewGuid(), input.Name?.Trim() ?? "", input.Day, input.Start, input.End,
            input.Who, input.Where?.Trim() ?? "");
        if (plan.Who != "Everyone" && !family.HasMember(plan.Who))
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
        var changed = family.WithPlans([.. updated]);
        if (request.Key == null)
            changed = changed with { PlansAdded = new(changed.PlansAdded) { [plan.Id] = clock.GetUtcNow() } };
        await store.Save(request.Id, changed, token);
        return plan;
    }
}
