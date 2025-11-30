using BepInEx;
using EntityStates;
using EntityStates.FalseSonBoss;
using EntityStates.PrimeMeridian;
using RoR2;
using System.Net.NetworkInformation;
using UnityEngine;
using UnityEngine.Networking;

namespace FalseSonRework;

public class Phase2Laser : BaseState
{
	protected bool isPlus;

	public override void OnEnter()
	{
		base.OnEnter();
		if (base.isAuthority)
		{
			GameObject colossusHead = MeridianEventTriggerInteraction.instance.colossusHead;
			EntityState newNextState = (isPlus ? new LunarGazeLaserChargePlus() : new LunarGazeLaserCharge());
			colossusHead.GetComponent<EntityStateMachine>().SetInterruptState(newNextState, InterruptPriority.Any);
		}
		//base.characterMotor.walkSpeedPenaltyCoefficient = 1f;
		if (base.isAuthority)
		{
			outer.SetNextStateToMain();
		}
	}

	public override void OnExit()
	{
		base.OnExit();
	}

	public override void FixedUpdate()
	{
		base.FixedUpdate();
	}

	public override InterruptPriority GetMinimumInterruptPriority()
	{
		return InterruptPriority.Death;
	}
}

public class Phase3Laser : Phase2Laser
{
	public override void OnEnter()
	{
		isPlus = true;
		base.OnEnter();
	}
}
