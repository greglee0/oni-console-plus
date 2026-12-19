using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

// Only the virtualized generator tiles replace native pointer-enter timing.
internal sealed class SpawnTooltip : ToolTip, IPointerEnterHandler, IPointerExitHandler
{
    private Coroutine timer;
    private bool pointerInside;

    void IPointerEnterHandler.OnPointerEnter(PointerEventData data)
    {
        pointerInside = true;
        RestartHover();
    }

    void IPointerExitHandler.OnPointerExit(PointerEventData data)
    {
        pointerInside = false;
        ClearHover();
    }

    internal void SetDescription(string text)
    {
        SetSimpleTooltip(text);
        // Scrolling or filtering can bind another item to the same hovered UI element.
        if (pointerInside) RestartHover();
    }

    protected override void OnDisable()
    {
        pointerInside = false;
        ClearHover();
        base.OnDisable();
    }

    private void RestartHover()
    {
        ClearHover();
        if (isActiveAndEnabled) timer = StartCoroutine(WaitForHover());
    }

    private void ClearHover()
    {
        if (timer != null)
        {
            StopCoroutine(timer);
            timer = null;
        }
        if (isHovering) base.OnPointerExit(null);
    }

    private IEnumerator WaitForHover()
    {
        double entered = Time.unscaledTimeAsDouble;
        var settings = Preferences.Current;
        bool enabled = settings.SpawnDescriptionsEnabled;
        float delay = settings.SpawnDescriptionDelay;
        while (pointerInside)
        {
            settings = Preferences.Current;
            if (enabled != settings.SpawnDescriptionsEnabled || delay != settings.SpawnDescriptionDelay)
            {
                enabled = settings.SpawnDescriptionsEnabled;
                delay = settings.SpawnDescriptionDelay;
                entered = Time.unscaledTimeAsDouble;
                if (isHovering) base.OnPointerExit(null);
            }
            if (enabled && !isHovering && ToolTipScreen.Instance != null && Time.unscaledTimeAsDouble - entered >= delay)
                base.OnPointerEnter(null);
            yield return null;
        }
        timer = null;
    }
}
