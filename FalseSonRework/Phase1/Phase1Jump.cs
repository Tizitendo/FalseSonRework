using BepInEx;
using EntityStates;
using EntityStates.AffixVoid;
using EntityStates.FalseSonBoss;
using EntityStates.PrimeMeridian;
using Logger;
using RoR2;
using RoR2.Projectile;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using static RoR2.LightningStormController;

namespace FalseSonRework;

public class Phase1Jump : BaseState
{
	public const int lightningStrikeCount = 5;
	public const float timeBetweenLightning = 1.5f / lightningStrikeCount;
	public const int fissurePillars = 7;
	public const float pillarDamageCoeff = 4.0f;
	public const float pillarDistance = 30f;
	private List<Vector3> fissurePositions = new List<Vector3>();
	private List<Quaternion> fissureRotations = new List<Quaternion>();
	private List<GameObject> playersToTarget = new List<GameObject>();

	public static GameObject lightningPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/meridian/DisableSkillsLightning/LightningStrikeInstance.prefab").WaitForCompletion();
	public static GameObject fissurePillar = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FalseSonFissurePillar.prefab").WaitForCompletion();
	public static GameObject pillarWarning = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/FissureSlamPredictionEffect.prefab").WaitForCompletion();
	public static string chargeAttackSoundString = "Play_boss_falseson_skill3_lunarGaze_chargeup";

	private float lightningStrikeTimer;
	private int lightningStrikeIndex;
	private int lightningStrikesProcessed;
	protected bool isPlus = false;
	public enum state {
		None,
		Jump,
		Airborne,
		Land
	}
	state currentstate;
	public float lastStateSwitchTime;

