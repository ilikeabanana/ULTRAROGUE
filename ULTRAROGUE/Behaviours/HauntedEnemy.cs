using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;


public class HauntedEnemy : MonoBehaviour
{

    EnemyIdentifier origami;

    public EnemyIdentifier EnemyToSpawn;
    public bool KeepRadiance;
    public float HealthMultiplier = 1f;

    void Awake()
    {
        origami = GetComponent<EnemyIdentifier>(); 
    }

    public void Duplicate()
    {
        EnemyIdentifier antimeme = Instantiate(EnemyToSpawn, transform.position, transform.rotation);
        if (KeepRadiance)
        {
            antimeme.radianceTier = origami.radianceTier;
            antimeme.damageBuff = origami.damageBuff;
            antimeme.damageBuffModifier = origami.damageBuffModifier;
            antimeme.speedBuff = origami.speedBuff;
            antimeme.speedBuffModifier = origami.speedBuffModifier;
            antimeme.healthBuff = origami.healthBuff;
            antimeme.healthBuffModifier = origami.healthBuffModifier;
        }

        antimeme.health = origami.health * HealthMultiplier;

        antimeme.transform.parent = transform.parent;
    }
}
