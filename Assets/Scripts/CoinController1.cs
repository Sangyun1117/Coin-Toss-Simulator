using UnityEngine;

public class CoinController1 : MonoBehaviour
{
    [Header("확률 설정")]
    [Range(0f, 1f)]
    public float headBias = 0.5f; // 0=완전 뒷면, 0.5=50:50, 1=완전 앞면

    [Header("경계 설정")]
    public float boundaryMargin = 100f; // 화면 경계 마진 (픽셀)

    [Header("착지 보정")]
    public float correctionSpeed = 5f;  // 클수록 빠르게 보정

    private Rigidbody rb;
    private Camera cam;
    private bool isThrown = false;
    private bool isHeads = false;
    private bool hasBouncedOnce = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        cam = Camera.main;
    }

    public void OnThrown()
    {
        isHeads = Random.value < headBias;
        isThrown = true;
        hasBouncedOnce = false;
        Debug.Log($"결과: {(isHeads ? "앞면" : "뒷면")}");
    }

    public void OnReset()
    {
        isThrown = false;
        hasBouncedOnce = false;
        rb.angularVelocity = Vector3.zero;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!isThrown || !collision.gameObject.CompareTag("Ground")) return;

        hasBouncedOnce = true;

        // transform.forward가 앞면 법선
        // 앞면이 위면 dot > 0, 뒷면이 위면 dot < 0
        float dot = Vector3.Dot(transform.forward, Vector3.up);
        bool wrongSide = isHeads ? dot < 0 : dot > 0;

        if (wrongSide)
        {
            // 잘못된 면이면 토크로 뒤집기
            Vector3 targetDir = isHeads ? Vector3.up : Vector3.down;
            Vector3 flipAxis = Vector3.Cross(transform.forward, targetDir).normalized;
            rb.AddTorque(flipAxis * 8f, ForceMode.Impulse);
        }
    }

    void FixedUpdate()
    {
        if (!isThrown) return;

        ApplyBoundaryBounce();

        // 내려오는 중이거나 한 번이라도 바닥에 닿은 이후 보정
        if (rb.linearVelocity.y < -0.5f || hasBouncedOnce)
            ApplyLandingCorrection();
    }

    void ApplyLandingCorrection()
    {
        // transform.forward를 목표 방향으로 Slerp
        //Vector3 targetDir = isHeads ? Vector3.up : Vector3.down;
        //Quaternion targetRot = Quaternion.FromToRotation(transform.forward, targetDir) * transform.rotation;
        //transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.fixedDeltaTime * correctionSpeed);

        //// 안정화되면서 angularVelocity도 감소
        //rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, Vector3.zero, Time.fixedDeltaTime * correctionSpeed);

        // 목표 방향 설정 (앞면이면 위, 뒷면이면 아래)
        Vector3 targetDir = isHeads ? Vector3.up : Vector3.down;


        // 지면에 가까울 때만 강하게 보정
        float distanceToGround = transform.position.y;

        if (distanceToGround < 0.5f || hasBouncedOnce)
        {
            // 바닥에 거의 닿았을 때만 각도 보정 실행
            Quaternion targetRot = Quaternion.FromToRotation(transform.forward, targetDir) * transform.rotation;
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.fixedDeltaTime * correctionSpeed);

            // 안정화를 위해 바닥에 닿은 후에만 회전 속도를 서서히 줄임
            if (hasBouncedOnce)
            {
                rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, Vector3.zero, Time.fixedDeltaTime * correctionSpeed);
            }
        }
    }

    void ApplyBoundaryBounce()
    {
        Vector3 screenPos = cam.WorldToScreenPoint(transform.position);
        Vector3 vel = rb.linearVelocity;

        if (screenPos.x < boundaryMargin || screenPos.x > Screen.width - boundaryMargin)
            rb.linearVelocity = new Vector3(-vel.x, vel.y, vel.z);

        if (screenPos.y < boundaryMargin || screenPos.y > Screen.height - boundaryMargin)
            rb.linearVelocity = new Vector3(vel.x, vel.y, -vel.z);
    }
}