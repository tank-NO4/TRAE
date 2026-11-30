using UnityEngine;

namespace MicroGarden.Scene
{
    /// <summary>用素材包里的整张阳台图作为 2D 场景背景。</summary>
    [ExecuteAlways]
    public sealed class BalconyBackground : MonoBehaviour
    {
        private const float PixelsPerUnit = 94f;
        private const string ResourcePath = "MicroGarden/Art/Scene/Balcony";

        private void Awake()
        {
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = gameObject.AddComponent<SpriteRenderer>();
            }

            Texture2D texture = Resources.Load<Texture2D>(ResourcePath);
            if (texture != null)
            {
                renderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), PixelsPerUnit);
            }

            renderer.sortingOrder = -100;
        }
    }
}
