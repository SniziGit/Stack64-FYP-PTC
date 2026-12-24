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
    [SerializeField] private GameObject[] npcs;
    [SerializeField] private int[] targetRotationStates;
    [SerializeField] private ParticleSystem arrowPointer;

    private int[] npcRotationStates;
    private bool[] npcLocked;
    private Coroutine[] arrowPointerCoroutines;
    private List<ParticleSystem> activeArrowPointers = new List<ParticleSystem>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        base.Start();
        npcRotationStates = new int[npcs.Length];
        npcLocked = new bool[npcs.Length];
        arrowPointerCoroutines = new Coroutine[npcs.Length];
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

        if (targetRotationStates == null || targetRotationStates.Length != npcs.Length)
        {
            targetRotationStates = new int[npcs.Length];
            for (int i = 0; i < npcs.Length; i++)
                targetRotationStates[i] = 3;
        }

        for (int i = 0; i < npcs.Length; i++)
        {
            npcRotationStates[i] = Random.Range(0, 3);
            npcLocked[i] = false;
            Vector3 euler = npcs[i].transform.eulerAngles;
            euler.y = npcRotationStates[i] * 90f;
            npcs[i].transform.eulerAngles = euler;
        }

        if (usher != null && npcs.Length > 0)
        {
            Vector3 dir = npcs[0].transform.position - usher.transform.position;
            dir.y = 0;
            usher.transform.rotation = Quaternion.LookRotation(dir);
        }

        StartMinigame();
    }

    protected override void OnMinigameStart()
    {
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

        for (int i = 0; i < npcs.Length; i++)
        {
            if (npcLocked[i] || npcs[i] == null) continue;
            if (hit.collider.gameObject == npcs[i] || hit.collider.transform.IsChildOf(npcs[i].transform))
            {
                npcRotationStates[i] = (npcRotationStates[i] + 1) % 4;
                if (npcRotationStates[i] == targetRotationStates[i]) npcLocked[i] = true;
                RotateNPC(i);
                CheckWinCondition();
                break;
            }
        }
    }

    private void CheckWinCondition()
    {
        int count = Mathf.Min(npcs.Length, targetRotationStates.Length);
        bool allCorrect = true;
        for (int i = 0; i < count; i++)
        {
            if (npcRotationStates[i] == targetRotationStates[i] && arrowPointerCoroutines[i] == null && arrowPointer != null)
            {
                arrowPointerCoroutines[i] = StartCoroutine(MoveArrowPointer(i));
            }
            if (npcRotationStates[i] != targetRotationStates[i])
                allCorrect = false;
        }
        if (allCorrect)
        {
            gameWon = true;
            EndMinigame();
        }
    }

    private IEnumerator MoveArrowPointer(int index)
    {
        while (true)
        {
            Vector3 startPos = npcs[index].transform.position;
            Vector3 endPos;
            Quaternion rotation;

            if (index == npcs.Length - 1)
            {
                endPos = startPos + new Vector3(-2f, 0, 0);
                rotation = Quaternion.Euler(0, 270f, 0);
            }
            else
            {
                endPos = npcs[index + 1].transform.position;
                Vector3 dir = endPos - startPos;
                dir.y = 0;
                rotation = Quaternion.LookRotation(dir);
            }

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

    private void RotateNPC(int index)
    {
        StartCoroutine(RotateNPCGradual(index));
    }

    private IEnumerator RotateNPCGradual(int index)
    {
        float startAngle = npcs[index].transform.eulerAngles.y;
        float targetAngle = npcRotationStates[index] * 90f;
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

        if (npcRotationStates[index] == targetRotationStates[index])
        {
            SnapToNextNPC(index);
        }
    }

    private void SnapToNextNPC(int index)
    {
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
        for (int i = 0; i < arrowPointerCoroutines.Length; i++)
        {
            if (arrowPointerCoroutines[i] != null)
                StopCoroutine(arrowPointerCoroutines[i]);
        }
        foreach (var ps in activeArrowPointers)
        {
            if (ps != null)
                Destroy(ps.gameObject);
        }
        activeArrowPointers.Clear();
    }
}
