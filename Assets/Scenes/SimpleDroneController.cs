using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(AudioSource))]
public class SimpleDroneController : MonoBehaviour
{
    [Header("基本設定")]
    public float moveSpeed = 5f;
    public float liftSpeed = 3f;
    public float rotateSpeed = 100f;

    [Header("起飛設定")]
    public float takeoffHeight = 3f;
    public float takeoffSpeed = 2f;

    [Header("音效設定")]
    public AudioClip hitSound;   // 撞擊音效 (單次)
    public AudioClip goalSound;  // 勝利音效 (單次)
    public AudioClip flySound;   // 飛行引擎音效 (要一直播)

    [Header("UI與特效物件")]
    public GameObject a; // 失敗畫面
    public GameObject b; // 勝利畫面

    [Header("狀態監控")]
    public bool isFlying = false;
    private bool isTakingOff = false;
    private bool isGameOver = false;

    private Rigidbody rb;
    private AudioSource audioSource;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();

        rb.drag = 2f;
        rb.angularDrag = 5f;
        rb.useGravity = true;

        // 剛開始不要有聲音
        audioSource.Stop();
        audioSource.loop = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        if(a != null) a.SetActive(false);
        if(b != null) b.SetActive(false);
    }

    void Update()
    {
        if (isGameOver) return;

        // 起飛
        if (!isFlying && !isTakingOff && Input.GetKeyDown(KeyCode.Space))
        {
            StartCoroutine(AutoTakeoff());
        }

        if (isFlying)
        {
            HandleMovement();
            HandleAltitude();
            HandleRotation();
        }
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    IEnumerator AutoTakeoff()
    {
        isTakingOff = true;
        rb.useGravity = false;

        // --- 音效邏輯修正 ---
        if (flySound != null)
        {
            audioSource.clip = flySound; // 設定目前的 CD 是飛行音效
            audioSource.loop = true;     // 設定為循環播放
            audioSource.Play();          // 開始播放
        }
        else
        {
            Debug.LogWarning("注意：你沒有在 Inspector 指定 Fly Sound 音效檔！");
        }
        // ------------------

        while (transform.position.y < takeoffHeight)
        {
            Vector3 targetPos = new Vector3(transform.position.x, transform.position.y + takeoffSpeed * Time.deltaTime, transform.position.z);
            rb.MovePosition(targetPos);
            yield return null;
        }

        rb.useGravity = true;
        isTakingOff = false;
        isFlying = true;
    }

    void HandleMovement()
    {
        float moveX = Input.GetAxis("Horizontal");
        float moveZ = Input.GetAxis("Vertical");
        Vector3 movement = transform.right * moveX + transform.forward * moveZ;
        rb.AddForce(movement * moveSpeed, ForceMode.Acceleration);
    }

    void HandleAltitude()
    {
        Vector3 hoverForce = Vector3.up * 9.81f * rb.mass;
        rb.AddForce(hoverForce);
        if (Input.GetKey(KeyCode.LeftShift)) rb.AddForce(Vector3.up * liftSpeed, ForceMode.Acceleration);
        else if (Input.GetKey(KeyCode.LeftControl)) rb.AddForce(Vector3.down * liftSpeed, ForceMode.Acceleration);
    }

    void HandleRotation()
    {
        float mouseX = Input.GetAxis("Mouse X");
        transform.Rotate(Vector3.up * mouseX * rotateSpeed * Time.deltaTime);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (isGameOver) return;

        if (collision.gameObject.CompareTag("Rock"))
        {
            Debug.Log("撞到石頭！");
            EndGame(false); 
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isGameOver) return;

        if (other.gameObject.CompareTag("Goal"))
        {
            Debug.Log("抵達終點！");
            EndGame(true); 
        }
    }

    void EndGame(bool isWin)
    {
        isGameOver = true;
        isFlying = false;

        // --- 音效邏輯修正 ---
        // 1. 先把原本正在播的飛行聲音停掉
        audioSource.Stop();
        audioSource.loop = false; // 取消循環，以免不小心又開始循環

        // 2. 播放對應的一次性音效
        if (isWin)
        {
            if (goalSound != null) audioSource.PlayOneShot(goalSound);
            else Debug.LogWarning("沒有設定 Goal Sound");
            
            if (b != null) b.SetActive(true);
        }
        else
        {
            if (hitSound != null) audioSource.PlayOneShot(hitSound);
            else Debug.LogWarning("沒有設定 Hit Sound");

            if (a != null) a.SetActive(true);
        }
        // ------------------

        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true; 

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}