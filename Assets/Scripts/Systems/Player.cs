using System;
using System.Collections.Generic;
using SimpleInputNamespace;
using UnityEditor;
using UnityEngine;

public class Player : MonoBehaviour
{
    [Header("Events")]
    public static Action<GameObject> UnitsListUpdate;

    [Header("Spawning parameters")]
    [SerializeField] private GameObject soldierPrefab;
    [SerializeField] private Transform unitsRoot;
    [SerializeField] public Vector3 startingSpawnPos;
    [SerializeField] private Quaternion startingRotation;
    [SerializeField] private int startingAmountOfUnits;


    // parameters for spawning units in a grid
    [SerializeField] private Vector2 gridSpacing = new Vector2(1, 1);
    [SerializeField] private int gridSize = 4;


    [Header("Movement parameters")]
    [SerializeField] private string horizontalAxis;
    [SerializeField] private Joystick joystick;
    [SerializeField] private Vector3 directionOfUnitMovement;
    [Tooltip("This is the speed at which the player moves the center of its units. The units themselves will move towards this center at unitSpeed.")]
    [SerializeField] private float controlSpeed;
    [SerializeField] private float unitSpeed;
    [SerializeField] private Vector2 movementLimits;

    private List<GameObject> managedUnits = new List<GameObject>();
    private Transform centerOfUnits;

    [Header("Debug")]

    [SerializeField] private float GetAxisSensitivity = 20f;

    [SerializeField] private float GetAxisDeadZone = 0.025f;

    [SerializeField] private bool GetAxisSnapValue = true;

    [SerializeField] private bool GetAxisTimeScaleDependent = true;

    void Start()
    {
        centerOfUnits = new GameObject("Center of Player Units").transform;
    }

    // Update is called once per frame
    void Update()
    {
        SimpleInput.GetAxisSensitivity = GetAxisSensitivity;
        SimpleInput.GetAxisSnapValue = GetAxisSnapValue;
        SimpleInput.GetAxisDeadZone = GetAxisDeadZone;
        SimpleInput.GetAxisTimeScaleDependent = GetAxisTimeScaleDependent;

        if (GameManager.Instance && GameManager.Instance.GameStarted && !GameManager.Instance.GamePaused)
            MoveUnits(SimpleInput.GetAxis("Horizontal"));

    }


    #region public methods

    [ContextMenu("Load initial Units")]
    public void LoadInitialUnits()
    {
        for (int i = 0; i < startingAmountOfUnits; i++)
        {
            UnitSpawning();
        }

        centerOfUnits.position = startingSpawnPos;

    }

    public Vector3 GetCenterOfPlayerUnits()
    {
        if (centerOfUnits != null)
            return centerOfUnits.position;
        return Vector3.zero;
    }

    #endregion


    #region private methods

    private void MoveUnits(float input)
    {
        float direction = SignOf(input);
        centerOfUnits.Translate(directionOfUnitMovement * controlSpeed * direction * Time.deltaTime);
        foreach (var unit in managedUnits)
        {
            float step = unitSpeed * Time.deltaTime; // calculate distance to move
            unit.transform.position = Vector3.MoveTowards(unit.transform.position, centerOfUnits.position, step);
        }
    }

    private void UnitSpawning()
    {

        var newBasicUnit = SpawnBasicUnit();

        RegisterUnitWithMovementSystem(newBasicUnit);

    }

    private void RegisterUnitWithMovementSystem(GameObject go)
    {
        managedUnits.Add(go);

        UnitsListUpdate?.Invoke(go);
    }

    private GameObject SpawnBasicUnit()
    {

        Vector3 pos = GetSpawnPosition(GridSpawnApproach);

        PoolManager.Instance.root = unitsRoot;
        var newBasicEnemy = PoolManager.SpawnObject(soldierPrefab, pos, startingRotation);

        return newBasicEnemy;
    }

    private Vector3 GetSpawnPosition(Func<Vector3> spawnGenerationApproach)
    {
        return spawnGenerationApproach();
    }

    private Vector3 GridSpawnApproach()
    {
        int row = 0;
        int collumn = 0;

        row = managedUnits.Count / gridSize;
        collumn = managedUnits.Count - (row * gridSize);


        Vector3 spawnPos = startingSpawnPos + new Vector3(collumn * gridSpacing.x, 0, row * gridSpacing.y);

        // since I expect spawnTransform to be in a horizontal center, shift the whole thing to the left for half its width
        spawnPos -= new Vector3((float)gridSize * gridSpacing.x / 2, 0, 0);
        return spawnPos;
    }

    private float SignOf(float num)
    {
        if (Mathf.Approximately(0f, num))
            return 0;

        return Mathf.Sign(num);
    }


#if UNITY_EDITOR
    [Header("Debugging stuff")]
    [SerializeField] private Color unitsCenter_color;
    [SerializeField] private Vector3 unitsCenter_label_offset;
    [SerializeField] private int unitsCenter_label_size;
    [SerializeField] private string unitsCenter_label_text;
    [SerializeField] private Vector3 unitsCenterBox_size;
    [Space(10)]
    [SerializeField] private string centerOfUnits_label_text;
    [SerializeField] private Vector3 centerOfUnits_label_offset;
    [SerializeField] private Color centerOfUnits_color;
    [SerializeField] private Vector3 centerOfUnitsBox_size;

    private void OnDrawGizmos()
    {
        Gizmos.color = unitsCenter_color;
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = unitsCenter_label_size;
        Handles.Label(startingSpawnPos + unitsCenter_label_offset, unitsCenter_label_text, style);
        Gizmos.DrawCube(startingSpawnPos, new Vector3(unitsCenterBox_size.x, unitsCenterBox_size.y, unitsCenterBox_size.z));

        if(centerOfUnits != null){
            Gizmos.color = centerOfUnits_color;
            Handles.Label(centerOfUnits.position + centerOfUnits_label_offset, centerOfUnits_label_text, style);
            Gizmos.DrawCube(centerOfUnits.position, new Vector3(centerOfUnitsBox_size.x, centerOfUnitsBox_size.y, centerOfUnitsBox_size.z));
        }

    }

#endif

    #endregion
}

#if UNITY_EDITOR
[CustomEditor(typeof(Player))]
public class PlayerDebuggerEditor : Editor
{
    // Draw lines between a chosen GameObject
    // and a selection of added GameObjects

    void OnSceneGUI()
    {
        // Get the chosen GameObject
        Player t = target as Player;

        if (t == null)
            return;

        EditorGUI.BeginChangeCheck();
        // Grab the center of the parent
        Vector3 newTargetPosition = Handles.PositionHandle(t.startingSpawnPos, Quaternion.identity);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(t, "Change Look At Target Position");
            t.startingSpawnPos = newTargetPosition;
        }

    }

}
#endif
