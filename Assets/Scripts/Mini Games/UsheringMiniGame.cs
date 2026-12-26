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
        npcRotationStates = new int[npcsRow1.Length];
        npcLocked = new bool[npcsRow1.Length];
        arrowPointerCoroutines = new Coroutine[npcsRow1.Length];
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

        if (targetRotationStates == null || targetRotationStates.Length != npcsRow1.Length)
        {
            targetRotationStates = new int[npcsRow1.Length];
            for (int i = 0; i < npcsRow1.Length; i++)
                targetRotationStates[i] = 3;
        }

        for (int i = 0; i < npcsRow1.Length; i++)
        {
            npcRotationStates[i] = Random.Range(0, 3);
            npcLocked[i] = false;
            Vector3 euler = npcsRow1[i].transform.eulerAngles;
            euler.y = npcRotationStates[i] * 90f;
            npcsRow1[i].transform.eulerAngles = euler;
        }

        if (usher != null && npcsRow1.Length > 0)
        {
            Vector3 dir = npcsRow1[0].transform.position - usher.transform.position;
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

        for (int i = 0; i < npcsRow1.Length; i++)
        {
            if (npcLocked[i] || npcsRow1[i] == null) continue;
            if (hit.collider.gameObject == npcsRow1[i] || hit.collider.transform.IsChildOf(npcsRow1[i].transform))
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
        int count = Mathf.Min(npcsRow1.Length, targetRotationStates.Length);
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
            Vector3 startPos = npcsRow1[index].transform.position;
            Vector3 endPos;
            Quaternion rotation;

            if (index == npcsRow1.Length - 1)
            {
                endPos = startPos + new Vector3(-2f, 0, 0);
                rotation = Quaternion.Euler(0, 270f, 0);
            }
            else
            {
                endPos = npcsRow1[index + 1].transform.position;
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
        float startAngle = npcsRow1[index].transform.eulerAngles.y;
        float targetAngle = npcRotationStates[index] * 90f;
        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float angle = Mathf.LerpAngle(startAngle, targetAngle, t);
            Vector3 euler = npcsRow1[index].transform.eulerAngles;
            euler.y = angle;
            npcsRow1[index].transform.eulerAngles = euler;
            yield return null;
        }

        Vector3 finalEuler = npcsRow1[index].transform.eulerAngles;
        finalEuler.y = targetAngle;
        npcsRow1[index].transform.eulerAngles = finalEuler;

        if (npcRotationStates[index] == targetRotationStates[index])
        {
            SnapToNextNPC(index);
        }
    }

    private void SnapToNextNPC(int index)
    {
        if (index == npcsRow1.Length - 1)
        {
            Vector3 euler = npcsRow1[index].transform.eulerAngles;
            euler.y = 270f;
            npcsRow1[index].transform.eulerAngles = euler;
        }
        else
        {
            Vector3 dir = npcsRow1[index + 1].transform.position - npcsRow1[index].transform.position;
            dir.y = 0;
            npcsRow1[index].transform.rotation = Quaternion.LookRotation(dir);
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
