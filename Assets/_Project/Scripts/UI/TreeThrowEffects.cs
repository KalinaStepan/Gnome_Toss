using UnityEngine;
using UnityEngine.UI;

public sealed class TreeThrowEffects : MonoBehaviour
{
    [SerializeField] private Button throwButton;
    [SerializeField] private RectTransform gnome;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioClip throwSound;

    private const float FlightDuration = .48f;
    private float elapsed = FlightDuration;
    private Vector2 restingPosition;

    private void Awake()
    {
        restingPosition = gnome.anchoredPosition;
    }

    private void OnEnable() => throwButton.onClick.AddListener(Play);

    private void OnDisable()
    {
        throwButton.onClick.RemoveListener(Play);
        elapsed = FlightDuration;
        gnome.anchoredPosition = restingPosition;
        gnome.localRotation = Quaternion.identity;
    }

    private void Play()
    {
        elapsed = 0;
        effects.PlayOneShot(throwSound, .4f);
    }

    private void LateUpdate()
    {
        if (elapsed >= FlightDuration)
            return;
        elapsed = Mathf.Min(FlightDuration, elapsed + Time.deltaTime);
        float flight = elapsed / FlightDuration;
        float arc = 4 * flight * (1 - flight);
        gnome.anchoredPosition = restingPosition + new Vector2(62 * arc, 132 * arc);
        gnome.localRotation = Quaternion.Euler(0, 0, -25 * arc);
    }
}
