using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

public class LevelGenerationManager : MonoBehaviour
{
    [Header("Spawning parameters")]
    [SerializeField] private GameObject gate;
    [SerializeField] private GameObject basicEnemyPrefab;
    [SerializeField] private float basicEnemyRadius;
    [SerializeField] private GameObject bossEnemyPrefab;
    [SerializeField] private float bossEnemyRadius;
    [SerializeField] private Transform spawnTransform;
    [SerializeField] private Quaternion startingRotation;
    [SerializeField] private int startingAmountOfUnits;
    [SerializeField] private int minAmountOfUnits;
    [SerializeField] private Range spawnFluctuationRangeX;
    [SerializeField] private Range spawnFluctuationRangeY;

    // parameters for spawning units in a grid
    [SerializeField] private Vector2 gridSpacing = new Vector2(1, 1);
    [SerializeField] private int collumnCount = 4;

    [Header("Movement parameters")]
    [SerializeField] private Vector3 directionOfUnitMovement;
    [SerializeField] private float unitSpeed;
    [Tooltip("The positon where the parent of all the distant units returns to after going too far")]
    [SerializeField] private Vector3 resetPosition;
    [Tooltip("The amount of units that are considered close to the player and move by different logic from the rest")]
    [SerializeField] private int closeUnitsCount;
    [SerializeField] private float chasePlayerThreshold;


    [Header("Animation parameters")]
    [SerializeField] private float baseEnemyUnitAnimationSpeed;


    private List<GameObject> managedUnits = new List<GameObject>();
    private int collumnIterator;
    private Transform lastEnemyUnitSpawned;
    // we move the distant units by moving their parent, thus not having to cycle through hundreds or thousands of units
    private Transform distantUnitsParent;
    private Transform closeUnitsParent;
    private Transform tempParent;

    [Serializable]
    internal struct Range
    {
        public float min;
        public float max;
    }

    // [Header("Debug parameters")]

    private void Start()
    {

        distantUnitsParent = new GameObject().transform;
        distantUnitsParent.name = "Distant Units Parent";
        distantUnitsParent.position = resetPosition;

        tempParent = new GameObject().transform;
        tempParent.name = "Temp Parent";
        tempParent.position = resetPosition;

        closeUnitsParent = new GameObject().transform;
        closeUnitsParent.name = "Close Units Parent";
        closeUnitsParent.position = resetPosition;



    }

    // Update is called once per frame
    void Update()
    {

        if (GameManager.Instance.GameStarted && !GameManager.Instance.GamePaused)
        {
            UnitSpawning();

            UnitMovement();

        }

    }

    #region public methods

    public void PreloadEverything()
    {
        PreloadEnemyUnits();
        // PreloadGates();
    }

    [ContextMenu("Load initial Units")]
    public void LoadInitialUnits()
    {
        lastEnemyUnitSpawned = spawnTransform;
        UnitSpawning();

    }

    public void LoadInitialGates()
    {
        // throw new NotImplementedException();
    }

    public bool IsUnitHit(Vector3 projectilePos, out GameObject unitHit)
    {

        foreach (var unit in managedUnits)
        {
            if (Vector2.Distance(new Vector2(projectilePos.x, projectilePos.z), new Vector2(unit.transform.position.x, unit.transform.position.z)) <= basicEnemyRadius)
            {
                unitHit = unit;
                return true;
            }

        }

        unitHit = null;
        return false;
    }

    public void KillUnit(GameObject unitToKill)
    {
        managedUnits.Remove(unitToKill);
        PoolManager.ReleaseObject(unitToKill);

        //refill the closeUnits list
        managedUnits[closeUnitsCount - 1].transform.SetParent(closeUnitsParent);

    }

    #endregion

    #region private methods


    private void UnitSpawning()
    {
        while (managedUnits.Count < minAmountOfUnits)
        {

            var newBasicUnit = SpawnBasicUnit();

            // assign random animation starting point
            newBasicUnit.GetComponent<Animator>().Play("Charge", 0, Random.Range(0f, 1f));

            // change animation speed
            newBasicUnit.GetComponent<Animator>().speed = baseEnemyUnitAnimationSpeed;

            RegisterUnitWithEnemyMovementSystem(newBasicUnit);

            if (managedUnits.Count < closeUnitsCount)
            {
                newBasicUnit.transform.SetParent(closeUnitsParent);
            }
        }

    }

    private GameObject SpawnBasicUnit()
    {

        Vector3 pos = GetSpawnPosition(GridSpawnWithSmallFluctuationsSpawnApproach);

        PoolManager.Instance.root = distantUnitsParent;
        var newBasicEnemy = PoolManager.SpawnObject(basicEnemyPrefab, pos, startingRotation);

        return newBasicEnemy;
    }

    private void RegisterUnitWithEnemyMovementSystem(GameObject gameObject)
    {
        managedUnits.Add(gameObject);
    }

    /// <summary>
    /// Could be a good place for optimization (spatial partitioning)
    /// </summary>
    private void UnitMovement()
    {
        DistantUnitsMovement();

        SortUnits();

        CloseUnitsMovement();

    }

