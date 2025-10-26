using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float maxSpeed = 4f;        // 最高速度
    public float acceleration = 8f;    // 加速率
    public float deceleration = 10f;   // 減速率
    public float rotationSpeed = 10f;  // 轉向速度(只轉Y)

    [Header("Jump")]
    public float jumpHeight = 1.6f;      // 跳高(公尺)
    public float groundedStick = -0.02f;    // 貼地小負值，避免isGrounded抖動
    public float coyoteTime = 0.08f;     // 離地後容許延遲起跳
    public float jumpBuffer = 0.08f;     // 提前按跳的緩衝
    public float gravity = 5f;

    [Header("References")]
    public Animator animator;

    private CharacterController controller;
    private Vector3 currentVelocity = Vector3.zero; // 只存平面速度(xz)
    private float verticalVelocity = 0f;            // 垂直速度(y)

    // 狀態/輸入暫存
    [SerializeField] private bool isRunning;
    private float lastGroundedTime = -999f;
    private float lastJumpPressedTime = -999f;
    [SerializeField] private bool isground;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (animator) animator.applyRootMotion = false; // 由程式控制位移
    }

    void Update()
    {
        isground = controller.isGrounded;
        // === 1) 讀取輸入（舊 Input） ===
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 input = new Vector3(h, 0f, v);
        input = Vector3.ClampMagnitude(input, 1f);

        // 跳躍鍵
        if (Input.GetKeyDown(KeyCode.Space))
            lastJumpPressedTime = Time.time;

        // === 2) 線性加速 / 減速（平面） ===
        Vector3 targetVelocity = input * maxSpeed;

        if (input.magnitude > 0.01f)
            currentVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity, acceleration * Time.deltaTime);
        else
            currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, deceleration * Time.deltaTime);

        // === 3) 只在 Y 軸轉向 + 偵測是否正在旋轉 ===
        bool isTurning = false;
        Vector3 faceDir = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        if (faceDir.sqrMagnitude > 0.0001f)
        {
            float targetY = Mathf.Atan2(faceDir.x, faceDir.z) * Mathf.Rad2Deg;
            float currentY = transform.eulerAngles.y;
            float deltaY = Mathf.DeltaAngle(currentY, targetY);               // [-180,180]
            float angVel = Mathf.Abs(deltaY) / Mathf.Max(Time.deltaTime, 1e-6f); // 度/秒
            isTurning = angVel > 45f; // 門檻可調 30~90

            Quaternion targetRot = Quaternion.Euler(0f, targetY, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        // === 4) 垂直速度（用 Unity 預設重力） + 跳躍 ===
        if (controller.isGrounded) lastGroundedTime = Time.time;

        bool canJump = (Time.time - lastGroundedTime) <= coyoteTime
                    && (Time.time - lastJumpPressedTime) <= jumpBuffer;

        if (canJump)
        {
            // v0 = sqrt(2 g h)
            verticalVelocity = Mathf.Sqrt(-2f * Physics.gravity.y * Mathf.Max(0.01f, jumpHeight));
            lastJumpPressedTime = -999f; // 消耗本次緩衝
        }

        verticalVelocity += (gravity) * Time.deltaTime;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = groundedStick;

        // === 5) 實際移動 ===
        Vector3 move = new Vector3(currentVelocity.x, verticalVelocity, currentVelocity.z);
        controller.Move(move * Time.deltaTime);

        // === 6) 動畫控制 ===
        float planarSpeed = new Vector2(currentVelocity.x, currentVelocity.z).magnitude;
        isRunning = (planarSpeed > 0.1f) || isTurning;   // 速度或在旋轉都算跑
        if (animator) animator.SetBool("running", isRunning);
    }
    void OnDrawGizmos()
    {
        if (!controller) controller = GetComponent<CharacterController>();
        Vector3 bottom = transform.position + controller.center - Vector3.up * (controller.height / 2f);
        Gizmos.color = controller.isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(bottom, controller.radius);
    }

}
