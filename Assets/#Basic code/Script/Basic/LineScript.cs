using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.Playables;
using System.Collections;

public class LineScript : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float gravity = 15f;
    [SerializeField] private GameObject bodyObject;
    [SerializeField] private PlayableDirector[] startTimelines;
    [SerializeField] private KeyCode[] turnKeys = new KeyCode[] { KeyCode.Space, KeyCode.Mouse0 };
    public UnityEvent onTurnInput;

    [Header("Osu Auto-Turn")]
    [SerializeField] private HitTimingPositionConfig positionConfig;
    [SerializeField] private bool useAutoTurn = true;

    [Header("Trigger Auto-Turn")]
    [SerializeField] private bool useTriggerAutoTurn = true;
    [SerializeField] private string triggerTag = "TurnTrigger";

    public bool UseAutoTurn
    {
        get => useAutoTurn;
        set => useAutoTurn = value;
    }

    private float gameStartTime;
    private int autoTurnIndex;

    private enum State { Idle, Moving, Falling }
    private State currentState = State.Idle;
    private Vector3 moveDirection = Vector3.right;
    private Vector3 lastTurnPosition;
    private Transform body;
    private Transform bodiesParent;
    private float verticalVelocity;
    private bool previousFrameGrounded;

    private void Start()
    {
        bodiesParent = new GameObject("Bodies").transform;
        previousFrameGrounded = IsGrounded();

        if (UseAutoTurn && positionConfig == null)
            Debug.LogWarning("自动转向已启用但未设置 positionConfig。");
        else if (UseAutoTurn && positionConfig.times.Count == 0)
            Debug.LogWarning("positionConfig 中没有时间点数据。");

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }
        else
        {
            rb.isKinematic = true;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        if (currentState == State.Idle || !UseAutoTurn)
        {
            foreach (KeyCode key in turnKeys)
            {
                if (Input.GetKeyDown(key))
                {
                    TurnCommand();
                    break;
                }
            }
        }

        switch (currentState)
        {
            case State.Moving: UpdateMoving(); break;
            case State.Falling: UpdateFalling(); break;
        }

        bool grounded = IsGrounded();
        if (previousFrameGrounded != grounded)
        {
            previousFrameGrounded = grounded;
            if (grounded)
                CreateBody();
            else
            {
                if (body != null)
                {
                    body.localScale -= Vector3.forward * 1f;
                    body.Translate(Vector3.back * 0.5f, Space.Self);
                    body = null;
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!useTriggerAutoTurn) return;
        if (string.IsNullOrEmpty(triggerTag) || other.CompareTag(triggerTag))
        {
            TurnCommand();
        }
    }

    public void TurnCommand()
    {
        if (currentState == State.Falling) return;

        StartCoroutine(PunchScale());

        if (currentState == State.Idle)
        {
            moveDirection = Vector3.right;
            StartMoving();
        }
        else if (currentState == State.Moving)
        {
            moveDirection = (moveDirection == Vector3.right) ? Vector3.forward : Vector3.right;
            Turn();
        }
    }

    private IEnumerator PunchScale()
    {
        float duration = 0.15f;
        float t = 0f;
        Vector3 baseScale = Vector3.one;
        while (t < duration)
        {
            t += Time.deltaTime;
            float s = 1f + Mathf.Sin(t / duration * Mathf.PI * 2f) * 0.1f;
            transform.localScale = baseScale * s;
            yield return null;
        }
        transform.localScale = baseScale;
    }

    private void StartMoving()
    {
        currentState = State.Moving;
        lastTurnPosition = transform.position;
        CreateBody();

        if (startTimelines != null)
        {
            foreach (var director in startTimelines)
                if (director != null) director.Play();
        }

        if (UseAutoTurn && positionConfig != null)
        {
            gameStartTime = Time.time;
            autoTurnIndex = 0;
        }
    }

    private void Turn()
    {
        CreateBody();
    }

    private void UpdateMoving()
    {
        if (UseAutoTurn && positionConfig != null && autoTurnIndex < positionConfig.times.Count)
        {
            float elapsedMs = (Time.time - gameStartTime) * 1000f;
            if (elapsedMs >= positionConfig.times[autoTurnIndex])
            {
                if (currentState == State.Moving)
                {
                    Vector3 targetPos = positionConfig.positions[autoTurnIndex];
                    transform.position = targetPos;
                    lastTurnPosition = targetPos;

                    TurnCommand();          // 生成尾巴（使用 bodyObject 预制体）
                    SpawnAutoTurnMarker();  // 额外生成一个 bodyObject 预制体，位置不变
                }
                autoTurnIndex++;
            }
        }

        transform.position += moveDirection * moveSpeed * Time.deltaTime;

        if (body != null)
        {
            body.position = Vector3.Lerp(lastTurnPosition, transform.position, 0.5f);
            body.localScale = new Vector3(
                body.localScale.x,
                body.localScale.y,
                Vector3.Distance(lastTurnPosition, transform.position)
            );
        }

        if (!IsGrounded())
            EnterFalling();
    }

    private bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, 0.55f);
    }

    private void EnterFalling()
    {
        currentState = State.Falling;
        verticalVelocity = 0f;
    }

    private void UpdateFalling()
    {
        Vector3 horizontalMove = moveDirection * moveSpeed * Time.deltaTime;
        verticalVelocity -= gravity * Time.deltaTime;
        transform.position += horizontalMove + Vector3.up * verticalVelocity * Time.deltaTime;

        if (IsGrounded())
        {
            RaycastHit hit;
            if (Physics.Raycast(transform.position, Vector3.down, out hit, 1f))
            {
                Vector3 pos = transform.position;
                pos.y = hit.point.y + 0.5f;
                transform.position = pos;
            }
            currentState = State.Moving;
            lastTurnPosition = transform.position;
            CreateBody();
        }
    }

    private void CreateBody()
    {
        if (body != null && (1f / 2f) < Vector3.Distance(lastTurnPosition, transform.position))
        {
            body.localScale += Vector3.forward * 0.5f;
            body.Translate(Vector3.forward * 0.25f, Space.Self);
        }

        GameObject newBody;
        if (bodyObject)
            newBody = Instantiate(bodyObject, transform.position, Quaternion.identity, bodiesParent);
        else
        {
            newBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
            newBody.transform.SetParent(bodiesParent);
        }

        Collider col = newBody.GetComponent<Collider>();
        if (col) Destroy(col);

        newBody.transform.rotation = Quaternion.LookRotation(moveDirection, Vector3.up);

        body = newBody.transform;
        body.position = transform.position;
        body.localScale = new Vector3(1f, 1f, 0.001f);
        lastTurnPosition = transform.position;
    }

    // ===== 自动转向额外生成一个 bodyObject 预制体，位置不偏移 =====
    private void SpawnAutoTurnMarker()
    {
        if (bodyObject == null) return;

        GameObject marker = Instantiate(bodyObject, transform.position, Quaternion.identity);

        Collider col = marker.GetComponent<Collider>();
        if (col != null) Destroy(col);
    }
}