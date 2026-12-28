using System;
using System.Collections.Generic;
using System.Linq;
using Ultrarogue;
using Ultrarogue.Curses;
using UnityEngine;

public class RogueEnemy
{
    public string id;
    public EnemyType? vanillaType;
    public Func<GameObject> getPrefab;
    public int cost;
    public int countBeforeRadiance = 2;
    public Func<int, bool> canSpawn = floor => true;
    public bool flying;
    public bool delayedSpawn;
}

public static class EnemyRegistry
{
    public static readonly List<RogueEnemy> All = new List<RogueEnemy>();

    public static void Register(RogueEnemy enemy)
    {
        if (enemy.cost <= 0 || All.Any(e => e.id == enemy.id))
        {
            Plugin.Logger.LogError($"Bad cost or duplicate enemy id: {enemy.id}");
            return;
        }
        All.Add(enemy);
    }

    public static RogueEnemy Get(EnemyType type) => All.FirstOrDefault(e => e.vanillaType == type);

    // Curses only know about vanilla types, so custom enemies pass through unchanged
    public static RogueEnemy ApplyCurse(RogueEnemy enemy) =>
        enemy.vanillaType.HasValue
            ? Get(CurseManager.getCursedEnemy(enemy.vanillaType.Value))
            : enemy;

    public static void Init()
    {
        if (All.Count > 0) return;
        RegisterVanilla();
        RegisterCustom();
    }

    static void RegisterVanilla()
    {
        var manager = RogueDifficultyManager.Instance;

        foreach (EnemyType type in Enum.GetValues(typeof(EnemyType)))
        {
            int cost = manager.GetCost(type);
            if (cost >= int.MaxValue - 1) continue; // no cost = never spawns

            Register(new RogueEnemy
            {
                id = type.ToString(),
                vanillaType = type,
                cost = cost,
                countBeforeRadiance = manager.GetCountBeforeRadiance(type),
                canSpawn = floor => RogueDifficultyManager.Instance.CanSpawn(type),
                getPrefab = () => GetVanillaPrefab(type),
                delayedSpawn = type == EnemyType.Power,
                flying = type == EnemyType.Drone || type == EnemyType.Mindflayer ||
                         type == EnemyType.Providence || type == EnemyType.Virtue ||
                         type == EnemyType.Mandalore || type == EnemyType.Power
            });
        }
    }

    static GameObject GetVanillaPrefab(EnemyType type)
    {
        if (type == EnemyType.Power) return AssetsManager.funnyPowerIntroSpawn;
        if (type == EnemyType.MirrorReaper)
            return AssetsManager.GetEnemiesOfType(type).FirstOrDefault()?.gameObject;
        return DefaultReferenceManager.Instance.GetEnemyPrefab(type);
    }

    static void RegisterCustom()
    {
        // Adding a new enemy is now just one of these

        Register(new RogueEnemy
        {
            id = "haunted_drone",
             getPrefab = () => AssetsManager.GetCustomEnemy("Ghost Drone/DroneHaunted.prefab"),
             cost = RogueDifficultyManager.Instance.GetCost(EnemyType.Drone) + 1,
             countBeforeRadiance = RogueDifficultyManager.Instance.GetCountBeforeRadiance(EnemyType.Drone),
             canSpawn = floor => RogueDifficultyManager.Instance.CanSpawn(EnemyType.Drone)
        });
        /*Register(new RogueEnemy
        {
            id = "explosive_filth",
            getPrefab = () => AssetsManager.GetCustomEnemy("ExplosiveFilth.prefab"),
            cost = 8,
            countBeforeRadiance = 5,
            canSpawn = floor => floor >= 2
        });*/
    }
}