	public override void OnEnter()
	{
		base.OnEnter();
		switch_state(state.Jump);

		if (isPlus) {
			if (base.isAuthority)
			{
				GameObject colossusHead = MeridianEventTriggerInteraction.instance.colossusHead;
				EntityState newNextState = new LunarGazeLaserChargePlus();
				colossusHead.GetComponent<EntityStateMachine>().SetInterruptState(newNextState, InterruptPriority.Any);
			}
			return; 
		}

		if (NetworkServer.active)
		{
			foreach (PlayerCharacterMasterController player in PlayerCharacterMasterController.instances)
			{
				if (!(player == null) && !(player.master.GetBodyObject() == null))
				{
					playersToTarget.Add(player.master.GetBodyObject());
				}
			}
		}

		foreach (GameObject player in playersToTarget)
		{
			float offset = Random.value;
			for (int i = 0; i < fissurePillars; i++)
			{
				float f = System.MathF.PI * 2f / fissurePillars * (i + offset);
				float x = Mathf.Cos(f) * pillarDistance;
				float z = Mathf.Sin(f) * pillarDistance;
				Vector3 position = new Vector3(x, 0f, z) + player.transform.position;
				Quaternion rotation = Quaternion.LookRotation(position - player.transform.position);
				rotation *= Quaternion.Euler(Vector3.up * 180f);
				rotation.Set(0f, rotation.y, 0f, rotation.w);

				if (Physics.Raycast(new Ray(position + Vector3.up * 1f, Vector3.down), out var hitInfo, 200f, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
				{
					fissurePositions.Add(hitInfo.point);
					fissureRotations.Add(rotation);
				}
			}
		}

		if (base.isAuthority)
		{
			for (int i = 0; i < fissurePositions.Count; i++)
			{
				EffectManager.SpawnEffect(pillarWarning, new EffectData
				{
					origin = fissurePositions[i] + Vector3.up * 0.01f
				}, transmit: true);
			}
		}
	}

	public void switch_state(state newstate)
	{
		lastStateSwitchTime = base.fixedAge;
		currentstate = newstate;
		switch (currentstate)
		{
			case state.Jump:
				jump_enter();
				break;
			case state.Airborne:
				airborne_enter();
				break;
			case state.Land:
				land_enter();
				break;
		}
	}

	public void jump_enter() {
		if (base.isAuthority)
		{
			if (NetworkServer.active)
			{
				base.characterBody.AddTimedBuff(RoR2Content.Buffs.ArmorBoost, 2.5f);
			}
		}
		PlayAnimation("FullBody, Override", "LunarGazeJumpOut", "StepBrothersPrep.playbackRate", 2);
		Util.PlayAttackSpeedSound(chargeAttackSoundString, MeridianEventTriggerInteraction.instance.arenaCenter.gameObject, 2.1f / 8);
		base.characterMotor.walkSpeedPenaltyCoefficient = 0f;
	}

	public void airborne_enter()
	{
		Transform arenaCenter = MeridianEventTriggerInteraction.instance.arenaCenter;
		if ((bool)arenaCenter)
		{
			base.characterMotor.Motor.SetPositionAndRotation(arenaCenter.position, Quaternion.identity);
		}
		//base.characterMotor.walkSpeedPenaltyCoefficient = 0f;
	}

	public void land_enter() {
		Transform arenaCenter = MeridianEventTriggerInteraction.instance.arenaCenter;
		if ((bool)arenaCenter)
		{
			base.characterMotor.Motor.SetPositionAndRotation(arenaCenter.position, Quaternion.identity);
		}
		//base.characterMotor.walkSpeedPenaltyCoefficient = 0f;
		PlayAnimation("FullBody, Override", "LunarGazeJumpIn", "StepBrothersPrep.playbackRate", 1.25f);
		if (NetworkServer.active)
		{
			base.characterBody.AddTimedBuff(RoR2Content.Buffs.ArmorBoost, 1.5f);
		}
	}

	public override void FixedUpdate()
	{
		base.FixedUpdate();
		switch (currentstate)
		{
			case state.Jump:
				jump_update();
				break;
			case state.Airborne:
				airborne_update();
				break;
			case state.Land:
				land_update();
				break;
		}

		if(base.fixedAge > 1 && fissurePositions.Count > 0) {
			for (int i = 0; i < fissurePositions.Count; i++)
			{
				ProjectileManager.instance.FireProjectileWithoutDamageType(fissurePillar, fissurePositions[i], fissureRotations[i], base.gameObject, base.characterBody.damage * (pillarDamageCoeff * 0.2f), 0f, Util.CheckRoll(base.characterBody.crit, base.characterBody.master));
			}
			fissurePositions.Clear();
			fissureRotations.Clear();
		}
	}

	public void jump_update() {
		if (base.fixedAge - lastStateSwitchTime > 1f)
		{
			switch_state(state.Airborne);
		}
	}

	public void airborne_update()
	{
		if (base.fixedAge - lastStateSwitchTime > 1.5f)
		{
			switch_state(state.Land);
		}
	}

	public void land_update() {
		lightningStrikeTimer += GetDeltaTime();
		if (lightningStrikeTimer >= timeBetweenLightning)
		{
			FireLightningStrike();
			lightningStrikeTimer = 0f;
		}
		if (base.fixedAge - lastStateSwitchTime > 1.5f && base.isAuthority)
		{
			if(isPlus) {
				outer.SetNextStateToMain();
			}
			else
			{
				outer.SetNextState(new Phase1Devastator());
			}
		}
	}

	public void FireLightningStrike(BlastAttack _blastInfo = null)
	{
		if (base.isAuthority)
		{
			Transform arenaCenter = MeridianEventTriggerInteraction.instance.arenaCenter;
			float f = System.MathF.PI * 2f / (float)lightningStrikeCount * (float)lightningStrikeIndex;
			float x = Mathf.Cos(f) * 15f;
			float z = Mathf.Sin(f) * 15f;
			Vector3 vector = new Vector3(x, 0f, z) + arenaCenter.position;
			UnityEngine.Object.Instantiate(lightningPrefab, vector, arenaCenter.rotation).GetComponent<LightningStrikeInstance>().Initialize(vector, _blastInfo, 0f, _isIndependentOfStorm: true);
			int num = Mathf.FloorToInt((float)lightningStrikeCount / 2f);
			int num2 = ((lightningStrikeCount % 2 == 0) ? (lightningStrikesProcessed % 2) : 0);
			lightningStrikeIndex = (lightningStrikeIndex + num + num2) % lightningStrikeCount;
			lightningStrikesProcessed++;
		}
	}

	public override void OnExit()
	{
		base.characterMotor.walkSpeedPenaltyCoefficient = 1f;
		base.OnExit();
	}

	public override InterruptPriority GetMinimumInterruptPriority()
	{
		return InterruptPriority.Death;
	}
}

public class Phase3Jump : Phase1Jump
{
	public override void OnEnter()
	{
		isPlus = true;
		base.OnEnter();
	}

	public override InterruptPriority GetMinimumInterruptPriority()
	{
		return InterruptPriority.Death;
	}
}
