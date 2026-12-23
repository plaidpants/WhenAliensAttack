using UnityEngine;

/// <summary>
/// Lightweight pooled replacement for AudioSource.PlayClipAtPoint() that avoids
/// spawning and destroying a temporary GameObject + AudioSource on every sound effect.
/// </summary>
public class SoundHelper : MonoBehaviour
{
    private const int PoolSize = 12;

    private static SoundHelper instance;
    private AudioSource[] pool;
    private int nextIndex;

    private static void EnsureInstance()
    {
        if (instance != null) return;

        GameObject root = new GameObject("SoundHelperPool");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<SoundHelper>();
        instance.InitPool();
    }

    private void InitPool()
    {
        pool = new AudioSource[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            GameObject child = new GameObject("SFX_" + i);
            child.transform.SetParent(transform, false);
            AudioSource src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            pool[i] = src;
        }
    }

    public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null) return;
        EnsureInstance();

        AudioSource src = instance.pool[instance.nextIndex];
        instance.nextIndex = (instance.nextIndex + 1) % PoolSize;

        src.transform.position = position;
        src.PlayOneShot(clip, volume);
    }
}
