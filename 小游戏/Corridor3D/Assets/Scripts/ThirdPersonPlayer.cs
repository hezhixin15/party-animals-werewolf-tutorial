using UnityEngine;

/// <summary>
/// 第三人称角色控制：相机相对移动、跑跳；鼠标滑动自由控制视角（Q/E 作为键盘备用）。
/// 默认相机位于角色正后方：初始 yaw 取场景里角色的初始朝向。
/// </summary>
[DisallowMultipleComponent]
public class ThirdPersonPlayer : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    public float sprintSpeed = 9f;
    public float jumpHeight = 1.5f;
    public float gravity = -24f;
    public float turnSmooth = 12f;

    [Header("Camera")]
    public float cameraDistance = 9f;
    public float cameraHeight = 1.4f;
    public float cameraPitch = 24f;
    public float minPitch = 6f;
    public float maxPitch = 68f;
    public float yawSpeed = 110f;
    public float mouseSensitivity = 3f;
    public float cameraSmooth = 10f;

    /// <summary>打开讲解卡 / 对话 / 会议 / 小测时由教学流程置为 true，冻结移动与视角输入。</summary>
    public static bool InputLocked = false;

    /// <summary>角色被击倒 / 阵亡演出时由教学流程置为 true：整个 Update 跳过（含重力），方便外部摆放与动画倒地姿态。</summary>
    [System.NonSerialized] public bool movementSuspended;

    private CharacterController controller;
    private Camera cam;
    private float yaw;
    private float verticalSpeed;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        cam = Camera.main;
        // 默认相机在角色正后方：初始 yaw 取角色初始朝向。
        yaw = transform.eulerAngles.y;
        InputLocked = false;
    }

    private void OnDestroy()
    {
        InputLocked = false;
    }

    private void Update()
    {
        if (controller == null || movementSuspended) return;

        if (!InputLocked)
        {
            // 鼠标滑动 = 自由转视角（光标锁定时生效）；光标未锁定时按住右键也可拖动。
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
                cameraPitch = Mathf.Clamp(cameraPitch - Input.GetAxis("Mouse Y") * mouseSensitivity, minPitch, maxPitch);
            }
            else if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
                cameraPitch = Mathf.Clamp(cameraPitch - Input.GetAxis("Mouse Y") * mouseSensitivity, minPitch, maxPitch);
            }
            if (Input.GetKey(KeyCode.E)) yaw += yawSpeed * Time.deltaTime;
            if (Input.GetKey(KeyCode.Q)) yaw -= yawSpeed * Time.deltaTime;
        }

        float h = 0f, v = 0f;
        if (!InputLocked)
        {
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
        }

        Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 dir = yawRot * (Vector3.forward * v + Vector3.right * h);
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        bool sprint = !InputLocked && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        Vector3 velocity = dir * (sprint ? sprintSpeed : moveSpeed);

        if (controller.isGrounded)
        {
            verticalSpeed = -2f;
            if (!InputLocked && Input.GetKeyDown(KeyCode.Space))
                verticalSpeed = Mathf.Sqrt(2f * -gravity * jumpHeight);
        }
        else
        {
            verticalSpeed += gravity * Time.deltaTime;
        }
        velocity.y = verticalSpeed;

        controller.Move(velocity * Time.deltaTime);

        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, target, 1f - Mathf.Exp(-turnSmooth * Time.deltaTime));
        }
    }

    /// <summary>
    /// 瞬移角色到指定位置（自动化测试 / 调试用）。
    /// CharacterController 内部缓存了自己的位置，直接改 transform.position 有时会在下一次 Move 时被拉回原处，
    /// 所以这里先临时禁用控制器、改坐标、再启用并同步物理变换，保证瞬移稳定生效。
    /// </summary>
    public void TeleportTo(Vector3 position)
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        bool wasEnabled = controller != null && controller.enabled;
        if (controller != null) controller.enabled = false;
        transform.position = position;
        if (controller != null) controller.enabled = wasEnabled;
        verticalSpeed = 0f;
        Physics.SyncTransforms();
    }

    private void LateUpdate()
    {
        if (cam == null) return;

        Quaternion orbit = Quaternion.Euler(cameraPitch, yaw, 0f);
        Vector3 offset = orbit * new Vector3(0f, cameraHeight, -cameraDistance);
        Vector3 desired = transform.position + offset;
        cam.transform.position = Vector3.Lerp(
            cam.transform.position, desired, 1f - Mathf.Exp(-cameraSmooth * Time.deltaTime));
        cam.transform.LookAt(transform.position + Vector3.up * 1.2f);
    }
}
