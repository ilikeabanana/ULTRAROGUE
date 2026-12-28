using System.Collections.Generic;
using UnityEngine;

namespace Ultrarogue.Behaviours
{
    public class BossArmor : MonoBehaviour
    {

        float maxHP = 0;

        public float armorValue = 80f;
        private float windowDuration = 5f;
        private float minMultiplier = 0.03f; // 3% minimum floor
        private bool useStartingProtection = true;

        private float spawnTime;

        private struct DamageRecord
        {
            public float timestamp;
            public float rawDamage;
        }

        // Queue acts as an efficient sliding window for recent hits
        private readonly Queue<DamageRecord> recentDamage = new Queue<DamageRecord>();
        private float rollingRawDamageSum = 0f;

        private void Awake()
        {
            spawnTime = Time.time;
        }

        void Start()
        {
            maxHP = GetComponent<Enemy>().originalHealth;
        }

        private void Update()
        {
            PruneExpiredDamage();
        }

        private void PruneExpiredDamage()
        {
            float cutoff = Time.time - windowDuration;
            while (recentDamage.Count > 0 && recentDamage.Peek().timestamp < cutoff)
            {
                rollingRawDamageSum -= recentDamage.Dequeue().rawDamage;
            }
            // Prevent floating-point drift below zero
            if (rollingRawDamageSum < 0f) rollingRawDamageSum = 0f;
        }

        public float CalculateDamage(float rawDamage, bool bypassArmor = false)
        {
            if (rawDamage <= 0f) return rawDamage;

            PruneExpiredDamage();

            // 1. Record unmodified damage into the 4-second rolling window
            recentDamage.Enqueue(new DamageRecord
            {
                timestamp = Time.time,
                rawDamage = rawDamage
            });
            rollingRawDamageSum += rawDamage;

            if (bypassArmor)
            {
                return rawDamage;
            }

            // 2. Calculate current DPS vs. the boss's soft cap
            float dpsSoftCap = maxHP / Mathf.Max(1f, armorValue);
            float currentDPS = rollingRawDamageSum / windowDuration;

            // 3. Determine dynamic multiplier (1.0 if under cap, scales down above cap)
            float dynamicMultiplier = 1f;
            if (currentDPS > dpsSoftCap)
            {
                // Inverse scaling ratio clamped to the 9% floor
                dynamicMultiplier = Mathf.Clamp(dpsSoftCap / currentDPS, minMultiplier, 1f);
            }

            // 4. Optional: Opening protection during the first 4 seconds
            float startingMultiplier = 1f;
            if (useStartingProtection)
            {
                float elapsed = Time.time - spawnTime;
                if (elapsed < windowDuration)
                {
                    // Ramps smoothly from 10% damage taken at 0s up to 100% at 4s
                    startingMultiplier = Mathf.Lerp(0.1f, 1f, elapsed / windowDuration);
                }
            }

            float finalDamage = rawDamage * dynamicMultiplier * startingMultiplier;
            return finalDamage;
        }
    }
}