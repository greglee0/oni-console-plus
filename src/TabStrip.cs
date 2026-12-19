using System;
using System.Collections.Generic;
using UnityEngine;

// A row of tab buttons whose pages are built the first time they are opened.
internal sealed class TabStrip : MonoBehaviour
{
    private sealed class Tab
    {
        internal GameObject Button, Page;
        internal System.Action<Transform> Fill;
    }

    private readonly List<Tab> tabs = new();
    private Transform pages;
    private Action<GameObject, bool> mark;

    internal int Current { get; private set; } = -1;
    internal System.Action<int> Changed;

    internal static TabStrip Attach(GameObject bar, Transform pages, Action<GameObject, bool> mark)
    {
        var strip = bar.AddComponent<TabStrip>();
        (strip.pages, strip.mark) = (pages, mark);
        return strip;
    }

    internal void Add(string pageName, Func<System.Action, GameObject> makeButton, System.Action<Transform> fill)
    {
        int index = tabs.Count;
        var page = UiKit.Node(pageName, pages);
        UiKit.Inset(page, 0f, 0f, 0f, 0f);
        page.SetActive(false);
        tabs.Add(new Tab { Button = makeButton(() => Select(index)), Page = page, Fill = fill });
    }

    internal void Select(int index)
    {
        if (index == Current || index < 0 || index >= tabs.Count) return;
        Current = index;
        for (int i = 0; i < tabs.Count; i++)
        {
            tabs[i].Page.SetActive(i == index);
            mark(tabs[i].Button, i == index);
        }
        var opened = tabs[index];
        var fill = opened.Fill;
        opened.Fill = null;
        fill?.Invoke(opened.Page.transform);
        Changed?.Invoke(index);
    }
}
