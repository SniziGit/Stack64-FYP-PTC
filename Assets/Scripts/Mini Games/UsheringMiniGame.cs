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
using UnityEngine.AI;
public class UsheringMiniGame : MiniGameBase
{
    [Header("Mini Game Specific UI References")]
    [SerializeField] private TMP_Text instructionsText;

    [Header("Mini Game Specific GameObject References/Settings")]
    [SerializeField] private GameObject usher;
    [SerializeField] private GameObject[] npcsRow1;
    [SerializeField] private GameObject[] npcsRow2;
    [Tooltip("0=front, 1=left, 2=back, 3=right - target direction for each NPC")]
    [SerializeField] private int[] targetRotationStatesRow1;
    [Tooltip("0=front, 1=left, 2=back, 3=right - target direction for each NPC")]
    [SerializeField] private int[] targetRotationStatesRow2;
    [SerializeField] private ParticleSystem arrowPointer;

    private int[] npcRotationStatesRow1, npcRotationStatesRow2;
    private bool[] npcLockedRow1, npcLockedRow2;
    private Coroutine[] arrowPointerCoroutinesRow1, arrowPointerCoroutinesRow2;
    private List<ParticleSystem> activeArrowPointers = new List<ParticleSystem>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        base.Start();
        if (npcsRow1 != null && npcsRow1.Length > 0)
        {
            npcRotationStatesRow1 = new int[npcsRow1.Length];
            npcLockedRow1 = new bool[npcsRow1.Length];
            arrowPointerCoroutinesRow1 = new Coroutine[npcsRow1.Length];
        }
        if (npcsRow2 != null && npcsRow2.Length > 0)
        {
            npcRotationStatesRow2 = new int[npcsRow2.Length];
            npcLockedRow2 = new bool[npcsRow2.Length];
            arrowPointerCoroutinesRow2 = new Coroutine[npcsRow2.Length];
        }
        StartCoroutine(StartMinigameSequence());
    }

    // Update is called once per frame
    void Update()
    {
        base.Update();
    }

    private IEnumerator StartMinigameSequence()
    {
        yield return new WaitForSeconds(4f);

        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        if (npcsRow1 != null && npcsRow1.Length > 0)
        {
            if (targetRotationStatesRow1 == null || targetRotationStatesRow1.Length != npcsRow1.Length)
            {
                targetRotationStatesRow1 = new int[npcsRow1.Length];
                for (int i = 0; i < npcsRow1.Length; i++)
                    targetRotationStatesRow1[i] = 3;
            }

            for (int i = 0; i < npcsRow1.Length; i++)
            {
                npcRotationStatesRow1[i] = Random.Range(0, 3);
                npcLockedRow1[i] = false;
                Vector3 euler = npcsRow1[i].transform.eulerAngles;
                euler.y = npcRotationStatesRow1[i] * 90f;
                npcsRow1[i].transform.eulerAngles = euler;
            }
        }

        if (npcsRow2 != null && npcsRow2.Length > 0)
        {
            if (targetRotationStatesRow2 == null || targetRotationStatesRow2.Length != npcsRow2.Length)
            {
                targetRotationStatesRow2 = new int[npcsRow2.Length];
                for (int i = 0; i < npcsRow2.Length; i++)
                    targetRotationStatesRow2[i] = 3;
            }

            for (int i = 0; i < npcsRow2.Length; i++)
            {
                npcRotationStatesRow2[i] = Random.Range(0, 3);
                npcLockedRow2[i] = false;
                Vector3 euler = npcsRow2[i].transform.eulerAngles;
                euler.y = npcRotationStatesRow2[i] * 90f;
                npcsRow2[i].transform.eulerAngles = euler;
            }
        }

        if (usher != null && npcsRow1 != null && npcsRow1.Length > 0)
        {
            Vector3 dir = npcsRow1[0].transform.position - usher.transform.position;
            dir.y = 0;
            usher.transform.rotation = Quaternion.LookRotation(dir);
        }

        StartMinigame();
    }

    protected override void OnMinigameStart()
    {
        OnTimeUp += HandleTimeUp;
    }

    protected override void OnMinigameUpdate()
    {
        if (Input.GetMouseButtonDown(0))
            TryRotateNPC();
    }

    private void TryRotateNPC()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit)) return;

        if (usher != null && (hit.collider.gameObject == usher || hit.collider.transform.IsChildOf(usher.transform)))
            return;

        if (npcsRow1 != null && npcsRow1.Length > 0)
            if (TryRotateRow(hit, npcsRow1, npcRotationStatesRow1, npcLockedRow1, targetRotationStatesRow1, arrowPointerCoroutinesRow1)) return;
        if (npcsRow2 != null && npcsRow2.Length > 0)
            TryRotateRow(hit, npcsRow2, npcRotationStatesRow2, npcLockedRow2, targetRotationStatesRow2, arrowPointerCoroutinesRow2);
    }

    private bool TryRotateRow(RaycastHit hit, GameObject[] npcs, int[] rotationStates, bool[] locked, int[] targetStates, Coroutine[] coroutines)
    {
        if (npcs == null || rotationStates == null || locked == null || targetStates == null || coroutines == null)
            return false;

        for (int i = 0; i < npcs.Length; i++)
        {
            if (locked[i] || npcs[i] == null) continue;
            if (hit.collider.gameObject == npcs[i] || hit.collider.transform.IsChildOf(npcs[i].transform))
            {
                rotationStates[i] = (rotationStates[i] + 1) % 4;
                if (rotationStates[i] == targetStates[i]) locked[i] = true;
                RotateNPC(npcs, rotationStates, targetStates, i);
                if (rotationStates[i] == targetStates[i] && coroutines[i] == null && arrowPointer != null)
                    coroutines[i] = StartCoroutine(MoveArrowPointer(npcs, i));
                CheckBothRowsComplete();
                return true;
            }
        }
        return false;
    }

    private void CheckWinCondition(GameObject[] npcs, int[] rotationStates, int[] targetStates, Coroutine[] coroutines)
    {
        CheckBothRowsComplete();
    }

    private void CheckBothRowsComplete()
    {
        bool row1Present = npcsRow1 != null && npcsRow1.Length > 0;
        bool row2Present = npcsRow2 != null && npcsRow2.Length > 0;
        bool row1Complete = true, row2Complete = true;

        if (row1Present && npcRotationStatesRow1 != null && targetRotationStatesRow1 != null)
        {
            for (int i = 0; i < npcRotationStatesRow1.Length; i++)
                if (npcRotationStatesRow1[i] != targetRotationStatesRow1[i]) row1Complete = false;
        }

        if (row2Present && npcRotationStatesRow2 != null && targetRotationStatesRow2 != null)
        {
            for (int i = 0; i < npcRotationStatesRow2.Length; i++)
                if (npcRotationStatesRow2[i] != targetRotationStatesRow2[i]) row2Complete = false;
        }

        bool shouldEnd = true;
        if (row1Present && !row1Complete) shouldEnd = false;
        if (row2Present && !row2Complete) shouldEnd = false;

        if (shouldEnd)
        {
            gameWon = true;
            EndMinigame();
        }
    }

    private IEnumerator MoveArrowPointer(GameObject[] npcs, int index)
    {
        if (npcs == null || npcs.Length == 0 || index >= npcs.Length || npcs[index] == null)
            yield break;

        if (index == npcs.Length - 1)
            yield break;

        while (true)
        {
            Vector3 startPos = npcs[index].transform.position;
            Vector3 endPos = npcs[index + 1].transform.position;
            Vector3 dir = endPos - startPos;
            dir.y = 0;
            Quaternion rotation = Quaternion.LookRotation(dir);

            ParticleSystem ps = Instantiate(arrowPointer, startPos, rotation);
            activeArrowPointers.Add(ps);
            var main = ps.main;
            main.loop = false;
            ps.Play();

            float duration = 1f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                ps.transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
                yield return null;
            }

            activeArrowPointers.Remove(ps);
            Destroy(ps.gameObject);
            yield return new WaitForSeconds(0.5f);
        }
    }

    private void RotateNPC(GameObject[] npcs, int[] rotationStates, int[] targetStates, int index)
    {
        if (npcs == null || npcs.Length == 0 || index >= npcs.Length || npcs[index] == null)
            return;
        StartCoroutine(RotateNPCGradual(npcs, rotationStates, targetStates, index));
    }

    private IEnumerator RotateNPCGradual(GameObject[] npcs, int[] rotationStates, int[] targetStates, int index)
    {
        float startAngle = npcs[index].transform.eulerAngles.y;
        float targetAngle = rotationStates[index] * 90f;
        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float angle = Mathf.LerpAngle(startAngle, targetAngle, t);
            Vector3 euler = npcs[index].transform.eulerAngles;
            euler.y = angle;
            npcs[index].transform.eulerAngles = euler;
            yield return null;
        }

        Vector3 finalEuler = npcs[index].transform.eulerAngles;
        finalEuler.y = targetAngle;
        npcs[index].transform.eulerAngles = finalEuler;

        if (rotationStates[index] == targetStates[index])
        {
            SnapToNextNPC(npcs, index);
        }
    }

    private void SnapToNextNPC(GameObject[] npcs, int index)
    {
        if (npcs == null || npcs.Length == 0 || index >= npcs.Length || npcs[index] == null)
            return;

        if (index == npcs.Length - 1)
        {
            Vector3 euler = npcs[index].transform.eulerAngles;
            euler.y = 270f;
            npcs[index].transform.eulerAngles = euler;
        }
        else
        {
            Vector3 dir = npcs[index + 1].transform.position - npcs[index].transform.position;
            dir.y = 0;
            npcs[index].transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    protected override void OnMinigameEnd()
    {
        if (arrowPointerCoroutinesRow1 != null)
        {
            for (int i = 0; i < arrowPointerCoroutinesRow1.Length; i++)
            {
                if (arrowPointerCoroutinesRow1[i] != null)
                    StopCoroutine(arrowPointerCoroutinesRow1[i]);
            }
        }
        if (arrowPointerCoroutinesRow2 != null)
        {
            for (int i = 0; i < arrowPointerCoroutinesRow2.Length; i++)
            {
                if (arrowPointerCoroutinesRow2[i] != null)
                    StopCoroutine(arrowPointerCoroutinesRow2[i]);
            }
        }
        foreach (var ps in activeArrowPointers)
        {
            if (ps != null)
                Destroy(ps.gameObject);
        }
        activeArrowPointers.Clear();

        OnTimeUp -= HandleTimeUp;
    }

    private void HandleTimeUp()
    {
        gameWon = false;
    }

    private void OnDestroy()
    {
        OnTimeUp -= HandleTimeUp;
    }
}
