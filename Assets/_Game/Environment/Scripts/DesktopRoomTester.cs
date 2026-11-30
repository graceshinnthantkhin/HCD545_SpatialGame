using UnityEngine;
using UnityEngine.InputSystem;

namespace LightsOut.Environment
{
    /// <summary>
    /// Desktop-only test camera for the environment test scene (no headset needed).
    /// Mouse: look around. L: room lights on/off. F: flashlight on/off. Scroll: flashlight brightness.
    /// Not used in the VR game.
    /// </summary>
    public class DesktopRoomTester : MonoBehaviour
    {
        [SerializeField] float lookSpeed = 0.12f;
        [SerializeField] Light flashlight;

        RoomLightingController _room;
        float _yaw, _pitch;

        void Start()
        {
            _room = FindAnyObjectByType<RoomLightingController>();
            if (!flashlight) flashlight = GetComponentInChildren<Light>();
            var e = transform.eulerAngles;
            _yaw = e.y;
            _pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        void Update()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;

            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yaw += delta.x * lookSpeed;
                _pitch = Mathf.Clamp(_pitch - delta.y * lookSpeed, -80f, 80f);
                transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

                float scroll = mouse.scroll.ReadValue().y;
                if (flashlight && Mathf.Abs(scroll) > 0.01f)
                    flashlight.intensity = Mathf.Clamp(flashlight.intensity + Mathf.Sign(scroll) * 0.2f, 0f, 3f);
            }

            if (keyboard != null)
            {
                if (keyboard.lKey.wasPressedThisFrame && _room) _room.SetLightsOn(!_room.IsLit);
                if (keyboard.fKey.wasPressedThisFrame && flashlight) flashlight.enabled = !flashlight.enabled;
            }
        }

        void OnGUI()
        {
            string torch = flashlight ? $"{(flashlight.enabled ? "on" : "off")}, brightness {flashlight.intensity:0.0}" : "none";
            GUI.Label(new Rect(12, 10, 700, 22),
                "Mouse: look    L: room lights    F: flashlight    Scroll: flashlight brightness");
            GUI.Label(new Rect(12, 30, 700, 22),
                $"Room lights: {(_room && _room.IsLit ? "ON" : "off")}    Flashlight: {torch}");
        }
    }
}
