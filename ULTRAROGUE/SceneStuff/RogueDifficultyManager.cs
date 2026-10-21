using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using Ultrarogue;
using Ultrarogue.Characters;
using Ultrarogue.Items;
using Ultrarogue.SceneStuff;
using Ultrarogue.Thorn_Modules;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.Text;
using UnityEngine.UI;


// This is actually just the rogue manager... but eh, too lazy to change lol
[DefaultExecutionOrder(-1)]
public class RogueDifficultyManager : MonoBehaviour
{
    public static RogueDifficultyManager Instance { get; private set; }

    [SerializeField] TMP_Text goldText;
    [SerializeField] TMP_Text keyText;
    [SerializeField] GridLayoutGroup itemParent;

    public float Difficulty;

    public int Gold;
    public int Keys;

    float difficultyScaleMult = 1f;
    public int floor = 1;
    Dictionary<string, int> itemCounts;
    Dictionary<string, GameObject> itemUIObjects;

    public static System.Random ItemRNG;
    public static System.Random GambleItemRNG;
    public static System.Random RoomRNG;
    public static System.Random BossRNG;
    public static System.Random BloodRNG;
    public static System.Random ChestRNG;
    public static System.Random KeyEaterRNG;
    bool keepOpen;
    float doubleTap;

    Dictionary<string, int> pickupOrder = new Dictionary<string, int>();
    int pickupCounter;
    int lastMax = -1, lastPerRow = -1;
    SortingMode lastSort;
    bool lastDesc;

    Dictionary<string, BaseItem> itemRefs; // so the UI can be rebuilt
    void Awake()
    {

        ItemRNG = new System.Random(Plugin.GameSeed.GetHashCode());
        GambleItemRNG = new System.Random(Plugin.GameSeed.GetHashCode() * 2); // Considering you can infinitely gamble, it might cause rng issues.
        RoomRNG = new System.Random(Plugin.GameSeed.GetHashCode() / 2);
        BossRNG = new System.Random(Plugin.GameSeed.GetHashCode() ^ 2);
        BloodRNG = new System.Random((int)Mathf.Log(Plugin.GameSeed.GetHashCode(), 2));
        ChestRNG = new System.Random((int)Mathf.PingPong(Plugin.GameSeed.GetHashCode(), 2)); // Im using random calculations
        KeyEaterRNG = new System.Random((int)Mathf.DeltaAngle(Plugin.GameSeed.GetHashCode(), 2));
        Instance = this;
        Difficulty = Plugin.CurrentDifficulty;

        itemCounts = new Dictionary<string, int>();
        itemUIObjects = new Dictionary<string, GameObject>();

        itemCounts = new Dictionary<string, int>();
        itemUIObjects = new Dictionary<string, GameObject>();
        itemRefs = new Dictionary<string, BaseItem>();

        // Starting items: data only. The icons get built once the Thorn module hands us the grid.
        foreach (var item in Plugin.items)
            AddItem(item.Key);

        Transform stats = GameObject.Find("Items").transform.Find("Stats");



        // Show the starting items
        foreach (var item in Plugin.items)
        {
            AddItem(item.Key);
        }

        GameObject tooltipHost = new GameObject("ItemTooltip");
        tooltipHost.transform.SetParent(GameObject.Find("Items").transform.root, false); // top of canvas
        tooltipHost.AddComponent<ItemTooltip>();

       
    }
    void Start()
    {
        Transform ChargeParent = NewMovement.Instance.transform.Find("Main Camera/HUD Camera/HUD/GunCanvas/StatsPanel/Filler/Panel (3)");
        Transform AltChargeParent = NewMovement.Instance.transform.Find("Main Camera/HUD Camera/HUD/GunCanvas/StatsPanel");

        charge = Instantiate(Addressables.LoadAssetAsync<GameObject>("Assets/Modding/RogueMode/ActiveCharge.prefab").WaitForCompletion(), ChargeParent);
        altCharge = Instantiate(Addressables.LoadAssetAsync<GameObject>("Assets/Modding/RogueMode/AltActiveCharge.prefab").WaitForCompletion(), AltChargeParent);
        altCharge.SetActive(false);

        charge.GetComponent<Slider>().value = 0;

        altCharge.transform.Find("ActualCharge").GetComponent<Image>().fillAmount = 0;

        currentActiveImage = Instantiate(Addressables.LoadAssetAsync<GameObject>("Assets/Modding/RogueMode/CurrentActiveImage.prefab").WaitForCompletion(), ChargeParent);

        currentActiveImage.SetActive(false);

        charge.SetActive(false);

        ActiveManager.Instance.ChargeMeter = charge.GetComponent<Slider>();
        ActiveManager.Instance.AltChargeMeter = altCharge;
        ActiveManager.Instance.AltChargeMeterMeter = altCharge.transform.Find("ActualCharge").GetComponent<Image>();
        ActiveManager.Instance.CurrentActiveItemImage = currentActiveImage.GetComponent<Image>();
    }

