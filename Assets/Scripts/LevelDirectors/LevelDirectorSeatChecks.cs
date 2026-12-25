using System.Collections;
using UnityEngine;

/// <summary>
/// Internal seat-condition monitor for LevelDirector. Polls SeatManager each
/// frame and fires the UnityEvents configured on each SceneData's seatChecks.
/// Not a MonoBehaviour - ticked by the owning LevelDirector's Update.
/// </summary>
internal class SeatConditionMonitor
{
    private readonly LevelDirector director;

    public SeatConditionMonitor(LevelDirector director)
    {
        this.director = director;
    }

    /// <summary>
    /// Checks all seat conditions for the active scene and triggers UnityEvents when conditions are met.
    /// </summary>
    public void Check()
    {
        if (director.sceneDataList == null || director.sceneDataList.Count == 0)
            return;

        // Check all scenes for seat checks (allows checks to work even before scene execution)
        foreach (SceneData sceneData in director.sceneDataList)
        {
            if (sceneData?.seatChecks == null)
                continue;

            foreach (SeatCheckData check in sceneData.seatChecks)
            {
                if (check == null)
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
                if (check.trigger == SeatCheckTrigger.PlayerSits || check.trigger == SeatCheckTrigger.PlayerStands)
                {
                    if (isCurrentlySeated != wasSeated)
                    {
                        Debug.Log($"[LevelDirector] Seat state changed for '{check.description}': wasSeated={wasSeated}, isCurrentlySeated={isCurrentlySeated}");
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
    /// Resets all seat check states (useful for scene reloads or debugging).
    /// </summary>
    public void Reset()
    {
        if (director.sceneDataList == null)
            return;

        foreach (SceneData sceneData in director.sceneDataList)
        {
            if (sceneData?.seatChecks == null)
                continue;

            foreach (SeatCheckData check in sceneData.seatChecks)
            {
                if (check != null)
                {
                    check.hasTriggered = false;
                    check.wasSeated = false;
                    check.wasSeatedInitialized = false;
                }
            }
        }

        Debug.Log("[LevelDirector] All seat checks reset");
    }

    /// <summary>
    /// Determines if the character specified in the check is currently seated.
    /// </summary>
    private bool IsCharacterSeated(SeatCheckData check)
    {
        GameObject characterToCheck = null;

        switch (check.trigger)
        {
            case SeatCheckTrigger.PlayerSits:
            case SeatCheckTrigger.PlayerStands:
                // Use serialized Player field, but fall back to tag search if null
                characterToCheck = director.Player;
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
            Debug.LogWarning("[LevelDirector] IsSpecificCharacterSeated: character is null");
            return false;
        }

        SeatManager seatManager = SeatManager.Instance;
        if (seatManager == null)
        {
            Debug.LogWarning("[LevelDirector] IsSpecificCharacterSeated: SeatManager.Instance is null");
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
                Debug.Log($"[LevelDirector] Character '{character.name}' is seated on seat index {seat.SeatIndex}");
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Handles when a character sits down.
    /// </summary>
    private void HandleCharacterSat(SeatCheckData check)
    {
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

        Debug.Log($"[LevelDirector] Seat check triggered: {check.description}");
        check.hasTriggered = true;

        // Invoke UnityEvent
        check.onSeated?.Invoke();

        // Handle scene transitions
        HandleSceneTransition(check);
    }

    /// <summary>
    /// Handles when a character stands up.
    /// </summary>
    private void HandleCharacterStood(SeatCheckData check)
    {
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

        Debug.Log($"[LevelDirector] Seat check triggered (stand): {check.description}");

        // Invoke UnityEvent
        check.onVacated?.Invoke();

        // Note: We don't set hasTriggered for stand events as they can happen multiple times
        // unless triggerOnce is explicitly set
        if (check.triggerOnce)
        {
            check.hasTriggered = true;
        }
    }

    /// <summary>
    /// Handles scene transitions after a seat check is satisfied.
    /// </summary>
    private void HandleSceneTransition(SeatCheckData check)
    {
        if (check == null)
            return;

        if (check.transitionDelay > 0)
        {
            director.StartCoroutine(DelayedSceneTransition(check));
        }
        else
        {
            ExecuteTransition(check);
        }
    }

    private IEnumerator DelayedSceneTransition(SeatCheckData check)
    {
        yield return new WaitForSeconds(check.transitionDelay);
        ExecuteTransition(check);
    }

    private void ExecuteTransition(SeatCheckData check)
    {
        if (check.executeNextSceneOnComplete)
        {
            Debug.Log($"[LevelDirector] Executing next scene after seat check: {check.description}");
            director.ExecuteNextScene();
        }
    }
}
