using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Hands;

namespace LightsOut.UI
{
    /// <summary>
    /// Finds the parts of whatever XR rig Member A puts in the scene (XRI Starter rig or a hands rig),
    /// so the UI prefabs need no scene references.
    /// </summary>
    public static class XRRig
    {
        static XROrigin s_Origin;
        static Transform s_LeftController;
        static XRHandSubsystem s_Hands;
        static float s_NextHandSearch;
        static readonly List<XRHandSubsystem> s_HandList = new();
        static readonly List<InputDevice> s_Devices = new();

        public static XROrigin Origin
        {
            get
            {
                if (!s_Origin) s_Origin = Object.FindFirstObjectByType<XROrigin>();
                return s_Origin;
            }
        }

        public static Transform Head
        {
            get
            {
                var origin = Origin;
                if (origin && origin.Camera) return origin.Camera.transform;
                return Camera.main ? Camera.main.transform : null;
            }
        }

        /// <summary>Tracking space: controllers and hand joint poses are local to this transform.</summary>
        public static Transform TrackingSpace
        {
            get
            {
                var origin = Origin;
                if (!origin) return null;
                return origin.CameraFloorOffsetObject ? origin.CameraFloorOffsetObject.transform : origin.transform;
            }
        }

        public static Transform LeftController
        {
            get
            {
                if (!s_LeftController)
                {
                    var origin = Origin;
                    if (origin) s_LeftController = FindChild(origin.transform, "Left Controller");
                }
                return s_LeftController;
            }
        }

        public static XRHandSubsystem Hands
        {
            get
            {
                // Several components ask every frame; when there's no hand subsystem, look again once a second.
                if ((s_Hands == null || !s_Hands.running) && Time.unscaledTime >= s_NextHandSearch)
                {
                    s_NextHandSearch = Time.unscaledTime + 1f;
                    s_Hands = null;
                    s_HandList.Clear();
                    SubsystemManager.GetSubsystems(s_HandList);
                    foreach (var h in s_HandList)
                        if (h.running) { s_Hands = h; break; }
                }
                return s_Hands != null && s_Hands.running ? s_Hands : null;
            }
        }

        /// <summary>Gets a joint of a tracked hand as a world-space pose.</summary>
        public static bool TryGetJointPose(Handedness handedness, XRHandJointID joint, out Pose worldPose)
        {
            worldPose = default;
            var hands = Hands;
            var space = TrackingSpace;
            if (hands == null || !space) return false;

            var hand = handedness == Handedness.Left ? hands.leftHand : hands.rightHand;
            if (!hand.isTracked || !hand.GetJoint(joint).TryGetPose(out var local)) return false;

            worldPose = new Pose(space.TransformPoint(local.position), space.rotation * local.rotation);
            return true;
        }

        public static bool AnyHandTracked
        {
            get
            {
                var hands = Hands;
                return hands != null && (hands.leftHand.isTracked || hands.rightHand.isTracked);
            }
        }

        public static bool LeftHandTracked
        {
            get
            {
                var hands = Hands;
                return hands != null && hands.leftHand.isTracked;
            }
        }

        /// <summary>True if a physical motion controller (not a tracked hand) is connected and tracked.</summary>
        public static bool AnyControllerTracked
        {
            get
            {
                InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Controller, s_Devices);
                foreach (var d in s_Devices)
                {
                    if (!d.isValid || (d.characteristics & InputDeviceCharacteristics.HandTracking) != 0) continue;
                    if (d.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && !tracked) continue;
                    return true;
                }
                return false;
            }
        }

        /// <summary>Gives every world-space canvas under root the head camera as its event camera.</summary>
        public static void AssignEventCamera(GameObject root)
        {
            var head = Head;
            var cam = head ? head.GetComponent<Camera>() : null;
            if (!cam) return;
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                if (!canvas.worldCamera) canvas.worldCamera = cam;
        }

        static Transform FindChild(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Origin = null;
            s_LeftController = null;
            s_Hands = null;
            s_NextHandSearch = 0f;
        }
    }
}
