using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ModalFocus : MonoBehaviour
{
    [SerializeField] private Selectable firstControl;

    private readonly List<CanvasGroup> blockedGroups = new List<CanvasGroup>();
    private Selectable previousControl;

    private void OnEnable()
    {
        var events = EventSystem.current;
        if (events != null && events.currentSelectedGameObject != null)
        {
            previousControl = events.currentSelectedGameObject.GetComponent<Selectable>();
        }

        // All earlier siblings are rendered behind the dialog, including nested HUDs.
        for (Transform layer = transform; layer.parent != null; layer = layer.parent)
        {
            for (int index = 0; index < layer.GetSiblingIndex(); index++)
            {
                Transform sibling = layer.parent.GetChild(index);
                if (sibling.GetComponentInChildren<Selectable>(true) == null)
                {
                    continue;
                }

                if (!sibling.TryGetComponent<CanvasGroup>(out var group))
                {
                    group = sibling.gameObject.AddComponent<CanvasGroup>();
                }

                if (group.interactable)
                {
                    group.interactable = false;
                    blockedGroups.Add(group);
                }
            }

            if (layer.parent.GetComponent<Canvas>() != null)
            {
                break;
            }
        }

        if (firstControl != null && events != null)
        {
            firstControl.Select();
        }
    }

    private void OnDisable()
    {
        foreach (CanvasGroup group in blockedGroups)
        {
            if (group != null)
            {
                group.interactable = true;
            }
        }

        blockedGroups.Clear();
        if (EventSystem.current != null && previousControl != null
            && previousControl.isActiveAndEnabled && previousControl.IsInteractable())
        {
            previousControl.Select();
        }

        previousControl = null;
    }
}
