using UnityEngine;
using System.Collections;
using Unity.Cinemachine;
using TypewriterDialoguePackage.VisualEditor;

public class Level2Director : MonoBehaviour
{
    [Header("Level 2 Specific Settings")]
    [SerializeField] private int startingCameraIndex = 0;
    [SerializeField] private GameObject Player;
    [SerializeField] private GameObject childHolder;
    [SerializeField] private GameObject npcChild1;
    [SerializeField] private GameObject npcChild2;
    [SerializeField] private GameObject offerSeatToUncleTrigger;
    [SerializeField] private GameObject busSeat1;
    [SerializeField] private GameObject busSeat2;
    [SerializeField] private DialogueGraphRunner dialogueGraphRunner;
    [SerializeField] private GameObject npcSeat1;
    [SerializeField] private GameObject npcSeat2;

    [Header("Follow on Start")]
    [Tooltip("NPC follow the player from scene start")]
    [SerializeField] private NPC uncleNPC;

    void Start()
    {
        if (uncleNPC != null)
        {
            uncleNPC.StartFollowingPlayer();
        }
        else
        {
            Debug.LogWarning("Level2Director: uncle NPC not assigned");
        }
    }
}