using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class FakeRogueExit : MonoBehaviour
{
    // Token: 0x06000B7A RID: 2938 RVA: 0x000506E4 File Offset: 0x0004E8E4
    private void Start()
    {
        this.sm = MonoSingleton<StatsManager>.Instance;
        this.player = MonoSingleton<NewMovement>.Instance.gameObject;
        this.targetRotation = Quaternion.Euler(base.transform.rotation.eulerAngles + Vector3.up * 0.01f);
    }

    bool addedState = false;

    int times = 0;

    public static string CurrentPitState = "";

    // Token: 0x06000B7B RID: 2939 RVA: 0x00050740 File Offset: 0x0004E940
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == this.player && MonoSingleton<NewMovement>.Instance && MonoSingleton<NewMovement>.Instance.hp > 0)
        {
            if (this.musicFadeOut)
            {
                MonoSingleton<MusicManager>.Instance.off = true;
            }
            MonoSingleton<FogFadeController>.Instance.FadeOut(true, 10f);
            times++;
            CurrentPitState = "pit-falling" + times.ToString();
            GameStateManager.Instance.RegisterState(new GameState("pit-falling" + times.ToString(), base.gameObject)
            {
                cursorLock = LockMode.Lock,
                cameraInputLock = LockMode.Lock
            });


            this.nmov = MonoSingleton<NewMovement>.Instance;
            this.nmov.gameObject.layer = 15;
            this.rb = this.nmov.rb;
            this.nmov.activated = false;
            this.nmov.levelOver = true;
            //this.sm.HideShit();
            this.sm.StopTimer();
            if (this.nmov.sliding)
            {
                this.nmov.StopSlide();
            }

            this.currentWorldRotation = this.nmov.cc.transform.rotation;
            Quaternion rotation = this.nmov.cc.transform.rotation;
            this.nmov.ResetGravity(false);
            this.nmov.cc.transform.rotation = rotation;
            this.rb.velocity = new Vector3(0f, this.rb.velocity.y, 0f);
            this.nmov.cc.transitionRotationZ = 0f;
            this.nmov.cc.tiltRotationZ = 0f;
            if (MonoSingleton<PowerUpMeter>.Instance)
            {
                MonoSingleton<PowerUpMeter>.Instance.juice = 0f;
            }
            CrateCounter instance = MonoSingleton<CrateCounter>.Instance;
            if (instance != null)
            {
                instance.SaveStuff();
            }
            CrateCounter instance2 = MonoSingleton<CrateCounter>.Instance;
            if (instance2 != null)
            {
                instance2.CoinsToPoints();
            }
            /*
            OutOfBounds[] array = Object.FindObjectsOfType<OutOfBounds>();
            for (int i = 0; i < array.Length; i++)
            {
                array[i].gameObject.SetActive(false);
            }
            DeathZone[] array2 = Object.FindObjectsOfType<DeathZone>();
            for (int i = 0; i < array2.Length; i++)
            {
                array2[i].gameObject.SetActive(false);
            }*/ 
            // The game is still going so :P
        }
        else if (other.gameObject.CompareTag("Player") && MonoSingleton<PlatformerMovement>.Instance && !MonoSingleton<PlatformerMovement>.Instance.dead)
        {
            MonoSingleton<PlayerTracker>.Instance.ChangeToFPS();
        }
    }

    // Token: 0x06000B7C RID: 2940 RVA: 0x000509F8 File Offset: 0x0004EBF8
    private void OnTriggerStay(Collider other)
    {
        if (other.gameObject == this.player && MonoSingleton<NewMovement>.Instance && MonoSingleton<NewMovement>.Instance.hp > 0)
        {
            if (this.nmov == null)
            {
                this.nmov = other.gameObject.GetComponent<NewMovement>();
                this.rb = this.nmov.rb;
            }
            if (other.transform.position.x != base.transform.position.x || other.transform.position.z != base.transform.position.z)
            {
                Vector3 vector = new Vector3(base.transform.position.x, other.transform.position.y, base.transform.position.z);
                float num = Vector3.Distance(other.transform.position, vector);
                other.transform.position = Vector3.MoveTowards(other.transform.position, vector, 1f + num * Time.deltaTime);
                this.rb.velocity = new Vector3(0f, this.rb.velocity.y, 0f);
            }
            if (!this.rotationReady)
            {
                float num2 = Quaternion.Angle(this.currentWorldRotation, this.targetRotation);
                float maxDegreesDelta = Time.fixedDeltaTime * 10f * (num2 + 1f);
                this.currentWorldRotation = Quaternion.RotateTowards(this.currentWorldRotation, this.targetRotation, maxDegreesDelta);
                this.nmov.cc.transform.rotation = this.currentWorldRotation;
                Vector3 vector2 = this.nmov.cc.gravityRotation * Vector3.up;
                Vector3 vector3 = Vector3.ProjectOnPlane(this.currentWorldRotation * Vector3.forward, vector2);
                if (vector3.sqrMagnitude > 0.001f)
                {
                    Quaternion rotation = Quaternion.LookRotation(vector3.normalized, vector2);
                    this.player.transform.rotation = rotation;
                    this.nmov.rb.rotation = rotation;
                }
                Vector3 vector4 = Quaternion.Inverse(this.nmov.cc.gravityRotation) * this.currentWorldRotation * Vector3.forward;
                this.nmov.cc.rotationY = Mathf.Atan2(vector4.x, vector4.z) * 57.29578f;
                this.nmov.cc.rotationX = Mathf.Asin(Mathf.Clamp(vector4.y, -1f, 1f)) * 57.29578f;
                if (num2 < 0.01f)
                {
                    this.currentWorldRotation = this.targetRotation;
                    this.nmov.cc.transform.rotation = this.currentWorldRotation;
                    Vector3 vector5 = Quaternion.Inverse(this.nmov.cc.gravityRotation) * this.currentWorldRotation * Vector3.forward;
                    this.nmov.cc.rotationY = Mathf.Atan2(vector5.x, vector5.z) * 57.29578f;
                    this.nmov.cc.rotationX = Mathf.Asin(Mathf.Clamp(vector5.y, -1f, 1f)) * 57.29578f;
                    this.nmov.cc.ApplyRotations(false);
                    this.rotationReady = true;
                }
            }
        }
    }

    // Token: 0x04000E09 RID: 3593
    private NewMovement nmov;

    // Token: 0x04000E0A RID: 3594
    private StatsManager sm;

    // Token: 0x04000E0B RID: 3595
    private Rigidbody rb;

    // Token: 0x04000E0C RID: 3596
    private bool rotationReady;

    // Token: 0x04000E0D RID: 3597
    private GameObject player;

    // Token: 0x04000E14 RID: 3604
    public bool musicFadeOut;

    // Token: 0x04000E15 RID: 3605
    private Quaternion targetRotation;

    // Token: 0x04000E17 RID: 3607
    private Quaternion currentWorldRotation;
}
