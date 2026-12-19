using UnityEngine;

/// <summary>
/// 第三人称角色控制：相机相对移动、跑跳、Q/E 或鼠标右键旋转镜头。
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
    public float cameraDistance = 7f;
    public float cameraHeight = 2f;
    public float cameraPitch = 45f;
    public float yawSpeed = 110f;
    public float mouseSensitivity = 3f;
    public float cameraSmooth = 10f;

    private CharacterController controller;
    private Camera cam;
    private float yaw;
    private float verticalSpeed;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        cam = Camera.main;
        if (cam != null) yaw = cam.transform.eulerAngles.y;
    }

    private void Update()
    {
        if (controller == null) return;

        if (Input.GetKey(KeyCode.E)) yaw += yawSpeed * Time.deltaTime;
        if (Input.GetKey(KeyCode.Q)) yaw -= yawSpeed * Time.deltaTime;
        if (Input.GetMouseButton(1)) yaw += Input.GetAxis("Mouse X") * mouseSensitivity;

        float h = 0f, v = 0f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;

        Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 dir = yawRot * (Vector3.forward * v + Vector3.right * h);
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        bool sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        Vector3 velocity = dir * (sprint ? sprintSpeed : moveSpeed);

        if (controller.isGrounded)
        {
            verticalSpeed = -2f;
            if (Input.GetKeyDown(KeyCode.Space))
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
