using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ThrowButtonInput : MonoBehaviour, IPointerDownHandler
{
    //OVLÁDÁNÍ
    [SerializeField] private TreeGameController controller;
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (!button.IsActive() || !button.IsInteractable())
            return;

        if (controller != null)
            controller.TryThrow();
    }
}