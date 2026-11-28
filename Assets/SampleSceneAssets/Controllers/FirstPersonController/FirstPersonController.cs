using UnityEngine;
using UnityEngine.InputSystem;

namespace StarterAssets
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInput))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Player")]
        [Tooltip("Move speed of the character in m/s")]
        public float MoveSpeed = 4.0f;
        [Tooltip("Sprint speed of the character in m/s")]
        public float SprintSpeed = 6.0f;
        [Tooltip("Rotation speed of the character")]
        public float RotationSpeed = 1.0f;
        [Tooltip("Acceleration and deceleration")]
        public float SpeedChangeRate = 10.0f;
        [Space(10)]
        [Tooltip("The height the player can jump")]
        public float JumpHeight = 1.2f;
        [Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
        public float Gravity = -15.0f;

        [Space(10)]
        [Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
        public float JumpTimeout = 0.1f;
        [Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
        public float FallTimeout = 0.15f;

        [Header("Player Grounded")]
        [Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
        public bool Grounded = true;
        [Tooltip("Useful for rough ground")]
        public float GroundedOffset = -0.14f;
        [Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
        public float GroundedRadius = 0.5f;
        [Tooltip("What layers the character uses as ground")]
        public LayerMask GroundLayers;

        [Header("Cinemachine")]
        [Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
        public GameObject CinemachineCameraTarget;
        [Tooltip("How far in degrees can you move the camera up")]
        public float TopClamp = 90.0f;
        [Tooltip("How far in degrees can you move the camera down")]
        public float BottomClamp = -90.0f;
        [Header("Crouch")]
        [Tooltip("Character height when crouching")]
        public float CrouchHeight = 0.005f;
        [Tooltip("Height when standing normally")]
        public float StandingHeight = 0.01f;
        [Tooltip("Crouch movement speed multiplier")]
        public float CrouchSpeedMultiplier = 0.5f;
        [Tooltip("How fast the camera lowers/raises when crouching/standing")]
        public float CrouchTransitionSpeed = 5f;
        public float checkDistance;
        [Header("外部减速")]
        public float speedMultiplier = 1f;          // 外部减速倍率，1为正常速度，0.5为减速50%
        [Header("摔落伤害")]
        public float fallDamageThreshold = 10f;   // 开始受伤的最小下落速度（绝对值），超过这个值会受到伤害
        public float fallDamageMultiplier = 2f;  // 伤害倍率，伤害 = (最大下落速度 - 阈值) * 倍率
        private float _lastVerticalVelocity; // 用于落地检测
        private bool _wasGroundedLastFrame; // 记录上一帧的接地状态
        // cinemachine
        private float _cinemachineTargetPitch;

        // player
        private float _speed;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private float _terminalVelocity = 53.0f;

        // 内部状态
        private bool _isCrouching;
        private float _currentControllerHeight;
        private float _cameraTargetHeight; // 用于平滑过渡摄像机高度

        // timeout deltatime
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;

        // ---- 后坐力平滑相关字段 ----
        private float _targetRecoilPitch;          // 目标后坐力俯仰累积
        private float _targetRecoilYaw;            // 目标后坐力偏航累积
        private float _recoilRecoverySpeed = 10f;  // 恢复速度，越大越快

        private PlayerInput _playerInput;
        public CharacterController _controller;
        private StarterAssetsInputs _input;
        private GameObject _mainCamera;

        private const float _threshold = 0.01f;
        private PlayerStatus playerStatus;
        private bool IsCurrentDeviceMouse
        {
            get
            {
                return _playerInput.currentControlScheme == "KeyboardMouse";
            }
        }

        private void Awake()
        {
            // get a reference to our main camera
            if (_mainCamera == null)
            {
                _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            }
        }

        private void Start()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<StarterAssetsInputs>();
            _playerInput = GetComponent<PlayerInput>();
            // 记录初始高度(蹲下相关代码)
            _currentControllerHeight = _controller.height;
            StandingHeight = _controller.height; // 确保和实际高度一致
            _cameraTargetHeight = _controller.height; // 摄像机目标高度
            // reset our timeouts on start
            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;
            playerStatus = GetComponent<PlayerStatus>();
        }
        public bool IsCrouching => _isCrouching;
        public bool IsSprinting => _input.sprint;
        public Vector3 Velocity => _controller.velocity;
        private void Update()
        {
          
            JumpAndGravity();
            GroundedCheck();
            Move();
            HandleCrouch();
            CursorToggle();
        }

        private void LateUpdate()
        {
            CameraRotation();
        }

        private void GroundedCheck()
        {
            // set sphere position, with offset
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);
        }

        // ---- 修改后的 CameraRotation，融合平滑后坐力 ----
        private void CameraRotation()
        {
            // 每帧重置旋转速度，防止上一帧的鼠标输入残留
            _rotationVelocity = 0f;

            // 原有鼠标视角控制
            if (_input.look.sqrMagnitude >= _threshold)
            {
                float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;

                _cinemachineTargetPitch += _input.look.y * RotationSpeed * deltaTimeMultiplier;
                _rotationVelocity = _input.look.x * RotationSpeed * deltaTimeMultiplier;

                _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);
            }

            // 叠加后坐力偏移（俯仰和偏航）
            _cinemachineTargetPitch += _targetRecoilPitch;
            _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);
            transform.Rotate(Vector3.up * (_rotationVelocity + _targetRecoilYaw));

            // 逐渐恢复后坐力偏移（指数衰减）
            _targetRecoilPitch = Mathf.Lerp(_targetRecoilPitch, 0f, Time.deltaTime * _recoilRecoverySpeed);
            _targetRecoilYaw = Mathf.Lerp(_targetRecoilYaw, 0f, Time.deltaTime * _recoilRecoverySpeed);

            // 更新摄像机目标俯仰
            CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(_cinemachineTargetPitch, 0.0f, 0.0f);
        }

        private void Move()
        {
            if (_input.sprint && _speed > 0.1f)
            {
                if (playerStatus == null || playerStatus.ConsumeStamina(playerStatus.staminaDrainSprint * Time.deltaTime))
                {
                    // 耐力足够，正常冲刺
                }
                else
                {
                    _input.sprint = false; // 强制停止冲刺
                }
            }
            // set target speed based on move speed, sprint speed and if sprint is pressed
            float targetSpeed = _input.sprint ? SprintSpeed : MoveSpeed;
            targetSpeed *= speedMultiplier;   // 应用外部减速
            // a simplistic acceleration and deceleration designed to be easy to remove, replace, or iterate upon

            // note: Vector2's == operator uses approximation so is not floating point error prone, and is cheaper than magnitude
            // if there is no input, set the target speed to 0
            if (_input.move == Vector2.zero) targetSpeed = 0.0f;

            // a reference to the players current horizontal velocity
            float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;
            float speedOffset = 0.1f;
            float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;//处理手柄用的代码

            if (_isCrouching)
            {
                // 下蹲时无视冲刺输入，直接使用一个固定的下蹲速度
                targetSpeed = MoveSpeed * CrouchSpeedMultiplier;
                // 或者你也可以单独设一个 CrouchSpeed 变量
            }
            // 如果没有移动输入，目标速度置零
            if (_input.move == Vector2.zero) targetSpeed = 0.0f;

            // accelerate or decelerate to target speed
            if (currentHorizontalSpeed < targetSpeed - speedOffset || currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                // creates curved result rather than a linear one giving a more organic speed change
                // note T in Lerp is clamped, so we don't need to clamp our speed
                _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * SpeedChangeRate);

                // round speed to 3 decimal places
                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            // normalise input direction
            Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;

            // note: Vector2's != operator uses approximation so is not floating point error prone, and is cheaper than magnitude
            // if there is a move input rotate player when the player is moving
            if (_input.move != Vector2.zero)
            {
                // move
                inputDirection = transform.right * _input.move.x + transform.forward * _input.move.y;
            }

            // move the player
            _controller.Move(inputDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);

        }

        private void JumpAndGravity()
        {
            if (Grounded && !_isCrouching)
            {
                _fallTimeoutDelta = FallTimeout;
                if (_verticalVelocity < 0.0f) _verticalVelocity = -2f;

                // 跳跃（耐力版）
                if (_input.jump && _jumpTimeoutDelta <= 0.0f)
                {
                    if (playerStatus != null && playerStatus.ConsumeStamina(playerStatus.staminaDrainJump))
                    {
                        _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                        _input.jump = false;
                    }
                    else
                    {
                        _input.jump = false;
                    }
                }

                if (_jumpTimeoutDelta >= 0.0f)
                    _jumpTimeoutDelta -= Time.deltaTime;
            }
            else
            {
                _jumpTimeoutDelta = JumpTimeout;
                if (_fallTimeoutDelta >= 0.0f) _fallTimeoutDelta -= Time.deltaTime;
                _input.jump = false;
            }
            // ---- 摔落伤害检测 ----
            // 使用 _wasGroundedLastFrame 记录上一帧是否接地
            // 只有上一帧在空中、这一帧刚落地、且落地前在下落时，才触发摔落伤害
            // 下蹲时因为一直接地，不会误触发
            if (!_wasGroundedLastFrame && Grounded && _lastVerticalVelocity < 0f)
            {
                float impactSpeed = Mathf.Abs(_lastVerticalVelocity);
                if (impactSpeed > fallDamageThreshold && playerStatus != null)
                {
                    float damage = (impactSpeed - fallDamageThreshold) * fallDamageMultiplier;
                    playerStatus.TakeDamage(damage);
                }
                // 落地后重置，防止残留旧值
                _lastVerticalVelocity = 0f;
            }
            else if (Grounded)
            {
                // 一直在地面时也确保不会残留上次的旧值
                _lastVerticalVelocity = 0f;
            }
            else
            {
                // 在空中时，记录本帧的垂直速度供落地瞬间使用
                _lastVerticalVelocity = _verticalVelocity;
            }
            // --------------------

            if (_verticalVelocity < _terminalVelocity)
                _verticalVelocity += Gravity * Time.deltaTime;
        }
        private void HandleCrouch()
        {
            // 检测下蹲输入（持续按下）
            bool wantCrouch = _input.crouch;

            // 根据输入和地面状态决定是否进入下蹲
            if (wantCrouch && Grounded)
            {
                _isCrouching = true;
                // 降低移动速度
                _speed = Mathf.Min(_speed, SprintSpeed * CrouchSpeedMultiplier); // 可选：限制当前速度
            }
            else if (!wantCrouch)
            {
                // 如果不再按着下蹲，尝试站起来
                // 可选：检查头顶是否有障碍物
                if (!CheckCeilingAbove())
                {
                    _isCrouching = false;
                }
                // 如果头顶有东西，保持下蹲
            }
            // 如果已经在空中，一般保持当前状态（或者强制站起来，看设计）

            // 计算目标高度
            float targetHeight = _isCrouching ? CrouchHeight : StandingHeight;
            _currentControllerHeight = Mathf.Lerp(_currentControllerHeight, targetHeight, Time.deltaTime * CrouchTransitionSpeed);

            // 应用高度和中心到 CharacterController
            _controller.height = _currentControllerHeight;
            // 调整中心，使角色脚底不穿透地面（假设原中心在高度一半）
            Vector3 newCenter = new Vector3(0, _currentControllerHeight * 0.5f, 0);
            _controller.center = newCenter;

            // 平滑调整摄像机目标高度（用于影响 Cinemachine Camera 的高度）
            _cameraTargetHeight = Mathf.Lerp(_cameraTargetHeight, _isCrouching ? CrouchHeight : StandingHeight, Time.deltaTime * CrouchTransitionSpeed);

            // 这里你需要一个方式去修改摄像机跟随目标的高度。
            // 如果你的 CinemachineCameraTarget 只是一个空物体，可以直接修改其 localPosition 的 y 值：
            CinemachineCameraTarget.transform.localPosition = new Vector3(0, _cameraTargetHeight, 0);

        }
        private bool CheckCeilingAbove()
        {
            checkDistance = StandingHeight - CrouchHeight + 0.001f;
            Vector3 startPos = transform.position + Vector3.up * CrouchHeight;
            return Physics.SphereCast(startPos, _controller.radius, Vector3.up, out _, checkDistance, GroundLayers, QueryTriggerInteraction.Ignore);
        }
        private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

        // ---- 修改后的 ApplyRecoil，只累加目标偏移，由 CameraRotation 平滑应用 ----
        public void ApplyRecoil(float recoilX, float recoilY)
        {
            _targetRecoilPitch += recoilX;
            _targetRecoilYaw += Random.Range(-recoilY, recoilY);
        }

        private void OnDrawGizmosSelected()
        {
            // 原有的地面检测球（保留）
            Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
            Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);
            if (Grounded) Gizmos.color = transparentGreen;
            else Gizmos.color = transparentRed;
            Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z), GroundedRadius);
            if (_controller == null)
                _controller = GetComponent<CharacterController>(); // 编辑模式下可能还没初始化

            float checkDistance = StandingHeight - CrouchHeight + 1f;
            Vector3 startPos = transform.position + Vector3.up * CrouchHeight;
            float radius = 0.5f; // 容错

            // 画一条从检测起点向上的射线（代表SphereCast方向）
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(startPos, startPos + Vector3.up * checkDistance);

            // 在起点和终点画两个小球，表示检测球体的半径
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(startPos, radius);
            Gizmos.DrawWireSphere(startPos + Vector3.up * checkDistance, radius);
        }
        void CursorToggle()
        {
            if (Input.GetKeyDown(KeyCode.P))
            {
                // 如果光标当前被锁定，则显示光标并解锁
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                // 如果光标当前可见，则隐藏并锁定光标
                else
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }
    }
}