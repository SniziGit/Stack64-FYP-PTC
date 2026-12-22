using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro.EditorUtilities;
using UnityEditor.EditorTools;

public class MRTLineUpMiniGame : MiniGameBase
{
    [Header("Mini Game Specific UI References")]
    [SerializeField] private TMP_Text instructionsText;

    [Header("Mini Game Specific GameObject References/Settings")]
    [SerializeField] private GameObject[] door1;
    [SerializeField] private float doorMoveSpeed = 1.5f;
    [SerializeField] private float doorMoveDistance = 3f;
    [SerializeField] private GameObject[] NPCSetStandingWaypoints;
    [SerializeField] private GameObject[] NPCSpawnpoints;
    [SerializeField] private GameObject NPCCrowdingWaypoint;
    [SerializeField] private GameObject[] NPC;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        base.Start();
        OnTimeUp += HandleTimeUp;
        StartCoroutine(StartMinigameSequence());
    }

    // Update is called once per frame
    protected override void Update()
    {
        base.Update();
    }

    private IEnumerator StartMinigameSequence()
    {
        yield return new WaitForSeconds(4f);

        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        StartMinigame();
    }

    private void HandleTimeUp()
    {
        StartCoroutine(MoveDoorsApart());
    }

    private IEnumerator MoveDoorsApart()
    {
        var doors = door1?.Where(d => d != null).ToArray();
        if (doors == null || doors.Length < 2) yield break;

        Vector3 sum = Vector3.zero, min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
        foreach (var door in doors)
        {
            Vector3 pos = door.transform.position;
            sum += pos;
            min = Vector3.Min(min, pos);
            max = Vector3.Max(max, pos);
        }

        Vector3 axis = (max - min).normalized;
        if (axis == Vector3.zero) yield break;

        Vector3 centroid = sum / doors.Length;
        float halfDistance = doorMoveDistance * 0.5f;
        var targets = doors.Select((d, i) =>
        {
            float side = Vector3.Dot(d.transform.position - centroid, axis);
            if (Mathf.Approximately(side, 0f)) side = i % 2 == 0 ? 1f : -1f;
            return d.transform.position + axis * Mathf.Sign(side) * halfDistance;
        }).ToArray();

        bool moving = true;
        while (moving)
        {
            moving = false;
            for (int i = 0; i < doors.Length; i++)
            {
                Vector3 pos = doors[i].transform.position;
                Vector3 newPos = Vector3.MoveTowards(pos, targets[i], doorMoveSpeed * Time.deltaTime);
                doors[i].transform.position = newPos;
                moving |= newPos != pos;
            }
            yield return null;
        }
    }


    protected override void OnMinigameStart()
    {

    }

    protected override void OnMinigameUpdate()
    {

    }

    protected override void OnMinigameEnd()
    {

    }

}
