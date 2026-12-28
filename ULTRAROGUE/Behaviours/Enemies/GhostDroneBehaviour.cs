using System.Collections;
using System.Collections.Generic;
using System.Text;
using ULTRAKILL.Cheats;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;


public class GhostDroneBehaviour : MonoBehaviour
{
    // Token: 0x060024F2 RID: 9458 RVA: 0x00121838 File Offset: 0x0011FA38
    private void Start()
    {
        this.avoidanceMask = LayerMaskDefaults.Get(LMD.Environment);
        this.aggroLight = base.GetComponentInChildren<Light>();
        this.aud = base.GetComponent<AudioSource>();
        this.startLightColor = this.aggroLight.color;
        this.startLightIntensity = this.aggroLight.intensity;
        this.pt = MonoSingleton<PlayerTracker>.Instance;
        this.animator = base.GetComponent<Animator>();
        this.originalPos = base.transform.position;
        this.crt = base.StartCoroutine(this.Fly());
        this.variableAttackSpeed = this.attackSpeed + Random.Range(-this.attackSpeed / 2f, this.attackSpeed / 2f);
    }

    // Token: 0x060024F3 RID: 9459 RVA: 0x001218FC File Offset: 0x0011FAFC
    private void Update()
    {
        if (BlindEnemies.Blind) return;
        this.TryFindPlayer();
        if ((this.lastIdleSound > Random.Range(3f, 7f) && this.isAttacking) || this.lastIdleSound > Random.Range(8f, 12f))
        {
            if (!this.aud.isPlaying)
            {
                this.aud.clip = this.idleSounds[Random.Range(0, this.idleSounds.Length)];
                this.aud.SetPitch(Random.Range(0.9f, 1.1f));
                this.aud.Play(true);
            }
            this.lastIdleSound = 0f;
        }
    }

    // Token: 0x060024F5 RID: 9461 RVA: 0x00121B28 File Offset: 0x0011FD28
    private void TryFindPlayer()
    {
        if (BlindEnemies.Blind) return;
        if (firing) return;
        if (!this.isAttacking)
        {
            Vector3 position = this.pt.GetTarget().position;
            Vector3 normalized = (position - base.transform.position).normalized;
            float num = Vector3.Angle(base.transform.forward, normalized);
            float num2 = Vector3.Distance(position, base.transform.position);
            if (this.alwaysAggro || (num2 <= this.detectionDistance && num < this.detectionAngle))
            {
                if (this.crt != null)
                {
                    base.StopCoroutine(this.crt);
                }
                this.aud.clip = this.spottedSound;
                this.aud.SetPitch(Random.Range(0.9f, 1.1f));
                this.aud.Play(true);
                base.transform.rotation = Quaternion.LookRotation(normalized);
                this.isAttacking = true;
                this.crt = base.StartCoroutine(this.Attack());
            }
        }
    }

    // Token: 0x060024F6 RID: 9462 RVA: 0x00121C3C File Offset: 0x0011FE3C
    public void KillGhost()
    {
        GameObject gameObject = Object.Instantiate<GameObject>(this.deathExplosion, base.transform.position, base.transform.rotation);
        gameObject.transform.localScale = Vector3.one * 0.1f;
        gameObject.GetComponent<AudioSource>().volume = 0.1f;
        gameObject.transform.GetChild(0).GetComponent<AudioSource>().volume = 0.1f;
        this.ghostDeathSound.PlayClipAtPoint(this.audioGroup, base.transform.position, 128, 1f, 1f, Random.Range(0.8f, 1.1f), AudioRolloffMode.Linear, 1f, 100f);
        Object.Destroy(base.gameObject);
    }

    float timeUntilNextAttack = 3f;

