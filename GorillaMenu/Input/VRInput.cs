using System.Collections.Generic;
using GorillaMenu.Plugin;
using UnityEngine;
using UnityEngine.XR;

namespace GorillaMenu.Input
{
    internal sealed class HandInput
    {
        public bool Grip { get; private set; }
        public bool Trigger { get; private set; }
        public bool HasGrip { get; private set; }
        public bool HasTrigger { get; private set; }

        public void Sample(InputDevice device, bool tracked)
        {
            bool grip = false;
            bool trigger = false;
            HasGrip = tracked && ReadButton(device, CommonUsages.grip, CommonUsages.gripButton, Grip, out grip);
            HasTrigger = tracked && ReadButton(device, CommonUsages.trigger, CommonUsages.triggerButton, Trigger, out trigger);
            Grip = grip;
            Trigger = trigger;
        }

        public string Describe()
        {
            if (!HasGrip && !HasTrigger)
                return "NO INPUT";

            if (Grip && Trigger) return "GRIP + TRIGGER";
            if (Grip) return "GRIP";
            return Trigger ? "TRIGGER" : "RELEASED";
        }

        private static bool ReadButton(InputDevice device, InputFeatureUsage<float> axis, InputFeatureUsage<bool> button,
            bool held, out bool down)
        {
            if (!device.TryGetFeatureValue(axis, out float value))
                return device.TryGetFeatureValue(button, out down);

            down = value >= (held ? 0.58f : 0.75f);
            return true;
        }
    }

    internal sealed class VRInput
    {
        private readonly List<InputDevice> devices = new List<InputDevice>(4);
        private readonly ScrollInput scroll = new ScrollInput();
        private InputDevice head;
        private InputDevice left;
        private InputDevice right;
        private Camera camera;
        private Camera[] cameras = new Camera[8];
        private float scanAfter;
        private OpenBinding lastBinding;
        private SelectBinding lastSelectBinding;

        public readonly InputLatch Open = new InputLatch();
        public readonly InputLatch Select = new InputLatch();
        public readonly HandInput Left = new HandInput();
        public readonly HandInput Right = new HandInput();
        public Pose LeftPose { get; private set; }
        public Pose RightPose { get; private set; }
        public bool LeftTracked { get; private set; }
        public bool RightTracked { get; private set; }
        public bool HeadTracked { get; private set; }
        public int Scroll { get; private set; }
        public Camera Camera => camera;

        public void Sample(float now, OpenBinding binding, SelectBinding selectBinding)
        {
            if (now >= scanAfter)
            {
                head = FindDevice(XRNode.Head);
                left = FindDevice(XRNode.LeftHand);
                right = FindDevice(XRNode.RightHand);
                camera = FindCamera();
                scanAfter = now + 0.6f;
            }

            if (lastBinding != binding)
            {
                lastBinding = binding;
                Open.Reset();
            }

            if (lastSelectBinding != selectBinding)
            {
                lastSelectBinding = selectBinding;
                ResetSelection();
            }

            if (!IsStereo(camera) || !TryPose(head, out var headPose))
            {
                LoseTracking();
                return;
            }

            HeadTracked = true;
            LeftTracked = TryPose(left, out var leftPose);
            RightTracked = TryPose(right, out var rightPose);
            Left.Sample(left, LeftTracked);
            Right.Sample(right, RightTracked);
            var eye = camera.transform;
            var trackingToEye = Quaternion.Inverse(headPose.rotation);
            if (LeftTracked)
                LeftPose = ToWorld(leftPose, headPose, trackingToEye, eye);
            if (RightTracked)
                RightPose = ToWorld(rightPose, headPose, trackingToEye, eye);

            bool openDown = false;
            bool selectDown = false;
            if (binding == OpenBinding.GripButton)
                Open.Sample(Left.HasGrip, Left.Grip);
            else
                Open.Sample(LeftTracked && left.TryGetFeatureValue(BindingUsage(binding), out openDown), openDown);

            if (selectBinding == SelectBinding.Trigger)
                Select.Sample(Right.HasTrigger, Right.Trigger);
            else
            {
                var usage = selectBinding == SelectBinding.PrimaryButton ? CommonUsages.primaryButton : CommonUsages.secondaryButton;
                Select.Sample(RightTracked && right.TryGetFeatureValue(usage, out selectDown), selectDown);
            }
            if (RightTracked && right.TryGetFeatureValue(CommonUsages.primary2DAxis, out var stick))
                Scroll = scroll.Sample(stick.y, now);
            else
            {
                scroll.Reset();
                Scroll = 0;
            }
        }

        public void Reset()
        {
            scanAfter = 0f;
            camera = null;
            LoseTracking();
        }

        public void ResetSelection()
        {
            Select.Reset();
            scroll.Reset();
            Scroll = 0;
        }

        private void LoseTracking()
        {
            LeftTracked = RightTracked = HeadTracked = false;
            Left.Sample(default, false);
            Right.Sample(default, false);
            Open.Reset();
            ResetSelection();
        }

        private InputDevice FindDevice(XRNode node)
        {
            devices.Clear();
            InputDevices.GetDevicesAtXRNode(node, devices);
            foreach (var device in devices)
                if (TryPose(device, out _))
                    return device;

            return devices.Count == 0 ? default : devices[0];
        }

        private Camera FindCamera()
        {
            var main = Camera.main;
            if (IsStereo(main))
                return main;
            if (IsStereo(camera))
                return camera;

            if (cameras.Length < Camera.allCamerasCount)
                cameras = new Camera[Camera.allCamerasCount];
            int count = Camera.GetAllCameras(cameras);
            Camera result = null;
            for (int i = 0; i < count; i++)
            {
                if (IsStereo(cameras[i]) && (result == null || cameras[i].depth < result.depth))
                    result = cameras[i];
                cameras[i] = null;
            }

            return result;
        }

        private static bool IsStereo(Camera candidate) =>
            candidate != null && candidate.isActiveAndEnabled && candidate.stereoEnabled;

        private static Pose ToWorld(Pose hand, Pose headPose, Quaternion trackingToEye, Transform eye) =>
            new Pose(eye.TransformPoint(trackingToEye * (hand.position - headPose.position)),
                eye.rotation * trackingToEye * hand.rotation);

        private static bool TryPose(InputDevice device, out Pose pose)
        {
            pose = default;
            if (!device.isValid || (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && !tracked))
                return false;

            const InputTrackingState required = InputTrackingState.Position | InputTrackingState.Rotation;
            if (device.TryGetFeatureValue(CommonUsages.trackingState, out var state) && (state & required) != required)
                return false;

            if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out var position)
                || !device.TryGetFeatureValue(CommonUsages.deviceRotation, out var rotation))
                return false;

            pose = new Pose(position, rotation);
            return true;
        }

        private static InputFeatureUsage<bool> BindingUsage(OpenBinding binding)
        {
            switch (binding)
            {
                case OpenBinding.PrimaryButton: return CommonUsages.primaryButton;
                case OpenBinding.StickClick: return CommonUsages.primary2DAxisClick;
                default: return CommonUsages.secondaryButton;
            }
        }
    }
}