    GameObject altCharge;

    GameObject charge;
    GameObject currentActiveImage;

    public void SetItemParent(GridLayoutGroup parent)
    {
        itemParent = parent;
        itemUIObjects.Clear();
        if (itemParent == null) return;

        foreach (var kvp in itemCounts)
            CreateOrUpdateIcon(kvp.Key);

        ApplyItemLayout();
    }

    void CreateOrUpdateIcon(string itemKey)
    {
        if (itemParent == null) return;
        if (!itemRefs.TryGetValue(itemKey, out BaseItem item)) return;

        int count = itemCounts[itemKey];

        if (itemUIObjects.TryGetValue(itemKey, out GameObject existing) && existing != null)
        {
            TMP_Text label = existing.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = count > 1 ? $"(x{count})" : "";
            return;
        }

        GameObject container = new GameObject(itemKey);
        container.transform.SetParent(itemParent.transform, false);

        Image icon = container.AddComponent<Image>();
        if (item.ItemIcon != null) icon.sprite = item.ItemIcon;
        else Plugin.Logger.LogWarning($"Item '{itemKey}' has no icon!");
        if (item.materialOverride != null) icon.material = item.materialOverride;

        container.AddComponent<ItemHoverHandler>().Item = item;

        GameObject labelObj = new GameObject("CountLabel");
        labelObj.transform.SetParent(container.transform, false);

        TMP_Text countText = labelObj.AddComponent<TextMeshProUGUI>();
        countText.text = count > 1 ? $"(x{count})" : "";
        countText.fontSize = 14;
        countText.alignment = TextAlignmentOptions.BottomRight;
        countText.color = Color.white;
        countText.raycastTarget = false;

        RectTransform rt = labelObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        itemUIObjects[itemKey] = container;
    }

    public void AddItem(BaseItem item)
    {
        if (item == null) { Plugin.Logger.LogError("AddItem called with null item!"); return; }

        string itemKey = item.ItemName;
        itemRefs[itemKey] = item;
        itemCounts[itemKey] = itemCounts.TryGetValue(itemKey, out int c) ? c + 1 : 1;
        if (!pickupOrder.ContainsKey(itemKey)) pickupOrder[itemKey] = pickupCounter++;

        CreateOrUpdateIcon(itemKey);
        ApplyItemLayout();
    }

    public void ApplyItemLayout()
    {
        if (itemParent == null) return;

        int perRow = Mathf.Max(1, UIModuleItems.ItemsPerRow.Value);
        int max = Mathf.Max(0, UIModuleItems.MaxIcons.Value);
        var mode = UIModuleItems.Sorting.Value;
        bool desc = UIModuleItems.Descending.Value;

        lastPerRow = perRow; lastMax = max; lastSort = mode; lastDesc = desc;

        itemParent.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        itemParent.constraintCount = perRow;

        var keys = new List<string>(itemCounts.Keys);
        keys.Sort((a, b) => CompareItems(a, b, mode));
        if (desc) keys.Reverse();

        for (int i = 0; i < keys.Count; i++)
        {
            if (!itemUIObjects.TryGetValue(keys[i], out GameObject obj) || obj == null) continue;
            obj.transform.SetSiblingIndex(i);
            obj.SetActive(i < max);
        }
    }

