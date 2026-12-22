using GorillaMenu.Input;
using GorillaMenu.Plugin;
using UnityEngine;

namespace GorillaMenu.UI
{
    internal sealed class WristMenu
    {
        private readonly RectTransform rect;
        private readonly Canvas canvas;
        private readonly CanvasGroup group;
        private readonly PluginConfiguration config;
        private bool anchored;
        private float reveal;

        public WristMenu(Transform owner, PluginConfiguration config)
        {
            this.config = config;
            var panel = new GameObject("Gorilla Menu Wrist Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            rect = (RectTransform)panel.transform;
            rect.SetParent(owner, false);
            rect.pivot = Vector2.one * 0.5f;
            rect.sizeDelta = new Vector2(MenuView.Width, MenuView.Height);
            canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            group = panel.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            panel.SetActive(false);
        }

        public RectTransform Root => rect;
        public bool Visible => rect.gameObject.activeSelf;

        public bool Tick(VRInput input, bool open, bool freeze, float delta)
        {
            if (!input.LeftTracked || input.Camera == null)
            {
                Hide();
                return false;
            }

            if (!open && reveal <= 0f)
                return false;

            var camera = input.Camera;
            var eye = camera.transform;
            var height = config.Read(config.Height);
            var reach = config.Read(config.Reach);
            var target = input.LeftPose.position + eye.up * height + eye.forward * reach;
            var displacement = target - eye.position;
            if (Vector3.Dot(eye.forward, displacement) < 0.10f)
            {
                Hide();
                return false;
            }

            target = eye.position + displacement.normalized * Mathf.Max(displacement.magnitude, 0.44f);
            if (canvas.worldCamera != camera)
                canvas.worldCamera = camera;
            if ((camera.cullingMask & (1 << rect.gameObject.layer)) == 0)
                SetVisibleLayer(camera.cullingMask);

            if (camera.cullingMask == 0)
            {
                Hide();
                return false;
            }

            bool snap = !anchored || Vector3.SqrMagnitude(rect.position - target) > 0.36f;
            if (snap || !freeze)
            {
                var orientation = Quaternion.LookRotation(target - eye.position, eye.up);
                Vector3 handSide = input.LeftPose.rotation * Vector3.right;
                float tilt = Vector3.Dot(handSide, eye.forward) * -9f;
                orientation *= Quaternion.Euler(0f, tilt, 0f);
                float blend = snap ? 1f : 1f - Mathf.Exp(-18f * delta);
                rect.position = Vector3.Lerp(rect.position, target, blend);
                rect.rotation = Quaternion.Slerp(rect.rotation, orientation, blend);
                anchored = true;
            }

            reveal = Mathf.MoveTowards(reveal, open ? 1f : 0f, delta * 5.5f * config.Read(config.Speed));
            if (reveal <= 0f)
            {
                Hide();
                return false;
            }

            if (!Visible)
                rect.gameObject.SetActive(true);
            float raised = reveal * reveal * (3f - 2f * reveal);
            group.alpha = raised;
            if (!freeze || snap)
                rect.localScale = Vector3.one * (0.00040f * config.Read(config.Scale) * Mathf.Lerp(0.93f, 1f, raised));
            return open && reveal >= 0.92f;
        }

        public void Hide()
        {
            reveal = 0f;
            anchored = false;
            if (Visible)
                rect.gameObject.SetActive(false);
        }

        public bool Project(Pose hand, out Vector2 local)
        {
            local = default;
            var direction = hand.rotation * Quaternion.Euler(config.Read(config.AimPitch), 0f, 0f) * Vector3.forward;
            float facing = Vector3.Dot(rect.forward, direction);
            if (Mathf.Abs(facing) < 0.06f)
                return false;

            float distance = Vector3.Dot(rect.forward, rect.position - hand.position) / facing;
            if (distance <= 0.015f || distance > 1.8f)
                return false;

            local = rect.InverseTransformPoint(hand.position + direction * distance);
            return true;
        }

        private void SetVisibleLayer(int mask)
        {
            for (int layer = 0; layer < 32; layer++)
            {
                if ((mask & (1 << layer)) == 0)
                    continue;

                SetLayer(rect, layer);
                return;
            }
        }

        private static void SetLayer(Transform node, int layer)
        {
            node.gameObject.layer = layer;
            for (int i = 0; i < node.childCount; i++)
                SetLayer(node.GetChild(i), layer);
        }
    }
}
