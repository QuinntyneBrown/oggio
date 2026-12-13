namespace Oggio.Application.Commitments;

public record PlanInput(string Name, string Day, string Start, string End, string Who = "Everyone", string? Where = null);