    int CompareItems(string a, string b, SortingMode mode)
    {
        int result = 0;
        switch (mode)
        {
            case SortingMode.Rarity:
                result = itemRefs[a].Rarity.CompareTo(itemRefs[b].Rarity); // adjust to your field
                break;
            case SortingMode.Name:
                result = string.Compare(DisplayName(a), DisplayName(b), StringComparison.OrdinalIgnoreCase);
                break;
        }
        if (result == 0) result = pickupOrder[a].CompareTo(pickupOrder[b]); // total order => stable results
        return result;
    }

    string DisplayName(string key)
    {
        var it = itemRefs[key];
        return string.IsNullOrEmpty(it.NameDisplayOverride) ? it.ItemName : it.NameDisplayOverride;
    }

    public void RemoveItem(BaseItem item, int stacksRemoved = 1)
    {
        if (item == null) return;

        string itemKey = item.ItemName;
        if (!itemCounts.ContainsKey(itemKey)) return;

        itemCounts[itemKey] -= stacksRemoved;

        if (itemCounts[itemKey] <= 0)
        {
            itemCounts.Remove(itemKey);
            itemRefs.Remove(itemKey);

            if (itemUIObjects.TryGetValue(itemKey, out GameObject uiObj) && uiObj != null)
                Destroy(uiObj);
            itemUIObjects.Remove(itemKey);
        }
        else
        {
            CreateOrUpdateIcon(itemKey);
        }
    }

    void Update()
    {
        Gold = Mathf.Clamp(Gold, 0, 99);
        Keys = Mathf.Clamp(Keys, 0, 99);

        Difficulty += (Time.deltaTime / 180) * difficultyScaleMult;
        goldText.text = Gold.ToString();
        keyText.text = Keys.ToString();
    }

    public void MoveStage()
    {
        int diff = Plugin.CurrentDifficulty;
        Difficulty *= (1f + (0.1f * diff));
        Plugin.Logger.LogInfo("Before: " + difficultyScaleMult);

        Plugin.Logger.LogInfo("Difficulty pref: " + diff);
        difficultyScaleMult *= 1.34f * ((diff + 2) / 3);
        Plugin.Logger.LogInfo("After: " + difficultyScaleMult);
        // Easy mode = 0,6666666666666667 = 0,8933333333333334 per floor.
        // Hard mode = 1 = 1.34 per floor.
        floor++;
        GambleItemRNG = new System.Random(Plugin.GameSeed.GetHashCode() * (floor + 2));
    }

    public int GetCountBeforeRadiance(EnemyType enemyType)
    {
        switch (enemyType)
        {
            case EnemyType.Filth:
                return 10;
            case EnemyType.Stray:
            case EnemyType.Schism:
            case EnemyType.Streetcleaner:
            case EnemyType.Drone:
            case EnemyType.Soldier:
                return 5;
            case EnemyType.Idol:
            case EnemyType.Deathcatcher:
                return 3;
            case EnemyType.Turret:
            case EnemyType.Cerberus:
            case EnemyType.Virtue:
            case EnemyType.Gutterman:
            case EnemyType.Guttertank:
                return 4;
        }
        return 2;
    }
     
