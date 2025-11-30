using BepInEx;
using EntityStates;
using EntityStates.AffixVoid;
using EntityStates.FalseSonBoss;
using EntityStates.PrimeMeridian;
using RoR2;
using RoR2.CharacterAI;
using System.Net.NetworkInformation;
using UnityEngine;
using UnityEngine.Networking;

namespace FalseSonRework;

//public class Phase2targetFix : BaseState
//{
//	public override void OnEnter()
//	{
//		base.OnEnter();
//		BaseAI baseai = base.gameObject.GetComponent<BaseAI>();
		
//		foreach (PlayerCharacterMasterController instance in PlayerCharacterMasterController.instances)
//		{
//			if (!(instance == null))
//			{
//				CharacterBody body = instance.master.GetBody();
//				if (!(body == null) && (bool)body.healthComponent && body.healthComponent.alive)
//				{
//					//baseai.customTarget = body;
//				}
//			}
//		}
//	}

//	public override void OnExit()
//	{
//		base.OnExit();
//	}

//	public override void FixedUpdate()
//	{
//		base.FixedUpdate();
//	}

//	public override InterruptPriority GetMinimumInterruptPriority()
//	{
//		return InterruptPriority.Death;
//	}
//}
