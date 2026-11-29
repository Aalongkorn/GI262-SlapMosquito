using UnityEngine;

public class MosquitoSpawner : MonoBehaviour
{
    [Header("Mosquito")]
    public GameObject mosquitoPrefab;

    [Header("Spawn Settings")]
    public float spawnInterval = 2f;
    public int maxMosquitoes = 10;

    [Range(0f, 1f)]
    public float specialChance = 0.1f;

    [Header("Difficulty Scaling (ต่อบอส 1 ตัวที่ฆ่าได้)")]
    [Tooltip("เปิด/ปิดระบบยากขึ้นเรื่อย ๆ")]
    public bool scaleWithBosses = true;

    [Tooltip("เจาะกระจกพร้อมกันได้เพิ่มกี่ตัว ต่อบอส 1 ตัว")]
    public int extraPiercersPerBoss = 1;
    [Tooltip("จำนวนยุงที่เจาะพร้อมกันได้สูงสุด")]
    public int maxPiercersCap = 5;

    [Tooltip("โอกาสเจาะที่เพิ่มขึ้นต่อบอส 1 ตัว (0.04 = +4%)")]
    public float pierceChancePerBoss = 0.04f;
    [Range(0f, 1f)] public float maxPierceChance = 0.5f;

    [Tooltip("เวลาพักระหว่างยุงเจาะ (global) ที่ลดลงต่อบอส 1 ตัว (วินาที)")]
    public float globalCooldownReductionPerBoss = 0.5f;
    public float minGlobalCooldown = 1f;

    [Tooltip("เวลาที่ยุงใช้เจาะกระจกที่ลดลงต่อบอส 1 ตัว (เหลือเวลาให้ผู้เล่นตีน้อยลง)")]
    public float pierceDurationReductionPerBoss = 0.3f;
    public float minPierceDuration = 1.5f;

    [Tooltip("ยุงที่อยู่ในฉากพร้อมกันได้เพิ่มกี่ตัวต่อบอส 1 ตัว")]
    public int extraMaxMosquitoesPerBoss = 1;

    [Tooltip("ยุงเกิดถี่ขึ้นต่อบอส 1 ตัว (วินาที)")]
    public float spawnIntervalReductionPerBoss = 0.15f;
    public float minSpawnInterval = 0.8f;

    private float spawnTimer;
    private Camera mainCamera;
    private int bossesDefeated;

    /// <summary>จำนวนบอสที่ฆ่าไปแล้วในรอบนี้</summary>
    public int BossesDefeated => bossesDefeated;

    private float CurrentSpawnInterval =>
        scaleWithBosses
            ? Mathf.Max(minSpawnInterval, spawnInterval - bossesDefeated * spawnIntervalReductionPerBoss)
            : spawnInterval;

    private int CurrentMaxMosquitoes =>
        scaleWithBosses
            ? maxMosquitoes + bossesDefeated * extraMaxMosquitoesPerBoss
            : maxMosquitoes;

    // ใช้ Awake/OnDestroy แทน OnEnable/OnDisable
    // เพราะ BossSpawner ปิด spawner นี้ระหว่างสู้บอส (OnDisable จะถูกเรียก)
    // ถ้าเลิกฟังตอนนั้น จะพลาดสัญญาณตอนบอสตาย
    private void Awake()
    {
        bossesDefeated = 0; // เริ่มรอบใหม่ = เริ่มนับใหม่
        BossMosquito.AnyDefeated += HandleBossDefeated;
    }

    private void OnDestroy()
    {
        BossMosquito.AnyDefeated -= HandleBossDefeated;
    }

    private void HandleBossDefeated(BossMosquito boss)
    {
        bossesDefeated++;

        if (!scaleWithBosses)
            return;

        Debug.Log($"[Difficulty] บอสตาย {bossesDefeated} ตัว | " +
                  $"เจาะพร้อมกันได้ {CurrentMaxPiercers()} ตัว");

        ProgressHUD.Toast($"Danger up!  {CurrentMaxPiercers()} mosquitoes can pierce at once");
    }

    private int CurrentMaxPiercers(int basePiercers = 1)
    {
        return Mathf.Min(maxPiercersCap, basePiercers + bossesDefeated * extraPiercersPerBoss);
    }