    public BossPick GetBoss()
    {
        List<BossPick> options = new List<BossPick>();

        switch (floor)
        {
            case 1:
            case 2:
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.Cerberus)[0].gameObject, healthAddition: 8),
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.Cerberus)[0].gameObject, healthAddition: 8),
            }));

                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.MaliciousFace)[0].gameObject,
                    healthMod: 42),
            }));

            options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetCustomBoss("FilthBall.prefab"),
                    healthMod: 52, offset: Vector3.up * 5),
            }));

                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.VeryCancerousRodent)[0].gameObject,
                    healthAddition: 18),
            }));

                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.Swordsmachine)[0].gameObject,
                    healthAddition: 25),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.funnyPowerIntroSpawn, healthMod: 40),
            }));

                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.Mindflayer)[0].gameObject,
                    healthAddition: 28),
            }));
                break;

            case 3:
            case 4:
            case 5:
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.V2)[0].gameObject,
                    healthAddition: 30),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.Gabriel)[0].gameObject,
                    healthMod: 65),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.Ferryman)[0].gameObject,
                    healthMod: 65),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.Sisyphus)[0].gameObject,
                    healthMod: 70),
            }));
                break;

            case 6:
            case 7:
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.Ferryman)[0].gameObject,
                    healthAddition: 30),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.HideousMass)[0].gameObject,
                    healthAddition: 50, healthPerFloorMod: 15, startFloor: 6),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.Minotaur)[0].gameObject,
                    healthAddition: 25),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.GabrielSecond)[0].gameObject,
                    healthAddition: 35),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.Mandalore)[0].gameObject,
                    healthAddition: 30),
            }));
                Enemy A = null;
                Enemy T = null;
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.Agony, healthAddition: 45),
                new BossEntry(AssetsManager.Tundra, healthAddition: 45),
            }, (eid) =>
            {
                if (A == null) { A = Room.FindEnemyComponent(eid.gameObject); return; }
                if (T == null) { T = Room.FindEnemyComponent(eid.gameObject); }
                A.symbiote = T;
                T.symbiote = A;
            }));
                options.Add(new BossPick(new List<List<BossEntry>>()
            {
                new List<BossEntry> {
                    new BossEntry(AssetsManager.funnyPowerIntroSpawn)
                },
                new List<BossEntry> {
                    new BossEntry(AssetsManager.funnyPowerIntroSpawn, healthAddition: 10),
                    new BossEntry(AssetsManager.funnyPowerIntroSpawn, healthAddition: 5)
                }
            }));
                break;

            case 8:
            case 9:
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.MinosPrime)[0].gameObject,
                    healthMod: 40, healthPerFloorMod: 12, startFloor: 8),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.MirrorReaper)[0].gameObject,
                    healthPerFloorMod: 12, startFloor: 8),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.MaliciousFace)[0].gameObject,
                    healthMod: 80, healthPerFloorMod: 50, startFloor: 8,
                    radianceBuffs: 2, radianceBuffsPerFloor: 0.5f),
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.MaliciousFace)[0].gameObject,
                    healthMod: 80, healthPerFloorMod: 50, startFloor: 8,
                    radianceBuffs: 2, radianceBuffsPerFloor: 0.5f),
            }));
                break;

            case 10:
            case 11:
            case 12:
            case 13:
            case 14:
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.MinosPrime)[0].gameObject,
                    healthMod: 0, healthAddition: -15, healthPerFloorMod: 18, startFloor: 8,
                    radianceBuffs: 0, radianceBuffsPerFloor: 0.35f),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.SisyphusPrime)[0].gameObject,
                    healthMod: 170, healthPerFloorMod: 28, startFloor: 8,
                    radianceBuffs: 0, radianceBuffsPerFloor: 0.35f),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.MirrorReaper)[0].gameObject,
                    healthAddition: 45, healthPerFloorMod: 25, startFloor: 8,
                    radianceBuffs: 0, radianceBuffsPerFloor: 1f),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.MaliciousFace)[0].gameObject,
                    healthMod: 95, healthPerFloorMod: 60, startFloor: 8,
                    radianceBuffs: 0, radianceBuffsPerFloor: 0.751f),
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.MaliciousFace)[0].gameObject,
                    healthMod: 95, healthPerFloorMod: 60, startFloor: 8,
                    radianceBuffs: 0, radianceBuffsPerFloor: 0.751f),
            }));
                break;
            default:
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.MinosPrime)[0].gameObject,
                    healthMod: 580, radianceBuffs: 2, healthPerFloorMod: 18, startFloor: 14,
                    radianceBuffsPerFloor: 0.45f, bossArmor: 0.25f, bossArmorPerFloor: 0.075f),
            }));
                options.Add(new BossPick(new List<BossEntry>()
            {
                new BossEntry(AssetsManager.GetEnemiesOfType(EnemyType.SisyphusPrime)[0].gameObject,
                    healthMod: 520, healthPerFloorMod: 28, startFloor: 14,
                    radianceBuffs: 1, radianceBuffsPerFloor: 0.35f, bossArmor: 0.15f, bossArmorPerFloor: 0.05f),
            }));
                break;
        }

        if (options.Count == 0)
            return null;

        return options[UnityEngine.Random.Range(0, options.Count)];
    }

    public bool CanSpawn(EnemyType enemy)
    {
        switch (enemy)
        {
            case EnemyType.Filth:
            case EnemyType.Stray:
            case EnemyType.Schism:
            case EnemyType.Drone:
            case EnemyType.Mannequin:
            case EnemyType.Soldier:
                return true;
            case EnemyType.Streetcleaner:
                return Plugin.SelectedChar.GetType() != typeof(Ultrarogue.Characters.Streetcleaner);
            case EnemyType.MaliciousFace:
            case EnemyType.Cerberus:
            case EnemyType.Swordsmachine:
            case EnemyType.Mindflayer:
            case EnemyType.Stalker:
                return floor >= 3;
            case EnemyType.Idol:
            case EnemyType.Ferryman:
                return floor >= 5;
            case EnemyType.Deathcatcher:
                return floor >= 5 && floor <= 12;
            case EnemyType.Gabriel:
            case EnemyType.Power:
                return floor >= 6;
            case EnemyType.V2:
            case EnemyType.V2Second:
            case EnemyType.HideousMass:
            case EnemyType.Sisyphus:
                return false;
            case EnemyType.MinosPrime:
                return floor >= 8;
            default:
                return floor >= 9;

        }
    }

    public int GetCost(EnemyType enemyType)
    {
        switch(enemyType)
        {
            case EnemyType.Filth:
                return 1;
            case EnemyType.Stray:
                return 2;
            case EnemyType.Schism:
                return 5;
            case EnemyType.Streetcleaner:
                return 5;
            case EnemyType.Cerberus:
                return 20;
            case EnemyType.Swordsmachine:
                return 25;
            case EnemyType.Drone:
                return 4;
            case EnemyType.HideousMass:
                return 48;
            case EnemyType.V2:
                return 175;
            case EnemyType.V2Second:
                return 200;
            case EnemyType.SisyphusPrime:
                return 400;
            case EnemyType.MinosPrime:
                return 350;
            case EnemyType.Minotaur:
                return 250;
            case EnemyType.Gabriel:
                return 325;
            case EnemyType.GabrielSecond:
                return 335;
            case EnemyType.Soldier:
                return 4;
            case EnemyType.Mindflayer:
                return 55;
            case EnemyType.Sisyphus:
                return 75;
            case EnemyType.Providence:
                return 30;
            case EnemyType.Turret:
                return 30;
            case EnemyType.Stalker:
                return 20;
            case EnemyType.Gutterman:
                return 45;
            case EnemyType.Virtue:
                return 20;
            case EnemyType.Idol:
                return 30;
            case EnemyType.Deathcatcher:
                return 50;
            case EnemyType.Guttertank:
                return 40;
            case EnemyType.Mannequin:
                return 14;
            case EnemyType.MirrorReaper:
                return 125;
            case EnemyType.Mandalore:
                return 145;
            case EnemyType.Ferryman:
                return 55;
            case EnemyType.MaliciousFace:
                return 13;
            case EnemyType.Power:
                return 100;
            
        }
        return int.MaxValue - 1;
    }

}

