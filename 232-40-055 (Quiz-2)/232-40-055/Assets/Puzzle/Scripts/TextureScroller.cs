using UnityEngine;

// লাভার টেক্সচার ধীরে বইতে থাকে।
public class TextureScroller : MonoBehaviour
{
    public Vector2 speed = new Vector2(0.01f, 0.006f);
    Material mat;

    void Start()
    {
        var r = GetComponent<Renderer>();
        if (r != null) mat = r.sharedMaterial;
    }

    void Update()
    {
        if (mat != null) mat.mainTextureOffset += speed * Time.deltaTime;
    }
}
