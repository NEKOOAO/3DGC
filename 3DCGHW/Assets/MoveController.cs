using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float maxSpeed = 4f;
    public float acceleration = 8f;
    public float deceleration = 10f;
    public float rotationSpeed = 10f;
    public float slopeFactor = 0.4f;
    public float maxDownhillBoost = 0.6f;
    public float maxUphillSlow = 0.5f;

    [Header("Jump")]
    public float jumpHeight = 1.6f;
    public float groundedStick = -0.02f;
    public float coyoteTime = 0.08f;
    public float jumpBuffer = 0.08f;
    public float gravity = -20f;

    [Header("References")]
    public Animator animator;

    private CharacterController controller;
    private Vector3 currentVelocity = Vector3.zero; // XZ 平面速度
    private float verticalVelocity = 0f;            // 垂直速度

    // 狀態
    private bool isRunning;
    private float lastGroundedTime = -999f;
    private float lastJumpPressedTime = -999f;

    // 斜坡資訊（來自 SlopeHint）
    private bool hasHint;
    private float slopeAngleDeg;
    private Vector3 downhillWorld;
    private float lastHintTime;
    public float hintCoyoteTime = 0.1f; // 短暫保留上一幀斜坡資料

   [SerializeField] private float speedScale = 1f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        controller.minMoveDistance = 0f;
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (animator) animator.applyRootMotion = false;
    }

    void Update()
    {
        // === 1) 讀取輸入 ===
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 input = Vector3.ClampMagnitude(new Vector3(h, 0f, v), 1f);

        // 跳躍輸入
        if (Input.GetKeyDown(KeyCode.Space))
            lastJumpPressedTime = Time.time;

        // === 2) 計算斜坡加/減速倍率 ===
        Vector3 moveDir = input;
        if (moveDir.sqrMagnitude > 1e-6f && (hasHint || (Time.time - lastHintTime) <= hintCoyoteTime))
        {
            float sign = Mathf.Sign(Vector3.Dot(moveDir, downhillWorld));
            float sinA = Mathf.Sin(slopeAngleDeg * Mathf.Deg2Rad);
            speedScale = 1f + slopeFactor * sinA * sign;
            speedScale = Mathf.Clamp(speedScale, 1f - maxUphillSlow, 1f + maxDownhillBoost);
        }
        else
        {
            speedScale = 1f;
        }

        // === 3) 水平加減速 ===
        Vector3 targetVelocity = moveDir * (maxSpeed * speedScale);
        if (input.sqrMagnitude > 1e-6f)
            currentVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity, acceleration * Time.deltaTime);
        else
            currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, deceleration * Time.deltaTime);

        // === 4) 垂直移動 / 跳躍 ===
        if (controller.isGrounded) lastGroundedTime = Time.time;
        bool canJump = (Time.time - lastGroundedTime) <= coyoteTime &&
                       (Time.time - lastJumpPressedTime) <= jumpBuffer;

        if (canJump)
        {
            verticalVelocity = Mathf.Sqrt(-2f * Physics.gravity.y * Mathf.Max(0.01f, jumpHeight));
            lastJumpPressedTime = -999f;
        }

        verticalVelocity += gravity * Time.deltaTime;
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = groundedStick;

        // === 5) 實際移動 ===
        Vector3 move = new Vector3(currentVelocity.x, verticalVelocity, currentVelocity.z);
        controller.Move(move * Time.deltaTime);

        // === 6) 角色朝向 ===
        Vector3 faceDir = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        if (faceDir.sqrMagnitude > 1e-6f)
        {
            float targetY = Mathf.Atan2(faceDir.x, faceDir.z) * Mathf.Rad2Deg;
            Quaternion targetRot = Quaternion.Euler(0f, targetY, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        // === 7) 動畫 ===
        float planarSpeed = new Vector2(currentVelocity.x, currentVelocity.z).magnitude;
        isRunning = (planarSpeed > 0.1f);
        if (animator) animator.SetBool("running", isRunning);


        if ((Time.time - lastHintTime) > hintCoyoteTime)
        {
            hasHint = false;
        }

    }

    // === 8) 碰撞回調：從地面拿 SlopeHint ===
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider.TryGetComponent<cube_slope>(out var hint))
        {
            print("hit");
            hasHint = true;
            slopeAngleDeg = hint.SlopeAngle;
            downhillWorld = hint.DownhillWorld;
            lastHintTime = Time.time;
        }
    }

    

    void OnDrawGizmos()
    {
        if (!controller) controller = GetComponent<CharacterController>();
        Vector3 bottom = transform.position + controller.center - Vector3.up * (controller.height / 2f);
        Gizmos.color = controller.isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(bottom, controller.radius);

        // 顯示斜坡方向
        if (hasHint || (Time.time - lastHintTime) <= hintCoyoteTime)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, transform.position + downhillWorld * 1.5f);
        }
    }
}