public class BossPick
{
    public List<List<BossEntry>> waves = new List<List<BossEntry>>();
    public Action<EnemyIdentifier> onSpawn;

    public BossPick(List<List<BossEntry>> waves, Action<EnemyIdentifier> onSpawn = null)
    {
        this.waves = waves;
        this.onSpawn = onSpawn;
    }

    public BossPick(List<BossEntry> singleWave, Action<EnemyIdentifier> onSpawn = null)
    {
        this.waves = new List<List<BossEntry>> { singleWave };
        this.onSpawn = onSpawn;
    }
}

public class BossEntry
{
    public GameObject prefab;
    public float healthMod;
    public float healthAddition;
    public float healthPerFloorMod;
    public int startFloor;
    public int radianceBuffs;
    public float radianceBuffsPerFloor; // fractional — floors past startFloor accumulate this
    public Vector3 offset;
    public float bossArmor;
    public float bossArmorPerFloor;

    public BossEntry(GameObject prefab, Vector3? offset = null, float healthMod = 0, float healthAddition = 0, float healthPerFloorMod = 0,
                 int startFloor = 0, int radianceBuffs = 0, float radianceBuffsPerFloor = 0f, float bossArmor = 0, float bossArmorPerFloor = 0)
    {
        this.prefab = prefab;
        this.healthMod = healthMod;
        this.healthAddition = healthAddition;
        this.healthPerFloorMod = healthPerFloorMod;
        this.startFloor = startFloor;
        this.radianceBuffs = radianceBuffs;
        this.radianceBuffsPerFloor = radianceBuffsPerFloor;
        this.offset = offset ?? Vector3.zero;
        this.bossArmor = bossArmor;
        this.bossArmorPerFloor = bossArmorPerFloor;
    }
}

