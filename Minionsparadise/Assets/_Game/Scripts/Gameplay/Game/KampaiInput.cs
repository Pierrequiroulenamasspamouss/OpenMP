namespace Kampai.Game
{
	public static class KampaiInput
	{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
		private static bool enhancedTouchEnabled;

		[global::UnityEngine.RuntimeInitializeOnLoadMethod(global::UnityEngine.RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void InitInputSystem()
		{
			EnsureEnhancedTouch();
		}

		private static void EnsureEnhancedTouch()
		{
			if (!enhancedTouchEnabled)
			{
				global::UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Enable();
				enhancedTouchEnabled = true;
			}
		}

		private static global::UnityEngine.InputSystem.Controls.ButtonControl GetMouseButtonControl(int button)
		{
			global::UnityEngine.InputSystem.Mouse mouse = global::UnityEngine.InputSystem.Mouse.current;
			if (mouse == null)
			{
				return null;
			}
			switch (button)
			{
			case 0:
				return mouse.leftButton;
			case 1:
				return mouse.rightButton;
			case 2:
				return mouse.middleButton;
			default:
				return null;
			}
		}

		private static global::UnityEngine.InputSystem.Controls.KeyControl GetKeyControl(global::UnityEngine.KeyCode key)
		{
			global::UnityEngine.InputSystem.Keyboard keyboard = global::UnityEngine.InputSystem.Keyboard.current;
			if (keyboard == null)
			{
				return null;
			}
			switch (key)
			{
			case global::UnityEngine.KeyCode.Escape:
				return keyboard.escapeKey;
			case global::UnityEngine.KeyCode.UpArrow:
				return keyboard.upArrowKey;
			case global::UnityEngine.KeyCode.DownArrow:
				return keyboard.downArrowKey;
			case global::UnityEngine.KeyCode.LeftControl:
				return keyboard.leftCtrlKey;
			case global::UnityEngine.KeyCode.RightControl:
				return keyboard.rightCtrlKey;
			default:
				return null;
			}
		}

		private static global::UnityEngine.TouchPhase MapTouchPhase(global::UnityEngine.InputSystem.TouchPhase phase)
		{
			switch (phase)
			{
			case global::UnityEngine.InputSystem.TouchPhase.Began:
				return global::UnityEngine.TouchPhase.Began;
			case global::UnityEngine.InputSystem.TouchPhase.Moved:
				return global::UnityEngine.TouchPhase.Moved;
			case global::UnityEngine.InputSystem.TouchPhase.Stationary:
				return global::UnityEngine.TouchPhase.Stationary;
			case global::UnityEngine.InputSystem.TouchPhase.Ended:
				return global::UnityEngine.TouchPhase.Ended;
			default:
				return global::UnityEngine.TouchPhase.Canceled;
			}
		}
#endif

		public static global::UnityEngine.Vector3 MousePosition
		{
			get
			{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
				global::UnityEngine.InputSystem.Mouse mouse = global::UnityEngine.InputSystem.Mouse.current;
				if (mouse != null)
				{
					return mouse.position.ReadValue();
				}
				global::UnityEngine.InputSystem.Touchscreen touchscreen = global::UnityEngine.InputSystem.Touchscreen.current;
				if (touchscreen != null)
				{
					return touchscreen.primaryTouch.position.ReadValue();
				}
				return global::UnityEngine.Vector3.zero;
#else
				return global::UnityEngine.Input.mousePosition;
#endif
			}
		}

		public static bool TouchSupported
		{
			get
			{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
				return global::UnityEngine.InputSystem.Touchscreen.current != null;
#else
				return global::UnityEngine.Input.touchSupported;
#endif
			}
		}

		public static int TouchCount
		{
			get
			{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
				EnsureEnhancedTouch();
				return global::UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches.Count;
#else
				return global::UnityEngine.Input.touchCount;
#endif
			}
		}

		public static global::UnityEngine.Touch GetTouch(int index)
		{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
			EnsureEnhancedTouch();
			global::UnityEngine.InputSystem.EnhancedTouch.Touch touch = global::UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches[index];
			return global::Kampai.Game.InputUtils.CreateTouch(touch.finger.index, touch.screenPosition, touch.delta, MapTouchPhase(touch.phase));
#else
			return global::UnityEngine.Input.GetTouch(index);
#endif
		}

		public static bool GetMouseButton(int button)
		{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
			global::UnityEngine.InputSystem.Controls.ButtonControl control = GetMouseButtonControl(button);
			return control != null && control.isPressed;
#else
			return global::UnityEngine.Input.GetMouseButton(button);
#endif
		}

		public static bool GetMouseButtonDown(int button)
		{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
			global::UnityEngine.InputSystem.Controls.ButtonControl control = GetMouseButtonControl(button);
			return control != null && control.wasPressedThisFrame;
#else
			return global::UnityEngine.Input.GetMouseButtonDown(button);
#endif
		}

		public static bool GetMouseButtonUp(int button)
		{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
			global::UnityEngine.InputSystem.Controls.ButtonControl control = GetMouseButtonControl(button);
			return control != null && control.wasReleasedThisFrame;
#else
			return global::UnityEngine.Input.GetMouseButtonUp(button);
#endif
		}

		public static float GetMouseScrollY()
		{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
			global::UnityEngine.InputSystem.Mouse mouse = global::UnityEngine.InputSystem.Mouse.current;
			return (mouse != null) ? (mouse.scroll.ReadValue().y / 1200f) : 0f;
#else
			return global::UnityEngine.Input.GetAxis("Mouse ScrollWheel");
#endif
		}

		public static bool GetKeyDown(global::UnityEngine.KeyCode key)
		{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
			global::UnityEngine.InputSystem.Controls.KeyControl control = GetKeyControl(key);
			return control != null && control.wasPressedThisFrame;
#else
			return global::UnityEngine.Input.GetKeyDown(key);
#endif
		}

		public static bool GetKeyUp(global::UnityEngine.KeyCode key)
		{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
			global::UnityEngine.InputSystem.Controls.KeyControl control = GetKeyControl(key);
			return control != null && control.wasReleasedThisFrame;
#else
			return global::UnityEngine.Input.GetKeyUp(key);
#endif
		}

		public static bool GetKey(global::UnityEngine.KeyCode key)
		{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
			global::UnityEngine.InputSystem.Controls.KeyControl control = GetKeyControl(key);
			return control != null && control.isPressed;
#else
			return global::UnityEngine.Input.GetKey(key);
#endif
		}

		public static void SetMultiTouchEnabled(bool enabled)
		{
#if !ENABLE_INPUT_SYSTEM || ENABLE_LEGACY_INPUT_MANAGER
			global::UnityEngine.Input.multiTouchEnabled = enabled;
#endif
		}
	}
}
