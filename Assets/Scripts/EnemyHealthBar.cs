using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyHealth))]
public sealed class EnemyHealthBar : MonoBehaviour
{
    private const float Width = 1.05f;
    private const float Height = .105f;
    private const float Border = .012f;
    private static Sprite barSprite;

    [SerializeField, Min(0)] private float heightAboveFeet = 2.05f;

    private EnemyHealth health;
    private Camera viewer;
    private Transform bar;
    private SpriteRenderer fill;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        if (barSprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            barSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(.5f, .5f), texture.width);
        }

        bar = new GameObject("Health Bar").transform;
        bar.SetParent(transform, false);
        var background = CreateStrip("Background", new Color(.12f, .035f, .04f), 0);
        background.transform.localScale = new Vector3(Width, Height, 1);
        fill = CreateStrip("Fill", new Color(.30f, .92f, .28f), 1);
    }

    private void LateUpdate()
    {
        if (health.IsDead)
        {
            bar.gameObject.SetActive(false);
            enabled = false;
            return;
        }

        if (viewer == null)
            viewer = Camera.main;

        bar.position = transform.position + Vector3.up * (heightAboveFeet * transform.lossyScale.y);
        if (viewer != null)
            bar.rotation = viewer.transform.rotation;

        float fullWidth = Width - 2 * Border;
        float visibleWidth = fullWidth * health.Fraction;
        fill.transform.localScale = new Vector3(visibleWidth, Height - 2 * Border, 1);
        fill.transform.localPosition = new Vector3((visibleWidth - fullWidth) * .5f, 0, -.003f);
    }

    private SpriteRenderer CreateStrip(string stripName, Color color, int order)
    {
        var strip = new GameObject(stripName).AddComponent<SpriteRenderer>();
        strip.transform.SetParent(bar, false);
        strip.sprite = barSprite;
        strip.color = color;
        strip.sortingOrder = order;
        return strip;
    }
}
