// Derived from Nebula-Public / NebulaPluginNova and NebulaAPI. GPL-3.0-only.
// InnerContext adaptation: isolated UI runtime; see PORTING.md for provenance and boundaries.
using Il2CppInterop.Runtime.Injection;

namespace InnerContext.Runtime;

public class ScriptBehaviour : MonoBehaviour
{
    static ScriptBehaviour() => ClassInjector.RegisterTypeInIl2Cpp<ScriptBehaviour>();

    public event Action? UpdateHandler;
    public event Action? ActiveHandler;
    public event Action? DestroyHandler;
    public bool InvokeUpdateOnEnabed { get; set; }
    public void Update()
    {
        UpdateHandler?.Invoke();
    }

    public void OnEnable()
    {
        ActiveHandler?.Invoke();
        if (InvokeUpdateOnEnabed) UpdateHandler?.Invoke();
    }
    public void OnDestroy()
    {
        DestroyHandler?.Invoke();
    }

}
