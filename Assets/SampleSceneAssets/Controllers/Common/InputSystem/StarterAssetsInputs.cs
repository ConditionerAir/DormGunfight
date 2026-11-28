using UnityEngine;
using UnityEngine.InputSystem;

namespace StarterAssets
{
    public class StarterAssetsInputs : MonoBehaviour
    {
        [Header("Character Input Values")]
        public Vector2 move;
        public Vector2 look;
        public bool jump;
        public bool sprint;
        public bool crouch;
        public bool fire;
        public bool reload;
        public bool weapon1, weapon2, weapon3, weapon4;

        [Header("Movement Settings")]
        public bool analogMovement;

        [Header("Mouse Cursor Settings")]
        public bool cursorLocked = true;
        public bool cursorInputForLook = true;

        [Header("Mobile Touch Settings")]
        public float touchSensitivity = 0.15f;      // 手机视角滑动灵敏度
        public float lookAreaMinX = 0.4f;           // 屏幕右侧多大区域用于滑动视角

        private int lookTouchId = -1;
        private Vector2 lastTouchPos;

        private void Start()
        {
#if UNITY_ANDROID || UNITY_IOS
            // 手机端不需要锁定鼠标光标，直接释放
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
#endif
        }

        private void Update()
        {
            // 电脑端保留 R 键换弹，手机端没有键盘，防止报错
#if UNITY_STANDALONE || UNITY_EDITOR
            reload = Input.GetKeyDown(KeyCode.R);
#endif

#if UNITY_ANDROID || UNITY_IOS
            // 手机端处理右侧屏幕滑动控制视角
            HandleTouchLook();
#endif
        }

        // ==================== 供 UI 按钮调用的公共方法 ====================
        // 手机端的按钮通过 EventTrigger 绑定这些方法

        public void Mobile_OnFireDown() => fire = true;
        public void Mobile_OnFireUp() => fire = false;

        public void Mobile_OnJumpDown() => jump = true;
        public void Mobile_OnJumpUp() => jump = false;

        public void Mobile_OnSprintDown() => sprint = true;
        public void Mobile_OnSprintUp() => sprint = false;

        public void Mobile_OnCrouchDown() => crouch = true;
        public void Mobile_OnCrouchUp() => crouch = false;

        public void Mobile_OnReloadDown() => reload = true;
        public void Mobile_OnReloadUp() => reload = false;

        public void Mobile_OnWeapon1() => weapon1 = true;
        public void Mobile_OnWeapon2() => weapon2 = true;
        public void Mobile_OnWeapon3() => weapon3 = true;
        public void Mobile_OnWeapon4() => weapon4 = true;

        // 重置武器切换（因为 WeaponManager 里每帧会重置，这里为了保证按下瞬间能触发）
        public void Mobile_ResetWeaponButtons()
        {
            weapon1 = false; weapon2 = false; weapon3 = false; weapon4 = false;
        }

        // ==================== 原有回调逻辑保持不变 ====================
        public void OnMove(InputValue value)
        {
            MoveInput(value.Get<Vector2>());
        }

        public void OnLook(InputValue value)
        {
            if (cursorInputForLook)
            {
                LookInput(value.Get<Vector2>());
            }
        }

        public void OnJump(InputValue value) => JumpInput(value.isPressed);
        public void OnSprint(InputValue value) => SprintInput(value.isPressed);
        public void OnCrouch(InputValue value) => crouch = value.isPressed;
        public void OnFire(InputValue value) => fire = value.isPressed;
        public void OnWeapon1(InputValue value) => weapon1 = value.isPressed;
        public void OnWeapon2(InputValue value) => weapon2 = value.isPressed;
        public void OnWeapon3(InputValue value) => weapon3 = value.isPressed;
        public void OnWeapon4(InputValue value) => weapon4 = value.isPressed;

        public void MoveInput(Vector2 newMoveDirection) => move = newMoveDirection;
        public void LookInput(Vector2 newLookDirection) => look = newLookDirection;
        public void JumpInput(bool newJumpState) => jump = newJumpState;
        public void SprintInput(bool newSprintState) => sprint = newSprintState;

        // ==================== 手机端触摸滑动视角 ====================
        private void HandleTouchLook()
        {
            if (!cursorInputForLook) return;

            for (int i = 0; i < Input.touchCount; i++)
            {
                // 【修复】明确指定使用 UnityEngine 的 Touch
                UnityEngine.Touch touch = Input.GetTouch(i);

                if (lookTouchId == -1)
                {
                    // 【修复】明确指定 UnityEngine.TouchPhase
                    if (touch.phase == UnityEngine.TouchPhase.Began && touch.position.x > Screen.width * lookAreaMinX)
                    {
                        if (UnityEngine.EventSystems.EventSystem.current != null &&
                            !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                        {
                            lookTouchId = touch.fingerId;
                            lastTouchPos = touch.position;
                        }
                    }
                }
                else if (touch.fingerId == lookTouchId)
                {
                    // 【修复】明确指定 UnityEngine.TouchPhase
                    if (touch.phase == UnityEngine.TouchPhase.Moved)
                    {
                        Vector2 delta = touch.position - lastTouchPos;
                        look += delta * touchSensitivity;
                        lastTouchPos = touch.position;
                    }
                    // 【修复】明确指定 UnityEngine.TouchPhase
                    else if (touch.phase == UnityEngine.TouchPhase.Ended || touch.phase == UnityEngine.TouchPhase.Canceled)
                    {
                        lookTouchId = -1;
                    }
                }
            }
        }
        private void LateUpdate()
        {
#if UNITY_ANDROID || UNITY_IOS
            // 手机端每帧末尾清空 look 的增量，防止视角无限旋转
            look = Vector2.zero;
#endif
        }

        private void OnApplicationFocus(bool hasFocus)
        {
#if UNITY_STANDALONE || UNITY_EDITOR
            SetCursorState(cursorLocked);
#endif
        }

        private void SetCursorState(bool newState)
        {
            Cursor.lockState = newState ? CursorLockMode.Locked : CursorLockMode.None;
        }
    }
}