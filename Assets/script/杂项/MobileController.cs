using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System; // 引入这个，就可以直接用 Action 了
using System.Collections;

public class MobileController : MonoBehaviour
{
    private StarterAssets.StarterAssetsInputs _input;
    private PlayerInput _playerInput;

    [Header("移动端 UI 容器")]
    public GameObject mobileUIPanel; // 把包含摇杆、开火、跳跃等按钮的父物体拖到这里

    [Header("视角滑动设置")]
    public float touchSensitivity = 0.15f; // 滑动灵敏度
    public float lookAreaMinX = 0.4f;      // 屏幕右半边（40%之后）用来滑视角

    private int lookTouchId = -1;
    private Vector2 lastTouchPos;

    void Start()
    {
        _input = GetComponent<StarterAssets.StarterAssetsInputs>();
        _playerInput = GetComponent<PlayerInput>();

        // 平台判断：如果是手机端，显示移动端UI；如果是电脑端，隐藏UI
        if (mobileUIPanel != null)
        {
            mobileUIPanel.SetActive(Application.isMobilePlatform);
        }

        if (Application.isMobilePlatform)
        {
            // 手机上释放鼠标光标，并禁用PlayerInput防冲突
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
            if (_playerInput != null)
                _playerInput.enabled = false;
        }
    }

    void Update()
    {
        // 如果不是移动端（电脑上），直接 return，不干扰键盘的 WASD 和鼠标输入
        if (!Application.isMobilePlatform) return;

        // ===== 摇杆读取 =====
        if (Gamepad.current != null)
        {
            _input.move = Gamepad.current.leftStick.ReadValue();
        }
        else
        {
            _input.move = Vector2.zero;
        }

        // ===== 处理右侧屏幕滑动视角 =====
        HandleTouchLook();
    }

    private void LateUpdate()
    {
        if (!Application.isMobilePlatform) return;

        // 每帧结束清零视角滑动量，防止视角疯狂旋转
        _input.look = Vector2.zero;
    }

    private void HandleTouchLook()
    {
        for (int i = 0; i < UnityEngine.Input.touchCount; i++)
        {
            UnityEngine.Touch touch = UnityEngine.Input.GetTouch(i);

            if (lookTouchId == -1)
            {
                // 手指刚按下，且落点在屏幕右侧区域，且没有点到 UI 按钮上
                if (touch.phase == UnityEngine.TouchPhase.Began && touch.position.x > Screen.width * lookAreaMinX)
                {
                    if (EventSystem.current != null && !EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                    {
                        lookTouchId = touch.fingerId;
                        lastTouchPos = touch.position;
                    }
                }
            }
            else if (touch.fingerId == lookTouchId)
            {
                // 手指滑动
                if (touch.phase == UnityEngine.TouchPhase.Moved)
                {
                    Vector2 delta = touch.position - lastTouchPos;
                    _input.look = delta * touchSensitivity;
                    lastTouchPos = touch.position;
                }
                // 手指抬起或取消
                else if (touch.phase == UnityEngine.TouchPhase.Ended || touch.phase == UnityEngine.TouchPhase.Canceled)
                {
                    lookTouchId = -1;
                }
            }
        }
    }

    // ================= UI 按钮调用的公共方法 =================

    public void OnFireDown() => _input.fire = true;
    public void OnFireUp() => _input.fire = false;

    public void OnJump()
    {
        // 跳跃改为单次触发
        StartCoroutine(ResetInputAfterFrame(() => _input.jump = true, () => _input.jump = false));
    }

    public void OnCrouchDown() => _input.crouch = true;
    public void OnCrouchUp() => _input.crouch = false;

    public void OnReload()
    {
        StartCoroutine(ResetInputAfterFrame(() => _input.reload = true, () => _input.reload = false));
    }

    public void OnSwitchWeapon1() => StartCoroutine(ResetInputAfterFrame(() => _input.weapon1 = true, () => _input.weapon1 = false));
    public void OnSwitchWeapon2() => StartCoroutine(ResetInputAfterFrame(() => _input.weapon2 = true, () => _input.weapon2 = false));
    public void OnSwitchWeapon3() => StartCoroutine(ResetInputAfterFrame(() => _input.weapon3 = true, () => _input.weapon3 = false));
    public void OnSwitchWeapon4() => StartCoroutine(ResetInputAfterFrame(() => _input.weapon4 = true, () => _input.weapon4 = false));

    // 辅助协程：按下瞬间设为true，下一帧立刻设为false（模拟键盘的 GetKeyDown 单次触发）
    private IEnumerator ResetInputAfterFrame(Action setTrue, Action setFalse)
    {
        setTrue.Invoke();
        yield return null; // 等待一帧
        setFalse.Invoke();
    }
}