public class ItemTooltip : MonoBehaviour
{
    public static ItemTooltip Instance { get; private set; }

    private GameObject panel;
    private TMP_Text nameText;
    private TMP_Text descText;
    private RectTransform rectTransform;
    private RectTransform canvasRect;
    private Camera uiCamera;

    public static ItemTooltip GetOrCreate(Canvas rootCanvas)
    {
        if (rootCanvas == null) return null;

        if (Instance != null && Instance.canvasRect == rootCanvas.transform)
            return Instance;

        if (Instance != null) Destroy(Instance.gameObject);

        GameObject host = new GameObject("ItemTooltip", typeof(RectTransform));
        host.transform.SetParent(rootCanvas.transform, false);
        host.transform.SetAsLastSibling(); // draw on top
        var tip = host.AddComponent<ItemTooltip>();
        tip.canvasRect = rootCanvas.GetComponent<RectTransform>();
        Instance = tip;
        return tip;
    }

    void Awake()
    {
        panel = new GameObject("TooltipPanel");
        panel.transform.SetParent(transform, false);

        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.85f);
        bg.raycastTarget = false; // otherwise it steals the hover and flickers

        VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 6, 6);
        layout.spacing = 4f;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = panel.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        rectTransform = panel.GetComponent<RectTransform>();
        rectTransform.pivot = new Vector2(0f, 1f);
        rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        GameObject nameObj = new GameObject("TooltipName");
        nameObj.transform.SetParent(panel.transform, false);
        nameText = nameObj.AddComponent<TextMeshProUGUI>();
        nameText.fontSize = 16;
        nameText.fontStyle = TMPro.FontStyles.Bold;
        nameText.color = Color.yellow;
        nameText.raycastTarget = false;

        GameObject descObj = new GameObject("TooltipDesc");
        descObj.transform.SetParent(panel.transform, false);
        descText = descObj.AddComponent<TextMeshProUGUI>();
        descText.fontSize = 13;
        descText.color = Color.white;
        descText.raycastTarget = false;

        LayoutElement le = descObj.AddComponent<LayoutElement>();
        le.preferredWidth = 220f;

        Hide();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Show(string itemName, string description, Vector2 screenPos, Camera cam)
    {
        uiCamera = cam;
        nameText.text = itemName;
        descText.text = description;
        panel.SetActive(true);
        UpdatePosition(screenPos);
    }

    public void Hide()
    {
        if (panel != null) panel.SetActive(false);
    }

    void Update()
    {
        if (panel.activeSelf)
            UpdatePosition(Input.mousePosition);
    }

    void UpdatePosition(Vector2 screenPos)
    {
        if (canvasRect == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, uiCamera, out Vector2 localPoint);
        localPoint += new Vector2(12f, -8f);
        rectTransform.anchoredPosition = localPoint;
    }
}

public class ItemHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public BaseItem Item { get; set; }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Item == null) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null) canvas = canvas.rootCanvas;

        ItemTooltip tip = ItemTooltip.GetOrCreate(canvas);
        if (tip == null) return;

        string desc = string.IsNullOrEmpty(Item.itemDescription) ? "No description available." : Item.itemDescription;
        string name = string.IsNullOrEmpty(Item.NameDisplayOverride) ? Item.ItemName : Item.NameDisplayOverride;
        tip.Show(name, desc, eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ItemTooltip.Instance?.Hide();
    }
}