using UnityEngine;
using UnityEngine.InputSystem;

public class CoinDrag : MonoBehaviour
{
    private Vector3 startPos;
    private Quaternion startRot;
    private Vector3 dragWorldStart;      // 드래그 시작 시 월드 기준점
    private Vector3 coinPosAtDragStart;  // 드래그 시작 시 동전 위치
    private Vector2 touchStart;          // 입력 시작 화면 좌표
    private Vector2 prevPos;             // 이전 프레임 화면 좌표 (속도 계산용)
    private float swipeSpeed;            // 픽셀/초 단위 스와이프 속도
    private bool isDragging = false;
    private Rigidbody rb;
    private Camera cam;

    private CoinController1 coinController;
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        cam = Camera.main;
        startPos = transform.position;
        startRot = transform.rotation;

        coinController = GetComponent<CoinController1>();
    }

    void Update()
    {
        if (!TryGetInput(out Vector2 pos, out bool pressed, out bool down, out bool up))
            return;

        // 눌렀을 때: 중력 OFF, 동전을 클릭 위치로 이동
        if (down)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.rotation = startRot;

            // 화면 좌표 → 월드 좌표 변환 (카메라 거리 기준)
            float distFromCam = Vector3.Distance(cam.transform.position, startPos);
            Vector3 clickWorldPos = cam.ScreenToWorldPoint(new Vector3(pos.x, pos.y, distFromCam));

            transform.position = new Vector3(clickWorldPos.x, startPos.y, clickWorldPos.z);
            dragWorldStart = clickWorldPos;
            coinPosAtDragStart = transform.position;
            touchStart = pos;
            prevPos = pos;
            swipeSpeed = 0f;
            isDragging = true;
        }
        // 드래그 중: 시작점 기준 델타만큼 동전 이동
        else if (pressed && isDragging)
        {
            float distFromCam = Vector3.Distance(cam.transform.position, startPos);
            Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(pos.x, pos.y, distFromCam));

            Vector3 delta = worldPos - dragWorldStart;
            transform.position = new Vector3(
                coinPosAtDragStart.x + delta.x,
                startPos.y,
                coinPosAtDragStart.z + delta.z
            );

            swipeSpeed = (pos - prevPos).magnitude / Time.deltaTime;
            prevPos = pos;
        }

        // 뗐을 때: 속도 기준으로 던지기 or 리셋
        if (up && isDragging)
        {
            // 손 떼는 순간 속도도 반영
            float releaseSpeed = (pos - prevPos).magnitude / Time.deltaTime;
            swipeSpeed = Mathf.Max(swipeSpeed, releaseSpeed);

            isDragging = false;
            rb.isKinematic = false;

            if (swipeSpeed > 500f)
                ThrowCoin(pos - touchStart);
            else
                ResetCoin();
        }
    }

    // 터치/마우스 입력 통합 처리
    bool TryGetInput(out Vector2 pos, out bool pressed, out bool down, out bool up)
    {
        pos = Vector2.zero;
        pressed = down = up = false;

        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            bool wasReleased = touch.press.wasReleasedThisFrame;
            bool isPressed = touch.press.isPressed;
            bool wasPressed = touch.press.wasPressedThisFrame;

            if (isPressed || wasReleased || wasPressed)
            {
                pos = touch.position.ReadValue();
                pressed = isPressed;
                down = wasPressed;
                up = wasReleased;
                return true;
            }
        }

        if (Mouse.current != null)
        {
            pressed = Mouse.current.leftButton.isPressed;
            down = Mouse.current.leftButton.wasPressedThisFrame;
            up = Mouse.current.leftButton.wasReleasedThisFrame;

            if (!pressed && !down && !up) return false;

            pos = Mouse.current.position.ReadValue();
            return true;
        }

        return false;
    }

    void ThrowCoin(Vector2 swipe)
    {
        // 물리 후보정 방식 CoinController1
        rb.useGravity = true;

        // 수직 카메라 기준: X→월드X, Y→월드Z, magnitude→위로 던지는 힘
        float upForce = swipe.magnitude * 0.05f;
        rb.AddForce(new Vector3(swipe.x, upForce, swipe.y) * 0.02f, ForceMode.Impulse);

        // 스와이프 방향으로 회전축 결정 (X스와이프→Z축 회전, Y스와이프→X축 회전)
        // 최소 회전 보장: 스와이프가 약해도 minSpin 이상 적용
        float minSpin = 5f;
        float spinStrength = Mathf.Max(swipe.magnitude * 0.01f, minSpin);
        rb.AddTorque(new Vector3(swipe.y, 0f, -swipe.x).normalized * spinStrength, ForceMode.Impulse);

        coinController?.OnThrown();

        // 가짜 물리 방식 CoinController2
        //rb.useGravity = false;
        //rb.isKinematic = true;
        //rb.linearVelocity = Vector3.zero;
        //rb.angularVelocity = Vector3.zero;

        //coinController?.OnThrown(transform.position);
    }

    void ResetCoin()
    {
        // 물리 후보정 방식 CoinController1
        rb.useGravity = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = startPos;
        transform.rotation = startRot;

        coinController?.OnReset();

        // 가짜 물리 방식 CoinController2
        //rb.useGravity = false;
        //rb.isKinematic = true;
        //rb.linearVelocity = Vector3.zero;
        //rb.angularVelocity = Vector3.zero;
        //transform.position = startPos;
        //transform.rotation = startRot;

        //coinController?.OnReset();
    }
}