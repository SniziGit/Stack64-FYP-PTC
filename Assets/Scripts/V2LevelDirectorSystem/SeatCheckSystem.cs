using UnityEngine;
using System.Collections.Generic;
using LevelDirectorSystem;

/// <summary>
/// System for monitoring seat occupancy and triggering events based on seat state changes.
/// Works with SceneSequencer to enable branching narratives based on player/NPC seating choices.
/// </summary>
public class SeatCheckSystem : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private LevelDirectorConfig config;

    [Header("References")]
    [SerializeField] private GameObject player;

    [Header("Scene Data")]
    [SerializeField] private List<SceneDataSO> sceneDataList = new List<SceneDataSO>();

    [Header("Events")]
    public System.Action<object> OnSeatCheckTriggered;

    private void Awake()
    {
        // Load default config if not assigned
        if (config == null)
        {
            config = Resources.Load<LevelDirectorConfig>("LevelDirectorConfig");
        }
    }

    private void Update()
    {
        CheckSeatConditions();
    }

    /// <summary>
    /// Checks all seat conditions for all scenes and triggers UnityEvents when conditions are met.
    /// </summary>
    private void CheckSeatConditions()
    {
        if (sceneDataList == null || sceneDataList.Count == 0)
            return;

        // Check all scenes for seat checks (allows checks to work even before scene execution)
        foreach (SceneDataSO sceneData in sceneDataList)
        {
            if (sceneData?.seatChecks == null)
                continue;

            foreach (var checkObj in sceneData.seatChecks)
            {
                if (checkObj == null || !(checkObj is SeatCheckData check))
                    continue;

                // Skip if already triggered and triggerOnce is enabled
                if (check.triggerOnce && check.hasTriggered)
                    continue;

                bool isCurrentlySeated = IsCharacterSeated(check);

                // Initialize wasSeated on first check to prevent false triggers
                if (!check.wasSeatedInitialized)
                {
                    check.wasSeated = isCurrentlySeated;
                    check.wasSeatedInitialized = true;
                    continue; // Skip triggering on initialization
                }

                bool wasSeated = check.wasSeated;
                check.wasSeated = isCurrentlySeated;

                // Debug logging for player seat checks
                if (config != null && config.logSeatChecks)
                {
                    if (check.trigger == SeatCheckTrigger.PlayerSits || check.trigger == SeatCheckTrigger.PlayerStands)
                    {
                        if (isCurrentlySeated != wasSeated)
                        {
                            Debug.Log($"[SeatCheckSystem] Seat state changed for '{check.description}': wasSeated={wasSeated}, isCurrentlySeated={isCurrentlySeated}");
                        }
                    }
                }

                // Detect state changes
                if (!wasSeated && isCurrentlySeated)
                {
                    // Character just sat down
                    HandleCharacterSat(check);
                }
                else if (wasSeated && !isCurrentlySeated)
                {
                    // Character just stood up
                    HandleCharacterStood(check);
                }
            }
        }
    }

    /// <summary>
    /// Determines if the character specified in the check is currently seated.
    /// </summary>
    private bool IsCharacterSeated(object checkObj)
    {
        if (!(checkObj is SeatCheckData check))
            return false;
        GameObject characterToCheck = null;

        switch (check.trigger)
        {
            case SeatCheckTrigger.PlayerSits:
            case SeatCheckTrigger.PlayerStands:
                // Use serialized Player field, but fall back to tag search if null
                characterToCheck = player;
                if (characterToCheck == null)
                    characterToCheck = GameObject.FindGameObjectWithTag("Player");
                break;

            case SeatCheckTrigger.SpecificCharacterSits:
            case SeatCheckTrigger.SpecificCharacterStands:
                characterToCheck = check.character;
                break;

            case SeatCheckTrigger.AnyCharacterSits:
            case SeatCheckTrigger.AnyCharacterStands:
                // For "any" checks, we need to check all characters in the scene
                return IsAnyCharacterSeated(check.seatObject);
        }

        if (characterToCheck == null)
            return false;

        return IsSpecificCharacterSeated(characterToCheck, check.seatObject);
    }

    /// <summary>
    /// Checks if any character is seated on the specified seat (or any seat if seatObject is null).
    /// </summary>
    private bool IsAnyCharacterSeated(GameObject seatObject)
    {
        SeatManager seatManager = SeatManager.Instance;
        if (seatManager == null)
            return false;

        foreach (SeatManager.Seat seat in seatManager.Seats)
        {
            if (seat == null || !seat.IsOccupied)
                continue;

            // If specific seat object is provided, only check that seat
            if (seatObject != null)
            {
                SitInteraction bench = seat.Bench;
                if (bench == null)
                    continue;

                // Check if this seat belongs to the specified seat object
                Transform seatTransform = bench.GetSeatPosition(seat.SeatIndex);
                if (seatTransform != null && seatTransform.gameObject == seatObject)
                {
                    return true;
                }
            }
            else
            {
                // No specific seat - any occupied seat counts
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Checks if a specific character is seated on the specified seat (or any seat if seatObject is null).
    /// </summary>
    private bool IsSpecificCharacterSeated(GameObject character, GameObject seatObject)
    {
        if (character == null)
        {
            Debug.LogWarning("[SeatCheckSystem] IsSpecificCharacterSeated: character is null");
            return false;
        }

        SeatManager seatManager = SeatManager.Instance;
        if (seatManager == null)
        {
            Debug.LogWarning("[SeatCheckSystem] IsSpecificCharacterSeated: SeatManager.Instance is null");
            return false;
        }

        foreach (SeatManager.Seat seat in seatManager.Seats)
        {
            if (seat == null || seat.Occupant != character)
                continue;

            // If specific seat object is provided, verify it's the correct seat
            if (seatObject != null)
            {
                SitInteraction bench = seat.Bench;
                if (bench == null)
                    continue;

                Transform seatTransform = bench.GetSeatPosition(seat.SeatIndex);
                if (seatTransform != null && seatTransform.gameObject == seatObject)
                {
                    return true;
                }
            }
            else
            {
                // No specific seat - character is seated on any seat
                if (config != null && config.logSeatChecks)
                    Debug.Log($"[SeatCheckSystem] Character '{character.name}' is seated on seat index {seat.SeatIndex}");
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Handles when a character sits down.
    /// </summary>
    private void HandleCharacterSat(object checkObj)
    {
        if (!(checkObj is SeatCheckData check))
            return;
        if (check == null)
            return;

        // Check if this trigger type matches
        bool shouldTrigger = false;
        switch (check.trigger)
        {
            case SeatCheckTrigger.PlayerSits:
            case SeatCheckTrigger.AnyCharacterSits:
                shouldTrigger = true;
                break;
            case SeatCheckTrigger.SpecificCharacterSits:
                shouldTrigger = check.character != null;
                break;
        }

        if (!shouldTrigger)
            return;

        if (config != null && config.logSeatChecks)
            Debug.Log($"[SeatCheckSystem] Seat check triggered: {check.description}");

        check.hasTriggered = true;

        // Invoke UnityEvent
        check.onSeated?.Invoke();

        // Notify listeners
        OnSeatCheckTriggered?.Invoke(check);
    }

    /// <summary>
    /// Handles when a character stands up.
    /// </summary>
    private void HandleCharacterStood(object checkObj)
    {
        if (!(checkObj is SeatCheckData check))
            return;
        if (check == null)
            return;

        // Check if this trigger type matches
        bool shouldTrigger = false;
        switch (check.trigger)
        {
            case SeatCheckTrigger.PlayerStands:
            case SeatCheckTrigger.AnyCharacterStands:
                shouldTrigger = true;
                break;
            case SeatCheckTrigger.SpecificCharacterStands:
                shouldTrigger = check.character != null;
                break;
        }

        if (!shouldTrigger)
            return;

        if (config != null && config.logSeatChecks)
            Debug.Log($"[SeatCheckSystem] Seat check triggered (stand): {check.description}");

        // Invoke UnityEvent
        check.onVacated?.Invoke();

        // Note: We don't set hasTriggered for stand events as they can happen multiple times
        // unless triggerOnce is explicitly set
        if (check.triggerOnce)
        {
            check.hasTriggered = true;
        }

        // Notify listeners
        OnSeatCheckTriggered?.Invoke(check);
    }

    /// <summary>
    /// Resets all seat check states (useful for scene reloads or debugging).
    /// </summary>
    public void ResetSeatChecks()
    {
        if (sceneDataList == null)
            return;

        foreach (SceneDataSO sceneData in sceneDataList)
        {
            if (sceneData?.seatChecks == null)
                continue;

            foreach (var checkObj in sceneData.seatChecks)
            {
                if (checkObj is SeatCheckData check)
                {
                    check.ResetRuntimeState();
                }
            }
        }

        if (config != null && config.logSeatChecks)
            Debug.Log("[SeatCheckSystem] All seat checks reset");
    }

    #region Configuration Methods

    public void SetConfig(LevelDirectorConfig newConfig)
    {
        config = newConfig;
    }

    public void SetPlayer(GameObject newPlayer)
    {
        player = newPlayer;
    }

    #endregion

    #region Public Utility Methods

    public void AddSceneData(SceneDataSO sceneData)
    {
        sceneDataList.Add(sceneData);
    }

    public void RemoveSceneData(int index)
    {
        if (index >= 0 && index < sceneDataList.Count)
        {
            sceneDataList.RemoveAt(index);
        }
    }

    public void ClearSceneData()
    {
        sceneDataList.Clear();
    }

    public SceneDataSO GetSceneData(int index)
    {
        if (index >= 0 && index < sceneDataList.Count)
        {
            return sceneDataList[index];
        }
        return null;
    }

    public int SceneCount => sceneDataList.Count;

    #endregion
}