    private void DistantUnitsMovement()
    {

        distantUnitsParent.Translate(directionOfUnitMovement.normalized * unitSpeed * Time.deltaTime, Space.World);

        ResetParentPosition();

    }

    private void CloseUnitsMovement()
    {


    }

    private void SortUnits()
    {


    }

    private void ResetParentPosition()
    {
        if (distantUnitsParent.position.z <= 0)
        {
            Debug.Log("Reset Parent Position!");
            // unparent the units, reset parent's position back to beggining, and then reparent the units
            for (int i = 0; i < distantUnitsParent.childCount; i++)
            {
                distantUnitsParent.GetChild(i).parent = tempParent;
                i = 0;
            }

            distantUnitsParent.position = resetPosition;

            for (int i = 0; i < tempParent.childCount; i++)
            {
                tempParent.GetChild(i).parent = distantUnitsParent;
                i = 0;
            }
        }
    }

    private void PreloadEnemyUnits()
    {
        PoolManager.WarmPool(basicEnemyPrefab, startingAmountOfUnits);
    }

    private void PreloadGates()
    {
        PoolManager.WarmPool(gate, startingAmountOfUnits);
    }

    private Vector3 GetSpawnPosition(Func<int, Vector2, Vector3> spawnGenerationApproach)
    {
        return spawnGenerationApproach(collumnCount, gridSpacing);
    }

    private Vector3 GridSpawnWithSmallFluctuationsSpawnApproach(int collumnCount, Vector2 gridSpacing)
    {
        int collumn = 0;


        collumnIterator = collumnIterator % collumnCount;
        collumn = collumnIterator;
        collumnIterator++;


        Vector3 spawnPos = new Vector3(collumn * gridSpacing.x, 0, lastEnemyUnitSpawned.position.z + gridSpacing.y);

        // needed for math to spawn new units right behind the last units since they will be moving
        if (collumn == 0 && managedUnits.Count > 0)
            lastEnemyUnitSpawned = managedUnits[^1].transform;

        // add small fluctuation to the position so it doesn't look like a grid
        spawnPos += new Vector3(Random.Range(spawnFluctuationRangeX.min, spawnFluctuationRangeX.max), 0, Random.Range(spawnFluctuationRangeY.min, spawnFluctuationRangeY.max));

        // since I expect spawnTransform to be in a horizontal center, shift the whole thing to the left for half its width
        spawnPos -= new Vector3((float)collumnCount * gridSpacing.x / 2, 0, 0);
        return spawnPos;
    }

    private Vector3 GridSpawnApproach(int collumnCount, Vector2 gridSpacing)
    {
        int collumn = 0;

        collumnIterator = collumnIterator % collumnCount;
        collumn = collumnIterator;

        collumnIterator++;

        Vector3 spawnPos = new Vector3(collumn * gridSpacing.x, 0, lastEnemyUnitSpawned.position.z + gridSpacing.y);

        // needed for math to spawn new units right behind the last units since they will be moving
        if (collumn == 0 && managedUnits.Count > 0)
            lastEnemyUnitSpawned = managedUnits[^1].transform;

        // since I expect spawnTransform to be in a horizontal center, shift the whole thing to the left for half its width
        spawnPos -= new Vector3((float)collumnCount * gridSpacing.x / 2, 0, 0);
        return spawnPos;
    }

    #endregion

#if UNITY_EDITOR
    [Header("Debugging stuff")]
    [SerializeField] private Color unitBase_color;
    [SerializeField] private Vector3 unitBase_box_size;

    [SerializeField] private Color chasePlayerThreshold_color;
    [SerializeField] private Vector3 chasePlayerThreshold_box_size;
    [SerializeField] private Vector3 chasePlayerThreshold_label_offset;
    [SerializeField] private string chasePlayerThreshold_label_text;

    [SerializeField] private Color resetPosition_color;
    [SerializeField] private Vector3 resetPosition_box_size;
    [SerializeField] private Vector3 resetPosition_label_offset;
    [SerializeField] private string resetPosition_label_text;

    private void OnDrawGizmosSelected()
    {
        // Gizmos.color = unitBase_color;
        // foreach (var unit in managedUnits)
        // {
        //     Gizmos.DrawWireCube(unit.transform.position, unitBase_box_size);
        // }

        //
        // Gizmos.color = chasePlayerThreshold_color;
        // Gizmos.DrawWireCube(new Vector3(0, 0, chasePlayerThreshold), chasePlayerThreshold_box_size);
        // Handles.Label(new Vector3(0, 0, chasePlayerThreshold) + chasePlayerThreshold_label_offset, chasePlayerThreshold_label_text);

        //
        Gizmos.color = resetPosition_color;
        Gizmos.DrawWireCube(new Vector3(0, 0, resetPosition.z), resetPosition_box_size);
        Handles.Label(new Vector3(0, 0, resetPosition.z) + resetPosition_label_offset, resetPosition_label_text);

    }
#endif
}
