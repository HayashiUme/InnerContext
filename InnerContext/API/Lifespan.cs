using UnityEngine;

namespace InnerContext.Compat;

/// <summary>
/// Lifetime contract used by HUD UI that should disappear with an owner.
/// </summary>
public interface ILifespan
{
    bool IsDeadObject { get; }
    bool IsAliveObject => !IsDeadObject;
}

public sealed class FunctionalLifespan : ILifespan
{
    private readonly Func<bool> alive;
    private bool dead;
    public bool IsDeadObject { get { if (!dead && !alive()) dead = true; return dead; } }
    public FunctionalLifespan(Func<bool> isAlive) => alive = isAlive ?? throw new ArgumentNullException(nameof(isAlive));
    public static ILifespan GetTimeLifespan(float duration)
    {
        float end = Time.time + duration;
        return new FunctionalLifespan(() => Time.time < end);
    }
}
