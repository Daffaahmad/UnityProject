using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Animator))]
public class PlayerCombatController : MonoBehaviour
{
    [Header("Referensi")]
    public Transform opponent;
    public Transform camTransform;

    [Header("Kontrol Keyboard")]
    public KeyCode forwardKey = KeyCode.W;
    public KeyCode backKey = KeyCode.S;
    public KeyCode leftKey = KeyCode.A;
    public KeyCode rightKey = KeyCode.D;
    public KeyCode attackKey = KeyCode.F;
    public KeyCode blockKey = KeyCode.G;
    public KeyCode dodgeKey = KeyCode.LeftShift;

    [Header("Status")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public float maxStamina = 100f;
    public float currentStamina = 100f;
    public float staminaRegenRate = 18f;

    [Header("Pergerakan & Combat")]
    public float moveSpeed = 7f;
    public float dodgeSpeed = 12f;
    public float dodgeDuration = 0.28f;
    public float dodgeStaminaCost = 25f;
    public float attackRange = 2.1f;
    public float attackDamage = 20f;
    public float attackStaminaCost = 15f;
    public float attackCooldown = 0.5f;

    [Header("Audio & Efek")]
    public AudioSource audioSource;
    public AudioClip sfxSwing;
    public AudioClip sfxHit;
    public AudioClip sfxBlock;
    public AudioClip sfxKO;
    public GameObject sparkEffectPrefab;
    public GameObject bloodEffectPrefab;

    private Rigidbody rb;
    private Animator anim;

    private bool isBlocking;
    private bool isDodging;
    private bool isDead;
    private float dodgeTimer;
    private float attackTimer;
    private Vector3 dodgeDir;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (isDead) return;

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (isDodging)
        {
            dodgeTimer -= Time.deltaTime;
            if (dodgeTimer <= 0f) isDodging = false;
            return;
        }

        isBlocking = Input.GetKey(blockKey) && currentStamina > 0f;
        anim.SetBool("isBlocking", isBlocking);

        if (!isBlocking && attackTimer <= 0f)
        {
            currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenRate * Time.deltaTime);
        }

        if (Input.GetKeyDown(attackKey) && attackTimer <= 0f && !isBlocking && currentStamina >= attackStaminaCost)
        {
            currentStamina -= attackStaminaCost;
            attackTimer = attackCooldown;
            anim.SetTrigger("Attack");
            if (audioSource && sfxSwing) audioSource.PlayOneShot(sfxSwing);
            FaceOpponentInstant();
            Invoke(nameof(PerformHitCheck), 0.18f);
        }

        if (Input.GetKeyDown(dodgeKey) && !isBlocking && currentStamina >= dodgeStaminaCost)
        {
            currentStamina -= dodgeStaminaCost;
            isDodging = true;
            dodgeTimer = dodgeDuration;
            dodgeDir = GetMoveDirection();
            if (dodgeDir == Vector3.zero) dodgeDir = transform.forward;
            transform.rotation = Quaternion.LookRotation(dodgeDir);
            anim.SetTrigger("Dodge");
        }
    }

    void FixedUpdate()
    {
        if (isDead)
        {
            rb.velocity = new Vector3(0f, rb.velocity.y, 0f);
            return;
        }

        if (isDodging)
        {
            rb.velocity = new Vector3(dodgeDir.x * dodgeSpeed, rb.velocity.y, dodgeDir.z * dodgeSpeed);
            anim.SetBool("isRunning", false);
            return;
        }

        Vector3 moveDir = GetMoveDirection();

        if (!isBlocking && attackTimer <= 0.2f && moveDir.sqrMagnitude > 0.01f)
        {
            rb.velocity = new Vector3(moveDir.x * moveSpeed, rb.velocity.y, moveDir.z * moveSpeed);
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 12f * Time.fixedDeltaTime);
            anim.SetBool("isRunning", true);
        }
        else
        {
            rb.velocity = new Vector3(0f, rb.velocity.y, 0f);
            anim.SetBool("isRunning", false);

            if (opponent != null && (isBlocking || moveDir.sqrMagnitude <= 0.01f))
            {
                Vector3 toOpp = opponent.position - transform.position;
                toOpp.y = 0f;
                if (toOpp.sqrMagnitude > 0.01f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(toOpp);
                    transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 10f * Time.fixedDeltaTime);
                }
            }
        }
    }

    Vector3 GetMoveDirection()
    {
        float h = 0f;
        float v = 0f;
        if (Input.GetKey(leftKey)) h -= 1f;
        if (Input.GetKey(rightKey)) h += 1f;
        if (Input.GetKey(backKey)) v -= 1f;
        if (Input.GetKey(forwardKey)) v += 1f;

        if (camTransform != null)
        {
            Vector3 fwd = camTransform.forward;
            Vector3 right = camTransform.right;
            fwd.y = 0f;
            right.y = 0f;
            fwd.Normalize();
            right.Normalize();
            return (fwd * v + right * h).normalized;
        }

        return new Vector3(h, 0f, v).normalized;
    }

    void FaceOpponentInstant()
    {
        if (opponent == null) return;
        Vector3 toOpp = opponent.position - transform.position;
        toOpp.y = 0f;
        if (toOpp.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(toOpp);
    }

    void PerformHitCheck()
    {
        if (isDead || opponent == null) return;

        float dist = Vector3.Distance(transform.position, opponent.position);
        if (dist <= attackRange)
        {
            Vector3 dirToOpp = (opponent.position - transform.position).normalized;
            float dot = Vector3.Dot(transform.forward, dirToOpp);
            if (dot > 0.1f)
            {
                PlayerCombatController oppCombat = opponent.GetComponent<PlayerCombatController>();
                if (oppCombat != null)
                {
                    oppCombat.TakeDamage(attackDamage);
                }
            }
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead || isDodging) return;

        if (isBlocking)
        {
            if (audioSource && sfxBlock) audioSource.PlayOneShot(sfxBlock);
            SpawnEffect(sparkEffectPrefab);
            float chipDamage = amount * 0.25f;
            currentHealth = Mathf.Max(0f, currentHealth - chipDamage);
            currentStamina = Mathf.Max(0f, currentStamina - 15f);
        }
        else
        {
            if (audioSource && sfxHit) audioSource.PlayOneShot(sfxHit);
            SpawnEffect(bloodEffectPrefab);
            StartCoroutine(Hitstop(0.05f));
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            anim.SetTrigger("Hit");
        }

        if (currentHealth <= 0f)
        {
            isDead = true;
            if (audioSource && sfxKO) audioSource.PlayOneShot(sfxKO);
            anim.SetBool("isDead", true);
            rb.velocity = Vector3.zero;
        }
    }

    void SpawnEffect(GameObject prefab)
    {
        if (prefab != null)
        {
            GameObject fx = Instantiate(prefab, transform.position + Vector3.up * 1.1f, Quaternion.identity);
            Destroy(fx, 1f);
        }
    }

    IEnumerator Hitstop(float duration)
    {
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = 1f;
    }

    public bool IsDead() => isDead;
}