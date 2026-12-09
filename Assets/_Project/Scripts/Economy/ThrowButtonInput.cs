using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ThrowButtonInput : MonoBehaviour, IPointerDownHandler, ISubmitHandler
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

        SubmitThrow();
    }

    public void OnSubmit(BaseEventData eventData) => SubmitThrow();

    private void SubmitThrow()
    {
        if (button.IsActive() && button.IsInteractable() && controller != null)
            controller.TryThrow();
    }
}