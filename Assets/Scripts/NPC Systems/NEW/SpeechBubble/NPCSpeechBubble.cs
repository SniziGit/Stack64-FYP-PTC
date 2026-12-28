using NPC_Systems;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NPC_Systems
{
	public class NonPCSpeechBubble : NonPCComponent
    {
		[SerializeField]
		TypingEffect typingEffect;

		[SerializeField]
		GameObject Root;

		[SerializeField]
		float typingDuration = 1f;

		[SerializeField]
		float visibleDuration = 3f;

		float visibleTimer = 0f;

		void OnSay(string text)
		{
			visibleTimer = visibleDuration;

			Root.SetActive(true);
			typingEffect.StartTyping(text, typingDuration);
		}

		/// <summary>Shows a line in the bubble directly, without going through npc.Say.</summary>
		public void SayText(string text)
		{
			OnSay(text);
		}


		private void Start()
		{
			Root.SetActive(false);

			npc.Say += OnSay;
		}


		private void Update()
		{
			if (visibleTimer <= 0.01f)
			{
				visibleTimer = 0f;
				Root.SetActive(false);
			}
			else
			{
				visibleTimer -= Time.deltaTime;

				Root.SetActive(true);

				// Align with camera
				if (Camera.main != null)
				{
					Root.transform.forward = Camera.main.transform.forward;
				}
			}

			
		}
	}
}