    // Token: 0x060024F7 RID: 9463 RVA: 0x00121CFF File Offset: 0x0011FEFF
    private IEnumerator Attack()
    {
        this.aggroLight.color = Color.red;
        this.aggroLight.intensity = this.startLightIntensity * 2f;
        this.animator.speed = 4f * (this.variableAttackSpeed / this.attackSpeed);
        yield return null; 

        while (!BlindEnemies.Blind && (this.alwaysAggro || Vector3.Distance(this.pt.GetTarget().position, base.transform.position) < 30f))
        {
            Vector3 position = base.transform.position;
            Vector3 position2 = this.pt.GetTarget().position;
            Quaternion rotation = base.transform.rotation;
            Quaternion b = Quaternion.LookRotation((position2 - position).normalized);
            float num = this.variableAttackSpeed * Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, num * 4f);
            base.transform.rotation = Quaternion.Slerp(rotation, b, t);
            base.transform.position = Vector3.MoveTowards(base.transform.position, position2, num);
            timeUntilNextAttack -= Time.deltaTime;
            if (timeUntilNextAttack <= 0f)
            {
                StopCoroutine(crt);
                crt = StartCoroutine(fireProjectile());
                timeUntilNextAttack = Random.Range(3, 5.6f);
                yield break;
            }
            yield return null;
        }
        this.aud.clip = this.lostSound;
        this.aud.SetPitch(Random.Range(0.9f, 1.1f));
        this.aud.Play(true);
        this.isAttacking = false;
        base.StopCoroutine(this.crt);
        this.crt = base.StartCoroutine(this.Fly());
        yield break;
    }


    bool hasFired = false;
    bool firing = false;
    public void FireInTheHole()
    {
        if (!firing || hasFired) return;
        hasFired = true;
        if (BlindEnemies.Blind) return;

        Vector3 dir = (pt.GetTarget().position - transform.position).normalized;
        GameObject proj = Instantiate(projectileToFire, transform.position + dir, Quaternion.LookRotation(dir));
        if(proj.TryGetComponent<Projectile>(out var p))
        {
            p.safeEnemyType = EnemyType.Centaur;
            p.difficulty = GetComponent<EnemyIdentifier>().difficulty;
        }
    }

    private IEnumerator fireProjectile()
    {
        this.aud.clip = this.spottedSound;
        this.aud.SetPitch(Random.Range(1.5f, 2.1f));
        this.aud.Play(true);
        animator.speed = 1f; // reset the speed
        firing = true;
        hasFired = false;
        animator.SetTrigger("FireEpicProjectile");

        // Wait until i have fired, but do keep looking at the player
        while (!hasFired)
        {
            if (!BlindEnemies.Blind)
            {
                Vector3 position = base.transform.position;
                Vector3 position2 = this.pt.GetTarget().position;
                Quaternion rotation = base.transform.rotation;
                Quaternion b = Quaternion.LookRotation((position2 - position).normalized);
                float num = this.variableAttackSpeed * Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, num * 4f);
                base.transform.rotation = Quaternion.Slerp(rotation, b, t);
            }
            yield return null;
        }

        firing = false;
        hasFired = false;
        crt = StartCoroutine(Attack());
    }

    // Token: 0x060024F8 RID: 9464 RVA: 0x00121D0E File Offset: 0x0011FF0E
    private IEnumerator Fly()
    {
        this.aggroLight.color = this.startLightColor;
        this.aggroLight.intensity = this.startLightIntensity;
        this.animator.speed = 0.5f;
        for (; ; )
        {
            Vector3 startPos = base.transform.position;
            bool noTarget = true;
            Vector3 targetPos = Vector3.one;
            while (noTarget)
            {
                targetPos = this.RandomNavmeshLocation(60f);
                Vector3 normalized = (targetPos - startPos).normalized;
                if (!Physics.Raycast(startPos, normalized, (targetPos - startPos).magnitude, this.avoidanceMask))
                {
                    noTarget = false;
                }
                yield return null;
            }
            if (targetPos != startPos)
            {
                targetPos.y += 5f;
                Quaternion startDir = base.transform.rotation;
                float num = Vector3.Distance(startPos, targetPos);
                Vector3 normalized2 = (targetPos - startPos).normalized;
                Quaternion lookDir = Quaternion.LookRotation(normalized2);
                float num2 = num / this.idleSpeed;
                float elapsed = 0f;
                this.animator.speed = 1f;
                while (Vector3.Distance(base.transform.position, targetPos) > 0.1f)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed);
                    base.transform.rotation = Quaternion.Slerp(startDir, lookDir, t);
                    float maxDistanceDelta = this.idleSpeed * Time.deltaTime;
                    base.transform.position = Vector3.MoveTowards(base.transform.position, targetPos, maxDistanceDelta);
                    yield return null;
                }
                this.animator.speed = 0.5f;
                yield return new WaitForSeconds(1.5f);
                startDir = default(Quaternion);
                lookDir = default(Quaternion);
            }
            startPos = default(Vector3);
            targetPos = default(Vector3);
        }
        yield break;
    }

    // Token: 0x060024F9 RID: 9465 RVA: 0x00121D20 File Offset: 0x0011FF20
    public Vector3 RandomNavmeshLocation(float radius)
    {
        Vector3 sourcePosition = Random.insideUnitSphere * radius + this.originalPos;
        Vector3 result = Vector3.zero;
        NavMeshHit navMeshHit;
        if (NavMesh.SamplePosition(sourcePosition, out navMeshHit, radius, 1))
        {
            result = navMeshHit.position;
        }
        return result;
    }

    // Token: 0x04002F94 RID: 12180
    private LayerMask avoidanceMask;

    // Token: 0x04002F95 RID: 12181
    public float detectionAngle = 45f;

    // Token: 0x04002F96 RID: 12182
    public float detectionDistance = 12f;

    // Token: 0x04002F97 RID: 12183
    public float idleSpeed = 2f;

    // Token: 0x04002F98 RID: 12184
    public float attackSpeed = 6f;

    // Token: 0x04002F99 RID: 12185
    private float variableAttackSpeed;

    // Token: 0x04002F9A RID: 12186
    [HideInInspector]
    public Vector3 vacuumVelocity;

    // Token: 0x04002F9B RID: 12187
    private Vector3 originalPos = Vector3.zero;

    // Token: 0x04002F9C RID: 12188
    private Animator animator;

    // Token: 0x04002F9D RID: 12189
    private PlayerTracker pt;

    // Token: 0x04002F9E RID: 12190
    private Coroutine crt;

    // Token: 0x04002F9F RID: 12191
    private bool isAttacking;

    // Token: 0x04002FA0 RID: 12192
    public bool alwaysAggro;

    // Token: 0x04002FA2 RID: 12194
    private Light aggroLight;

    // Token: 0x04002FA3 RID: 12195
    private Color startLightColor;

    // Token: 0x04002FA4 RID: 12196
    private float startLightIntensity;

    // Token: 0x04002FA5 RID: 12197
    private AudioSource aud;

    // Token: 0x04002FA6 RID: 12198
    [SerializeField]
    private AudioClip spottedSound;

    // Token: 0x04002FA7 RID: 12199
    [SerializeField]
    private AudioClip lostSound;

    // Token: 0x04002FA8 RID: 12200
    [SerializeField]
    private AudioClip[] idleSounds;

    // Token: 0x04002FA9 RID: 12201
    private TimeSince lastIdleSound;

    // Token: 0x04002FAB RID: 12203
    public AudioMixerGroup audioGroup;

    // Token: 0x04002FAC RID: 12204
    public GameObject deathExplosion;

    // Token: 0x04002FAD RID: 12205
    [SerializeField]
    private AudioClip ghostDeathSound;

    [SerializeField]
    private GameObject projectileToFire;
}
