using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class OutpostMapLayout : MonoBehaviour
{
    [SerializeField] private RectTransform[] pins;

    private RectTransform map;
    private RectTransform viewport;
    private Vector2[] centers;
    private Vector2[] halfSizes;
    private Vector2 previousMapSize;
    private Vector2 previousViewportSize;

    private void Awake()
    {
        map = (RectTransform)transform;
        viewport = (RectTransform)map.parent;
        centers = new Vector2[pins.Length];
        halfSizes = new Vector2[pins.Length];
        for (int i = 0; i < pins.Length; i++)
        {
            centers[i] = (pins[i].anchorMin + pins[i].anchorMax) * .5f;
            halfSizes[i] = (pins[i].anchorMax - pins[i].anchorMin) * .5f;
        }
    }

    private void LateUpdate()
    {
        Vector2 mapSize = map.rect.size;
        Vector2 viewportSize = viewport.rect.size;
        if (mapSize.x <= 0f || mapSize.y <= 0f ||
            (previousMapSize == mapSize && previousViewportSize == viewportSize))
            return;

        previousMapSize = mapSize;
        previousViewportSize = viewportSize;

        // The illustration scales from its center. Keep each destination fully inside the visible crop.
        Vector2 viewportRatio = new Vector2(viewportSize.x / mapSize.x, viewportSize.y / mapSize.y);
        Vector2 visibleHalf = viewportRatio * .48f;
        // Reserve the bottom row for Pause and the guide.
        float bottom = .5f - visibleHalf.y + viewportRatio.y * .115f;
        for (int i = 0; i < pins.Length; i++)
        {
            Vector2 travel = Vector2.Max(Vector2.zero, visibleHalf - halfSizes[i]);
            float highest = .5f + travel.y;
            Vector2 center = new Vector2(
                Mathf.Clamp(centers[i].x, .5f - travel.x, .5f + travel.x),
                Mathf.Clamp(centers[i].y, Mathf.Min(bottom + halfSizes[i].y, highest), highest));
            pins[i].anchorMin = center - halfSizes[i];
            pins[i].anchorMax = center + halfSizes[i];
        }
    }
}
