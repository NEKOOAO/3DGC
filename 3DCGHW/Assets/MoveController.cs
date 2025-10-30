using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float maxSpeed = 4f;        // 最高速度
    public float acceleration = 8f;    // 加速率
    public float deceleration = 10f;   // 減速率
    public float rotationSpeed = 10f;  // 轉向速度(只轉Y)
    public float slopeFactor = 0.4f;       // 斜坡影響係數 (越大越明顯)
    public float maxDownhillBoost = 0.6f;  // 下坡最多 +60%
    public float maxUphillSlow = 0.5f;     // 上坡最多 -50%

    [Header("Jump")]
    public float jumpHeight = 1.6f;        // 跳高(公尺)
    public float groundedStick = -0.02f;   // 貼地小負值，避免 isGrounded 抖動
    public float coyoteTime = 0.08f;       // 離地後容許延遲起跳
    public float jumpBuffer = 0.08f;       // 提前按跳的緩衝
    public float gravity = -20f;           // CHANGED: 建議用負數，往下加速度

    [Header("References")]
    public Animator animator;
    public bool projectVelocityOnGround = true; // NEW: 水平速度是否貼著斜坡

    private CharacterController controller;
    [SerializeField]private Vector3 currentVelocity = Vector3.zero; // 只存平面速度(xz)
    private float verticalVelocity = 0f;            // 垂直速度(y)
    // 狀態/輸入暫存
    [SerializeField] private bool isRunning;
    private float lastGroundedTime = -999f;
    private float lastJumpPressedTime = -999f;
    [SerializeField] private bool isground;
    [SerializeField] private float speedScale = 1f; // NEW: 斜坡速度倍率

    // NEW: 地面偵測暫存
    private RaycastHit groundHit;
    private float slopeAngle;
    private Vector3 downhillDir;
    private bool hasGround;
    public float groundProbeExtra = 0.35f;    // 掃描距離：stepOffset + 這個

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (animator) animator.applyRootMotion = false; // 由程式控制位移
    }

    void Update()
    {
        isground = controller.isGrounded;

        // === 0) 探測地面/斜坡 ===
        bool hasGround = ProbeGroundCapsule(out RaycastHit groundHit, out float slopeAngle, out Vector3 downhillDir);

        // === 1) 讀取輸入（以角色自身 rotation 當座標系） ===
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 inputLocal = new Vector3(h, 0f, v);
        inputLocal = Vector3.ClampMagnitude(inputLocal, 1f);

        // 用角色自身 forward/right 算世界方向（不靠攝影機）
        Vector3 moveDir = inputLocal;


        // 跳躍鍵
        if (Input.GetKeyDown(KeyCode.Space))
            lastJumpPressedTime = Time.time;


        // === 2) 斜坡加/減速倍率 ===
        
        if (hasGround && moveDir.sqrMagnitude > 1e-6f && slopeAngle <= controller.slopeLimit + 0.5f)
        {
            Vector3 moveOnPlane = Vector3.ProjectOnPlane(moveDir, groundHit.normal).normalized;
            float sign = Mathf.Sign(Vector3.Dot(moveOnPlane, downhillDir));
            float sinA = Mathf.Sin(slopeAngle * Mathf.Deg2Rad);
            print(moveOnPlane);
            print(slopeAngle);
            speedScale = 1f + slopeFactor * sinA * sign;
            float minScale = 1f - maxUphillSlow;
            float maxScale = 1f + maxDownhillBoost;
            speedScale = Mathf.Clamp(speedScale, minScale, maxScale);
        }

        Vector3 targetVelocity = moveDir * maxSpeed * speedScale;

        // 可選：把水平速度投影到地面（更貼著斜坡走）
        if (hasGround && projectVelocityOnGround &&false)
            targetVelocity = Vector3.ProjectOnPlane(targetVelocity, groundHit.normal);

        // === 3) 線性加速 / 減速（平面） ===
        if (moveDir.sqrMagnitude > 1e-6f)
            currentVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity, acceleration * Time.deltaTime);
        else
            currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, deceleration * Time.deltaTime);

        // === 4) 只在 Y 軸轉向 + 偵測是否正在旋轉 ===
        bool isTurning = false;
        Vector3 faceDir = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        if (faceDir.sqrMagnitude > 1e-6f)
        {
            float targetY = Mathf.Atan2(faceDir.x, faceDir.z) * Mathf.Rad2Deg;
            float currentY = transform.eulerAngles.y;
            float deltaY = Mathf.DeltaAngle(currentY, targetY);
            float angVel = Mathf.Abs(deltaY) / Mathf.Max(Time.deltaTime, 1e-6f);
            isTurning = angVel > 45f;

            Quaternion targetRot = Quaternion.Euler(0f, targetY, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        // === 5) 垂直速度（重力） + 跳躍 ===
        if (controller.isGrounded) lastGroundedTime = Time.time;

        bool canJump = (Time.time - lastGroundedTime) <= coyoteTime
                    && (Time.time - lastJumpPressedTime) <= jumpBuffer;

        if (canJump)
        {
            verticalVelocity = Mathf.Sqrt(-2f * Physics.gravity.y * Mathf.Max(0.01f, jumpHeight));
            lastJumpPressedTime = -999f; // 消耗本次緩衝
        }

        // CHANGED: 用 gravity (建議為負值) 疊加；或用 Physics.gravity.y
        verticalVelocity += gravity * Time.deltaTime;

        if (controller.isGrounded && verticalVelocity < 0f )
            verticalVelocity = groundedStick;

        // === 6) 實際移動 ===
        Vector3 move = new Vector3(currentVelocity.x, verticalVelocity, currentVelocity.z);
        GroundSnap(ref move, hasGround, groundHit);
        controller.Move(move * Time.deltaTime);

        // === 7) 動畫控制 ===
        float planarSpeed = new Vector2(currentVelocity.x, currentVelocity.z).magnitude;
        isRunning = (planarSpeed > 0.1f) || isTurning;
        if (animator) animator.SetBool("running", isRunning);
    }

    [SerializeField] LayerMask groundMask = ~0;

    bool ProbeGround(out RaycastHit hit, out float slopeAngle, out Vector3 downhillDir)
    {
        // 從 CharacterController 腳邊往下做 SphereCast，比 Raycast 穩
        Vector3 feet = transform.position + controller.center
                     + Vector3.down * (controller.height * 0.5f - controller.radius - 0.01f)
                     + Vector3.up * 0.05f;

        if (Physics.SphereCast(feet, controller.radius * 0.95f, Vector3.down,
                               out hit, 0.3f, groundMask, QueryTriggerInteraction.Ignore))
        {
            slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
            Vector3 downProj = Vector3.ProjectOnPlane(Vector3.down, hit.normal);
            downhillDir = downProj.sqrMagnitude > 1e-6f ? downProj.normalized : Vector3.zero;
            return true;
        }
        slopeAngle = 0f;
        downhillDir = Vector3.zero;
        return false;
    }
    bool ProbeGroundCapsule(out RaycastHit hit, out float slope, out Vector3 downhill)
    {
        // 1) CapsuleCast（主招）
        Vector3 center = transform.position + controller.center;
        float hh = controller.height * 0.5f - controller.radius;
        Vector3 top = center + Vector3.up * hh;
        Vector3 bottom = center - Vector3.up * hh;

        float castDist = controller.stepOffset + groundProbeExtra; // 比 stepOffset 多一點
        float r = controller.radius * 0.95f;

        if (Physics.CapsuleCast(top + Vector3.up * 0.05f, bottom + Vector3.up * 0.05f,
                                r, Vector3.down, out hit, castDist, groundMask, QueryTriggerInteraction.Ignore))
        {
            slope = Vector3.Angle(hit.normal, Vector3.up);
            Vector3 downProj = Vector3.ProjectOnPlane(Vector3.down, hit.normal);
            downhill = downProj.sqrMagnitude > 1e-6f ? downProj.normalized : Vector3.zero;
            return true;
        }

        // 2) 多點 Ray 補強（中心 + 四角）
        bool any = false;
        RaycastHit best = default;
        float bestY = float.NegativeInfinity;

        Vector3 footPlane = bottom + Vector3.up * 0.05f;
        Vector3[] offs = {
        Vector3.zero,
        Vector3.forward * (r*0.8f),
        -Vector3.forward * (r*0.8f),
        Vector3.right * (r*0.8f),
        -Vector3.right * (r*0.8f),
    };
        foreach (var o in offs)
        {
            if (Physics.Raycast(footPlane + o, Vector3.down, out RaycastHit h, castDist + 0.2f, groundMask, QueryTriggerInteraction.Ignore))
            {
                any = true;
                if (h.point.y > bestY) { bestY = h.point.y; best = h; }
            }
        }

        if (any)
        {
            hit = best;
            slope = Vector3.Angle(hit.normal, Vector3.up);
            Vector3 downProj = Vector3.ProjectOnPlane(Vector3.down, hit.normal);
            downhill = downProj.sqrMagnitude > 1e-6f ? downProj.normalized : Vector3.zero;
            return true;
        }

        hit = default; slope = 0f; downhill = Vector3.zero; return false;
    }



    void GroundSnap(ref Vector3 move, bool hasGround, RaycastHit gh)
    {
        if (!hasGround) return;
        // 只在往下或速度很小時吸附；避免干擾真正的跳躍
        if (verticalVelocity <= 0.5f)
        {
            // 沿地面法線的輕微壓力
            float snap = 4f * Time.deltaTime;  // 可調 2~6
            move += (-gh.normal) * snap;       // 輕壓向地面
        }
    }
    void OnDrawGizmos()
    {
        if (!controller) controller = GetComponent<CharacterController>();
        Vector3 bottom = transform.position + controller.center - Vector3.up * (controller.height / 2f);
        Gizmos.color = controller.isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(bottom, controller.radius);
    }
}
