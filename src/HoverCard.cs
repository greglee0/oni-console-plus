using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Marks a pane. Cards for controls inside it open beside the pane, so they never cover
// the list the player is reading.
internal sealed class HoverZone : MonoBehaviour { }

// Explains a control once the pointer rests on it.
internal sealed class HoverCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    internal string Title, Note, Body, Footer;
    // A short name belongs right next to its button rather than beside the pane.
    internal bool Near;
    internal Func<bool> Allowed;
    private bool inside;

    internal static HoverCard Attach(GameObject target, string title, string body = null, bool near = false)
    {
        var card = target.TryGetComponent<HoverCard>(out var existing) ? existing : target.AddComponent<HoverCard>();
        (card.Title, card.Body, card.Near) = (title, body, near);
        return card;
    }

    internal void Describe(string title, string note, string body, string footer)
    {
        (Title, Note, Body, Footer) = (title, note, body, footer);
        // Scrolling puts another item under a pointer that has not moved. Start over for it.
        if (inside) HoverCardView.Enter(this, restart: true);
    }

    public void OnPointerEnter(PointerEventData data)
    {
        inside = true;
        HoverCardView.Enter(this);
    }

    public void OnPointerExit(PointerEventData data) => Leave();

    private void OnDisable() => Leave();

    private void Leave()
    {
        if (inside) HoverCardView.Leave(this);
        inside = false;
    }
}
