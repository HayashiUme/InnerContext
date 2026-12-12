namespace InnerContext.Media;

/// <summary>
/// Represents image media.
/// </summary>
public interface Image : IManageableAsset
{
    UnityEngine.Sprite GetSprite();
}

/// <summary>
/// Represents multiple image media.
/// </summary>
public interface MultiImage : IManageableAsset
{
    UnityEngine.Sprite GetSprite(int index);
    Image AsLoader(int index);
}

public interface IManageableAsset
{
    void UnloadAsset();
    System.Collections.IEnumerator LoadAsset();
    void MarkAsUnloadAsset();
}