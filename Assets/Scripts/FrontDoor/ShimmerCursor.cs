using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Caravans.FrontDoor
{
    // One cursor for the title, play, and the travel demo. Hover swaps while the pointer is over a live control.
    public sealed class ShimmerCursor : MonoBehaviour
    {
        static ShimmerCursor live;
        Texture2D normal;
        Texture2D hoverTex;
        readonly List<RaycastResult> hits = new List<RaycastResult>();
        PointerEventData pointer;
        bool hovering;

        public static void Install()
        {
            if (live != null)
                return;
            ShimmerCursor existing = Object.FindAnyObjectByType<ShimmerCursor>();
            if (existing != null)
            {
                live = existing;
                return;
            }

            var host = new GameObject("ShimmerCursor");
            Object.DontDestroyOnLoad(host);
            live = host.AddComponent<ShimmerCursor>();
        }

        void Awake()
        {
            if (live != null && live != this)
            {
                Destroy(gameObject);
                return;
            }

            live = this;
            DontDestroyOnLoad(gameObject);
            normal = Resources.Load<Texture2D>("Ui/Locked/cursor_shimmer_normal_64");
            hoverTex = Resources.Load<Texture2D>("Ui/Locked/cursor_shimmer_hover_64");
            Apply(false);
        }

        void OnDisable()
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            if (live == this)
                live = null;
        }

        void Update()
        {
            bool over = OverInteractable();
            if (over == hovering)
                return;
            hovering = over;
            Apply(hovering);
        }

        void Apply(bool hot)
        {
            Texture2D tex = hot && hoverTex != null ? hoverTex : normal;
            Cursor.SetCursor(tex, new Vector2(4f, 4f), CursorMode.Auto);
        }

        bool OverInteractable()
        {
            if (EventSystem.current == null)
                return false;
            if (pointer == null)
                pointer = new PointerEventData(EventSystem.current);
            Vector2 pos = Mouse.current != null ? Mouse.current.position.ReadValue() : (Vector2)Input.mousePosition;
            pointer.position = pos;
            hits.Clear();
            EventSystem.current.RaycastAll(pointer, hits);
            for (int i = 0; i < hits.Count; i++)
            {
                if (hits[i].gameObject == null)
                    continue;
                Selectable selectable = hits[i].gameObject.GetComponentInParent<Selectable>();
                if (selectable != null && selectable.isActiveAndEnabled && selectable.IsInteractable())
                    return true;
            }

            return false;
        }
    }
}
