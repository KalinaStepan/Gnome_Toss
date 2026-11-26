using UnityEngine;
using UnityEngine.UI;

public sealed class TreeThrowEffects : MonoBehaviour
{
    [SerializeField] private RectTransform backdrop;
    [SerializeField] private Image mushroom;
    [SerializeField] private RectTransform gnome;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioClip throwSound;

    // Coordinates in the painted backdrop, measured from the bottom left.
    private static readonly Vector2 Hollow = new Vector2(.137f, .50f);
    private static readonly Vector2 Bark = new Vector2(.20f, .47f);
    private const float Windup = .18f;
    private const float Flight = .54f;
    private const float Landing = .24f;

    private Vector2 gnomeSpriteSize;
    private float elapsed;
    private bool throwing;
    private bool hit;

    private void Awake()
    {
        gnomeSpriteSize = gnome.GetComponent<Image>().sprite.rect.size;
    }

    public void Play(bool successful)
    {
        elapsed = 0f;
        throwing = true;
        hit = successful;
        effects.PlayOneShot(throwSound, .4f);
    }

    private void OnDisable()
    {
        throwing = false;
        if (gnome != null)
            gnome.localRotation = Quaternion.identity;
    }

    private void LateUpdate()
    {
        if (throwing)
            elapsed += Time.deltaTime;

        // The gnome sprite preserves its aspect ratio inside a stretched UI rect.
        Rect bounds = gnome.rect;
        Vector2 size = gnomeSpriteSize;
        size *= Mathf.Min(bounds.width / size.x, bounds.height / size.y);
        float windup = throwing ? Mathf.Clamp01(elapsed / Windup) : 0f;
        float flight = throwing ? Mathf.Clamp01((elapsed - Windup) / Flight) : 0f;
        float landing = throwing ? Mathf.Clamp01((elapsed - Windup - Flight) / Landing) : 0f;
        float lean = -10f * Mathf.Sin(Mathf.PI * windup)
                     + 8f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(flight * 2f));
        gnome.localRotation = Quaternion.Euler(0, 0, lean);

        Vector2 hand = bounds.center + Vector2.Scale(size, new Vector2(-.24f, -.23f));
        Vector2 release = hand + Vector2.Scale(size, new Vector2(.55f, .37f));
        Vector2 grip = Vector2.Lerp(hand, release, windup * windup);
        Vector3 start = gnome.TransformPoint(grip);
        Vector3 target = backdrop.TransformPoint(Rect.NormalizedToPoint(backdrop.rect, hit ? Hollow : Bark));
        Vector3 position = Vector3.Lerp(start, target, flight);
        position += backdrop.TransformVector(Vector3.up * (backdrop.rect.height * .145f * 4f * flight * (1f - flight)));

        if (!hit && landing > 0f)
        {
            Vector2 rebound = Vector2.Scale(backdrop.rect.size,
                new Vector2(.045f * landing, .03f * landing - .105f * landing * landing));
            position += backdrop.TransformVector(rebound);
        }

        float scale = Mathf.Lerp(1f, .55f, flight);
        if (throwing && hit)
            scale *= 1f - landing;
        mushroom.rectTransform.position = position;
        mushroom.rectTransform.sizeDelta = Vector2.one * (size.y * .22f * scale);
        mushroom.rectTransform.localRotation = Quaternion.Euler(0, 0, 250f * flight - 15f * windup);
        mushroom.color = new Color(1f, 1f, 1f, throwing ? 1f - landing * landing : 1f);

        if (throwing && landing >= 1f)
            throwing = false;
    }
}
