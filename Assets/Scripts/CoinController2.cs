using UnityEngine;

public class CoinController2 : MonoBehaviour
{
    [Header("확률 설정")]
    [Range(0f, 1f)]
    public float headBias = 1f;

    [Header("포물선 설정")]
    public float flightTime = 1.2f;    // 체공 시간
    public float arcHeight = 3f;       // 포물선 최고 높이

    [Header("회전 설정")]
    public float spinSpeed = 1080f;    // 공중 최대 회전 속도 (도/초)
    public float spinSlowDistance = 0.3f; // 착지 몇 초 전부터 회전 감속 시작

    private bool isThrown = false;
    private bool isHeads = false;

    private Vector3 startPos;
    private Vector3 landPos;
    private float elapsedTime = 0f;

    // 앞면일 때 최종 rotation, 뒷면일 때 최종 rotation
    private Quaternion headsRotation;
    private Quaternion tailsRotation;

    void Start()
    {
        // 앞면: transform.up이 위를 향함
        headsRotation = Quaternion.Euler(-90f, 180f, 0f);
        // 뒷면: transform.up이 아래를 향함 (X축 180도 회전)
        tailsRotation = Quaternion.Euler(90f, 180f, 0f);
    }

    public void OnThrown(Vector3 origin)
    {
        isHeads = Random.value < headBias;
        Debug.Log($"결과: {(isHeads ? "앞면" : "뒷면")}");

        startPos = origin;

        // 착지 위치: 시작점 근처 랜덤 (필요에 따라 조정)
        Vector3 randomOffset = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
        landPos = origin + randomOffset;
        landPos.y = origin.y; // 착지 높이는 시작 높이와 동일

        elapsedTime = 0f;
        isThrown = true;
    }

    public void OnReset()
    {
        isThrown = false;
        elapsedTime = 0f;
        transform.position = startPos;
    }

    void Update()
    {
        if (!isThrown) return;

        elapsedTime += Time.deltaTime;
        float t = Mathf.Clamp01(elapsedTime / flightTime);

        MoveArc(t);
        ApplySpin(t);

        // 착지 완료
        if (t >= 1f)
        {
            isThrown = false;
            transform.position = landPos;
            transform.rotation = isHeads ? headsRotation : tailsRotation;

            Debug.Log($"착지 완료! 결과: {(isHeads ? "앞면" : "뒷면")}");
        }
    }

    void MoveArc(float t)
    {
        // X, Z: 시작 → 착지점 선형 보간
        Vector3 flatPos = Vector3.Lerp(startPos, landPos, t);

        // Y: 포물선 (t=0 → 0, t=0.5 → 최고점, t=1 → 0)
        float arc = arcHeight * 4f * t * (1f - t);
        flatPos.y = Mathf.Lerp(startPos.y, landPos.y, t) + arc;

        transform.position = flatPos;
    }

    void ApplySpin(float t)
    {
        // 착지 가까워질수록 회전 감속
        // spinSlowDistance: 예) 0.3이면 t=0.7 이후부터 감속
        float slowStart = 1f - spinSlowDistance;
        float speedMultiplier = t < slowStart
            ? 1f
            : 1f - Mathf.InverseLerp(slowStart, 1f, t); // 1 → 0으로 감속

        //회전 방향
        float currentSpin = spinSpeed * speedMultiplier * Time.deltaTime * (-1f);

        transform.Rotate(currentSpin, 0f, 0f, Space.Self);
    }
}