    void Start()
    {
        mainCamera = Camera.main;

        if (mainCamera == null)
        {
            Debug.LogError("MosquitoSpawner: ไม่พบ Main Camera!");
            enabled = false;
            return;
        }

        // ถ้าเริ่มเกมมาแล้วบอสอยู่ ก็ไม่ต้องเสก
        if (!BossSpawner.SpawningPaused)
            SpawnMosquito();

        spawnTimer = CurrentSpawnInterval;
    }

    void Update()
    {
        if (mosquitoPrefab == null)
            return;

        // ระหว่างสู้บอส หยุดเสกยุงทั้งหมด
        // รีเซ็ตเวลาไว้ด้วย เพื่อให้มีช่วงพักหลังบอสตายก่อนยุงเริ่มเกิดใหม่
        if (BossSpawner.SpawningPaused)
        {
            spawnTimer = CurrentSpawnInterval;
            return;
        }

        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            int count = FindObjectsByType<Mosquito>(
                FindObjectsSortMode.None
            ).Length;

            if (count < CurrentMaxMosquitoes)
                SpawnMosquito();

            spawnTimer = CurrentSpawnInterval;
        }
    }

    void SpawnMosquito()
    {
        float zDistance = Mathf.Abs(
            mainCamera.transform.position.z
        );

        Vector3 bottomLeft = mainCamera.ViewportToWorldPoint(
            new Vector3(0f, 0f, zDistance)
        );

        Vector3 topRight = mainCamera.ViewportToWorldPoint(
            new Vector3(1f, 1f, zDistance)
        );

        Vector3 spawnPosition;

        int side = Random.Range(0, 4);

        switch (side)
        {
            case 0:
                spawnPosition = new Vector3(
                    bottomLeft.x - 0.5f,
                    Random.Range(bottomLeft.y, topRight.y),
                    0f
                );
                break;

            case 1:
                spawnPosition = new Vector3(
                    topRight.x + 0.5f,
                    Random.Range(bottomLeft.y, topRight.y),
                    0f
                );
                break;

            case 2:
                spawnPosition = new Vector3(
                    Random.Range(bottomLeft.x, topRight.x),
                    bottomLeft.y - 0.5f,
                    0f
                );
                break;

            default:
                spawnPosition = new Vector3(
                    Random.Range(bottomLeft.x, topRight.x),
                    topRight.y + 0.5f,
                    0f
                );
                break;
        }

        GameObject mosquitoObject = Instantiate(
            mosquitoPrefab,
            spawnPosition,
            Quaternion.identity
        );

        Mosquito mosquito = mosquitoObject.GetComponent<Mosquito>();

        if (mosquito != null)
        {
            bool special = Random.value < specialChance;
            mosquito.Setup(special);

            // ยุงทองไม่เจาะกระจก จึงไม่ต้องปรับความยาก
            if (!special)
                ApplyDifficulty(mosquito);
        }
        else
        {
            Debug.LogError(
                "Mosquito Prefab ต้องมี Mosquito.cs!"
            );
        }
    }

    /// <summary>
    /// ปรับค่าการเจาะกระจกของยุงตัวใหม่ตามจำนวนบอสที่ฆ่าไปแล้ว
    /// ใช้ค่าจาก Prefab เป็นฐาน แล้วบวก/ลบตามจำนวนบอส
    /// </summary>
    private void ApplyDifficulty(Mosquito mosquito)
    {
        if (!scaleWithBosses || bossesDefeated <= 0)
            return;

        int b = bossesDefeated;

        // เจาะพร้อมกันได้มากขึ้น
        mosquito.maxPiercingAtOnce = CurrentMaxPiercers(mosquito.maxPiercingAtOnce);

        // เจาะบ่อยขึ้น
        mosquito.pierceChance = Mathf.Min(
            maxPierceChance,
            mosquito.pierceChance + b * pierceChancePerBoss
        );

        // พักระหว่างเจาะสั้นลง
        mosquito.globalPierceCooldown = Mathf.Max(
            minGlobalCooldown,
            mosquito.globalPierceCooldown - b * globalCooldownReductionPerBoss
        );

        // เจาะเร็วขึ้น (ผู้เล่นมีเวลาตีก่อนกระจกโดนน้อยลง)
        mosquito.pierceDuration = Mathf.Max(
            minPierceDuration,
            mosquito.pierceDuration - b * pierceDurationReductionPerBoss
        );
    }
}
